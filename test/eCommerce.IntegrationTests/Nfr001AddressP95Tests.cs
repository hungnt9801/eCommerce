using System.Diagnostics;
using Npgsql;
using Xunit.Abstractions;

namespace eCommerce.IntegrationTests;

/// <summary>
/// **`ADDR-001` NFR-001 — p95 tra xã của tỉnh lớn nhất, đường NGUỘI (chưa cache) &lt; 100 ms** trên
/// PostgreSQL 17 thật. Đo **câu truy vấn đúng hình dạng** mà `AdministrativeUnitAppService.LayConAsync` phát
/// (`SchemaVersion + ParentCode + IsActive`, sắp theo `Code`).
///
/// 📌 Đây là **số đo** (bằng chứng), dùng cùng fixture `postgres` với các test schema; KHÔNG phải cổng hiệu
/// năng của CI (máy CI tải khác nhau). Đường **NÓNG** (cache hit) đo ở
/// `test/eCommerce.Tests/AddressSync/AddressCatalogCacheTests.Nfr001_p95_tra_xa_NONG_cache_duoi_10ms`.
/// Cả hai số được ghi vào `docs/tests/ADDR-001-testplan.md`.
///
/// 📌 **Seed tự chạy lại được / cô lập (`D-415`, N193):** mã cũ dùng 201 mã 5 ký tự random trong không gian
/// `16^5` ⇒ ~2%/lượt tự đụng unique `IX_AddrAdministrativeUnits_TenantId_SchemaVersion_Level_Code` (CI run
/// `47481875211` attempt 1 đỏ `23505`). Nay mỗi lượt sinh **một tiền tố 3 hex** đã kiểm chưa dùng, 200 xã =
/// `tiền tố + 2 hex` của chỉ số `0..199` (mã phân biệt tuyệt đối), tỉnh = `tiền tố + "FF"`; mọi `Id` đã chèn
/// được xoá trong `finally` (kể cả khi Assert đỏ). Không nới 100 ms, không bỏ ca.
/// </summary>
[Collection("postgres")]
public class Nfr001AddressP95Tests
{
    private readonly PostgreSqlSchemaFixture _fixture;
    private readonly ITestOutputHelper _output;

    public Nfr001AddressP95Tests(PostgreSqlSchemaFixture fixture, ITestOutputHelper output)
    {
        _fixture = fixture;
        _output = output;
    }

