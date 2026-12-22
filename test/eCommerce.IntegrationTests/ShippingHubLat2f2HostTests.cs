using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;
using eCommerce.Address.Carrier;
using eCommerce.Messaging.Idempotency;
using eCommerce.Sales;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Carriers;
using eCommerce.ShippingHub.Carriers.Cod;
using eCommerce.ShippingHub.Carriers.Ghn;
using eCommerce.ShippingHub.Shipments;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Settings;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `SHP-001` lát `W20-2f-2` (phiên `N240`, vai `qa`) — **Host THẬT trong tiến trình** (`LoyaltyHostFixture`: PostgreSQL 17 + Redis 7 container riêng, DB sinh bằng `DbMigrator` thật):
/// map HTTP của Host (đọc <c>AbpExceptionHttpStatusCodeOptions</c> thật), probe DI (<c>GhnCarrierProvider</c> nhận typed client của Host), và <c>ShipmentAppService</c> THẬT
/// (repo/UoW/lock Redis/<c>IIdempotencyGuard</c>/outbox thật) cho TC-70 (tạo + huỷ), TC-74 (b)(c), TC-75, TC-77 (a)(b)(c).
/// 🔒 Chỉ thay: cổng đọc đơn (<c>IOrderShippingDirectory</c>), cửa mã địa chỉ, <c>IShippingCarrierProviderFactory</c> (provider kịch bản HOẶC <c>GhnCarrierProvider</c> thật + <c>HttpMessageHandler</c> giả — 0 lời gọi GHN thật).
/// Gọi app service trong UoW <c>isTransactional: false</c> y như controller (không đi qua interceptor ⇒ quyền phủ ở <c>ShippingHubLat2f2Tests</c> bằng reflection).
/// </summary>
[Collection("loyalty-host")]
public class ShippingHubLat2f2HostTests(LoyaltyHostFixture ha)
{
    // ═════════════════════════ hạ tầng ═════════════════════════

    private sealed class OptionsGia(ShippingHubOptions v) : IOptionsMonitor<ShippingHubOptions>
    {
        public ShippingHubOptions CurrentValue => v;
        public ShippingHubOptions Get(string? name) => v;
        public IDisposable? OnChange(Action<ShippingHubOptions, string?> listener) => null;
    }

    private sealed class DonGia(Func<Guid, OrderShippingSourceDto?> f) : IOrderShippingDirectory
    {
        public Task<OrderShippingSourceDto?> GetAsync(Guid orderId, CancellationToken ct = default) => Task.FromResult(f(orderId));
    }

    private sealed class CuaMaGia(bool nem = false) : ICarrierAddressCodeDirectory
    {
        public int SoLanGoi;

        public Task<CarrierAddressCodeResultDto> ResolveCarrierAddressCodeByCodeAsync(ResolveCarrierAddressCodeByCodeRequest request, CancellationToken ct = default)
        {
            Interlocked.Increment(ref SoLanGoi);
            if (nem)
                throw new BusinessException("eCommerce:Address:0001");
            var id = Guid.NewGuid();
            var mapping = new CarrierAddressMappingContractDto(id, request.CarrierCode, request.Level.ToString(), $"H{request.Level}-{request.Code}", $"Ten-{request.Code}", id, 1, 1, DateTime.UtcNow);
            return Task.FromResult(new CarrierAddressCodeResultDto(mapping, new AdministrativeUnitContractDto(id, request.SchemaVersion, request.Level, request.Code, "n", null, true)));
        }
    }

    private sealed class ProviderKichBan : IShippingCarrierProvider
    {
        public Func<CarrierCreateShipmentRequest, CarrierCreateShipmentResult> Tao { get; set; } =
            r => new CarrierCreateShipmentResult(true, false, "GHN-" + r.ClientOrderCode, 25000m, "VND", null, null, null, CarrierFailureKind.None, null);

        public Func<CarrierCancelRequest, CarrierCancelResult> Huy { get; set; } = _ => CarrierCancelResult.Ok();
        public int SoLanTao;
        public int SoLanHuy;
        public string ProviderCode => "ghn";
        public CarrierAddressModel SupportedAddressModel => CarrierAddressModel.Both;
        public Task<CarrierFeeResult> GetFeeAsync(CarrierFeeRequest request, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<CarrierCreateShipmentResult> CreateShipmentAsync(CarrierCreateShipmentRequest request, CancellationToken ct = default)
        {
            Interlocked.Increment(ref SoLanTao);
            return Task.FromResult(Tao(request));
        }

        public Task<CarrierCancelResult> CancelShipmentAsync(CarrierCancelRequest request, CancellationToken ct = default)
        {
            Interlocked.Increment(ref SoLanHuy);
            return Task.FromResult(Huy(request));
        }
    }

