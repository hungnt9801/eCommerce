using System.Net;
using System.Text;
using System.Text.Json;
using eCommerce.ShippingHub.Carriers;
using eCommerce.ShippingHub.Carriers.Ghn;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp.Settings;

namespace eCommerce.ShippingHub.Tests;

// ═════════════════════════ hạ tầng giả (0 mạng thật, 0 URL thật) ═════════════════════════

/// <summary>Handler giả: đếm lời gọi, ghi lại request (URI/header/body), trả theo kịch bản. KHÔNG có socket.</summary>
internal sealed class ShpFakeHandler : HttpMessageHandler
{
    private readonly Func<int, HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _responder;

    public ShpFakeHandler(Func<int, HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder) => _responder = responder;

    public static ShpFakeHandler Tra(HttpStatusCode status, string body) => new((_, _, _) => Task.FromResult(Phan(status, body)));

    public static HttpResponseMessage Phan(HttpStatusCode status, string body)
        => new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    public int Calls { get; private set; }
    public List<Uri> Uris { get; } = new();
    public List<string> Bodies { get; } = new();
    public List<Dictionary<string, string>> Headers { get; } = new();

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Calls++;
        Uris.Add(request.RequestUri!);
        Bodies.Add(request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken));
        Headers.Add(request.Headers.ToDictionary(h => h.Key, h => string.Join(",", h.Value), StringComparer.OrdinalIgnoreCase));
        return await _responder(Calls, request, cancellationToken);
    }
}

/// <summary>TimeProvider giả: mọi <c>Task.Delay(…, time)</c> hoàn tất NGAY và ghi lại thời lượng yêu cầu (đo backoff 1s→5s→25s mà không chờ thật).</summary>
internal sealed class ShpInstantTimeProvider : TimeProvider
{
    public List<TimeSpan> Delays { get; } = new();

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        Delays.Add(dueTime);
        _ = Task.Run(() => callback(state));
        return new NoopTimer();
    }

    private sealed class NoopTimer : ITimer
    {
        public bool Change(TimeSpan dueTime, TimeSpan period) => true;
        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}

internal sealed class ShpFakeSettings : ISettingProvider
{
    public Dictionary<string, string?> GiaTri { get; } = new(StringComparer.Ordinal);
    public Task<string?> GetOrNullAsync(string name) => Task.FromResult(GiaTri.GetValueOrDefault(name));
    public Task<List<SettingValue>> GetAllAsync(string[] names) => Task.FromResult(names.Where(GiaTri.ContainsKey).Select(n => new SettingValue(n, GiaTri[n])).ToList());
    public Task<List<SettingValue>> GetAllAsync() => Task.FromResult(GiaTri.Select(kv => new SettingValue(kv.Key, kv.Value)).ToList());
    public Task<List<SettingValue>> GetAllAsync(string providerName, string providerKey) => GetAllAsync();
}

internal sealed class ShpFakeOptionsMonitor : IOptionsMonitor<ShippingHubOptions>
{
    public ShpFakeOptionsMonitor(ShippingHubOptions v) => CurrentValue = v;
    public ShippingHubOptions CurrentValue { get; set; }
    public ShippingHubOptions Get(string? name) => CurrentValue;
    public IDisposable? OnChange(Action<ShippingHubOptions, string?> listener) => null;
}

/// <summary>Logger giả: gom MỌI thông điệp đã định dạng + từng cặp state để kiểm "log không chứa payload/PII/token".</summary>
internal sealed class ShpCapturingLogger<T> : ILogger<T>
{
    public List<string> Lines { get; } = new();

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        var sb = new StringBuilder(formatter(state, exception));
        if (state is IEnumerable<KeyValuePair<string, object?>> kvs)
        {
            foreach (var kv in kvs)
                sb.Append('|').Append(kv.Key).Append('=').Append(kv.Value);
        }

        if (exception is not null)
            sb.Append('|').Append(exception);
        Lines.Add(sb.ToString());
    }
}

/// <summary>
/// `SHP-001` lát `W20-2e` (phiên `N238`, vai `qa`) — <c>GhnCarrierProvider</c>: (1) MÔ PHỎNG mặc định (A3, `EnableLiveCalls=false`), (2) ĐƯỜNG THẬT với
/// <c>HttpMessageHandler</c> giả + fixture JSON TỰ VIẾT (KHÔNG phải mẫu phản hồi thật của GHN — R3-2), BaseUrl dạng <c>https://ghn.test.invalid</c>.
/// Mã BR/D-xx trong tên test: BR-011/BR-015 (0 URL/mạng thật), BR-012 (che), BR-013 (retry có trần), D-109(1) (≤ 50 ký tự), D-129 (kết quả mềm), D-512/D-518.
/// </summary>
public class GhnCarrierProviderTests
{
    internal const string Token = "tok-SECRET-abc123";
    internal const string Phone = "0912345678";

    internal static ShippingHubProviderOptions Live(Action<ShippingHubProviderOptions>? sua = null)
    {
        var o = new ShippingHubProviderOptions
        {
            Enabled = true,
            EnableLiveCalls = true,
            BaseUrl = "https://ghn.test.invalid",
            ApiToken = Token,
            ShopId = "shop-77",
            FeePath = "/fee",
            CreatePath = "/create",
            CancelPath = "/cancel",
            DefaultServiceId = "2",
            FromAddress = new ShippingHubFromAddressOptions { Name = "Kho", Phone = "0900000001", AddressLine = "Kho 1", SchemaVersion = 1, ProvinceCode = "P1", DistrictCode = "D1", WardCode = "W1" },
        };
        sua?.Invoke(o);
        return o;
    }

