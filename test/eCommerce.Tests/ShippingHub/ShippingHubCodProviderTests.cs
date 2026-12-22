using System.Reflection;
using System.Text.RegularExpressions;
using eCommerce.ShippingHub.Carriers.Cod;
using eCommerce.ShippingHub.Shipments;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Modularity;
using Volo.Abp.Settings;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// Client COD GIẢ — chỉ ở <c>test/</c> (<c>D-630</c>). Đếm mọi lời gọi hãng; <see cref="OtpDaNhan"/> chỉ để đối chiếu đúng chuỗi đã gửi và khẳng định không rò (<c>SHP-003-arch</c> §3.4).
/// </summary>
internal sealed class FakeCodProviderClient : ICodProviderClient
{
    public string ProviderCode { get; set; } = "hanggia";
    public bool? RequiresOtpToChangeCod { get; set; } = true;
    public long? MaxCodAmountMinorUnits { get; set; } = 5_000_000;
    public bool? SupportsReadBackCod { get; set; } = true;
    public HashSet<ShipmentStatus> ChoDoi { get; } = [ShipmentStatus.Created];
    public CodProviderOtpRequestResult KetQuaOtp { get; set; } = new(CodProviderOutcome.Success, otpSent: true);
    public CodProviderChangeResult KetQuaDoi { get; set; } = new(CodProviderOutcome.Success);
    public CodProviderSnapshot DocLai { get; set; } = CodProviderSnapshot.Unreadable;
    public List<string> LoiGoi { get; } = [];
    public List<string> OtpDaNhan { get; } = [];

    /// <summary>Chạy trước mỗi lời gọi (kiểm điều kiện, hoặc mô phỏng việc xảy ra giữa chừng).</summary>
    public Action<string>? TruocLoiGoi { get; set; }

    /// <summary>Có ⇒ mọi lời gọi ném ngoại lệ này (vẫn được đếm).</summary>
    public Exception? Nem { get; set; }

    public bool CanChangeCodInStatus(ShipmentStatus shipmentStatus) => ChoDoi.Contains(shipmentStatus);

    public Task<CodProviderOtpRequestResult> RequestOtpAsync(CodChangeRequest request, CancellationToken ct = default) => Ghi("otp", KetQuaOtp);
    public Task<CodProviderChangeResult> ChangeCodWithOtpAsync(CodChangeRequest request, string otp, CancellationToken ct = default)
    {
        OtpDaNhan.Add(otp);
        return Ghi("doi-co-otp", KetQuaDoi);
    }

    public Task<CodProviderChangeResult> ChangeCodAsync(CodChangeRequest request, CancellationToken ct = default) => Ghi("doi", KetQuaDoi);
    public Task<CodProviderSnapshot> ReadCodAsync(string providerTrackingCode, CancellationToken ct = default) => Ghi("doc", DocLai);

    private Task<T> Ghi<T>(string ten, T kq)
    {
        TruocLoiGoi?.Invoke(ten);
        LoiGoi.Add(ten);
        return Nem is null ? Task.FromResult(kq) : Task.FromException<T>(Nem);
    }
}

/// <summary>
/// `SHP-003` lát `W28-2b1` — cổng hãng COD: factory, <c>CodProviderGate</c> (fail-closed `0101`), <c>ShippingHubCodProviderOptions</c>, <c>CodApprovalPolicy</c>, 3 khoá `shipping:cod-*`.
/// Phủ `TC-16`, `TC-27`, `TC-42`, `TC-44`–`TC-46`, quét `D-630` (`BR-02`, `BR-04`, `BR-07`, `BR-10`, `BR-15`). "0 dòng / 0 lời gọi hãng" qua app service thuộc lát `W28-2b2`.
/// </summary>
public class ShippingHubCodProviderTests
{
    private const string Hang = "hanggia";
    private const string Ma0101 = "eCommerce:Shipping:0101";

    // ═════════════════════════ CodProviderGate ═════════════════════════

    /// <summary>Bộ ĐỦ điều kiện; mỗi ca chỉ phá đúng một thứ.</summary>
    private sealed class Bo
    {
        public FakeCodProviderClient Client { get; } = new();
        public ShippingHubCodProviderOptions Cod { get; } = new()
        {
            Enabled = true, RequiresOtpToChangeCod = true, MaxCodAmount = 5_000_000m, CodChangeApiPath = "/doi", CodReadApiPath = "/doc",
        };

