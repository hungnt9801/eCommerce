using eCommerce.Address;
using eCommerce.Kernel.Observability;
using eCommerce.Sales;
using eCommerce.ShippingHub.Carriers;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Tracing;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>Giá trị phí được cache (<c>IDistributedCache</c>) — CHỈ kết quả <c>Success = true</c> của hãng (BR-025: kết quả lỗi không bao giờ vào cache).</summary>
public class FeeEstimateCacheItem
{
    public decimal Fee { get; set; }
    public string CurrencyCode { get; set; } = default!;
}

/// <summary>
/// <b>Ước tính phí vận chuyển</b> (<c>SHP-001</c> §6.1, <c>SHP-001-arch</c> §5.3; lát <c>W20-2g</c>) — đọc thuần, KHÔNG khoá, KHÔNG ghi DB.
/// 🔒 <c>IsEstimate = true</c> luôn (ADR-04). 🔒 Đường TẠO vận đơn KHÔNG đọc cache này (BR-024, TC-57) — lớp này chỉ được <c>EstimateOrderFeeAsync</c>/<c>EstimateCartFeeAsync</c> dùng.
/// 🚨 Hãng lỗi ⇒ KHÔNG ném (BR-025, <c>D-129</c>): <c>FailureReason</c> = mã lỗi, KHÔNG cache, 200. Cấu hình hãng sai/mô hình địa chỉ lệch ⇒ <c>FailureReason = 0101</c> (0 HTTP, 0 cửa mã, <c>D-521</c> (6)).
/// Lỗi dữ liệu ĐƠN/địa chỉ (0102/0107/0110/0111/0112, đơn không có) vẫn NÉM — không phải lỗi hãng.
/// </summary>
public class ShipmentFeeEstimator : ITransientDependency
{
    public const string DefaultCurrency = "VND";

    private readonly IOrderShippingDirectory _orders;
    private readonly IAddressDirectory _addresses;
    private readonly IRepository<ShpCarrier, Guid> _carriers;
    private readonly IShippingCarrierProviderFactory _factory;
    private readonly IOptionsMonitor<ShippingHubOptions> _options;
    private readonly ShipmentRequestBuilder _builder;
    private readonly IDistributedCache<FeeEstimateCacheItem> _cache;
    private readonly ISettingProvider _settings;
    private readonly ICurrentTenant _tenant;
    private readonly IClock _clock;
    private readonly ICorrelationIdProvider _correlation;
    private readonly eCommerceMetrics? _metrics;
    private readonly ILogger<ShipmentFeeEstimator> _logger;

    public ShipmentFeeEstimator(
        IOrderShippingDirectory orders,
        IAddressDirectory addresses,
        IRepository<ShpCarrier, Guid> carriers,
        IShippingCarrierProviderFactory factory,
        IOptionsMonitor<ShippingHubOptions> options,
        ShipmentRequestBuilder builder,
        IDistributedCache<FeeEstimateCacheItem> cache,
        ISettingProvider settings,
        ICurrentTenant tenant,
        IClock clock,
        ICorrelationIdProvider correlation,
        ILogger<ShipmentFeeEstimator> logger,
        eCommerceMetrics? metrics = null)
    {
        _orders = orders;
        _addresses = addresses;
        _carriers = carriers;
        _factory = factory;
        _options = options;
        _builder = builder;
        _cache = cache;
        _settings = settings;
        _tenant = tenant;
        _clock = clock;
        _correlation = correlation;
        _logger = logger;
        _metrics = metrics;
    }

    /// <summary>Ước tính THEO ĐƠN: địa chỉ/COD/dòng hàng/cân từ hợp đồng Sales (<c>D-108</c>).</summary>
    public async Task<ShippingFeeEstimateDto> EstimateOrderAsync(Guid orderId, CancellationToken ct = default)
    {
        try
        {
            return await EstimateOrderCoreAsync(orderId, ct);
        }
        catch (BusinessException ex) when (ShippingTelemetry.IsInvalidAddressCode(ex.Code))
        {
            ShippingTelemetry.InvalidAddress(_metrics, ShippingHubConsts.GhnProviderCode); // D-529; vẫn NÉM (lỗi dữ liệu đơn/địa chỉ, D-528)
            throw;
        }
    }

