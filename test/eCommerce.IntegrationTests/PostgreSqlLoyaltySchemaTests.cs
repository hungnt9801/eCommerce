using eCommerce.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Volo.Abp.Auditing;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Volo.Abp.Timing;
using Volo.Abp.Users;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `LOY-001` (`W31-2a-2`) — hàng rào DB của **7 bảng `Loy*`** chỉ chứng minh được trên **PostgreSQL 17 thật**
/// (schema áp từ `Assets/schema.sql`, **sinh lại từ chính migration** `20261212003706_Added_Loyalty_Points`).
///
/// 🚨 VÌ SAO: EF không mô hình hoá `NULLS NOT DISTINCT`, `EXCLUDE USING gist` lẫn trigger — migration viết SQL thô.
/// Mất bước SQL thô ⇒ unique mất tác dụng IM LẶNG khi `TenantId` NULL (host), khung rule giao nhau lọt, sổ cái sửa được.
///
/// 📌 Phủ: `TC-21` (trigger append-only), `BR-004`, `BR-008` lớp 2 (unique ledger `TenantId NULL`), `BR-001` (CK dấu),
/// `BR-015` (EXCLUDE khung rule), `BR-014` + `D-498` (token đồng thời `ConcurrencyStamp` / `xmin` — 2 DbContext).
/// Mọi lệnh **tham số**. Dùng container Testcontainers riêng của fixture — KHÔNG đụng DB `ecommerce` dev.
/// </summary>
[Collection("postgres")]
public class PostgreSqlLoyaltySchemaTests
{
    private const string MigrationId = "20261212003706_Added_Loyalty_Points";

    /// <summary>Migration thứ hai của WP-31 (`D-503` Q2) — chỉ thêm unique ticket điều chỉnh (expand-only).</summary>
    private const string MigrationTicketId = "Added_LoyAdjustmentRequests_Ticket_Unique";

    private static readonly string[] BaBangUnique =
    {
        "UX_LoyAccounts_TenantId_CustomerId",
        "UX_LoyAdjustmentRequests_TenantId_CustomerId_TicketId",
        "UX_LoyConsumptions_RedemptionId_CreditLotId",
        "UX_LoyCreditLots_SourceLedgerEntryId",
        "UX_LoyLedgerEntries_Tenant_RefType_RefId_EntryType",
        "UX_LoyRedemptions_TenantId_IdempotencyKey",
        "UX_LoyRedemptions_TenantId_OrderId",
        "UX_LoyRedemptions_TenantId_RetailBillId"
    };

    private readonly PostgreSqlSchemaFixture _fixture;

    public PostgreSqlLoyaltySchemaTests(PostgreSqlSchemaFixture fixture)
    {
        _fixture = fixture;
    }

    // ── tiện ích ─────────────────────────────────────────────────────────────

    private async Task<long> DemAsync(string sql, params object?[] thamSo)
    {
        await using var cmd = _fixture.DataSource.CreateCommand(sql);
        foreach (var t in thamSo)
            cmd.Parameters.AddWithValue(t!);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    private async Task<List<string>> DanhSachAsync(string sql, params object?[] thamSo)
    {
        await using var cmd = _fixture.DataSource.CreateCommand(sql);
        foreach (var t in thamSo)
            cmd.Parameters.AddWithValue(t!);
        var ds = new List<string>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            ds.Add(r.GetString(0));
        return ds;
    }

    private async Task<string> SqlStateKhiChayAsync(string sql, params (string Ten, object? GiaTri)[] thamSo)
    {
        await using var cmd = _fixture.DataSource.CreateCommand(sql);
        foreach (var (ten, giaTri) in thamSo)
            cmd.Parameters.AddWithValue(ten, giaTri ?? DBNull.Value);
        var ex = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync());
        return ex.SqlState;
    }

