using System.Text.RegularExpressions;
using eCommerce.EntityFrameworkCore;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Shipments;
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
/// `SHP-002` (`W21-2b`, phiên `N249`, vai `qa`) — hàng rào DB của **3 bảng mới** `ShpShipmentEvents` / `ShpCarrierStatusMappings` / `ShpDiscrepancies`
/// và **2 trigger append-only**, chỉ chứng minh được trên **PostgreSQL 17 thật** (schema áp từ `Assets/schema.sql`, sinh lại từ chính migration
/// `20261214041701_Added_ShippingHub_ShipmentEventsAndDiscrepancies`). Phần "tên index/CHECK/FK đích danh + NND" nằm ở `PostgreSqlShippingHubSchemaTests`.
///
/// 📌 Phủ: <b>TC-06</b> (`BR-SHP-002-005` — sổ append-only: UPDATE cột ngoài danh sách trắng / UPDATE dòng `Status ≠ Received` / DELETE / TRUNCATE ⇒ `23001`;
/// UPDATE 5 cột xử lý khi `Received` lọt, gồm qua EF `DanhDau`), <b>TC-29</b> (CHECK `PayloadHash` — tên khớp hằng + vi phạm `23514`; CHECK `BR-004`/G3 của `ShpShipments`),
/// <b>TC-41</b> (`ShpShipments` 0 đổi — migration `SHP-002` không `ALTER`/backfill), unique `NULLS NOT DISTINCT`/partial/FK của 3 bảng (`23505`/`23503`),
/// cột `ActualCurrency char(3)` + `ActualStatus` nullable (`D-544` Q4/Q5). Mọi lệnh **tham số**; container Testcontainers riêng — KHÔNG đụng DB dev.
/// 📌 Chuỗi trong SQL/assert được **gõ lại** (không lấy từ hằng) — trừ ca đối chiếu hằng↔DB (TC-29 (a), tên trigger) để một lần đổi tên ở một phía làm đỏ.
/// </summary>
[Collection("postgres")]
public class PostgreSqlShippingHubShp002SchemaTests
{
    private readonly PostgreSqlSchemaFixture _fixture;

    public PostgreSqlShippingHubShp002SchemaTests(PostgreSqlSchemaFixture fixture)
    {
        _fixture = fixture;
    }

    // ── tiện ích ─────────────────────────────────────────────────────────────

    private static readonly string Hash = new('a', 64);

    private async Task<long> DemAsync(string sql, params object?[] thamSo)
    {
        await using var cmd = _fixture.DataSource.CreateCommand(sql);
        foreach (var t in thamSo)
            cmd.Parameters.AddWithValue(t!);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    private async Task<object?> ScalarAsync(string sql, params (string Ten, object? GiaTri)[] thamSo)
    {
        await using var cmd = _fixture.DataSource.CreateCommand(sql);
        foreach (var (ten, giaTri) in thamSo)
            cmd.Parameters.AddWithValue(ten, giaTri ?? DBNull.Value);
        var v = await cmd.ExecuteScalarAsync();
        return v is DBNull ? null : v;
    }

    private async Task<int> ChayAsync(string sql, params (string Ten, object? GiaTri)[] thamSo)
    {
        await using var cmd = _fixture.DataSource.CreateCommand(sql);
        foreach (var (ten, giaTri) in thamSo)
            cmd.Parameters.AddWithValue(ten, giaTri ?? DBNull.Value);
        return await cmd.ExecuteNonQueryAsync();
    }

    private async Task<PostgresException> LoiKhiChayAsync(string sql, params (string Ten, object? GiaTri)[] thamSo)
    {
        await using var cmd = _fixture.DataSource.CreateCommand(sql);
        foreach (var (ten, giaTri) in thamSo)
            cmd.Parameters.AddWithValue(ten, giaTri ?? DBNull.Value);
        return await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync());
    }

    // ── ShpShipmentEvents ────────────────────────────────────────────────────

    private const string ChenEvent = """
        insert into "ShpShipmentEvents"
          ("Id","TenantId","ProviderCode","ProviderEventId","ProviderTrackingCode","ProviderStatusCode","MappedStatus","ProviderOccurredAtUtc",
           "ReceivedAtUtc","ProcessedAtUtc","Status","AttemptCount","PayloadHash","PayloadHashVersion","RawPayloadMasked","SourceIp","FailureCode","CorrelationId")
        values (@id,@tenant,@prov,@evt,'TRK-1','delivered',null,now(),now(),null,@status,0,@hash,1,'{"masked":true}','10.0.0.1',null,'corr-1')
        """;

    private static (string, object?)[] Evt(Guid id, Guid? tenant = null, string prov = "ghn", string? evt = null, int status = 0, string? hash = null)
        => new (string, object?)[]
        {
            ("id", id), ("tenant", tenant), ("prov", prov), ("evt", evt ?? "E-" + id.ToString("N")), ("status", status), ("hash", hash ?? Hash),
        };

    private async Task<Guid> ChenEventAsync(int status = 0, Guid? tenant = null)
    {
        var id = Guid.NewGuid();
        await ChayAsync(ChenEvent, Evt(id, tenant: tenant, status: status));
        return id;
    }

    // ── TC-06: append-only ───────────────────────────────────────────────────

