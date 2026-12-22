using System.Text.RegularExpressions;
using eCommerce.EntityFrameworkCore;
using eCommerce.ShippingHub.Shipments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `SHP-003` lát `W28-2a` (phiên `N287`) — hàng rào DB của `ShpCodAdjustments`/`ShpCodRecords` trên **PostgreSQL 17 thật**, schema sinh từ chính migration
/// `20261222161346_Added_ShippingHub_Cod` (riêng `TC-60` (d) chạy script sinh tại chỗ từ migration đã biên dịch). Phủ `TC-29` (CHECK), `TC-49` phần SQL thô (partial UNIQUE), `TC-60` (d) (backfill trên DB có dữ liệu + chạy lại), `TC-64` (a)(b).
/// Tên index/NND/CHECK đích danh nằm ở `PostgreSqlShippingHubSchemaTests`. Phần đi qua app service/handler: `TC-49` (`0313`) ⇒ `W28-2b`; `TC-60` (a)(b)(c)(e)(f) ⇒ `W28-2c`/`W28-2d`.
/// </summary>
[Collection("postgres")]
public class PostgreSqlShippingHubShp003SchemaTests(PostgreSqlSchemaFixture fixture)
{
    private const string MigrationTruoc = "20261215115820_Added_Addr003_LedgerCodeSchemaVersionChecks";
    private const string MigrationCod = "20261222161346_Added_ShippingHub_Cod";

    private static async Task<int> ChayAsync(NpgsqlDataSource ds, string sql, params (string Ten, object? GiaTri)[] ps)
    {
        await using var cmd = ds.CreateCommand(sql);
        foreach (var (ten, giaTri) in ps)
            cmd.Parameters.AddWithValue(ten, giaTri ?? DBNull.Value);
        return await cmd.ExecuteNonQueryAsync();
    }

    private async Task LoiAsync(string sqlState, string rangBuoc, string sql, params (string Ten, object? GiaTri)[] ps)
    {
        var ex = await Assert.ThrowsAsync<PostgresException>(() => ChayAsync(fixture.DataSource, sql, ps));
        Assert.Equal((sqlState, rangBuoc), (ex.SqlState, ex.ConstraintName));
    }

    private const string ChenYeuCau = """
        insert into "ShpCodAdjustments" ("Id","TenantId","ShipmentId","AttemptNo","OldCodAmount","NewCodAmount","Currency","Reason","Status","RequiresOtp",
          "OtpSentAtUtc","OtpAttemptCount","IdempotencyKey","PayloadHash","ConfirmedAtUtc","RequestedBy","RequestedAtUtc")
        values (gen_random_uuid(),@tenant,@ship,@no,@old,@new,@cur,@reason,@status,@otp,@sent,0,@key,repeat('a',64),@confirmed,gen_random_uuid(),now())
        """;

    /// <summary>Dòng hợp lệ cho mọi trạng thái (đủ dấu vết OTP + xác nhận); mỗi ca phá ĐÚNG một điều kiện.</summary>
    private static (string, object?)[] YeuCau(Guid ship, int status = 0, int no = 1, Guid? tenant = null, decimal old = 250000m, decimal moi = 300000m, string cur = "VND",
        string reason = "Khach doi so luong", bool otp = true, bool coSent = true, bool coConfirmed = true, string? key = null)
        =>
        [
            ("tenant", tenant), ("ship", ship), ("no", no), ("old", old), ("new", moi), ("cur", cur), ("reason", reason), ("status", status), ("otp", otp),
            ("sent", coSent ? DateTime.UtcNow : (DateTime?)null), ("key", key ?? "k-" + Guid.NewGuid().ToString("N")), ("confirmed", coConfirmed ? DateTime.UtcNow : (DateTime?)null),
        ];

