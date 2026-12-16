using eCommerce.Customers;
using eCommerce.Loyalty;
using eCommerce.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;
using Volo.Abp.Users;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `LOY-001` lát `2c` **lượt ②** (`N225`, vai `qa`) — **5 method GHI trên hạ tầng THẬT** (ABP UoW + EF Core + PostgreSQL 17 + Redis 7 + `IIdempotencyGuard` thật):
/// `redeem` idempotent (phát lại / xung đột payload), `void` hoàn lô + `0010`, `adjust` → `approve` → `Applied` đúng 1 `Adjust`, adjust âm kẹp (`D-494`),
/// `reject` rồi `approve` ⇒ `0016`, và **`TC-20`/`TC-25`** (hai request song song cùng khách). Writer do test dựng bằng `ActivatorUtilities` (đường
/// DI thật; quyền/HTTP ở `PostgreSqlLoyaltyHttpGhiTests`).
/// </summary>
[Collection("loyalty-host")]
public class PostgreSqlLoyaltyGhiTests(LoyaltyHostFixture ha)
{
    private sealed class HeaderCoDinh(string? khoa) : ILoyaltyIdempotencyKeyAccessor
    {
        public string? LayIdempotencyKey() => khoa;
    }

    private sealed class NguoiCoDinh(Guid? id) : ICurrentUser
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

    private static readonly Guid NguoiTao = Guid.NewGuid();