    /// <summary>TC-06 (a): UPDATE CỘT BẰNG CHỨNG (ngoài danh sách trắng) khi `Status = Received` ⇒ `23001`; dòng giữ nguyên. `BR-SHP-002-005`.</summary>
    [Theory]
    [InlineData("\"RawPayloadMasked\" = 'tamper'")]
    [InlineData("\"SourceIp\" = '9.9.9.9'")]
    [InlineData("\"ProviderStatusCode\" = 'other'")]
    [InlineData("\"ProviderOccurredAtUtc\" = now() + interval '1 day'")]
    [InlineData("\"ProviderTrackingCode\" = 'TRK-2'")]
    [InlineData("\"ProviderEventId\" = 'E-doi'")]
    [InlineData("\"ProviderCode\" = 'ghtk'")]
    [InlineData("\"PayloadHash\" = repeat('b', 64)")]
    [InlineData("\"PayloadHashVersion\" = 2")]
    [InlineData("\"ReceivedAtUtc\" = now() + interval '1 day'")]
    [InlineData("\"CorrelationId\" = 'corr-2'")]
    [InlineData("\"TenantId\" = gen_random_uuid()")]
    [InlineData("\"Id\" = gen_random_uuid()")]
    [InlineData("\"Status\" = 1, \"RawPayloadMasked\" = 'tamper'")] // trộn cột trắng + cột bằng chứng ⇒ vẫn chặn (so phần còn lại sau khi bỏ 5 cột)
    public async Task TC06_UPDATE_cot_ngoai_danh_sach_trang_khi_Received_bi_chan_23001(string menhDeSet)
    {
        var id = await ChenEventAsync();

        // `menhDeSet` là hằng của InlineData (không phải đầu vào người dùng) — không có tham số nào để gắn vào vế SET.
        var loi = await LoiKhiChayAsync($"""update "ShpShipmentEvents" set {menhDeSet} where "Id" = @id""", ("id", id));

        Assert.Equal("23001", loi.SqlState);
        // dòng KHÔNG đổi (điểm đo có tồn tại + giá trị gốc)
        Assert.Equal(0, Convert.ToInt32(await ScalarAsync("""select "Status" from "ShpShipmentEvents" where "Id" = @id""", ("id", id))));
        Assert.Equal("{\"masked\":true}", (string?)await ScalarAsync("""select "RawPayloadMasked" from "ShpShipmentEvents" where "Id" = @id""", ("id", id)));
        Assert.Equal("10.0.0.1", (string?)await ScalarAsync("""select "SourceIp" from "ShpShipmentEvents" where "Id" = @id""", ("id", id)));
    }

    /// <summary>TC-06 (b): UPDATE dòng ĐÃ XỬ LÝ (`Status ≠ Received`) ⇒ `23001`, kể cả khi chỉ đổi cột trắng hay cố "hồi sinh" về `Received`.</summary>
    [Theory]
    [InlineData(1, "\"AttemptCount\" = 1")]                       // Applied
    [InlineData(2, "\"FailureCode\" = '0205'")]                     // Duplicate (giữ chỗ)
    [InlineData(3, "\"ProcessedAtUtc\" = now()")]                   // IgnoredStale
    [InlineData(4, "\"MappedStatus\" = 7")]                         // Rejected
    [InlineData(5, "\"Status\" = 0")]                               // Unmatched → hồi sinh về Received
    [InlineData(6, "\"Status\" = 1")]                               // PendingConfirmation → Applied
    public async Task TC06_UPDATE_dong_da_xu_ly_Status_khac_Received_bi_chan_23001__ke_ca_cot_trang(int trangThai, string menhDeSet)
    {
        var id = await ChenEventAsync(status: trangThai); // INSERT thẳng ở trạng thái cuối được phép (trigger chỉ chặn UPDATE/DELETE)

        var loi = await LoiKhiChayAsync($"""update "ShpShipmentEvents" set {menhDeSet} where "Id" = @id""", ("id", id));

        Assert.Equal("23001", loi.SqlState);
        Assert.Equal(trangThai, Convert.ToInt32(await ScalarAsync("""select "Status" from "ShpShipmentEvents" where "Id" = @id""", ("id", id))));
    }

    /// <summary>TC-06 (c): UPDATE ĐÚNG 5 cột xử lý khi `Received` LỌT (đối chứng — trigger không chặn nhầm luồng hợp lệ của B2).</summary>
    [Theory]
    [InlineData("\"Status\" = 1")]
    [InlineData("\"AttemptCount\" = 3")]
    [InlineData("\"ProcessedAtUtc\" = now()")]
    [InlineData("\"FailureCode\" = '0205'")]
    [InlineData("\"MappedStatus\" = 7")]
    public async Task TC06_UPDATE_5_cot_xu_ly_khi_Received_lot_1_dong(string menhDeSet)
    {
        var id = await ChenEventAsync();

        var soDong = await ChayAsync($"""update "ShpShipmentEvents" set {menhDeSet} where "Id" = @id""", ("id", id));

        Assert.Equal(1, soDong);
    }

    /// <summary>TC-06 (c'): cả 5 cột cùng lúc lọt; SAU ĐÓ dòng đã hấp thụ (`Status = Applied`) bất biến — một UPDATE nữa ⇒ `23001` (không sửa được hai lần).</summary>
    [Fact]
    public async Task TC06_UPDATE_ca_5_cot_cung_luc_lot_roi_dong_da_hap_thu_bat_bien()
    {
        var id = await ChenEventAsync();

        var soDong = await ChayAsync("""
            update "ShpShipmentEvents"
               set "Status" = 4, "AttemptCount" = 2, "ProcessedAtUtc" = now(), "FailureCode" = '0205', "MappedStatus" = 8
             where "Id" = @id
            """, ("id", id));
        Assert.Equal(1, soDong);
        Assert.Equal(4, Convert.ToInt32(await ScalarAsync("""select "Status" from "ShpShipmentEvents" where "Id" = @id""", ("id", id))));
        Assert.Equal("0205", (string?)await ScalarAsync("""select "FailureCode" from "ShpShipmentEvents" where "Id" = @id""", ("id", id)));

        Assert.Equal("23001", (await LoiKhiChayAsync("""update "ShpShipmentEvents" set "AttemptCount" = 3 where "Id" = @id""", ("id", id))).SqlState);
    }

    /// <summary>TC-06 (d): DELETE mọi dòng (cả `Received` lẫn đã xử lý) ⇒ `23001`; dòng còn nguyên.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(5)]
    public async Task TC06_DELETE_bi_chan_23001_moi_trang_thai(int trangThai)
    {
        var id = await ChenEventAsync(status: trangThai);

        var loi = await LoiKhiChayAsync("""delete from "ShpShipmentEvents" where "Id" = @id""", ("id", id));

        Assert.Equal("23001", loi.SqlState);
        Assert.Equal(1, await DemAsync("""select count(*) from "ShpShipmentEvents" where "Id" = $1""", id));
    }