    private sealed class Moi
    {
        public ShpFakeHandler Handler { get; }
        public ShpFakeSettings Settings { get; } = new();
        public ShpInstantTimeProvider Time { get; } = new();
        public ShpCapturingLogger<GhnCarrierProvider> Log { get; } = new();
        public GhnCarrierProvider Provider { get; }

        public Moi(ShpFakeHandler handler, ShippingHubProviderOptions? ghn, int? maxRetries = null)
        {
            Handler = handler;
            if (maxRetries is { } m)
                Settings.GiaTri[ShippingHubSettingNames.MaxRetries] = m.ToString();
            var opt = new ShippingHubOptions();
            if (ghn is not null)
                opt.Providers["ghn"] = ghn;
            Provider = new GhnCarrierProvider(new ShpFakeOptionsMonitor(opt), new HttpClient(handler), Settings, Log, Time);
        }
    }

    private static Moi MoiLive(ShpFakeHandler h, int? maxRetries = 3, Action<ShippingHubProviderOptions>? sua = null) => new(h, Live(sua), maxRetries);

    private static CarrierCreateShipmentRequest Tao(string code = "order-1")
        => CarrierRecordsTests.Req(code, 500, 250000);

    private static CarrierFeeRequest PhiReq() => new("P1", "D1", "W1", "P2", "D2", "W2", null, 500, 100000, "VND", "corr-1");

    private static CarrierCancelRequest HuyReq() => new("GHN123", "order-1", "khach huy", "corr-1");

    private const string Ok200 = """{"code":200,"message":"Success","data":{"order_code":"GHNTEST1","total_fee":35000,"expected_delivery_time":"2026-12-20T10:00:00Z"}}""";

    // ═════════════════════════ MÔ PHỎNG (A3) ═════════════════════════

    [Fact]
    public async Task A3_Mo_phong_khi_AllowSimulation_true__tracking_poc_ClientOrderCode_phi_0_VND_0_loi_goi_HTTP_khong_can_credential()
    {
        // Options CHỈ có AllowSimulation = true (D-532 #4: cấu hình fixture — mô phỏng phải bật rõ) — mọi khoá rỗng khác (như appsettings.Development.json).
        var m = new Moi(ShpFakeHandler.Tra(HttpStatusCode.OK, "{}"), new ShippingHubProviderOptions { AllowSimulation = true });

        var r = await m.Provider.CreateShipmentAsync(Tao("order-abc"));

        Assert.True(r.Success);
        Assert.False(r.AlreadyExisted);
        Assert.Equal("poc-order-abc", r.ProviderTrackingCode);
        Assert.Equal(GhnCarrierProvider.SimulatedTrackingPrefix + "order-abc", r.ProviderTrackingCode);
        Assert.Equal(0m, r.ActualShippingFee);
        Assert.Equal("VND", r.CurrencyCode);
        Assert.Null(r.FailureCode);
        Assert.Equal(CarrierFailureKind.None, r.FailureKind);
        Assert.Equal(0, m.Handler.Calls);
    }

