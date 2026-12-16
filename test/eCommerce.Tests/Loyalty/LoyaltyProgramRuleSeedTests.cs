using System.Text.Json;
using eCommerce.Loyalty.Seed;
using eCommerce.Loyalty.Tests.HaTang;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Volo.Abp.Data;

namespace eCommerce.Loyalty.Tests;

/// <summary>
/// `LOY-001` lát `2c` **lượt ①** (`N225`, vai `qa`) — **seed rule điểm theo cấu hình** `LoyaltyProgramRuleDataSeedContributor`
/// (`D-492` (2), `arch §6.5`, `D-499`): thiếu khoá ⇒ 0 rule + `Warning`; đủ khoá ⇒ đúng 1 rule, chạy 2 lần vẫn 1; đã có rule hiệu lực ⇒ không seed;
/// giá trị ngoài miền ⇒ không seed; `appsettings.json` (production) KHÔNG có khoá; giá trị fixture chỉ ở `appsettings.Development.json` của DbMigrator.
/// 📌 Trên PostgreSQL thật (ràng buộc `EXCLUDE`, DbMigrator đọc đúng tệp Development, phân quyền sau seed) ở `PostgreSqlLoyaltySeedTests.cs`.
/// </summary>
public class LoyaltyProgramRuleSeedTests
{
    private const string KEarning = LoyaltyProgramRuleDataSeedContributor.KhoaEarningRate;
    private const string KMin = LoyaltyProgramRuleDataSeedContributor.KhoaMinRedeemAmount;
    private const string KMax = LoyaltyProgramRuleDataSeedContributor.KhoaMaxRedeemPercentOfOrder;

    private static readonly DateTime LucSeed = LoyaltyTestKit.Now; // 12/12/2026 10:00 VN

    private sealed class MoiTruongSeed
    {
        public RepoLoy<LoyaltyProgramRule> Rules { get; } = new();
        public LogGhi<LoyaltyProgramRuleDataSeedContributor> Log { get; } = new();
        public DongHoGia Dong { get; } = new();
        public LoyaltyProgramRuleDataSeedContributor Seed { get; }

        public MoiTruongSeed(Dictionary<string, string?> cauHinh)
        {
            var cfg = new ConfigurationBuilder().AddInMemoryCollection(cauHinh).Build();
            Seed = new LoyaltyProgramRuleDataSeedContributor(Rules, cfg, new GuidLoy(), Dong, Log);
        }
    }

    private static Dictionary<string, string?> DuKhoa(string rate = "0.0001", string min = "10", string max = "50")
        => new() { [KEarning] = rate, [KMin] = min, [KMax] = max };

    private static bool CoCanhBao(MoiTruongSeed m)
        => m.Log.Dong.Any(d => d.Muc == LogLevel.Warning && d.NoiDung.Contains("chưa có rule Loyalty hiệu lực", StringComparison.Ordinal));

    [Fact]
    public async Task D492_thieu_ca_3_khoa_thi_0_rule_va_Warning_chua_co_rule_Loyalty_hieu_luc()
    {
        var m = new MoiTruongSeed([]);
        var tenant = Guid.NewGuid();

        await m.Seed.SeedAsync(new DataSeedContext(tenant));

        Assert.Empty(m.Rules.TatCa);
        Assert.Equal(0, m.Rules.SoLanChen);
        Assert.True(CoCanhBao(m));
        var canhBao = m.Log.Dong.Single(d => d.Muc == LogLevel.Warning);
        Assert.Contains("POS có khách sẽ ném 0002", canhBao.NoiDung);
        Assert.Contains(tenant.ToString(), canhBao.NoiDung);
        Assert.Contains(KEarning, canhBao.NoiDung);
    }

    [Theory]
    [InlineData(KEarning)]
    [InlineData(KMin)]
    [InlineData(KMax)]
    public async Task D492_thieu_MOT_khoa_bat_ky_thi_khong_seed_va_Warning(string khoaBo)
    {
        var cauHinh = DuKhoa();
        cauHinh.Remove(khoaBo);
        var m = new MoiTruongSeed(cauHinh);

        await m.Seed.SeedAsync(new DataSeedContext(null));

        Assert.Empty(m.Rules.TatCa);
        Assert.True(CoCanhBao(m));
    }

