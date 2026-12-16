using System.Diagnostics.Metrics;
using System.Reflection;
using eCommerce.Address;
using eCommerce.Address.Carrier;
using eCommerce.Kernel.Observability;
using eCommerce.Messaging.Idempotency;
using eCommerce.Sales;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Carriers;
using eCommerce.ShippingHub.Shipments;
using eCommerce.Tests.AddressSync.HaTang;
using eCommerce.Tests.Pricing.HaTang;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Auditing;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.Tracing;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-001` lát `W20-2g` (phiên `N241`, vai `qa`) — ĐƠN VỊ (không DB/Host/Redis): ước tính phí <see cref="ShipmentFeeEstimator"/> (TC-01a, TC-70 đường MỀM, TC-74 (d), TC-81, TC-82, TC-83),
/// audit đổi cấu hình hãng + idempotency nhập bảng giá <see cref="ShippingCatalogService"/> (TC-84, BR-015/BR-016), hàm thuần/điểm phát metric (TC-80 phần đơn vị).
/// 🔒 Dùng ĐÚNG lớp thật (estimator/catalog/app service/`ShippingTelemetry`); chỉ thay cổng ngoài (đơn, địa chỉ, factory, cache, đo đạc) bằng bản giả KHÔNG "allow all".
/// Phần cần Host + PostgreSQL + Redis thật (cache Redis thật, HTTP map) để ở `ShippingHubLat2f2HostTests`.
/// </summary>
public class ShippingHubLat2gTests
{
    private const string Ghn = "ghn";
    private static readonly DateTime Moc = new(2026, 12, 13, 8, 0, 0, DateTimeKind.Utc);

    // ═════════════════════════════════════ hạ tầng giả ═════════════════════════════════════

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

    private sealed class DiaChiGia(DiaChiSnapshotDto? v) : IAddressDirectory
    {
        public Task<DiaChiSnapshotDto> TaoHoacLayAsync(TaoDiaChiInput input, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<DiaChiSnapshotDto?> TimTheoIdAsync(Guid addressId, CancellationToken ct = default) => Task.FromResult(v);
        public Task<IReadOnlyList<DiaChiSnapshotDto>> TimNhieuTheoIdAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class CuaMaGia : ICarrierAddressCodeDirectory
    {
        public int SoLanGoi;

        public Task<CarrierAddressCodeResultDto> ResolveCarrierAddressCodeByCodeAsync(ResolveCarrierAddressCodeByCodeRequest request, CancellationToken ct = default)
        {
            Interlocked.Increment(ref SoLanGoi);
            var id = Guid.NewGuid();
            var mapping = new CarrierAddressMappingContractDto(id, request.CarrierCode, request.Level.ToString(), $"H{request.Level}-{request.Code}", $"Ten-{request.Code}", id, 1, 1, Moc);
            return Task.FromResult(new CarrierAddressCodeResultDto(mapping, new AdministrativeUnitContractDto(id, request.SchemaVersion, request.Level, request.Code, "n", null, true)));
        }
    }

    private sealed class ProviderGia : IShippingCarrierProvider
    {
        public Func<CarrierFeeRequest, CarrierFeeResult> Phi { get; set; } = _ => CarrierFeeResult.Ok(25000m, "VND");
        public List<CarrierFeeRequest> DaGoi { get; } = new();
        public int SoLanPhi => DaGoi.Count;
        public string ProviderCode => Ghn;
        public CarrierAddressModel SupportedAddressModel => CarrierAddressModel.Both;

        public Task<CarrierFeeResult> GetFeeAsync(CarrierFeeRequest request, CancellationToken ct = default)
        {
            DaGoi.Add(request);
            return Task.FromResult(Phi(request));
        }

        public Task<CarrierCreateShipmentResult> CreateShipmentAsync(CarrierCreateShipmentRequest request, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<CarrierCancelResult> CancelShipmentAsync(CarrierCancelRequest request, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class CongGia(IShippingCarrierProvider p, bool hoTro = true) : IShippingCarrierProviderFactory
    {
        public IShippingCarrierProvider Get(string providerCode) => p;
        public bool IsSupported(string providerCode) => hoTro && string.Equals(providerCode, Ghn, StringComparison.OrdinalIgnoreCase);
        public IShippingCarrierLookup? TryGetLookup(string providerCode) => null;
    }

    private sealed class CacheGia : IDistributedCache<FeeEstimateCacheItem>
    {
        public Dictionary<string, FeeEstimateCacheItem> DuLieu { get; } = new(StringComparer.Ordinal);
        public List<(string Khoa, TimeSpan? Ttl)> LanSet { get; } = new();

        public IDistributedCache<FeeEstimateCacheItem, string> InternalCache => this;

        public Task<FeeEstimateCacheItem?> GetAsync(string key, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default)
            => Task.FromResult(DuLieu.TryGetValue(key, out var v) ? v : null);

        public Task SetAsync(string key, FeeEstimateCacheItem value, DistributedCacheEntryOptions? options = null, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default)
        {
            DuLieu[key] = value;
            LanSet.Add((key, options?.AbsoluteExpirationRelativeToNow));
            return Task.CompletedTask;
        }

        public FeeEstimateCacheItem? Get(string key, bool? hideErrors = null, bool considerUow = false) => throw Nem();
        public KeyValuePair<string, FeeEstimateCacheItem?>[] GetMany(IEnumerable<string> keys, bool? hideErrors = null, bool considerUow = false) => throw Nem();
        public Task<KeyValuePair<string, FeeEstimateCacheItem?>[]> GetManyAsync(IEnumerable<string> keys, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default) => throw Nem();
        public FeeEstimateCacheItem? GetOrAdd(string key, Func<FeeEstimateCacheItem> factory, Func<DistributedCacheEntryOptions>? optionsFactory = null, bool? hideErrors = null, bool considerUow = false) => throw Nem();
        public Task<FeeEstimateCacheItem?> GetOrAddAsync(string key, Func<Task<FeeEstimateCacheItem>> factory, Func<DistributedCacheEntryOptions>? optionsFactory = null, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default) => throw Nem();
        public KeyValuePair<string, FeeEstimateCacheItem?>[] GetOrAddMany(IEnumerable<string> keys, Func<IEnumerable<string>, List<KeyValuePair<string, FeeEstimateCacheItem>>> factory, Func<DistributedCacheEntryOptions>? optionsFactory = null, bool? hideErrors = null, bool considerUow = false) => throw Nem();
        public Task<KeyValuePair<string, FeeEstimateCacheItem?>[]> GetOrAddManyAsync(IEnumerable<string> keys, Func<IEnumerable<string>, Task<List<KeyValuePair<string, FeeEstimateCacheItem>>>> factory, Func<DistributedCacheEntryOptions>? optionsFactory = null, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default) => throw Nem();
        public void Set(string key, FeeEstimateCacheItem value, DistributedCacheEntryOptions? options = null, bool? hideErrors = null, bool considerUow = false) => throw Nem();
        public void SetMany(IEnumerable<KeyValuePair<string, FeeEstimateCacheItem>> items, DistributedCacheEntryOptions? options = null, bool? hideErrors = null, bool considerUow = false) => throw Nem();
        public Task SetManyAsync(IEnumerable<KeyValuePair<string, FeeEstimateCacheItem>> items, DistributedCacheEntryOptions? options = null, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default) => throw Nem();
        public void Refresh(string key, bool? hideErrors = null) => throw Nem();
        public Task RefreshAsync(string key, bool? hideErrors = null, CancellationToken token = default) => throw Nem();
        public void RefreshMany(IEnumerable<string> keys, bool? hideErrors = null) => throw Nem();
        public Task RefreshManyAsync(IEnumerable<string> keys, bool? hideErrors = null, CancellationToken token = default) => throw Nem();
        public void Remove(string key, bool? hideErrors = null, bool considerUow = false) => throw Nem();
        public Task RemoveAsync(string key, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default) => throw Nem();
        public void RemoveMany(IEnumerable<string> keys, bool? hideErrors = null, bool considerUow = false) => throw Nem();
        public Task RemoveManyAsync(IEnumerable<string> keys, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default) => throw Nem();

        private static Exception Nem() => new NotSupportedException("CacheGia chỉ mở GetAsync/SetAsync.");
    }

    private sealed class CorrGia : ICorrelationIdProvider
    {
        public string? Get() => "corr-2g";
        public IDisposable Change(string? correlationId) => new Khong();
        private sealed class Khong : IDisposable { public void Dispose() { } }
    }

    private sealed class GuardGia : IIdempotencyGuard
    {
        private readonly Dictionary<string, string?> _luu = new(StringComparer.Ordinal);
        public int SoLanXuLy;

        public async Task<IdempotencyOutcome> ThucThiAsync(IdempotencyKey key, string? payloadJson, Func<CancellationToken, Task<string?>> xuLy, CancellationToken cancellationToken = default)
        {
            var k = $"{key.Scope}|{key.Value}";
            if (_luu.TryGetValue(k, out var cu))
                return new IdempotencyOutcome(IdempotencyOutcomeKind.TraVeKetQuaCu, cu);

            SoLanXuLy++;
            var kq = await xuLy(cancellationToken);
            _luu[k] = kq;
            return new IdempotencyOutcome(IdempotencyOutcomeKind.DaThucThi, kq);
        }
    }

    private sealed class AuditGia : IAuditingManager
    {
        public AuditLogInfo Log { get; } = new();
        public IAuditLogScope? Current { get; }
        public AuditGia() => Current = new AuditLogScope(Log);
        public IAuditLogSaveHandle BeginScope() => throw new NotSupportedException();
    }

    /// <summary>Gom điểm đo counter (đồng bộ — `MeterListener` gọi ngay lúc `Add`).</summary>
    private sealed class ThuMetric : IDisposable
    {
        private readonly Meter _meter = new("test-shp-2g-" + Guid.NewGuid().ToString("N"));
        private readonly MeterListener _listener = new();
        public List<(string Ten, long Gt, Dictionary<string, object?> Nhan)> Ghi { get; } = new();
        public eCommerceMetrics Metrics { get; }

        public ThuMetric()
        {
            _listener.InstrumentPublished = (i, l) => { if (i.Meter == _meter) l.EnableMeasurementEvents(i); };
            _listener.SetMeasurementEventCallback<long>((i, v, tags, _) => Ghi.Add((i.Name, v, tags.ToArray().ToDictionary(t => t.Key, t => t.Value))));
            _listener.Start();
            Metrics = new eCommerceMetrics(_meter);
        }

        public long Tong(string ten) => Ghi.Where(x => x.Ten == ten).Sum(x => x.Gt);

        public long Dem(string ten, string provider, string reason)
            => Ghi.Where(x => x.Ten == ten && Equals(x.Nhan[eCommerceMetricTags.Provider], provider) && Equals(x.Nhan[eCommerceMetricTags.Reason], reason)).Sum(x => x.Gt);

        /// <summary>Mọi điểm đo của counter lỗi hãng PHẢI mang đúng 2 nhãn (provider, reason) và reason ∈ tập đóng (D-529).</summary>
        public void AssertNhanHopLe()
        {
            foreach (var g in Ghi.Where(x => x.Ten == eCommerceMetricNames.ShippingCarrierCallFailedTotal))
            {
                Assert.Equal(2, g.Nhan.Count);
                Assert.Contains((string)g.Nhan[eCommerceMetricTags.Reason]!, ShippingTelemetry.Reasons);
            }
        }

        public void Dispose()
        {
            _listener.Dispose();
            _meter.Dispose();
        }
    }

    private static ShippingHubOptions OptionsDu(CarrierAddressModel model = CarrierAddressModel.TwoLevel, bool enabled = true, bool coFrom = true)
    {
        var p = new ShippingHubProviderOptions
        {
            Enabled = enabled,
            AddressModel = model,
            BaseUrl = "https://ghn.invalid",
            ApiToken = "tok-bi-mat-qa",
            ShopId = "123",
        };
        if (coFrom)
            p.FromAddress = new ShippingHubFromAddressOptions { Name = "Kho", Phone = "0900000000", AddressLine = "1 Kho", SchemaVersion = 1, ProvinceCode = "KP", DistrictCode = "KD", WardCode = "KX" };
        return new ShippingHubOptions { Providers = { [Ghn] = p } };
    }

    private static ShpCarrier Hang(bool bat = true, CarrierAddressModel model = CarrierAddressModel.TwoLevel)
        => new(Guid.NewGuid(), null, Ghn, "GHN", model, Ghn, isEnabled: bat);

    private static OrderShippingSourceDto Don(
        Guid? id = null, decimal? cod = 150000m, int? canDon = 1200, OrderDeliverySnapshotDto? giao = null, bool boGiao = false, IReadOnlyList<OrderShippingLineDto>? dong = null)
        => new(id ?? Guid.NewGuid(), "DH-2G", "pos", "VND", cod, canDon, dong ?? new List<OrderShippingLineDto> { new("SKU-A", 2m, 500) },
            boGiao ? null : giao ?? new OrderDeliverySnapshotDto(
                RecipientName: "Nguyen Van A", RecipientPhone: "0911111111", SchemaVersion: 1, TinhCode: "T01", TenTinh: "Tinh", HuyenCode: "H01", TenHuyen: "Huyen",
                XaCode: "X01", TenXa: "Xa", SoNhaDuong: "5 Duong", DiaChiDayDu: "5 Duong, Xa, Tinh"));

    private static DiaChiSnapshotDto DiaChiOk(bool dungDuoc = true, string? xa = "X01")
        => new(Guid.NewGuid(), "Normalized", 1, "T01", "Tinh", "H01", "Huyen", xa, "Xa", "5 Duong", "5 Duong, Xa, Tinh", Moc, dungDuoc);

    /// <summary>Bộ ước tính dựng bằng LỚP THẬT <see cref="ShipmentFeeEstimator"/> + cổng ngoài giả.</summary>
    private sealed class Bo : IDisposable
    {
        public RepoGia<ShpCarrier> Hangs { get; } = new();
        public ProviderGia Provider { get; } = new();
        public CuaMaGia Cua { get; } = new();
        public CacheGia Cache { get; } = new();
        public ThuMetric Do { get; } = new();
        public ShippingHubOptions Options { get; set; } = OptionsDu();
        public bool FactoryHoTro { get; set; } = true;
        public Func<Guid, OrderShippingSourceDto?> Dons { get; set; } = id => Don(id);
        public DiaChiSnapshotDto? DiaChi { get; set; } = DiaChiOk();
        public bool DungMetrics { get; set; } = true;

        public ShipmentFeeEstimator Dung()
            => new(
                new DonGia(Dons), new DiaChiGia(DiaChi), Hangs, new CongGia(Provider, FactoryHoTro), new OptionsGia(Options),
                new ShipmentRequestBuilder(Cua), Cache, new SettingDiaChiGia(), new TenantDiaChiGia(), new DongHoDiaChiGia(Moc), new CorrGia(),
                NullLogger<ShipmentFeeEstimator>.Instance, DungMetrics ? Do.Metrics : null);

        public void Dispose() => Do.Dispose();
    }

    private static Bo BoSanSang()
    {
        var bo = new Bo();
        bo.Hangs.Them(Hang());
        return bo;
    }

    private static Task<ShippingFeeEstimateDto> UocTinh(ShipmentFeeEstimator e, bool theoDon)
        => theoDon ? e.EstimateOrderAsync(Guid.NewGuid()) : e.EstimateCartAsync(Guid.NewGuid(), 1500);

    // ═════════════════════════════════════ TC-01a — cân nặng ═════════════════════════════════════

    [Fact]
    public async Task TC01a_ADR04_Q5_Uoc_tinh_don_thieu_can_NEM_0110__0_can_mac_dinh__0_loi_goi_hang()
    {
        using var bo = BoSanSang();
        bo.Dons = id => Don(id, canDon: null, dong: new List<OrderShippingLineDto> { new("SKU-A", 1m, 500), new("SKU-THIEU-CAN", 1m, null) });

        var ex = await Assert.ThrowsAsync<BusinessException>(() => bo.Dung().EstimateOrderAsync(Guid.NewGuid()));

        Assert.Equal(ShippingHubErrorCodes.DonThieuCanNang, ex.Code);
        Assert.Equal(0, bo.Provider.SoLanPhi);   // 0 lời gọi hãng ⇒ không có cân mặc định để tính
        Assert.Equal(0, bo.Cua.SoLanGoi);
        Assert.Empty(bo.Cache.LanSet);
        Assert.Empty(bo.Do.Ghi);                  // lỗi dữ liệu đơn không phải lỗi hãng, không phải địa chỉ ⇒ 0 metric
    }

    // ═════════════════════════════════════ TC-81 — ước tính KHÔNG tra bảng giá ═════════════════════════════════════

    [Fact]
    public void TC81_ADR04_BR009_ShipmentFeeEstimator_constructor_khong_co_IRepository_ShpShippingRate_nao()
    {
        var ctors = typeof(ShipmentFeeEstimator).GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        var ctor = Assert.Single(ctors);
        var kieu = ctor.GetParameters().Select(p => p.ParameterType).ToArray();
        Assert.NotEmpty(kieu);

        foreach (var t in kieu)
        {
            var phuThuoc = new[] { t }.Concat(t.IsGenericType ? t.GetGenericArguments() : Array.Empty<Type>()).ToArray();
            Assert.DoesNotContain(typeof(ShpShippingRate), phuThuoc);
            Assert.DoesNotContain(typeof(ShpShippingService), phuThuoc);
        }

        // Đối chứng: phép quét có nhìn thấy đúng kho hãng (không phải quét rỗng).
        Assert.Contains(typeof(Volo.Abp.Domain.Repositories.IRepository<ShpCarrier, Guid>), kieu);
        Assert.DoesNotContain(typeof(Volo.Abp.Domain.Repositories.IRepository<ShpShippingRate, Guid>), kieu);

        // Không trường instance nào của lớp trỏ tới bảng giá (phòng nối qua trường/property).
        var truong = typeof(ShipmentFeeEstimator).GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Select(f => f.FieldType);
        Assert.DoesNotContain(truong, t => t.IsGenericType && t.GetGenericArguments().Contains(typeof(ShpShippingRate)));
    }

    // ═════════════════════════════════════ TC-70 — đường ƯỚC TÍNH (MỀM, D-527) ═════════════════════════════════════

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TC70_D527_Uoc_tinh_hang_tu_choi_Business_0103_KHONG_NEM__200__khong_cache__metric_business(bool theoDon)
    {
        using var bo = BoSanSang();
        bo.Provider.Phi = _ => CarrierFeeResult.Failure(CarrierFailureKind.Business, ShippingHubErrorCodes.CarrierRejected, "Hãng vận chuyển từ chối yêu cầu: sai trọng lượng. SDT 0987654321");
        var e = bo.Dung();

        var kq = await UocTinh(e, theoDon);   // KHÔNG ném

        Assert.True(kq.IsEstimate);
        Assert.Null(kq.Fee);
        Assert.Null(kq.CurrencyCode);
        Assert.Equal("eCommerce:Shipping:0103", kq.FailureReason);   // đúng định dạng mã code thật
        Assert.Equal(ShippingHubErrorCodes.CarrierRejected, kq.FailureReason);
        Assert.Equal("ghn", kq.ProviderCode);
        Assert.NotNull(kq.FailureMessage);
        Assert.DoesNotContain("tạo vận đơn", kq.FailureMessage!, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("0987654321", kq.FailureMessage!, StringComparison.Ordinal);   // SĐT bị che (BR-012)
        Assert.Equal(1, bo.Provider.SoLanPhi);
        Assert.Empty(bo.Cache.LanSet);                                                        // BR-025: kết quả lỗi KHÔNG vào cache

        await UocTinh(e, theoDon);                                                            // lần 2 ⇒ provider bị gọi lại (không cache lỗi)
        Assert.Equal(2, bo.Provider.SoLanPhi);

        Assert.Equal(2, bo.Do.Dem(eCommerceMetricNames.ShippingCarrierCallFailedTotal, "ghn", "business"));
        Assert.Equal(2, bo.Do.Ghi.Count(x => x.Ten == eCommerceMetricNames.ShippingCarrierCallFailedTotal)); // đúng 1 điểm đo mỗi lần gọi
        bo.Do.AssertNhanHopLe();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TC70_D527_doi_chung_Success_duoc_cache__lan_2_khong_goi_hang__va_chi_Success_vao_cache_BR024_BR025(bool theoDon)
    {
        using var bo = BoSanSang();
        var e = bo.Dung();
        var orderId = Guid.NewGuid();
        var addressId = Guid.NewGuid();

        var a = theoDon ? await e.EstimateOrderAsync(orderId) : await e.EstimateCartAsync(addressId, 1500);
        var b = theoDon ? await e.EstimateOrderAsync(orderId) : await e.EstimateCartAsync(addressId, 1500);

        Assert.Equal(25000m, a.Fee);
        Assert.Equal("VND", a.CurrencyCode);
        Assert.Null(a.FailureReason);
        Assert.Equal(25000m, b.Fee);
        Assert.Equal(1, bo.Provider.SoLanPhi);                     // lần 2 từ cache
        Assert.Single(bo.Cache.LanSet);
        Assert.Equal(TimeSpan.FromSeconds(ShippingHubSettingNames.Defaults.FeeEstimateCacheTtlSeconds), bo.Cache.LanSet[0].Ttl);
        Assert.Empty(bo.Do.Ghi);
    }

    // ═════════════════════════════════════ TC-74 (d) + (c) — AddressModel khi ước tính ═════════════════════════════════════

    [Theory]
    [InlineData(CarrierAddressModel.ThreeLevel, CarrierAddressModel.TwoLevel, true)]
    [InlineData(CarrierAddressModel.TwoLevel, CarrierAddressModel.ThreeLevel, true)]
    [InlineData(CarrierAddressModel.Both, CarrierAddressModel.TwoLevel, true)]
    [InlineData(CarrierAddressModel.ThreeLevel, CarrierAddressModel.TwoLevel, false)]
    [InlineData(CarrierAddressModel.TwoLevel, CarrierAddressModel.ThreeLevel, false)]
    [InlineData(CarrierAddressModel.Both, CarrierAddressModel.TwoLevel, false)]
    public async Task TC74d_D521_6_Uoc_tinh_cap_lech_DB_va_options__FailureReason_0101_KHONG_NEM__0_HTTP_0_cua_ma(CarrierAddressModel db, CarrierAddressModel opts, bool theoDon)
    {
        using var bo = new Bo { Options = OptionsDu(opts) };
        bo.Hangs.Them(Hang(model: db));

        var kq = await UocTinh(bo.Dung(), theoDon);

        Assert.Equal(ShippingHubErrorCodes.CarrierNotConfigured, kq.FailureReason);
        Assert.Null(kq.Fee);
        Assert.True(kq.IsEstimate);
        Assert.Equal(0, bo.Provider.SoLanPhi);   // 0 HTTP
        Assert.Equal(0, bo.Cua.SoLanGoi);        // 0 lời gọi cửa mã
        Assert.Empty(bo.Cache.LanSet);
        Assert.Equal(1, bo.Do.Dem(eCommerceMetricNames.ShippingCarrierCallFailedTotal, "ghn", "not_configured"));
    }

    [Theory]
    [InlineData(CarrierAddressModel.ThreeLevel, true)]
    [InlineData(CarrierAddressModel.TwoLevel, false)]
    public async Task TC74c_Uoc_tinh_options_Both_voi_DB_bat_ky_di_tiep__goi_hang_dung_1_lan(CarrierAddressModel db, bool theoDon)
    {
        using var bo = new Bo { Options = OptionsDu(CarrierAddressModel.Both) };
        bo.Hangs.Them(Hang(model: db));

        var kq = await UocTinh(bo.Dung(), theoDon);

        Assert.Null(kq.FailureReason);
        Assert.Equal(25000m, kq.Fee);
        Assert.Equal(1, bo.Provider.SoLanPhi);
        Assert.True(bo.Cua.SoLanGoi >= 4);
    }

    // ═════════════════════════════════════ TC-82 — 7 ca "hãng chưa sẵn sàng" mềm (D-528) ═════════════════════════════════════

    public static TheoryData<string, bool> BayCa
    {
        get
        {
            var d = new TheoryData<string, bool>();
            foreach (var ca in new[] { "khong-dong-ShpCarriers", "IsEnabled-false", "thieu-Providers", "tat-Providers-Enabled", "factory-khong-ho-tro", "AddressModel-lech", "thieu-FromAddress", "adapter-Configuration" })
            {
                d.Add(ca, true);
                d.Add(ca, false);
            }

            return d;
        }
    }

    [Theory]
    [MemberData(nameof(BayCa))]
    public async Task TC82_D528_BR025_Hang_chua_san_sang_NEM_KHONG__200_Fee_null_FailureReason_0101_khong_cache_metric_not_configured(string ca, bool theoDon)
    {
        using var bo = new Bo();
        var coGoiAdapter = ca == "adapter-Configuration";

        switch (ca)
        {
            case "khong-dong-ShpCarriers": break;                                                    // không Them hãng
            case "IsEnabled-false": bo.Hangs.Them(Hang(bat: false)); break;
            case "thieu-Providers": bo.Hangs.Them(Hang()); bo.Options = new ShippingHubOptions(); break;
            case "tat-Providers-Enabled": bo.Hangs.Them(Hang()); bo.Options = OptionsDu(enabled: false); break;
            case "factory-khong-ho-tro": bo.Hangs.Them(Hang()); bo.FactoryHoTro = false; break;
            case "AddressModel-lech": bo.Hangs.Them(Hang(model: CarrierAddressModel.ThreeLevel)); break;
            case "thieu-FromAddress": bo.Hangs.Them(Hang()); bo.Options = OptionsDu(coFrom: false); break;
            case "adapter-Configuration":
                bo.Hangs.Them(Hang());
                // Mã lỗi adapter KHÔNG phải 0101 ⇒ ép FailureReason theo FailureKind (Configuration), không theo FailureCode.
                bo.Provider.Phi = _ => CarrierFeeResult.Failure(CarrierFailureKind.Configuration, ShippingHubErrorCodes.CarrierRejected, "Token GHN hỏng");
                break;
            default: throw new InvalidOperationException(ca);
        }

        var kq = await UocTinh(bo.Dung(), theoDon);   // KHÔNG ném (⇒ 200)

        Assert.True(kq.IsEstimate);
        Assert.Null(kq.Fee);
        Assert.Equal(ShippingHubErrorCodes.CarrierNotConfigured, kq.FailureReason);
        Assert.Equal("ghn", kq.ProviderCode);
        Assert.Equal(coGoiAdapter ? 1 : 0, bo.Provider.SoLanPhi);   // ca (1)–(6): 0 lời gọi provider; ca (7): đúng 1
        if (!coGoiAdapter)
            Assert.Equal(0, bo.Cua.SoLanGoi);
        Assert.Empty(bo.Cache.LanSet);                                // không cache
        Assert.Equal(1, bo.Do.Dem(eCommerceMetricNames.ShippingCarrierCallFailedTotal, "ghn", "not_configured"));
        Assert.Single(bo.Do.Ghi);
        bo.Do.AssertNhanHopLe();
    }

    [Fact]
    public async Task TC82_D528_COD_null_Uoc_tinh_di_tiep__request_toi_provider_co_CodAmountMinorUnits_null__khong_NEM_0109()
    {
        using var bo = BoSanSang();
        bo.Dons = id => Don(id, cod: null);

        var kq = await bo.Dung().EstimateOrderAsync(Guid.NewGuid());

        Assert.Null(kq.FailureReason);
        Assert.Equal(25000m, kq.Fee);
        var req = Assert.Single(bo.Provider.DaGoi);
        Assert.Null(req.CodAmountMinorUnits);
        Assert.Equal(1200, req.TotalWeightGrams);   // cân đơn (D-114/Q5), không tính lại
    }

    [Fact]
    public async Task TC82_D528_Doi_chung_COD_co_gia_tri_request_mang_COD_va_gio_hang_luon_COD_null()
    {
        using var bo = BoSanSang();
        var e = bo.Dung();

        await e.EstimateOrderAsync(Guid.NewGuid());
        await e.EstimateCartAsync(Guid.NewGuid(), 2300);

        Assert.Equal(150000L, bo.Provider.DaGoi[0].CodAmountMinorUnits);
        Assert.Null(bo.Provider.DaGoi[1].CodAmountMinorUnits);    // giỏ: không có COD
        Assert.Equal(2300, bo.Provider.DaGoi[1].TotalWeightGrams);
    }

    [Fact]
    public async Task TC82_D528_Tao_van_don_cung_don_COD_null_van_NEM_0109__khong_bi_ca_COD_null_cua_uoc_tinh_lam_lech()
    {
        var bo = new ThuMetric();
        using var _ = bo;
        var sut = DungAppService(id => Don(id, cod: null), bo.Metrics);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => sut.CreateShipmentAsync(Guid.NewGuid(), new CreateShipmentDto()));

        Assert.Equal(ShippingHubErrorCodes.DonChuaChotCod, ex.Code);
        Assert.Empty(bo.Ghi);   // 0109 không phải invalid_address (D-529)
    }

    public static TheoryData<string, string, bool> DoiChungNem
    {
        get
        {
            var d = new TheoryData<string, string, bool>();
            foreach (var (ca, ma) in new[]
                     {
                         ("khong-co-don", "NotFound"), ("0107-khong-snapshot", ShippingHubErrorCodes.DonChuaCoDiaChiGiao), ("0107-thieu-xa", ShippingHubErrorCodes.DonChuaCoDiaChiGiao),
                         ("0110-thieu-can", ShippingHubErrorCodes.DonThieuCanNang), ("0111-COD-le", ShippingHubErrorCodes.CodKhongLaSoNguyenVnd),
                         ("0112-qua-gioi-han", ShippingHubErrorCodes.CanNangVuotGioiHan),
                     })
                d.Add(ca, ma, true);
            d.Add("gio-0102-khong-co-dia-chi", ShippingHubErrorCodes.InvalidAddressForCarrier, false);
            d.Add("gio-0102-chua-chuan-hoa", ShippingHubErrorCodes.InvalidAddressForCarrier, false);
            d.Add("gio-0102-thieu-xa", ShippingHubErrorCodes.InvalidAddressForCarrier, false);
            return d;
        }
    }

    [Theory]
    [MemberData(nameof(DoiChungNem))]
    public async Task TC82_D528_Doi_chung_loi_du_lieu_don_dia_chi_van_NEM_dung_ma__khong_bi_nuot_thanh_0101(string ca, string ma, bool theoDon)
    {
        using var bo = BoSanSang();
        switch (ca)
        {
            case "khong-co-don": bo.Dons = _ => null; break;
            case "0107-khong-snapshot": bo.Dons = id => Don(id, boGiao: true); break;
            case "0107-thieu-xa": bo.Dons = id => Don(id, giao: new OrderDeliverySnapshotDto("A", "0911111111", 1, "T01", "Tinh", null, null, "  ", "Xa", "5", "5 Duong")); break;
            case "0110-thieu-can": bo.Dons = id => Don(id, canDon: null, dong: new List<OrderShippingLineDto> { new("S", 1m, null) }); break;
            case "0111-COD-le": bo.Dons = id => Don(id, cod: 1000.5m); break;
            case "0112-qua-gioi-han": bo.Dons = id => Don(id, canDon: null, dong: new List<OrderShippingLineDto> { new("S", 3_000_000m, 1000) }); break;
            case "gio-0102-khong-co-dia-chi": bo.DiaChi = null; break;
            case "gio-0102-chua-chuan-hoa": bo.DiaChi = DiaChiOk(dungDuoc: false); break;
            case "gio-0102-thieu-xa": bo.DiaChi = DiaChiOk(xa: null); break;
            default: throw new InvalidOperationException(ca);
        }

        var e = bo.Dung();
        var task = theoDon ? e.EstimateOrderAsync(Guid.NewGuid()) : e.EstimateCartAsync(Guid.NewGuid(), 1500);

        if (ma == "NotFound")
        {
            await Assert.ThrowsAsync<EntityNotFoundException>(() => task);
        }
        else
        {
            var ex = await Assert.ThrowsAsync<BusinessException>(() => task);
            Assert.Equal(ma, ex.Code);
        }

        Assert.Equal(0, bo.Provider.SoLanPhi);
        Assert.Empty(bo.Cache.LanSet);
        // D-529: CHỈ 0102/0107 phát invalid_address; 0110/0111/0112/không-đơn không phát gì.
        var duKien = ma is ShippingHubErrorCodes.InvalidAddressForCarrier or ShippingHubErrorCodes.DonChuaCoDiaChiGiao ? 1 : 0;
        Assert.Equal(duKien, bo.Do.Dem(eCommerceMetricNames.ShippingCarrierCallFailedTotal, "ghn", "invalid_address"));
        Assert.Equal(duKien, bo.Do.Ghi.Count);
    }

    // ═════════════════════════════════════ TC-83 — nhãn reason là tập đóng 4 giá trị (D-529) ═════════════════════════════════════

    [Fact]
    public void TC83_D529_ShippingTelemetry_Reasons_co_DUNG_4_gia_tri_dong__khong_co_timeout()
    {
        Assert.Equal(new[] { "transient", "business", "not_configured", "invalid_address" }, ShippingTelemetry.Reasons.ToArray());
        Assert.DoesNotContain("timeout", ShippingTelemetry.Reasons);
        Assert.Equal(ShippingTelemetry.Reasons.Count, ShippingTelemetry.Reasons.Distinct().Count());

        // Mọi CarrierFailureKind (trừ None) quy về một giá trị TRONG tập đóng.
        foreach (var k in new[] { CarrierFailureKind.Transient, CarrierFailureKind.Business, CarrierFailureKind.Configuration })
            Assert.Contains(ShippingTelemetry.Reason(k), ShippingTelemetry.Reasons);
        Assert.Equal("transient", ShippingTelemetry.Reason(CarrierFailureKind.Transient));
        Assert.Equal("business", ShippingTelemetry.Reason(CarrierFailureKind.Business));
        Assert.Equal("not_configured", ShippingTelemetry.Reason(CarrierFailureKind.Configuration));
    }

    [Theory]
    [InlineData(CarrierFailureKind.Transient, "eCommerce:Shipping:0113", "transient")]
    [InlineData(CarrierFailureKind.Business, "eCommerce:Shipping:0103", "business")]
    [InlineData(CarrierFailureKind.Configuration, "eCommerce:Shipping:0101", "not_configured")]
    public async Task TC83_D529_Uoc_tinh_loi_hang_phat_dung_nhan_reason_theo_FailureKind(CarrierFailureKind kind, string code, string reason)
    {
        using var bo = BoSanSang();
        bo.Provider.Phi = _ => CarrierFeeResult.Failure(kind, code, "x");

        var kq = await bo.Dung().EstimateOrderAsync(Guid.NewGuid());

        Assert.NotNull(kq.FailureReason);
        Assert.Equal(1, bo.Do.Dem(eCommerceMetricNames.ShippingCarrierCallFailedTotal, "ghn", reason));
        Assert.Single(bo.Do.Ghi);
        bo.Do.AssertNhanHopLe();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TC83_D529_Uoc_tinh_dia_chi_khong_dung_duoc_NEM_0102_hoac_0107_va_invalid_address_cong_1(bool theoDon)
    {
        using var bo = BoSanSang();
        if (theoDon)
            bo.Dons = id => Don(id, boGiao: true);
        else
            bo.DiaChi = DiaChiOk(dungDuoc: false);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => UocTinh(bo.Dung(), theoDon));

        Assert.Equal(theoDon ? ShippingHubErrorCodes.DonChuaCoDiaChiGiao : ShippingHubErrorCodes.InvalidAddressForCarrier, ex.Code);
        Assert.Equal(1, bo.Do.Dem(eCommerceMetricNames.ShippingCarrierCallFailedTotal, "ghn", "invalid_address"));
        bo.Do.AssertNhanHopLe();
    }

    [Fact]
    public async Task TC83_D529_Metrics_null_khong_lam_mat_ma_NEM_cua_nghiep_vu__uoc_tinh_va_tao()
    {
        using var bo = BoSanSang();
        bo.DungMetrics = false;
        bo.Dons = id => Don(id, boGiao: true);

        var ex1 = await Assert.ThrowsAsync<BusinessException>(() => bo.Dung().EstimateOrderAsync(Guid.NewGuid()));
        Assert.Equal(ShippingHubErrorCodes.DonChuaCoDiaChiGiao, ex1.Code);

        var sut = DungAppService(id => Don(id, boGiao: true), metrics: null);
        var ex2 = await Assert.ThrowsAsync<BusinessException>(() => sut.CreateShipmentAsync(Guid.NewGuid(), new CreateShipmentDto()));
        Assert.Equal(ShippingHubErrorCodes.DonChuaCoDiaChiGiao, ex2.Code);
    }

    /// <summary>`ShipmentAppService` THẬT, chỉ cho chạm Pha 0 (đơn) — mọi cổng khác `null!` (chạm tới là nổ ⇒ phát hiện đường đi lệch).</summary>
    private static ShipmentAppService DungAppService(Func<Guid, OrderShippingSourceDto?> don, eCommerceMetrics? metrics)
    {
        var sut = new ShipmentAppService(null!, null!, null!, new DonGia(don), null!, null!, null!, null!, null!, null!, null!);
        var dv = new ServiceCollection();
        if (metrics is not null)
            dv.AddSingleton(metrics);
        sut.LazyServiceProvider = new AbpLazyServiceProvider(dv.BuildServiceProvider());
        return sut;
    }

    [Fact]
    public async Task TC83_D529_Tao_don_thieu_snapshot_NEM_0107_va_invalid_address_cong_1()
    {
        using var m = new ThuMetric();
        var sut = DungAppService(id => Don(id, boGiao: true), m.Metrics);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => sut.CreateShipmentAsync(Guid.NewGuid(), new CreateShipmentDto()));

        Assert.Equal(ShippingHubErrorCodes.DonChuaCoDiaChiGiao, ex.Code);
        Assert.Equal(1, m.Dem(eCommerceMetricNames.ShippingCarrierCallFailedTotal, "ghn", "invalid_address"));
        Assert.Single(m.Ghi);
    }

    // ═════════════════════════════════════ TC-84 — audit đổi cấu hình hãng + virtual (D-530) ═════════════════════════════════════

    [Fact]
    public void TC84_D530_Moi_method_cong_khai_khong_bat_dau_bang_Get_cua_ShipmentAppService_la_virtual()
    {
        var ms = typeof(ShipmentAppService).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(m => !m.IsSpecialName).ToArray();
        var khongGet = ms.Where(m => !m.Name.StartsWith("Get", StringComparison.Ordinal)).ToArray();

        // Sàn: quét không rỗng và thấy đủ các method ghi/ước tính đã biết.
        foreach (var ten in new[] { "CreateShipmentAsync", "CancelShipmentAsync", "EstimateOrderFeeAsync", "EstimateCartFeeAsync", "UpsertCarrierAsync", "ImportRatesAsync" })
            Assert.Contains(khongGet, m => m.Name == ten);

        Assert.All(khongGet, m => Assert.True(m.IsVirtual && !m.IsFinal, $"{m.Name} phải là virtual (UoW/auditing/authorization của ABP chặn qua proxy — D-530)."));
    }

    private sealed class BoCatalog : IDisposable
    {
        public RepoGia<ShpCarrier> Hangs { get; } = new();
        public RepoGia<ShpShippingService> Dvs { get; } = new();
        public RepoGia<ShpShippingRate> Gia { get; } = new();
        public GuardGia Guard { get; } = new();
        public AuditGia? Audit { get; set; } = new();
        public ShippingHubOptions Options { get; set; } = OptionsDu();
        public Guid NguoiId { get; } = Guid.Parse("11111111-1111-1111-1111-111111111111");

        public ShippingCatalogService Dung()
            => new(Hangs, Dvs, Gia, new CongGia(new ProviderGia()), new OptionsGia(Options), Guard, new TenantDiaChiGia(), new NguoiDungDiaChiGia { Id = NguoiId },
                SimpleGuidGenerator.Instance, new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()), NullLogger<ShippingCatalogService>.Instance, Audit);

        public void Dispose() { }
    }

    [Fact]
    public async Task TC84_D530_BR015_BR016_UpsertCarrier_doi_IsEnabled_false_sang_true_ghi_dung_1_comment_audit__khong_lo_options_hay_secret()
    {
        using var bo = new BoCatalog();
        bo.Hangs.Them(Hang(bat: false));

        var dto = await bo.Dung().UpsertCarrierAsync(new UpsertCarrierDto { ProviderCode = " GHN ", IsEnabled = true, AddressModel = CarrierAddressModel.TwoLevel });

        Assert.True(dto.IsEnabled);
        var gc = Assert.Single(bo.Audit!.Log.Comments);
        Assert.Contains("IsEnabled False->True", gc);
        Assert.Contains("AddressModel TwoLevel->TwoLevel", gc);
        Assert.Contains(bo.NguoiId.ToString("N"), gc);   // ai
        Assert.Contains("ghn", gc);                        // hãng
        Assert.DoesNotContain("tok-bi-mat-qa", gc);        // secret
        Assert.DoesNotContain("ghn.invalid", gc);          // BaseUrl
        Assert.DoesNotContain("0900000000", gc);           // FromAddress
    }

    [Fact]
    public async Task TC84_D530_UpsertCarrier_goi_lai_cung_gia_tri_KHONG_them_comment_nao()
    {
        using var bo = new BoCatalog();
        bo.Hangs.Them(Hang(bat: false));
        var input = new UpsertCarrierDto { ProviderCode = "ghn", IsEnabled = true, AddressModel = CarrierAddressModel.TwoLevel };

        await bo.Dung().UpsertCarrierAsync(input);
        Assert.Single(bo.Audit!.Log.Comments);

        await bo.Dung().UpsertCarrierAsync(input);   // cùng giá trị
        Assert.Single(bo.Audit.Log.Comments);        // 0 comment mới

        await bo.Dung().UpsertCarrierAsync(new UpsertCarrierDto { ProviderCode = "ghn", DisplayName = "GHN Express", IsEnabled = true, AddressModel = CarrierAddressModel.TwoLevel });
        Assert.Single(bo.Audit.Log.Comments);        // chỉ đổi tên hiển thị ⇒ không audit

        await bo.Dung().UpsertCarrierAsync(new UpsertCarrierDto { ProviderCode = "ghn", IsEnabled = false, AddressModel = CarrierAddressModel.TwoLevel });
        Assert.Equal(2, bo.Audit.Log.Comments.Count);   // tắt lại ⇒ đổi thật ⇒ audit
        Assert.Contains("IsEnabled True->False", bo.Audit.Log.Comments[1]);
    }

    [Fact]
    public async Task TC84_D530_UpsertCarrier_khong_co_IAuditingManager_van_chay_va_lech_AddressModel_NEM_0101_khong_ghi()
    {
        using var bo = new BoCatalog { Audit = null };
        var hang = Hang(bat: false);
        bo.Hangs.Them(hang);

        var dto = await bo.Dung().UpsertCarrierAsync(new UpsertCarrierDto { ProviderCode = "ghn", IsEnabled = true, AddressModel = CarrierAddressModel.TwoLevel });
        Assert.True(dto.IsEnabled);

        var luot = bo.Hangs.SoLanSua;
        var ex = await Assert.ThrowsAsync<BusinessException>(() => bo.Dung().UpsertCarrierAsync(new UpsertCarrierDto { ProviderCode = "ghn", IsEnabled = true, AddressModel = CarrierAddressModel.ThreeLevel }));
        Assert.Equal(ShippingHubErrorCodes.CarrierNotConfigured, ex.Code);   // D-521 (6): options TwoLevel, DB ThreeLevel ⇒ chặn trước khi ghi
        Assert.Equal(luot, bo.Hangs.SoLanSua);
        Assert.Equal(CarrierAddressModel.TwoLevel, hang.AddressModel);

        var exMoCoi = await Assert.ThrowsAsync<BusinessException>(() => bo.Dung().UpsertCarrierAsync(new UpsertCarrierDto { ProviderCode = "khac", IsEnabled = true, AddressModel = CarrierAddressModel.TwoLevel }));
        Assert.Equal(ShippingHubErrorCodes.CarrierNotConfigured, exMoCoi.Code);   // hãng không có khối options ⇒ không tạo dòng mồ côi
    }

    // ═════════════════════════════════════ Nhập bảng giá — băm + idempotency (BR-SHP-001-010 phần nhập) ═════════════════════════════════════

    private static ImportShippingRateRowDto Dong(string cur = "VND", string svc = " 53320 ", decimal fee = 25000m) => new()
    {
        ProviderServiceId = svc,
        FromProvinceCode = "79",
        ToProvinceCode = null,
        WeightFromGrams = 0,
        WeightToGrams = 500,
        BaseFee = fee,
        BaseFeeCurrency = cur,
        EffectiveFrom = new DateOnly(2026, 12, 1),
    };

    [Fact]
    public void Import_hash_on_dinh_khong_phu_thuoc_khoang_trang_hoa_thuong_tien_te_va_provider()
    {
        var a = ShippingCatalogService.ContentHash("ghn", new[] { Dong("VND", " 53320 ") });
        var b = ShippingCatalogService.ContentHash(" GHN ", new[] { Dong("vnd", "53320") });
        Assert.Equal(a, b);
        Assert.Equal(64, a.Length);
        Assert.Matches("^[0-9a-f]{64}$", a);
    }

    [Fact]
    public void Import_hash_doi_khi_doi_gia_tri_hoac_thu_tu_dong_hoac_hang()
    {
        var goc = ShippingCatalogService.ContentHash("ghn", new[] { Dong(fee: 25000m), Dong(svc: "53321") });
        Assert.NotEqual(goc, ShippingCatalogService.ContentHash("ghn", new[] { Dong(fee: 25001m), Dong(svc: "53321") }));
        Assert.NotEqual(goc, ShippingCatalogService.ContentHash("ghn", new[] { Dong(svc: "53321"), Dong(fee: 25000m) }));
        Assert.NotEqual(goc, ShippingCatalogService.ContentHash("ghtk", new[] { Dong(fee: 25000m), Dong(svc: "53321") }));
    }

    private static BoCatalog BoNhap(out ShpCarrier hang)
    {
        var bo = new BoCatalog();
        hang = Hang();
        bo.Hangs.Them(hang);
        bo.Dvs.Them(new ShpShippingService(Guid.NewGuid(), null, hang.Id, "53320", "Chuan", new DateOnly(2026, 1, 1)));
        return bo;
    }

    [Fact]
    public async Task Import_lan_2_cung_noi_dung_tra_AlreadyImported__0_dong_ghi_them__guard_chi_chay_xu_ly_1_lan()
    {
        using var bo = BoNhap(out _);
        var input = new ImportShippingRatesDto { ProviderCode = "GHN", Rows = new List<ImportShippingRateRowDto> { Dong() } };

        var l1 = await bo.Dung().ImportRatesAsync(input);
        var l2 = await bo.Dung().ImportRatesAsync(new ImportShippingRatesDto { ProviderCode = " ghn ", Rows = new List<ImportShippingRateRowDto> { Dong("vnd", "53320") } });

        Assert.False(l1.AlreadyImported);
        Assert.Equal(1, l1.Inserted);
        Assert.Equal(1, l1.TotalRows);
        Assert.True(l2.AlreadyImported);
        Assert.Equal(l1.ContentHash, l2.ContentHash);
        Assert.Equal(1, bo.Gia.SoLanChen);
        Assert.Single(bo.Gia.TatCa);
        Assert.Equal(1, bo.Guard.SoLanXuLy);
    }

    [Fact]
    public async Task Import_noi_dung_khac_nhung_trung_khoa_hieu_luc_bi_BO_QUA_khong_ghi_de()
    {
        using var bo = BoNhap(out _);
        await bo.Dung().ImportRatesAsync(new ImportShippingRatesDto { ProviderCode = "ghn", Rows = new List<ImportShippingRateRowDto> { Dong(fee: 25000m) } });

        var l2 = await bo.Dung().ImportRatesAsync(new ImportShippingRatesDto { ProviderCode = "ghn", Rows = new List<ImportShippingRateRowDto> { Dong(fee: 30000m) } });

        Assert.False(l2.AlreadyImported);   // băm khác ⇒ chạy xử lý
        Assert.Equal(0, l2.Inserted);
        Assert.Equal(1, l2.SkippedExisting);
        Assert.Equal(1, bo.Gia.SoLanChen);
        Assert.Equal(25000m, Assert.Single(bo.Gia.TatCa).BaseFee);   // cấm sửa đè khung hiệu lực
    }

    [Fact]
    public async Task Import_dau_vao_sai_NEM_validation_0_ghi__dich_vu_khong_co_NEM_0_dong_ghi()
    {
        using var bo = BoNhap(out _);

        await Assert.ThrowsAsync<Volo.Abp.Validation.AbpValidationException>(() => bo.Dung().ImportRatesAsync(new ImportShippingRatesDto { ProviderCode = "ghn", Rows = new() }));
        await Assert.ThrowsAsync<Volo.Abp.Validation.AbpValidationException>(() => bo.Dung().ImportRatesAsync(new ImportShippingRatesDto { ProviderCode = "", Rows = new List<ImportShippingRateRowDto> { Dong() } }));
        await Assert.ThrowsAsync<Volo.Abp.Validation.AbpValidationException>(() => bo.Dung().ImportRatesAsync(new ImportShippingRatesDto { ProviderCode = "ghn", Rows = new List<ImportShippingRateRowDto> { Dong(svc: "KHONG-CO") } }));

        Assert.Equal(0, bo.Gia.SoLanChen);
    }

    // ═════════════════════════════════════ ShpCarrier.Reconfigure + metric (TC-80 phần đơn vị) ═════════════════════════════════════

    [Fact]
    public void Reconfigure_bao_doi_chi_khi_IsEnabled_hoac_AddressModel_doi_va_giu_ProviderCode()
    {
        var c = new ShpCarrier(Guid.NewGuid(), null, "ghn", "GHN", CarrierAddressModel.TwoLevel, "ghn");
        Assert.False(c.IsEnabled);

        Assert.False(c.Reconfigure("GHN Express", false, CarrierAddressModel.TwoLevel)); // chỉ đổi tên ⇒ không phải thay đổi cần audit
        Assert.Equal("GHN Express", c.DisplayName);
        Assert.True(c.Reconfigure(null, true, CarrierAddressModel.TwoLevel));
        Assert.True(c.IsEnabled);
        Assert.Equal("GHN Express", c.DisplayName); // null = giữ
        Assert.True(c.Reconfigure(null, true, CarrierAddressModel.ThreeLevel));
        Assert.Equal(CarrierAddressModel.ThreeLevel, c.AddressModel);
        Assert.Equal("ghn", c.ProviderCode);
        Assert.Throws<ArgumentOutOfRangeException>(() => c.Reconfigure(null, true, (CarrierAddressModel)99));
    }

    [Fact]
    public void TC80_Ba_counter_van_chuyen_nam_trong_All_co_ky_hieu_nhan_whitelist_va_co_dong_o_XC005_5_1()
    {
        var ten = new[]
        {
            eCommerceMetricNames.ShippingCarrierCallFailedTotal,
            eCommerceMetricNames.ShippingShipmentDuplicateIgnoredTotal,
            eCommerceMetricNames.ShippingFeeDiscrepancyTotal,
        };
        Assert.Equal(new[] { "shipping_carrier_call_failed_total", "shipping_shipment_duplicate_ignored_total", "shipping_fee_discrepancy_total" }, ten);

        var xc005 = File.ReadAllLines(Path.Combine(GocRepo(), "docs", "features", "cross-cutting", "XC-005-observability-log-metric.md"));
        foreach (var t in ten)
        {
            Assert.Contains(t, eCommerceMetricNames.All);
            Assert.True(eCommerceMetricNames.KyHieuMetric.ContainsKey(t));
            Assert.False(eCommerceMetricNames.ChuaCoNoiPhat.ContainsKey(t)); // có điểm phát thật (ShippingTelemetry), không khai nợ
            Assert.Contains(xc005, l => l.StartsWith($"| `{t}` |", StringComparison.Ordinal)); // XC-005 §5.1 có dòng
        }

        Assert.Contains(eCommerceMetricTags.Provider, eCommerceMetricTags.Allowed);
        Assert.Contains(eCommerceMetricTags.Reason, eCommerceMetricTags.Allowed);
    }

    [Theory]
    [InlineData(CarrierFailureKind.Transient, "transient")]
    [InlineData(CarrierFailureKind.Business, "business")]
    [InlineData(CarrierFailureKind.Configuration, "not_configured")]
    public void TC80_ShippingTelemetry_phat_dung_ten_va_nhan_va_metric_null_thi_im_lang(CarrierFailureKind kind, string reason)
    {
        using var m = new ThuMetric();

        ShippingTelemetry.CarrierCallFailed(m.Metrics, "ghn", kind);
        ShippingTelemetry.DuplicateIgnored(m.Metrics, "ghn");
        ShippingTelemetry.FeeDiscrepancy(m.Metrics, "ghn");

        var f = Assert.Single(m.Ghi, x => x.Ten == eCommerceMetricNames.ShippingCarrierCallFailedTotal);
        Assert.Equal(1, f.Gt);
        Assert.Equal("ghn", f.Nhan[eCommerceMetricTags.Provider]);
        Assert.Equal(reason, f.Nhan[eCommerceMetricTags.Reason]);
        Assert.Equal(2, f.Nhan.Count); // CHỈ provider + reason — cấm mã đơn/vận đơn (cardinality)
        Assert.Single(m.Ghi, x => x.Ten == eCommerceMetricNames.ShippingShipmentDuplicateIgnoredTotal && x.Nhan.Count == 1 && (string)x.Nhan[eCommerceMetricTags.Provider]! == "ghn");
        Assert.Single(m.Ghi, x => x.Ten == eCommerceMetricNames.ShippingFeeDiscrepancyTotal && x.Nhan.Count == 1 && (string)x.Nhan[eCommerceMetricTags.Provider]! == "ghn");

        // metric không đăng ký (null) ⇒ không ném — mất metric không được làm hỏng nghiệp vụ.
        ShippingTelemetry.CarrierCallFailed(null, "ghn", kind);
        ShippingTelemetry.DuplicateIgnored(null, "ghn");
        ShippingTelemetry.FeeDiscrepancy(null, "ghn");
        ShippingTelemetry.InvalidAddress(null, "ghn");
    }

    [Fact]
    public void TC83_InvalidAddress_phat_dung_nhan_va_IsInvalidAddressCode_chi_0102_0107()
    {
        using var m = new ThuMetric();
        ShippingTelemetry.InvalidAddress(m.Metrics, "ghn");
        Assert.Equal(1, m.Dem(eCommerceMetricNames.ShippingCarrierCallFailedTotal, "ghn", "invalid_address"));

        var codes = typeof(ShippingHubErrorCodes).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.IsLiteral).Select(f => (string)f.GetRawConstantValue()!).ToArray();
        Assert.Equal(
            new[] { ShippingHubErrorCodes.InvalidAddressForCarrier, ShippingHubErrorCodes.DonChuaCoDiaChiGiao }.OrderBy(x => x).ToArray(),
            codes.Where(ShippingTelemetry.IsInvalidAddressCode).OrderBy(x => x).ToArray());
        Assert.False(ShippingTelemetry.IsInvalidAddressCode(null));
    }

    private static string GocRepo()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
        {
            if (File.Exists(Path.Combine(d.FullName, "eCommerce.slnx")))
                return d.FullName;
        }

        throw new DirectoryNotFoundException("Không tìm thấy `eCommerce.slnx` — phép kiểm vô nghĩa.");
    }
}
