using eCommerce.Customers;
using eCommerce.Loyalty;
using eCommerce.Sales;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.SettingManagement;
using Volo.Abp.Settings;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `LOY-001` lát `2c` **lượt ③a** (`N226`, vai `qa`) — **hai job nền trên hạ tầng THẬT** (ABP UoW + EF Core + PostgreSQL 17 + Redis 7 + `IIdempotencyGuard`/
/// `IAbpDistributedLock` thật + `OrderExistenceProbe` thật qua DI): hết hạn điểm (`BR-020`: CHECK dấu `Expire < 0`, unique lưới 2 `(…, CreditLot, lotId, Expire)`,
/// chạy hai lần không nhân đôi) và đối soát lô tiêu mồ côi (`TC-34/35/37`: đơn có ⇒ chỉ `OrphanCheckedAtUtc`; không có ⇒ `void` `OrphanReconcile`; đơn **xoá mềm**
/// vẫn tính là có; TẮT ⇒ 0 ghi). Job do test lấy từ DI và gọi `ChayAsync()` (worker `AsyncPeriodicBackgroundWorkerBase` chỉ là vỏ giờ, TẮT mặc định).
/// 📌 Dùng chung DB với các lớp `loyalty-host` khác ⇒ mỗi ca tự xoá vết idempotency của kỳ và đánh dấu "đã kiểm" các lô tiêu cũ trước khi dựng dữ liệu riêng.
/// </summary>
[Collection("loyalty-host")]
public class PostgreSqlLoyaltyWorkersTests(LoyaltyHostFixture ha)
{
    private sealed class HeaderCoDinh(string? khoa) : ILoyaltyIdempotencyKeyAccessor
    {
        public string? LayIdempotencyKey() => khoa;
    }

    private sealed class NguoiCoDinh(Guid? id) : Volo.Abp.Users.ICurrentUser
    {
        public bool IsAuthenticated => id is not null;
        public Guid? Id => id;
        public string? UserName => "qa";
        public string? Name => null;
        public string? SurName => null;
        public string? PhoneNumber => null;
        public bool PhoneNumberVerified => false;
        public string? Email => null;
        public bool EmailVerified => false;
        public Guid? TenantId => null;
        public string[] Roles => [];
        public System.Security.Claims.Claim? FindClaim(string claimType) => null;
        public System.Security.Claims.Claim[] FindClaims(string claimType) => [];
        public System.Security.Claims.Claim[] GetAllClaims() => [];
        public bool IsInRole(string roleName) => false;
    }

    private async Task<T> TrongUowAsync<T>(Func<IServiceProvider, Task<T>> viec, bool transactional = true)
    {
        using var pham = ha.Di.CreateScope();
        var sp = pham.ServiceProvider;
        using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: transactional);
        var kq = await viec(sp);
        await uow.CompleteAsync();
        return kq;
    }

    private async Task<object?> ScalarAsync(string sql, params object[] thamSo)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        foreach (var t in thamSo)
        {
            cmd.Parameters.AddWithValue(t);
        }

        return await cmd.ExecuteScalarAsync();
    }

    private async Task LenhAsync(string sql, params object[] thamSo)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        foreach (var t in thamSo)
        {
            cmd.Parameters.AddWithValue(t);
        }

        await cmd.ExecuteNonQueryAsync();
    }

    private async Task<long> DemAsync(string sql, params object[] thamSo) => Convert.ToInt64(await ScalarAsync(sql, thamSo));

    private async Task<decimal> SoAsync(string sql, params object[] thamSo)
    {
        var v = await ScalarAsync(sql, thamSo);
        return v is null or DBNull ? 0m : Convert.ToDecimal(v);
    }

    private Task<decimal> PointsAsync(Guid khach) => SoAsync("""select "Points" from "CusCustomers" where "Id" = $1""", khach);

    private async Task DatRuleAsync(int? expiryDays)
    {
        await LenhAsync("""delete from "LoyProgramRules" """);
        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<LoyaltyProgramRule, Guid>>().InsertAsync(
                new LoyaltyProgramRule(Guid.NewGuid(), "qa-workers", 0.0001m, 10m, 50, expiryDays, new DateOnly(2026, 1, 1)), autoSave: true);
            return true;
        });
    }

    private async Task<Guid> TaoKhachAsync()
    {
        var id = Guid.NewGuid();
        await TrongUowAsync(async sp =>
        {
            var khach = new Customer(id, "QA Workers", $"{id:N}@example.com", "0912345678");
            khach.KichHoat();
            await sp.GetRequiredService<IRepository<Customer, Guid>>().InsertAsync(khach, autoSave: true);
            return true;
        });
        return id;
    }

    /// <summary>Cấp điểm thật: `adjust` (+n) rồi `approve` ⇒ account + bút toán `Adjust` + lô + `Customer.Points` = n.</summary>
    private async Task<Guid> KhachCoDiemAsync(decimal diem)
    {
        var khach = await TaoKhachAsync();
        var yc = await TrongUowAsync(sp => ActivatorUtilities.CreateInstance<LoyaltyAdjustmentWriter>(sp, new NguoiCoDinh(Guid.NewGuid()) as Volo.Abp.Users.ICurrentUser)
            .AdjustAsync(new AdjustPointsDto { CustomerId = khach, Amount = diem, Reason = "cap diem qa", TicketId = "W-" + Guid.NewGuid().ToString("N")[..10] }), transactional: false);
        await TrongUowAsync(sp => ActivatorUtilities.CreateInstance<LoyaltyAdjustmentWriter>(sp, new NguoiCoDinh(Guid.NewGuid()) as Volo.Abp.Users.ICurrentUser).ApproveAsync(yc.Id));
        return khach;
    }

    private Task<LoyaltyRedemptionDto> TieuAsync(Guid khach, decimal amount, Guid orderId)
        => TrongUowAsync(sp => ActivatorUtilities.CreateInstance<LoyaltyRedemptionWriter>(sp, new HeaderCoDinh("w-" + Guid.NewGuid().ToString("N")))
            .RedeemAsync(new RedeemPointsDto { CustomerId = khach, OrderId = orderId, Amount = amount, Currency = "VND" }), transactional: false);

    private async Task ChenDonAsync(Guid orderId, bool xoaMem)
    {
        await LenhAsync("""
            insert into "OrdOrders"
                ("Id","TenantId","Number","ChannelCode","Status","PaymentStatus","FulfillmentStatus",
                 "ReconciliationStatus","ReturnStatus","IsCancelled","FulfillmentVersion","PaymentVersion",
                 "ReconciliationVersion","ClosureVersion","RowVersion","Currency","Subtotal","DiscountTotal",
                 "TaxTotal","ShippingTotal","GrandTotal","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
            values ($1, null, $2, 'web', 0, 0, 0, 0, 0, false, 0, 0, 0, 0, 0, 'VND', 0, 0, 0, 0, 0,
                    '{}', 'stamp-loy-workers', now(), $3)
            """, orderId, "LW-" + Guid.NewGuid().ToString("N")[..10], xoaMem);
    }

    private Task DatCaiAsync(string ten, string giaTri)
        => TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<ISettingManager>().SetGlobalAsync(ten, giaTri);
            return true;
        });

    /// <summary>Xoá vết idempotency của hai job (cùng kỳ ⇒ guard thật sẽ `TraVeKetQuaCu` từ ca khác) và đánh dấu "đã kiểm" mọi lô tiêu cũ.</summary>
    private async Task DonDepAsync()
    {
        await LenhAsync("""delete from "MsgIdempotencyRecords" where "Scope" in ('LoyaltyExpire', 'LoyaltyReconcile')""");
        await LenhAsync("""update "LoyRedemptions" set "OrphanCheckedAtUtc" = now() where "OrphanCheckedAtUtc" is null""");
    }

    private async Task<int> ChayHetHanAsync()
    {
        // Như worker thật: KHÔNG có UoW bao quanh (`AsyncPeriodicBackgroundWorkerBase` chỉ tạo scope DI).
        using var pham = ha.Di.CreateScope();
        return await pham.ServiceProvider.GetRequiredService<LoyaltyExpiryJob>().ChayAsync();
    }

    private async Task<int> ChayMoCoiAsync()
    {
        using var pham = ha.Di.CreateScope();
        return await pham.ServiceProvider.GetRequiredService<LoyaltyOrphanRedemptionJob>().ChayAsync();
    }

    // ═══ DI / cờ vận hành ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public void BR023_host_that__Workers_Enabled_mac_dinh_FALSE__probe_that_duoc_DI_resolve_ve_OrderExistenceProbe()
    {
        using var pham = ha.Di.CreateScope();
        var sp = pham.ServiceProvider;

        Assert.False(sp.GetRequiredService<IOptions<LoyaltyWorkersOptions>>().Value.Enabled);
        Assert.Equal("OrderExistenceProbe", sp.GetRequiredService<IOrderExistenceProbe>().GetType().Name);
        Assert.NotNull(sp.GetRequiredService<LoyaltyExpiryJob>());
        Assert.NotNull(sp.GetRequiredService<LoyaltyOrphanRedemptionJob>());
    }

    // ═══ hết hạn điểm ═══════════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task BR020_D10_expire_that__lo_het_han_ra_but_toan_Expire_AM_dung_DiemDaDao__chay_lan_2_khong_nhan_doi__unique_luoi_2_va_CHECK_dau()
    {
        await DatRuleAsync(expiryDays: 90);
        var khach = await KhachCoDiemAsync(100m);
        await LenhAsync("""
            update "LoyCreditLots" l set "ExpiresAtUtc" = now() - interval '1 day'
            from "LoyAccounts" a where a."Id" = l."AccountId" and a."CustomerId" = $1
            """, khach);
        await DonDepAsync();

        var loi = await ChayHetHanAsync();

        Assert.Equal(0, loi);
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 4""", khach));
        Assert.Equal(-100m, await SoAsync("""select sum("AmountDelta") from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 4""", khach));
        Assert.Equal(0m, await PointsAsync(khach));
        Assert.Equal(0m, await SoAsync("""select coalesce(sum(l."RemainingAmount"), 0) from "LoyCreditLots" l join "LoyAccounts" a on a."Id" = l."AccountId" where a."CustomerId" = $1""", khach));
        Assert.Equal(1, await DemAsync("""select count(*) from "MsgIdempotencyRecords" where "Scope" = 'LoyaltyExpire'"""));

        // Chạy lại CÙNG KỲ (lưới 1: guard thật trả kết quả cũ) ⇒ không nhân đôi.
        Assert.Equal(0, await ChayHetHanAsync());
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 4""", khach));
        Assert.Equal(0m, await PointsAsync(khach));

        // Mất vết guard ⇒ lưới 2 (lô đã về 0 ⇒ không được chọn) vẫn không nhân đôi.
        await DonDepAsync();
        Assert.Equal(0, await ChayHetHanAsync());
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 4""", khach));

        // Lưới 3 (DB): ghi trùng `(Tenant, CreditLot, lotId, Expire)` ⇒ 23505; `Expire` dương ⇒ 23514 (CHECK dấu).
        await using var con = await ha.Nguon.OpenConnectionAsync();
        await using (var tao = new NpgsqlCommand("""create temp table t_dup as select * from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 4 limit 1""", con))
        {
            tao.Parameters.AddWithValue(khach);
            await tao.ExecuteNonQueryAsync();
        }

        await using (var moi = new NpgsqlCommand("""update t_dup set "Id" = gen_random_uuid()""", con))
        {
            await moi.ExecuteNonQueryAsync();
        }

        var trung = await Assert.ThrowsAsync<PostgresException>(async () =>
        {
            await using var c = new NpgsqlCommand("""insert into "LoyLedgerEntries" select * from t_dup""", con);
            await c.ExecuteNonQueryAsync();
        });
        Assert.Equal("23505", trung.SqlState);
        Assert.Equal("UX_LoyLedgerEntries_Tenant_RefType_RefId_EntryType", trung.ConstraintName);

        await using (var doi = new NpgsqlCommand("""update t_dup set "AmountDelta" = 5, "ReferenceId" = gen_random_uuid()::text""", con))
        {
            await doi.ExecuteNonQueryAsync();
        }

        var dau = await Assert.ThrowsAsync<PostgresException>(async () =>
        {
            await using var c = new NpgsqlCommand("""insert into "LoyLedgerEntries" select * from t_dup""", con);
            await c.ExecuteNonQueryAsync();
        });
        Assert.Equal("23514", dau.SqlState);
        Assert.Equal("CK_LoyLedgerEntries_Sign", dau.ConstraintName);
    }

    [Fact]
    public async Task BR020_expire_that__rule_PointExpiryDays_NULL_thi_0_viec__lo_het_han_khong_bi_dong_toi()
    {
        await DatRuleAsync(expiryDays: null);
        var khach = await KhachCoDiemAsync(30m);
        await LenhAsync("""
            update "LoyCreditLots" l set "ExpiresAtUtc" = now() - interval '1 day'
            from "LoyAccounts" a where a."Id" = l."AccountId" and a."CustomerId" = $1
            """, khach);
        await DonDepAsync();

        Assert.Equal(0, await ChayHetHanAsync());

        Assert.Equal(0, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 4""", khach));
        Assert.Equal(30m, await PointsAsync(khach));
        Assert.Equal(0, await DemAsync("""select count(*) from "MsgIdempotencyRecords" where "Scope" = 'LoyaltyExpire'"""));
    }

    // ═══ lô tiêu mồ côi ═════════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task TC34_TC35_orphan_that__BAT__don_KHONG_co_thi_void_OrphanReconcile__don_CO_va_don_XOA_MEM_chi_danh_dau_OrphanCheckedAtUtc()
    {
        await DatRuleAsync(expiryDays: null);
        await DonDepAsync();
        await DatCaiAsync(LoyaltySettingNames.OrphanRedemptionGraceHours, "0");
        await DatCaiAsync(LoyaltySettingNames.OrphanAutoVoidEnabled, "true");
        try
        {
            var khMoCoi = await KhachCoDiemAsync(100m);
            var khCo = await KhachCoDiemAsync(100m);
            var khXoaMem = await KhachCoDiemAsync(100m);
            var donMoCoi = Guid.NewGuid();
            var donCo = Guid.NewGuid();
            var donXoaMem = Guid.NewGuid();
            await ChenDonAsync(donCo, xoaMem: false);
            await ChenDonAsync(donXoaMem, xoaMem: true);
            var moCoi = await TieuAsync(khMoCoi, 40m, donMoCoi);
            var co = await TieuAsync(khCo, 30m, donCo);
            var xoaMem = await TieuAsync(khXoaMem, 20m, donXoaMem);
            Assert.Equal(60m, await PointsAsync(khMoCoi));

            var loi = await ChayMoCoiAsync();

            Assert.Equal(0, loi);
            // TC-35: đơn không có ⇒ void, lý do OrphanReconcile, hoàn điểm + lô.
            Assert.Equal(3, await DemAsync("""select "Status" from "LoyRedemptions" where "Id" = $1""", moCoi.Id)); // Voided = 3
            Assert.Equal("OrphanReconcile", (string?)await ScalarAsync("""select "VoidReason" from "LoyRedemptions" where "Id" = $1""", moCoi.Id));
            Assert.Equal(100m, await PointsAsync(khMoCoi));
            Assert.Equal(1, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 2""", khMoCoi)); // VoidRedeem
            // TC-34: đơn có (kể cả đơn xoá mềm) ⇒ 0 void; `OrphanCheckedAtUtc` ≠ null.
            foreach (var (red, kh, diem) in new[] { (co.Id, khCo, 70m), (xoaMem.Id, khXoaMem, 80m) })
            {
                Assert.Equal(1, await DemAsync("""select "Status" from "LoyRedemptions" where "Id" = $1""", red)); // Applied = 1
                Assert.Equal(1, await DemAsync("""select count(*) from "LoyRedemptions" where "Id" = $1 and "OrphanCheckedAtUtc" is not null""", red));
                Assert.Equal(diem, await PointsAsync(kh));
            }

            Assert.Equal(1, await DemAsync("""select count(*) from "MsgIdempotencyRecords" where "Scope" = 'LoyaltyReconcile'"""));

            // Chạy lại: không void lần 2 (đã Voided, không còn là ứng viên), không đổi gì.
            Assert.Equal(0, await ChayMoCoiAsync());
            Assert.Equal(1, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 2""", khMoCoi));
            Assert.Equal(100m, await PointsAsync(khMoCoi));
        }
        finally
        {
            await DatCaiAsync(LoyaltySettingNames.OrphanAutoVoidEnabled, "false");
            await DatCaiAsync(LoyaltySettingNames.OrphanRedemptionGraceHours, LoyaltySettingNames.OrphanRedemptionGraceHoursMacDinh);
        }
    }

    [Fact]
    public async Task TC37_orphan_that__auto_void_TAT__0_ghi_ke_ca_OrphanCheckedAtUtc_va_vet_idempotency__lo_mo_coi_van_Applied()
    {
        await DatRuleAsync(expiryDays: null);
        await DonDepAsync();
        await DatCaiAsync(LoyaltySettingNames.OrphanRedemptionGraceHours, "0");
        await DatCaiAsync(LoyaltySettingNames.OrphanAutoVoidEnabled, "false");
        try
        {
            var khach = await KhachCoDiemAsync(100m);
            var donCo = Guid.NewGuid();
            await ChenDonAsync(donCo, xoaMem: false);
            var moCoi = await TieuAsync(khach, 40m, Guid.NewGuid());
            var khCo = await KhachCoDiemAsync(100m);
            var co = await TieuAsync(khCo, 10m, donCo);
            var truocBt = await DemAsync("""select count(*) from "LoyLedgerEntries" """);

            Assert.Equal(0, await ChayMoCoiAsync());

            Assert.Equal(1, await DemAsync("""select "Status" from "LoyRedemptions" where "Id" = $1""", moCoi.Id)); // vẫn Applied
            Assert.Equal(0, await DemAsync("""select count(*) from "LoyRedemptions" where "Id" in ($1, $2) and "OrphanCheckedAtUtc" is not null""", moCoi.Id, co.Id));
            Assert.Equal(60m, await PointsAsync(khach));
            Assert.Equal(truocBt, await DemAsync("""select count(*) from "LoyLedgerEntries" """));
            Assert.Equal(0, await DemAsync("""select count(*) from "MsgIdempotencyRecords" where "Scope" = 'LoyaltyReconcile'"""));
        }
        finally
        {
            await DatCaiAsync(LoyaltySettingNames.OrphanRedemptionGraceHours, LoyaltySettingNames.OrphanRedemptionGraceHoursMacDinh);
        }
    }
}