    [Theory]
    [InlineData(KEarning, "")]
    [InlineData(KEarning, "   ")]
    [InlineData(KEarning, "abc")]
    [InlineData(KEarning, "-0.0001")]      // ngoài miền (>= 0)
    [InlineData(KEarning, "1e")]
    [InlineData(KMin, "-1")]
    [InlineData(KMin, "x")]
    [InlineData(KMax, "101")]              // ngoài miền 0…100
    [InlineData(KMax, "-1")]
    [InlineData(KMax, "50.5")]             // phải là số nguyên
    [InlineData(KMax, "năm mươi")]
    [InlineData(KMax, "")]
    public async Task D492_gia_tri_sai_hoac_ngoai_mien_thi_KHONG_seed_va_Warning(string khoa, string giaTri)
    {
        var cauHinh = DuKhoa();
        cauHinh[khoa] = giaTri;
        var m = new MoiTruongSeed(cauHinh);

        await m.Seed.SeedAsync(new DataSeedContext(null));

        Assert.Empty(m.Rules.TatCa);
        Assert.True(CoCanhBao(m));
    }

    [Theory]
    [InlineData("0", "0", "0")]       // biên dưới hợp lệ (rate 0 = "không tích điểm")
    [InlineData("0.0001", "10", "50")]
    [InlineData("1", "0", "100")]     // biên trên của %
    [InlineData("0.00005", "0.5", "7")]
    public async Task D492_BR015_du_khoa_trong_mien_thi_seed_dung_1_rule_voi_dung_gia_tri(string rate, string min, string max)
    {
        var m = new MoiTruongSeed(DuKhoa(rate, min, max));

        await m.Seed.SeedAsync(new DataSeedContext(null));

        var r = Assert.Single(m.Rules.TatCa);
        Assert.Equal(decimal.Parse(rate, System.Globalization.CultureInfo.InvariantCulture), r.EarningRate);
        Assert.Equal(decimal.Parse(min, System.Globalization.CultureInfo.InvariantCulture), r.MinRedeemAmount);
        Assert.Equal(int.Parse(max), r.MaxRedeemPercentOfOrder);
        Assert.True(r.IsActive);
        Assert.Null(r.EffectiveTo);
        Assert.False(CoCanhBao(m));
    }

    [Theory]
    [InlineData(KEarning, "0,0001")]   // dấu phẩy kiểu VN KHÔNG được hiểu thành phân nhóm nghìn (cũ: = 1 điểm/₫)
    [InlineData(KEarning, "1,0")]
    [InlineData(KEarning, "1,000")]
    [InlineData(KMin, "1,000")]
    [InlineData(KMax, "5,0")]
    [InlineData(KEarning, "1 000")]
    [InlineData(KEarning, "1e-4")]
    public async Task D492_chuoi_co_dau_phay_phan_nhom_hay_khoa_hoc_KHONG_seed_va_Warning(string khoa, string giaTri)
    {
        var cauHinh = DuKhoa();
        cauHinh[khoa] = giaTri;
        var m = new MoiTruongSeed(cauHinh);

        await m.Seed.SeedAsync(new DataSeedContext(null));

        Assert.Empty(m.Rules.TatCa);
        Assert.True(CoCanhBao(m));
    }

    [Fact]
    public async Task D492_P13_PointExpiryDays_LUON_null_ke_ca_khi_ai_do_dat_khoa_PointExpiryDays_trong_cau_hinh()
    {
        var cauHinh = DuKhoa();
        cauHinh["Loyalty:SeedRule:PointExpiryDays"] = "30";
        var m = new MoiTruongSeed(cauHinh);

        await m.Seed.SeedAsync(new DataSeedContext(null));

        Assert.Null(Assert.Single(m.Rules.TatCa).PointExpiryDays); // mặc định KHÔNG hết hạn (P13)
    }