        public ShpFakeSettings Setting { get; } = new();
        public bool CoClient { get; set; } = true;
        public bool CoMucHang { get; set; } = true;
        public bool HangBat { get; set; } = true;

        public Bo()
        {
            Setting.GiaTri[ShippingHubSettingNames.CodApprovalThresholdAmount] = "2000000";
            Setting.GiaTri[ShippingHubSettingNames.CodMaxAdjustmentsPerShipmentPerDay] = "3";
            Setting.GiaTri[ShippingHubSettingNames.CodRequireDistinctApprover] = "false";
            Setting.GiaTri[ShippingHubSettingNames.CodOtpTtlSeconds] = "300";
            Setting.GiaTri[ShippingHubSettingNames.CodOtpMaxAttempts] = "5";
        }

        public Task<CodProviderContext> KiemAsync(string ma = Hang)
        {
            var sc = new ServiceCollection();
            sc.AddSingleton(Client);
            CodProviderClientRegistration[] dk = CoClient ? [new CodProviderClientRegistration(Hang, typeof(FakeCodProviderClient))] : [];
            var opt = new ShippingHubOptions();
            if (CoMucHang)
                opt.Providers[Hang] = new ShippingHubProviderOptions { Enabled = HangBat, Cod = Cod };
            return new CodProviderGate(new CodProviderClientFactory(sc.BuildServiceProvider(), dk), new ShpFakeOptionsMonitor(opt), Setting).EnsureReadyAsync(ma);
        }

        public async Task Nem0101Async(string thieu)
        {
            var ex = await Assert.ThrowsAsync<BusinessException>(() => KiemAsync());
            Assert.Equal(Ma0101, ex.Code);
            Assert.Equal(thieu, ex.Data["missing"]); // đúng LÝ DO, không phải 0101 của một điều kiện khác
            Assert.Equal(Hang, ex.Data["provider"]);
            Assert.Empty(Client.LoiGoi);
        }
    }

    [Fact]
    public async Task Gate_du_cau_hinh_thi_tra_client_va_Setting_da_parse__0_loi_goi_hang()
    {
        var b = new Bo();
        b.Setting.GiaTri[ShippingHubSettingNames.CodRequireDistinctApprover] = "true";

        var kq = await b.KiemAsync("HangGia"); // mã hãng không phân biệt hoa/thường

        Assert.Same(b.Client, kq.Client);
        Assert.True(kq.RequiresOtp);
        Assert.Equal(5_000_000, kq.MaxCodAmountMinorUnits);
        Assert.Equal(new CodSettings(2_000_000, 3, true, 300, 5), kq.Settings);
        Assert.Empty(b.Client.LoiGoi);
    }

    [Fact]
    public async Task TC16_khong_co_client_dang_ky_thi_0101_du_cau_hinh_da_dien_du()
        => await new Bo { CoClient = false }.Nem0101Async("ICodProviderClient");

