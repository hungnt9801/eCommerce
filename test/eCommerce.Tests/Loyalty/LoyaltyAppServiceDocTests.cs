using eCommerce.Customers;
using eCommerce.Kernel.Money;
using eCommerce.Loyalty.Tests.HaTang;
using Volo.Abp;
using Volo.Abp.Linq;

namespace eCommerce.Loyalty.Tests;

/// <summary>
/// `LOY-001` lát `2c` **lượt ①** (`N225`, vai `qa`) — **5 method ĐỌC** của `LoyaltyAppService` (`LOY-001` §6.1, `LOY-001-arch` §3.4, `D-499`, `D-500`).
///
/// 📌 Dựng bằng `new` + repo in-memory (khuôn `D-229`); **sổ khách/directory là `CustomerDirectory` THẬT** trên repo in-memory (số `Customer.Points`
/// là của code thật). Phần cần PostgreSQL thật (dịch LINQ `GroupBy`/`Contains`/`OrderBy…ThenBy` sang SQL, bộ lọc tenant ABP) ở
/// `eCommerce.IntegrationTests/PostgreSqlLoyaltyDocTests.cs`. Mã BR/TC/D nằm trong tên ca.
/// </summary>
public class LoyaltyAppServiceDocTests
{
    private static readonly DateTime Luc = LoyaltyTestKit.Now; // 2026-12-12 03:00Z = 10:00 ngày 12/12 giờ VN

    /// <summary>Môi trường đọc: repo + directory của <see cref="MoiTruongCong"/> + repo yêu cầu điều chỉnh + đồng hồ giả.</summary>
    private sealed class MoiTruongDoc
    {
        public MoiTruongCong Nen { get; } = new();
        public RepoLoy<LoyaltyAdjustmentRequest> DieuChinh { get; } = new();
        public DongHoGia Dong { get; } = new();
        public LoyaltyAppService Dv { get; }

        public MoiTruongDoc()
        {
            Dv = new LoyaltyAppService(
                Nen.Accounts, Nen.Entries, Nen.Lots, DieuChinh, Nen.Rules, Nen.Directory,
                new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()), Dong);
        }

        public Customer Khach(decimal diem = 0m) => Nen.ThemKhach(diem);

        public LoyaltyProgramRule Rule(decimal min = 10m, int phanTram = 50, DateOnly? from = null, DateOnly? to = null, bool active = true)
        {
            var r = new LoyaltyProgramRule(Guid.NewGuid(), "fixture", 0.0001m, min, phanTram, null, from ?? new DateOnly(2026, 1, 1), to, null, active);
            Nen.Rules.Them(r);
            return r;
        }