    // ── TC-29 ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task TC29_CHECK_ShpCodAdjustments_chan_o_DB_khi_bo_qua_tang_ung_dung()
    {
        async Task Chan(string ck, (string, object?)[] dong) => await LoiAsync("23514", ck, ChenYeuCau, dong);
        var s = Guid.NewGuid();

        await Chan("CK_ShpCodAdjustments_ConfirmedAt", YeuCau(s, status: 5, coConfirmed: false));
        await Chan("CK_ShpCodAdjustments_OtpRequiresOtp", YeuCau(s, status: 2, otp: false));
        await Chan("CK_ShpCodAdjustments_OtpRequiresOtp", YeuCau(s, status: 3, otp: false));
        await Chan("CK_ShpCodAdjustments_OtpSentAt", YeuCau(s, status: 2, coSent: false));
        await Chan("CK_ShpCodAdjustments_OtpSentAt", YeuCau(s, status: 3, coSent: false));
        await Chan("CK_ShpCodAdjustments_TienKhongAm", YeuCau(s, moi: -1m));
        await Chan("CK_ShpCodAdjustments_TienKhongAm", YeuCau(s, old: -1m));
        await Chan("CK_ShpCodAdjustments_Currency", YeuCau(s, cur: "vnd"));
        await Chan("CK_ShpCodAdjustments_Reason", YeuCau(s, reason: "   ngan      "));

        // đối chứng: cùng dòng nhưng đủ điều kiện ⇒ lọt ở mọi trạng thái, mỗi vận đơn một dòng
        foreach (var st in Enum.GetValues<CodAdjustmentStatus>())
            Assert.Equal(1, await ChayAsync(fixture.DataSource, ChenYeuCau, YeuCau(Guid.NewGuid(), status: (int)st)));
        Assert.Equal(1, await ChayAsync(fixture.DataSource, ChenYeuCau, YeuCau(Guid.NewGuid(), status: 0, otp: false, coSent: false, coConfirmed: false, moi: 0m)));
    }

    // ── TC-49 (SQL thô) ──────────────────────────────────────────────────────

    /// <summary>TC-49: vận đơn đã có một yêu cầu chưa hấp thụ (0,1,2,3,6) ⇒ dòng chưa hấp thụ thứ hai `23505` THEO TÊN, cả khi `TenantId = NULL`; yêu cầu cũ hấp thụ (4,5,7,8) ⇒ lọt.</summary>
    [Fact]
    public async Task TC49_toi_da_mot_yeu_cau_chua_hap_thu_moi_van_don__TenantId_NULL_va_tenant_cu_the()
    {
        foreach (var tenant in new Guid?[] { null, Guid.NewGuid() })
        {
            foreach (var a in Enum.GetValues<CodAdjustmentStatus>())
            {
                var ship = Guid.NewGuid();
                await ChayAsync(fixture.DataSource, ChenYeuCau, YeuCau(ship, (int)a, 1, tenant));
                if ((int)a is 0 or 1 or 2 or 3 or 6)
                {
                    foreach (var b in new[] { 0, 1, 2, 3, 6 })
                        await LoiAsync("23505", "UX_ShpCodAdjustments_TenantId_ShipmentId_Open", ChenYeuCau, YeuCau(ship, b, 2, tenant));
                    await ChayAsync(fixture.DataSource, ChenYeuCau, YeuCau(ship, 7, 2, tenant)); // dòng hấp thụ không chiếm chỗ
                }
                else
                {
                    await ChayAsync(fixture.DataSource, ChenYeuCau, YeuCau(ship, 0, 2, tenant));
                }
            }
        }
    }

    [Fact]
    public async Task BR12_IdempotencyKey_va_AttemptNo_trung_bi_chan_23505_ca_khi_TenantId_NULL()
    {
        foreach (var tenant in new Guid?[] { null, Guid.NewGuid() })
        {
            var (ship, key) = (Guid.NewGuid(), "k-" + Guid.NewGuid().ToString("N"));
            await ChayAsync(fixture.DataSource, ChenYeuCau, YeuCau(ship, 7, 1, tenant, key: key));
            await LoiAsync("23505", "UX_ShpCodAdjustments_TenantId_IdempotencyKey", ChenYeuCau, YeuCau(Guid.NewGuid(), 7, 1, tenant, key: key));
            await LoiAsync("23505", "UX_ShpCodAdjustments_TenantId_ShipmentId_AttemptNo", ChenYeuCau, YeuCau(ship, 7, 1, tenant));
            await ChayAsync(fixture.DataSource, ChenYeuCau, YeuCau(ship, 7, 1, Guid.NewGuid(), key: key)); // tenant khác ⇒ lọt
        }
    }

    // ── TC-64 (a)(b) + CHECK còn lại của ShpCodRecords ───────────────────────

    private const string ChenDongCod = """
        insert into "ShpCodRecords" ("Id","TenantId","ShipmentId","OrderId","Amount","Currency","Status","CollectedAtUtc","ReconLineId","ReconMatchedAtUtc")
        values (gen_random_uuid(),@tenant,@ship,gen_random_uuid(),@amount,'VND',@status,@collected,@line,@matched)
        """;

