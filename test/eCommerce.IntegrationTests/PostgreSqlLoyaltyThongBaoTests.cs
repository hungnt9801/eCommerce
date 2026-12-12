using eCommerce.Customers;
using eCommerce.Loyalty;
using eCommerce.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;
using Volo.Abp.Users;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `LOY-001` lát `2c` **lượt ③b** (`N226`, vai `qa`) — **ETO thông báo vào OUTBOX cùng transaction với bút toán** trên hạ tầng THẬT
/// (ABP UoW + EF Core + PostgreSQL 17 + `AbpEventOutbox` thật, Host thật). Một trigger `AFTER INSERT` trên `"AbpEventOutbox"` chép dòng vào
/// `qa_loy_outbox_log` (chỉ có ở DB test; cùng transaction ⇒ ROLLBACK xoá luôn dòng chép) — khuôn `AddressNormalizationTests`.
/// Chứng minh phần unit (bus giả) KHÔNG chứng minh được: ETO thật được ghi vào outbox khi COMMIT và KHÔNG có khi ROLLBACK.
/// </summary>
[Collection("loyalty-host")]
public class PostgreSqlLoyaltyThongBaoTests(LoyaltyHostFixture ha)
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

    private async Task<T> TrongUowAsync<T>(Func<IServiceProvider, Task<T>> viec, bool commit = true, bool transactional = true)
    {
        using var pham = ha.Di.CreateScope();
        var sp = pham.ServiceProvider;
        using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: transactional);
        var kq = await viec(sp);
        if (commit)
        {
            await uow.CompleteAsync();
        }

        return kq;
    }

    private async Task<long> DemAsync(string sql, params object[] thamSo)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        foreach (var t in thamSo)
        {
            cmd.Parameters.AddWithValue(t);
        }

        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    /// <summary>Cài (idempotent) bảng chép + trigger trên outbox — chỉ ở DB test.</summary>
    private async Task CaiLogOutboxAsync()
    {
        const string sql = """
            create table if not exists qa_loy_outbox_log (id bigserial primary key, event_name text not null, data text not null);
            create or replace function qa_loy_log_outbox() returns trigger language plpgsql as $f$
            begin
                insert into qa_loy_outbox_log(event_name, data) values (new."EventName", convert_from(new."EventData", 'UTF8'));
                return null;
            end $f$;
            drop trigger if exists qa_loy_outbox on "AbpEventOutbox";
            create trigger qa_loy_outbox after insert on "AbpEventOutbox" for each row execute function qa_loy_log_outbox();
            """;
        await using var cmd = ha.Nguon.CreateCommand(sql);
        await cmd.ExecuteNonQueryAsync();
    }

    private Task<long> DemEtoAsync(Guid khach, string kieu)
        => DemAsync("select count(*) from qa_loy_outbox_log where event_name like $1 and data ilike $2", "%" + kieu, "%" + khach.ToString() + "%");

    private async Task DatRuleAsync()
    {
        await using (var cmd = ha.Nguon.CreateCommand("""delete from "LoyProgramRules" """))
        {
            await cmd.ExecuteNonQueryAsync();
        }

        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<LoyaltyProgramRule, Guid>>().InsertAsync(
                new LoyaltyProgramRule(Guid.NewGuid(), "qa-tb", 0.0001m, 10m, 50, null, new DateOnly(2026, 1, 1)), autoSave: true);
            return true;
        });
    }

    private async Task<Guid> TaoKhachAsync()
    {
        var id = Guid.NewGuid();
        await TrongUowAsync(async sp =>
        {
            var khach = new Customer(id, "QA ThongBao", $"{id:N}@example.com", "0912345678");
            khach.KichHoat();
            await sp.GetRequiredService<IRepository<Customer, Guid>>().InsertAsync(khach, autoSave: true);
            return true;
        });
        return id;
    }

    private static GhiNhanDiemBanLeInput Input(Guid khach, decimal tienHang, decimal diemSuDung = 0m, Guid? bill = null)
        => new(khach, bill ?? Guid.NewGuid(), tienHang, diemSuDung, 0m, "POS:QA-TB", DateTime.UtcNow);

    [Fact]
    public async Task BR003_ETO_that__A1_COMMIT_ghi_Earned_va_Redeemed_vao_outbox__ROLLBACK_khong_co_ETO_nao_va_khong_co_but_toan()
    {
        await CaiLogOutboxAsync();
        await DatRuleAsync();
        var khach = await TaoKhachAsync();
        var bill1 = Guid.NewGuid();
        await TrongUowAsync(sp => sp.GetRequiredService<ILoyaltyEarnGateway>().GhiNhanDiemHoaDonBanLeAsync(Input(khach, 1_000_000m, bill: bill1))); // +100
        Assert.Equal(1, await DemEtoAsync(khach, "LoyaltyPointsEarnedEto"));
        Assert.Equal(0, await DemEtoAsync(khach, "LoyaltyPointsRedeemedEto"));
        Assert.Equal(1, await DemAsync("select count(*) from qa_loy_outbox_log where data ilike $1", "%" + bill1 + "%")); // OrderId == RetailBillId
        var butToanTruoc = await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1""", khach);

        // ROLLBACK: A1 đủ cả tiêu và tích rồi KHÔNG commit ⇒ 0 ETO mới, 0 bút toán mới.
        await TrongUowAsync(sp => sp.GetRequiredService<ILoyaltyEarnGateway>().GhiNhanDiemHoaDonBanLeAsync(Input(khach, 500_000m, diemSuDung: 30m)), commit: false);
        Assert.Equal(1, await DemEtoAsync(khach, "LoyaltyPointsEarnedEto"));
        Assert.Equal(0, await DemEtoAsync(khach, "LoyaltyPointsRedeemedEto"));
        Assert.Equal(butToanTruoc, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1""", khach));

        // COMMIT: cùng lời gọi, lần này commit ⇒ +1 Redeemed +1 Earned trong outbox, +2 bút toán.
        await TrongUowAsync(sp => sp.GetRequiredService<ILoyaltyEarnGateway>().GhiNhanDiemHoaDonBanLeAsync(Input(khach, 500_000m, diemSuDung: 30m)));
        Assert.Equal(2, await DemEtoAsync(khach, "LoyaltyPointsEarnedEto"));
        Assert.Equal(1, await DemEtoAsync(khach, "LoyaltyPointsRedeemedEto"));
        Assert.Equal(butToanTruoc + 2, await DemAsync("""select count(*) from "LoyLedgerEntries" where "CustomerId" = $1""", khach));
    }

    [Fact]
    public async Task BR004_ETO_that__HTTP_redeem_Applied_ghi_Redeemed_vao_outbox__void_ghi_Reversed_VoidRedeem__adjust_cong_Earned()
    {
        await CaiLogOutboxAsync();
        await DatRuleAsync();
        var khach = await TaoKhachAsync();

        var yc = await TrongUowAsync(sp => ActivatorUtilities.CreateInstance<LoyaltyAdjustmentWriter>(sp, new NguoiCoDinh(NguoiTao) as ICurrentUser)
            .AdjustAsync(new AdjustPointsDto { CustomerId = khach, Amount = 100m, Reason = "qa", TicketId = "TB-" + Guid.NewGuid().ToString("N")[..10] }), transactional: false);
        Assert.Equal(0, await DemEtoAsync(khach, "LoyaltyPointsEarnedEto")); // PendingApproval ⇒ chưa ETO
        await TrongUowAsync(sp => ActivatorUtilities.CreateInstance<LoyaltyAdjustmentWriter>(sp, new NguoiCoDinh(Guid.NewGuid()) as ICurrentUser).ApproveAsync(yc.Id));
        Assert.Equal(1, await DemEtoAsync(khach, "LoyaltyPointsEarnedEto"));

        var don = Guid.NewGuid();
        var tieu = await TrongUowAsync(sp => ActivatorUtilities.CreateInstance<LoyaltyRedemptionWriter>(sp, new HeaderCoDinh("tb-" + Guid.NewGuid().ToString("N")))
            .RedeemAsync(new RedeemPointsDto { CustomerId = khach, OrderId = don, Amount = 40m, Currency = "VND" }), transactional: false);
        Assert.Equal(1, await DemEtoAsync(khach, "LoyaltyPointsRedeemedEto"));
        Assert.Equal(1, await DemAsync("select count(*) from qa_loy_outbox_log where event_name like '%LoyaltyPointsRedeemedEto' and data ilike $1", "%" + don + "%"));

        await TrongUowAsync(sp => ActivatorUtilities.CreateInstance<LoyaltyRedemptionWriter>(sp, new HeaderCoDinh(null))
            .VoidAsync(tieu.Id, new VoidRedeemDto { Reason = "qa huy" }));
        Assert.Equal(1, await DemAsync("select count(*) from qa_loy_outbox_log where event_name like '%LoyaltyPointsReversedEto' and data ilike $1 and data like '%VoidRedeem%'", "%" + khach + "%"));
    }
}