    private async Task<ShippingFeeEstimateDto> EstimateOrderCoreAsync(Guid orderId, CancellationToken ct)
    {
        if (orderId == Guid.Empty)
            throw new Volo.Abp.Validation.AbpValidationException(new List<System.ComponentModel.DataAnnotations.ValidationResult> { new("orderId bắt buộc.", new[] { nameof(orderId) }) });

        var providerCode = ShippingHubConsts.GhnProviderCode;
        var order = await _orders.GetAsync(orderId, ct) ?? throw new EntityNotFoundException(typeof(OrderShippingSourceDto), orderId);

        var delivery = order.Delivery;
        if (delivery is null
            || string.IsNullOrWhiteSpace(delivery.RecipientName) || string.IsNullOrWhiteSpace(delivery.RecipientPhone)
            || string.IsNullOrWhiteSpace(delivery.XaCode) || string.IsNullOrWhiteSpace(delivery.DiaChiDayDu))
        {
            throw new BusinessException(ShippingHubErrorCodes.DonChuaCoDiaChiGiao).WithData("orderId", orderId);
        }

        // Cân nặng + COD: hàm thuần (0110/0112/0111 NÉM — dữ liệu đơn hỏng, không phải lỗi hãng). COD đơn chưa chốt ⇒ ước tính không COD (0109 chỉ ở đường TẠO).
        var totalWeight = ShipmentWeight.Tinh(order.OrderWeightGram, order.Lines.Select(l => new ShipmentWeightLine(l.Quantity, l.UnitWeightGram)));
        long? codMinor = order.CodAmount is { } cod ? ShippingMoney.ToVndMinorUnits(cod) : null;

        var (carrier, opts) = await LoadCarrierAsync(providerCode);
        if (carrier is null || opts is null)
            return CauHinhLech(providerCode, "carrier-not-configured");
        if (!CarrierAddressModels.TuongThich(carrier.AddressModel, opts.AddressModel))
            return CauHinhLech(providerCode, "address-model-mismatch");

        var request = await BuildRequestAsync(providerCode, opts, carrier.AddressModel, delivery.SchemaVersion, delivery.TinhCode, delivery.HuyenCode, delivery.XaCode, totalWeight, codMinor, order.Currency, ct);
        return request is null ? CauHinhLech(providerCode, "from-address-missing") : await EstimateCoreAsync(providerCode, request, ct);
    }

    /// <summary>Ước tính CHO GIỎ: <c>AddressId</c> → <c>IAddressDirectory</c> (ngoại lệ <c>D-108</c> (3)); COD <c>null</c>.</summary>
    public async Task<ShippingFeeEstimateDto> EstimateCartAsync(Guid addressId, int totalWeightGrams, CancellationToken ct = default)
    {
        try
        {
            return await EstimateCartCoreAsync(addressId, totalWeightGrams, ct);
        }
        catch (BusinessException ex) when (ShippingTelemetry.IsInvalidAddressCode(ex.Code))
        {
            ShippingTelemetry.InvalidAddress(_metrics, ShippingHubConsts.GhnProviderCode); // D-529; vẫn NÉM (D-528)
            throw;
        }
    }

    private async Task<ShippingFeeEstimateDto> EstimateCartCoreAsync(Guid addressId, int totalWeightGrams, CancellationToken ct)
    {
        if (addressId == Guid.Empty || totalWeightGrams < 1)
        {
            throw new Volo.Abp.Validation.AbpValidationException(new List<System.ComponentModel.DataAnnotations.ValidationResult>
            {
                new("addressId bắt buộc và totalWeightGrams ≥ 1.", new[] { nameof(addressId), nameof(totalWeightGrams) }),
            });
        }

        var providerCode = ShippingHubConsts.GhnProviderCode;
        var address = await _addresses.TimTheoIdAsync(addressId, ct);
        if (address is null || !address.CoDungDuoc || string.IsNullOrWhiteSpace(address.XaCode))
        {
            throw new BusinessException(ShippingHubErrorCodes.InvalidAddressForCarrier)
                .WithData("provider", providerCode)
                .WithData("reason", address is null ? "AddressNotFound" : "AddressNotUsable");
        }

        var (carrier, opts) = await LoadCarrierAsync(providerCode);
        if (carrier is null || opts is null)
            return CauHinhLech(providerCode, "carrier-not-configured");
        if (!CarrierAddressModels.TuongThich(carrier.AddressModel, opts.AddressModel))
            return CauHinhLech(providerCode, "address-model-mismatch");

        var request = await BuildRequestAsync(providerCode, opts, carrier.AddressModel, address.SchemaVersion, address.TinhCode, address.HuyenCode, address.XaCode, totalWeightGrams, null, DefaultCurrency, ct);
        return request is null ? CauHinhLech(providerCode, "from-address-missing") : await EstimateCoreAsync(providerCode, request, ct);
    }

