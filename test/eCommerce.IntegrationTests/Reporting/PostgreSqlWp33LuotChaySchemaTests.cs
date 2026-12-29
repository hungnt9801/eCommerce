using System.Text.RegularExpressions;
using eCommerce.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace eCommerce.IntegrationTests;

/// <summary>`REP-003-arch` §7.1 — migration `Wp33_LuotChay_AttemptNo`: chỉ thêm cột có mặc định; dòng cũ và code cũ nhận `0`.</summary>
[Collection("postgres")]
public class PostgreSqlWp33LuotChaySchemaTests(PostgreSqlSchemaFixture fixture)
{
    private const string MigrationTruoc = "20261227025615_Wp32_BaoCao_LaiGop";
    private const string MigrationLuotChay = "20261229011604_Wp33_LuotChay_AttemptNo";

    private static string SqlMigration()
    {
        var options = new DbContextOptionsBuilder<eCommerceDbContext>().UseNpgsql("Host=khong-ket-noi;Database=khong-ket-noi").Options;
        using var db = new eCommerceDbContext(options);
        return db.GetService<IMigrator>().GenerateScript(MigrationTruoc, MigrationLuotChay);
    }

    /// <summary>Cắt theo MÃ migration (`D-558`): phần đứng trước, và đúng khối của migration này.</summary>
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
        return (sql[..dau], sql[dau..HetKhoi(MigrationLuotChay)]);
    }

    private static string[] DongCoChu(string sql)
        => sql.Replace("\uFEFF", string.Empty).Split('\n').Select(x => x.TrimEnd()).Where(x => x.Length > 0).ToArray();

    [Fact]
    public void Khoi_LuotChay_trong_schema_sql_trung_script_EF__chi_them_mot_cot()
    {
        var sql = SqlMigration();

        Assert.Equal(DongCoChu(sql), DongCoChu(TachSchema().Khoi));
        Assert.DoesNotMatch(@"(?i)\b(DROP|TRUNCATE|DELETE\s+FROM|UPDATE\s+""|ALTER\s+COLUMN|RENAME)\b", sql);
        Assert.Equal(
            ["ALTER TABLE \"RepRunLogs\" ADD \"AttemptNo\" integer NOT NULL DEFAULT 0;"],
            Regex.Matches(sql, "ALTER TABLE [^;]*;").Select(x => x.Value));
    }

    [Fact]
    public async Task Dong_co_truoc_migration_va_code_cu_deu_co_AttemptNo_0()
    {
        static async Task ChayAsync(NpgsqlDataSource ds, string sql)
        {
            await using var cmd = ds.CreateCommand(sql);
            await cmd.ExecuteNonQueryAsync();
        }

        const string chen = """
            insert into "RepRunLogs"
                ("Id","JobName","Projection","Status","FromDate","ToDate","WindowsTotal","WindowsDone","RowsWritten","Reason",
                 "IdempotencyKey","CreationTime")
            values (gen_random_uuid(), 'Rebuild', 0, 2, date '2026-12-01', date '2026-12-01', 1, 1, 0, 'Lượt có trước migration',
                    gen_random_uuid()::text, now())
            """;

        var tenDb = "wp33_attempt_" + Guid.NewGuid().ToString("N")[..10];
        await ChayAsync(fixture.DataSource, $"create database \"{tenDb}\"");

        try
        {
            await using var ds = NpgsqlDataSource.Create(
                new NpgsqlConnectionStringBuilder(fixture.ConnectionString) { Database = tenDb, Pooling = false }.ConnectionString);
            await ChayAsync(ds, TachSchema().Truoc);
            await ChayAsync(ds, chen);

            await ChayAsync(ds, SqlMigration());
            await ChayAsync(ds, chen);   // code cũ không nhắc cột mới

            await using var dem = ds.CreateCommand("""select count(*) from "RepRunLogs" where "AttemptNo" = 0""");
            Assert.Equal(2L, (long)(await dem.ExecuteScalarAsync())!);
        }
        finally
        {
            await ChayAsync(fixture.DataSource, $"drop database if exists \"{tenDb}\" with (force)");
        }
    }
}
