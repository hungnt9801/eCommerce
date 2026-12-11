using System.Net;
using eCommerce.DbMigrator;
using Npgsql;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `WEB-001` `TC-21` / `TC-22` — **BR-019** (`D-424` ②, `D-426`, `D-427`): seed Development không buộc đổi mật
/// khẩu và gỡ cờ đã bật; mọi môi trường khác (kể cả thiếu/rỗng/lạ) vẫn buộc đổi. Chạy `DbMigrator` thật trên
/// PostgreSQL thật, đọc thẳng bảng `AbpUsers`.
/// </summary>
[Collection("wp53")]
public class Wp53SeedBuocDoiMatKhauTests(Wp53MoiTruongFixture moiTruongThu)
{
    private const string Admin = "ADMIN";

    private sealed record DongUser(
        string Ten, bool BuocDoi, string DauDongThoi, string? BamMatKhau, string? DauBaoMat, string Xmin);

    /// <summary>`Xmin` đổi khi và chỉ khi dòng bị `UPDATE` — đo "0 UPDATE" chặt hơn `ConcurrencyStamp`.</summary>
    private async Task<Dictionary<string, DongUser>> DocUserAsync(string db)
    {
        await using var ketNoi = new NpgsqlConnection(moiTruongThu.ChuoiKetNoi(db));
        await ketNoi.OpenAsync();
        await using var lenh = new NpgsqlCommand(
            """
            SELECT "NormalizedUserName", "ShouldChangePasswordOnNextLogin", "ConcurrencyStamp",
                   "PasswordHash", "SecurityStamp", xmin::text
            FROM "AbpUsers"
            """,
            ketNoi);
        await using var doc = await lenh.ExecuteReaderAsync();

        var ra = new Dictionary<string, DongUser>(StringComparer.Ordinal);

        while (await doc.ReadAsync())
        {
            var dong = new DongUser(
                doc.GetString(0),
                doc.GetBoolean(1),
                doc.GetString(2),
                doc.IsDBNull(3) ? null : doc.GetString(3),
                doc.IsDBNull(4) ? null : doc.GetString(4),
                doc.GetString(5));
            ra.Add(dong.Ten, dong);
        }

        return ra;
    }

    private async Task<Wp53MoiTruongFixture.KetQuaChay> SeedAsync(string db, string? moiTruong)
    {
        var ketQua = await moiTruongThu.ChayDbMigratorAsync(db, moiTruong);
        Assert.True(ketQua.MaThoat == 0, $"DbMigrator exit {ketQua.MaThoat}:\n{ketQua.Stderr}");
        return ketQua;
    }

    // Console của tiến trình con có thể không giữ dấu tiếng Việt (Windows) ⇒ chỉ khẳng định phần ASCII.
    private static void CoCanhBao(string stderr, string? moiTruong)
    {
        Assert.Contains("================================================================", stderr, StringComparison.Ordinal);
        Assert.Contains($"'{eCommerceIdentityDataSeedContributor.AdminEmail}'", stderr, StringComparison.Ordinal);

        if (!string.IsNullOrEmpty(moiTruong))
        {
            Assert.Contains($": {moiTruong} (", stderr, StringComparison.Ordinal);
        }
    }

    private static void KhongCanhBao(string stderr) =>
        Assert.DoesNotContain(eCommerceIdentityDataSeedContributor.AdminEmail, stderr, StringComparison.Ordinal);

    private async Task DangNhapDuocAsync(string db)
    {
        await using var host = await moiTruongThu.MoHostAsync(db);

        var (status, body) = await host.DangNhapAsync("admin", eCommerceIdentityDataSeedContributor.AdminPassword);

        Assert.True(status == HttpStatusCode.OK, $"/connect/token: HTTP {(int)status} {body}");
        Assert.False(string.IsNullOrEmpty(body.GetProperty("access_token").GetString()));
        Assert.False(body.TryGetProperty("changePasswordToken", out _));
    }

    // ── TC-21 ──────────────────────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData("Development")]
    [InlineData("development")]
    [InlineData(" Development ")]
    public async Task TC21_a_BR019_DB_moi_o_Development__khong_buoc_doi_va_grant_password_ra_access_token(
        string moiTruong)
    {
        var db = await moiTruongThu.TaoDbMoiAsync();

        var ketQua = await SeedAsync(db, moiTruong);

        Assert.False((await DocUserAsync(db))[Admin].BuocDoi);
        KhongCanhBao(ketQua.Stderr);
        await DangNhapDuocAsync(db);
    }