    [Fact]
    public async Task D492_D499_rule_seed_co_hieu_luc_tu_NGAY_KINH_DOANH_VN_khong_UTC__17_30Z_ngay_12_la_13_12()
    {
        var m = new MoiTruongSeed(DuKhoa());
        m.Dong.Now = new DateTime(2026, 12, 12, 17, 30, 0, DateTimeKind.Utc); // 00:30 ngày 13/12 giờ VN

        await m.Seed.SeedAsync(new DataSeedContext(null));

        Assert.Equal(new DateOnly(2026, 12, 13), Assert.Single(m.Rules.TatCa).EffectiveFrom);
        Assert.Null(m.Rules.TatCa.Single().EffectiveTo);

        var m2 = new MoiTruongSeed(DuKhoa());
        m2.Dong.Now = new DateTime(2026, 12, 12, 16, 59, 59, DateTimeKind.Utc); // còn 23:59:59 ngày 12/12 giờ VN
        await m2.Seed.SeedAsync(new DataSeedContext(null));
        Assert.Equal(new DateOnly(2026, 12, 12), Assert.Single(m2.Rules.TatCa).EffectiveFrom);
    }

    [Fact]
    public async Task D492_rule_seed_co_hieu_luc_NGAY_hom_nay__cong_A1_chon_duoc_no_ngay_sau_seed()
    {
        // Seed rồi chọn bằng đúng hàm của cổng/preview ở cùng thời điểm ⇒ phải ra rule (không lệch 1 ngày vì múi giờ).
        foreach (var gio in new[] { new DateTime(2026, 12, 12, 16, 59, 59, DateTimeKind.Utc), new DateTime(2026, 12, 12, 17, 0, 0, DateTimeKind.Utc) })
        {
            var m = new MoiTruongSeed(DuKhoa());
            m.Dong.Now = gio;
            await m.Seed.SeedAsync(new DataSeedContext(null));

            var kieu = typeof(LoyaltyAppService).Assembly.GetType("eCommerce.Loyalty.LoyaltyRuleLookup")!;
            var tim = (Task<LoyaltyProgramRule>)kieu.GetMethod("TimAsync")!.Invoke(null, [m.Rules, gio])!;

            Assert.Same(m.Rules.TatCa.Single(), await tim);
        }
    }

    [Fact]
    public async Task D492_TenantId_cua_rule_la_TenantId_cua_context_seed()
    {
        var tenant = Guid.NewGuid();
        var m = new MoiTruongSeed(DuKhoa());

        await m.Seed.SeedAsync(new DataSeedContext(tenant));

        Assert.Equal(tenant, Assert.Single(m.Rules.TatCa).TenantId);
    }

    [Fact]
    public async Task D492_idempotent_chay_2_lan_van_dung_1_rule_va_lan_2_chi_log_Information_khong_Warning()
    {
        var m = new MoiTruongSeed(DuKhoa());

        await m.Seed.SeedAsync(new DataSeedContext(null));
        var sau1 = m.Log.Dong.Count;
        await m.Seed.SeedAsync(new DataSeedContext(null));

        Assert.Single(m.Rules.TatCa);
        Assert.Equal(1, m.Rules.SoLanChen);
        Assert.DoesNotContain(m.Log.Dong, d => d.Muc >= LogLevel.Warning);
        Assert.Contains(m.Log.Dong.Skip(sau1), d => d.Muc == LogLevel.Information && d.NoiDung.Contains("bỏ qua", StringComparison.Ordinal));
    }

    [Fact]
    public async Task D492_da_co_rule_hieu_luc_khong_seed_ke_ca_khi_cau_hinh_khac_va_khong_Warning()
    {
        var m = new MoiTruongSeed(DuKhoa("0.5", "99", "100"));
        var daCo = new LoyaltyProgramRule(Guid.NewGuid(), "co san", 0.0001m, 10m, 50, null, new DateOnly(2026, 1, 1));
        m.Rules.Them(daCo);

        await m.Seed.SeedAsync(new DataSeedContext(null));

        Assert.Same(daCo, Assert.Single(m.Rules.TatCa)); // giữ nguyên rule của người, không đè
        Assert.Equal(0, m.Rules.SoLanChen);
        Assert.DoesNotContain(m.Log.Dong, d => d.Muc == LogLevel.Warning);
    }