    private async Task ChayAsync(string sql, params (string Ten, object? GiaTri)[] thamSo)
    {
        await using var cmd = _fixture.DataSource.CreateCommand(sql);
        foreach (var (ten, giaTri) in thamSo)
            cmd.Parameters.AddWithValue(ten, giaTri ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync();
    }

    private const string ChenLedger = """
        insert into "LoyLedgerEntries"
          ("Id","TenantId","AccountId","CustomerId","EntryType","AmountDelta","BalanceAfter","ReferenceType","ReferenceId",
           "OccurredAtUtc","ExtraProperties","ConcurrencyStamp","CreationTime")
        values (@id,@tenant,@acc,@cus,@type,@delta,0,@rt,@rid,now(),'{}','x',now())
        """;

    private Task<string> ChenLedgerLoiAsync(Guid? tenant, int type, decimal delta, string rt, string rid)
        => SqlStateKhiChayAsync(ChenLedger, ("id", Guid.NewGuid()), ("tenant", tenant), ("acc", Guid.NewGuid()), ("cus", Guid.NewGuid()),
            ("type", type), ("delta", delta), ("rt", rt), ("rid", rid));

    private Task ChenLedgerOkAsync(Guid? tenant, Guid id, int type, decimal delta, string rt, string rid)
        => ChayAsync(ChenLedger, ("id", id), ("tenant", tenant), ("acc", Guid.NewGuid()), ("cus", Guid.NewGuid()),
            ("type", type), ("delta", delta), ("rt", rt), ("rid", rid));

    private static string Rid() => Guid.NewGuid().ToString("D");

    // ── migration + tên index ────────────────────────────────────────────────

    [Fact]
    public async Task Migration_Added_Loyalty_Points_da_ap_va_co_7_bang()
    {
        Assert.Equal(1, await DemAsync("""select count(*) from "__EFMigrationsHistory" where "MigrationId" = $1""", MigrationId));

        var bang = await DanhSachAsync("""
            select table_name from information_schema.tables
            where table_schema = 'public' and table_name like 'Loy%' order by table_name
            """);
        Assert.Equal(
            new[] { "LoyAccounts", "LoyAdjustmentRequests", "LoyConsumptions", "LoyCreditLots", "LoyLedgerEntries", "LoyProgramRules", "LoyRedemptions" },
            bang);
    }

    /// <summary>`D-503` Q2: `schema.sql` (DB integration KHÔNG áp migration) phải có dòng lịch sử của migration thứ hai — thiếu ⇒ DB test thiếu index ticket.</summary>
    [Fact]
    public async Task Migration_Added_LoyAdjustmentRequests_Ticket_Unique_co_trong_schema_va_lich_su()
    {
        Assert.Equal(1, await DemAsync("""select count(*) from "__EFMigrationsHistory" where "MigrationId" like $1""", "%_" + MigrationTicketId));
    }

    /// <summary>arch §4: đúng 8 unique index đích danh (7 + unique ticket của migration thứ hai, `D-503` Q2) + 1 EXCLUDE `EX_LoyProgramRules_Tenant_Window` (D-497/BR-004).</summary>
    [Fact]
    public async Task Co_dung_8_unique_va_1_exclude_dich_danh()
    {
        var unique = await DanhSachAsync("""
            select i.relname from pg_index x
            join pg_class i on i.oid = x.indexrelid
            join pg_class t on t.oid = x.indrelid
            where t.relname like 'Loy%' and x.indisunique and not x.indisprimary and x.indexrelid not in
                  (select conindid from pg_constraint where contype = 'x')
            order by i.relname
            """);
        Assert.Equal(BaBangUnique.OrderBy(x => x, StringComparer.Ordinal), unique.OrderBy(x => x, StringComparer.Ordinal));

        var exclude = await DanhSachAsync("""
            select c.conname from pg_constraint c join pg_class t on t.oid = c.conrelid
            where c.contype = 'x' and t.relname like 'Loy%'
            """);
        Assert.Equal(new[] { "EX_LoyProgramRules_Tenant_Window" }, exclude);
    }

    /// <summary>`NULLS NOT DISTINCT`: đúng 6 unique (Accounts, Ledger, 3 Redemptions, ticket điều chỉnh) = true; Consumptions + CreditLots = false.</summary>
    [Theory]
    [InlineData("UX_LoyAccounts_TenantId_CustomerId", true)]
    [InlineData("UX_LoyLedgerEntries_Tenant_RefType_RefId_EntryType", true)]
    [InlineData("UX_LoyRedemptions_TenantId_IdempotencyKey", true)]
    [InlineData("UX_LoyRedemptions_TenantId_OrderId", true)]
    [InlineData("UX_LoyRedemptions_TenantId_RetailBillId", true)]
    [InlineData("UX_LoyAdjustmentRequests_TenantId_CustomerId_TicketId", true)]
    [InlineData("UX_LoyConsumptions_RedemptionId_CreditLotId", false)]
    [InlineData("UX_LoyCreditLots_SourceLedgerEntryId", false)]
    public async Task Unique_index_co_dung_NULLS_NOT_DISTINCT(string ten, bool mong)
    {
        await using var cmd = _fixture.DataSource.CreateCommand(
            """select x.indnullsnotdistinct from pg_index x join pg_class i on i.oid = x.indexrelid where i.relname = $1""");
        cmd.Parameters.AddWithValue(ten);
        var v = await cmd.ExecuteScalarAsync();

        Assert.NotNull(v); // điểm đo có tồn tại
        Assert.Equal(mong, (bool)v!);
    }

    // ── TC-21: trigger append-only ───────────────────────────────────────────

    [Fact]
    public async Task TC21_UPDATE_va_DELETE_thuan_tren_LoyLedgerEntries_bi_trigger_chan()
    {
        var id = Guid.NewGuid();
        await ChenLedgerOkAsync(null, id, 0, 5m, "Order", Rid());

        var upd = await SqlStateKhiChayAsync("""update "LoyLedgerEntries" set "AmountDelta" = 9 where "Id" = @id""", ("id", id));
        var del = await SqlStateKhiChayAsync("""delete from "LoyLedgerEntries" where "Id" = @id""", ("id", id));

        Assert.Equal("23001", upd); // restrict_violation — RAISE EXCEPTION của trigger LoyLedgerEntries_AppendOnly
        Assert.Equal("23001", del);
        Assert.Equal(5m, Convert.ToDecimal(await ScalarAsync("""select "AmountDelta" from "LoyLedgerEntries" where "Id" = $1""", id)));
    }

    private async Task<object?> ScalarAsync(string sql, params object[] thamSo)
    {
        await using var cmd = _fixture.DataSource.CreateCommand(sql);
        foreach (var t in thamSo)
            cmd.Parameters.AddWithValue(t);
        return await cmd.ExecuteScalarAsync();
    }

    // ── BR-008 lớp 2: unique ledger khi TenantId NULL ────────────────────────

    [Fact]
    public async Task Unique_ledger_chan_trung_ca_khi_TenantId_NULL_nhung_cho_EntryType_khac()
    {
        var rid = Rid();
        await ChenLedgerOkAsync(null, Guid.NewGuid(), 0, 5m, "Order", rid);

        Assert.Equal("23505", await ChenLedgerLoiAsync(null, 0, 7m, "Order", rid)); // cùng (NULL, Order, rid, Earn)
        await ChenLedgerOkAsync(null, Guid.NewGuid(), 3, -5m, "Order", rid);         // Reversal cùng đơn ⇒ hợp lệ (ca đối chứng)
        await ChenLedgerOkAsync(null, Guid.NewGuid(), 0, 5m, "OrderReturn", rid);    // khác ReferenceType ⇒ hợp lệ
    }

    [Fact]
    public async Task Unique_Accounts_va_Redemptions_chan_trung_khi_TenantId_NULL()
    {
        var kh = Guid.NewGuid();
        const string chenAcc = """
            insert into "LoyAccounts" ("Id","TenantId","CustomerId","Status","ExtraProperties","ConcurrencyStamp","CreationTime")
            values (@id, null, @cus, 0, '{}', 'x', now())
            """;
        await ChayAsync(chenAcc, ("id", Guid.NewGuid()), ("cus", kh));
        Assert.Equal("23505", await SqlStateKhiChayAsync(chenAcc, ("id", Guid.NewGuid()), ("cus", kh)));

        const string chenRed = """
            insert into "LoyRedemptions" ("Id","TenantId","AccountId","CustomerId","Amount","Status","IdempotencyKey","OrderId","RetailBillId",
                "AppliedAtUtc","BalanceAfter","ExtraProperties","ConcurrencyStamp","CreationTime")
            values (@id, null, @acc, @cus, 5, 1, @key, @ord, null, now(), 0, '{}', 'x', now())
            """;
        var ord = Guid.NewGuid();
        await ChayAsync(chenRed, ("id", Guid.NewGuid()), ("acc", Guid.NewGuid()), ("cus", kh), ("key", "k-1"), ("ord", ord));
        Assert.Equal("23505", await SqlStateKhiChayAsync(chenRed, ("id", Guid.NewGuid()), ("acc", Guid.NewGuid()), ("cus", kh), ("key", "k-1"), ("ord", Guid.NewGuid())));
        Assert.Equal("23505", await SqlStateKhiChayAsync(chenRed, ("id", Guid.NewGuid()), ("acc", Guid.NewGuid()), ("cus", kh), ("key", "k-2"), ("ord", ord)));
    }

    // ── CK dấu (BR-001) ──────────────────────────────────────────────────────

    [Theory]
    [InlineData(1, 5)]    // Redeem dương
    [InlineData(0, -5)]   // Earn âm
    [InlineData(0, 0)]    // Earn 0
    [InlineData(4, 1)]    // Expire dương
    [InlineData(3, 1)]    // Reversal dương
    [InlineData(5, 0)]    // Adjust 0
    [InlineData(9, 5)]    // EntryType ngoài dải
    public async Task CK_dau_AmountDelta_chan_dau_sai_23514(int type, double delta)
        => Assert.Equal("23514", await ChenLedgerLoiAsync(null, type, (decimal)delta, "Order", Rid()));

    [Theory]
    [InlineData(1, -5)]
    [InlineData(2, 5)]
    [InlineData(3, 0)]    // ca kẹp 0 (D-167)
    [InlineData(4, -5)]
    [InlineData(5, -5)]
    public async Task CK_dau_AmountDelta_cho_dau_dung_lot(int type, double delta)
        => await ChenLedgerOkAsync(null, Guid.NewGuid(), type, (decimal)delta, "Order", Rid());

    // ── EXCLUDE khung rule (BR-015) ──────────────────────────────────────────

    private const string ChenRule = """
        insert into "LoyProgramRules"
          ("Id","TenantId","Name","EarningRate","MinRedeemAmount","MaxRedeemPercentOfOrder","PointExpiryDays","EffectiveFrom","EffectiveTo","IsActive",
           "ExtraProperties","ConcurrencyStamp","CreationTime")
        values (@id,@tenant,'r',0.0001,10,50,null,@from,@to,@active,'{}','x',now())
        """;

    private static (string, object?)[] Rule(Guid? tenant, DateOnly from, DateOnly? to, bool active = true)
        => new (string, object?)[] { ("id", Guid.NewGuid()), ("tenant", tenant), ("from", from), ("to", to), ("active", active) };

    [Fact]
    public async Task EXCLUDE_chan_khung_rule_giao_nhau_ke_ca_TenantId_NULL()
    {
        // Mỗi ca dùng tenant riêng hoặc NULL: NULL phải bị chặn như một giá trị (COALESCE).
        await ChayAsync(ChenRule, Rule(null, new DateOnly(2030, 1, 1), new DateOnly(2030, 6, 1)));

        var giao = await SqlStateKhiChayAsync(ChenRule, Rule(null, new DateOnly(2030, 3, 1), null));
        Assert.Equal("23P01", giao); // exclusion_violation

        // Đối chứng: liền kề [From,To) KHÔNG giao; rule không hiệu lực không bị chặn; tenant khác không bị chặn.
        await ChayAsync(ChenRule, Rule(null, new DateOnly(2030, 6, 1), new DateOnly(2030, 9, 1)));
        await ChayAsync(ChenRule, Rule(null, new DateOnly(2030, 2, 1), new DateOnly(2030, 4, 1), active: false));
        await ChayAsync(ChenRule, Rule(Guid.NewGuid(), new DateOnly(2030, 3, 1), null));
    }

    [Fact]
    public async Task EXCLUDE_chan_khung_giao_nhau_cung_tenant_cu_the()
    {
        var t = Guid.NewGuid();
        await ChayAsync(ChenRule, Rule(t, new DateOnly(2031, 1, 1), null));

        Assert.Equal("23P01", await SqlStateKhiChayAsync(ChenRule, Rule(t, new DateOnly(2032, 1, 1), new DateOnly(2033, 1, 1))));
    }

    // ── token đồng thời (BR-014, D-498) — hai DbContext thật ─────────────────

    private eCommerceDbContext TaoDb()
    {
        var services = new ServiceCollection();
        services.AddOptions();
        services.AddLogging();
        services.AddSingleton<ICurrentPrincipalAccessor, ThreadCurrentPrincipalAccessor>();
        services.AddSingleton<ICurrentTenantAccessor>(AsyncLocalCurrentTenantAccessor.Instance);
        services.AddSingleton<IClock, UtcClockTest>();
        services.AddTransient<ICurrentUser, CurrentUser>();
        services.AddTransient<ICurrentTenant, CurrentTenant>();
        services.AddTransient<IAuditPropertySetter, AuditPropertySetter>();
        services.AddTransient<Volo.Abp.EntityFrameworkCore.ChangeTrackers.AbpEfCoreNavigationHelper>();
        services.AddSingleton<Volo.Abp.Uow.IUnitOfWorkManager, KhongUow>();
        services.AddSingleton<IAuditingManager, KhongAuditing>();
        services.AddSingleton<IDataFilter, DataFilter>();
        services.AddSingleton(typeof(IDataFilter<>), typeof(DataFilter<>));
        var sp = services.BuildServiceProvider();

        var options = new DbContextOptionsBuilder<eCommerceDbContext>()
            .UseNpgsql(_fixture.DataSource)
            .Options;
        return new eCommerceDbContext(options) { LazyServiceProvider = new AbpLazyServiceProvider(sp) };
    }

    [Fact]
    public async Task Hai_DbContext_cung_sua_mot_LoyaltyAccount_thi_lan_luu_thu_hai_nem_xung_dot()
    {
        var id = Guid.NewGuid();
        await ChayAsync("""
            insert into "LoyAccounts" ("Id","TenantId","CustomerId","Status","ExtraProperties","ConcurrencyStamp","CreationTime")
            values (@id, null, @cus, 0, '{}', 'stamp-0', now())
            """, ("id", id), ("cus", Guid.NewGuid()));

        await using var a = TaoDb();
        await using var b = TaoDb();
        var accA = await a.Set<eCommerce.Loyalty.LoyaltyAccount>().SingleAsync(x => x.Id == id);
        var accB = await b.Set<eCommerce.Loyalty.LoyaltyAccount>().SingleAsync(x => x.Id == id);

        accA.Suspend("A khoa");
        accB.Suspend("B khoa");
        await a.SaveChangesAsync();

        var ex = await Assert.ThrowsAsync<Volo.Abp.Data.AbpDbConcurrencyException>(() => b.SaveChangesAsync());
        Assert.IsType<DbUpdateConcurrencyException>(ex.InnerException); // ABP bọc lỗi đồng thời của EF — app thấy AbpDbConcurrencyException
        Assert.Equal(1, await DemAsync("""select count(*) from "LoyAccounts" where "Id" = $1 and "Status" = 1""", id));
    }

    [Fact]
    public async Task Hai_DbContext_cung_sua_mot_LoyaltyPointCreditLot_thi_lan_luu_thu_hai_nem_xung_dot_xmin()
    {
        var id = Guid.NewGuid();
        await ChayAsync("""
            insert into "LoyCreditLots" ("Id","TenantId","AccountId","SourceLedgerEntryId","OriginalAmount","RemainingAmount","EarnedAtUtc","ExpiresAtUtc")
            values (@id, null, @acc, @src, 50, 30, now(), null)
            """, ("id", id), ("acc", Guid.NewGuid()), ("src", Guid.NewGuid()));

        await using var a = TaoDb();
        await using var b = TaoDb();
        var lotA = await a.Set<eCommerce.Loyalty.LoyaltyPointCreditLot>().SingleAsync(x => x.Id == id);
        var lotB = await b.Set<eCommerce.Loyalty.LoyaltyPointCreditLot>().SingleAsync(x => x.Id == id);

        lotA.Restore(5m);
        lotB.Restore(5m);
        await a.SaveChangesAsync();

        var ex = await Assert.ThrowsAsync<Volo.Abp.Data.AbpDbConcurrencyException>(() => b.SaveChangesAsync());
        Assert.IsType<DbUpdateConcurrencyException>(ex.InnerException); // ABP bọc lỗi đồng thời của EF — app thấy AbpDbConcurrencyException
        Assert.Equal(35m, Convert.ToDecimal(await ScalarAsync("""select "RemainingAmount" from "LoyCreditLots" where "Id" = $1""", id))); // không cộng 2 lần
    }

    /// <summary>Đồng hồ UTC tối giản cho `AuditPropertySetter` (không cần host ABP/timezone provider).</summary>
    private sealed class UtcClockTest : IClock
    {
        public DateTime Now => DateTime.UtcNow;
        public DateTimeKind Kind => DateTimeKind.Utc;
        public bool SupportsMultipleTimezone => false;
        public DateTime Normalize(DateTime dateTime) => dateTime.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(dateTime, DateTimeKind.Utc) : dateTime.ToUniversalTime();
        public DateTime ConvertToUserTime(DateTime utcDateTime) => utcDateTime;
        public DateTimeOffset ConvertToUserTime(DateTimeOffset dateTimeOffset) => dateTimeOffset;
        public DateTime ConvertToUtc(DateTime dateTime) => dateTime.ToUniversalTime();
    }

    /// <summary>`IUnitOfWorkManager` rỗng: `Current = null` ⇒ `SaveChanges` chạy trực tiếp trên DbContext (không host ABP).</summary>
    private sealed class KhongUow : Volo.Abp.Uow.IUnitOfWorkManager
    {
        public Volo.Abp.Uow.IUnitOfWork? Current => null;
        public Volo.Abp.Uow.IUnitOfWork Begin(Volo.Abp.Uow.AbpUnitOfWorkOptions options, bool requiresNew = false) => throw new NotSupportedException();
        public Volo.Abp.Uow.IUnitOfWork Reserve(string reservationName, bool requiresNew = false) => throw new NotSupportedException();
        public void BeginReserved(string reservationName, Volo.Abp.Uow.AbpUnitOfWorkOptions options) => throw new NotSupportedException();
        public bool TryBeginReserved(string reservationName, Volo.Abp.Uow.AbpUnitOfWorkOptions options) => throw new NotSupportedException();
    }

    /// <summary>`IAuditingManager` rỗng: không phạm vi audit nào ⇒ `AbpDbContext` bỏ qua ghi lịch sử thực thể.</summary>
    private sealed class KhongAuditing : IAuditingManager
    {
        public IAuditLogScope? Current => null;
        public IAuditLogSaveHandle BeginScope() => throw new NotSupportedException();
    }
}