    [Fact]
    public async Task TC16_Cod_Enabled_false_hoac_chua_khai_muc_hang_thi_0101()
    {
        var tat = new Bo();
        tat.Cod.Enabled = false;
        await tat.Nem0101Async("Cod.Enabled");
        await new Bo { CoMucHang = false }.Nem0101Async("Cod.Enabled");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task TC16_TC45_path_doi_hoac_path_doc_lai_rong_thi_0101(string? path)
    {
        var doi = new Bo();
        doi.Cod.CodChangeApiPath = path;
        await doi.Nem0101Async("Cod.CodChangeApiPath");

        var doc = new Bo();
        doc.Cod.CodReadApiPath = path;
        await doc.Nem0101Async("Cod.CodReadApiPath");
    }

    [Theory]
    [InlineData("ShippingHub.Cod.OtpTtlSeconds", null)]
    [InlineData("ShippingHub.Cod.OtpTtlSeconds", "")]
    [InlineData("ShippingHub.Cod.OtpMaxAttempts", null)]
    [InlineData("ShippingHub.Cod.OtpMaxAttempts", "")]
    public async Task TC16_hang_can_OTP_ma_Setting_OTP_trong_thi_0101__hang_khong_can_OTP_thi_qua(string ten, string? giaTri)
    {
        var b = new Bo();
        b.Setting.GiaTri[ten] = giaTri;
        await b.Nem0101Async(ten);

        b.Cod.RequiresOtpToChangeCod = false;
        b.Client.RequiresOtpToChangeCod = false;
        Assert.False((await b.KiemAsync()).RequiresOtp);
    }

    /// <summary>Setting chưa đặt phải ra `null` (bên gọi đưa vào `PendingApproval`), không ra số đoán.</summary>
    [Fact]
    public async Task TC16_Setting_nguong_va_tran_trong_thi_null__khong_NEM_khong_mac_dinh()
    {
        var b = new Bo();
        b.Setting.GiaTri[ShippingHubSettingNames.CodApprovalThresholdAmount] = "";
        b.Setting.GiaTri[ShippingHubSettingNames.CodMaxAdjustmentsPerShipmentPerDay] = "";
        b.Setting.GiaTri[ShippingHubSettingNames.CodRequireDistinctApprover] = "";

        Assert.Equal(new CodSettings(null, null, false, 300, 5), (await b.KiemAsync()).Settings);
    }

    /// <summary>Biên HỢP LỆ: ngưỡng/trần <c>0</c> là "đã đặt" (không phải trống, không phải lỗi); hạn và số lần OTP nhỏ nhất là <c>1</c>.</summary>
    [Fact]
    public async Task S9_Setting_o_bien_hop_le_duoc_nhan_dung_so__0_khong_bi_hieu_la_trong()
    {
        var b = new Bo();
        b.Setting.GiaTri[ShippingHubSettingNames.CodApprovalThresholdAmount] = "0";
        b.Setting.GiaTri[ShippingHubSettingNames.CodMaxAdjustmentsPerShipmentPerDay] = "0";
        b.Setting.GiaTri[ShippingHubSettingNames.CodOtpTtlSeconds] = "1";
        b.Setting.GiaTri[ShippingHubSettingNames.CodOtpMaxAttempts] = "1";

        Assert.Equal(new CodSettings(0, 0, false, 1, 1), (await b.KiemAsync()).Settings);
    }

    /// <summary>Arch S9: có giá trị mà không parse được ⇒ `0101`. `2.000.000`/`2,000,000`/`2.000` bị từ chối, không đoán dấu phân cách.</summary>
    [Theory]
    [InlineData("ShippingHub.Cod.ApprovalThresholdAmount", "2.000.000")]
    [InlineData("ShippingHub.Cod.ApprovalThresholdAmount", "2,000,000")]
    [InlineData("ShippingHub.Cod.ApprovalThresholdAmount", "2.000")]
    [InlineData("ShippingHub.Cod.ApprovalThresholdAmount", "2000000.5")]
    [InlineData("ShippingHub.Cod.ApprovalThresholdAmount", "-1")]
    [InlineData("ShippingHub.Cod.ApprovalThresholdAmount", "abc")]
    [InlineData("ShippingHub.Cod.MaxAdjustmentsPerShipmentPerDay", "ba")]
    [InlineData("ShippingHub.Cod.MaxAdjustmentsPerShipmentPerDay", "-1")]
    [InlineData("ShippingHub.Cod.MaxAdjustmentsPerShipmentPerDay", "3000000000")]
    [InlineData("ShippingHub.Cod.RequireDistinctApprover", "co")]
    [InlineData("ShippingHub.Cod.RequireDistinctApprover", "1")]
    [InlineData("ShippingHub.Cod.OtpTtlSeconds", "5m")]
    [InlineData("ShippingHub.Cod.OtpTtlSeconds", "0")]
    [InlineData("ShippingHub.Cod.OtpMaxAttempts", "0")]
    [InlineData("ShippingHub.Cod.OtpMaxAttempts", "x")]
    public async Task S9_Setting_co_gia_tri_ma_khong_parse_duoc_thi_0101(string ten, string giaTri)
    {
        var b = new Bo();
        b.Setting.GiaTri[ten] = giaTri;
        await b.Nem0101Async(ten);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(false)]
    public async Task TC44_hang_khong_doc_lai_duoc_thi_0101(bool? docLai)
    {
        var b = new Bo();
        b.Client.SupportsReadBackCod = docLai;
        await b.Nem0101Async("SupportsReadBackCod");
    }

    /// <summary>TC-46: `null` không bao giờ thành `false`; cấu hình và client nói khác nhau cũng dừng (nếu đi tiếp có thể bỏ qua OTP).</summary>
    [Theory]
    [InlineData(null, null)]
    [InlineData(null, false)]
    [InlineData(false, null)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task TC46_RequiresOtp_null_hoac_lech_giua_cau_hinh_va_client_thi_0101(bool? cauHinh, bool? client)
    {
        var b = new Bo();
        b.Cod.RequiresOtpToChangeCod = cauHinh;
        b.Client.RequiresOtpToChangeCod = client;
        await b.Nem0101Async("Cod.RequiresOtpToChangeCod");
    }

    /// <summary>SRS §1 Pre-Condition + §6.3: thiếu trần của hãng ⇒ `0101`, không hiểu là "không có trần". Cấu hình và client khác số (hoặc trần lẻ/âm) cũng dừng.</summary>
    [Theory]
    [InlineData(null, 5_000_000L)]
    [InlineData(null, null)]
    [InlineData("5000000", null)]
    [InlineData("5000000", 4_999_999L)]
    [InlineData("4999999", 5_000_000L)] // lệch theo CHIỀU NGƯỢC: client cao hơn cấu hình cũng dừng
    [InlineData("5000000.5", 5_000_000L)]
    [InlineData("-1", -1L)]
    public async Task TC16_MaxCodAmount_trong_hoac_lech_giua_cau_hinh_va_client_thi_0101(string? cauHinh, long? client)
    {
        var b = new Bo();
        b.Cod.MaxCodAmount = cauHinh is null ? null : decimal.Parse(cauHinh, System.Globalization.CultureInfo.InvariantCulture);
        b.Client.MaxCodAmountMinorUnits = client;
        await b.Nem0101Async("Cod.MaxCodAmount");
    }

    /// <summary>`D-636` (i): tắt hãng (ngừng nhận vận đơn mới) không chặn đổi COD của vận đơn đã có.</summary>
    [Fact]
    public async Task D636_hang_tat_ma_Cod_bat_thi_khong_NEM()
    {
        var b = new Bo { HangBat = false };
        var kq = await b.KiemAsync();
        Assert.Same(b.Client, kq.Client);
        Assert.True(kq.RequiresOtp);
        Assert.Empty(b.Client.LoiGoi);
    }

    /// <summary>`D-636` (ii): công tắc của đổi COD là <c>Cod.Enabled</c>, kể cả khi hãng đang bật.</summary>
    [Fact]
    public async Task D636_hang_bat_ma_Cod_tat_thi_0101()
    {
        var b = new Bo { HangBat = true };
        b.Cod.Enabled = false;
        await b.Nem0101Async("Cod.Enabled");
    }

    // ═════════════════════════ Factory + DI thật của module ═════════════════════════

    private static CodProviderClientFactory Factory(FakeCodProviderClient client, params CodProviderClientRegistration[] dk)
        => new(new ServiceCollection().AddSingleton(client).BuildServiceProvider(), dk);

    [Fact]
    public void Factory_TryGet_khong_phan_biet_hoa_thuong__ma_la_rong_null_tra_null()
    {
        var c = new FakeCodProviderClient();
        var f = Factory(c, new CodProviderClientRegistration(Hang, typeof(FakeCodProviderClient)));

        Assert.Same(c, f.TryGet("HANGGIA"));
        Assert.Null(f.TryGet("khac"));
        Assert.Null(f.TryGet(" "));
        Assert.Null(f.TryGet(null!));
    }

    [Fact]
    public void Factory_dang_ky_sai_thi_NEM_khong_im_lang()
    {
        var c = new FakeCodProviderClient();
        var dung = new CodProviderClientRegistration(Hang, typeof(FakeCodProviderClient));

        Assert.Throws<InvalidOperationException>(() => Factory(c, new CodProviderClientRegistration(" ", typeof(FakeCodProviderClient))));
        Assert.Throws<InvalidOperationException>(() => Factory(c, new CodProviderClientRegistration(Hang, typeof(string))));
        Assert.Throws<InvalidOperationException>(() => Factory(c, dung, dung with { ProviderCode = "HANGGIA" }));
        Assert.Throws<InvalidOperationException>(() => Factory(new FakeCodProviderClient { ProviderCode = "khac" }, dung).TryGet(Hang));
    }

    /// <summary>`D-630` + `TC-46` (a): DI thật của module có 0 client ⇒ `ghn`/`ghtk` ra `0101` dù ai đó điền đủ cấu hình.</summary>
    [Theory]
    [InlineData("ghn")]
    [InlineData("ghtk")]
    public async Task D630_TC46_DI_that_cua_module_0_client_COD__hang_that_ra_0101(string ma)
    {
        var sc = new ServiceCollection();
        new ShippingHubApplicationModule().ConfigureServices(new ServiceConfigurationContext(sc));
        sc.Configure<ShippingHubOptions>(o => o.Providers[ma] = new ShippingHubProviderOptions
        {
            Enabled = true,
            AllowSimulation = true, // cờ của SHP-001 KHÔNG được mở đường COD
            Cod = new ShippingHubCodProviderOptions { Enabled = true, RequiresOtpToChangeCod = false, MaxCodAmount = 5_000_000m, CodChangeApiPath = "/a", CodReadApiPath = "/b" },
        });
        sc.AddSingleton<ISettingProvider>(new ShpFakeSettings());
        sc.AddTransient<CodProviderGate>(); // app thật: ABP tự đăng ký theo ITransientDependency
        Assert.DoesNotContain(sc, d => d.ServiceType == typeof(CodProviderClientRegistration));
        Assert.Equal(ServiceLifetime.Scoped, sc.Single(d => d.ServiceType == typeof(ICodProviderClientFactory)).Lifetime);

        using var sp = sc.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        using var scope = sp.CreateScope();
        var ex = await Assert.ThrowsAsync<BusinessException>(() => scope.ServiceProvider.GetRequiredService<CodProviderGate>().EnsureReadyAsync(ma));
        Assert.Equal(Ma0101, ex.Code);
        Assert.Equal("ICodProviderClient", ex.Data["missing"]);
        Assert.True(typeof(Volo.Abp.DependencyInjection.ITransientDependency).IsAssignableFrom(typeof(CodProviderGate)));
    }

    // ═════════════════════════ Options ═════════════════════════

    private static ShippingHubCodProviderOptions Bind(params (string Khoa, string? GiaTri)[] cap)
    {
        var goc = cap.ToDictionary(x => "ShippingHub:Providers:h:" + x.Khoa, x => x.GiaTri);
        goc["ShippingHub:Providers:h:Enabled"] = "true";
        var sc = new ServiceCollection();
        sc.Configure<ShippingHubOptions>(new ConfigurationBuilder().AddInMemoryCollection(goc).Build().GetSection("ShippingHub"));
        using var sp = sc.BuildServiceProvider();
        return sp.GetRequiredService<Microsoft.Extensions.Options.IOptionsMonitor<ShippingHubOptions>>().CurrentValue.GetProvider("h")!.Cod;
    }

    [Fact]
    public void BR02_options_Cod_mac_dinh_la_chua_cau_hinh_va_bind_du_truong()
    {
        var trong = Bind();
        Assert.False(trong.Enabled);
        Assert.Null(trong.RequiresOtpToChangeCod); // null, KHÔNG phải false
        Assert.Null(trong.MaxCodAmount);
        Assert.Null(trong.CodChangeApiPath);
        Assert.Null(trong.CodReadApiPath);

        var du = Bind(("Cod:Enabled", "true"), ("Cod:RequiresOtpToChangeCod", "true"), ("Cod:MaxCodAmount", "5000000"), ("Cod:CodChangeApiPath", "/a"), ("Cod:CodReadApiPath", "/b"));
        Assert.True(du.Enabled);
        Assert.True(du.RequiresOtpToChangeCod);
        Assert.Equal(5_000_000, ShippingMoney.ToVndMinorUnits(du.MaxCodAmount!.Value));
        Assert.Equal("/a", du.CodChangeApiPath);
        Assert.Equal("/b", du.CodReadApiPath);
    }

    [Fact]
    public void D630_muc_Cod_khong_co_co_mo_phong__tap_truong_dich_danh()
        => Assert.Equal(
            ["CodChangeApiPath", "CodReadApiPath", "Enabled", "MaxCodAmount", "RequiresOtpToChangeCod"],
            typeof(ShippingHubCodProviderOptions).GetProperties().Select(p => p.Name).OrderBy(x => x, StringComparer.Ordinal));

    // ═════════════════════════ CodApprovalPolicy (§5.1 bước 9 (f)) ═════════════════════════

    [Theory]
    // ngưỡng 2.000.000, trần 3
    [InlineData(300_000L, 250_000L, 2_000_000L, 3, CodApprovalDecision.NotRequired)]
    [InlineData(2_300_000L, 300_000L, 2_000_000L, 3, CodApprovalDecision.NotRequired)]    // chênh ĐÚNG bằng ngưỡng: chưa vượt
    [InlineData(2_300_001L, 300_000L, 2_000_000L, 3, CodApprovalDecision.AboveThreshold)] // +1 đồng
    [InlineData(300_000L, 2_300_001L, 2_000_000L, 3, CodApprovalDecision.AboveThreshold)] // giảm dùng cùng ngưỡng (D-598)
    [InlineData(300_000L, 2_300_000L, 2_000_000L, 3, CodApprovalDecision.NotRequired)]
    [InlineData(300_001L, 300_000L, 0L, 3, CodApprovalDecision.AboveThreshold)]           // ngưỡng 0 là "đã đặt": mọi chênh lệch đều vượt
    [InlineData(300_000L, 250_000L, 2_000_000L, 0, CodApprovalDecision.NotRequired)]      // trần 0 là "đã đặt": vượt trần là việc của 0304 ở bước (d), không phải chờ duyệt
    // Setting trống
    [InlineData(300_000L, 250_000L, null, 3, CodApprovalDecision.ThresholdUnset)]
    [InlineData(300_000L, 250_000L, 2_000_000L, null, CodApprovalDecision.DailyCapUnset)]
    // về 0 luôn chờ duyệt (D-599)
    [InlineData(0L, 300_000L, 2_000_000L, 3, CodApprovalDecision.ZeroAmount)]
    // thứ tự nhánh khi nhiều điều kiện cùng đúng
    [InlineData(0L, 9_000_000L, null, null, CodApprovalDecision.ZeroAmount)]
    [InlineData(9_000_000L, 1L, null, null, CodApprovalDecision.ThresholdUnset)]
    [InlineData(9_000_000L, 1L, 2_000_000L, null, CodApprovalDecision.DailyCapUnset)]
    // biên long: không tràn, không ném
    [InlineData(long.MaxValue, 0L, 2_000_000L, 3, CodApprovalDecision.AboveThreshold)]
    [InlineData(1L, long.MaxValue, 2_000_000L, 3, CodApprovalDecision.AboveThreshold)]
    public void BR07_CodApprovalPolicy(long moi, long cu, long? nguong, int? tran, CodApprovalDecision mong)
        => Assert.Equal(mong, CodApprovalPolicy.Decide(moi, cu, nguong, tran));

    // ═════════════════════════ Kiểu của cổng hãng ═════════════════════════

    [Fact]
    public void CodProviderOutcome_so_dich_danh_SRS_6_1()
        => Assert.Equal(
            ["Success=0", "OtpInvalid=1", "PermissionDenied=2", "StatusNotAllowed=3", "AmountInvalid=4", "NotFound=5", "Unknown=6", "QuotaExceeded=7"],
            Enum.GetValues<CodProviderOutcome>().Select(x => $"{x}={(int)x}"));

    [Fact]
    public void Ket_qua_hang_dung_sai_thi_NEM()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CodChangeRequest("VD1", -1, "VND"));
        Assert.Throws<ArgumentException>(() => new CodChangeRequest(" ", 1, "VND"));
        Assert.Throws<ArgumentException>(() => new CodChangeRequest("VD1", 1, "vnd"));
        Assert.Equal(0, new CodChangeRequest("VD1", 0, "VND").NewCodAmountMinorUnits); // 0 = bỏ thu hộ, hợp lệ

        Assert.Throws<ArgumentException>(() => new CodProviderOtpRequestResult(CodProviderOutcome.Unknown, otpSent: true));
        Assert.Throws<ArgumentException>(() => new CodProviderOtpRequestResult(CodProviderOutcome.OtpInvalid, otpSent: false));
        Assert.False(new CodProviderOtpRequestResult(CodProviderOutcome.Success, otpSent: false).OtpSent); // ca 0307 phải biểu diễn được
        Assert.Throws<ArgumentOutOfRangeException>(() => new CodProviderChangeResult((CodProviderOutcome)99));

        Assert.Null(CodProviderSnapshot.Unreadable.CodAmountMinorUnits);
        Assert.Throws<ArgumentOutOfRangeException>(() => CodProviderSnapshot.Read(-1, "VND"));
        Assert.Throws<ArgumentException>(() => CodProviderSnapshot.Read(1, ""));
    }