    /// <summary>TC-06 (e): `TRUNCATE` ⇒ `23001` (trigger STATEMENT riêng — trigger ROW không bắt được `TRUNCATE`); mọi dòng còn nguyên.</summary>
    [Fact]
    public async Task TC06_TRUNCATE_bi_chan_23001_va_khong_mat_dong_nao()
    {
        var id = await ChenEventAsync();
        var truoc = await DemAsync("""select count(*) from "ShpShipmentEvents" """);

        var loi = await LoiKhiChayAsync("""truncate table "ShpShipmentEvents" """);

        Assert.Equal("23001", loi.SqlState);
        Assert.Equal(truoc, await DemAsync("""select count(*) from "ShpShipmentEvents" """));
        Assert.Equal(1, await DemAsync("""select count(*) from "ShpShipmentEvents" where "Id" = $1""", id));
    }

    /// <summary>TC-06 (f): 1 hàm + 2 trigger đích danh, đúng thời điểm/mức/sự kiện (S24); tên khớp hằng `ShippingHubConsts.TriggerNames`; hàm có `ERRCODE '23001'`.</summary>
    [Fact]
    public async Task TC06_co_dung_1_ham_2_trigger_BEFORE_ROW_va_STATEMENT_ten_khop_hang()
    {
        Assert.Equal("TR_ShpShipmentEvents_AppendOnly", ShippingHubConsts.TriggerNames.ShipmentEventsAppendOnly);
        Assert.Equal("TR_ShpShipmentEvents_NoTruncate", ShippingHubConsts.TriggerNames.ShipmentEventsNoTruncate);

        Assert.Equal(1, await DemAsync("""select count(*) from pg_proc where proname = 'shp_shipment_events_append_only'"""));

        // `tgtype` (bit): 1 = ROW, 2 = BEFORE, 8 = DELETE, 16 = UPDATE, 32 = TRUNCATE (không phụ thuộc cách `pg_get_triggerdef` sắp chữ).
        async Task<(int Kieu, string Ham)> TriggerAsync(string ten)
        {
            await using var cmd = _fixture.DataSource.CreateCommand("""
                select tg.tgtype::int, p.proname from pg_trigger tg join pg_class t on t.oid = tg.tgrelid join pg_proc p on p.oid = tg.tgfoid
                where t.relname = 'ShpShipmentEvents' and tg.tgname = $1 and not tg.tgisinternal
                """);
            cmd.Parameters.AddWithValue(ten);
            await using var r = await cmd.ExecuteReaderAsync();
            Assert.True(await r.ReadAsync(), $"Thiếu trigger {ten}");
            return (r.GetInt32(0), r.GetString(1));
        }

        var ap = await TriggerAsync("TR_ShpShipmentEvents_AppendOnly");
        Assert.Equal(1 | 2 | 8 | 16, ap.Kieu);   // BEFORE UPDATE OR DELETE, FOR EACH ROW
        Assert.Equal("shp_shipment_events_append_only", ap.Ham);

        var nt = await TriggerAsync("TR_ShpShipmentEvents_NoTruncate");
        Assert.Equal(2 | 32, nt.Kieu);           // BEFORE TRUNCATE, FOR EACH STATEMENT
        Assert.Equal("shp_shipment_events_append_only", nt.Ham);

        // Hàm dùng ERRCODE 23001 (restrict_violation) và danh sách trắng đúng 5 cột.
        var thanHam = (string)(await ScalarAsync("""select prosrc from pg_proc where proname = 'shp_shipment_events_append_only'"""))!;
        Assert.Contains("23001", thanHam, StringComparison.Ordinal);
        foreach (var cot in new[] { "Status", "AttemptCount", "ProcessedAtUtc", "FailureCode", "MappedStatus" })
            Assert.Contains($"'{cot}'", thanHam, StringComparison.Ordinal);
    }

    /// <summary>`xmin` là cột hệ thống: bảng KHÔNG có cột thường tên `xmin` (nếu có, `to_jsonb` của trigger sẽ thấy và chặn mọi UPDATE hợp lệ); đúng 18 cột.</summary>
    [Fact]
    public async Task ShpShipmentEvents_khong_co_cot_thuong_xmin_va_dung_18_cot()
    {
        Assert.Equal(0, await DemAsync("""
            select count(*) from information_schema.columns
            where table_schema = 'public' and table_name = 'ShpShipmentEvents' and column_name = 'xmin'
            """));
        Assert.Equal(18, await DemAsync("""
            select count(*) from information_schema.columns where table_schema = 'public' and table_name = 'ShpShipmentEvents'
            """));
    }

    // ── TC-06 qua EF thật (`DanhDau`) ────────────────────────────────────────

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

    private static ShipmentEvent TaoSuKien()
        => new(Guid.NewGuid(), null, "ghn", "E-" + Guid.NewGuid().ToString("N"), "TRK-1", "delivered", DateTime.UtcNow, DateTime.UtcNow,
            Hash, 1, "{\"masked\":true}", "10.0.0.1", "corr-1");

    private static async Task<DbUpdateException> LoiLuuAsync(eCommerceDbContext db)
        => await Assert.ThrowsAnyAsync<DbUpdateException>(() => db.SaveChangesAsync());

    /// <summary>TC-06 (g): `DanhDau` qua EF THẬT lọt (INSERT `Received` → `DanhDau(Applied, …)` → UPDATE đúng 5 cột; `xmin` đổi theo UPDATE KHÔNG làm trigger chặn) — đúng thứ B2 sẽ làm.</summary>
    [Fact]
    public async Task TC06_DanhDau_qua_EF_lot_UPDATE_5_cot_va_TangSoLanXuLy_lot()
    {
        var ev = TaoSuKien();
        await using (var db = TaoDb())
        {
            db.Add(ev);
            await db.SaveChangesAsync();                       // INSERT Received
            ev.TangSoLanXuLy();
            await db.SaveChangesAsync();                       // UPDATE AttemptCount (Received) — lọt
            ev.DanhDau(ShipmentEventStatus.Applied, null, ShipmentStatus.Delivered, DateTime.UtcNow);
            await db.SaveChangesAsync();                       // UPDATE Status/FailureCode/MappedStatus/ProcessedAtUtc — lọt
        }

        Assert.Equal(1, Convert.ToInt32(await ScalarAsync("""select "Status" from "ShpShipmentEvents" where "Id" = @id""", ("id", ev.Id))));
        Assert.Equal(1, Convert.ToInt32(await ScalarAsync("""select "AttemptCount" from "ShpShipmentEvents" where "Id" = @id""", ("id", ev.Id))));
        Assert.Equal((int)ShipmentStatus.Delivered, Convert.ToInt32(await ScalarAsync("""select "MappedStatus" from "ShpShipmentEvents" where "Id" = @id""", ("id", ev.Id))));
        Assert.NotNull(await ScalarAsync("""select "ProcessedAtUtc" from "ShpShipmentEvents" where "Id" = @id""", ("id", ev.Id)));
    }