    [Fact]
    public async Task TC21_b_BR019_DB_co_san_co_true__Development_go_co_mot_lan_roi_0_UPDATE()
    {
        var db = await moiTruongThu.TaoDbMoiAsync();
        await SeedAsync(db, moiTruong: null);
        await ThemUserKhacBatCoAsync(db);

        var truoc = await DocUserAsync(db);
        Assert.True(truoc[Admin].BuocDoi, "Tiền đề: đã seed ngoài Development thì cờ phải đang bật.");

        // Lần 1 — gỡ cờ.
        var lan1 = await SeedAsync(db, "Development");
        var sau1 = await DocUserAsync(db);

        Assert.False(sau1[Admin].BuocDoi);
        Assert.NotEqual(truoc[Admin].DauDongThoi, sau1[Admin].DauDongThoi);
        Assert.Equal(truoc[Admin].BamMatKhau, sau1[Admin].BamMatKhau);
        Assert.Equal(truoc[Admin].DauBaoMat, sau1[Admin].DauBaoMat);
        KhongCanhBao(lan1.Stderr);

        // Lần 2 — không ghi gì.
        var lan2 = await SeedAsync(db, "Development");
        var sau2 = await DocUserAsync(db);

        Assert.Equal(sau1[Admin], sau2[Admin]); // gồm xmin + ConcurrencyStamp ⇒ 0 UPDATE
        KhongCanhBao(lan2.Stderr);

        // User khác: nguyên vẹn (kể cả cờ đang bật) qua cả hai lần.
        Assert.Equal(2, sau2.Count);
        Assert.Equal(truoc["NGUOI_KHAC"], sau2["NGUOI_KHAC"]);
        Assert.True(sau2["NGUOI_KHAC"].BuocDoi);

        await DangNhapDuocAsync(db);
    }

    private async Task ThemUserKhacBatCoAsync(string db)
    {
        await using var ketNoi = new NpgsqlConnection(moiTruongThu.ChuoiKetNoi(db));
        await ketNoi.OpenAsync();
        await using var lenh = new NpgsqlCommand(
            """
            INSERT INTO "AbpUsers"
            SELECT (jsonb_populate_record(NULL::"AbpUsers", to_jsonb(u) || jsonb_build_object(
                        'Id', gen_random_uuid(),
                        'UserName', 'nguoi_khac', 'NormalizedUserName', 'NGUOI_KHAC',
                        'Email', 'khac@thu.invalid', 'NormalizedEmail', 'KHAC@THU.INVALID',
                        'ShouldChangePasswordOnNextLogin', true))).*
            FROM "AbpUsers" u
            WHERE u."NormalizedUserName" = 'ADMIN'
            """,
            ketNoi);

        Assert.Equal(1, await lenh.ExecuteNonQueryAsync());
    }

    // ── TC-22 ──────────────────────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Production")]
    [InlineData("Staging")]
    [InlineData("Dev")]
    public async Task TC22_a_BR019_DB_moi_ngoai_Development__buoc_doi_va_canh_bao(string? moiTruong)
    {
        var db = await moiTruongThu.TaoDbMoiAsync();

        var ketQua = await SeedAsync(db, moiTruong);

        Assert.True((await DocUserAsync(db))[Admin].BuocDoi);
        CoCanhBao(ketQua.Stderr, moiTruong ?? "Production");
    }

    [Theory]
    [InlineData("Production")]
    [InlineData(null)]
    public async Task TC22_b_BR019_DB_da_seed_Development__chay_lai_ngoai_Development_bat_lai_co(string? moiTruong)
    {
        var db = await moiTruongThu.TaoDbMoiAsync();
        await SeedAsync(db, "Development");
        var truoc = await DocUserAsync(db);
        Assert.False(truoc[Admin].BuocDoi, "Tiền đề: seed Development thì cờ phải đang tắt.");

        var ketQua = await SeedAsync(db, moiTruong);
        var sau = await DocUserAsync(db);

        Assert.True(sau[Admin].BuocDoi);
        Assert.Equal(truoc[Admin].BamMatKhau, sau[Admin].BamMatKhau);
        CoCanhBao(ketQua.Stderr, moiTruong ?? "Production");
    }
}