    [Fact]
    public async Task A3_Mo_phong_tat_dinh__hai_lan_goi_giong_nhau_va_log_co_co_mo_phong()
    {
        var m = new Moi(ShpFakeHandler.Tra(HttpStatusCode.OK, "{}"), new ShippingHubProviderOptions { AllowSimulation = true });

        var a = await m.Provider.CreateShipmentAsync(Tao());
        var b = await m.Provider.CreateShipmentAsync(Tao());

        Assert.Equal(a, b);
        Assert.Equal(0, m.Handler.Calls);
        Assert.Contains(m.Log.Lines, l => l.Contains("MÔ PHỎNG", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A3_Mo_phong_uoc_phi_va_huy__thanh_cong_0_loi_goi_HTTP()
    {
        var m = new Moi(ShpFakeHandler.Tra(HttpStatusCode.OK, "{}"), new ShippingHubProviderOptions { AllowSimulation = true });

        var fee = await m.Provider.GetFeeAsync(PhiReq());
        var huy = await m.Provider.CancelShipmentAsync(HuyReq());

        Assert.True(fee.Success);
        Assert.Equal(0m, fee.Fee);
        Assert.Equal("VND", fee.CurrencyCode);
        Assert.True(huy.Success);
        Assert.Equal(0, m.Handler.Calls);
    }

    [Fact]
    public void A3_EnableLiveCalls_mac_dinh_cua_kieu_options_la_false_va_Enabled_false()
    {
        var o = new ShippingHubProviderOptions();
        Assert.False(o.EnableLiveCalls);
        Assert.False(o.Enabled);
        Assert.Equal(string.Empty, o.BaseUrl);
        Assert.Equal(string.Empty, o.ApiToken);
        Assert.Null(o.FromAddress.SchemaVersion);
        Assert.Equal(CarrierAddressModel.TwoLevel, o.AddressModel);
        Assert.False(o.AllowSimulation); // TC-92 (c) — D-532 #4: mô phỏng mặc định TẮT
    }

    // ═════════════ TC-92 (D-532 #4, BR-011): mô phỏng CHỈ khi EnableLiveCalls=false VÀ AllowSimulation=true ═════════════

    [Fact]
    public async Task TC92a_BR011_Mo_phong_mac_dinh_TAT__ca_3_thao_tac_Configuration_0101_chi_ten_khoa_EnableLiveCalls_AllowSimulation__0_loi_goi_HTTP()
    {
        var m = new Moi(ShpFakeHandler.Tra(HttpStatusCode.OK, "{}"), new ShippingHubProviderOptions()); // EnableLiveCalls=false, AllowSimulation mặc định

        var create = await m.Provider.CreateShipmentAsync(Tao("order-abc"));
        var fee = await m.Provider.GetFeeAsync(PhiReq());
        var huy = await m.Provider.CancelShipmentAsync(HuyReq());

        Assert.False(create.Success);
        Assert.Equal(CarrierFailureKind.Configuration, create.FailureKind);
        Assert.Equal("eCommerce:Shipping:0101", create.FailureCode);
        Assert.Null(create.ProviderTrackingCode); // KHÔNG sinh "poc-…"
        Assert.Contains("EnableLiveCalls/AllowSimulation", create.FailureMessage, StringComparison.Ordinal);
        Assert.False(fee.Success);
        Assert.Equal(CarrierFailureKind.Configuration, fee.FailureKind);
        Assert.Equal("eCommerce:Shipping:0101", fee.FailureCode);
        Assert.False(huy.Success);
        Assert.Equal(CarrierFailureKind.Configuration, huy.FailureKind);
        Assert.Equal("eCommerce:Shipping:0101", huy.FailureCode);
        Assert.Contains("EnableLiveCalls/AllowSimulation", huy.FailureMessage, StringComparison.Ordinal);
        Assert.Equal(0, m.Handler.Calls);
    }

    [Fact]
    public async Task TC92b_BR011_AllowSimulation_true__phi_0_ma_poc_huy_Ok_nhu_cu__0_loi_goi_HTTP()
    {
        var m = new Moi(ShpFakeHandler.Tra(HttpStatusCode.OK, "{}"), new ShippingHubProviderOptions { AllowSimulation = true });

        var create = await m.Provider.CreateShipmentAsync(Tao("order-abc"));
        var fee = await m.Provider.GetFeeAsync(PhiReq());
        var huy = await m.Provider.CancelShipmentAsync(HuyReq());

        Assert.True(create.Success);
        Assert.Equal("poc-order-abc", create.ProviderTrackingCode);
        Assert.True(fee.Success);
        Assert.Equal(0m, fee.Fee);
        Assert.True(huy.Success);
        Assert.Equal(0, m.Handler.Calls);
    }

    [Fact]
    public async Task A3_Thieu_muc_ghn_trong_options_ket_qua_mem_Configuration_0101_khong_NEM__ca_3_thao_tac()
    {
        var m = new Moi(ShpFakeHandler.Tra(HttpStatusCode.OK, "{}"), ghn: null);

        var create = await m.Provider.CreateShipmentAsync(Tao());
        var fee = await m.Provider.GetFeeAsync(PhiReq());
        var huy = await m.Provider.CancelShipmentAsync(HuyReq());

        Assert.False(create.Success);
        Assert.Equal(CarrierFailureKind.Configuration, create.FailureKind);
        Assert.Equal("eCommerce:Shipping:0101", create.FailureCode);
        Assert.False(fee.Success);
        Assert.Equal(CarrierFailureKind.Configuration, fee.FailureKind);
        Assert.False(huy.Success);
        Assert.Equal(CarrierFailureKind.Configuration, huy.FailureKind);
        Assert.Equal("eCommerce:Shipping:0101", huy.FailureCode);
        Assert.Equal(0, m.Handler.Calls);
    }

    // ═════════════════════════ D-109 (1): ClientOrderCode ≤ 50 ═════════════════════════

    [Theory]
    [InlineData("thieuCauHinh")]
    [InlineData("moPhong")]
    [InlineData("macDinh")]
    [InlineData("live")]
    public async Task D109_1_ClientOrderCode_51_ky_tu_NEM_truoc_moi_nhanh__khong_cat_khong_bam_khong_goi_hang(string che)
    {
        var h = ShpFakeHandler.Tra(HttpStatusCode.OK, Ok200);
        var m = che switch
        {
            "thieuCauHinh" => new Moi(h, null),
            "moPhong" => new Moi(h, new ShippingHubProviderOptions { AllowSimulation = true }),
            "macDinh" => new Moi(h, new ShippingHubProviderOptions()),
            _ => MoiLive(h),
        };

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => m.Provider.CreateShipmentAsync(Tao(new string('a', 51))));

        Assert.Contains("50", ex.Message, StringComparison.Ordinal);
        Assert.Equal(0, h.Calls);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(49)]
    [InlineData(50)]
    public async Task D109_1_ClientOrderCode_toi_da_50_ky_tu_ok_va_giu_nguyen_khong_cat(int dai)
    {
        var m = new Moi(ShpFakeHandler.Tra(HttpStatusCode.OK, "{}"), new ShippingHubProviderOptions { AllowSimulation = true });
        var code = new string('x', dai);

        var r = await m.Provider.CreateShipmentAsync(Tao(code));

        Assert.True(r.Success);
        Assert.Equal("poc-" + code, r.ProviderTrackingCode);
    }

    [Fact]
    public async Task D109_1_ClientOrderCode_toi_64_ky_tu_cua_request_van_bi_adapter_GHN_tu_choi_o_51()
    {
        var m = new Moi(ShpFakeHandler.Tra(HttpStatusCode.OK, "{}"), new ShippingHubProviderOptions { AllowSimulation = true });
        // 64 hợp lệ ở request (độ dài cột) nhưng vượt giới hạn RIÊNG của GHN ⇒ adapter NÉM.
        await Assert.ThrowsAsync<ArgumentException>(() => m.Provider.CreateShipmentAsync(Tao(new string('b', 64))));
    }

    // ═════════════════════════ Đường thật — cấu hình thiếu ⇒ kết quả mềm (D-129) ═════════════════════════

    [Theory]
    [InlineData(nameof(ShippingHubProviderOptions.BaseUrl), "")]
    [InlineData(nameof(ShippingHubProviderOptions.BaseUrl), "khong-phai-url")]
    [InlineData(nameof(ShippingHubProviderOptions.ApiToken), "")]
    [InlineData(nameof(ShippingHubProviderOptions.ShopId), " ")]
    [InlineData(nameof(ShippingHubProviderOptions.CreatePath), "")]
    [InlineData("FromAddress.SchemaVersion", "")]
    [InlineData("FromAddress", "")]
    public async Task BR015_Create_thieu_tung_khoa_cau_hinh_Configuration_0101_ket_qua_mem_khong_NEM_0_loi_goi(string khoa, string giaTri)
    {
        var h = ShpFakeHandler.Tra(HttpStatusCode.OK, Ok200);
        var m = MoiLive(h, sua: o =>
        {
            switch (khoa)
            {
                case nameof(o.BaseUrl): o.BaseUrl = giaTri; break;
                case nameof(o.ApiToken): o.ApiToken = giaTri; break;
                case nameof(o.ShopId): o.ShopId = giaTri; break;
                case nameof(o.CreatePath): o.CreatePath = giaTri; break;
                case "FromAddress.SchemaVersion": o.FromAddress.SchemaVersion = null; break;
                case "FromAddress": o.FromAddress.Name = ""; break;
            }
        });

        var r = await m.Provider.CreateShipmentAsync(Tao());

        Assert.False(r.Success);
        Assert.Equal(CarrierFailureKind.Configuration, r.FailureKind);
        Assert.Equal("eCommerce:Shipping:0101", r.FailureCode);
        Assert.Null(r.ProviderTrackingCode);
        Assert.Contains(khoa, r.FailureMessage!, StringComparison.Ordinal);   // nêu TÊN khoá thiếu
        Assert.DoesNotContain(Token, r.FailureMessage!, StringComparison.Ordinal);
        Assert.Equal(0, h.Calls);
    }

    [Fact]
    public async Task BR015_Create_SchemaVersion_0_hoac_am_cung_la_thieu()
    {
        foreach (var v in new int?[] { 0, -1 })
        {
            var m = MoiLive(ShpFakeHandler.Tra(HttpStatusCode.OK, Ok200), sua: o => o.FromAddress.SchemaVersion = v);
            var r = await m.Provider.CreateShipmentAsync(Tao());
            Assert.Equal(CarrierFailureKind.Configuration, r.FailureKind);
            Assert.Equal(0, m.Handler.Calls);
        }
    }

    [Theory]
    [InlineData(nameof(ShippingHubProviderOptions.BaseUrl))]
    [InlineData(nameof(ShippingHubProviderOptions.ApiToken))]
    [InlineData(nameof(ShippingHubProviderOptions.ShopId))]
    [InlineData(nameof(ShippingHubProviderOptions.FeePath))]
    [InlineData(nameof(ShippingHubProviderOptions.CancelPath))]
    public async Task BR015_Fee_va_Cancel_thieu_khoa_Configuration_0101_0_loi_goi(string khoa)
    {
        void Sua(ShippingHubProviderOptions o)
        {
            switch (khoa)
            {
                case nameof(o.BaseUrl): o.BaseUrl = ""; break;
                case nameof(o.ApiToken): o.ApiToken = ""; break;
                case nameof(o.ShopId): o.ShopId = ""; break;
                case nameof(o.FeePath): o.FeePath = ""; break;
                case nameof(o.CancelPath): o.CancelPath = ""; break;
            }
        }

        var h = ShpFakeHandler.Tra(HttpStatusCode.OK, Ok200);
        var m = MoiLive(h, maxRetries: 0, sua: Sua);

        var fee = await m.Provider.GetFeeAsync(PhiReq());
        var huy = await m.Provider.CancelShipmentAsync(HuyReq());

        // FeePath chỉ làm Fee thiếu; CancelPath chỉ làm Cancel thiếu; ba khoá còn lại làm cả hai thiếu.
        if (khoa != nameof(ShippingHubProviderOptions.CancelPath))
        {
            Assert.False(fee.Success);
            Assert.Equal(CarrierFailureKind.Configuration, fee.FailureKind);
            Assert.Equal("eCommerce:Shipping:0101", fee.FailureCode);
        }

        if (khoa != nameof(ShippingHubProviderOptions.FeePath))
        {
            Assert.False(huy.Success);
            Assert.Equal(CarrierFailureKind.Configuration, huy.FailureKind);
            Assert.Equal("eCommerce:Shipping:0101", huy.FailureCode);
        }

        Assert.Equal(khoa is nameof(ShippingHubProviderOptions.FeePath) or nameof(ShippingHubProviderOptions.CancelPath) ? 1 : 0, h.Calls);
    }

    // ═════════════════════════ Đường thật — thành công ═════════════════════════

    [Fact]
    public async Task Live_Create_200_du_ma_phi_Success_header_Token_ShopId_dung_URI_dung_token_khong_ro_o_noi_khac()
    {
        var m = MoiLive(ShpFakeHandler.Tra(HttpStatusCode.OK, Ok200));

        var r = await m.Provider.CreateShipmentAsync(Tao("order-9"));

        Assert.True(r.Success);
        Assert.False(r.AlreadyExisted);
        Assert.Equal("GHNTEST1", r.ProviderTrackingCode);
        Assert.Equal(35000m, r.ActualShippingFee);
        Assert.Equal("VND", r.CurrencyCode);
        Assert.Equal(new DateTime(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc), r.SlaDueAtUtc?.ToUniversalTime());
        Assert.Null(r.FailureCode);
        Assert.Equal(CarrierFailureKind.None, r.FailureKind);

        Assert.Equal(1, m.Handler.Calls);
        Assert.Equal("https://ghn.test.invalid/create", m.Handler.Uris[0].ToString());
        Assert.Equal(Token, m.Handler.Headers[0][GhnPayloadMapper.TokenHeader]);
        Assert.Equal("shop-77", m.Handler.Headers[0][GhnPayloadMapper.ShopIdHeader]);
        Assert.DoesNotContain(Token, m.Handler.Bodies[0], StringComparison.Ordinal);
        Assert.DoesNotContain(Token, m.Handler.Uris[0].ToString(), StringComparison.Ordinal);
        Assert.Contains("order-9", m.Handler.Bodies[0], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"code":200,"message":"ok","data":{"total_fee":35000}}""", null, 35000)]   // thiếu mã
    [InlineData("""{"code":200,"message":"ok","data":{"order_code":"G1"}}""", "G1", null)]    // thiếu phí
    [InlineData("""{"code":200,"message":"ok","data":{}}""", null, null)]                      // thiếu cả hai
    [InlineData("""{"code":200,"message":"ok"}""", null, null)]                                 // không có data
    public async Task D129_Live_Create_200_thieu_ma_hoac_phi_KHONG_bia_gia_tri__de_mapper_phan_loai(string body, string? maMong, int? phiMong)
    {
        var m = MoiLive(ShpFakeHandler.Tra(HttpStatusCode.OK, body));

        var r = await m.Provider.CreateShipmentAsync(Tao());

        Assert.True(r.Success);
        Assert.Equal(maMong, r.ProviderTrackingCode);
        Assert.Equal(phiMong is null ? (decimal?)null : phiMong.Value, r.ActualShippingFee);
        Assert.Equal(1, m.Handler.Calls);
    }

    [Fact]
    public async Task Live_Fee_200_co_phi_Ok__200_thieu_phi_Transient_0113_khong_co_phi_mot_nua()
    {
        var ok = MoiLive(ShpFakeHandler.Tra(HttpStatusCode.OK, """{"code":200,"data":{"total":22000}}"""));
        var f = await ok.Provider.GetFeeAsync(PhiReq());
        Assert.True(f.Success);
        Assert.Equal(22000m, f.Fee);
        Assert.Equal("VND", f.CurrencyCode);
        Assert.Equal("https://ghn.test.invalid/fee", ok.Handler.Uris[0].ToString());

        var thieu = MoiLive(ShpFakeHandler.Tra(HttpStatusCode.OK, """{"code":200,"data":{}}"""), maxRetries: 0);
        var g = await thieu.Provider.GetFeeAsync(PhiReq());
        Assert.False(g.Success);
        Assert.Null(g.Fee);
        Assert.Equal(CarrierFailureKind.Transient, g.FailureKind);
        Assert.Equal("eCommerce:Shipping:0113", g.FailureCode);
    }

    [Fact]
    public async Task Live_Cancel_200_Ok_body_chua_order_codes__400_Business_0103__401_Configuration_0101__503_Transient_0113()
    {
        var ok = MoiLive(ShpFakeHandler.Tra(HttpStatusCode.OK, """{"code":200,"data":{}}"""));
        var a = await ok.Provider.CancelShipmentAsync(HuyReq());
        Assert.True(a.Success);
        Assert.Equal("https://ghn.test.invalid/cancel", ok.Handler.Uris[0].ToString());
        Assert.Contains("GHN123", ok.Handler.Bodies[0], StringComparison.Ordinal);

        var b = await MoiLive(ShpFakeHandler.Tra(HttpStatusCode.BadRequest, """{"code":400,"message":"khong huy duoc"}""")).Provider.CancelShipmentAsync(HuyReq());
        Assert.False(b.Success);
        Assert.Equal(CarrierFailureKind.Business, b.FailureKind);
        Assert.Equal("eCommerce:Shipping:0103", b.FailureCode);

        var c = await MoiLive(ShpFakeHandler.Tra(HttpStatusCode.Unauthorized, "{}")).Provider.CancelShipmentAsync(HuyReq());
        Assert.Equal(CarrierFailureKind.Configuration, c.FailureKind);
        Assert.Equal("eCommerce:Shipping:0101", c.FailureCode);

        var d = await MoiLive(ShpFakeHandler.Tra(HttpStatusCode.ServiceUnavailable, "{}"), maxRetries: 0).Provider.CancelShipmentAsync(HuyReq());
        Assert.Equal(CarrierFailureKind.Transient, d.FailureKind);
        Assert.Equal("eCommerce:Shipping:0113", d.FailureCode);
    }

    // ═════════════════════════ Phân loại lỗi (D-512) ═════════════════════════

    [Theory]
    [InlineData(500)]
    [InlineData(502)]
    [InlineData(503)]
    [InlineData(504)]
    [InlineData(408)]
    [InlineData(429)]
    public async Task D512_5xx_408_429_Transient_0113_va_THU_LAI_dung_MaxRetries_voi_backoff_1_5_25(int http)
    {
        var h = ShpFakeHandler.Tra((HttpStatusCode)http, "{}");
        var m = MoiLive(h, maxRetries: 3);

        var r = await m.Provider.CreateShipmentAsync(Tao());

        Assert.False(r.Success);
        Assert.Equal(CarrierFailureKind.Transient, r.FailureKind);
        Assert.Equal("eCommerce:Shipping:0113", r.FailureCode);
        Assert.Null(r.ProviderTrackingCode);
        Assert.Equal(4, h.Calls);                                    // 1 lần đầu + MaxRetries(3)
        Assert.Equal(new[] { 1.0, 5.0, 25.0 }, m.Time.Delays.Select(d => d.TotalSeconds));
        Assert.Single(h.Bodies.Distinct());                          // thử lại cùng MỘT payload (cùng client_order_code)
    }

    [Theory]
    [InlineData(400)]
    [InlineData(404)]
    [InlineData(422)]
    public async Task D512_4xx_khac_Business_0103_KHONG_retry(int http)
    {
        var h = ShpFakeHandler.Tra((HttpStatusCode)http, """{"code":400,"message":"du lieu sai"}""");
        var m = MoiLive(h, maxRetries: 3);

        var r = await m.Provider.CreateShipmentAsync(Tao());

        Assert.False(r.Success);
        Assert.Equal(CarrierFailureKind.Business, r.FailureKind);
        Assert.Equal("eCommerce:Shipping:0103", r.FailureCode);
        Assert.Null(r.ProviderTrackingCode);
        Assert.Null(r.ActualShippingFee);
        Assert.Equal(1, h.Calls);
        Assert.Empty(m.Time.Delays);
    }

    [Theory]
    [InlineData(401)]
    [InlineData(403)]
    public async Task D512_401_403_Configuration_0101_KHONG_retry_message_khong_lo_token(int http)
    {
        var h = ShpFakeHandler.Tra((HttpStatusCode)http, $$"""{"message":"bad token {{Token}}"}""");
        var m = MoiLive(h, maxRetries: 3);

        var r = await m.Provider.CreateShipmentAsync(Tao());

        Assert.False(r.Success);
        Assert.Equal(CarrierFailureKind.Configuration, r.FailureKind);
        Assert.Equal("eCommerce:Shipping:0101", r.FailureCode);
        Assert.Null(r.ProviderTrackingCode);
        Assert.Equal(1, h.Calls);
        Assert.DoesNotContain(Token, r.FailureMessage!, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"code":400,"message":"sai"}""", CarrierFailureKind.Business, "eCommerce:Shipping:0103", 1)]
    [InlineData("""{"code":401,"message":"token"}""", CarrierFailureKind.Configuration, "eCommerce:Shipping:0101", 1)]
    [InlineData("""{"code":500,"message":"loi"}""", CarrierFailureKind.Transient, "eCommerce:Shipping:0113", 3)]
    public async Task D512_HTTP_200_nhung_code_trong_phong_bi_khac_200_phan_loai_theo_code(string body, CarrierFailureKind kind, string ma, int lanGoi)
    {
        var h = ShpFakeHandler.Tra(HttpStatusCode.OK, body);
        var m = MoiLive(h, maxRetries: 2);

        var r = await m.Provider.CreateShipmentAsync(Tao());

        Assert.False(r.Success);
        Assert.Equal(kind, r.FailureKind);
        Assert.Equal(ma, r.FailureCode);
        Assert.Equal(lanGoi, h.Calls);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("")]
    [InlineData("[1,2]")]
    [InlineData("{\"code\":200,")]
    public async Task D512_JSON_hong_hoac_rong_Transient_0113_va_thu_lai(string body)
    {
        var h = ShpFakeHandler.Tra(HttpStatusCode.OK, body);
        var m = MoiLive(h, maxRetries: 1);

        var r = await m.Provider.CreateShipmentAsync(Tao());

        Assert.False(r.Success);
        Assert.Equal(CarrierFailureKind.Transient, r.FailureKind);
        Assert.Equal("eCommerce:Shipping:0113", r.FailureCode);
        Assert.Equal(2, h.Calls);
    }

    [Fact]
    public async Task D512_HttpRequestException_Transient_0113_thu_lai_MaxRetries_roi_dung()
    {
        var h = new ShpFakeHandler((_, _, _) => throw new HttpRequestException("mat ket noi"));
        var m = MoiLive(h, maxRetries: 2);

        var r = await m.Provider.CreateShipmentAsync(Tao());

        Assert.Equal(CarrierFailureKind.Transient, r.FailureKind);
        Assert.Equal("eCommerce:Shipping:0113", r.FailureCode);
        Assert.Equal(3, h.Calls);
    }

    [Fact]
    public async Task D512_Timeout_theo_Setting_CallTimeoutSeconds_Transient_0113_khong_phai_loi_nguoi_goi()
    {
        var h = new ShpFakeHandler(async (_, _, ct) =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            return ShpFakeHandler.Phan(HttpStatusCode.OK, "{}");
        });
        var m = MoiLive(h, maxRetries: 0);
        m.Settings.GiaTri[ShippingHubSettingNames.CallTimeoutSeconds] = "1";

        var r = await m.Provider.CreateShipmentAsync(Tao());

        Assert.Equal(CarrierFailureKind.Transient, r.FailureKind);
        Assert.Equal("eCommerce:Shipping:0113", r.FailureCode);
        Assert.Equal(1, h.Calls);
    }

