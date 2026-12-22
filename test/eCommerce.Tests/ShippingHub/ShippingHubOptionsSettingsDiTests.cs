using System.Reflection;
using System.Text.Json;
using eCommerce.ShippingHub.Carriers;
using eCommerce.ShippingHub.Carriers.Ghn;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Modularity;
using Volo.Abp.Settings;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-001` lát `W20-2e` (phiên `N238`, vai `qa`) — 8 Setting (`SHP-001-arch` §3.7), <c>ShippingHubOptions</c> (bind cấu hình, <c>appsettings.json</c> thật của Host chỉ có khoá RỖNG — BR-015),
/// DI của module (factory resolve được <c>ghn</c>). Dùng <c>ServiceCollection</c> + <c>ConfigurationBuilder</c> thật.
/// 📌 Gói <c>Microsoft.Extensions.Http</c> KHÔNG có trong project test ⇒ <c>AddHttpClient&lt;GhnCarrierProvider&gt;</c> của Host KHÔNG chạy được ở đây (không khởi động Host); phần đó chỉ khoá bằng quét nguồn Host.
/// </summary>
public class ShippingHubOptionsSettingsDiTests
{
    private static string GocRepo()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null)
        {
            if (File.Exists(Path.Combine(d.FullName, "eCommerce.slnx")))
                return d.FullName;
            d = d.Parent;
        }

        throw new DirectoryNotFoundException("KHÔNG TÌM THẤY `eCommerce.slnx` ⇒ phép kiểm VÔ NGHĨA.");
    }

    // ═════════════════════════ 8 Setting (§3.7) ═════════════════════════

    private static Dictionary<string, SettingDefinition> DinhNghia()
    {
        var kho = new Dictionary<string, SettingDefinition>();
        new ShippingHubSettingDefinitionProvider().Define(new SettingDefinitionContext(kho));
        return kho;
    }

    [Theory]
    [InlineData("ShippingHub.SubmitRetryPeriodSeconds", "300")]
    [InlineData("ShippingHub.MaxSubmitAttempts", "5")]
    [InlineData("ShippingHub.StuckSubmittingMinutes", "15")]
    [InlineData("ShippingHub.RateSyncPeriodSeconds", "86400")]
    [InlineData("ShippingHub.CallTimeoutSeconds", "10")]
    [InlineData("ShippingHub.MaxRetries", "3")]
    [InlineData("ShippingHub.LockWaitSeconds", "10")]
    [InlineData("ShippingHub.FeeEstimateCacheTtlSeconds", "300")]
    // SHP-003 (W28-2a, shp-003 §6.3): 5 Setting theo tenant mặc định TRỐNG/tắt (fail-closed — D-114 P1/P12, D-597), 2 ngưỡng vận hành (D-604/D-605)
    [InlineData("ShippingHub.Cod.ApprovalThresholdAmount", "")]
    [InlineData("ShippingHub.Cod.MaxAdjustmentsPerShipmentPerDay", "")]
    [InlineData("ShippingHub.Cod.RequireDistinctApprover", "false")]
    [InlineData("ShippingHub.Cod.OtpTtlSeconds", "")]
    [InlineData("ShippingHub.Cod.OtpMaxAttempts", "")]
    [InlineData("ShippingHub.Cod.StaleRequestMinutes", "15")]
    [InlineData("ShippingHub.Cod.ReconcilePeriodSeconds", "900")]
    public void S37_Setting_dung_ten_va_mac_dinh_dung_arch(string ten, string macDinh)
    {
        var s = DinhNghia();

        Assert.True(s.ContainsKey(ten), $"thiếu setting {ten}");
        Assert.Equal(macDinh, s[ten].DefaultValue);
    }

    [Fact]
    public void S37_Setting_dung_25_khoa_khong_trung_khong_co_ShipmentCreateLockTtlSeconds_pham_vi_khong_gom_user()
    {
        var s = DinhNghia();

        Assert.Equal(25, s.Count); // 8 của SHP-001 + 8 ngưỡng SHP-002 + WebhookIpAllowlist.ghn/.ghtk (W21-2a) + 7 Cod.* của SHP-003 (W28-2a)
        Assert.DoesNotContain(s.Keys, k => k.Contains("ShipmentCreateLockTtlSeconds", StringComparison.Ordinal));
        Assert.All(s.Keys, k => Assert.StartsWith("ShippingHub.", k, StringComparison.Ordinal));
        foreach (var d in s.Values)
        {
            Assert.DoesNotContain(UserSettingValueProvider.ProviderName, d.Providers);
            Assert.Contains(TenantSettingValueProvider.ProviderName, d.Providers);
        }
    }

    [Fact]
    public void S37_Ten_setting_la_hang_so_khong_trung_va_trung_dung_25_khoa_da_khai()
    {
        var hang = typeof(ShippingHubSettingNames).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string)).Select(f => (string)f.GetRawConstantValue()!).ToList();

        Assert.Equal(25, hang.Count);
        Assert.Equal(hang.Count, hang.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(hang.OrderBy(x => x, StringComparer.Ordinal), DinhNghia().Keys.OrderBy(x => x, StringComparer.Ordinal));
        Assert.DoesNotContain(hang, h => h.Contains("ShipmentCreateLockTtl", StringComparison.Ordinal));
    }

    // ═════════════════════════ Options — bind cấu hình ═════════════════════════

    /// <summary>Làm phẳng JSON thành khoá <c>A:B:C</c> (project test không có gói Configuration.Json ⇒ dùng <c>AddInMemoryCollection</c>).</summary>
    private static Dictionary<string, string?> Phang(string json)
    {
        var kq = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });

        void Di(JsonElement e, string tien)
        {
            switch (e.ValueKind)
            {
                case JsonValueKind.Object:
                    foreach (var p in e.EnumerateObject())
                        Di(p.Value, tien.Length == 0 ? p.Name : tien + ":" + p.Name);
                    break;
                case JsonValueKind.Array:
                    var i = 0;
                    foreach (var x in e.EnumerateArray())
                        Di(x, tien + ":" + i++);
                    break;
                case JsonValueKind.Null:
                    kq[tien] = null;
                    break;
                default:
                    kq[tien] = e.ValueKind == JsonValueKind.String ? e.GetString() : e.GetRawText();
                    break;
            }
        }

        Di(doc.RootElement, string.Empty);
        return kq;
    }

    private static ShippingHubOptions Bind(string json)
    {
        var cfg = new ConfigurationBuilder().AddInMemoryCollection(Phang(json)).Build();
        var sc = new ServiceCollection();
        sc.Configure<ShippingHubOptions>(cfg.GetSection("ShippingHub"));
        using var sp = sc.BuildServiceProvider();
        return sp.GetRequiredService<IOptionsMonitor<ShippingHubOptions>>().CurrentValue;
    }

    private const string JsonDay = """
        { "ShippingHub": { "Providers": { "ghn": {
            "Enabled": true, "BaseUrl": "https://ghn.test.invalid", "ApiToken": "tok-x", "ShopId": "77", "AddressModel": "Both",
            "FromAddress": { "Name": "Kho", "Phone": "0900000001", "AddressLine": "Kho 1", "SchemaVersion": 3, "ProvinceCode": "P", "DistrictCode": "D", "WardCode": "W" },
            "DefaultServiceId": "2", "EnableLiveCalls": true, "FeePath": "/fee", "CreatePath": "/create", "CancelPath": "/cancel" } } } }
        """;

    [Fact]
    public void BR015_Options_bind_tu_JSON_in_memory_du_truong()
    {
        var o = Bind(JsonDay).GetProvider("ghn")!;

        Assert.True(o.Enabled);
        Assert.True(o.EnableLiveCalls);
        Assert.Equal("https://ghn.test.invalid", o.BaseUrl);
        Assert.Equal("tok-x", o.ApiToken);
        Assert.Equal("77", o.ShopId);
        Assert.Equal(CarrierAddressModel.Both, o.AddressModel);
        Assert.Equal(3, o.FromAddress.SchemaVersion);
        Assert.Equal("Kho", o.FromAddress.Name);
        Assert.Equal("/fee", o.FeePath);
        Assert.Equal("/create", o.CreatePath);
        Assert.Equal("/cancel", o.CancelPath);
    }

    [Theory]
    [InlineData("ghn")]
    [InlineData("GHN")]
    [InlineData("Ghn")]
    public void Options_Providers_giu_so_sanh_khong_phan_biet_hoa_thuong_SAU_bind__ca_Dictionary_va_GetProvider(string ma)
    {
        var o = Bind(JsonDay);

        // ĐO THẬT (nghi vấn của BE: binder có thể thay comparer). Kết quả ghi ở testplan W20-2e.
        Assert.NotNull(o.GetProvider(ma));
        Assert.True(o.Providers.ContainsKey(ma));
        Assert.Same(o.GetProvider("ghn"), o.GetProvider(ma));
    }

    [Fact]
    public void Options_chua_khai_hang_GetProvider_null_va_ma_null_khong_NEM()
    {
        var o = new ShippingHubOptions();
        Assert.Null(o.GetProvider("ghn"));
        Assert.Null(o.GetProvider(null!));
        Assert.NotNull(o.Providers);
    }

    // ═════════════════════════ appsettings.json thật của Host (BR-015) ═════════════════════════

    private static string DocAppsettings(string ten)
        => File.ReadAllText(Path.Combine(GocRepo(), "src", "eCommerce.HttpApi.Host", ten));

    [Fact]
    public void BR015_appsettings_Host_muc_ShippingHub_ghn_toan_khoa_rong_Enabled_false_EnableLiveCalls_false()
    {
        var json = DocAppsettings("appsettings.json");
        var ghn = Bind(json).GetProvider("ghn");

        Assert.NotNull(ghn); // điểm đo có tồn tại: mục ghn có trong tệp thật
        Assert.False(ghn.Enabled);
        Assert.False(ghn.EnableLiveCalls);
        Assert.Equal(string.Empty, ghn.BaseUrl);
        Assert.Equal(string.Empty, ghn.ApiToken);
        Assert.Equal(string.Empty, ghn.ShopId);
        Assert.Equal(string.Empty, ghn.DefaultServiceId);
        Assert.Equal(string.Empty, ghn.FeePath);
        Assert.Equal(string.Empty, ghn.CreatePath);
        Assert.Equal(string.Empty, ghn.CancelPath);
        Assert.Equal(string.Empty, ghn.FromAddress.Name);
        Assert.Equal(string.Empty, ghn.FromAddress.Phone);
        Assert.Equal(string.Empty, ghn.FromAddress.AddressLine);
        Assert.Null(ghn.FromAddress.SchemaVersion);
        Assert.Equal(CarrierAddressModel.TwoLevel, ghn.AddressModel);
        Assert.False(ghn.AllowSimulation); // TC-93 (D-532 #4): appsettings.json KHÔNG bật mô phỏng
    }

    [Fact]
    public void TC93_BR011_D532_4_appsettings_json_khong_bat_AllowSimulation__chi_appsettings_Development_json_bat_true_va_khong_bat_EnableLiveCalls()
    {
        var chung = Phang(DocAppsettings("appsettings.json")).Where(kv => kv.Key.EndsWith(":AllowSimulation", StringComparison.OrdinalIgnoreCase)).ToList();
        Assert.DoesNotContain(chung, kv => string.Equals(kv.Value, "true", StringComparison.OrdinalIgnoreCase)); // appsettings.json: không có khoá nào bật

        var dev = Bind(DocAppsettings("appsettings.Development.json")).GetProvider("ghn");
        Assert.NotNull(dev); // điểm đo có tồn tại: mục ghn có trong tệp Development thật
        Assert.True(dev.AllowSimulation);
        Assert.False(dev.EnableLiveCalls); // Development mô phỏng = EnableLiveCalls false + AllowSimulation true
    }

    [Theory]
    [InlineData("appsettings.json")]
    [InlineData("appsettings.Development.json")]
    public void BR015_appsettings_moi_gia_tri_chuoi_duoi_ShippingHub_la_rong_hoac_ten_enum__khong_URL_khong_token(string tep)
    {
        var phang = Phang(DocAppsettings(tep)).Where(kv => kv.Key.StartsWith("ShippingHub:", StringComparison.OrdinalIgnoreCase)).ToList();

        if (tep == "appsettings.json")
            Assert.True(phang.Count >= 10, "quét rỗng: mục ShippingHub của appsettings.json phải có ≥ 10 khoá");

        foreach (var (khoa, giaTri) in phang)
        {
            var hopLe = string.IsNullOrEmpty(giaTri) || giaTri is "false" or "true" or "TwoLevel" or "ThreeLevel" or "Both";
            Assert.True(hopLe, $"{tep}: `{khoa}` = `{giaTri}` — appsettings chỉ được có khoá RỖNG/cờ/tên enum (BR-015); token/URL thật từ secret ngoài.");
        }
    }

    [Fact]
    public void BR015_Host_bind_section_ShippingHub_va_dang_ky_typed_client_ghn__quet_nguon()
    {
        var host = File.ReadAllText(Path.Combine(GocRepo(), "src", "eCommerce.HttpApi.Host", "eCommerceHttpApiHostModule.cs"));

        Assert.Contains("Configure<ShippingHub.ShippingHubOptions>(configuration.GetSection(\"ShippingHub\"))", host, StringComparison.Ordinal);
        Assert.Contains("AddHttpClient<ShippingHub.Carriers.Ghn.GhnCarrierProvider>(ShippingHub.Carriers.Ghn.GhnCarrierProvider.HttpClientName)", host, StringComparison.Ordinal);
        Assert.Equal("ghn", GhnCarrierProvider.HttpClientName);
    }

    // ═════════════════════════ DI của module ═════════════════════════

    private sealed class HttpGia : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => throw new InvalidOperationException("DI test: KHÔNG được gọi mạng.");
    }

    private static ServiceCollection DungDiModule()
    {
        var sc = new ServiceCollection();
        new ShippingHubApplicationModule().ConfigureServices(new ServiceConfigurationContext(sc));

        // Phần Host cấp (không khởi động Host): options, HttpClient, ISettingProvider, logging.
        sc.AddLogging();
        sc.Configure<ShippingHubOptions>(o => o.Providers["ghn"] = new ShippingHubProviderOptions { AllowSimulation = true });
        sc.AddSingleton(new HttpClient(new HttpGia()));
        sc.AddSingleton<ISettingProvider>(new ShpFakeSettings());
        return sc;
    }

    [Fact]
    public void DI_module_dang_ky_dung_Registration_ghn_Factory_scoped_GhnCarrierProvider_transient_TimeProvider()
    {
        var sc = DungDiModule();

        Assert.Single(sc, d => d.ServiceType == typeof(ShippingCarrierProviderRegistration));
        var dk = (ShippingCarrierProviderRegistration)sc.Single(d => d.ServiceType == typeof(ShippingCarrierProviderRegistration)).ImplementationInstance!;
        Assert.Equal("ghn", dk.ProviderCode);
        Assert.Equal(typeof(GhnCarrierProvider), dk.ProviderType);
        Assert.Equal(ServiceLifetime.Scoped, sc.Single(d => d.ServiceType == typeof(IShippingCarrierProviderFactory)).Lifetime);
        Assert.Equal(ServiceLifetime.Transient, sc.Single(d => d.ServiceType == typeof(GhnCarrierProvider)).Lifetime);
        Assert.Contains(sc, d => d.ServiceType == typeof(TimeProvider));
    }

    [Fact]
    public void DI_factory_resolve_duoc_ghn_trong_scope_khong_InvalidOperationException__va_khong_cai_lookup()
    {
        using var sp = DungDiModule().BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = false });
        using var scope = sp.CreateScope();

        var f = scope.ServiceProvider.GetRequiredService<IShippingCarrierProviderFactory>();
        var p = f.Get("GHN");

        Assert.IsType<GhnCarrierProvider>(p);
        Assert.Equal("ghn", p.ProviderCode);
        Assert.True(f.IsSupported("ghn"));
        Assert.Null(f.TryGetLookup("ghn"));
        Assert.Equal("eCommerce:Shipping:0101", Assert.Throws<BusinessException>(() => f.Get("ghtk")).Code);
    }

    [Fact]
    public async Task DI_provider_resolve_tu_DI_o_che_do_mo_phong_chay_duoc_khong_goi_mang()
    {
        using var sp = DungDiModule().BuildServiceProvider();
        using var scope = sp.CreateScope();

        var r = await scope.ServiceProvider.GetRequiredService<IShippingCarrierProviderFactory>().Get("ghn")
            .CreateShipmentAsync(CarrierRecordsTests.Req("order-di"));

        Assert.True(r.Success);
        Assert.Equal("poc-order-di", r.ProviderTrackingCode);
    }

    [Fact]
    public void DI_GhnCarrierProvider_can_HttpClient_do_Host_cap__thieu_thi_resolve_NEM__Host_de_AddTransient_khong_do_duoc_o_muc_DI_that()
    {
        // Không đo được bằng DI thật (thiếu gói Microsoft.Extensions.Http trong project test, không khởi động Host). Khoá phần đo được:
        // module đăng ký GhnCarrierProvider qua AddTransient<T>() (ctor cần HttpClient) — Host phải cấp HttpClient/typed client, nếu không resolve ném.
        var sc = new ServiceCollection();
        new ShippingHubApplicationModule().ConfigureServices(new ServiceConfigurationContext(sc));
        sc.AddLogging();
        sc.Configure<ShippingHubOptions>(_ => { });
        sc.AddSingleton<ISettingProvider>(new ShpFakeSettings());
        using var sp = sc.BuildServiceProvider();

        Assert.Throws<InvalidOperationException>(() => sp.GetRequiredService<GhnCarrierProvider>());
    }
}