    /// <summary>BR-04: OTP chỉ là tham số của lời gọi; không thuộc tính `string` nào của cổng hãng mang tên OTP (`OtpSent`/`RequiresOtp…` là cờ, `OtpTtlSeconds`… là số).</summary>
    [Fact]
    public void BR04_kieu_cua_cong_hang_khong_co_cho_chua_OTP()
    {
        var kieu = typeof(ICodProviderClient).Assembly.GetTypes().Concat(typeof(CodProviderGate).Assembly.GetTypes())
            .Where(t => t.Namespace == typeof(ICodProviderClient).Namespace).ToList();
        Assert.Contains(typeof(CodChangeRequest), kieu);

        var otp = kieu.SelectMany(t => t.GetProperties().Where(p => p.Name.Contains("Otp", StringComparison.OrdinalIgnoreCase)).Select(p => (Ten: $"{t.Name}.{p.Name}", p.PropertyType))).ToList();
        Assert.NotEmpty(otp);
        Assert.All(otp, x => Assert.False(x.PropertyType == typeof(string), x.Ten));

        // Yêu cầu gửi hãng: tập trường đích danh — thêm trường (dù đặt tên khác) để chở OTP ⇒ đỏ.
        Assert.Equal(
            ["CorrelationId", "Currency", "NewCodAmountMinorUnits", "ProviderTrackingCode"],
            typeof(CodChangeRequest).GetProperties().Select(p => p.Name).OrderBy(x => x, StringComparer.Ordinal));
    }