    /// <summary>TC-06 (h): bypass miền (`Entry(...).CurrentValue`) đổi CỘT PAYLOAD khi `Received` ⇒ DB chặn `23001` (hàng rào thứ hai sau `DanhDau`).</summary>
    [Fact]
    public async Task TC06_EF_doi_cot_payload_khi_Received_bi_trigger_chan_23001()
    {
        var id = await ChenEventAsync();

        await using var db = TaoDb();
        var ev = await db.Set<ShipmentEvent>().SingleAsync(x => x.Id == id);
        db.Entry(ev).Property(x => x.RawPayloadMasked).CurrentValue = "tamper";

        var loi = await LoiLuuAsync(db);

        var pg = Assert.IsType<PostgresException>(loi.InnerException);
        Assert.Equal("23001", pg.SqlState);
        Assert.Equal("{\"masked\":true}", (string?)await ScalarAsync("""select "RawPayloadMasked" from "ShpShipmentEvents" where "Id" = @id""", ("id", id)));
    }

    /// <summary>TC-06 (i): bypass miền đổi dòng ĐÃ XỬ LÝ (`Status ≠ Received`) ⇒ `23001` (lọt sang dòng `Applied`).</summary>
    [Fact]
    public async Task TC06_EF_doi_dong_da_xu_ly_Status_khac_Received_bi_trigger_chan_23001()
    {
        var id = await ChenEventAsync(status: 1);

        await using var db = TaoDb();
        var ev = await db.Set<ShipmentEvent>().SingleAsync(x => x.Id == id);
        db.Entry(ev).Property(x => x.AttemptCount).CurrentValue = 9; // cột trắng, nhưng dòng đã hấp thụ

        var pg = Assert.IsType<PostgresException>((await LoiLuuAsync(db)).InnerException);

        Assert.Equal("23001", pg.SqlState);
        Assert.Equal(0, Convert.ToInt32(await ScalarAsync("""select "AttemptCount" from "ShpShipmentEvents" where "Id" = @id""", ("id", id))));
    }

    /// <summary>TC-06 (j): xoá dòng sổ qua EF (`Remove`) ⇒ `23001`.</summary>
    [Fact]
    public async Task TC06_EF_Remove_dong_so_bi_trigger_chan_23001()
    {
        var id = await ChenEventAsync();

        await using var db = TaoDb();
        var ev = await db.Set<ShipmentEvent>().SingleAsync(x => x.Id == id);
        db.Remove(ev);

        var pg = Assert.IsType<PostgresException>((await LoiLuuAsync(db)).InnerException);

        Assert.Equal("23001", pg.SqlState);
        Assert.Equal(1, await DemAsync("""select count(*) from "ShpShipmentEvents" where "Id" = $1""", id));
    }

    // ── TC-29: CHECK PayloadHash (+ CHECK BR-004/G3 của ShpShipments) ────────

    /// <summary>TC-29 (a): tên CHECK trong hằng khớp DB, biểu thức đúng `^[0-9a-f]{64}$`.</summary>
    [Fact]
    public async Task TC29_CK_ShpShipmentEvents_PayloadHash_ten_khop_hang_va_bieu_thuc_dung()
    {
        Assert.Equal("CK_ShpShipmentEvents_PayloadHash", ShippingHubConsts.CheckNames.ShipmentEventPayloadHash);

        var def = (string?)await ScalarAsync("""
            select pg_get_constraintdef(c.oid) from pg_constraint c join pg_class t on t.oid = c.conrelid
            where c.contype = 'c' and c.conname = @ten and t.relname = 'ShpShipmentEvents'
            """, ("ten", ShippingHubConsts.CheckNames.ShipmentEventPayloadHash));

        Assert.NotNull(def); // điểm đo có tồn tại
        Assert.Contains("^[0-9a-f]{64}$", def, StringComparison.Ordinal);
    }