    private static (string, object?)[] DongCod(int status, bool coThu = true, bool coDong = true, bool coLuc = true, decimal amount = 300000m, Guid? ship = null)
        =>
        [
            ("tenant", null), ("ship", ship ?? Guid.NewGuid()), ("amount", amount), ("status", status), ("collected", coThu ? DateTime.UtcNow : (DateTime?)null),
            ("line", coDong ? Guid.NewGuid() : (Guid?)null), ("matched", coLuc ? DateTime.UtcNow : (DateTime?)null),
        ];

    [Fact]
    public async Task TC64_ShpCodRecords_da_thu_khong_co_dong_doi_soat_bi_chan_23514()
    {
        foreach (var st in new[] { 1, 2, 3 }) // (a) Collected/Remitted/Reconciled thiếu dòng REC-003
            await LoiAsync("23514", "CK_ShpCodRecords_ReconLine", ChenDongCod, DongCod(st, coDong: false, coLuc: false));
        await LoiAsync("23514", "CK_ShpCodRecords_ReconPair", ChenDongCod, DongCod(0, coLuc: false));                 // (b)
        await LoiAsync("23514", "CK_ShpCodRecords_ReconPair", ChenDongCod, DongCod(0, coDong: false));
        await LoiAsync("23514", "CK_ShpCodRecords_CollectedAt", ChenDongCod, DongCod(1, coThu: false));
        await LoiAsync("23514", "CK_ShpCodRecords_AmountKhongAm", ChenDongCod, DongCod(0, amount: -1m));

        foreach (var st in Enum.GetValues<ShipmentCodRecordStatus>()) // đối chứng
            Assert.Equal(1, await ChayAsync(fixture.DataSource, ChenDongCod, DongCod((int)st)));
        var ship = Guid.NewGuid();
        await ChayAsync(fixture.DataSource, ChenDongCod, DongCod(0, coThu: false, coDong: false, coLuc: false, ship: ship));
        await LoiAsync("23505", "UX_ShpCodRecords_TenantId_ShipmentId", ChenDongCod, DongCod(4, ship: ship));
    }

    // ── TC-60 (d): migration trên DB có dữ liệu ──────────────────────────────

    private static (string Truoc, string Sau) TachMigration()
    {
        var sql = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Assets", "schema.sql"));
        int HetKhoi(string ma)
        {
            var i = sql.IndexOf($"'{ma}'", StringComparison.Ordinal);
            Assert.True(i > 0, $"schema.sql thiếu migration {ma}");
            return sql.IndexOf("COMMIT;", i, StringComparison.Ordinal) + "COMMIT;".Length;
        }

        var dau = HetKhoi(MigrationTruoc);
        return (sql[..dau], sql[dau..HetKhoi(MigrationCod)]);
    }

    /// <summary>
    /// SQL của migration COD sinh TẠI CHỖ từ assembly migration đã biên dịch (như `dotnet ef migrations script`, không kết nối DB) ⇒ sửa `Up()` là các ca dưới thấy ngay,
    /// không phụ thuộc việc có sinh lại `schema.sql` hay không.
    /// </summary>
    private static string SqlMigrationCod()
    {
        var options = new DbContextOptionsBuilder<eCommerceDbContext>().UseNpgsql("Host=khong-ket-noi;Database=khong-ket-noi").Options;
        using var db = new eCommerceDbContext(options);
        return db.GetService<IMigrator>().GenerateScript(MigrationTruoc, MigrationCod);
    }

    /// <summary>Các dòng có chữ, bỏ khác biệt xuống dòng/BOM — để so hai bản SQL.</summary>
    private static string[] DongCoChu(string sql)
        => sql.Replace("\uFEFF", string.Empty).Split('\n').Select(l => l.TrimEnd()).Where(l => l.Length > 0).ToArray();

    /// <summary>`schema.sql` (DB của mọi ca integration) phải đúng là script EF sinh từ migration — sửa tay hoặc quên sinh lại ⇒ đỏ.</summary>
    [Fact]
    public void Khoi_Cod_trong_schema_sql_trung_script_EF_sinh_tu_migration()
        => Assert.Equal(DongCoChu(SqlMigrationCod()), DongCoChu(TachMigration().Sau));

    /// <summary>Tĩnh: expand-only — 0 DROP/ALTER COLUMN/UPDATE/DELETE; `ShpShipments` chỉ thêm 1 cột nullable + 1 index; dữ liệu chỉ có câu backfill.</summary>
    [Fact]
    public void Migration_Cod_expand_only()
    {
        var sau = SqlMigrationCod();
        Assert.DoesNotMatch(@"(?i)\b(DROP|TRUNCATE|DELETE\s+FROM|UPDATE\s+""|ALTER\s+COLUMN|RENAME)\b", sau);
        Assert.Equal(["ALTER TABLE \"ShpShipments\" ADD \"CodLastConfirmedAtUtc\" timestamp with time zone;"], Regex.Matches(sau, "ALTER TABLE [^;]*;").Select(m => m.Value));
        Assert.Equal(["ShpCodRecords", "__EFMigrationsHistory"], Regex.Matches(sau, "INSERT INTO \"([^\"]+)\"").Select(m => m.Groups[1].Value));
    }