    // ═════════════════════════ Khoá phân tán (§3.7) ═════════════════════════

    /// <summary>`BR-15` / `TC-42`: đúng định dạng §3.7.</summary>
    [Fact]
    public void TC42_3_khoa_cod_dung_dinh_dang__tenant_null_la_host__khong_tien_to_ecommerce()
    {
        var t = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        var s = Guid.Parse("11111111-2222-3333-4444-555555555555");

        Assert.Equal($"shipping:cod-adjust:{t}:{s}", ShippingHubLockKeys.CodAdjustment(t, s));
        Assert.Equal($"shipping:cod-adjust:host:{s}", ShippingHubLockKeys.CodAdjustment(null, s));
        Assert.Equal($"shipping:cod-reconcile:ghn:{t}", ShippingHubLockKeys.CodReconcileRun("ghn", t));
        Assert.Equal("shipping:cod-reconcile:ghn:host", ShippingHubLockKeys.CodReconcileRun("ghn", null));
        Assert.Equal($"shipping:cod-adjust-retry:{t}", ShippingHubLockKeys.CodAdjustRetry(t));
        Assert.Equal("shipping:cod-adjust-retry:host", ShippingHubLockKeys.CodAdjustRetry(null));
        Assert.Throws<ArgumentException>(() => ShippingHubLockKeys.CodReconcileRun(" ", t));
    }