    private async Task<T> TrongUowAsync<T>(Func<IServiceProvider, Task<T>> viec, bool transactional = true)
    {
        using var pham = ha.Di.CreateScope();
        var sp = pham.ServiceProvider;
        using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: transactional);
        var kq = await viec(sp);
        await uow.CompleteAsync();
        return kq;
    }

    /// <summary>`redeem`/`adjust` chạy ngoài giao dịch (như `[UnitOfWork(isTransactional: false)]` của app service); phần còn lại trong giao dịch.</summary>
    private Task<LoyaltyRedemptionDto> TieuAsync(string? khoa, RedeemPointsDto input)
        => TrongUowAsync(sp => ActivatorUtilities.CreateInstance<LoyaltyRedemptionWriter>(sp, new HeaderCoDinh(khoa)).RedeemAsync(input), transactional: false);

    private Task<LoyaltyRedemptionDto> HuyTieuAsync(Guid id, string? lyDo)
        => TrongUowAsync(sp => ActivatorUtilities.CreateInstance<LoyaltyRedemptionWriter>(sp, new HeaderCoDinh(null)).VoidAsync(id, new VoidRedeemDto { Reason = lyDo }));

    private Task<LoyaltyAdjustmentRequestDto> DieuChinhAsync(AdjustPointsDto input, Guid? nguoi = null)
        => TrongUowAsync(sp => ActivatorUtilities.CreateInstance<LoyaltyAdjustmentWriter>(sp, new NguoiCoDinh(nguoi ?? NguoiTao) as ICurrentUser).AdjustAsync(input), transactional: false);

    private Task<LoyaltyAdjustmentRequestDto> DuyetAsync(Guid id, Guid? nguoi = null)
        => TrongUowAsync(sp => ActivatorUtilities.CreateInstance<LoyaltyAdjustmentWriter>(sp, new NguoiCoDinh(nguoi ?? Guid.NewGuid()) as ICurrentUser).ApproveAsync(id));

    private Task<LoyaltyAdjustmentRequestDto> TuChoiAsync(Guid id, string lyDo)
        => TrongUowAsync(sp => ActivatorUtilities.CreateInstance<LoyaltyAdjustmentWriter>(sp, new NguoiCoDinh(Guid.NewGuid()) as ICurrentUser).RejectAsync(id, new RejectAdjustmentDto { Reason = lyDo }));

    private async Task<long> DemAsync(string sql, params object[] thamSo)
        => Convert.ToInt64(await ScalarAsync(sql, thamSo));

    private async Task<decimal> SoAsync(string sql, params object[] thamSo)
        => Convert.ToDecimal(await ScalarAsync(sql, thamSo) is DBNull or null ? 0m : await ScalarAsync(sql, thamSo));

    private async Task<object?> ScalarAsync(string sql, params object[] thamSo)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        foreach (var t in thamSo)
        {
            cmd.Parameters.AddWithValue(t);
        }

        return await cmd.ExecuteScalarAsync();
    }

    private async Task DatRuleAsync()
    {
        await using (var cmd = ha.Nguon.CreateCommand("""delete from "LoyProgramRules" """))
        {
            await cmd.ExecuteNonQueryAsync();
        }

        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<LoyaltyProgramRule, Guid>>().InsertAsync(
                new LoyaltyProgramRule(Guid.NewGuid(), "qa-ghi", 0.0001m, 10m, 50, null, new DateOnly(2026, 1, 1)), autoSave: true);
            return true;
        });
    }

    private async Task<Guid> TaoKhachAsync()
    {
        var id = Guid.NewGuid();
        await TrongUowAsync(async sp =>
        {
            var khach = new Customer(id, "QA Ghi", $"{id:N}@example.com", "0912345678");
            khach.KichHoat();
            await sp.GetRequiredService<IRepository<Customer, Guid>>().InsertAsync(khach, autoSave: true);
            return true;
        });
        return id;
    }

    /// <summary>Cấp điểm thật cho khách: `adjust` (+n) rồi `approve` ⇒ có account, bút toán `Adjust`, lô, `Customer.Points` = n.</summary>
    private async Task<Guid> KhachCoDiemAsync(decimal diem)
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync();
        var yc = await DieuChinhAsync(new AdjustPointsDto { CustomerId = khach, Amount = diem, Reason = "cap diem qa", TicketId = "CAP-" + Guid.NewGuid().ToString("N")[..10] });
        await DuyetAsync(yc.Id);
        return khach;
    }

    private Task<decimal> PointsAsync(Guid khach) => SoAsync("""select "Points" from "CusCustomers" where "Id" = $1""", khach);

    private Task<decimal> TongLoAsync(Guid khach)
        => SoAsync("""select coalesce(sum(l."RemainingAmount"), 0) from "LoyCreditLots" l join "LoyAccounts" a on a."Id" = l."AccountId" where a."CustomerId" = $1""", khach);

    private static RedeemPointsDto Dto(Guid khach, decimal amount, Guid? order = null)
        => new() { CustomerId = khach, OrderId = order ?? Guid.NewGuid(), Amount = amount, Currency = "VND" };

    // ═══ adjust → approve ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task BR024_TC39_adjust_that__nguong_trong_PendingApproval_roi_approve_Applied_DUNG_1_Adjust_va_duyet_lai_0016()
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync();

        var yc = await DieuChinhAsync(new AdjustPointsDto { CustomerId = khach, Amount = 25m, Reason = "qa", TicketId = "TK-" + Guid.NewGuid().ToString("N")[..10] });
        Assert.Equal("PendingApproval", yc.Status);
        Assert.Equal(0, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 5""", khach));
        Assert.Equal(0m, await PointsAsync(khach));

        var duyet = await DuyetAsync(yc.Id);

        Assert.Equal("Applied", duyet.Status);
        Assert.Equal(25m, await PointsAsync(khach));
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 5""", khach));
        Assert.Equal(25m, await TongLoAsync(khach));
        var loi = await Assert.ThrowsAsync<BusinessException>(() => DuyetAsync(yc.Id));
        Assert.Equal(LoyaltyErrorCodes.InvalidAdjustmentTransition, loi.Code);
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 5""", khach));
        Assert.Equal(25m, await PointsAsync(khach));
    }

    [Fact]
    public async Task D494_BR017_adjust_am_that__Points_10_adjust_tru_30_thi_AmountDelta_am_10_Points_0_tong_lo_0__Points_0_thi_Applied_0_but_toan()
    {
        var khach = await KhachCoDiemAsync(10m);

        var yc = await DieuChinhAsync(new AdjustPointsDto { CustomerId = khach, Amount = -30m, Reason = "qa", TicketId = "AM-" + Guid.NewGuid().ToString("N")[..10] });
        Assert.Equal("Applied", (await DuyetAsync(yc.Id)).Status);

        Assert.Equal(0m, await PointsAsync(khach));
        Assert.Equal(0m, await TongLoAsync(khach));
        Assert.Equal(-10m, await SoAsync("""select coalesce(sum("AmountDelta"),0) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 5 and "AmountDelta" < 0""", khach));

        // Points = 0 rồi ⇒ điều chỉnh âm tiếp: vẫn Applied, 0 bút toán Adjust ÂM mới.
        var truoc = await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1""", khach);
        var yc2 = await DieuChinhAsync(new AdjustPointsDto { CustomerId = khach, Amount = -5m, Reason = "qa", TicketId = "AM2-" + Guid.NewGuid().ToString("N")[..10] });
        var kq2 = await DuyetAsync(yc2.Id);
        Assert.Equal("Applied", kq2.Status);
        Assert.Equal(truoc, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1""", khach));
        Assert.Equal(0m, await PointsAsync(khach));
    }

    [Fact]
    public async Task BR024_reject_that__Rejected_0_but_toan_roi_approve_0016_va_reject_lai_0016()
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync();
        var yc = await DieuChinhAsync(new AdjustPointsDto { CustomerId = khach, Amount = 9m, Reason = "qa", TicketId = "RJ-" + Guid.NewGuid().ToString("N")[..10] });

        var kq = await TuChoiAsync(yc.Id, "sai phieu");

        Assert.Equal("Rejected", kq.Status);
        Assert.Equal(0m, await PointsAsync(khach));
        Assert.Equal(0, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 5""", khach));
        Assert.Equal(LoyaltyErrorCodes.InvalidAdjustmentTransition, (await Assert.ThrowsAsync<BusinessException>(() => DuyetAsync(yc.Id))).Code);
        Assert.Equal(LoyaltyErrorCodes.InvalidAdjustmentTransition, (await Assert.ThrowsAsync<BusinessException>(() => TuChoiAsync(yc.Id, "lai"))).Code);
    }

    [Fact]
    public async Task BR012_adjust_that__cung_ticket_phat_lai_cung_Id_khac_payload_Messaging_0001_1_yeu_cau()
    {
        await DatRuleAsync();
        var khach = await TaoKhachAsync();
        var phieu = "ID-" + Guid.NewGuid().ToString("N")[..10];
        var dto = new AdjustPointsDto { CustomerId = khach, Amount = 5m, Reason = "qa", TicketId = phieu };

        var a = await DieuChinhAsync(dto);
        var lai = await DieuChinhAsync(dto);
        var loi = await Assert.ThrowsAsync<BusinessException>(() => DieuChinhAsync(new AdjustPointsDto { CustomerId = khach, Amount = 6m, Reason = "qa", TicketId = phieu }));

        Assert.Equal(a.Id, lai.Id);
        Assert.Equal(MessagingErrorCodes.PayloadConflict, loi.Code);
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyAdjustmentRequests" where "CustomerId" = $1""", khach));
    }

    // ═══ redeem / void ═════════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task BR012_BR013_redeem_that__phat_lai_cung_khoa_1_Redeem_khac_payload_Messaging_0001_thieu_header_0006()
    {
        var khach = await KhachCoDiemAsync(100m);
        var khoa = "rd-" + Guid.NewGuid().ToString("N");
        var dto = Dto(khach, 40m);

        var lan1 = await TieuAsync(khoa, dto);
        var lan2 = await TieuAsync(khoa, dto);
        var xungDot = await Assert.ThrowsAsync<BusinessException>(() => TieuAsync(khoa, Dto(khach, 41m, dto.OrderId)));
        var thieu = await Assert.ThrowsAsync<BusinessException>(() => TieuAsync(null, Dto(khach, 1m)));

        Assert.Equal((lan1.Id, "Applied", 60m), (lan2.Id, lan1.Status, lan1.BalanceAfter));
        Assert.Equal(MessagingErrorCodes.PayloadConflict, xungDot.Code);
        Assert.Equal(LoyaltyErrorCodes.MissingIdempotencyKey, thieu.Code);
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 1""", khach));
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyRedemptions" where "CustomerId" = $1""", khach));
        Assert.Equal(60m, await PointsAsync(khach));
        Assert.Equal(60m, await TongLoAsync(khach));
    }

    [Fact]
    public async Task D500_ii_redeem_that__amount_0_va_am_0003_vuot_kha_dung_dung_0_01_0001_khong_ghi_gi()
    {
        var khach = await KhachCoDiemAsync(100m);

        foreach (var (amount, ma) in new[] { (0m, "eCommerce:Loyalty:0003"), (-1m, "eCommerce:Loyalty:0003"), (100.01m, "eCommerce:Loyalty:0001") })
        {
            var loi = await Assert.ThrowsAsync<BusinessException>(() => TieuAsync("k-" + Guid.NewGuid().ToString("N"), Dto(khach, amount)));
            Assert.Equal(ma, loi.Code);
        }

        Assert.Equal(0, await DemAsync("""select count(*) from "LoyRedemptions" where "CustomerId" = $1""", khach));
        Assert.Equal(100m, await PointsAsync(khach));
        Assert.Equal(100m, await TongLoAsync(khach));
    }

    [Fact]
    public async Task BR016_TC26_void_that__hoan_diem_va_lo_VoidRedeem_duong_Redeem_goc_con__lan_2_0010__phat_lai_redeem_thay_Voided()
    {
        var khach = await KhachCoDiemAsync(100m);
        var khoa = "vd-" + Guid.NewGuid().ToString("N");
        var dto = Dto(khach, 70m);
        var tieu = await TieuAsync(khoa, dto);
        Assert.Equal(30m, await PointsAsync(khach));

        var kq = await HuyTieuAsync(tieu.Id, "huy don");

        Assert.Equal("Voided", kq.Status);
        Assert.Equal(100m, await PointsAsync(khach));
        Assert.Equal(100m, await TongLoAsync(khach));
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 1""", khach)); // Redeem gốc còn (0 DELETE)
        Assert.Equal(70m, await SoAsync("""select "AmountDelta" from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 2""", khach));

        var loi = await Assert.ThrowsAsync<BusinessException>(() => HuyTieuAsync(tieu.Id, "lan 2"));
        Assert.Equal(LoyaltyErrorCodes.InvalidRedemptionTransition, loi.Code);
        Assert.Equal(100m, await PointsAsync(khach));
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 2""", khach));

        var phatLai = await TieuAsync(khoa, dto);
        Assert.Equal(("Voided", tieu.Id), (phatLai.Status, phatLai.Id));
    }

    // ═══ TC-20 / TC-25 — song song ═════════════════════════════════════════════════════════════════

    [Fact]
    public async Task TC25_redeem_that__2_request_song_song_cung_khach_KHAC_khoa_moi_cai_60_tren_100__khong_am_khong_vuot_tong_tieu()
    {
        var khach = await KhachCoDiemAsync(100m);

        var kq = await Task.WhenAll(
            Thu(() => TieuAsync("sp-a-" + Guid.NewGuid().ToString("N"), Dto(khach, 60m))),
            Thu(() => TieuAsync("sp-b-" + Guid.NewGuid().ToString("N"), Dto(khach, 60m))));

        var thang = kq.Count(x => x.Loi is null);
        var thua = kq.Where(x => x.Loi is not null).Select(x => x.Loi!.Code).ToArray();
        Assert.Equal(1, thang);
        Assert.All(thua, ma => Assert.Contains(ma, new[] { LoyaltyErrorCodes.InsufficientPoints, LoyaltyErrorCodes.ConcurrencyConflict }));
        Assert.Equal(40m, await PointsAsync(khach));
        Assert.Equal(40m, await TongLoAsync(khach));
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyRedemptions" where "CustomerId" = $1 and "Status" = 1""", khach));
        Assert.Equal(60m, await SoAsync("""select coalesce(sum(c."Amount"),0) from "LoyConsumptions" c join "LoyRedemptions" r on r."Id" = c."RedemptionId" where r."CustomerId" = $1""", khach));
    }

    [Fact]
    public async Task TC20_redeem_that__2_request_song_song_CUNG_khoa_CUNG_payload_chi_1_lan_tru_diem_ben_con_lai_phat_lai_hoac_Messaging_0002_hoac_0005()
    {
        var khach = await KhachCoDiemAsync(100m);
        var khoa = "sp-cung-" + Guid.NewGuid().ToString("N");
        var dto = Dto(khach, 30m);

        var kq = await Task.WhenAll(Thu(() => TieuAsync(khoa, dto)), Thu(() => TieuAsync(khoa, dto)));

        Assert.Contains(kq, x => x.Loi is null);
        Assert.All(kq.Where(x => x.Loi is not null), x => Assert.Contains(x.Loi!.Code, new[] { "eCommerce:Messaging:0002", LoyaltyErrorCodes.ConcurrencyConflict }));
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyRedemptions" where "CustomerId" = $1""", khach));
        Assert.Equal(70m, await PointsAsync(khach));
        Assert.Equal(70m, await TongLoAsync(khach));
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1 and "EntryType" = 1""", khach));
    }

    private static async Task<(LoyaltyRedemptionDto? Dto, BusinessException? Loi)> Thu(Func<Task<LoyaltyRedemptionDto>> viec)
    {
        try
        {
            return (await viec(), null);
        }
        catch (BusinessException ex)
        {
            return (null, ex);
        }
    }
}