    [Fact]
    public async Task TC60d_backfill_dung_3_dong_tren_DB_co_san_van_don__chay_lai_khong_them_dong()
    {
        var truoc = TachMigration().Truoc;   // DB "trước migration": mọi migration đứng trước COD
        var sau = SqlMigrationCod();         // migration THẬT đang biên dịch
        var backfill = Regex.Match(sau, "INSERT INTO \"ShpCodRecords\"[^;]*;").Value;
        Assert.Contains("ON CONFLICT", backfill, StringComparison.Ordinal);
        var tenDb = "shp003_tc60_" + Guid.NewGuid().ToString("N")[..10];
        await ChayAsync(fixture.DataSource, $"create database \"{tenDb}\"");
        try
        {
            await using var ds = NpgsqlDataSource.Create(new NpgsqlConnectionStringBuilder(fixture.ConnectionString) { Database = tenDb, Pooling = false }.ConnectionString);
            await ChayAsync(ds, truoc);

            async Task<Guid> VanDon(ShipmentStatus st, decimal cod, bool coMa, Guid? tenant = null)
            {
                var id = Guid.NewGuid();
                await ChayAsync(ds, """
                    insert into "ShpShipments" ("Id","TenantId","OrderId","Generation","ProviderCode","ClientOrderCode","ProviderTrackingCode","Status","StatusSource","ConfirmedAtUtc",
                      "ReconcileAttemptCount","CodAmount","CodCurrency","ShippingFee","ShippingFeeCurrency","SubmitAttemptCount","CreatedAtUtc")
                    values (@id,@tenant,@order,1,'ghn',@client,@track,@status,1,now(),0,@cod,'VND',15000,'VND',0,now())
                    """, ("id", id), ("tenant", tenant), ("order", Guid.NewGuid()), ("client", "C-" + id.ToString("N")), ("track", coMa ? "T-" + id.ToString("N") : null), ("status", (int)st), ("cod", cod));
                return id;
            }

            var created = await VanDon(ShipmentStatus.Created, 250000m, coMa: true);
            var delivered = await VanDon(ShipmentStatus.Delivered, 0m, coMa: true);
            var cancelled = await VanDon(ShipmentStatus.Cancelled, 120000m, coMa: true);
            await VanDon(ShipmentStatus.Draft, 90000m, coMa: false);
            var tenantB = Guid.NewGuid();

            async Task<List<string>> DocAsync()
            {
                await using var cmd = ds.CreateCommand("""
                    select r."ShipmentId"::text || '|' || r."Status" || '|' || (r."Amount" = s."CodAmount") || '|' || r."Currency" || '|' || (r."OrderId" = s."OrderId")
                         || '|' || (r."TenantId" is not distinct from s."TenantId") || '|' || (r."ReconLineId" is null)
                    from "ShpCodRecords" r join "ShpShipments" s on s."Id" = r."ShipmentId" order by 1
                    """);
                var kq = new List<string>();
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    kq.Add(r.GetString(0));
                return kq;
            }

            await ChayAsync(ds, sau);
            var mong = new[] { $"{created}|0|true|VND|true|true|true", $"{delivered}|0|true|VND|true|true|true", $"{cancelled}|4|true|VND|true|true|true" }.OrderBy(x => x, StringComparer.Ordinal);
            Assert.Equal(mong, (await DocAsync()).OrderBy(x => x, StringComparer.Ordinal));

            Assert.Equal(0, await ChayAsync(ds, backfill)); // lần hai: 0 dòng, không 23505 — kể cả TenantId NULL
            var hoan = await VanDon(ShipmentStatus.Returned, 70000m, coMa: true, tenantB);
            Assert.Equal(1, await ChayAsync(ds, backfill)); // chỉ bù dòng còn thiếu, đúng tenant của vận đơn
            Assert.Contains($"{hoan}|4|true|VND|true|true|true", await DocAsync());
            Assert.Equal(4, (await DocAsync()).Count);
        }
        finally
        {
            await ChayAsync(fixture.DataSource, $"drop database if exists \"{tenDb}\" with (force)");
        }
    }
}