    [Fact]
    public async Task D492_da_co_rule_hieu_luc_thi_khong_Warning_du_thieu_khoa()
    {
        var m = new MoiTruongSeed([]);
        m.Rules.Them(new LoyaltyProgramRule(Guid.NewGuid(), "co san", 0.0001m, 10m, 50, null, new DateOnly(2026, 1, 1)));

        await m.Seed.SeedAsync(new DataSeedContext(null));

        Assert.Single(m.Rules.TatCa);
        Assert.False(CoCanhBao(m)); // đã có rule ⇒ không có gì để cảnh báo
    }

    [Fact]
    public async Task D492_rule_TUONG_LAI_hoac_con_han_den_ngay_sau_cung_tinh_la_da_co__khong_seed_chong_khung_EXCLUDE()
    {
        // [From, To): rule `[1/1, 13/12)` ở ngày 12/12 VN còn hiệu lực (To > hôm nay) ⇒ seed sẽ chồng khung ⇒ không seed.
        var conHan = new MoiTruongSeed(DuKhoa());
        conHan.Rules.Them(new LoyaltyProgramRule(Guid.NewGuid(), "con han", 0.0001m, 10m, 50, null, new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 13)));
        await conHan.Seed.SeedAsync(new DataSeedContext(null));
        Assert.Single(conHan.Rules.TatCa);