        public LoyaltyPointLedgerEntry ThemBut(
            LoyaltyAccount tk, LoyaltyLedgerEntryType loai, decimal delta, DateTime luc, Guid? id = null, DateTime? taoLuc = null, decimal sau = 100m)
        {
            var e = LoyaltyPointLedgerEntry.Create(
                id ?? Guid.NewGuid(), null, tk.Id, tk.CustomerId, loai, delta, sau, "RetailBill", Guid.NewGuid().ToString("N"), null, luc, "ghi chu");
            if (taoLuc is { } t)
            {
                DatThoiGianTao(e, t);
            }

            Nen.Entries.Them(e);
            return e;
        }
    }

    private static void DatThoiGianTao(object thucThe, DateTime t)
        => thucThe.GetType().GetProperty("CreationTime")!.SetValue(thucThe, t);

    private static Guid Id(int n) => new(n, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);

    private static async Task<BusinessException> NemAsync(Func<Task> viec)
        => await Assert.ThrowsAsync<BusinessException>(viec);

    // ═══ 1. GET balance ═════════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task BR003_Balance_200_Balance_bang_Customer_Points_va_HasAccount_true_Status_Active()
    {
        var m = new MoiTruongDoc();
        var khach = m.Khach(120.5m);
        var tk = m.Nen.ThemTaiKhoan(khach.Id);
        m.Nen.ThemLo(tk, 120.5m);

        var kq = await m.Dv.GetBalanceAsync(khach.Id);

        Assert.Equal(khach.Id, kq.CustomerId);
        Assert.Equal(120.5m, kq.Balance);
        Assert.True(kq.HasAccount);
        Assert.Equal("Active", kq.Status);
        Assert.Equal(30, kq.ExpiringSoonWindowDays);
        Assert.Equal(0m, kq.ExpiringSoon);
    }

    [Fact]
    public async Task BR003_Balance_chua_co_account_thi_HasAccount_false_Status_null_Balance_van_la_Customer_Points_khong_NEM()
    {
        var m = new MoiTruongDoc();
        var khach = m.Khach(42m);

        var kq = await m.Dv.GetBalanceAsync(khach.Id);

        Assert.False(kq.HasAccount);
        Assert.Null(kq.Status);
        Assert.Equal(42m, kq.Balance);
        Assert.Equal(0m, kq.ExpiringSoon);
    }

    [Fact]
    public async Task BR003_Balance_lay_Customer_Points_KHONG_cong_Σ_lo__lo_het_han_chua_quet_van_nam_trong_Balance()
    {
        var m = new MoiTruongDoc();
        var khach = m.Khach(50m);
        var tk = m.Nen.ThemTaiKhoan(khach.Id);
        m.Nen.ThemLo(tk, 30m, expires: Luc.AddDays(-1));
        m.Nen.ThemLo(tk, 20m, expires: Luc.AddDays(60));

        var kq = await m.Dv.GetBalanceAsync(khach.Id);

        Assert.Equal(50m, kq.Balance); // sổ khách, KHÔNG phải Σ lô còn hạn (= 20)
    }

    [Fact]
    public async Task BR011_Balance_tai_khoan_Suspended_hay_Closed_van_DOC_duoc_va_tra_dung_Status()
    {
        var m = new MoiTruongDoc();
        var k1 = m.Khach(5m);
        var k2 = m.Khach(6m);
        m.Nen.ThemTaiKhoan(k1.Id).Suspend("kiem tra");
        var dong = m.Nen.ThemTaiKhoan(k2.Id);
        dong.Close(0m, false);

        Assert.Equal("Suspended", (await m.Dv.GetBalanceAsync(k1.Id)).Status);
        Assert.Equal("Closed", (await m.Dv.GetBalanceAsync(k2.Id)).Status);
    }

    [Fact]
    public async Task TC_Balance_khach_khong_ton_tai_NEM_0004()
    {
        var m = new MoiTruongDoc();

        var loi = await NemAsync(() => m.Dv.GetBalanceAsync(Guid.NewGuid()));

        Assert.Equal(LoyaltyErrorCodes.AccountNotFound, loi.Code);
    }

    [Fact]
    public async Task BR020_Balance_ExpiringSoon_cua_so_30_ngay__bien_DUNG_han_gom_lo_con_30_ngay_loai_het_han_va_lo_khac_khach()
    {
        var m = new MoiTruongDoc();
        var khach = m.Khach(100m);
        var tk = m.Nen.ThemTaiKhoan(khach.Id);

        m.Nen.ThemLo(tk, 5m, expires: Luc.AddDays(10));                 // tính
        m.Nen.ThemLo(tk, 7m, expires: Luc.AddDays(30));                 // đúng mép 30 ngày ⇒ tính (<= han)
        m.Nen.ThemLo(tk, 11m, expires: Luc.AddDays(30).AddSeconds(1));  // quá mép ⇒ không
        m.Nen.ThemLo(tk, 13m, expires: Luc.AddDays(-1));                // đã hết hạn ⇒ không
        m.Nen.ThemLo(tk, 17m, expires: null);                           // không hạn ⇒ không
        m.Nen.ThemLo(tk, 19m, expires: Luc);                            // hết hạn đúng lúc này (<= now) ⇒ không
        var daHet = m.Nen.ThemLo(tk, 23m, expires: Luc.AddDays(5));
        // giảm lô về 0: không tính (RemainingAmount > 0)
        LoyaltyLotAllocator.ReduceForReversal([daHet], 23m, null);
        var tkKhac = m.Nen.ThemTaiKhoan(m.Khach().Id);
        m.Nen.ThemLo(tkKhac, 999m, expires: Luc.AddDays(2));            // lô của khách khác ⇒ không

        var kq = await m.Dv.GetBalanceAsync(khach.Id);

        Assert.Equal(12m, kq.ExpiringSoon); // 5 + 7
    }

    // ═══ 2. POST preview — D-500 (i) ════════════════════════════════════════════════════════════════

    [Fact]
    public async Task D500_i_BR015_Preview_MaxRedeemable_la_SO_DU_KHA_DUNG__kha_dung_100_rule_10pc_don_50000_ra_100_va_DTO_mang_tham_so_rule_THO()
    {
        var m = new MoiTruongDoc();
        var khach = m.Khach(100m);
        var tk = m.Nen.ThemTaiKhoan(khach.Id);
        m.Nen.ThemLo(tk, 100m);
        m.Rule(min: 25m, phanTram: 10);

        var kq = await m.Dv.PreviewAsync(new PreviewRedeemDto { CustomerId = khach.Id, OrderAmount = 50_000m, Currency = "VND" });

        Assert.Equal(100m, kq.MaxRedeemable);        // KHÔNG bị kẹp theo % (D-500 Q1): 10% của 50.000 ₫ không quy được ra điểm trong Loyalty
        Assert.Equal(100m, kq.Balance);
        Assert.Equal(10, kq.MaxRedeemPercentOfOrder); // trả THÔ cho bên gọi tự áp
        Assert.Equal(25m, kq.MinRedeemAmount);
        Assert.Equal(khach.Id, kq.CustomerId);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1")]
    [InlineData("50000")]
    [InlineData("1000000000000")]
    public async Task D500_i_Preview_MaxRedeemable_KHONG_phu_thuoc_orderAmount(string donHang)
    {
        var m = new MoiTruongDoc();
        var khach = m.Khach(100m);
        m.Nen.ThemLo(m.Nen.ThemTaiKhoan(khach.Id), 100m);
        m.Rule(phanTram: 1);

        var kq = await m.Dv.PreviewAsync(new PreviewRedeemDto
        {
            CustomerId = khach.Id,
            OrderAmount = decimal.Parse(donHang, System.Globalization.CultureInfo.InvariantCulture),
            Currency = "VND"
        });

        Assert.Equal(100m, kq.MaxRedeemable);
    }

    [Fact]
    public async Task D500_i_Preview_DTO_chi_co_2_tham_so_rule_dung_kieu__MinRedeemAmount_decimal_MaxRedeemPercentOfOrder_int()
    {
        // Khoá hình dạng hợp đồng: bên gọi (Sales/POS/FE) đọc đúng 2 trường này để tự áp trần (D-500 Q1(a)).
        var p = typeof(RedeemPreviewDto).GetProperties().ToDictionary(x => x.Name, x => x.PropertyType);

        Assert.Equal(typeof(decimal), p["MaxRedeemable"]);
        Assert.Equal(typeof(decimal), p["Balance"]);
        Assert.Equal(typeof(decimal), p["MinRedeemAmount"]);
        Assert.Equal(typeof(int), p["MaxRedeemPercentOfOrder"]);
        Assert.Contains(typeof(PreviewRedeemDto).GetProperties(), x => x.Name == "CustomerId" && x.PropertyType == typeof(Guid));
        await Task.CompletedTask;
    }

    [Fact]
    public async Task BR005_BR006_Preview_lo_het_han_KHONG_vao_MaxRedeemable__Balance_van_la_Points()
    {
        var m = new MoiTruongDoc();
        var khach = m.Khach(50m);
        var tk = m.Nen.ThemTaiKhoan(khach.Id);
        m.Nen.ThemLo(tk, 30m, expires: Luc.AddDays(-1)); // đã hết hạn, job chưa quét
        m.Nen.ThemLo(tk, 15m, expires: Luc);              // hết hạn đúng lúc này (<= now) ⇒ cũng loại
        m.Nen.ThemLo(tk, 20m, expires: Luc.AddSeconds(1));
        m.Rule();

        var kq = await m.Dv.PreviewAsync(new PreviewRedeemDto { CustomerId = khach.Id, OrderAmount = 1m, Currency = "VND" });

        Assert.Equal(20m, kq.MaxRedeemable);
        Assert.Equal(50m, kq.Balance);
    }

    [Fact]
    public async Task BR007_Preview_MaxRedeemable_Floor2__3_009_ra_3_00_khong_lam_tron_len()
    {
        var m = new MoiTruongDoc();
        var khach = m.Khach(3.01m);
        var tk = m.Nen.ThemTaiKhoan(khach.Id);
        m.Nen.ThemLo(tk, 1.005m);
        m.Nen.ThemLo(tk, 2.004m);
        m.Rule();

        var kq = await m.Dv.PreviewAsync(new PreviewRedeemDto { CustomerId = khach.Id, OrderAmount = 0m, Currency = "VND" });

        Assert.Equal(3.00m, kq.MaxRedeemable);
    }

    [Fact]
    public async Task BR003_Preview_khach_chua_co_account_thi_MaxRedeemable_0_khong_NEM_van_tra_tham_so_rule()
    {
        var m = new MoiTruongDoc();
        var khach = m.Khach(0m);
        m.Rule(min: 10m, phanTram: 30);

        var kq = await m.Dv.PreviewAsync(new PreviewRedeemDto { CustomerId = khach.Id, OrderAmount = 100m, Currency = "VND" });

        Assert.Equal(0m, kq.MaxRedeemable);
        Assert.Equal(30, kq.MaxRedeemPercentOfOrder);
        Assert.Empty(m.Nen.Accounts.TatCa); // preview KHÔNG tạo account (không side effect)
    }

    [Fact]
    public async Task BR015_Preview_khong_co_rule_NEM_0002_fail_closed_khong_nhanh_0_diem()
    {
        var m = new MoiTruongDoc();
        var khach = m.Khach(10m);
        m.Nen.ThemLo(m.Nen.ThemTaiKhoan(khach.Id), 10m);

        var loi = await NemAsync(() => m.Dv.PreviewAsync(new PreviewRedeemDto { CustomerId = khach.Id, OrderAmount = 1m, Currency = "VND" }));

        Assert.Equal(LoyaltyErrorCodes.NoEffectiveRule, loi.Code);
    }

    [Theory]
    [InlineData("2026-12-13", null, true)]          // bắt đầu ngày mai VN (chưa tới kỳ)
    [InlineData("2026-01-01", "2026-12-12", true)]  // [From, To): To == hôm nay VN ⇒ đã hết hiệu lực
    [InlineData("2026-01-01", null, false)]         // IsActive = false
    public async Task BR015_Preview_rule_chua_toi_ky_da_het_ky_hay_khong_active_thi_0002(string tu, string? den, bool active)
    {
        var m = new MoiTruongDoc();
        var khach = m.Khach();
        m.Rule(from: DateOnly.Parse(tu), to: den is null ? null : DateOnly.Parse(den), active: active);

        var loi = await NemAsync(() => m.Dv.PreviewAsync(new PreviewRedeemDto { CustomerId = khach.Id, OrderAmount = 1m, Currency = "VND" }));

        Assert.Equal(LoyaltyErrorCodes.NoEffectiveRule, loi.Code);
    }

    [Fact]
    public async Task D499_Preview_chon_rule_theo_NGAY_VN__16_59_59Z_la_12_12_con_17_00_00Z_la_13_12__nua_khoang_From_To()
    {
        // Rule `[13/12, ∞)`: 16:59:59Z (23:59:59 VN ngày 12/12) ⇒ KHÔNG hiệu lực ⇒ 0002; 17:00:00Z (00:00 ngày 13/12 VN) ⇒ hiệu lực.
        foreach (var (gioUtc, kyVong0002) in new[]
                 {
                     (new DateTime(2026, 12, 12, 16, 59, 59, DateTimeKind.Utc), true),
                     (new DateTime(2026, 12, 12, 17, 0, 0, DateTimeKind.Utc), false)
                 })
        {
            var m = new MoiTruongDoc();
            m.Dong.Now = gioUtc;
            var k = m.Khach(0m);
            m.Rule(from: new DateOnly(2026, 12, 13));

            var thu = () => m.Dv.PreviewAsync(new PreviewRedeemDto { CustomerId = k.Id, OrderAmount = 1m, Currency = "VND" });
            if (kyVong0002)
            {
                Assert.Equal(LoyaltyErrorCodes.NoEffectiveRule, (await NemAsync(thu)).Code);
            }
            else
            {
                Assert.Equal(0m, (await thu()).MaxRedeemable);
            }
        }

        // Rule `[…, 13/12)`: 16:59:59Z ngày 12/12 ⇒ hiệu lực; 17:00:00Z (đã sang 13/12 VN) ⇒ hết hiệu lực (To loại trừ).
        foreach (var (gioUtc, kyVong0002) in new[]
                 {
                     (new DateTime(2026, 12, 12, 16, 59, 59, DateTimeKind.Utc), false),
                     (new DateTime(2026, 12, 12, 17, 0, 0, DateTimeKind.Utc), true)
                 })
        {
            var m = new MoiTruongDoc();
            m.Dong.Now = gioUtc;
            var k = m.Khach(0m);
            m.Rule(from: new DateOnly(2026, 1, 1), to: new DateOnly(2026, 12, 13));

            var thu = () => m.Dv.PreviewAsync(new PreviewRedeemDto { CustomerId = k.Id, OrderAmount = 1m, Currency = "VND" });
            if (kyVong0002)
            {
                Assert.Equal(LoyaltyErrorCodes.NoEffectiveRule, (await NemAsync(thu)).Code);
            }
            else
            {
                Assert.Equal(0m, (await thu()).MaxRedeemable);
            }
        }

    }

    [Fact]
    public async Task D499_Preview_va_cong_A1_CUNG_ket_qua_chon_rule_o_moi_gio_UTC__mot_ham_dung_chung()
    {
        // Rule mới từ 13/12 (VN). Cổng A1 (`TimRuleAsync`) và preview đều gọi `LoyaltyRuleLookup`: phải cùng "có/không có rule" ở cùng một thời điểm.
        foreach (var gio in new[]
                 {
                     new DateTime(2026, 12, 12, 16, 59, 59, DateTimeKind.Utc),
                     new DateTime(2026, 12, 12, 17, 0, 0, DateTimeKind.Utc)
                 })
        {
            // Preview
            var m = new MoiTruongDoc();
            m.Dong.Now = gio;
            var k = m.Khach(0m);
            m.Rule(from: new DateOnly(2026, 12, 13));
            string? maPreview = null;
            try
            {
                await m.Dv.PreviewAsync(new PreviewRedeemDto { CustomerId = k.Id, OrderAmount = 1m, Currency = "VND" });
            }
            catch (BusinessException ex)
            {
                maPreview = ex.Code;
            }

            // Cổng A1 trên cùng dữ liệu rule
            var c = new MoiTruongCong();
            var kc = c.ThemKhach(0m);
            c.ThemTaiKhoan(kc.Id);
            c.ThemRule(from: new DateOnly(2026, 12, 13));
            string? maCong = null;
            try
            {
                await c.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(kc.Id, tienHang: 100_000m, luc: gio));
            }
            catch (BusinessException ex)
            {
                maCong = ex.Code;
            }

            Assert.Equal(maCong, maPreview);
        }
    }

    [Fact]
    public async Task D499_LoyaltyRuleLookup_la_MOT_ham_internal_dung_chung__cong_A1_va_app_service_deu_goi_no()
    {
        var kieu = typeof(LoyaltyAppService).Assembly.GetType("eCommerce.Loyalty.LoyaltyRuleLookup");
        Assert.NotNull(kieu);
        Assert.True(kieu!.IsAbstract && kieu.IsSealed); // static class
        var ham = kieu.GetMethod("TimAsync", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
        Assert.NotNull(ham);

        // Gọi thẳng: chọn rule theo ngày VN của thời điểm UTC truyền vào.
        var rules = new RepoLoy<LoyaltyProgramRule>();
        var r = new LoyaltyProgramRule(Guid.NewGuid(), "x", 0.0001m, 10m, 50, null, new DateOnly(2026, 12, 13));
        rules.Them(r);

        var truocMocVn = (Task)ham!.Invoke(null, [rules, new DateTime(2026, 12, 12, 16, 59, 59, DateTimeKind.Utc)])!;
        var loi = await Assert.ThrowsAsync<BusinessException>(() => truocMocVn);
        Assert.Equal(LoyaltyErrorCodes.NoEffectiveRule, loi.Code);

        var sauMocVn = (Task<LoyaltyProgramRule>)ham.Invoke(null, [rules, new DateTime(2026, 12, 12, 17, 0, 0, DateTimeKind.Utc)])!;
        Assert.Same(r, await sauMocVn);

        // Cả hai nơi dùng đều trỏ vào hàm này (không còn bản sao `AddHours(7)` ở nơi khác trong Application).
        var goc = ThuMucApplication();
        var tep = Directory.EnumerateFiles(goc, "*.cs").Where(f => !f.EndsWith("LoyaltyRuleLookup.cs", StringComparison.Ordinal));
        foreach (var f in tep)
        {
            var ma = System.Text.RegularExpressions.Regex.Replace(File.ReadAllText(f), @"/\*.*?\*/|//[^\r\n]*", string.Empty, System.Text.RegularExpressions.RegexOptions.Singleline);
            Assert.DoesNotMatch(@"AddHours\(\s*(7|LechGioVnSoVoiUtc)\s*\)", ma); // không còn bản sao đổi múi giờ VN ở nơi khác
        }

        Assert.Contains("LoyaltyRuleLookup.TimAsync", File.ReadAllText(Path.Combine(goc, "LoyaltyAppService.cs")));
        Assert.Contains("LoyaltyRuleLookup.TimAsync", File.ReadAllText(Path.Combine(goc, "LoyaltyEarnGateway.cs")));
    }

    private static string ThuMucApplication()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "eCommerce.slnx")))
        {
            d = d.Parent;
        }

        Assert.NotNull(d);
        return Path.Combine(d!.FullName, "modules", "Loyalty", "eCommerce.Loyalty.Application");
    }

    [Fact]
    public async Task BR011_Preview_tai_khoan_Suspended_hoac_Closed_NEM_0009_cung_guard_voi_cong()
    {
        foreach (var dong in new[] { false, true })
        {
            var m = new MoiTruongDoc();
            var khach = m.Khach(10m);
            var tk = m.Nen.ThemTaiKhoan(khach.Id);
            m.Nen.ThemLo(tk, 10m);
            m.Rule();
            if (dong)
            {
                tk.Close(0m, false);
            }
            else
            {
                tk.Suspend("kiem tra");
            }

            var loi = await NemAsync(() => m.Dv.PreviewAsync(new PreviewRedeemDto { CustomerId = khach.Id, OrderAmount = 1m, Currency = "VND" }));

            Assert.Equal(LoyaltyErrorCodes.AccountNotActive, loi.Code);
        }
    }

    [Fact]
    public async Task TC_Preview_khach_khong_ton_tai_NEM_0004_ke_ca_khi_co_rule()
    {
        var m = new MoiTruongDoc();
        m.Rule();

        var loi = await NemAsync(() => m.Dv.PreviewAsync(new PreviewRedeemDto { CustomerId = Guid.NewGuid(), OrderAmount = 1m, Currency = "VND" }));

        Assert.Equal(LoyaltyErrorCodes.AccountNotFound, loi.Code);
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("EUR")]
    [InlineData("")]
    public async Task T2_Preview_tien_te_khac_VND_NEM_Money_0001_khong_tu_quy_doi(string tien)
    {
        var m = new MoiTruongDoc();
        var khach = m.Khach(10m);
        m.Nen.ThemLo(m.Nen.ThemTaiKhoan(khach.Id), 10m);
        m.Rule();

        var loi = await NemAsync(() => m.Dv.PreviewAsync(new PreviewRedeemDto { CustomerId = khach.Id, OrderAmount = 1m, Currency = tien }));

        Assert.Equal(MoneyErrorCodes.CurrencyMismatch, loi.Code);
    }

    [Theory]
    [InlineData("vnd")]
    [InlineData("VND")]
    [InlineData("Vnd")]
    public async Task T2_Preview_VND_khong_phan_biet_hoa_thuong_duoc_nhan(string tien)
    {
        var m = new MoiTruongDoc();
        var khach = m.Khach(10m);
        m.Nen.ThemLo(m.Nen.ThemTaiKhoan(khach.Id), 10m);
        m.Rule();

        var kq = await m.Dv.PreviewAsync(new PreviewRedeemDto { CustomerId = khach.Id, OrderAmount = 1m, Currency = tien });

        Assert.Equal(10m, kq.MaxRedeemable);
    }

    [Theory]
    [InlineData("-0.01")]
    [InlineData("-1")]
    [InlineData("-1000000")]
    public async Task BR005_Preview_orderAmount_am_NEM_0003(string donHang)
    {
        var m = new MoiTruongDoc();
        var khach = m.Khach(10m);
        m.Rule();

        var loi = await NemAsync(() => m.Dv.PreviewAsync(new PreviewRedeemDto
        {
            CustomerId = khach.Id,
            OrderAmount = decimal.Parse(donHang, System.Globalization.CultureInfo.InvariantCulture),
            Currency = "VND"
        }));

        Assert.Equal(LoyaltyErrorCodes.InvalidRedeemAmount, loi.Code);
    }

    [Fact]
    public async Task T2_Preview_kiem_tien_te_TRUOC_kiem_orderAmount_am__USD_va_am_thi_ra_Money_0001()
    {
        var m = new MoiTruongDoc();
        var khach = m.Khach(10m);
        m.Rule();

        var loi = await NemAsync(() => m.Dv.PreviewAsync(new PreviewRedeemDto { CustomerId = khach.Id, OrderAmount = -5m, Currency = "USD" }));

        Assert.Equal(MoneyErrorCodes.CurrencyMismatch, loi.Code);
    }

    [Fact]
    public async Task BR018_Preview_KHONG_side_effect__0_ghi_vao_repo_Loyalty_va_repo_khach_Points_khong_doi()
    {
        var m = new MoiTruongDoc();
        var khach = m.Khach(100m);
        var tk = m.Nen.ThemTaiKhoan(khach.Id);
        var lo = m.Nen.ThemLo(tk, 100m);
        m.Rule();
        var diemTruoc = khach.Points;
        var conLai = lo.RemainingAmount;

        for (var i = 0; i < 3; i++)
        {
            await m.Dv.PreviewAsync(new PreviewRedeemDto { CustomerId = khach.Id, OrderAmount = 50_000m, Currency = "VND" });
        }

        Assert.Equal(0, m.Nen.TongGhiLoyalty);
        Assert.Equal(0, m.Nen.Khach.TongSoLanGhi);
        Assert.Equal(0, m.DieuChinh.TongSoLanGhi);
        Assert.Empty(m.Nen.Entries.TatCa);
        Assert.Equal(diemTruoc, khach.Points);
        Assert.Equal(conLai, lo.RemainingAmount);
        Assert.Empty(m.Nen.Khoa.DaXin); // 0 khoá phân tán ở đường đọc
    }

    // ═══ 3. GET ledger ══════════════════════════════════════════════════════════════════════════════

    private static MoiTruongDoc BaBut(out Customer khach, out LoyaltyAccount tk, out LoyaltyPointLedgerEntry cu, out LoyaltyPointLedgerEntry giua, out LoyaltyPointLedgerEntry moi)
    {
        var m = new MoiTruongDoc();
        khach = m.Khach(10m);
        tk = m.Nen.ThemTaiKhoan(khach.Id);
        cu = m.ThemBut(tk, LoyaltyLedgerEntryType.Earn, 10m, Luc.AddDays(-3), Id(1));
        giua = m.ThemBut(tk, LoyaltyLedgerEntryType.Redeem, -4m, Luc.AddDays(-2), Id(2));
        moi = m.ThemBut(tk, LoyaltyLedgerEntryType.Adjust, 2m, Luc.AddDays(-1), Id(3));
        return m;
    }

    [Fact]
    public async Task BR004_Ledger_mac_dinh_OccurredAtUtc_GIAM_dan_va_map_DTO_dung()
    {
        var m = BaBut(out var khach, out _, out var cu, out var giua, out var moi);

        var kq = await m.Dv.GetLedgerAsync(new GetLoyaltyLedgerInput { CustomerId = khach.Id });

        Assert.Equal(3, kq.TotalCount);
        Assert.Equal([moi.Id, giua.Id, cu.Id], kq.Items.Select(x => x.Id));
        var dongRedeem = kq.Items.Single(x => x.Id == giua.Id);
        Assert.Equal("Redeem", dongRedeem.EntryType); // tên enum, không phải số
        Assert.Equal(-4m, dongRedeem.AmountDelta);
        Assert.Equal(100m, dongRedeem.BalanceAfter);
        Assert.Equal("RetailBill", dongRedeem.ReferenceType);
        Assert.Equal(giua.OccurredAtUtc, dongRedeem.OccurredAtUtc);
        Assert.Equal("ghi chu", dongRedeem.Note);
        Assert.Equal(khach.Id, dongRedeem.CustomerId);
    }

    [Theory]
    [InlineData("OccurredAtUtc asc")]
    [InlineData("occurredatutc ASC")]
    [InlineData("  OccurredAtUtc   asc  ")]
    public async Task BR004_Ledger_Sorting_OccurredAtUtc_asc_cho_tang_dan(string sorting)
    {
        var m = BaBut(out var khach, out _, out var cu, out var giua, out var moi);

        var kq = await m.Dv.GetLedgerAsync(new GetLoyaltyLedgerInput { CustomerId = khach.Id, Sorting = sorting });

        Assert.Equal([cu.Id, giua.Id, moi.Id], kq.Items.Select(x => x.Id));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("OccurredAtUtc desc")]
    [InlineData("OccurredAtUtc")]                     // thiếu hướng ⇒ mặc định
    [InlineData("AmountDelta asc")]                   // ngoài whitelist ⇒ bỏ qua
    [InlineData("BalanceAfter asc")]
    [InlineData("OccurredAtUtc asc, AmountDelta asc")]// nhiều trường ⇒ không nhận
    [InlineData("OccurredAtUtc asc; DROP TABLE x")]   // chèn lạ ⇒ không nhận
    [InlineData("OccurredAtUtc ascending")]
    public async Task BR004_Ledger_Sorting_ngoai_whitelist_hoac_khong_phai_asc_thi_ve_mac_dinh_GIAM_dan(string? sorting)
    {
        var m = BaBut(out var khach, out _, out var cu, out var giua, out var moi);

        var kq = await m.Dv.GetLedgerAsync(new GetLoyaltyLedgerInput { CustomerId = khach.Id, Sorting = sorting });

        Assert.Equal([moi.Id, giua.Id, cu.Id], kq.Items.Select(x => x.Id));
    }

    [Fact]
    public async Task BR004_Ledger_tie_break_cung_OccurredAtUtc__CreationTime_giam_roi_Id_giam_nhung_asc_thi_dao_het()
    {
        var m = new MoiTruongDoc();
        var khach = m.Khach(10m);
        var tk = m.Nen.ThemTaiKhoan(khach.Id);
        var t = Luc.AddDays(-1);
        // Cùng OccurredAtUtc: a (tạo sớm), b (tạo muộn), c & d (cùng thời điểm tạo, Id khác).
        var a = m.ThemBut(tk, LoyaltyLedgerEntryType.Earn, 1m, t, Id(10), Luc.AddMinutes(-30));
        var b = m.ThemBut(tk, LoyaltyLedgerEntryType.Earn, 2m, t, Id(11), Luc.AddMinutes(-20));
        var c = m.ThemBut(tk, LoyaltyLedgerEntryType.Earn, 3m, t, Id(12), Luc.AddMinutes(-10));
        var d = m.ThemBut(tk, LoyaltyLedgerEntryType.Earn, 4m, t, Id(13), Luc.AddMinutes(-10));

        var giam = await m.Dv.GetLedgerAsync(new GetLoyaltyLedgerInput { CustomerId = khach.Id });
        var tang = await m.Dv.GetLedgerAsync(new GetLoyaltyLedgerInput { CustomerId = khach.Id, Sorting = "OccurredAtUtc asc" });

        // giảm: CreationTime giảm (c,d trước b trước a); trong c/d Id giảm (d trước c)
        Assert.Equal([d.Id, c.Id, b.Id, a.Id], giam.Items.Select(x => x.Id));
        Assert.Equal([a.Id, b.Id, c.Id, d.Id], tang.Items.Select(x => x.Id));
    }

    [Fact]
    public async Task BR004_Ledger_chi_tra_but_toan_cua_khach_duoc_hoi__tong_va_trang_khong_lan_khach_khac()
    {
        var m = BaBut(out var khach, out _, out _, out _, out _);
        var khac = m.Khach(1m);
        var tkKhac = m.Nen.ThemTaiKhoan(khac.Id);
        m.ThemBut(tkKhac, LoyaltyLedgerEntryType.Earn, 1m, Luc);

        var kq = await m.Dv.GetLedgerAsync(new GetLoyaltyLedgerInput { CustomerId = khach.Id });

        Assert.Equal(3, kq.TotalCount);
        Assert.All(kq.Items, x => Assert.Equal(khach.Id, x.CustomerId));
    }

    [Fact]
    public async Task BR004_Ledger_phan_trang_Skip_Max_TotalCount_la_tong_khong_phai_so_trang()
    {
        var m = BaBut(out var khach, out _, out var cu, out var giua, out var moi);

        var t1 = await m.Dv.GetLedgerAsync(new GetLoyaltyLedgerInput { CustomerId = khach.Id, SkipCount = 0, MaxResultCount = 2 });
        var t2 = await m.Dv.GetLedgerAsync(new GetLoyaltyLedgerInput { CustomerId = khach.Id, SkipCount = 2, MaxResultCount = 2 });
        var het = await m.Dv.GetLedgerAsync(new GetLoyaltyLedgerInput { CustomerId = khach.Id, SkipCount = 3, MaxResultCount = 2 });

        Assert.Equal(3, t1.TotalCount);
        Assert.Equal([moi.Id, giua.Id], t1.Items.Select(x => x.Id));
        Assert.Equal([cu.Id], t2.Items.Select(x => x.Id));
        Assert.Equal(3, t2.TotalCount);
        Assert.Empty(het.Items);
        Assert.Equal(3, het.TotalCount);
    }

    [Fact]
    public async Task BR004_Ledger_khach_chua_co_but_toan_thi_trang_rong_0_khong_NEM()
    {
        var m = new MoiTruongDoc();
        var khach = m.Khach();

        var kq = await m.Dv.GetLedgerAsync(new GetLoyaltyLedgerInput { CustomerId = khach.Id });

        Assert.Equal(0, kq.TotalCount);
        Assert.Empty(kq.Items);
    }

    [Fact]
    public async Task TC_Ledger_khach_khong_ton_tai_NEM_0004_dong_nhat_voi_balance_preview_reconciliation()
    {
        var m = new MoiTruongDoc();

        var loi = await NemAsync(() => m.Dv.GetLedgerAsync(new GetLoyaltyLedgerInput { CustomerId = Guid.NewGuid() }));

        Assert.Equal(LoyaltyErrorCodes.AccountNotFound, loi.Code);
    }

    [Fact]
    public async Task BR018_Ledger_la_chi_doc__0_ghi()
    {
        var m = BaBut(out var khach, out _, out _, out _, out _);
        var truoc = m.Nen.Entries.TatCa.Count;

        await m.Dv.GetLedgerAsync(new GetLoyaltyLedgerInput { CustomerId = khach.Id, Sorting = "OccurredAtUtc asc" });

        Assert.Equal(0, m.Nen.TongGhiLoyalty);
        Assert.Equal(truoc, m.Nen.Entries.TatCa.Count);
    }

    // ═══ 4. GET adjustments ═════════════════════════════════════════════════════════════════════════

    private static LoyaltyAdjustmentRequest YeuCau(MoiTruongDoc m, LoyaltyAccount tk, decimal soTien, DateTime taoLuc, LoyaltyAdjustmentStatus dich, Guid id)
    {
        var r = LoyaltyAdjustmentRequest.Create(id, tk, soTien, "ly do", "TICKET-1", Guid.NewGuid(), null, Luc); // ngưỡng trống ⇒ PendingApproval
        switch (dich)
        {
            case LoyaltyAdjustmentStatus.Approved:
                r.Approve(Guid.NewGuid(), false, Luc);
                break;
            case LoyaltyAdjustmentStatus.Rejected:
                r.Reject(Guid.NewGuid(), false, Luc);
                break;
        }

        DatThoiGianTao(r, taoLuc);
        m.DieuChinh.Them(r);
        return r;
    }

    [Fact]
    public async Task BR024_Adjustments_loc_theo_Status_ten_enum__chi_tra_dung_trang_thai()
    {
        var m = new MoiTruongDoc();
        var tk = m.Nen.ThemTaiKhoan(m.Khach().Id);
        var cho = YeuCau(m, tk, 5m, Luc.AddHours(-3), LoyaltyAdjustmentStatus.PendingApproval, Id(1));
        var duyet = YeuCau(m, tk, -3m, Luc.AddHours(-2), LoyaltyAdjustmentStatus.Approved, Id(2));
        var tuChoi = YeuCau(m, tk, 7m, Luc.AddHours(-1), LoyaltyAdjustmentStatus.Rejected, Id(3));

        Assert.Equal([cho.Id], (await m.Dv.GetAdjustmentsAsync(new GetLoyaltyAdjustmentsInput { Status = "PendingApproval" })).Items.Select(x => x.Id));
        Assert.Equal([duyet.Id], (await m.Dv.GetAdjustmentsAsync(new GetLoyaltyAdjustmentsInput { Status = "Approved" })).Items.Select(x => x.Id));
        Assert.Equal([tuChoi.Id], (await m.Dv.GetAdjustmentsAsync(new GetLoyaltyAdjustmentsInput { Status = "Rejected" })).Items.Select(x => x.Id));
        Assert.Empty((await m.Dv.GetAdjustmentsAsync(new GetLoyaltyAdjustmentsInput { Status = "Applied" })).Items);
        Assert.Equal(3, (await m.Dv.GetAdjustmentsAsync(new GetLoyaltyAdjustmentsInput())).TotalCount);
        Assert.Equal(3, (await m.Dv.GetAdjustmentsAsync(new GetLoyaltyAdjustmentsInput { Status = "  " })).TotalCount); // trắng = không lọc
    }

    [Theory]
    [InlineData("pendingapproval")] // phân biệt hoa thường (khớp regex của DTO)
    [InlineData("Unknown")]
    [InlineData("0")]                // chuỗi số KHÔNG được nhận (Enum.TryParse cũ nhận ⇒ PendingApproval)
    [InlineData("1")]
    [InlineData("99")]
    [InlineData("-1")]
    [InlineData("Applied,Rejected")] // tổ hợp KHÔNG được nhận (cũ: 3|2 = Applied)
    [InlineData("Approved,Rejected")]
    [InlineData("Applied|Rejected")]
    public async Task BR024_Adjustments_Status_la_hoac_so_hoac_to_hop_NEM_AbpValidationException_khong_tra_tat_ca(string status)
    {
        var m = new MoiTruongDoc();
        var tk = m.Nen.ThemTaiKhoan(m.Khach().Id);
        YeuCau(m, tk, 5m, Luc, LoyaltyAdjustmentStatus.PendingApproval, Id(1));

        await Assert.ThrowsAsync<Volo.Abp.Validation.AbpValidationException>(() => m.Dv.GetAdjustmentsAsync(new GetLoyaltyAdjustmentsInput { Status = status }));
    }

    [Fact]
    public async Task BR024_Adjustments_loc_theo_CustomerId_va_map_DTO_day_du()
    {
        var m = new MoiTruongDoc();
        var k1 = m.Khach();
        var k2 = m.Khach();
        var tk1 = m.Nen.ThemTaiKhoan(k1.Id);
        var tk2 = m.Nen.ThemTaiKhoan(k2.Id);
        var a = YeuCau(m, tk1, -9m, Luc.AddHours(-2), LoyaltyAdjustmentStatus.Approved, Id(1));
        YeuCau(m, tk2, 4m, Luc.AddHours(-1), LoyaltyAdjustmentStatus.PendingApproval, Id(2));

        var kq = await m.Dv.GetAdjustmentsAsync(new GetLoyaltyAdjustmentsInput { CustomerId = k1.Id });

        var dto = Assert.Single(kq.Items);
        Assert.Equal(1, kq.TotalCount);
        Assert.Equal(a.Id, dto.Id);
        Assert.Equal(tk1.Id, dto.AccountId);
        Assert.Equal(k1.Id, dto.CustomerId);
        Assert.Equal(-9m, dto.Amount);
        Assert.Equal("ly do", dto.Reason);
        Assert.Equal("TICKET-1", dto.TicketId);
        Assert.Equal("Approved", dto.Status);
        Assert.Equal(a.RequestedBy, dto.RequestedBy);
        Assert.Equal(a.DecidedBy, dto.DecidedBy);
        Assert.NotNull(dto.DecidedAtUtc);
        Assert.Null(dto.AppliedAtUtc);
        Assert.Equal(Luc.AddHours(-2), dto.CreatedAtUtc);
    }

    [Fact]
    public async Task BR024_Adjustments_mac_dinh_CreationTime_giam_asc_dao_nguoc_ten_ngoai_whitelist_ve_mac_dinh()
    {
        var m = new MoiTruongDoc();
        var tk = m.Nen.ThemTaiKhoan(m.Khach().Id);
        var x = YeuCau(m, tk, 1m, Luc.AddHours(-3), LoyaltyAdjustmentStatus.PendingApproval, Id(1));
        var y = YeuCau(m, tk, 2m, Luc.AddHours(-2), LoyaltyAdjustmentStatus.PendingApproval, Id(2));
        var z = YeuCau(m, tk, 3m, Luc.AddHours(-1), LoyaltyAdjustmentStatus.PendingApproval, Id(3));

        Assert.Equal([z.Id, y.Id, x.Id], (await m.Dv.GetAdjustmentsAsync(new GetLoyaltyAdjustmentsInput())).Items.Select(i => i.Id));
        Assert.Equal([x.Id, y.Id, z.Id], (await m.Dv.GetAdjustmentsAsync(new GetLoyaltyAdjustmentsInput { Sorting = "CreationTime asc" })).Items.Select(i => i.Id));
        Assert.Equal([z.Id, y.Id, x.Id], (await m.Dv.GetAdjustmentsAsync(new GetLoyaltyAdjustmentsInput { Sorting = "Amount asc" })).Items.Select(i => i.Id));
        Assert.Equal([z.Id, y.Id, x.Id], (await m.Dv.GetAdjustmentsAsync(new GetLoyaltyAdjustmentsInput { Sorting = "OccurredAtUtc asc" })).Items.Select(i => i.Id));
    }

    [Fact]
    public async Task BR024_Adjustments_tie_break_cung_CreationTime_theo_Id_va_phan_trang()
    {
        var m = new MoiTruongDoc();
        var tk = m.Nen.ThemTaiKhoan(m.Khach().Id);
        var t = Luc.AddHours(-1);
        var a = YeuCau(m, tk, 1m, t, LoyaltyAdjustmentStatus.PendingApproval, Id(1));
        var b = YeuCau(m, tk, 2m, t, LoyaltyAdjustmentStatus.PendingApproval, Id(2));
        var c = YeuCau(m, tk, 3m, t, LoyaltyAdjustmentStatus.PendingApproval, Id(3));

        var giam = await m.Dv.GetAdjustmentsAsync(new GetLoyaltyAdjustmentsInput { SkipCount = 0, MaxResultCount = 2 });
        var tang = await m.Dv.GetAdjustmentsAsync(new GetLoyaltyAdjustmentsInput { Sorting = "CreationTime asc", SkipCount = 1, MaxResultCount = 2 });

        Assert.Equal([c.Id, b.Id], giam.Items.Select(i => i.Id));
        Assert.Equal(3, giam.TotalCount);
        Assert.Equal([b.Id, c.Id], tang.Items.Select(i => i.Id));
        _ = a;
    }

    // ═══ 5. GET reconciliation ══════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task NFR003_Reconciliation_co_customerId_gom_ca_LO_HET_HAN_CHUA_QUET__khop_thi_Difference_0_va_van_tra_dung_1_dong()
    {
        var m = new MoiTruongDoc();
        var khach = m.Khach(100m);
        var tk = m.Nen.ThemTaiKhoan(khach.Id);
        m.Nen.ThemLo(tk, 60m, expires: Luc.AddDays(30));
        m.Nen.ThemLo(tk, 40m, expires: Luc.AddDays(-5)); // hết hạn nhưng job chưa quét: vẫn thuộc Σ lô

        var kq = await m.Dv.GetReconciliationAsync(khach.Id);

        Assert.Equal(khach.Id, kq.CustomerId);
        Assert.Equal(100m, kq.PointsFromDirectory);
        Assert.Equal(100m, kq.PointsFromLots);
        Assert.Equal(0m, kq.Difference);
        Assert.Equal(1, kq.CustomersChecked);
        Assert.False(kq.Truncated);
        var dong = Assert.Single(kq.Items); // có customerId ⇒ luôn 1 dòng (kể cả không lệch)
        Assert.Equal((khach.Id, 100m, 100m, 0m), (dong.CustomerId, dong.PointsFromDirectory, dong.PointsFromLots, dong.Difference));
    }

    [Fact]
    public async Task NFR003_Reconciliation_lech_thi_Difference_la_Directory_tru_Lots__duong_khi_so_khach_cao_hon_va_am_khi_thap_hon()
    {
        var m = new MoiTruongDoc();
        var cao = m.Khach(100m);
        var thap = m.Khach(30m);
        m.Nen.ThemLo(m.Nen.ThemTaiKhoan(cao.Id), 70m);
        m.Nen.ThemLo(m.Nen.ThemTaiKhoan(thap.Id), 50m);

        var kCao = await m.Dv.GetReconciliationAsync(cao.Id);
        var kThap = await m.Dv.GetReconciliationAsync(thap.Id);

        Assert.Equal(30m, kCao.Difference);
        Assert.Equal(30m, kCao.Items.Single().Difference);
        Assert.Equal(-20m, kThap.Difference);
        Assert.Equal(-20m, kThap.Items.Single().Difference);
    }

    [Fact]
    public async Task NFR003_Reconciliation_khach_chua_co_account_thi_PointsFromLots_0_Difference_bang_Points()
    {
        var m = new MoiTruongDoc();
        var khach = m.Khach(15m);

        var kq = await m.Dv.GetReconciliationAsync(khach.Id);

        Assert.Equal(0m, kq.PointsFromLots);
        Assert.Equal(15m, kq.Difference);
        Assert.Equal(1, kq.CustomersChecked);
    }

    [Fact]
    public async Task NFR003_Reconciliation_lo_cua_khach_khac_khong_lan_vao_tong()
    {
        var m = new MoiTruongDoc();
        var khach = m.Khach(10m);
        var khac = m.Khach(500m);
        m.Nen.ThemLo(m.Nen.ThemTaiKhoan(khach.Id), 10m);
        m.Nen.ThemLo(m.Nen.ThemTaiKhoan(khac.Id), 500m);

        var kq = await m.Dv.GetReconciliationAsync(khach.Id);

        Assert.Equal(10m, kq.PointsFromLots);
        Assert.Equal(0m, kq.Difference);
    }

    [Fact]
    public async Task TC_Reconciliation_khach_khong_ton_tai_NEM_0004()
    {
        var m = new MoiTruongDoc();

        var loi = await NemAsync(() => m.Dv.GetReconciliationAsync(Guid.NewGuid()));

        Assert.Equal(LoyaltyErrorCodes.AccountNotFound, loi.Code);
    }

    [Fact]
    public async Task NFR003_Reconciliation_quet_tenant_CHI_tra_dong_lech__tong_gom_ca_dong_khop()
    {
        var m = new MoiTruongDoc();
        var khop = m.Khach(10m);
        var lech = m.Khach(20m);
        var lech2 = m.Khach(5m);
        m.Nen.ThemLo(m.Nen.ThemTaiKhoan(khop.Id), 10m);
        m.Nen.ThemLo(m.Nen.ThemTaiKhoan(lech.Id), 25m);  // directory 20, lô 25 ⇒ -5
        m.Nen.ThemTaiKhoan(lech2.Id);                    // directory 5, 0 lô ⇒ +5

        var kq = await m.Dv.GetReconciliationAsync(null);

        Assert.Null(kq.CustomerId);
        Assert.Equal(3, kq.CustomersChecked);
        Assert.False(kq.Truncated);
        Assert.Equal(35m, kq.PointsFromDirectory);
        Assert.Equal(35m, kq.PointsFromLots);
        Assert.Equal(0m, kq.Difference); // -5 + 5 triệt tiêu ở tổng, nhưng từng dòng vẫn lệch
        Assert.Equal(2, kq.Items.Count);
        Assert.DoesNotContain(kq.Items, x => x.CustomerId == khop.Id);
        Assert.Equal(-5m, kq.Items.Single(x => x.CustomerId == lech.Id).Difference);
        Assert.Equal(5m, kq.Items.Single(x => x.CustomerId == lech2.Id).Difference);
    }

    [Fact]
    public async Task NFR003_Reconciliation_quet_tenant_het_khop_thi_Items_rong()
    {
        var m = new MoiTruongDoc();
        var k = m.Khach(10m);
        m.Nen.ThemLo(m.Nen.ThemTaiKhoan(k.Id), 10m);

        var kq = await m.Dv.GetReconciliationAsync(null);

        Assert.Empty(kq.Items);
        Assert.Equal(1, kq.CustomersChecked);
    }

    [Theory]
    [InlineData(499, 499, false)]
    [InlineData(500, 500, false)]  // đúng trần ⇒ KHÔNG cắt ngắn
    [InlineData(501, 500, true)]   // quá trần 1 ⇒ quét 500 + Truncated
    [InlineData(750, 500, true)]
    public async Task NFR003_Reconciliation_quet_tenant_tran_500_tai_khoan_va_co_Truncated(int soTaiKhoan, int daKiem, bool catNgan)
    {
        var m = new MoiTruongDoc();
        for (var i = 0; i < soTaiKhoan; i++)
        {
            m.Nen.ThemTaiKhoan(Guid.NewGuid());
        }

        var kq = await m.Dv.GetReconciliationAsync(null);

        Assert.Equal(daKiem, kq.CustomersChecked);
        Assert.Equal(catNgan, kq.Truncated);
        Assert.Empty(kq.Items); // không khách nào có Points/lô ⇒ khớp
    }

    [Fact]
    public async Task NFR003_Reconciliation_co_customerId_thi_khong_bi_tran_500_chi_xet_dung_1_khach()
    {
        var m = new MoiTruongDoc();
        for (var i = 0; i < 600; i++)
        {
            m.Nen.ThemTaiKhoan(Guid.NewGuid());
        }

        var khach = m.Khach(7m);
        m.Nen.ThemLo(m.Nen.ThemTaiKhoan(khach.Id), 7m);

        var kq = await m.Dv.GetReconciliationAsync(khach.Id);

        Assert.Equal(1, kq.CustomersChecked);
        Assert.False(kq.Truncated);
        Assert.Single(kq.Items);
    }

    [Fact]
    public async Task BR018_Reconciliation_la_chi_doc__0_ghi_vao_moi_repo()
    {
        var m = new MoiTruongDoc();
        var k = m.Khach(10m);
        m.Nen.ThemLo(m.Nen.ThemTaiKhoan(k.Id), 4m);

        await m.Dv.GetReconciliationAsync(null);
        await m.Dv.GetReconciliationAsync(k.Id);

        Assert.Equal(0, m.Nen.TongGhiLoyalty);
        Assert.Equal(0, m.Nen.Khach.TongSoLanGhi);
    }
}
