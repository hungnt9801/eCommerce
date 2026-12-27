using System.Text.RegularExpressions;
using eCommerce.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `REP-002` (`WP-32` lát 2c) — migration `Wp32_BaoCao_LaiGop` và ba CHECK của nó trên PostgreSQL 17 thật: TC-78 (`D-704`), TC-92 (`D-692`).
/// SQL migration sinh tại chỗ từ assembly đã biên dịch, nên sửa `Up()` là thấy ngay. Phần "chèn qua EF" của TC-78 nằm ở
/// `ReportingCongKyChotHostTests.GiaVon` (job thật ghi fact có `CostMissing = false`).
/// </summary>
[Collection("postgres")]
public class PostgreSqlWp32LaiGopSchemaTests(PostgreSqlSchemaFixture fixture)
{
    private const string MigrationTruoc = "20261226134601_Added_ShippingHub_ProviderDeliveredAt";
    private const string MigrationLaiGop = "20261227025615_Wp32_BaoCao_LaiGop";

    private static async Task<int> ChayAsync(NpgsqlDataSource ds, string sql, params object?[] ps)
    {
        await using var cmd = ds.CreateCommand(sql);
        foreach (var p in ps)
        {
            cmd.Parameters.AddWithValue(p ?? DBNull.Value);
        }

        return await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<long> DemAsync(NpgsqlDataSource ds, string sql)
    {
        await using var cmd = ds.CreateCommand(sql);
        return (long)(await cmd.ExecuteScalarAsync())!;
    }

    private static async Task KiemChanAsync(string rangBuoc, Func<Task> chen)
    {
        var ex = await Assert.ThrowsAsync<PostgresException>(chen);
        Assert.Equal((PostgresErrorCodes.CheckViolation, rangBuoc), (ex.SqlState, ex.ConstraintName));
    }

    /// <summary>Chèn một fact; <paramref name="cotGiaVon"/> trống ⇒ câu chèn không nhắc hai cột mới, như code trước `WP-32`.</summary>
    private static Task<int> ChenFactAsync(NpgsqlDataSource ds, (bool Thieu, decimal? Gia)? cotGiaVon)
        => ChayAsync(ds,
            $"""
            insert into "RptFactSalesLines"
                ("Id","BusinessDate","Nguon","DocumentId","SourceLineId","DocumentNumber","Sku","Quantity","UnitPrice","LineDiscount",
                 "LineAmount","VatAmount","OccurredAtUtc","CreationTime"{(cotGiaVon is null ? "" : ""","CostMissing","CostUnitAmount" """)})
            values (gen_random_uuid(), date '2026-12-05', 1, gen_random_uuid(), gen_random_uuid(), 'R2C', 'R2C', 1, 100, 0,
                    100, 0, now(), now(){(cotGiaVon is null ? "" : ", $1, $2::numeric")})
            """,
            cotGiaVon is { } x ? [x.Thieu, x.Gia] : []);

    private static readonly string[] NamCotPhi =
        ["ChannelFeeAmount", "ShippingFeeActualAmount", "SettlementPendingCount", "ShippingFeeMissingCount", "ChannelFeeMissingCount"];

    /// <summary>Chèn một ô có đúng các cột phí này bằng `0`; mỗi lần một ngày khác để không đụng unique `(ngày, nguồn)`.</summary>
    private static Task<int> ChenOAsync(NpgsqlDataSource ds, params string[] cotPhi)
        => ChayAsync(ds,
            $"""
            insert into "RptAggDailySales"
                ("Id","BusinessDate","Nguon","DocumentCount","LineCount","Quantity","LineAmountTotal","DocumentDiscountTotal","Revenue",
                 "VatTotal","AggregatedAtUtc","CreationTime"{string.Concat(cotPhi.Select(x => $",\"{x}\""))})
            values (gen_random_uuid(), $1, 1, 1, 1, 1, 100, 0, 100, 0, now(), now(){string.Concat(cotPhi.Select(_ => ",0"))})
            """,
            new DateOnly(2023, 1, 1).AddDays(Interlocked.Increment(ref _soO)));

    private static int _soO;

    private static string SqlMigration()
    {
        var options = new DbContextOptionsBuilder<eCommerceDbContext>().UseNpgsql("Host=khong-ket-noi;Database=khong-ket-noi").Options;
        using var db = new eCommerceDbContext(options);
        return db.GetService<IMigrator>().GenerateScript(MigrationTruoc, MigrationLaiGop);
    }

    /// <summary>`schema.sql` tách ở migration này: phần đứng trước, và khối của chính nó.</summary>
    private static (string Truoc, string Khoi) TachSchema()
    {
        var sql = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Assets", "schema.sql"));

        int HetKhoi(string ma)
        {
            var i = sql.IndexOf($"'{ma}'", StringComparison.Ordinal);
            Assert.True(i > 0, $"schema.sql thiếu migration {ma}");
            return sql.IndexOf("COMMIT;", i, StringComparison.Ordinal) + "COMMIT;".Length;
        }

        var dau = HetKhoi(MigrationTruoc);
        return (sql[..dau], sql[dau..HetKhoi(MigrationLaiGop)]);
    }

    private static string[] DongCoChu(string sql)
        => sql.Replace("\uFEFF", string.Empty).Split('\n').Select(x => x.TrimEnd()).Where(x => x.Length > 0).ToArray();

    [Fact]
    public void Khoi_LaiGop_trong_schema_sql_trung_script_EF__chi_them_cot_va_CHECK()
    {
        var sql = SqlMigration();

        Assert.Equal(DongCoChu(sql), DongCoChu(TachSchema().Khoi));
        Assert.DoesNotMatch(@"(?i)\b(DROP|TRUNCATE|DELETE\s+FROM|UPDATE\s+""|ALTER\s+COLUMN|RENAME)\b", sql);
        Assert.Equal(10, Regex.Matches(sql, "ALTER TABLE \"(RptFactSalesLines|RptAggDailySales)\" ADD ").Count);   // 7 cột + 3 CHECK
    }

    [Fact]
    public async Task TC78_TC92_migration_tren_bang_DA_CO_du_lieu__dong_cu_la_chua_chup__CHECK_co_hieu_luc()
    {
        var tenDb = "rep002_tc78_" + Guid.NewGuid().ToString("N")[..10];
        await ChayAsync(fixture.DataSource, $"create database \"{tenDb}\"");

        try
        {
            await using var ds = NpgsqlDataSource.Create(
                new NpgsqlConnectionStringBuilder(fixture.ConnectionString) { Database = tenDb, Pooling = false }.ConnectionString);
            await ChayAsync(ds, TachSchema().Truoc);

            await ChenFactAsync(ds, null);
            await ChenFactAsync(ds, null);
            await ChenOAsync(ds);

            await ChayAsync(ds, SqlMigration());

            Assert.Equal(2, await DemAsync(ds,
                """select count(*) from "RptFactSalesLines" where "CostMissing" and "CostUnitAmount" is null"""));
            Assert.Equal(1, await DemAsync(ds,
                $"""select count(*) from "RptAggDailySales" where num_nulls({string.Join(',', NamCotPhi.Select(x => $"\"{x}\""))}) = 5"""));

            // Lùi bản triển khai: code cũ không nhắc các cột mới vẫn ghi được, và dòng của nó mang nghĩa "chưa chụp".
            await ChenFactAsync(ds, null);
            await ChenOAsync(ds);
            Assert.Equal(3, await DemAsync(ds, """select count(*) from "RptFactSalesLines" where "CostMissing" """));

            await KiemChanAsync("CK_RptFactSalesLines_GiaVon_CoCo", () => ChenFactAsync(ds, (false, null)));
            await KiemChanAsync("CK_RptAggDailySales_Phi_CungCo", () => ChenOAsync(ds, NamCotPhi[..4]));
        }
        finally
        {
            await ChayAsync(fixture.DataSource, $"drop database if exists \"{tenDb}\" with (force)");
        }
    }

    [Fact]
    public async Task TC78_CHECK_gia_von__co_va_so_khong_duoc_noi_nguoc__0_duoc_nhan__am_bi_chan()
    {
        var ds = fixture.DataSource;

        await KiemChanAsync("CK_RptFactSalesLines_GiaVon_CoCo", () => ChenFactAsync(ds, (false, null)));
        await KiemChanAsync("CK_RptFactSalesLines_GiaVon_CoCo", () => ChenFactAsync(ds, (true, 100m)));
        await KiemChanAsync("CK_RptFactSalesLines_GiaVon_KhongAm", () => ChenFactAsync(ds, (false, -0.0001m)));

        Assert.Equal(1, await ChenFactAsync(ds, (false, 0m)));
        Assert.Equal(1, await ChenFactAsync(ds, (false, 12345.6789m)));
        Assert.Equal(1, await ChenFactAsync(ds, (true, null)));
    }

    [Fact]
    public async Task TC92_CHECK_nam_cot_phi_cung_co_hoac_cung_NULL()
    {
        var ds = fixture.DataSource;

        foreach (var thieu in NamCotPhi)   // bốn trên năm cột, lần lượt thiếu từng cột
        {
            await KiemChanAsync("CK_RptAggDailySales_Phi_CungCo", () => ChenOAsync(ds, NamCotPhi.Except([thieu]).ToArray()));
        }

        await KiemChanAsync("CK_RptAggDailySales_Phi_CungCo", () => ChenOAsync(ds, NamCotPhi[0]));

        Assert.Equal(1, await ChenOAsync(ds, NamCotPhi));
        Assert.Equal(1, await ChenOAsync(ds));
    }
}