    // ═════════════════════════ Quét mã nguồn ═════════════════════════

    private static string GocRepo()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
        {
            if (File.Exists(Path.Combine(d.FullName, "eCommerce.slnx")))
                return d.FullName;
        }

        throw new DirectoryNotFoundException("Không tìm thấy `eCommerce.slnx` — phép kiểm vô nghĩa.");
    }

    /// <summary>(đường dẫn tương đối, mã đã bỏ dòng chú thích) của mọi `.cs` dưới <paramref name="goc"/>.</summary>
    private static List<(string Tep, string Ma)> MaNguon(params string[] goc)
        => Directory.GetFiles(Path.Combine([GocRepo(), .. goc]), "*.cs", SearchOption.AllDirectories)
            .Select(f => (Day: f, Tep: Path.GetRelativePath(GocRepo(), f).Replace('\\', '/')))
            .Where(f => !f.Tep.Contains("/obj/", StringComparison.Ordinal) && !f.Tep.Contains("/bin/", StringComparison.Ordinal))
            .Select(f => (f.Tep, string.Join('\n', File.ReadAllLines(f.Day).Where(l => !l.TrimStart().StartsWith("//", StringComparison.Ordinal)))))
            .ToList();

    /// <summary>TC-42: quét cả module — 0 literal chuỗi (thường, nội suy) bắt đầu `ecommerce:`. So phân biệt hoa/thường để không dính mã lỗi `eCommerce:Shipping:*`.</summary>
    [Fact]
    public void TC42_0_literal_bat_dau_ecommerce_trong_modules_ShippingHub()
    {
        var module = MaNguon("modules", "ShippingHub");
        Assert.True(module.Count > 50, "quét rỗng");
        Assert.Contains(module, x => x.Ma.Contains("\"shipping:cod-adjust:", StringComparison.Ordinal)); // điểm đo có thật
        Assert.Empty(module.Where(x => x.Ma.Contains("\"ecommerce:", StringComparison.Ordinal)).Select(x => x.Tep));
    }

    /// <summary>
    /// TC-27 (BR-02): mã hãng, trần của hãng và URL không nằm trong code nghiệp vụ. Hai chỗ ĐƯỢC phép gõ mã hãng là hằng `ShippingHubConsts` và adapter GHN của `SHP-001`.
    /// Luồng COD còn không được dẫn tới hằng mã hãng (tức là không có `if (hãng == …)`).
    /// </summary>
    [Fact]
    public void TC27_BR02_khong_hard_code_tham_so_hang()
    {
        var module = MaNguon("modules", "ShippingHub");
        Assert.True(module.Count > 50, "quét rỗng");

        Assert.Equal(
            ["modules/ShippingHub/eCommerce.ShippingHub.Application/Carriers/Ghn/GhnCarrierProvider.cs", "modules/ShippingHub/eCommerce.ShippingHub.Domain.Shared/ShippingHubConsts.cs"],
            module.Where(x => Regex.IsMatch(x.Ma, "\"(ghn|ghtk)\"", RegexOptions.IgnoreCase)).Select(x => x.Tep).OrderBy(x => x, StringComparer.Ordinal));
        Assert.Empty(module.Where(x => Regex.IsMatch(x.Ma, @"\b5_?000_?000|https?://")).Select(x => x.Tep));

        var cod = module.Where(x => x.Tep.Split('/')[^1].Contains("Cod", StringComparison.Ordinal) || x.Tep.Contains("/Cod/", StringComparison.Ordinal)).ToList();
        Assert.True(cod.Count >= 8, "quét rỗng luồng COD");
        Assert.Empty(cod.Where(x => Regex.IsMatch(x.Ma, @"GhnProviderCode|GhtkProviderCode|GhnCarrierProvider|Carriers\.Ghn")).Select(x => x.Tep));
    }

    /// <summary>`D-630` (i): 0 lớp hiện thực `ICodProviderClient` trong code sản phẩm — kiểm cả assembly đã nạp lẫn mã nguồn `modules/**`, `src/**`.</summary>
    [Fact]
    public void D630_0_lop_hien_thuc_ICodProviderClient_trong_modules_va_src()
    {
        var cong = typeof(ICodProviderClient);
        Assert.Contains(typeof(ShippingHubCodProviderTests).Assembly.GetTypes(), t => t is { IsInterface: false } && cong.IsAssignableFrom(t)); // phép dò nhận ra hiện thực thật (fake ở test/)
        Assert.DoesNotContain(ShippingHubModuleKienTrucTests.NamAssembly.SelectMany(a => a.GetTypes()), t => t is { IsInterface: false } && cong.IsAssignableFrom(t));

        var hienThuc = new Regex(@"\b(class|record|struct)\s+\w+[^{;]*:[^{;]*\bICodProviderClient\b", RegexOptions.CultureInvariant);
        Assert.Matches(hienThuc, "public sealed class X(int a) : ITransientDependency, ICodProviderClient {");
        var ma = MaNguon("modules").Concat(MaNguon("src")).ToList();
        Assert.True(ma.Count > 500, "quét rỗng");
        Assert.Empty(ma.Where(x => hienThuc.IsMatch(x.Ma)).Select(x => x.Tep));
        Assert.Empty(ma.Where(x => x.Ma.Contains("new CodProviderClientRegistration(", StringComparison.Ordinal)).Select(x => x.Tep));
    }
}