    /// <summary>TC-29 (b): hash sai định dạng (HOA / không phải hex / 63 ký tự — `char(64)` đệm khoảng trắng) ⇒ `23514` đúng tên CHECK; hash hợp lệ ⇒ lọt.</summary>
    [Theory]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]   // 64 chữ HOA
    [InlineData("zzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzz")]   // 64 ký tự không phải hex
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]    // 63 ký tự
    [InlineData("")]                                                                    // rỗng
    public async Task TC29_CK_PayloadHash_chan_hash_sai_dinh_dang_23514(string hash)
    {
        var id = Guid.NewGuid();

        var loi = await LoiKhiChayAsync(ChenEvent, Evt(id, hash: hash));

        Assert.Equal("23514", loi.SqlState);
        Assert.Equal("CK_ShpShipmentEvents_PayloadHash", loi.ConstraintName);
        Assert.Equal(0, await DemAsync("""select count(*) from "ShpShipmentEvents" where "Id" = $1""", id));
    }

    [Fact]
    public async Task TC29_CK_PayloadHash_hash_hop_le_SHA256_hex_thuong_lot()
    {
        var id = Guid.NewGuid();
        await ChayAsync(ChenEvent, Evt(id, hash: "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"));
        Assert.Equal(1, await DemAsync("""select count(*) from "ShpShipmentEvents" where "Id" = $1""", id));
    }

    private const string ChenShipment = """
        insert into "ShpShipments"
          ("Id","TenantId","OrderId","Generation","ProviderCode","ClientOrderCode","ProviderTrackingCode","Status","StatusSource",
           "ConfirmedAtUtc","ReconcileAttemptCount","CodAmount","CodCurrency","ShippingFee","ShippingFeeCurrency","SubmitAttemptCount","CreatedAtUtc")
        values (@id,@tenant,@order,1,@prov,@client,@track,@status,@src,@confirmed,0,0,'VND',@fee,@feecur,0,now())
        """;

    private static (string, object?)[] Ship(Guid id, Guid? tenant, int status, int src, string? track = null, DateTime? confirmed = null, decimal? fee = null, string? feeCur = null)
        => new (string, object?)[]
        {
            ("id", id), ("tenant", tenant), ("order", Guid.NewGuid()), ("prov", "ghn"), ("client", "C-" + id.ToString("N")), ("track", track),
            ("status", status), ("src", src), ("confirmed", confirmed), ("fee", fee), ("feecur", feeCur),
        };

    private async Task<Guid> ChenShipmentDraftAsync(Guid? tenant = null)
    {
        var id = Guid.NewGuid();
        await ChayAsync(ChenShipment, Ship(id, tenant, 10, 4));
        return id;
    }

    /// <summary>
    /// TC-29 (c) — thân SRS: `Delivered` thiếu `ConfirmedAtUtc` / với `StatusSource ≠ Reconciliation` (kể cả `Command = 4` — S9) ⇒ `23514` `CK_ShpShipments_BR004`;
    /// `Created` thiếu phí (G3) ⇒ `23514` `CK_ShpShipments_PhiKhiCoTrangThaiHang`. Mọi ca bằng SQL thô trên PostgreSQL thật. `BR-SHP-002-004`.
    /// </summary>
    [Theory]
    [InlineData(7, 1, false, "CK_ShpShipments_BR004")]   // Delivered, Reconciliation, KHÔNG ConfirmedAtUtc
    [InlineData(7, 0, true, "CK_ShpShipments_BR004")]    // Delivered, Webhook
    [InlineData(7, 2, true, "CK_ShpShipments_BR004")]    // Delivered, Manual
    [InlineData(8, 4, true, "CK_ShpShipments_BR004")]    // Returned, Command (S9)
    public async Task TC29_CK_BR004_chan_Delivered_Returned_thieu_xac_nhan_doi_soat_23514(int status, int src, bool coConfirmed, string checkDuKien)
    {
        var id = Guid.NewGuid();

        var loi = await LoiKhiChayAsync(ChenShipment,
            Ship(id, null, status, src, track: "T-" + id.ToString("N"), confirmed: coConfirmed ? DateTime.UtcNow : null, fee: 15000m, feeCur: "VND"));

        Assert.Equal("23514", loi.SqlState);
        Assert.Equal(checkDuKien, loi.ConstraintName);
    }

    [Fact]
    public async Task TC29_CK_G3_Created_thieu_phi_23514_va_Delivered_du_Reconciliation_ConfirmedAtUtc_lot()
    {
        var a = Guid.NewGuid();
        var loi = await LoiKhiChayAsync(ChenShipment, Ship(a, null, 0, 0, track: "T-" + a.ToString("N"), fee: null, feeCur: null));
        Assert.Equal("23514", loi.SqlState);
        Assert.Equal("CK_ShpShipments_PhiKhiCoTrangThaiHang", loi.ConstraintName);

        // đối chứng: đủ Reconciliation + ConfirmedAtUtc + phí ⇒ lọt (CHECK không chặn nhầm đường hợp lệ)
        var b = Guid.NewGuid();
        await ChayAsync(ChenShipment, Ship(b, null, 7, 1, track: "T-" + b.ToString("N"), confirmed: DateTime.UtcNow, fee: 15000m, feeCur: "VND"));
    }

    // ── TC-41: ShpShipments 0 đổi ────────────────────────────────────────────

    private static string DocSchemaSql()
        => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Assets", "schema.sql"));

    private static (string Truoc, string Sau) TachMigrationShp002(string sql)
    {
        var danhDau = sql.IndexOf("'20261213021124_Added_ShippingHub_CarriersAndShipments'", StringComparison.Ordinal);
        Assert.True(danhDau > 0, "schema.sql thiếu dòng lịch sử migration SHP-001");
        var hetCommit = sql.IndexOf("COMMIT;", danhDau, StringComparison.Ordinal) + "COMMIT;".Length;
        return (sql[..hetCommit], sql[hetCommit..]);
    }

    /// <summary>TC-41 (a), tĩnh: phần schema của migration `SHP-002` KHÔNG đụng `ShpShipments` — không `ALTER`/`UPDATE`/`INSERT`/`DROP`/index mới/trigger trên bảng đó (chỉ được `REFERENCES` từ FK của `ShpDiscrepancies`).</summary>
    [Fact]
    public void TC41_migration_SHP002_khong_ALTER_UPDATE_INSERT_hay_index_tren_ShpShipments()
    {
        var (truoc, sau) = TachMigrationShp002(DocSchemaSql());

        Assert.Contains("20261214041701_Added_ShippingHub_ShipmentEventsAndDiscrepancies", sau, StringComparison.Ordinal);
        Assert.Single(Regex.Matches(sau, "INSERT INTO \"__EFMigrationsHistory\"")); // đúng MỘT migration sau SHP-001
        Assert.DoesNotContain("ShpShipmentEvents", truoc, StringComparison.Ordinal);

        Assert.DoesNotMatch(@"(?i)ALTER\s+TABLE\s+""ShpShipments""", sau);
        Assert.DoesNotMatch(@"(?i)UPDATE\s+""ShpShipments""", sau);
        Assert.DoesNotMatch(@"(?i)INSERT\s+INTO\s+""ShpShipments""", sau);
        Assert.DoesNotMatch(@"(?i)DELETE\s+FROM\s+""ShpShipments""", sau);
        Assert.DoesNotMatch(@"(?i)DROP\s+(TABLE|INDEX|CONSTRAINT)[^;]*ShpShipments", sau);
        Assert.DoesNotMatch(@"(?i)INDEX\s+""[^""]+""\s+ON\s+""ShpShipments""", sau);
        Assert.DoesNotMatch(@"(?i)TRIGGER\s+""[^""]+""[^;]*ON\s+""ShpShipments""", sau);
    }

    /// <summary>
    /// TC-41 (b), động: DB MỚI áp ĐÚNG migration `SHP-001`, có vận đơn ở đủ 5 trạng thái (`StatusSource = Command`), chụp cấu trúc `ShpShipments` (cột/CHECK/index)
    /// + dữ liệu `(Id, Status, StatusSource, ConfirmedAtUtc, PendingConfirmStatus)`; áp tiếp migration `SHP-002` ⇒ cấu trúc VÀ dữ liệu KHÔNG đổi, 0 dòng `Status ∈ {7, 8}`;
    /// SQL thô `UPDATE … SET Status = 7, StatusSource = 3` trên dòng `Created` ⇒ `23514` `CK_ShpShipments_BR004`. `BR-SHP-002-004`, SRS §11.
    /// </summary>
    [Fact]
    public async Task TC41_migration_SHP002_khong_backfill_Status__0_dong_Delivered_Returned__CHECK_BR004_giu__DB_that_hai_buoc()
    {
        var (truoc, sau) = TachMigrationShp002(DocSchemaSql());
        var tenDb = "shp002_tc41_" + Guid.NewGuid().ToString("N")[..10];

        await ChayAsync($"create database \"{tenDb}\""); // `tenDb` do chính test sinh (chữ-số), không phải đầu vào ngoài
        try
        {
            var cs = new NpgsqlConnectionStringBuilder(_fixture.ConnectionString) { Database = tenDb, Pooling = false }.ConnectionString;
            await using var ds = NpgsqlDataSource.Create(cs);

            async Task ChayDsAsync(string sql, params (string Ten, object? GiaTri)[] ps)
            {
                await using var cmd = ds.CreateCommand(sql);
                foreach (var (ten, giaTri) in ps)
                    cmd.Parameters.AddWithValue(ten, giaTri ?? DBNull.Value);
                await cmd.ExecuteNonQueryAsync();
            }

            async Task<List<string>> DocDsAsync(string sql)
            {
                await using var cmd = ds.CreateCommand(sql);
                var ds2 = new List<string>();
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    ds2.Add(r.GetString(0));
                return ds2;
            }

            async Task<List<string>> CauTrucAsync()
            {
                var cot = await DocDsAsync("""
                    select 'col|' || column_name || '|' || data_type || '|' || is_nullable || '|' || coalesce(character_maximum_length::text, '')
                         || '|' || coalesce(numeric_precision::text, '') || '|' || coalesce(numeric_scale::text, '') || '|' || coalesce(column_default, '')
                    from information_schema.columns where table_schema = 'public' and table_name = 'ShpShipments'
                    """);
                var rb = await DocDsAsync("""
                    select 'con|' || c.conname || '|' || pg_get_constraintdef(c.oid) from pg_constraint c join pg_class t on t.oid = c.conrelid
                    where t.relname = 'ShpShipments'
                    """);
                var ix = await DocDsAsync("""select 'idx|' || indexdef from pg_indexes where schemaname = 'public' and tablename = 'ShpShipments'""");
                var tg = await DocDsAsync("""
                    select 'trg|' || tg.tgname from pg_trigger tg join pg_class t on t.oid = tg.tgrelid
                    where t.relname = 'ShpShipments' and not tg.tgisinternal
                    """);
                return cot.Concat(rb).Concat(ix).Concat(tg).OrderBy(x => x, StringComparer.Ordinal).ToList();
            }

            async Task<List<string>> DuLieuAsync()
                => await DocDsAsync("""
                    select "Id"::text || '|' || "Status" || '|' || "StatusSource" || '|' || coalesce("ConfirmedAtUtc"::text, '') || '|' || coalesce("PendingConfirmStatus"::text, '')
                    from "ShpShipments" order by "Id"
                    """);

            // Bước 1 — chỉ migration SHP-001 (và mọi migration trước đó).
            await ChayDsAsync(truoc);
            Assert.Empty(await DocDsAsync("""select table_name from information_schema.tables where table_schema = 'public' and table_name = 'ShpShipmentEvents'"""));

            var created = Guid.NewGuid();
            await ChayDsAsync(ChenShipment, Ship(created, null, 0, 4, track: "T-" + created.ToString("N"), fee: 15000m, feeCur: "VND")); // Created
            foreach (var st in new[] { 9, 10, 11, 12 })                                                                                    // Cancelled/Draft/Submitting/SubmitFailed
                await ChayDsAsync(ChenShipment, Ship(Guid.NewGuid(), null, st, 4));

            var cauTrucTruoc = await CauTrucAsync();
            var duLieuTruoc = await DuLieuAsync();
            Assert.Equal(5, duLieuTruoc.Count);
            Assert.NotEmpty(cauTrucTruoc); // điểm đo có tồn tại

            // Bước 2 — áp migration SHP-002.
            await ChayDsAsync(sau);
            Assert.Single(await DocDsAsync("""select table_name from information_schema.tables where table_schema = 'public' and table_name = 'ShpShipmentEvents'"""));

            Assert.Equal(cauTrucTruoc, await CauTrucAsync());   // 0 đổi cột/CHECK/index/trigger
            Assert.Equal(duLieuTruoc, await DuLieuAsync());     // 0 backfill (Id, Status, StatusSource, ConfirmedAtUtc, PendingConfirmStatus)
            Assert.DoesNotContain(await DuLieuAsync(), d => d.Split('|')[1] is "7" or "8");

            // CHECK BR-004 còn nguyên sau migration.
            await using var cmd = ds.CreateCommand("""update "ShpShipments" set "Status" = 7, "StatusSource" = 3 where "Id" = @id""");
            cmd.Parameters.AddWithValue("id", created);
            var ex = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync());
            Assert.Equal("23514", ex.SqlState);
            Assert.Equal("CK_ShpShipments_BR004", ex.ConstraintName);
        }
        finally
        {
            await ChayAsync($"drop database if exists \"{tenDb}\" with (force)");
        }
    }

    // ── unique NND / partial / FK của 3 bảng ─────────────────────────────────

    /// <summary>`UX_ShpShipmentEvents_…_ProviderEventId` (khoá chống trùng tầng transport — D3): trùng khi `TenantId = NULL` VÀ khi tenant cụ thể ⇒ `23505` THEO TÊN; khác hãng/tenant/mã sự kiện ⇒ lọt.</summary>
    [Fact]
    public async Task UX_ShpShipmentEvents_chan_trung_ProviderEventId_ca_khi_TenantId_NULL_va_khi_tenant_cu_the()
    {
        var evt = "E-" + Guid.NewGuid().ToString("N");
        await ChayAsync(ChenEvent, Evt(Guid.NewGuid(), null, "ghn", evt));

        var loi = await LoiKhiChayAsync(ChenEvent, Evt(Guid.NewGuid(), null, "ghn", evt));
        Assert.Equal("23505", loi.SqlState);
        Assert.Equal("UX_ShpShipmentEvents_TenantId_ProviderCode_ProviderEventId", loi.ConstraintName);

        var t1 = Guid.NewGuid();
        await ChayAsync(ChenEvent, Evt(Guid.NewGuid(), t1, "ghn", evt));
        Assert.Equal("23505", (await LoiKhiChayAsync(ChenEvent, Evt(Guid.NewGuid(), t1, "ghn", evt))).SqlState);

        // đối chứng: khác hãng / khác tenant / khác mã sự kiện ⇒ hợp lệ (unique không "nuốt" mọi dòng)
        await ChayAsync(ChenEvent, Evt(Guid.NewGuid(), null, "ghtk", evt));
        await ChayAsync(ChenEvent, Evt(Guid.NewGuid(), Guid.NewGuid(), "ghn", evt));
        await ChayAsync(ChenEvent, Evt(Guid.NewGuid(), null, "ghn", evt + "-2"));
    }

    private const string ChenMapping = """
        insert into "ShpCarrierStatusMappings"
          ("Id","TenantId","ProviderCode","ProviderStatusCode","InternalStatus","IsConfirmedByCarrier","Note","EffectiveFrom","EffectiveTo","ApprovedBy","ApprovedAtUtc")
        values (@id,@tenant,@prov,@code,7,false,null,@from,null,null,null)
        """;

    private static (string, object?)[] Map(Guid? tenant, string prov, string code, DateOnly from)
        => new (string, object?)[] { ("id", Guid.NewGuid()), ("tenant", tenant), ("prov", prov), ("code", code), ("from", from) };

    /// <summary>`UX_ShpCarrierStatusMappings_…`: một mã thô một khung hiệu lực — trùng `(TenantId NULL = dùng chung hãng, hãng, mã, EffectiveFrom)` ⇒ `23505`; khác ngày hiệu lực/tenant ⇒ lọt.</summary>
    [Fact]
    public async Task UX_ShpCarrierStatusMappings_chan_trung_khung_hieu_luc_khi_TenantId_NULL_dong_dung_chung()
    {
        var prov = "p" + Guid.NewGuid().ToString("N")[..8];
        var ngay = new DateOnly(2031, 1, 1);
        await ChayAsync(ChenMapping, Map(null, prov, "delivered", ngay));

        var loi = await LoiKhiChayAsync(ChenMapping, Map(null, prov, "delivered", ngay));
        Assert.Equal("23505", loi.SqlState);
        Assert.Equal("UX_ShpCarrierStatusMappings_Tenant_Provider_Code_EffectiveFrom", loi.ConstraintName);

        // đối chứng
        await ChayAsync(ChenMapping, Map(null, prov, "delivered", ngay.AddDays(1)));        // khung hiệu lực khác
        await ChayAsync(ChenMapping, Map(Guid.NewGuid(), prov, "delivered", ngay));          // tenant cụ thể có dòng riêng
        await ChayAsync(ChenMapping, Map(null, prov, "returned", ngay));                     // mã thô khác
    }

    private const string ChenDiscrepancy = """
        insert into "ShpDiscrepancies"
          ("Id","TenantId","ShipmentId","RunId","Kind","ExpectedStatus","ActualStatus","ExpectedAmount","ActualAmount","Currency","ActualCurrency",
           "DetectedAtUtc","LastSeenAtUtc","ResolvedAtUtc","ResolutionNote")
        values (@id,@tenant,@ship,@run,@kind,0,@actual,@exp,@act,@cur,@acur,now(),now(),@resolved,null)
        """;

    private static (string, object?)[] Dis(Guid ship, Guid? tenant, string run, int kind, DateTime? resolved = null, int? actual = null,
        decimal? exp = null, decimal? act = null, string? cur = null, string? acur = null)
        => new (string, object?)[]
        {
            ("id", Guid.NewGuid()), ("tenant", tenant), ("ship", ship), ("run", run), ("kind", kind), ("actual", actual),
            ("exp", exp), ("act", act), ("cur", cur), ("acur", acur), ("resolved", resolved),
        };

    /// <summary>`UX_ShpDiscrepancies_…_RunId`: chạy lại CÙNG kỳ (cùng `RunId`) không ghi lệch trùng — dùng dòng đã xử lý để chỉ unique này nổ (không lẫn với partial MỞ).</summary>
    [Fact]
    public async Task UX_ShpDiscrepancies_RunId_chan_trung_cung_ky_ca_khi_TenantId_NULL()
    {
        var ship = await ChenShipmentDraftAsync();
        var daXuLy = DateTime.UtcNow;
        await ChayAsync(ChenDiscrepancy, Dis(ship, null, "202612140000", 0, resolved: daXuLy, actual: 7));

        var loi = await LoiKhiChayAsync(ChenDiscrepancy, Dis(ship, null, "202612140000", 0, resolved: daXuLy, actual: 7));
        Assert.Equal("23505", loi.SqlState);
        Assert.Equal("UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_RunId", loi.ConstraintName);

        // đối chứng: kỳ khác / loại khác ⇒ lọt (cả hai cùng đã xử lý)
        await ChayAsync(ChenDiscrepancy, Dis(ship, null, "202612140005", 0, resolved: daXuLy, actual: 7));
        await ChayAsync(ChenDiscrepancy, Dis(ship, null, "202612140000", 1, resolved: daXuLy, actual: 7));
    }

    /// <summary>
    /// `UX_ShpDiscrepancies_…_Kind_Open` (partial `WHERE ResolvedAtUtc IS NULL`, BR-013): MỘT lệch MỞ cho mỗi `(vận đơn, loại)` — kỳ khác nhưng vẫn mở ⇒ `23505`;
    /// xử lý rồi mới được mở lệch mới; loại khác/vận đơn khác ⇒ lọt.
    /// </summary>
    [Fact]
    public async Task UX_ShpDiscrepancies_Open_partial_chi_cho_mot_lech_MO_moi_van_don_loai__xu_ly_roi_moi_duoc_mo_moi()
    {
        var ship = await ChenShipmentDraftAsync();
        await ChayAsync(ChenDiscrepancy, Dis(ship, null, "run-1", 0, actual: 7));          // MỞ

        var loi = await LoiKhiChayAsync(ChenDiscrepancy, Dis(ship, null, "run-2", 0, actual: 7)); // kỳ khác, vẫn MỞ
        Assert.Equal("23505", loi.SqlState);
        Assert.Equal("UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_Open", loi.ConstraintName);

        // đối chứng: loại khác, vận đơn khác ⇒ lọt
        await ChayAsync(ChenDiscrepancy, Dis(ship, null, "run-2", 1, actual: 7));
        await ChayAsync(ChenDiscrepancy, Dis(await ChenShipmentDraftAsync(), null, "run-1", 0, actual: 7));

        // xử lý lệch đang mở ⇒ được mở lệch mới cùng (vận đơn, loại); ngược lại dòng ĐÃ XỬ LÝ không chặn nhau
        Assert.Equal(1, await ChayAsync("""update "ShpDiscrepancies" set "ResolvedAtUtc" = now() where "ShipmentId" = @s and "Kind" = 0 and "RunId" = 'run-1'""", ("s", ship)));
        await ChayAsync(ChenDiscrepancy, Dis(ship, null, "run-3", 0, actual: 7));
    }

    /// <summary>FK `ShpDiscrepancies.ShipmentId → ShpShipments` `Restrict` (B1): chèn lệch mồ côi ⇒ `23503`; xoá vận đơn còn lệch ⇒ `23503`.</summary>
    [Fact]
    public async Task FK_ShpDiscrepancies_ShipmentId_Restrict__mo_coi_23503_va_xoa_van_don_con_lech_23503()
    {
        var loi = await LoiKhiChayAsync(ChenDiscrepancy, Dis(Guid.NewGuid(), null, "run-x", 0, actual: 7));
        Assert.Equal("23503", loi.SqlState);
        Assert.Equal("FK_ShpDiscrepancies_ShpShipments_ShipmentId", loi.ConstraintName);

        var ship = await ChenShipmentDraftAsync();
        await ChayAsync(ChenDiscrepancy, Dis(ship, null, "run-y", 0, actual: 7));
        Assert.Equal("23503", (await LoiKhiChayAsync("""delete from "ShpShipments" where "Id" = @id""", ("id", ship))).SqlState);
    }

    /// <summary>`D-544` Q4/Q5: `ActualStatus` NULLABLE (cấm giá trị giả); `ActualCurrency char(3)` RIÊNG với `Currency char(3)`; tiền `numeric(18,4)`; nhiều loại tiền khác nhau cùng một dòng lọt (không quy đổi).</summary>
    [Fact]
    public async Task D544_ShpDiscrepancies_ActualStatus_nullable_ActualCurrency_char3_rieng_voi_Currency_tien_numeric_18_4()
    {
        async Task<string> CotAsync(string ten)
        {
            await using var cmd = _fixture.DataSource.CreateCommand("""
                select data_type || '|' || is_nullable || '|' || coalesce(character_maximum_length::text, '') || '|' || coalesce(numeric_precision::text, '')
                    || '|' || coalesce(numeric_scale::text, '') from information_schema.columns
                where table_schema = 'public' and table_name = 'ShpDiscrepancies' and column_name = $1
                """);
            cmd.Parameters.AddWithValue(ten);
            var v = await cmd.ExecuteScalarAsync();
            Assert.NotNull(v); // điểm đo có tồn tại
            return (string)v!;
        }

        Assert.Equal("character|YES|3||", await CotAsync("ActualCurrency"));
        Assert.Equal("character|YES|3||", await CotAsync("Currency"));
        Assert.Equal("integer|YES||32|0", await CotAsync("ActualStatus"));
        Assert.Equal("integer|NO||32|0", await CotAsync("ExpectedStatus"));
        Assert.Equal("numeric|YES||18|4", await CotAsync("ExpectedAmount"));
        Assert.Equal("numeric|YES||18|4", await CotAsync("ActualAmount"));

        var ship = await ChenShipmentDraftAsync();
        // ActualStatus NULL (hãng không báo) lọt; hai loại tiền khác nhau trên cùng dòng lọt
        await ChayAsync(ChenDiscrepancy, Dis(ship, null, "run-ccy", 1, actual: null, exp: 100000.5m, act: 100000.5m, cur: "VND", acur: "USD"));
        Assert.Equal("USD", (string?)await ScalarAsync("""select "ActualCurrency" from "ShpDiscrepancies" where "ShipmentId" = @s and "RunId" = 'run-ccy'""", ("s", ship)));
        Assert.Equal("VND", (string?)await ScalarAsync("""select "Currency" from "ShpDiscrepancies" where "ShipmentId" = @s and "RunId" = 'run-ccy'""", ("s", ship)));
        Assert.Null(await ScalarAsync("""select "ActualStatus" from "ShpDiscrepancies" where "ShipmentId" = @s and "RunId" = 'run-ccy'""", ("s", ship)));

        // 4 ký tự không vừa char(3) ⇒ 22001 (DB không âm thầm cắt)
        var loi = await LoiKhiChayAsync(ChenDiscrepancy, Dis(ship, null, "run-ccy2", 1, cur: "VND", acur: "USDX"));
        Assert.Equal("22001", loi.SqlState);
    }

    // ── helper nội bộ cho DbContext thật (không host ABP) ────────────────────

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