    private sealed class CongHai(IShippingCarrierProvider p) : IShippingCarrierProviderFactory
    {
        public IShippingCarrierProvider Get(string providerCode) => p;
        public bool IsSupported(string providerCode) => string.Equals(providerCode, "ghn", StringComparison.OrdinalIgnoreCase);
        public IShippingCarrierLookup? TryGetLookup(string providerCode) => null;
    }

    private sealed class HandlerGia(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public int SoLanGoi;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref SoLanGoi);
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
        }
    }

    private sealed class Cfg
    {
        public CarrierAddressModel DbModel { get; init; } = CarrierAddressModel.TwoLevel;
        public CarrierAddressModel OptModel { get; init; } = CarrierAddressModel.TwoLevel;
        public bool Live { get; init; }
        public int? FromSchemaVersion { get; init; } = 1;
        public string FromPhone { get; init; } = "0900000000";
        public string FromDistrict { get; init; } = "KD";
        public string? SnapshotHuyen { get; init; }
        public CuaMaGia Cua { get; } = new();
        public CuaMaGia? CuaTuyChinh { get; init; }
        public ShippingHubOptions Options => Dung();

        private ShippingHubOptions Dung() => new()
        {
            Providers =
            {
                ["ghn"] = new ShippingHubProviderOptions
                {
                    Enabled = true,
                    AddressModel = OptModel,
                    EnableLiveCalls = Live,
                    AllowSimulation = true, // D-532 #4: cấu hình fixture (mô phỏng phải bật rõ); không ảnh hưởng khi Live.
                    BaseUrl = "https://ghn.invalid",
                    ApiToken = "tok-bi-mat-qa",
                    ShopId = "123",
                    CreatePath = "/create",
                    CancelPath = "/cancel",
                    FeePath = "/fee",
                    FromAddress = new ShippingHubFromAddressOptions
                    {
                        Name = "Kho QA", Phone = FromPhone, AddressLine = "1 Kho", SchemaVersion = FromSchemaVersion, ProvinceCode = "KP", DistrictCode = FromDistrict, WardCode = "KX",
                    },
                },
            },
        };
    }

    private static OrderShippingSourceDto Don(Guid id, string? huyen, decimal cod = 250000m)
        => new(id, "DH-" + id.ToString("N")[..6], "pos", "VND", cod, 1000,
            new[] { new OrderShippingLineDto("SKU-A", 3m, 900) },
            new OrderDeliverySnapshotDto("Nguyen Van A", "0911111111", 1, "T01", "Tinh", huyen, huyen is null ? null : "Huyen", "X01", "Xa", "5 Duong", "5 Duong, Xa, Tinh"));

    private async Task DatCarrierAsync(CarrierAddressModel dbModel)
    {
        await using var cmd = ha.Nguon.CreateCommand("""update "ShpCarriers" set "IsEnabled" = true, "AddressModel" = $1 where "ProviderCode" = 'ghn'""");
        cmd.Parameters.AddWithValue((int)dbModel);
        Assert.Equal(1, await cmd.ExecuteNonQueryAsync());
    }

    private ShipmentAppService Dung(IServiceProvider sp, Cfg cfg, IShippingCarrierProvider provider, Guid orderId)
    {
        var svc = new ShipmentAppService(
            sp.GetRequiredService<IRepository<Shipment, Guid>>(),
            sp.GetRequiredService<IRepository<ShipmentCreateAttempt, Guid>>(),
            sp.GetRequiredService<IRepository<ShpCarrier, Guid>>(),
            new DonGia(id => id == orderId ? Don(orderId, cfg.SnapshotHuyen) : null),
            new ShipmentRequestBuilder(cfg.CuaTuyChinh ?? cfg.Cua),
            new CongHai(provider),
            new OptionsGia(cfg.Options),
            sp.GetRequiredService<IAbpDistributedLock>(),
            sp.GetRequiredService<IIdempotencyGuard>(),
            sp.GetRequiredService<IDistributedEventBus>(),
            sp.GetRequiredService<ICorrelationIdProvider>());
        svc.LazyServiceProvider = sp.GetRequiredService<IAbpLazyServiceProvider>();
        return svc;
    }

    /// <summary>Gọi app service trong UoW <c>isTransactional: false</c> — đúng thuộc tính của controller (<c>D-503</c> Q3).</summary>
    private async Task<T> ChayAsync<T>(Cfg cfg, IShippingCarrierProvider provider, Guid orderId, Func<ShipmentAppService, Task<T>> viec)
    {
        using var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        var svc = Dung(sp, cfg, provider, orderId);
        using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: false);
        var kq = await viec(svc);
        await uow.CompleteAsync();
        return kq;
    }

    private async Task<long> DemAsync(string sql, params object[] thamSo)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        foreach (var t in thamSo)
            cmd.Parameters.AddWithValue(t);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    private Task<long> DemVanDonAsync(Guid orderId) => DemAsync("""select count(*) from "ShpShipments" where "OrderId" = $1""", orderId);

    private Task<long> DemAttemptAsync(Guid shipmentId) => DemAsync("""select count(*) from "ShpShipmentCreateAttempts" where "ShipmentId" = $1""", shipmentId);

    private Task<long> DemCancelledEtoAsync(Guid shipmentId)
        => DemAsync("""select count(*) from "AbpEventOutbox" where "EventName" ilike '%ShipmentCancelled%' and convert_from("EventData", 'UTF8') ilike $1""", "%" + shipmentId + "%");

    private async Task<(int Status, string? Code)> TrangThaiAsync(Guid shipmentId)
    {
        await using var cmd = ha.Nguon.CreateCommand("""select "Status", "FailureCode" from "ShpShipments" where "Id" = $1""");
        cmd.Parameters.AddWithValue(shipmentId);
        await using var r = await cmd.ExecuteReaderAsync();
        Assert.True(await r.ReadAsync());
        return (r.GetInt32(0), r.IsDBNull(1) ? null : r.GetString(1));
    }

    private async Task<Guid> VanDonCuaDonAsync(Guid orderId)
    {
        await using var cmd = ha.Nguon.CreateCommand("""select "Id" from "ShpShipments" where "OrderId" = $1 order by "Generation" desc limit 1""");
        cmd.Parameters.AddWithValue(orderId);
        return (Guid)(await cmd.ExecuteScalarAsync())!;
    }

    // ═════════════════════════ Map HTTP của Host (đọc bảng THẬT) ═════════════════════════

    [Fact]
    public void TC70_HostMap_moi_hang_ma_ShippingHub_01xx_02xx_va_03xx_deu_duoc_map__0103_va_cac_400__0104_0105_0108_409__0113_502__02xx_theo_arch_3_5__khong_map_thi_ABP_tra_403()
    {
        var map = ha.Di.GetRequiredService<IOptions<AbpExceptionHttpStatusCodeOptions>>().Value.ErrorCodeToHttpStatusCodeMappings;

        var hangSo = typeof(ShippingHubErrorCodes).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.IsLiteral)
            .ToDictionary(f => f.Name, f => (string)f.GetRawConstantValue()!);
        Assert.Equal(38, hangSo.Count); // 0101–0113 + 0201–0210 (D-539) + 0301–0315 (SHP-003 W28-2a) (điểm đo có nghĩa)

        var mong = new Dictionary<string, HttpStatusCode>
        {
            [nameof(ShippingHubErrorCodes.CarrierNotConfigured)] = HttpStatusCode.BadRequest,
            [nameof(ShippingHubErrorCodes.InvalidAddressForCarrier)] = HttpStatusCode.BadRequest,
            [nameof(ShippingHubErrorCodes.CarrierRejected)] = HttpStatusCode.BadRequest,
            [nameof(ShippingHubErrorCodes.SubmitAttemptsExceeded)] = HttpStatusCode.Conflict,
            [nameof(ShippingHubErrorCodes.InvalidStatusTransition)] = HttpStatusCode.Conflict,
            [nameof(ShippingHubErrorCodes.CodChangeNotAllowed)] = HttpStatusCode.BadRequest,
            [nameof(ShippingHubErrorCodes.DonChuaCoDiaChiGiao)] = HttpStatusCode.BadRequest,
            [nameof(ShippingHubErrorCodes.VanDonCuChuaRoKetQua)] = HttpStatusCode.Conflict,
            [nameof(ShippingHubErrorCodes.DonChuaChotCod)] = HttpStatusCode.BadRequest,
            [nameof(ShippingHubErrorCodes.DonThieuCanNang)] = HttpStatusCode.BadRequest,
            [nameof(ShippingHubErrorCodes.CodKhongLaSoNguyenVnd)] = HttpStatusCode.BadRequest,
            [nameof(ShippingHubErrorCodes.CanNangVuotGioiHan)] = HttpStatusCode.BadRequest,
            [nameof(ShippingHubErrorCodes.HangKhongPhanHoi)] = HttpStatusCode.BadGateway,
            // SHP-002 (D-539, SHP-002-arch §3.5): cả 10 mã 02xx được map, 0 ngoại lệ.
            [nameof(ShippingHubErrorCodes.WebhookIpNotAllowed)] = HttpStatusCode.Forbidden,                    // 0201
            [nameof(ShippingHubErrorCodes.WebhookBadToken)] = HttpStatusCode.Forbidden,                        // 0202
            [nameof(ShippingHubErrorCodes.WebhookMalformed)] = HttpStatusCode.BadRequest,                      // 0203
            [nameof(ShippingHubErrorCodes.ShipmentNotMatched)] = HttpStatusCode.InternalServerError,           // 0204
            [nameof(ShippingHubErrorCodes.DeliveryStatusTransitionInvalid)] = HttpStatusCode.Conflict,         // 0205
            [nameof(ShippingHubErrorCodes.ManualStatusNotAllowed)] = HttpStatusCode.BadRequest,                // 0206
            [nameof(ShippingHubErrorCodes.WebhookNotConfigured)] = HttpStatusCode.Forbidden,                   // 0207
            [nameof(ShippingHubErrorCodes.ShipmentAlreadyTerminal)] = HttpStatusCode.Conflict,                 // 0208
            [nameof(ShippingHubErrorCodes.WebhookTooLarge)] = HttpStatusCode.RequestEntityTooLarge,            // 0209
            [nameof(ShippingHubErrorCodes.UnmappedProviderStatus)] = HttpStatusCode.InternalServerError,       // 0210
            // SHP-003 (SRS §6.2, SHP-003-arch §3.6): cả 15 mã 03xx; `0305` ⇒ 409 (D-564 (1), phần map của TC-68).
            [nameof(ShippingHubErrorCodes.CodShipmentNotFound)] = HttpStatusCode.BadRequest,                  // 0301
            [nameof(ShippingHubErrorCodes.CodChangeNotPermitted)] = HttpStatusCode.BadRequest,                // 0302
            [nameof(ShippingHubErrorCodes.CodOtpInvalidOrExpired)] = HttpStatusCode.BadRequest,               // 0303
            [nameof(ShippingHubErrorCodes.CodAdjustDailyLimitExceeded)] = HttpStatusCode.TooManyRequests,     // 0304
            [nameof(ShippingHubErrorCodes.CodAdjustNotPendingApproval)] = HttpStatusCode.Conflict,            // 0305
            [nameof(ShippingHubErrorCodes.CodOtpAttemptsExceeded)] = HttpStatusCode.TooManyRequests,          // 0306
            [nameof(ShippingHubErrorCodes.CodOtpNotSent)] = HttpStatusCode.BadRequest,                        // 0307
            [nameof(ShippingHubErrorCodes.CodAmountInvalid)] = HttpStatusCode.BadRequest,                     // 0308
            [nameof(ShippingHubErrorCodes.CodAdjustStateUnknown)] = HttpStatusCode.Conflict,                  // 0309
            [nameof(ShippingHubErrorCodes.CodAmountMismatch)] = HttpStatusCode.BadRequest,                    // 0310
            [nameof(ShippingHubErrorCodes.CodProviderQuotaExceeded)] = HttpStatusCode.TooManyRequests,        // 0311
            [nameof(ShippingHubErrorCodes.CodReasonTooShort)] = HttpStatusCode.BadRequest,                    // 0312
            [nameof(ShippingHubErrorCodes.CodAdjustInProgress)] = HttpStatusCode.Conflict,                    // 0313
            [nameof(ShippingHubErrorCodes.CodAmountChangedConcurrently)] = HttpStatusCode.Conflict,           // 0314
            [nameof(ShippingHubErrorCodes.CodRequestKeyInvalid)] = HttpStatusCode.BadRequest,                 // 0315
        };
        Assert.Equal(hangSo.Keys.OrderBy(x => x), mong.Keys.OrderBy(x => x)); // bảng mong đợi phủ đủ mọi hằng (thêm hằng mới ⇒ đỏ ở đây)

        foreach (var (ten, ma) in hangSo)
        {
            Assert.True(map.TryGetValue(ma, out var status), $"{ten} ({ma}) KHÔNG được map ở Host ⇒ ABP trả 403 bị hiểu thành 'không có quyền'.");
            Assert.Equal(mong[ten], status);
        }

        Assert.Equal(HttpStatusCode.BadRequest, map[ShippingHubErrorCodes.CarrierRejected]); // TC-70: `CarrierRejected` ⇒ 400 (D-524)
    }

    // ═════════════════════════ Probe DI — Host thắng module ═════════════════════════

    [Fact]
    public void D524_Probe_DI_GhnCarrierProvider_duoc_dang_ky_boi_typed_client_cua_Host__descriptor_CUOI_la_factory_khong_phai_AddTransient_cua_module()
    {
        var descriptors = ha.Di.GetRequiredService<IAbpApplication>().Services.Where(d => d.ServiceType == typeof(GhnCarrierProvider)).ToList();
        Assert.True(descriptors.Count >= 2, "phải thấy cả đăng ký của module (AddTransient) lẫn typed client của Host (AddHttpClient<T>).");

        Assert.NotNull(descriptors[^1].ImplementationFactory);                 // Host: AddHttpClient<GhnCarrierProvider>("ghn") ⇒ ImplementationFactory
        Assert.Null(descriptors[^1].ImplementationType);
        Assert.Contains(descriptors, d => d.ImplementationFactory is null && d.ImplementationType == typeof(GhnCarrierProvider)); // đăng ký của module có thật (không phải thắng)
        Assert.True(descriptors.FindLastIndex(d => d.ImplementationFactory is not null) > descriptors.FindLastIndex(d => d.ImplementationType == typeof(GhnCarrierProvider)),
            "Host phải đăng ký SAU module (đăng ký sau thắng).");
    }

    /// <summary>`D-630` / `TC-16`: container THẬT của Host dựng được `CodProviderGate` (ABP tự đăng ký) và có 0 client COD ⇒ mọi hãng ra `0101`.</summary>
    [Theory]
    [InlineData("ghn")]
    [InlineData("ghtk")]
    public async Task D630_Probe_DI_CodProviderGate_dung_duoc_tu_Host_va_0_client_COD_thi_0101(string ma)
    {
        Assert.DoesNotContain(ha.Di.GetRequiredService<IAbpApplication>().Services, d => d.ServiceType == typeof(CodProviderClientRegistration));

        using var scope = ha.Di.CreateScope();
        var ex = await Assert.ThrowsAsync<BusinessException>(() => scope.ServiceProvider.GetRequiredService<CodProviderGate>().EnsureReadyAsync(ma));
        Assert.Equal(ShippingHubErrorCodes.CarrierNotConfigured, ex.Code);
        Assert.Equal(nameof(ICodProviderClient), ex.Data["missing"]);
    }

    [Fact]
    public void D524_Probe_DI_GetRequiredService_GhnCarrierProvider_nhan_HttpClient_that_va_factory_Get_ghn_tra_cung_kieu()
    {
        using var scope = ha.Di.CreateScope();
        var p = scope.ServiceProvider.GetRequiredService<GhnCarrierProvider>();
        var http = (HttpClient?)typeof(GhnCarrierProvider).GetField("_http", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(p);
        Assert.NotNull(http);
        Assert.Null(http!.BaseAddress);                 // Host không đặt BaseAddress (adapter tự ghép BaseUrl từ options — BR-015)
        Assert.Equal(GhnCarrierProvider.Code, p.ProviderCode);

        var qua = scope.ServiceProvider.GetRequiredService<IShippingCarrierProviderFactory>().Get("ghn");
        Assert.IsType<GhnCarrierProvider>(qua);

        // typed client có tên "ghn" ở IHttpClientFactory của Host
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler(GhnCarrierProvider.HttpClientName));
        Assert.Equal("ghn", GhnCarrierProvider.HttpClientName);
    }

    // ═════════════════════════ TC-70 — `0103` + data.reason/provider (tạo, huỷ) ═════════════════════════

    private static void KiemTc70(BusinessException ex, string tienTo)
    {
        Assert.Equal(ShippingHubErrorCodes.CarrierRejected, ex.Code);
        Assert.Equal("ghn", ex.Data["provider"]);
        var reason = Assert.IsType<string>(ex.Data["reason"]);
        Assert.False(string.IsNullOrWhiteSpace(reason), "data.reason phải có nội dung (FE map theo mã, hiển thị reason).");
        Assert.DoesNotContain("tạo vận đơn", reason, StringComparison.OrdinalIgnoreCase); // D-519/D-524: trung tính theo thao tác
        Assert.DoesNotContain("tok-bi-mat-qa", reason, StringComparison.Ordinal);          // BR-015: không lộ token
        Assert.StartsWith(tienTo, reason, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TC70_Tao_hang_tu_choi_4xx_that_adapter_GHN__0103_kem_reason_provider__reason_khong_chua_tao_van_don__Shipment_SubmitFailed()
    {
        await DatCarrierAsync(CarrierAddressModel.TwoLevel);
        var cfg = new Cfg { Live = true };
        var handler = new HandlerGia(HttpStatusCode.BadRequest, """{"code":400,"message":"Dia chi khong hop le"}""");
        using var scope = ha.Di.CreateScope();
        var ghn = new GhnCarrierProvider(new OptionsGia(cfg.Options), new HttpClient(handler), scope.ServiceProvider.GetRequiredService<ISettingProvider>(), NullLogger<GhnCarrierProvider>.Instance, TimeProvider.System);
        var orderId = Guid.NewGuid();

        var ex = await Assert.ThrowsAsync<BusinessException>(() => ChayAsync(cfg, ghn, orderId, s => s.CreateShipmentAsync(orderId, new CreateShipmentDto())));

        KiemTc70(ex, "Hãng GHN từ chối (HTTP 400)");
        Assert.Equal(1, handler.SoLanGoi);
        var id = await VanDonCuaDonAsync(orderId);
        Assert.Equal(((int)ShipmentStatus.SubmitFailed, ShippingHubErrorCodes.CarrierRejected), await TrangThaiAsync(id));
        Assert.Equal(1, await DemAttemptAsync(id));
    }

    [Fact]
    public async Task TC70_Tao_hang_tu_choi_voi_ma_ngoai_tap__eCommerce_Shipping_0999__van_ra_0103_kem_reason_provider()
    {
        await DatCarrierAsync(CarrierAddressModel.TwoLevel);
        var cfg = new Cfg();
        var p = new ProviderKichBan { Tao = _ => new CarrierCreateShipmentResult(false, false, null, null, null, null, null, "eCommerce:Shipping:0999", CarrierFailureKind.Business, "Tu choi ngoai tap") };
        var orderId = Guid.NewGuid();

        var ex = await Assert.ThrowsAsync<BusinessException>(() => ChayAsync(cfg, p, orderId, s => s.CreateShipmentAsync(orderId, new CreateShipmentDto())));

        KiemTc70(ex, "Tu choi ngoai tap");
        Assert.Equal(1, p.SoLanTao);
    }

    [Fact]
    public async Task TC70_Huy_hang_tu_choi_4xx_that_adapter_GHN__0103_kem_reason_provider__Shipment_GIU_Created__0_attempt_moi__0_ETO_huy()
    {
        await DatCarrierAsync(CarrierAddressModel.TwoLevel);
        var cfg = new Cfg();
        var orderId = Guid.NewGuid();
        var taoOk = new ProviderKichBan();
        var dto = await ChayAsync(cfg, taoOk, orderId, s => s.CreateShipmentAsync(orderId, new CreateShipmentDto()));
        Assert.Equal(ShipmentStatus.Created, dto.Status);

        var cfgLive = new Cfg { Live = true };
        var handler = new HandlerGia(HttpStatusCode.BadRequest, """{"code":400,"message":"Don da lay hang"}""");
        using var scope = ha.Di.CreateScope();
        var ghn = new GhnCarrierProvider(new OptionsGia(cfgLive.Options), new HttpClient(handler), scope.ServiceProvider.GetRequiredService<ISettingProvider>(), NullLogger<GhnCarrierProvider>.Instance, TimeProvider.System);
        var truoc = await DemAttemptAsync(dto.Id);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => ChayAsync(cfgLive, ghn, orderId, s => s.CancelShipmentAsync(dto.Id, "khach doi y")));

        KiemTc70(ex, "Hãng GHN từ chối (HTTP 400)");
        Assert.Equal(1, handler.SoLanGoi);
        Assert.Equal(((int)ShipmentStatus.Created, (string?)null), await TrangThaiAsync(dto.Id)); // GIỮ Created, FailureCode không đổi
        Assert.Equal(truoc, await DemAttemptAsync(dto.Id));                                        // 0 dòng attempt mới
        Assert.Equal(0, await DemCancelledEtoAsync(dto.Id));
    }

    // ═════════════════════════ TC-74 (b)(c) — Pha 0: AddressModel DB ↔ hãng ═════════════════════════

    [Fact]
    public async Task TC74b_BR011_DB_ThreeLevel_va_options_TwoLevel__NEM_0101_kem_addressModel__0_Shipment_0_HTTP_0_cua_ma()
    {
        await DatCarrierAsync(CarrierAddressModel.ThreeLevel);
        var cfg = new Cfg { OptModel = CarrierAddressModel.TwoLevel, SnapshotHuyen = "H01" };
        var p = new ProviderKichBan();
        var orderId = Guid.NewGuid();

        var ex = await Assert.ThrowsAsync<BusinessException>(() => ChayAsync(cfg, p, orderId, s => s.CreateShipmentAsync(orderId, new CreateShipmentDto())));

        Assert.Equal(ShippingHubErrorCodes.CarrierNotConfigured, ex.Code);
        Assert.Equal("ghn", ex.Data["provider"]);
        Assert.Equal(nameof(CarrierAddressModel.ThreeLevel), ex.Data["addressModel"]);
        Assert.Equal(nameof(CarrierAddressModel.TwoLevel), ex.Data["supportedAddressModel"]);
        Assert.Equal(0, await DemVanDonAsync(orderId));
        Assert.Equal(0, p.SoLanTao);
        Assert.Equal(0, cfg.Cua.SoLanGoi);
    }

    [Theory]
    [InlineData(CarrierAddressModel.ThreeLevel)]
    [InlineData(CarrierAddressModel.TwoLevel)]
    public async Task TC74c_BR011_options_Both__di_tiep_voi_moi_DB_model__tao_duoc_Created(CarrierAddressModel db)
    {
        await DatCarrierAsync(db);
        var cfg = new Cfg { OptModel = CarrierAddressModel.Both, SnapshotHuyen = "H01" };
        var p = new ProviderKichBan();
        var orderId = Guid.NewGuid();

        var dto = await ChayAsync(cfg, p, orderId, s => s.CreateShipmentAsync(orderId, new CreateShipmentDto()));

        Assert.Equal(ShipmentStatus.Created, dto.Status);
        Assert.Equal(1, p.SoLanTao);
        Assert.True(cfg.Cua.SoLanGoi >= 4);
    }

    [Fact]
    public async Task TC74b_BR011_DB_Both_va_options_TwoLevel__NEM_0101__lech_chieu_nguoc_lai_cung_bi_chan()
    {
        await DatCarrierAsync(CarrierAddressModel.Both);
        var cfg = new Cfg { OptModel = CarrierAddressModel.TwoLevel };
        var p = new ProviderKichBan();
        var orderId = Guid.NewGuid();

        var ex = await Assert.ThrowsAsync<BusinessException>(() => ChayAsync(cfg, p, orderId, s => s.CreateShipmentAsync(orderId, new CreateShipmentDto())));

        Assert.Equal(ShippingHubErrorCodes.CarrierNotConfigured, ex.Code);
        Assert.Equal(0, await DemVanDonAsync(orderId));
        Assert.Equal(0, p.SoLanTao);
    }

    // ═════════════════════════ TC-75 — mô phỏng vẫn đòi FromAddress ═════════════════════════

    [Theory]
    [InlineData("schema")]
    [InlineData("phone")]
    public async Task TC75_BR011_A3_Mo_phong_EnableLiveCalls_false_ma_FromAddress_thieu__NEM_0101_missing_FromAddress__0_Shipment_0_provider(string bien)
    {
        await DatCarrierAsync(CarrierAddressModel.TwoLevel);
        var cfg = bien == "schema" ? new Cfg { Live = false, FromSchemaVersion = null } : new Cfg { Live = false, FromPhone = "" };
        var p = new ProviderKichBan();
        var orderId = Guid.NewGuid();

        var ex = await Assert.ThrowsAsync<BusinessException>(() => ChayAsync(cfg, p, orderId, s => s.CreateShipmentAsync(orderId, new CreateShipmentDto())));

        Assert.Equal(ShippingHubErrorCodes.CarrierNotConfigured, ex.Code);
        Assert.Equal("FromAddress", ex.Data["missing"]);
        Assert.Equal(0, await DemVanDonAsync(orderId));
        Assert.Equal(0, p.SoLanTao);
    }

    [Fact]
    public async Task TC75_BR011_ThreeLevel_thieu_DistrictCode_cua_FromAddress__NEM_0101_missing_FromAddress__0_Shipment()
    {
        await DatCarrierAsync(CarrierAddressModel.ThreeLevel);
        var cfg = new Cfg { Live = false, OptModel = CarrierAddressModel.ThreeLevel, FromDistrict = "", SnapshotHuyen = "H01" };
        var p = new ProviderKichBan();
        var orderId = Guid.NewGuid();

        var ex = await Assert.ThrowsAsync<BusinessException>(() => ChayAsync(cfg, p, orderId, s => s.CreateShipmentAsync(orderId, new CreateShipmentDto())));

        Assert.Equal(ShippingHubErrorCodes.CarrierNotConfigured, ex.Code);
        Assert.Equal("FromAddress", ex.Data["missing"]);
        Assert.Equal(0, await DemVanDonAsync(orderId));
        Assert.Equal(0, p.SoLanTao);
    }

    [Fact]
    public async Task TC75_doi_chung_FromAddress_du__mo_phong_GhnCarrierProvider_that_tao_duoc_ma_poc()
    {
        await DatCarrierAsync(CarrierAddressModel.TwoLevel);
        var cfg = new Cfg { Live = false };
        using var scope = ha.Di.CreateScope();
        var ghn = new GhnCarrierProvider(new OptionsGia(cfg.Options), new HttpClient(new HandlerGia(HttpStatusCode.InternalServerError, "x")), scope.ServiceProvider.GetRequiredService<ISettingProvider>(), NullLogger<GhnCarrierProvider>.Instance, TimeProvider.System);
        var orderId = Guid.NewGuid();

        var dto = await ChayAsync(cfg, ghn, orderId, s => s.CreateShipmentAsync(orderId, new CreateShipmentDto()));

        Assert.Equal(ShipmentStatus.Created, dto.Status);
        Assert.StartsWith(GhnCarrierProvider.SimulatedTrackingPrefix, dto.ProviderTrackingCode, StringComparison.Ordinal);
    }

    // ═════════════════════════ TC-77 — huỷ ═════════════════════════

    [Fact]
    public async Task TC77a_BR005_BR006_Huy_Created_hang_xac_nhan__outbox_ShipmentCancelled_CancelledAtUtc_bang_OccurredAtUtc_cua_dong_attempt_Cancelled()
    {
        await DatCarrierAsync(CarrierAddressModel.TwoLevel);
        var cfg = new Cfg();
        var p = new ProviderKichBan();
        var orderId = Guid.NewGuid();
        var created = await ChayAsync(cfg, p, orderId, s => s.CreateShipmentAsync(orderId, new CreateShipmentDto()));
        Assert.Equal(0, await DemCancelledEtoAsync(created.Id));

        var dto = await ChayAsync(cfg, p, orderId, s => s.CancelShipmentAsync(created.Id, "khach doi y"));

        Assert.Equal(ShipmentStatus.Cancelled, dto.Status);
        Assert.Equal(1, p.SoLanHuy);
        Assert.Equal(1, await DemCancelledEtoAsync(created.Id));

        await using var cmd = ha.Nguon.CreateCommand("""select "OccurredAtUtc" from "ShpShipmentCreateAttempts" where "ShipmentId" = $1 and "Result" = $2""");
        cmd.Parameters.AddWithValue(created.Id);
        cmd.Parameters.AddWithValue((int)ShipmentAttemptResult.Cancelled);
        var luc = DateTime.SpecifyKind((DateTime)(await cmd.ExecuteScalarAsync())!, DateTimeKind.Utc);

        await using var cmd2 = ha.Nguon.CreateCommand("""select convert_from("EventData", 'UTF8') from "AbpEventOutbox" where "EventName" ilike '%ShipmentCancelled%' and convert_from("EventData", 'UTF8') ilike $1""");
        cmd2.Parameters.AddWithValue("%" + created.Id + "%");
        using var json = JsonDocument.Parse((string)(await cmd2.ExecuteScalarAsync())!);
        var props = json.RootElement.EnumerateObject().ToDictionary(x => x.Name, x => x.Value, StringComparer.OrdinalIgnoreCase);
        Assert.False(props.ContainsKey("Reason"), "D-522 (3)(i): ShipmentCancelledEto KHÔNG mang Reason.");
        var cancelledAt = props["CancelledAtUtc"].GetDateTime().ToUniversalTime();
        Assert.Equal(DateTimeKind.Utc, props["CancelledAtUtc"].GetDateTime().ToUniversalTime().Kind);
        // == OccurredAtUtc của dòng attempt đã lưu. PostgreSQL làm tròn `timestamp` về micro-giây (10 tick) ⇒ cho phép lệch < 1 µs (đồng hồ lần hai lệch ≫ 1 µs).
        Assert.True(Math.Abs((cancelledAt - luc).Ticks) < 10, $"CancelledAtUtc {cancelledAt:O} lệch dòng attempt {luc:O}");
    }

    [Fact]
    public async Task TC77b_BR005_Huy_Draft__Cancelled_0_ETO_0_attempt_0_loi_goi_provider()
    {
        await DatCarrierAsync(CarrierAddressModel.TwoLevel);
        // Cửa mã NÉM ⇒ hàm dựng NÉM 0102, Shipment GIỮ Draft (0 dòng ghi) — nguồn tự nhiên của một Draft.
        var cfgLoi = new Cfg { CuaTuyChinh = new CuaMaGia(nem: true) };
        var p = new ProviderKichBan();
        var orderId = Guid.NewGuid();
        var ex = await Assert.ThrowsAsync<BusinessException>(() => ChayAsync(cfgLoi, p, orderId, s => s.CreateShipmentAsync(orderId, new CreateShipmentDto())));
        Assert.Equal(ShippingHubErrorCodes.InvalidAddressForCarrier, ex.Code);
        var id = await VanDonCuaDonAsync(orderId);
        Assert.Equal(((int)ShipmentStatus.Draft, (string?)null), await TrangThaiAsync(id));

        var dto = await ChayAsync(new Cfg(), p, orderId, s => s.CancelShipmentAsync(id, "huy truoc khi gui"));

        Assert.Equal(ShipmentStatus.Cancelled, dto.Status);
        Assert.Equal(0, await DemAttemptAsync(id));
        Assert.Equal(0, await DemCancelledEtoAsync(id));
        Assert.Equal(0, p.SoLanHuy);
        Assert.Equal(0, p.SoLanTao);
    }

    [Theory]
    [InlineData("eCommerce:Shipping:0103")]
    [InlineData("eCommerce:Shipping:0999")]
    public async Task TC77c_D130_5_Huy_Created_hang_KHONG_xac_nhan__NEM_0103__Created_0_attempt_moi_0_ETO_FailureCode_khong_doi(string maHang)
    {
        await DatCarrierAsync(CarrierAddressModel.TwoLevel);
        var cfg = new Cfg();
        var p = new ProviderKichBan { Huy = _ => CarrierCancelResult.Failure(CarrierFailureKind.Business, maHang, "Don da lay hang") };
        var orderId = Guid.NewGuid();
        var created = await ChayAsync(cfg, p, orderId, s => s.CreateShipmentAsync(orderId, new CreateShipmentDto()));
        var truoc = await DemAttemptAsync(created.Id);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => ChayAsync(cfg, p, orderId, s => s.CancelShipmentAsync(created.Id, "khach doi y")));

        Assert.Equal(maHang == "eCommerce:Shipping:0103" ? ShippingHubErrorCodes.CarrierRejected : ShippingHubErrorCodes.CarrierRejected, ex.Code); // mã lạ ⇒ 0103
        Assert.Equal(1, p.SoLanHuy);
        Assert.Equal(((int)ShipmentStatus.Created, (string?)null), await TrangThaiAsync(created.Id));
        Assert.Equal(truoc, await DemAttemptAsync(created.Id));
        Assert.Equal(0, await DemCancelledEtoAsync(created.Id));
    }
}