    [Fact]
    public async Task D512_Nguoi_goi_huy_CancellationToken_NEM_OperationCanceled_khong_bi_coi_la_loi_hang()
    {
        var h = new ShpFakeHandler(async (_, _, ct) =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            return ShpFakeHandler.Phan(HttpStatusCode.OK, "{}");
        });
        var m = MoiLive(h, maxRetries: 3);
        using var cts = new CancellationTokenSource();
        cts.CancelAfter(TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => m.Provider.CreateShipmentAsync(Tao(), cts.Token));
        Assert.Equal(1, h.Calls);
    }

    // ═════════════════════════ BR-013: retry có trần, chỉ Transient ═════════════════════════

    [Fact]
    public async Task BR013_Transient_roi_thanh_cong_o_lan_2_Success_1_lan_backoff()
    {
        var h = new ShpFakeHandler((n, _, _) => Task.FromResult(n == 1
            ? ShpFakeHandler.Phan(HttpStatusCode.ServiceUnavailable, "{}")
            : ShpFakeHandler.Phan(HttpStatusCode.OK, Ok200)));
        var m = MoiLive(h, maxRetries: 3);

        var r = await m.Provider.CreateShipmentAsync(Tao());

        Assert.True(r.Success);
        Assert.Equal("GHNTEST1", r.ProviderTrackingCode);
        Assert.Equal(2, h.Calls);
        Assert.Equal(new[] { 1.0 }, m.Time.Delays.Select(d => d.TotalSeconds));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    [InlineData(5, 6)]
    public async Task BR013_So_lan_goi_bang_1_cong_MaxRetries_tu_Setting__backoff_giu_25s_o_cac_lan_sau_cung(int maxRetries, int lanGoi)
    {
        var h = ShpFakeHandler.Tra(HttpStatusCode.BadGateway, "{}");
        var m = MoiLive(h, maxRetries: maxRetries);

        await m.Provider.CreateShipmentAsync(Tao());

        Assert.Equal(lanGoi, h.Calls);
        if (maxRetries == 5)
            Assert.Equal(new[] { 1.0, 5.0, 25.0, 25.0, 25.0 }, m.Time.Delays.Select(d => d.TotalSeconds));
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("-1")]
    [InlineData("")]
    public async Task BR013_Setting_MaxRetries_hong_thi_dung_mac_dinh_3_khong_bao_gio_retry_am(string raw)
    {
        var h = ShpFakeHandler.Tra(HttpStatusCode.BadGateway, "{}");
        var m = MoiLive(h, maxRetries: null);
        m.Settings.GiaTri[ShippingHubSettingNames.MaxRetries] = raw;

        await m.Provider.CreateShipmentAsync(Tao());

        Assert.Equal(1 + ShippingHubSettingNames.Defaults.MaxRetries, h.Calls);
    }

    [Fact]
    public async Task BR013_Fee_va_Cancel_cung_retry_Transient_dung_tran()
    {
        var hf = ShpFakeHandler.Tra(HttpStatusCode.ServiceUnavailable, "{}");
        var f = await MoiLive(hf, maxRetries: 2).Provider.GetFeeAsync(PhiReq());
        Assert.Equal(CarrierFailureKind.Transient, f.FailureKind);
        Assert.Equal(3, hf.Calls);

        var hc = ShpFakeHandler.Tra(HttpStatusCode.ServiceUnavailable, "{}");
        var c = await MoiLive(hc, maxRetries: 2).Provider.CancelShipmentAsync(HuyReq());
        Assert.Equal(CarrierFailureKind.Transient, c.FailureKind);
        Assert.Equal(3, hc.Calls);
    }

    // ═════════════════════════ D-518 + trùng mã (A1/S17) ═════════════════════════

    [Fact]
    public async Task S17_Hang_bao_trung_client_order_code_AlreadyExisted_true_Success_false_Business_khong_ma_van_don()
    {
        var h = ShpFakeHandler.Tra(HttpStatusCode.BadRequest, """{"code":400,"message":"client_order_code already exist"}""");
        var m = MoiLive(h, maxRetries: 3);

        var r = await m.Provider.CreateShipmentAsync(Tao());

        Assert.True(r.AlreadyExisted);
        Assert.False(r.Success);
        Assert.Equal(CarrierFailureKind.Business, r.FailureKind);
        Assert.Null(r.ProviderTrackingCode);       // D-518: lỗi KHÔNG kèm mã vận đơn
        Assert.Equal(1, h.Calls);
    }

    [Fact]
    public async Task S17_Loi_4xx_khong_nhac_client_order_code_thi_AlreadyExisted_false__5xx_khong_bao_gio_la_trung()
    {
        var a = await MoiLive(ShpFakeHandler.Tra(HttpStatusCode.BadRequest, """{"code":400,"message":"sai dia chi"}""")).Provider.CreateShipmentAsync(Tao());
        Assert.False(a.AlreadyExisted);

        var b = await MoiLive(ShpFakeHandler.Tra(HttpStatusCode.InternalServerError, """{"message":"client_order_code exist"}"""), maxRetries: 0).Provider.CreateShipmentAsync(Tao());
        Assert.False(b.AlreadyExisted);
        Assert.Equal(CarrierFailureKind.Transient, b.FailureKind);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task D518_Moi_ket_qua_that_bai_cua_Create_khong_mang_ma_van_don_phi_tien_te_SLA(HttpStatusCode http)
    {
        var m = MoiLive(ShpFakeHandler.Tra(http, """{"code":200,"data":{"order_code":"LEAK","total_fee":9}}"""), maxRetries: 0);

        var r = await m.Provider.CreateShipmentAsync(Tao());

        Assert.False(r.Success);
        Assert.Null(r.ProviderTrackingCode);
        Assert.Null(r.ActualShippingFee);
        Assert.Null(r.CurrencyCode);
        Assert.Null(r.SlaDueAtUtc);
        Assert.NotNull(r.FailureCode);
        Assert.NotEqual(CarrierFailureKind.None, r.FailureKind);
    }

    // ═════════════════════════ BR-012: che message + log không lộ ═════════════════════════

    [Fact]
    public async Task BR012_Business_FailureMessage_di_qua_ham_che__token_va_so_dien_thoai_bi_che()
    {
        var body = $$"""{"code":400,"message":"phone {{Phone}} token {{Token}} khong hop le"}""";
        var m = MoiLive(ShpFakeHandler.Tra(HttpStatusCode.BadRequest, body));

        var r = await m.Provider.CreateShipmentAsync(Tao());

        Assert.Equal(CarrierFailureKind.Business, r.FailureKind);
        Assert.DoesNotContain(Token, r.FailureMessage!, StringComparison.Ordinal);
        Assert.DoesNotContain(Phone, r.FailureMessage!, StringComparison.Ordinal);
        Assert.Contains("***5678", r.FailureMessage!, StringComparison.Ordinal);
        Assert.True(r.FailureMessage!.Length <= CarrierFailureMessageMasker.MaxLength);
    }

    [Fact]
    public async Task BR012_Message_qua_dai_bi_cat_toi_da_2000()
    {
        var dai = new string('x', 5000);
        var m = MoiLive(ShpFakeHandler.Tra(HttpStatusCode.BadRequest, $$"""{"code":400,"message":"{{dai}}"}"""));

        var r = await m.Provider.CreateShipmentAsync(Tao());

        Assert.Equal(CarrierFailureMessageMasker.MaxLength, r.FailureMessage!.Length);
    }

    [Fact]
    public async Task BR012_Log_khong_chua_token_SDT_ten_dia_chi_hay_payload_ke_ca_khi_that_bai_va_mo_phong()
    {
        var req = new CarrierCreateShipmentRequest("order-1", CarrierRecordsTests.Dia("Nguyen Van Bi Mat", Phone, "So 9 Duong Rieng Tu"), CarrierRecordsTests.Dia("Kho", "0900000001", "Kho 1"),
            500, 250000, "VND", null, "ghi chu rieng", new[] { new CarrierShipmentItem("SKU-RIENG", 1m, 10) }, "corr-1");
        var m = MoiLive(ShpFakeHandler.Tra(HttpStatusCode.BadRequest, $$"""{"code":400,"message":"loi {{Phone}} {{Token}}"}"""), maxRetries: 1);
        await m.Provider.CreateShipmentAsync(req);
        await m.Provider.GetFeeAsync(PhiReq());
        await m.Provider.CancelShipmentAsync(HuyReq());

        var mp = new Moi(ShpFakeHandler.Tra(HttpStatusCode.OK, "{}"), new ShippingHubProviderOptions { AllowSimulation = true });
        await mp.Provider.CreateShipmentAsync(req);

        foreach (var line in m.Log.Lines.Concat(mp.Log.Lines))
        {
            Assert.DoesNotContain(Token, line, StringComparison.Ordinal);
            Assert.DoesNotContain(Phone, line, StringComparison.Ordinal);
            Assert.DoesNotContain("Nguyen Van Bi Mat", line, StringComparison.Ordinal);
            Assert.DoesNotContain("Duong Rieng Tu", line, StringComparison.Ordinal);
            Assert.DoesNotContain("SKU-RIENG", line, StringComparison.Ordinal);
            Assert.DoesNotContain("client_order_code", line, StringComparison.Ordinal);
        }

        Assert.NotEmpty(m.Log.Lines); // không rỗng — nếu logger không bắt được gì thì phép kiểm trên vô nghĩa
        Assert.Contains(m.Log.Lines, l => l.Contains("corr-1", StringComparison.Ordinal));
    }

    // ═════════════════════════ Khác ═════════════════════════

    [Fact]
    public void S6_GhnCarrierProvider_KHONG_cai_IShippingCarrierLookup_va_ProviderCode_la_ghn()
    {
        Assert.False(typeof(IShippingCarrierLookup).IsAssignableFrom(typeof(GhnCarrierProvider)));
        Assert.Equal("ghn", GhnCarrierProvider.Code);
        Assert.Equal("ghn", new Moi(ShpFakeHandler.Tra(HttpStatusCode.OK, "{}"), null).Provider.ProviderCode);
    }

    [Fact]
    public void SupportedAddressModel_theo_options__mac_dinh_2_cap_khi_thieu_muc()
    {
        Assert.Equal(CarrierAddressModel.TwoLevel, new Moi(ShpFakeHandler.Tra(HttpStatusCode.OK, "{}"), null).Provider.SupportedAddressModel);
        Assert.Equal(CarrierAddressModel.Both, new Moi(ShpFakeHandler.Tra(HttpStatusCode.OK, "{}"), new ShippingHubProviderOptions { AddressModel = CarrierAddressModel.Both }).Provider.SupportedAddressModel);
    }

    [Fact]
    public async Task Payload_gui_hang_la_JSON_hop_le_va_khong_chua_token()
    {
        var m = MoiLive(ShpFakeHandler.Tra(HttpStatusCode.OK, Ok200));
        await m.Provider.CreateShipmentAsync(Tao("order-json"));

        using var doc = JsonDocument.Parse(m.Handler.Bodies[0]);
        Assert.Equal("order-json", doc.RootElement.GetProperty("client_order_code").GetString());
        Assert.DoesNotContain(Token, m.Handler.Bodies[0], StringComparison.Ordinal);
    }
}