        // Rule bắt đầu 1/1/2027 (tương lai, To null) cũng chồng khung `[hôm nay, ∞)` ⇒ không seed.
        var tuongLai = new MoiTruongSeed(DuKhoa());
        tuongLai.Rules.Them(new LoyaltyProgramRule(Guid.NewGuid(), "tuong lai", 0.0001m, 10m, 50, null, new DateOnly(2027, 1, 1)));
        await tuongLai.Seed.SeedAsync(new DataSeedContext(null));
        Assert.Single(tuongLai.Rules.TatCa);
    }

    [Fact]
    public async Task D492_rule_da_het_han_hoac_khong_Active_thi_van_seed_rule_moi()
    {
        // To == hôm nay VN (12/12) ⇒ đã hết hiệu lực (To loại trừ) ⇒ KHÔNG chồng khung ⇒ seed.
        var hetHan = new MoiTruongSeed(DuKhoa());
        hetHan.Rules.Them(new LoyaltyProgramRule(Guid.NewGuid(), "het han", 0.0001m, 10m, 50, null, new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 12)));
        await hetHan.Seed.SeedAsync(new DataSeedContext(null));
        Assert.Equal(2, hetHan.Rules.TatCa.Count);

        var khongActive = new MoiTruongSeed(DuKhoa());
        khongActive.Rules.Them(new LoyaltyProgramRule(Guid.NewGuid(), "tat", 0.0001m, 10m, 50, null, new DateOnly(2026, 1, 1), isActive: false));
        await khongActive.Seed.SeedAsync(new DataSeedContext(null));
        Assert.Equal(2, khongActive.Rules.TatCa.Count);
    }

    [Fact]
    public async Task D492_hang_so_ten_khoa_dung_chinh_ta()
    {
        Assert.Equal("Loyalty:SeedRule:EarningRate", KEarning);
        Assert.Equal("Loyalty:SeedRule:MinRedeemAmount", KMin);
        Assert.Equal("Loyalty:SeedRule:MaxRedeemPercentOfOrder", KMax);
        await Task.CompletedTask;
    }

    // ═══ Tệp cấu hình ═══════════════════════════════════════════════════════════════════════════════

    private static string GocRepo()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "eCommerce.slnx")))
        {
            d = d.Parent;
        }

        Assert.NotNull(d);
        return d!.FullName;
    }

    private static bool CoMuc(JsonElement goc, params string[] duong)
    {
        var cur = goc;
        foreach (var p in duong)
        {
            if (cur.ValueKind != JsonValueKind.Object || !cur.TryGetProperty(p, out cur))
            {
                return false;
            }
        }

        return true;
    }

    [Theory]
    [InlineData("src/eCommerce.HttpApi.Host")]
    [InlineData("src/eCommerce.DbMigrator")]
    public void D492_appsettings_json_production_KHONG_chua_khoa_Loyalty_SeedRule(string duAn)
    {
        var tep = Path.Combine(GocRepo(), duAn, "appsettings.json");
        Assert.True(File.Exists(tep));
        using var doc = JsonDocument.Parse(File.ReadAllText(tep), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });

        Assert.False(CoMuc(doc.RootElement, "Loyalty", "SeedRule"));
        Assert.False(CoMuc(doc.RootElement, "Loyalty:SeedRule:EarningRate")); // dạng khoá phẳng
        Assert.DoesNotContain("SeedRule", File.ReadAllText(tep), StringComparison.Ordinal);

        foreach (var khac in Directory.EnumerateFiles(Path.GetDirectoryName(tep)!, "appsettings.*.json")
                     .Where(f => !Path.GetFileName(f).Equals("appsettings.Development.json", StringComparison.OrdinalIgnoreCase)))
        {
            Assert.DoesNotContain("SeedRule", File.ReadAllText(khac), StringComparison.Ordinal); // Production/Staging/… cũng sạch
        }
    }

    [Fact]
    public void D492_HttpApi_Host_appsettings_Development_khong_seed_gi__chi_DbMigrator_Development_mang_fixture()
    {
        var host = File.ReadAllText(Path.Combine(GocRepo(), "src", "eCommerce.HttpApi.Host", "appsettings.Development.json"));

        Assert.DoesNotContain("SeedRule", host, StringComparison.Ordinal); // Host không chạy DataSeeder
    }

    [Fact]
    public void D492_DbMigrator_appsettings_Development_co_du_3_khoa_gia_tri_hop_le_dung_mien_va_khong_co_PointExpiryDays()
    {
        var tep = Path.Combine(GocRepo(), "src", "eCommerce.DbMigrator", "appsettings.Development.json");
        Assert.True(File.Exists(tep));
        var cfg = new ConfigurationBuilder().AddJsonFile(tep, optional: false).Build();

        Assert.Equal("0.0001", cfg[KEarning]);
        Assert.Equal("10", cfg[KMin]);
        Assert.Equal("50", cfg[KMax]);
        Assert.Null(cfg["Loyalty:SeedRule:PointExpiryDays"]);
        Assert.Equal(3, cfg.GetSection("Loyalty:SeedRule").GetChildren().Count());
        Assert.Contains("FIXTURE", File.ReadAllText(tep), StringComparison.Ordinal); // chú thích "fixture, không phải giá trị kinh doanh"
    }

    [Fact]
    public async Task D492_gia_tri_Development_that_chay_qua_seeder_ra_dung_1_rule_hop_le()
    {
        var tep = Path.Combine(GocRepo(), "src", "eCommerce.DbMigrator", "appsettings.Development.json");
        var cfg = new ConfigurationBuilder().AddJsonFile(tep).Build();
        var rules = new RepoLoy<LoyaltyProgramRule>();
        var log = new LogGhi<LoyaltyProgramRuleDataSeedContributor>();
        var seed = new LoyaltyProgramRuleDataSeedContributor(rules, cfg, new GuidLoy(), new DongHoGia(), log);

        await seed.SeedAsync(new DataSeedContext(null));

        var r = Assert.Single(rules.TatCa);
        Assert.Equal((0.0001m, 10m, 50), (r.EarningRate, r.MinRedeemAmount, r.MaxRedeemPercentOfOrder));
        Assert.Null(r.PointExpiryDays);
        Assert.DoesNotContain(log.Dong, d => d.Muc == LogLevel.Warning);
    }

    [Fact]
    public void D492_DbMigrator_csproj_chep_appsettings_Development_ra_thu_muc_build()
    {
        var csproj = File.ReadAllText(Path.Combine(GocRepo(), "src", "eCommerce.DbMigrator", "eCommerce.DbMigrator.csproj"));

        Assert.Matches(@"<None Update=""appsettings\.Development\.json"">\s*<CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>", csproj);
    }
}
