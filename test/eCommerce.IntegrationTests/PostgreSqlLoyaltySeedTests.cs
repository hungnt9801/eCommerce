using eCommerce.DbMigrator;
using Npgsql;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `LOY-001` lát `2c` **lượt ①** (`N225`, vai `qa`) — **seed rule điểm theo cấu hình qua `eCommerce.DbMigrator` THẬT** trên PostgreSQL 17
/// (`D-492` (2), `arch §6.5`): seeder có được đăng ký trong đồ thị module của DbMigrator không, `EXCLUDE` có chịu được seed, idempotent khi chạy lại,
/// và `appsettings.Development.json` của DbMigrator có THỰC SỰ được DbMigrator đọc không.
/// </summary>
[Collection("wp53")]
public class PostgreSqlLoyaltySeedTests(Wp53MoiTruongFixture env)
{
    private static readonly Dictionary<string, string> BienCauHinh = new()
    {
        ["Loyalty__SeedRule__EarningRate"] = "0.0001",
        ["Loyalty__SeedRule__MinRedeemAmount"] = "10",
        ["Loyalty__SeedRule__MaxRedeemPercentOfOrder"] = "50"
    };

    private async Task<List<(Guid Id, decimal Rate, decimal Min, int Pct, int? Han, DateOnly Tu, DateOnly? Den, bool Active, Guid? Tenant, string Xmin)>> RulesAsync(string db)
    {
        await using var ketNoi = new NpgsqlConnection(env.ChuoiKetNoi(db));
        await ketNoi.OpenAsync();
        await using var lenh = new NpgsqlCommand(
            """select "Id","EarningRate","MinRedeemAmount","MaxRedeemPercentOfOrder","PointExpiryDays","EffectiveFrom","EffectiveTo","IsActive","TenantId",xmin::text from "LoyProgramRules" """, ketNoi);
        await using var doc = await lenh.ExecuteReaderAsync();
        var ra = new List<(Guid, decimal, decimal, int, int?, DateOnly, DateOnly?, bool, Guid?, string)>();
        while (await doc.ReadAsync())
        {
            ra.Add((doc.GetGuid(0), doc.GetDecimal(1), doc.GetDecimal(2), doc.GetInt32(3), doc.IsDBNull(4) ? null : doc.GetInt32(4),
                DateOnly.FromDateTime(doc.GetDateTime(5)), doc.IsDBNull(6) ? null : DateOnly.FromDateTime(doc.GetDateTime(6)), doc.GetBoolean(7),
                doc.IsDBNull(8) ? null : doc.GetGuid(8), doc.GetString(9)));
        }

        return ra;
    }

    private static async Task<Dictionary<string, string>> TepDevAsync()
        => new() { ["appsettings.Development.json"] = await File.ReadAllTextAsync(Path.Combine(Wp53MoiTruongFixture.GocRepo(), "src", "eCommerce.DbMigrator", "appsettings.Development.json")) };

    [Fact]
    public async Task D492_that_DbMigrator_khong_co_cau_hinh_thi_0_rule_va_chay_xong_exit_0()
    {
        var db = await env.TaoDbMoiAsync();

        var kq = await env.ChayDbMigratorAsync(db, "Development");

        Assert.True(kq.MaThoat == 0, $"DbMigrator exit {kq.MaThoat}:\n{kq.Stderr}");
        Assert.Empty(await RulesAsync(db));
    }

    [Fact]
    public async Task D492_that_khoa_cau_hinh_qua_bien_moi_truong_thi_seeder_DANG_KY_va_seed_dung_1_rule__chay_lai_van_1_khong_UPDATE()
    {
        var db = await env.TaoDbMoiAsync();

        var lan1 = await env.ChayDbMigratorAsync(db, "Production", bienMoiTruong: BienCauHinh);
        Assert.True(lan1.MaThoat == 0, $"DbMigrator exit {lan1.MaThoat}:\n{lan1.Stderr}");
        var r1 = Assert.Single(await RulesAsync(db));
        Assert.Equal((0.0001m, 10m, 50, (int?)null, (DateOnly?)null, true, (Guid?)null), (r1.Rate, r1.Min, r1.Pct, r1.Han, r1.Den, r1.Active, r1.Tenant));

        var lan2 = await env.ChayDbMigratorAsync(db, "Production", bienMoiTruong: BienCauHinh);
        Assert.True(lan2.MaThoat == 0, $"DbMigrator exit {lan2.MaThoat}:\n{lan2.Stderr}");
        var r2 = Assert.Single(await RulesAsync(db));
        Assert.Equal((r1.Id, r1.Xmin), (r2.Id, r2.Xmin)); // 0 UPDATE, 0 chèn thêm
    }

    [Fact]
    public async Task D492_that_appsettings_Development_cua_DbMigrator_phai_THUC_SU_duoc_doc_khi_chay_Development__1_rule()
    {
        var db = await env.TaoDbMoiAsync();

        var kq = await env.ChayDbMigratorAsync(db, "Development", await TepDevAsync());

        Assert.True(kq.MaThoat == 0, $"DbMigrator exit {kq.MaThoat}:\n{kq.Stderr}");
        var r = Assert.Single(await RulesAsync(db)); // ĐỎ nếu DbMigrator không nạp appsettings.Development.json (ABP chỉ nạp khi EnvironmentName được truyền)
        Assert.Equal((0.0001m, 10m, 50), (r.Rate, r.Min, r.Pct));
    }

    [Fact]
    public async Task D500_v_that_sau_DataSeeder_chi_vai_admin_giu_cac_quyen_Loyalty__khong_grant_cho_user_hay_vai_khac()
    {
        var db = await env.TaoDbMoiAsync();
        var kq = await env.ChayDbMigratorAsync(db, "Development");
        Assert.True(kq.MaThoat == 0, $"DbMigrator exit {kq.MaThoat}:\n{kq.Stderr}");

        await using var ketNoi = new NpgsqlConnection(env.ChuoiKetNoi(db));
        await ketNoi.OpenAsync();
        await using var lenh = new NpgsqlCommand(
            """select distinct "ProviderName" || ':' || "ProviderKey" from "AbpPermissionGrants" where "Name" like 'eCommerce.Loyalty%' order by 1""", ketNoi);
        var ai = new List<string>();
        await using (var doc = await lenh.ExecuteReaderAsync())
        {
            while (await doc.ReadAsync())
            {
                ai.Add(doc.GetString(0));
            }
        }

        Assert.Equal(["R:admin"], ai);

        await using var view = new NpgsqlCommand(
            """select count(*) from "AbpPermissionGrants" where "Name" = 'eCommerce.Loyalty.View' and "ProviderName" = 'R' and "ProviderKey" = 'admin'""", ketNoi);
        Assert.Equal(1L, Convert.ToInt64(await view.ExecuteScalarAsync()));
    }
}