    [Fact]
    public async Task Nfr001_p95_tra_xa_tinh_lon_nhat_NGUOI_DB_duoi_100ms()
    {
        const int soXa = 200;                       // xấp xỉ tỉnh nhiều xã/phường nhất (TP.HCM ~168)
        var dau = "NFR-" + Guid.NewGuid().ToString("N")[..6];

        await using var conn = await _fixture.DataSource.OpenConnectionAsync();
        var daChen = new List<Guid>(soXa + 1);

        try
        {
            var (tinh, maXa) = await ChonMaMoiAsync(conn, soXa);

            // Seed 1 tỉnh + `soXa` xã thuộc tỉnh đó (cột Code là varchar(5)).
            await using (var tx = await conn.BeginTransactionAsync())
            {
                daChen.Add(await ChenDonViAsync(conn, tx, tinh, dau + "-TINH", parent: null));
                for (var i = 0; i < soXa; i++)
                {
                    daChen.Add(await ChenDonViAsync(conn, tx, maXa[i], dau + "-XA-" + i, parent: tinh));
                }

                await tx.CommitAsync();
            }

            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                select "Id" from "AddrAdministrativeUnits"
                where "TenantId" is null and "SchemaVersion" = 2 and "ParentCode" = $1 and "IsActive"
                order by "Code"
                """;
            cmd.Parameters.AddWithValue(tinh);
            await cmd.PrepareAsync();

            // 10 lượt khởi động rồi 100 lượt đo (đọc hết resultset mỗi lượt).
            for (var i = 0; i < 10; i++)
            {
                await DemAsync(cmd);
            }

            var mau = new List<double>(100);
            for (var i = 0; i < 100; i++)
            {
                var sw = Stopwatch.StartNew();
                var dem = await DemAsync(cmd);
                sw.Stop();
                Assert.Equal(soXa, dem);
                mau.Add(sw.Elapsed.TotalMilliseconds);
            }

            var p95 = P95(mau);
            _output.WriteLine(
                $"NFR-001 NGUỘI (DB thật, {soXa} xã × 100 lượt): p95 = {p95:F3} ms · max = {mau.Max():F3} ms");

            Assert.True(p95 < 100.0, $"p95 nguội {p95:F3} ms ≥ 100 ms (NFR-001).");
        }
        finally
        {
            // Dọn đúng các Id đã chèn — kể cả khi Assert đỏ — để lượt sau chạy lại được, không đụng
            // unique index (23505). Nếu chưa commit thì xoá theo Id là vô hại.
            await XoaDaChenAsync(conn, daChen);
        }
    }

    /// <summary>
    /// Sinh **một tiền tố 3 ký tự hex** chưa dùng trong bảng (schema 2, level 2, `TenantId` null).
    /// 200 xã = `tiền tố + 2 hex` của `0..199` (mã phân biệt tuyệt đối), tỉnh = `tiền tố + "FF"`.
    /// Đụng tối đa 20 lần thì ném lỗi rõ ràng — KHÔNG im lặng chèn mã có thể trùng.
    /// </summary>
    private static async Task<(string Tinh, string[] Xa)> ChonMaMoiAsync(
        NpgsqlConnection conn, int soXa)
    {
        const int soLanThu = 20;
        for (var lan = 0; lan < soLanThu; lan++)
        {
            var tienTo = Guid.NewGuid().ToString("N")[..3].ToUpperInvariant();
            if (await TienToDaDungAsync(conn, tienTo))
            {
                continue;
            }

            var tinh = tienTo + "FF";
            var xa = new string[soXa];
            for (var i = 0; i < soXa; i++)
            {
                xa[i] = tienTo + i.ToString("X2");
            }

            return (tinh, xa);
        }

        throw new InvalidOperationException(
            $"Không sinh được tiền tố mã 3 hex chưa dùng sau {soLanThu} lần " +
            "(AddrAdministrativeUnits: TenantId null, SchemaVersion 2, Level 2).");
    }

    /// <summary>Tiền tố đã có dòng nào chưa? (chặn tự đụng unique index khi mã random trùng lịch sử).</summary>
    private static async Task<bool> TienToDaDungAsync(NpgsqlConnection conn, string tienTo)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            select count(*) from "AddrAdministrativeUnits"
            where "TenantId" is null and "SchemaVersion" = 2 and "Level" = 2 and "Code" like $1
            """;
        cmd.Parameters.AddWithValue(tienTo + "%");
        var dem = (long)(await cmd.ExecuteScalarAsync() ?? 0L);
        return dem > 0;
    }

    private static async Task<int> DemAsync(NpgsqlCommand cmd)
    {
        var dem = 0;
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            dem++;
        }

        return dem;
    }

    private static double P95(List<double> mau)
    {
        mau.Sort();
        var chiSo = (int)Math.Ceiling(0.95 * mau.Count) - 1;
        return mau[Math.Clamp(chiSo, 0, mau.Count - 1)];
    }

    private static async Task<Guid> ChenDonViAsync(
        NpgsqlConnection conn, NpgsqlTransaction? tx, string code, string name, string? parent)
    {
        var id = Guid.NewGuid();
        await using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            insert into "AddrAdministrativeUnits"
                ("Id","TenantId","SchemaVersion","Level","Code","Name","ParentCode","IsActive",
                 "ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
            values ($1, null, 2, 2, $2, $3, $4, true, '{}', 's', now(), false)
            """;
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(code);
        cmd.Parameters.AddWithValue(name);
        cmd.Parameters.AddWithValue((object?)parent ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync();
        return id;
    }

    private static async Task XoaDaChenAsync(NpgsqlConnection conn, IReadOnlyCollection<Guid> ids)
    {
        if (ids.Count == 0)
        {
            return;
        }

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """delete from "AddrAdministrativeUnits" where "Id" = any($1::uuid[])""";
        cmd.Parameters.AddWithValue(ids.ToArray());
        await cmd.ExecuteNonQueryAsync();
    }
}
