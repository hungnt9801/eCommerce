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

    /// <summary>
    /// Cắt `schema.sql` theo MÃ migration (D-558): `Truoc` = từ đầu tệp đến hết `COMMIT;` của migration <paramref name="maDau"/>;
    /// `Sau` = từ đó đến hết `COMMIT;` của migration <paramref name="maCuoi"/> — KHÔNG lấy migration nối thêm về sau (vd. `ADDR-003`).
    /// Thiếu mốc nào ⇒ `Assert.True` đỏ (fail-closed), không rơi về "đến hết tệp".
    /// </summary>
    private static (string Truoc, string Sau) CatSchemaSql(string sql, string maDau, string maCuoi)
    {
        var danhDau = sql.IndexOf($"'{maDau}'", StringComparison.Ordinal);
        Assert.True(danhDau > 0, $"schema.sql thiếu dòng lịch sử migration {maDau}");
        var commitDau = sql.IndexOf("COMMIT;", danhDau, StringComparison.Ordinal);
        Assert.True(commitDau > 0, $"schema.sql thiếu COMMIT; sau migration {maDau}");
        var hetDau = commitDau + "COMMIT;".Length;

        var danhCuoi = sql.IndexOf($"'{maCuoi}'", hetDau - 1, StringComparison.Ordinal);
        Assert.True(danhCuoi > 0, $"schema.sql thiếu dòng lịch sử migration {maCuoi}");
        var commitCuoi = sql.IndexOf("COMMIT;", danhCuoi, StringComparison.Ordinal);
        Assert.True(commitCuoi > 0, $"schema.sql thiếu COMMIT; sau migration {maCuoi}");
        return (sql[..hetDau], sql[hetDau..(commitCuoi + "COMMIT;".Length)]);
    }

    private static (string Truoc, string Sau) TachMigrationShp002(string sql)
        => CatSchemaSql(sql, "20261213021124_Added_ShippingHub_CarriersAndShipments", "20261214091433_Added_ShippingHub_DiscrepancyChecks");

    /// <summary>TC-41 (a), tĩnh: phần schema của migration `SHP-002` KHÔNG đụng `ShpShipments` — không `ALTER`/`UPDATE`/`INSERT`/`DROP`/index mới/trigger trên bảng đó (chỉ được `REFERENCES` từ FK của `ShpDiscrepancies`).</summary>
    [Fact]
    public void TC41_migration_SHP002_khong_ALTER_UPDATE_INSERT_hay_index_tren_ShpShipments()
    {
        var (truoc, sau) = TachMigrationShp002(DocSchemaSql());

        Assert.Contains("20261214041701_Added_ShippingHub_ShipmentEventsAndDiscrepancies", sau, StringComparison.Ordinal);
        Assert.Contains("20261214091433_Added_ShippingHub_DiscrepancyChecks", sau, StringComparison.Ordinal);       // W21-2d0
        Assert.Equal(2, Regex.Matches(sau, "INSERT INTO \"__EFMigrationsHistory\"").Count); // đúng HAI migration sau SHP-001: SHP-002 (W21-2b) + 3 CHECK (W21-2d0)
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

    // ═════════════════════════ W21-2d0 (N252) — 3 CHECK của ShpDiscrepancies (D-544 Q4/Q5 + D-545 Q13) ═════════════════════════
    // Migration `20261214091433_Added_ShippingHub_DiscrepancyChecks`: expand-only, 3 `ADD CONSTRAINT … CHECK`; trước đó `ShpDiscrepancies` KHÔNG có CHECK nào.
    // 📌 Chuỗi trong assert gõ lại (không lấy từ hằng) — trừ ca đối chiếu hằng↔DB.

    private const string TenCkActualStatus = "CK_ShpDiscrepancies_ActualStatus";
    private const string TenCkActualCurrency = "CK_ShpDiscrepancies_ActualCurrency";
    private const string TenCkActualAmountCurrency = "CK_ShpDiscrepancies_ActualAmount_Currency";

    private async Task<List<(string Ten, string Def)>> CheckCuaAsync(string bang)
    {
        await using var cmd = _fixture.DataSource.CreateCommand("""
            select c.conname, pg_get_constraintdef(c.oid) from pg_constraint c join pg_class t on t.oid = c.conrelid
            where c.contype = 'c' and t.relname = $1 order by c.conname
            """);
        cmd.Parameters.AddWithValue(bang);
        var kq = new List<(string, string)>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            kq.Add((r.GetString(0), r.GetString(1)));
        return kq;
    }

    /// <summary>W21-2d0 (1): `ShpDiscrepancies` có ĐÚNG 3 CHECK đích danh (trước migration: 0), tên khớp hằng `CheckNames`, biểu thức đúng chữ `D-544`; toàn `Shp*` = 26 CHECK (12 cũ + 3 + 10 của SHP-003 W28-2a + 1 mốc giao WP-32).</summary>
    [Fact]
    public async Task W212d0_ShpDiscrepancies_co_dung_3_CHECK_dich_danh_ten_khop_hang_va_bieu_thuc_dung__toan_Shp_26_CHECK()
    {
        Assert.Equal(TenCkActualStatus, ShippingHubConsts.CheckNames.DiscrepancyActualStatus);
        Assert.Equal(TenCkActualCurrency, ShippingHubConsts.CheckNames.DiscrepancyActualCurrency);
        Assert.Equal(TenCkActualAmountCurrency, ShippingHubConsts.CheckNames.DiscrepancyActualAmountCurrency);

        var check = await CheckCuaAsync("ShpDiscrepancies");

        Assert.Equal(new[] { TenCkActualAmountCurrency, TenCkActualCurrency, TenCkActualStatus }, check.Select(c => c.Ten).OrderBy(x => x, StringComparer.Ordinal));
        var def = check.ToDictionary(c => c.Ten, c => c.Def);
        Assert.Contains("\"ActualStatus\" IS NOT NULL", def[TenCkActualStatus], StringComparison.Ordinal);
        Assert.Contains("ARRAY[0, 2]", def[TenCkActualStatus], StringComparison.Ordinal);                 // StatusMismatch = 0, WebhookOnly = 2
        Assert.Contains("^[A-Z]{3}$", def[TenCkActualCurrency], StringComparison.Ordinal);
        Assert.Contains("\"ActualAmount\" IS NULL", def[TenCkActualAmountCurrency], StringComparison.Ordinal);
        Assert.Contains("\"ActualCurrency\" IS NOT NULL", def[TenCkActualAmountCurrency], StringComparison.Ordinal);

        Assert.Equal(26, await DemAsync("""
            select count(*) from pg_constraint c join pg_class t on t.oid = c.conrelid
            where c.contype = 'c' and t.relname like 'Shp%' and c.conname like 'CK\_Shp%'
            """));
    }

    /// <summary>W21-2d0 (2): `StatusMismatch (0)`/`WebhookOnly (2)` + `ActualStatus` NULL ⇒ `23514` ĐÚNG tên CHECK (cấm giá trị giả — D-544 Q4); không để lại dòng.</summary>
    [Theory]
    [InlineData(0)] // StatusMismatch
    [InlineData(2)] // WebhookOnly
    public async Task W212d0_CK_ActualStatus_StatusMismatch_WebhookOnly_thieu_ActualStatus_23514(int kind)
    {
        var ship = await ChenShipmentDraftAsync();

        var loi = await LoiKhiChayAsync(ChenDiscrepancy, Dis(ship, null, "run-as", kind, actual: null));

        Assert.Equal("23514", loi.SqlState);
        Assert.Equal(TenCkActualStatus, loi.ConstraintName);
        Assert.Equal(0, await DemAsync("""select count(*) from "ShpDiscrepancies" where "ShipmentId" = $1""", ship));
    }

    /// <summary>
    /// W21-2d0 (2'): đối chứng — các `Kind` còn lại ghi được với `ActualStatus` NULL (`StuckInTransit 1`, `AmountMismatch 3`, `UnmappedStatusCode 4`, giữ chỗ `UnmatchedEvent 5`);
    /// và `StatusMismatch`/`WebhookOnly` CÓ `ActualStatus` vẫn lọt (CHECK không chặn nhầm đường hợp lệ).
    /// </summary>
    [Theory]
    [InlineData(1, null)]
    [InlineData(3, null)]
    [InlineData(4, null)]
    [InlineData(5, null)]
    [InlineData(0, 7)]
    [InlineData(2, 7)]
    public async Task W212d0_CK_ActualStatus_Kind_khac_hoac_co_ActualStatus_ghi_duoc(int kind, int? actual)
    {
        var ship = await ChenShipmentDraftAsync();

        await ChayAsync(ChenDiscrepancy, Dis(ship, null, "run-ok", kind, actual: actual));

        Assert.Equal(1, await DemAsync("""select count(*) from "ShpDiscrepancies" where "ShipmentId" = $1 and "Kind" = $2""", ship, kind));
    }

    /// <summary>W21-2d0 (3): `ActualCurrency` sai định dạng (chữ thường, lẫn số/ký hiệu, thiếu ký tự, rỗng) ⇒ `23514` `CK_…_ActualCurrency`; `ActualAmount` NULL nên không lẫn CHECK kia.</summary>
    [Theory]
    [InlineData("vnd")]
    [InlineData("Vnd")]
    [InlineData("V1D")]
    [InlineData("US$")]
    [InlineData("VN")]
    [InlineData("")]
    public async Task W212d0_CK_ActualCurrency_sai_dinh_dang_23514(string acur)
    {
        var ship = await ChenShipmentDraftAsync();

        var loi = await LoiKhiChayAsync(ChenDiscrepancy, Dis(ship, null, "run-ac", 3, acur: acur));

        Assert.Equal("23514", loi.SqlState);
        Assert.Equal(TenCkActualCurrency, loi.ConstraintName);
    }

    /// <summary>W21-2d0 (3'): `ActualCurrency` hợp lệ (`VND`, `USD`) lọt; `NULL` lọt khi KHÔNG có `ActualAmount` (NULL thoả CHECK định dạng).</summary>
    [Theory]
    [InlineData("VND")]
    [InlineData("USD")]
    [InlineData(null)]
    public async Task W212d0_CK_ActualCurrency_hop_le_hoac_NULL_khi_khong_co_ActualAmount_lot(string? acur)
    {
        var ship = await ChenShipmentDraftAsync();

        await ChayAsync(ChenDiscrepancy, Dis(ship, null, "run-acok", 3, acur: acur));

        Assert.Equal(acur, (string?)await ScalarAsync("""select "ActualCurrency" from "ShpDiscrepancies" where "ShipmentId" = @s""", ("s", ship)));
    }

    /// <summary>
    /// W21-2d0 (4): có `ActualAmount` mà `ActualCurrency` NULL ⇒ `23514` `CK_…_ActualAmount_Currency` — kể cả khi `Currency` (của ta) có giá trị (D-544 Q5: KHÔNG mượn `Currency`);
    /// `ActualAmount = 0` cũng là "có số tiền".
    /// </summary>
    [Theory]
    [InlineData(250000.5, "VND")]
    [InlineData(0, "VND")]
    [InlineData(10, null)]
    public async Task W212d0_CK_ActualAmount_Currency_co_so_tien_thieu_loai_tien_23514__khong_muon_Currency_cua_ta(double soTien, string? cur)
    {
        var ship = await ChenShipmentDraftAsync();

        var loi = await LoiKhiChayAsync(ChenDiscrepancy, Dis(ship, null, "run-aa", 3, exp: cur is null ? null : 1000m, act: (decimal)soTien, cur: cur, acur: null));

        Assert.Equal("23514", loi.SqlState);
        Assert.Equal(TenCkActualAmountCurrency, loi.ConstraintName);
        Assert.Equal(0, await DemAsync("""select count(*) from "ShpDiscrepancies" where "ShipmentId" = $1""", ship));
    }

    /// <summary>W21-2d0 (4'): có cả `ActualAmount` + `ActualCurrency` lọt (kể cả khác `Currency` của ta: VND vs USD — không quy đổi); không có số tiền + có loại tiền lọt.</summary>
    [Theory]
    [InlineData(250000.5, "VND", "VND")]
    [InlineData(10.25, "VND", "USD")]
    [InlineData(5, null, "USD")]
    public async Task W212d0_CK_ActualAmount_Currency_du_hai_ve_lot_ke_ca_khac_loai_tien_voi_Currency(double soTien, string? cur, string acur)
    {
        var ship = await ChenShipmentDraftAsync();

        await ChayAsync(ChenDiscrepancy, Dis(ship, null, "run-aaok", 3, exp: cur is null ? null : 1000m, act: (decimal)soTien, cur: cur, acur: acur));

        Assert.Equal(acur, (string?)await ScalarAsync("""select "ActualCurrency" from "ShpDiscrepancies" where "ShipmentId" = @s""", ("s", ship)));
    }

    [Fact]
    public async Task W212d0_CK_ActualAmount_Currency_khong_co_so_tien_thi_ActualCurrency_tuy_y__NULL_hoac_co_deu_lot()
    {
        var ship = await ChenShipmentDraftAsync();

        await ChayAsync(ChenDiscrepancy, Dis(ship, null, "run-n1", 3));                  // không số tiền, không loại tiền
        await ChayAsync(ChenDiscrepancy, Dis(ship, null, "run-n2", 1, acur: "USD"));     // không số tiền, có loại tiền

        Assert.Equal(2, await DemAsync("""select count(*) from "ShpDiscrepancies" where "ShipmentId" = $1""", ship));
    }

    // ── W21-2d0: migration expand-only ───────────────────────────────────────

    private const string MigrationCheckId = "20261214091433_Added_ShippingHub_DiscrepancyChecks";

    /// <summary>Tách `schema.sql` thành (đến hết migration SHP-002 `…ShipmentEventsAndDiscrepancies`, phần sau đó). Phần sau = CHỈ khối migration `W21-2d0` (đến hết `COMMIT;` của nó, D-558).</summary>
    private static (string Truoc, string Sau) TachMigrationDiscrepancyChecks(string sql)
        => CatSchemaSql(sql, "20261214041701_Added_ShippingHub_ShipmentEventsAndDiscrepancies", MigrationCheckId);

    /// <summary>W21-2d0 (5), tĩnh: migration CHỈ 3 `ADD CONSTRAINT … CHECK` trên `ShpDiscrepancies` — không `ADD/ALTER/DROP COLUMN`, không `CREATE`/`DROP`, không `UPDATE/INSERT` dữ liệu (trừ dòng lịch sử), không đụng bảng khác; đúng một dòng lịch sử.</summary>
    [Fact]
    public void W212d0_migration_chi_3_ADD_CONSTRAINT_CHECK_tren_ShpDiscrepancies__expand_only_khong_dung_bang_khac()
    {
        var (_, sau) = TachMigrationDiscrepancyChecks(DocSchemaSql());

        Assert.Contains(MigrationCheckId, sau, StringComparison.Ordinal);
        Assert.Single(Regex.Matches(sau, "INSERT INTO \"__EFMigrationsHistory\""));
        Assert.Equal(3, Regex.Matches(sau, "ALTER TABLE \"ShpDiscrepancies\" ADD CONSTRAINT \"CK_ShpDiscrepancies_[A-Za-z_]+\" CHECK \\(").Count);
        Assert.Equal(3, Regex.Matches(sau, "ALTER TABLE ").Count);                   // MỘT loại ALTER duy nhất, đúng 3 lần
        foreach (var ten in new[] { TenCkActualStatus, TenCkActualCurrency, TenCkActualAmountCurrency })
            Assert.Contains($"ADD CONSTRAINT \"{ten}\" CHECK", sau, StringComparison.Ordinal);

        Assert.DoesNotMatch(@"(?i)\b(DROP|CREATE|TRUNCATE|DELETE\s+FROM|UPDATE\s+""|ADD\s+COLUMN|ALTER\s+COLUMN|RENAME)\b", sau);
        Assert.DoesNotMatch(@"(?i)INSERT\s+INTO\s+""(?!__EFMigrationsHistory)", sau);
        Assert.DoesNotMatch(@"(?i)ALTER\s+TABLE\s+""(?!ShpDiscrepancies"")", sau);
    }

    /// <summary>
    /// W21-2d0 (5'), động, DB phụ: áp migration TRƯỚC `W21-2d0` rồi chèn dòng lệch HỢP LỆ (đủ loại `Kind`) ⇒ áp migration `W21-2d0` THÀNH CÔNG, dữ liệu 0 đổi, 3 CHECK có mặt;
    /// ở DB phụ thứ hai có dòng VI PHẠM từ thời chưa có CHECK (`StatusMismatch` + `ActualStatus` NULL) ⇒ migration thất bại `23514` NGUYÊN KHỐI (0 CHECK, không dòng lịch sử) — không âm thầm bỏ qua/sửa dữ liệu.
    /// </summary>
    [Fact]
    public async Task W212d0_migration_ap_len_du_lieu_hop_le_thanh_cong_0_doi__len_dong_vi_pham_that_bai_23514_nguyen_khoi()
    {
        var (truoc, sau) = TachMigrationDiscrepancyChecks(DocSchemaSql());
        var tenDb1 = "shp002_2d0a_" + Guid.NewGuid().ToString("N")[..10];
        var tenDb2 = "shp002_2d0b_" + Guid.NewGuid().ToString("N")[..10];
        await ChayAsync($"create database \"{tenDb1}\"");   // tên do chính test sinh (chữ-số), không phải đầu vào ngoài
        await ChayAsync($"create database \"{tenDb2}\"");
        try
        {
            async Task ChayDsAsync(NpgsqlDataSource ds, string sql, params (string Ten, object? GiaTri)[] ps)
            {
                await using var cmd = ds.CreateCommand(sql);
                foreach (var (ten, giaTri) in ps)
                    cmd.Parameters.AddWithValue(ten, giaTri ?? DBNull.Value);
                await cmd.ExecuteNonQueryAsync();
            }

            async Task<List<string>> DocDsAsync(NpgsqlDataSource ds, string sql)
            {
                await using var cmd = ds.CreateCommand(sql);
                var kq = new List<string>();
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    kq.Add(r.GetString(0));
                return kq;
            }

            async Task<Guid> ChenVanDonAsync(NpgsqlDataSource ds)
            {
                var id = Guid.NewGuid();
                await ChayDsAsync(ds, ChenShipment, Ship(id, null, 10, 4));
                return id;
            }

            NpgsqlDataSource Mo(string db) => NpgsqlDataSource.Create(new NpgsqlConnectionStringBuilder(_fixture.ConnectionString) { Database = db, Pooling = false }.ConnectionString);

            // ── DB 1: dữ liệu hợp lệ ⇒ migration thành công, 0 đổi ──
            await using (var ds1 = Mo(tenDb1))
            {
                await ChayDsAsync(ds1, truoc);
                Assert.Empty(await DocDsAsync(ds1, """select conname from pg_constraint c join pg_class t on t.oid = c.conrelid where t.relname = 'ShpDiscrepancies' and c.contype = 'c'"""));

                var ship = await ChenVanDonAsync(ds1);
                await ChayDsAsync(ds1, ChenDiscrepancy, Dis(ship, null, "r0", 0, actual: 7));
                await ChayDsAsync(ds1, ChenDiscrepancy, Dis(ship, null, "r1", 1));
                await ChayDsAsync(ds1, ChenDiscrepancy, Dis(ship, null, "r2", 2, actual: 7));
                await ChayDsAsync(ds1, ChenDiscrepancy, Dis(ship, null, "r3", 3, exp: 1000m, act: 5m, cur: "VND", acur: "USD"));
                await ChayDsAsync(ds1, ChenDiscrepancy, Dis(ship, null, "r4", 4));

                const string Chup = """
                    select "Id"::text || '|' || "Kind" || '|' || coalesce("ActualStatus"::text, '') || '|' || coalesce("ActualAmount"::text, '') || '|' || coalesce("Currency", '') || '|' || coalesce("ActualCurrency", '')
                    from "ShpDiscrepancies" order by "Id"
                    """;
                var truocDuLieu = await DocDsAsync(ds1, Chup);
                Assert.Equal(5, truocDuLieu.Count);

                await ChayDsAsync(ds1, sau);

                Assert.Equal(truocDuLieu, await DocDsAsync(ds1, Chup));
                Assert.Equal(
                    new[] { TenCkActualAmountCurrency, TenCkActualCurrency, TenCkActualStatus },
                    (await DocDsAsync(ds1, """select conname from pg_constraint c join pg_class t on t.oid = c.conrelid where t.relname = 'ShpDiscrepancies' and c.contype = 'c'""")).OrderBy(x => x, StringComparer.Ordinal));
                Assert.Single(await DocDsAsync(ds1, $"""select "MigrationId" from "__EFMigrationsHistory" where "MigrationId" = '{MigrationCheckId}'"""));
            }

            // ── DB 2: dòng vi phạm có từ trước ⇒ migration thất bại nguyên khối ──
            await using (var ds2 = Mo(tenDb2))
            {
                await ChayDsAsync(ds2, truoc);
                var ship = await ChenVanDonAsync(ds2);
                await ChayDsAsync(ds2, ChenDiscrepancy, Dis(ship, null, "r0", 0, actual: null));   // StatusMismatch thiếu ActualStatus — chưa có CHECK nên ghi được

                var ex = await Assert.ThrowsAsync<PostgresException>(() => ChayDsAsync(ds2, sau));

                Assert.Equal("23514", ex.SqlState);
                Assert.Empty(await DocDsAsync(ds2, """select conname from pg_constraint c join pg_class t on t.oid = c.conrelid where t.relname = 'ShpDiscrepancies' and c.contype = 'c'"""));
                Assert.Empty(await DocDsAsync(ds2, $"""select "MigrationId" from "__EFMigrationsHistory" where "MigrationId" = '{MigrationCheckId}'"""));
                Assert.Single(await DocDsAsync(ds2, """select "Kind"::text from "ShpDiscrepancies" """)); // dòng gốc còn nguyên
            }
        }
        finally
        {
            await ChayAsync($"drop database if exists \"{tenDb1}\" with (force)");
            await ChayAsync($"drop database if exists \"{tenDb2}\" with (force)");
        }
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