    /// <summary>
    /// Cache → hãng. Khoá <see cref="FeeEstimateCacheKey.Build"/> (có <c>TenantId</c> + <c>ProviderCode</c>, BR-024), TTL = Setting <c>FeeEstimateCacheTtlSeconds</c>. Chỉ <c>Success</c> được cache.
    /// <c>EnableLiveCalls = false</c> ⇒ adapter tự mô phỏng (TC-02), vẫn đi đủ đường này.
    /// </summary>
    internal async Task<ShippingFeeEstimateDto> EstimateCoreAsync(string providerCode, CarrierFeeRequest request, CancellationToken ct)
    {
        var key = FeeEstimateCacheKey.Build(_tenant.Id, providerCode, request);
        var hit = await _cache.GetAsync(key, token: ct);
        if (hit is not null)
            return Ok(providerCode, hit.Fee, hit.CurrencyCode);

        CarrierFeeResult ketQua;
        try
        {
            ketQua = await _factory.Get(providerCode).GetFeeAsync(request, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Adapter không được NÉM (D-129); nếu vẫn NÉM ⇒ lỗi lập trình ⇒ coi như hãng không phản hồi (không làm vỡ checkout).
            _logger.LogError(ex, "Adapter {Provider} NÉM khi tính phí — quy về lỗi tạm thời.", providerCode);
            ketQua = CarrierFeeResult.Failure(CarrierFailureKind.Transient, ShippingHubErrorCodes.HangKhongPhanHoi, $"Adapter lỗi không lường trước ({ex.GetType().Name}).");
        }

        if (!ketQua.Success)
        {
            var thongDiep = CarrierFailureMessageMasker.Apply(ketQua.FailureMessage);
            ShippingTelemetry.CarrierCallFailed(_metrics, providerCode, ketQua.FailureKind);
            _logger.LogWarning(
                "Ước tính phí thất bại provider={Provider} reason={Reason} code={FailureCode} kind={Kind} correlationId={CorrelationId} — không cache.",
                providerCode, ShippingTelemetry.Reason(ketQua.FailureKind), ketQua.FailureCode, ketQua.FailureKind, request.CorrelationId);
            return new ShippingFeeEstimateDto
            {
                IsEstimate = true,
                ProviderCode = providerCode,
                EstimatedAtUtc = _clock.Now.ToUniversalTime(),
                // D-528: adapter báo Configuration (token/cấu hình hỏng) ⇒ cùng nhóm mềm 0101 như 6 ca cấu hình khác.
                FailureReason = ketQua.FailureKind == CarrierFailureKind.Configuration ? ShippingHubErrorCodes.CarrierNotConfigured : ketQua.FailureCode,
                FailureMessage = thongDiep,
            };
        }

        var ttl = await ReadTtlSecondsAsync();
        await _cache.SetAsync(
            key,
            new FeeEstimateCacheItem { Fee = ketQua.Fee!.Value, CurrencyCode = ketQua.CurrencyCode! },
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(ttl) },
            token: ct);
        return Ok(providerCode, ketQua.Fee!.Value, ketQua.CurrencyCode!);
    }

    private async Task<(ShpCarrier? Carrier, ShippingHubProviderOptions? Options)> LoadCarrierAsync(string providerCode)
    {
        var carrier = await _carriers.FindAsync(c => c.ProviderCode == providerCode);
        var opts = _options.CurrentValue.GetProvider(providerCode);
        if (carrier is null || !carrier.IsEnabled || opts is null || !opts.Enabled || !_factory.IsSupported(providerCode))
            return (null, null);
        return (carrier, opts);
    }

    /// <summary>Dựng request; thiếu <c>FromAddress</c> (<c>0101</c>) ⇒ <c>null</c> (cấu hình lệch — đường mềm); các lỗi khác (0102…) NÉM.</summary>
    private async Task<CarrierFeeRequest?> BuildRequestAsync(
        string providerCode, ShippingHubProviderOptions opts, CarrierAddressModel model,
        int schemaVersion, string? tinh, string? huyen, string? xa, int weight, long? cod, string currency, CancellationToken ct)
    {
        var correlationId = _correlation.Get() ?? Guid.NewGuid().ToString("N");
        try
        {
            return await _builder.BuildFeeRequestAsync(providerCode, opts, model, schemaVersion, tinh, huyen, xa, weight, cod, currency, correlationId, ct);
        }
        catch (BusinessException ex) when (ex.Code == ShippingHubErrorCodes.CarrierNotConfigured)
        {
            return null;
        }
    }

    /// <summary>Cấu hình hãng sai/lệch mô hình địa chỉ ⇒ kết quả MỀM <c>FailureReason = 0101</c> (không NÉM, 0 HTTP, 0 cửa mã — TC-74 (d)).</summary>
    private ShippingFeeEstimateDto CauHinhLech(string providerCode, string ly)
    {
        ShippingTelemetry.CarrierCallFailed(_metrics, providerCode, CarrierFailureKind.Configuration);
        _logger.LogWarning("Ước tính phí: hãng {Provider} chưa sẵn sàng ({Reason}) — trả FailureReason {Code}.", providerCode, ly, ShippingHubErrorCodes.CarrierNotConfigured);
        return new ShippingFeeEstimateDto
        {
            IsEstimate = true,
            ProviderCode = providerCode,
            EstimatedAtUtc = _clock.Now.ToUniversalTime(),
            FailureReason = ShippingHubErrorCodes.CarrierNotConfigured,
        };
    }

    private ShippingFeeEstimateDto Ok(string providerCode, decimal fee, string currency) => new()
    {
        IsEstimate = true,
        ProviderCode = providerCode,
        Fee = fee,
        CurrencyCode = currency,
        EstimatedAtUtc = _clock.Now.ToUniversalTime(),
    };

    private async Task<int> ReadTtlSecondsAsync()
    {
        var raw = await _settings.GetOrNullAsync(ShippingHubSettingNames.FeeEstimateCacheTtlSeconds);
        return int.TryParse(raw, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var v) && v >= 1
            ? v
            : ShippingHubSettingNames.Defaults.FeeEstimateCacheTtlSeconds;
    }
}

/// <summary>
/// Điểm phát 3 metric vận chuyển của <c>SHP-001</c> §13 (<c>D-523</c> (11)). Nhãn HỮU HẠN <c>provider</c>/<c>reason</c>; CẤM mã đơn/vận đơn (truy vết bằng log + <c>CorrelationId</c>).
/// Metric thiếu (<c>null</c> — test/DI không đăng ký) ⇒ im lặng, KHÔNG được làm hỏng nghiệp vụ.
/// </summary>
public static class ShippingTelemetry
{
    /// <summary>SRS §13: <c>transient</c>/<c>business</c>/<c>not_configured</c> (+ <c>timeout</c>/<c>invalid_address</c> chưa có nguồn riêng ở adapter).</summary>
    public const string ReasonTransient = "transient";
    public const string ReasonBusiness = "business";
    public const string ReasonNotConfigured = "not_configured";
    public const string ReasonInvalidAddress = "invalid_address";

    /// <summary>Tập ĐÓNG nhãn <c>reason</c> (D-529): <c>transient</c>/<c>business</c>/<c>not_configured</c>/<c>invalid_address</c>.</summary>
    public static readonly IReadOnlyList<string> Reasons = [ReasonTransient, ReasonBusiness, ReasonNotConfigured, ReasonInvalidAddress];

    public static string Reason(CarrierFailureKind kind) => kind switch
    {
        CarrierFailureKind.Transient => ReasonTransient,
        CarrierFailureKind.Configuration => ReasonNotConfigured,
        _ => ReasonBusiness,
    };

    /// <summary>Dữ liệu địa chỉ/đơn không dùng được cho hãng — NÉM <c>0102</c>/<c>0107</c> (D-529).</summary>
    public static bool IsInvalidAddressCode(string? code)
        => code is ShippingHubErrorCodes.InvalidAddressForCarrier or ShippingHubErrorCodes.DonChuaCoDiaChiGiao;

    public static void InvalidAddress(eCommerceMetrics? metrics, string provider)
        => metrics?.ShippingCarrierCallFailed.Add(
            1,
            new KeyValuePair<string, object?>(eCommerceMetricTags.Provider, provider),
            new KeyValuePair<string, object?>(eCommerceMetricTags.Reason, ReasonInvalidAddress));

    public static void CarrierCallFailed(eCommerceMetrics? metrics, string provider, CarrierFailureKind kind)
        => metrics?.ShippingCarrierCallFailed.Add(
            1,
            new KeyValuePair<string, object?>(eCommerceMetricTags.Provider, provider),
            new KeyValuePair<string, object?>(eCommerceMetricTags.Reason, Reason(kind)));

    public static void DuplicateIgnored(eCommerceMetrics? metrics, string provider)
        => metrics?.ShippingShipmentDuplicateIgnored.Add(1, new KeyValuePair<string, object?>(eCommerceMetricTags.Provider, provider));

    public static void FeeDiscrepancy(eCommerceMetrics? metrics, string provider)
        => metrics?.ShippingFeeDiscrepancy.Add(1, new KeyValuePair<string, object?>(eCommerceMetricTags.Provider, provider));
}
