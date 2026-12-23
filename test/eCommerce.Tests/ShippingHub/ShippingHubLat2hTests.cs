using System.Diagnostics.Metrics;
using System.Text.RegularExpressions;
using eCommerce.Address;
using eCommerce.Address.Carrier;
using eCommerce.Kernel.Observability;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Messaging.Idempotency;
using eCommerce.Sales;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Carriers;
using eCommerce.ShippingHub.Shipments;
using eCommerce.Tests.AddressSync.HaTang;
using eCommerce.Tests.Pricing.HaTang;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Linq;
using Volo.Abp.Settings;
using Volo.Abp.Threading;
using Volo.Abp.Tracing;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-001` lát `W20-2h` ĐỢT 1 (phiên `N242`, vai `qa`) — ĐƠN VỊ (không DB/Host/Redis): <see cref="ShipmentSubmitRetryJob"/> (TC-73), gauge
/// `shipping_shipments_pending_submit` (TC-80 phần đơn vị), <see cref="ShipmentSubmitRetryWorker"/> (chu kỳ Setting, RunOnStart = true theo CHN-002/S10, đăng ký module).
/// 🔒 Dùng ĐÚNG lớp thật (job/pipeline/builder/entity/máy trạng thái/`ShipmentAttempts`/`ShippingTelemetry`); chỉ thay cổng ngoài (repo in-memory, UoW, khoá, guard,
/// bus, hãng, đơn, đo đạc) bằng bản giả KHÔNG "allow all". Phần cần PostgreSQL + Redis thật + HTTP để ở đợt 2.
/// 📌 Repo in-memory KHÔNG lọc tenant ⇒ mọi ca chạy ở host (tenant = null); cách ly tenant thật nằm ở integration (NFR-SHP-001-007).
/// </summary>
public class ShippingHubLat2hTests
{
    private const string Ghn = "ghn";
    private const string MaTrk = "GHN-TRK-2H";
    private static readonly DateTime Moc = new(2026, 12, 13, 8, 0, 0, DateTimeKind.Utc);

    // ═════════════════════════════════════ hạ tầng giả ═════════════════════════════════════

    private sealed class OptionsGia(ShippingHubOptions v) : IOptionsMonitor<ShippingHubOptions>
    {
        public ShippingHubOptions CurrentValue => v;
        public ShippingHubOptions Get(string? name) => v;
        public IDisposable? OnChange(Action<ShippingHubOptions, string?> listener) => null;
    }

    private sealed class DonGia : IOrderShippingDirectory
    {
        public int SoLanGoi;
        public Func<Guid, OrderShippingSourceDto?> Tra { get; set; } = id => Don(id);
        public Exception? Nem { get; set; }

        public Task<OrderShippingSourceDto?> GetAsync(Guid orderId, CancellationToken ct = default)
        {
            Interlocked.Increment(ref SoLanGoi);
            return Nem is not null ? Task.FromException<OrderShippingSourceDto?>(Nem) : Task.FromResult(Tra(orderId));
        }
    }

    private sealed class CuaMaGia : ICarrierAddressCodeDirectory
    {
        public int SoLanGoi;
        public bool Nem { get; set; }

        public Task<CarrierAddressCodeResultDto> ResolveCarrierAddressCodeByCodeAsync(ResolveCarrierAddressCodeByCodeRequest request, CancellationToken ct = default)
        {
            Interlocked.Increment(ref SoLanGoi);
            if (Nem)
                throw new BusinessException("eCommerce:Address:0001"); // builder bọc thành 0102 + InnerErrorCode (D-110, D-131)
            var id = Guid.NewGuid();
            var mapping = new CarrierAddressMappingContractDto(id, request.CarrierCode, request.Level.ToString(), $"H{request.Level}-{request.Code}", $"Ten-{request.Code}", id, 1, 1, Moc);
            return Task.FromResult(new CarrierAddressCodeResultDto(mapping, new AdministrativeUnitContractDto(id, request.SchemaVersion, request.Level, request.Code, "n", null, true)));
        }
    }

    private sealed class ProviderGia : IShippingCarrierProvider
    {
        public Func<CarrierCreateShipmentRequest, CarrierCreateShipmentResult> Tao { get; set; } = _ => Thanh();
        public List<CarrierCreateShipmentRequest> DaTao { get; } = new();
        public int SoLanTao => DaTao.Count;
        public string ProviderCode => Ghn;
        public CarrierAddressModel SupportedAddressModel => CarrierAddressModel.Both;

        public Task<CarrierFeeResult> GetFeeAsync(CarrierFeeRequest request, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<CarrierCreateShipmentResult> CreateShipmentAsync(CarrierCreateShipmentRequest request, CancellationToken ct = default)
        {
            DaTao.Add(request);
            return Task.FromResult(Tao(request));
        }

        public Task<CarrierCancelResult> CancelShipmentAsync(CarrierCancelRequest request, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class LookupGia : IShippingCarrierLookup
    {
        public string ProviderCode => Ghn;
        public List<string> DaTra { get; } = new();
        public Func<string, CarrierLookupResult> Tra { get; set; } = _ => CarrierLookupResult.NotFound();

        public Task<CarrierLookupResult> LookupByClientOrderCodeAsync(string clientOrderCode, CancellationToken ct = default)
        {
            DaTra.Add(clientOrderCode);
            return Task.FromResult(Tra(clientOrderCode));
        }
    }

    private sealed class CongGia(IShippingCarrierProvider p, IShippingCarrierLookup? lookup) : IShippingCarrierProviderFactory
    {
        public IShippingCarrierProvider Get(string providerCode) => p;
        public bool IsSupported(string providerCode) => string.Equals(providerCode, Ghn, StringComparison.OrdinalIgnoreCase);
        public IShippingCarrierLookup? TryGetLookup(string providerCode) => lookup;
    }

    private sealed class CorrGia : ICorrelationIdProvider
    {
        public string? Get() => "corr-2h";
        public IDisposable Change(string? correlationId) => new Khong();
        private sealed class Khong : IDisposable { public void Dispose() { } }
    }

    private sealed class GuardGia : IIdempotencyGuard
    {
        private readonly Dictionary<string, string?> _luu = new(StringComparer.Ordinal);
        public List<string> Khoa { get; } = new();

        public async Task<IdempotencyOutcome> ThucThiAsync(IdempotencyKey key, string? payloadJson, Func<CancellationToken, Task<string?>> xuLy, CancellationToken cancellationToken = default)
        {
            var k = $"{key.Scope}|{key.Value}";
            Khoa.Add(k);
            if (_luu.TryGetValue(k, out var cu))
                return new IdempotencyOutcome(IdempotencyOutcomeKind.TraVeKetQuaCu, cu);

            var kq = await xuLy(cancellationToken);
            _luu[k] = kq;
            return new IdempotencyOutcome(IdempotencyOutcomeKind.DaThucThi, kq);
        }
    }

    /// <summary>`ISettingProvider` giả: ghi đè theo tên; <see cref="NemKhiDoc"/> ép ném (để làm hỏng bước đếm của job).</summary>
    private sealed class SettingJobGia : ISettingProvider
    {
        public Dictionary<string, string?> GiaTri { get; } = new(StringComparer.Ordinal);
        public Func<string, bool>? NemKhiDoc { get; set; }

        public Task<string?> GetOrNullAsync(string name)
        {
            if (NemKhiDoc?.Invoke(name) == true)
                return Task.FromException<string?>(new InvalidOperationException("Setting hỏng (giả lập)."));
            return Task.FromResult(GiaTri.TryGetValue(name, out var v) ? v : null);
        }

        public Task<List<SettingValue>> GetAllAsync(string[] names) => throw new NotSupportedException();
        public Task<List<SettingValue>> GetAllAsync() => throw new NotSupportedException();
    }

    /// <summary>Gom điểm đo counter + đọc gauge (`RecordObservableInstruments`).</summary>
    private sealed class ThuMetric : IDisposable
    {
        private readonly Meter _meter = new("test-shp-2h-" + Guid.NewGuid().ToString("N"));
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

        public long Dem(string ten) => Ghi.Where(x => x.Ten == ten).Sum(x => x.Gt);

        public long Dem(string ten, string provider, string reason)
            => Ghi.Where(x => x.Ten == ten && Equals(x.Nhan[eCommerceMetricTags.Provider], provider) && Equals(x.Nhan[eCommerceMetricTags.Reason], reason)).Sum(x => x.Gt);

        public long DemLockSkipped(string module)
            => Ghi.Where(x => x.Ten == eCommerceMetricNames.LockSkippedTotal && Equals(x.Nhan[eCommerceMetricTags.Module], module)).Sum(x => x.Gt);

        /// <summary>Đọc giá trị gauge hiện tại (một điểm đo, không nhãn).</summary>
        public long DocGauge()
        {
            Ghi.RemoveAll(x => x.Ten == eCommerceMetricNames.ShippingShipmentsPendingSubmit);
            _listener.RecordObservableInstruments();
            var g = Ghi.Where(x => x.Ten == eCommerceMetricNames.ShippingShipmentsPendingSubmit).ToList();
            var diem = Assert.Single(g);
            Assert.Empty(diem.Nhan); // BR-009: gauge KHÔNG nhãn
            return diem.Gt;
        }

        public void Dispose()
        {
            _listener.Dispose();
            _meter.Dispose();
        }
    }

    private static ShippingHubOptions OptionsDu()
    {
        var p = new ShippingHubProviderOptions
        {
            Enabled = true,
            AddressModel = CarrierAddressModel.TwoLevel,
            BaseUrl = "https://ghn.invalid",
            ApiToken = "tok-bi-mat-qa",
            ShopId = "123",
            FromAddress = new ShippingHubFromAddressOptions { Name = "Kho", Phone = "0900000000", AddressLine = "1 Kho", SchemaVersion = 1, ProvinceCode = "KP", DistrictCode = "KD", WardCode = "KX" },
        };
        return new ShippingHubOptions { Providers = { [Ghn] = p } };
    }

    private static OrderShippingSourceDto Don(Guid? id = null)
        => new(id ?? Guid.NewGuid(), "DH-2H", "pos", "VND", 150000m, 1200, new List<OrderShippingLineDto> { new("SKU-A", 2m, 500) }, null);

    private static CarrierCreateShipmentResult Thanh(bool daCo = false)
        => new(true, daCo, MaTrk, 21000m, "VND", null, null, null, CarrierFailureKind.None, null);

    private static CarrierCreateShipmentResult TamLoi()
        => new(false, false, null, null, null, null, null, ShippingHubErrorCodes.CarrierRejected, CarrierFailureKind.Transient, "Hãng tạm lỗi.");

    private static void Dat(object o, string thuocTinh, object? giaTri)
        => o.GetType().GetProperty(thuocTinh, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)!.SetValue(o, giaTri);

    /// <summary>Bộ job dựng bằng LỚP THẬT <see cref="ShipmentSubmitRetryJob"/> + cổng ngoài giả.</summary>
    private sealed class Bo : IDisposable
    {
        public RepoGia<Shipment> Ships { get; } = new();
        public RepoGia<ShipmentCreateAttempt> Attempts { get; } = new();
        public RepoGia<ShpCarrier> Hangs { get; } = new();
        public ProviderGia Provider { get; } = new();
        public LookupGia? Lookup { get; set; }
        public DonGia Dons { get; } = new();
        public CuaMaGia Cua { get; } = new();
        public KhoaLoy Khoa { get; } = new();
        public GuardGia Guard { get; } = new();
        public EventBusGia Bus { get; } = new();
        public UowManagerLoy Uow { get; } = new();
        public TenantDiaChiCoChange Tenant { get; } = new();
        public SettingJobGia Settings { get; } = new();
        public DongHoDiaChiGia Dong { get; } = new(Moc);
        public LogGhi<ShipmentSubmitRetryJob> Log { get; } = new();
        public ThuMetric Do { get; } = new();
        public ShippingHubOptions Options { get; set; } = OptionsDu();
        public ShipmentSubmitRetryJob Job { get; private set; } = null!;

        public Bo(bool coHang = true, bool lookup = false)
        {
            if (coHang)
                Hangs.Them(new ShpCarrier(Guid.NewGuid(), null, Ghn, "GHN", CarrierAddressModel.TwoLevel, Ghn, isEnabled: true));
            if (lookup)
                Lookup = new LookupGia();
        }

        public ShipmentSubmitRetryJob Dung()
        {
            var sc = new ServiceCollection();
            sc.AddOptions<AbpDataFilterOptions>();
            sc.AddSingleton(typeof(IDataFilter<>), typeof(DataFilter<>));
            var dataFilter = new DataFilter(sc.BuildServiceProvider());

            Job = new ShipmentSubmitRetryJob(
                Ships, Attempts, Hangs, Dons, new ShipmentRequestBuilder(Cua), new CongGia(Provider, Lookup), new OptionsGia(Options),
                Khoa, Guard, Bus, new CorrGia(), Uow, Tenant, dataFilter,
                new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()), Settings, Dong, new GuidLoy(), Log, Do.Metrics);
            return Job;
        }

        public Shipment ThemDraft(Guid? orderId = null, int? canNang = 1200, decimal? uocTinh = null)
        {
            var oid = orderId ?? Guid.NewGuid();
            var giao = new ShipmentDeliverySnapshot("Nguyen Van A", "0911111111", 1, "T01", "H01", "X01", "Tinh", "Huyen", "Xa", "5 Duong", "5 Duong, Xa, Tinh");
            var s = new Shipment(Guid.NewGuid(), null, oid, "DH-2H", 1, "pos", Ghn, ShipmentCodes.TaoClientOrderCode(oid, 1), 150000m, "VND", Moc.AddHours(-2), canNang, uocTinh, giao);
            Ships.Them(s);
            return s;
        }

        /// <summary>`SubmitFailed` với `SubmitAttemptCount` = <paramref name="soLan"/> (1 ⇒ qua đường thật Draft → Submitting → SubmitFailed; lớn hơn ⇒ đặt thẳng).</summary>
        public Shipment ThemSubmitFailed(int soLan = 1, Guid? orderId = null, decimal? uocTinh = null)
        {
            var s = ThemDraft(orderId, uocTinh: uocTinh);
            s.ApplyCreateSubmitting(ShipmentStatus.Draft, 5);
            s.ApplyCreateFailed(ShippingHubErrorCodes.CarrierRejected, "tam loi");
            if (soLan != 1)
                Dat(s, nameof(Shipment.SubmitAttemptCount), soLan);
            return s;
        }

        /// <summary>`Submitting` bắt đầu cách <paramref name="phutTruoc"/> phút so với đồng hồ giả (mốc = `CreatedAtUtc`, không có attempt).</summary>
        public Shipment ThemSubmitting(int phutTruoc)
        {
            var s = ThemDraft();
            Dat(s, nameof(Shipment.CreatedAtUtc), Moc.AddMinutes(-phutTruoc));
            s.ApplyCreateSubmitting(ShipmentStatus.Draft, 5);
            return s;
        }

        public void ThemAttempt(Shipment s, ShipmentAttemptResult kq, int attemptNo, string? maLoi = null)
            => Attempts.Them(new ShipmentCreateAttempt(Guid.NewGuid(), null, s.Id, attemptNo, s.ClientOrderCode, kq, null, kq == ShipmentAttemptResult.Created ? null : maLoi ?? ShippingHubErrorCodes.CarrierRejected,
                null, new string('a', 64), 10, "corr", Moc.AddMinutes(-90)));

        public bool CoLog(LogLevel muc, string dauVet) => Log.Dong.Any(d => d.Muc == muc && d.NoiDung.Contains(dauVet, StringComparison.Ordinal));

        public void Dispose() => Do.Dispose();
    }

    // ═════════════════════════════════════ TC-73 — job thử lại đường chính ═════════════════════════════════════

    [Fact]
    public async Task TC73a_D521_1_Job_dung_request_cho_SubmitFailed_duoi_tran__Note_null__tao_Created_tang_dem_1_lan__khoa_dung_ten()
    {
        using var bo = new Bo();
        var s = bo.ThemSubmitFailed();
        var loi = await bo.Dung().ChayAsync();

        Assert.Equal(0, loi);
        var request = Assert.Single(bo.Provider.DaTao);
        Assert.Null(request.Note);                                   // D-521 (1): note = null (KHÔNG chép ghi chú đơn)
        Assert.Equal(s.ClientOrderCode, request.ClientOrderCode);
        Assert.Equal(ShipmentStatus.Created, s.Status);
        Assert.Equal(MaTrk, s.ProviderTrackingCode);
        Assert.Equal(2, s.SubmitAttemptCount);                       // 1 (lần đầu) + 1 (job)
        var a = Assert.Single(bo.Attempts.TatCa);
        Assert.Equal(ShipmentAttemptResult.Created, a.Result);
        Assert.Equal(2, a.AttemptNo);
        Assert.Single(bo.Bus.DaPhat);                                // ETO Created qua outbox
        Assert.Contains(ShippingHubLockKeys.SubmitRetry(null), bo.Khoa.DaXin.Select(x => x.Ten));
        Assert.Contains(ShippingHubLockKeys.ShipmentCreate(null, s.OrderId), bo.Khoa.DaXin.Select(x => x.Ten));
        Assert.Equal(0, bo.Khoa.TongSoLanNha - bo.Khoa.TayGiu.Sum(h => h.SoLanNha));  // mọi tay giữ đều đã nhả
        Assert.Equal(new Guid?[] { null }, bo.Tenant.LichSuChange);  // Change(null) đúng một lần cho host
    }

    [Theory]
    [InlineData(38500, 1)]  // lệch: ước tính 37000 ≠ hãng 38500 ⇒ metric +1
    [InlineData(37000, 0)]  // đối chứng: bằng nhau ⇒ +0
    public async Task TC85_BR009_E8_o_duong_job__SubmitFailed_co_uoc_tinh_37000__Created_phi_hang_ghi_nhan_uoc_tinh_giu_nguyen__metric_lech_phi(int phiHang, int metricMong)
    {
        using var bo = new Bo();
        var s = bo.ThemSubmitFailed(uocTinh: 37000m);
        bo.Provider.Tao = _ => new CarrierCreateShipmentResult(true, false, MaTrk, phiHang, "VND", null, null, null, CarrierFailureKind.None, null);

        var loi = await bo.Dung().ChayAsync();

        Assert.Equal(0, loi);
        Assert.Equal(ShipmentStatus.Created, s.Status);                 // KHÔNG ném khi lệch (vận đơn đã tạo thật)
        Assert.Equal((decimal?)phiHang, s.ShippingFee);                          // số CHỐT = số của hãng
        Assert.Equal(37000m, s.EstimatedShippingFee);                   // ước tính KHÔNG bị ghi đè
        Assert.Equal(metricMong, bo.Do.Ghi.Where(x => x.Ten == eCommerceMetricNames.ShippingFeeDiscrepancyTotal && Equals(x.Nhan[eCommerceMetricTags.Provider], Ghn)).Sum(x => x.Gt));
    }

    [Fact]
    public async Task TC73b_D131_4_Don_null__giu_SubmitFailed__dem_khong_doi__0_attempt__0_loi_goi_hang__log_Warning()
    {
        using var bo = new Bo();
        var s = bo.ThemSubmitFailed();
        bo.Dons.Tra = _ => null;

        var loi = await bo.Dung().ChayAsync();

        Assert.Equal(0, loi);
        Assert.Equal(1, bo.Dons.SoLanGoi);
        Assert.Equal(ShipmentStatus.SubmitFailed, s.Status);
        Assert.Equal(1, s.SubmitAttemptCount);
        Assert.Empty(bo.Attempts.TatCa);
        Assert.Equal(0, bo.Provider.SoLanTao);
        Assert.True(bo.CoLog(LogLevel.Warning, "[SHP-RETRY-DON]"));
        Assert.Empty(bo.Bus.DaPhat);
    }

    [Fact]
    public async Task TC73c_D131_4_Doc_don_NEM__giu_SubmitFailed__dem_khong_doi__0_attempt__0_loi_goi_hang__log_Warning__job_khong_nem_ra_vong_lap()
    {
        using var bo = new Bo();
        var s1 = bo.ThemSubmitFailed();
        var s2 = bo.ThemSubmitFailed();
        bo.Dons.Nem = new InvalidOperationException("Sales sập (giả lập)");

        var loi = await bo.Dung().ChayAsync();              // KHÔNG ném

        Assert.Equal(0, loi);                               // lỗi một vận đơn không làm tenant lỗi
        Assert.Equal(2, bo.Dons.SoLanGoi);                  // vận đơn thứ hai vẫn được xét (vòng lặp không đứt)
        Assert.All(new[] { s1, s2 }, s =>
        {
            Assert.Equal(ShipmentStatus.SubmitFailed, s.Status);
            Assert.Equal(1, s.SubmitAttemptCount);
        });
        Assert.Empty(bo.Attempts.TatCa);
        Assert.Equal(0, bo.Provider.SoLanTao);
        Assert.Contains(bo.Log.Dong, d => d.Muc == LogLevel.Warning && d.Loi is InvalidOperationException && d.NoiDung.Contains("[SHP-RETRY-DON]", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TC73_Hang_that_bai_tam_thoi__SubmitFailed_lai__attempt_Transient__metric_transient__dem_tang()
    {
        using var bo = new Bo();
        var s = bo.ThemSubmitFailed();
        bo.Provider.Tao = _ => TamLoi();

        await bo.Dung().ChayAsync();

        Assert.Equal(1, bo.Provider.SoLanTao);
        Assert.Equal(ShipmentStatus.SubmitFailed, s.Status);
        Assert.Equal(2, s.SubmitAttemptCount);
        Assert.Equal(ShipmentAttemptResult.TransientFailure, Assert.Single(bo.Attempts.TatCa).Result);
        Assert.Equal(1, bo.Do.Dem(eCommerceMetricNames.ShippingCarrierCallFailedTotal, Ghn, "transient"));
    }

    [Fact]
    public async Task TC73_hang_chua_san_sang__0101__giu_SubmitFailed__0_goi_hang__metric_not_configured()
    {
        using var bo = new Bo(coHang: false);
        var s = bo.ThemSubmitFailed();

        await bo.Dung().ChayAsync();

        Assert.Equal(0, bo.Provider.SoLanTao);
        Assert.Equal(ShipmentStatus.SubmitFailed, s.Status);
        Assert.Equal(1, s.SubmitAttemptCount);
        Assert.Empty(bo.Attempts.TatCa);
        Assert.Equal(0, bo.Dons.SoLanGoi);
        Assert.Equal(1, bo.Do.Dem(eCommerceMetricNames.ShippingCarrierCallFailedTotal, Ghn, "not_configured"));
    }

    // ═════════════════════════════════════ chọn vận đơn: trần · lọc thô · D-511 ═════════════════════════════════════

    [Fact]
    public async Task TC73_Vuot_tran_0104__khong_nhat__0_loi_goi_hang__khong_doi_trang_thai__log_Warning_VUOT_TRAN()
    {
        using var bo = new Bo();
        var s = bo.ThemSubmitFailed(soLan: ShippingHubSettingNames.Defaults.MaxSubmitAttempts);

        await bo.Dung().ChayAsync();

        Assert.Equal(0, bo.Provider.SoLanTao);
        Assert.Equal(0, bo.Dons.SoLanGoi);
        Assert.Equal(ShipmentStatus.SubmitFailed, s.Status);
        Assert.Equal(ShippingHubSettingNames.Defaults.MaxSubmitAttempts, s.SubmitAttemptCount);
        Assert.Empty(bo.Attempts.TatCa);
        Assert.Contains(bo.Log.Dong, d => d.Muc == LogLevel.Warning && d.NoiDung.Contains("[SHP-RETRY-VUOT-TRAN]", StringComparison.Ordinal)
                                          && d.NoiDung.Contains(ShippingHubErrorCodes.SubmitAttemptsExceeded, StringComparison.Ordinal));
    }

    [Fact]
    public async Task TC73_Duoi_tran_1_don_va_tran_1_don__chi_don_duoi_tran_duoc_goi_hang()
    {
        using var bo = new Bo();
        var duoi = bo.ThemSubmitFailed(soLan: 4);
        var tran = bo.ThemSubmitFailed(soLan: 5);

        await bo.Dung().ChayAsync();

        var request = Assert.Single(bo.Provider.DaTao);
        Assert.Equal(duoi.ClientOrderCode, request.ClientOrderCode);
        Assert.Equal(ShipmentStatus.Created, duoi.Status);
        Assert.Equal(ShipmentStatus.SubmitFailed, tran.Status);
        Assert.Equal(5, tran.SubmitAttemptCount);
    }

    [Fact]
    public async Task TC73_Loc_tho_chi_SubmitFailed_va_Submitting__Draft_Created_Cancelled_PickedUp_khong_bi_dong_toi()
    {
        using var bo = new Bo(lookup: true);
        var draft = bo.ThemDraft();
        var created = bo.ThemDraft();
        Dat(created, nameof(Shipment.Status), ShipmentStatus.Created);
        var cancelled = bo.ThemDraft();
        Dat(cancelled, nameof(Shipment.Status), ShipmentStatus.Cancelled);
        var pickedUp = bo.ThemDraft();
        Dat(pickedUp, nameof(Shipment.Status), ShipmentStatus.PickedUp);
        var submitFailed = bo.ThemSubmitFailed();

        await bo.Dung().ChayAsync();

        var request = Assert.Single(bo.Provider.DaTao);              // đúng 1 lời gọi: cho SubmitFailed
        Assert.Equal(submitFailed.ClientOrderCode, request.ClientOrderCode);
        Assert.Equal(ShipmentStatus.Draft, draft.Status);            // Q15 D-114: Draft KHÔNG bao giờ được job nhặt
        Assert.Equal(0, draft.SubmitAttemptCount);
        Assert.Equal(ShipmentStatus.Created, created.Status);
        Assert.Equal(ShipmentStatus.Cancelled, cancelled.Status);
        Assert.Equal(ShipmentStatus.PickedUp, pickedUp.Status);
        Assert.Empty(bo.Lookup!.DaTra);
        Assert.Equal(1, bo.Dons.SoLanGoi);
    }

    [Fact]
    public async Task TC73_D511_a_Moi_attempt_Rejected_duoi_tran_KHONG_duoc_nhat__vi_tu_JobDuocNhat_a_phay_loc_ChacChanHangChuaTao()
    {
        using var bo = new Bo();
        var s = bo.ThemSubmitFailed();
        bo.ThemAttempt(s, ShipmentAttemptResult.Rejected, 1);
        Assert.True(ShipmentAttempts.ChacChanHangChuaTao([ShipmentAttemptResult.Rejected]));           // đối chứng: hàm (1) nói "chắc chắn chưa tạo"
        Assert.False(ShipmentAttempts.JobDuocNhat(s.Status, s.SubmitAttemptCount, 5, [ShipmentAttemptResult.Rejected])); // (a′): vị từ LOẠI vận đơn này

        await bo.Dung().ChayAsync();

        Assert.Equal(0, bo.Provider.SoLanTao);                       // job đi qua JobDuocNhat (quyết định ở MỘT chỗ), không tự lọc Rejected
        Assert.Equal(ShipmentStatus.SubmitFailed, s.Status);
        Assert.Equal(1, s.SubmitAttemptCount);
        Assert.Single(bo.Attempts.TatCa);
    }

    // ═════════════════════════════ TC-96 / TC-98 (b)(c) — D-511 (a′) / D-555 ① / D-559 (W20-p, N262) ═════════════════════════════

    private const string DauToanRejected = "[SHP-RETRY-TOAN-REJECTED]";
    private const string DauVuotTran = "[SHP-RETRY-VUOT-TRAN]";

    [Theory]
    [InlineData(1)]   // dưới trần (TC-96 chính)
    [InlineData(5)]   // ĐÃ vượt trần (count = MaxSubmitAttempts) mà vẫn toàn Rejected ⇒ cũng Information (P3 #62 của docreview, D-559)
    public async Task TC96_BR028_BR013_D559_Toan_Rejected__job_KHONG_nhat__0_loi_goi_hang__0_doc_don__0_cua_ma__dem_khong_doi__log_Information_TOAN_REJECTED__khong_VUOT_TRAN__khong_0104__khong_Warning(int soLan)
    {
        using var bo = new Bo();
        var s = bo.ThemSubmitFailed(soLan: soLan);
        bo.ThemAttempt(s, ShipmentAttemptResult.Rejected, 1, "eCommerce:Shipping:0102");
        bo.Cua.Nem = true;                                            // nếu job dựng request cho vận đơn này ⇒ cửa mã NÉM (và đếm)

        var loi = await bo.Dung().ChayAsync();

        Assert.Equal(0, loi);
        Assert.Equal(0, bo.Provider.SoLanTao);                       // 0 lời gọi provider
        Assert.Equal(0, bo.Dons.SoLanGoi);                           // KHÔNG đọc đơn
        Assert.Equal(0, bo.Cua.SoLanGoi);                            // KHÔNG dựng request (cửa mã không bị gọi)
        Assert.Equal(ShipmentStatus.SubmitFailed, s.Status);
        Assert.Equal(soLan, s.SubmitAttemptCount);                   // đếm không đổi
        Assert.Single(bo.Attempts.TatCa);                            // 0 attempt mới
        Assert.DoesNotContain(ShippingHubLockKeys.ShipmentCreate(null, s.OrderId), bo.Khoa.DaXin.Select(x => x.Ten)); // không vào ThuLaiAsync (không xin khoá vận đơn)
        Assert.DoesNotContain(bo.Log.Dong, d => d.Muc >= LogLevel.Warning);                                       // 0 Warning/Error của job (kể cả [SHP-RETRY-REQUEST])
        Assert.Equal(0, bo.Do.DocGauge());                           // gauge KHÔNG đếm vận đơn này

        // D-559 (nhãn log): ≥ 1 Information chứa dấu vết mới; 0 dòng (mọi mức) chứa dấu vết vượt trần hoặc mã 0104.
        var thongTin = bo.Log.Dong.Where(d => d.Muc == LogLevel.Information && d.NoiDung.Contains(DauToanRejected, StringComparison.Ordinal)).ToList();
        Assert.NotEmpty(thongTin);
        Assert.Contains(thongTin, d => d.NoiDung.Contains(s.Id.ToString(), StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(bo.Log.Dong, d => d.NoiDung.Contains(DauVuotTran, StringComparison.Ordinal));
        Assert.DoesNotContain(bo.Log.Dong, d => d.NoiDung.Contains(ShippingHubErrorCodes.SubmitAttemptsExceeded, StringComparison.Ordinal));
    }

    [Fact]
    public async Task TC96_doi_chung_BR028_cung_fixture_nhung_attempt_TransientFailure__job_NHAT__1_loi_goi_hang__dem_2__0_log_TOAN_REJECTED()
    {
        using var bo = new Bo();
        var s = bo.ThemSubmitFailed();
        bo.ThemAttempt(s, ShipmentAttemptResult.TransientFailure, 1, "eCommerce:Shipping:0113");

        await bo.Dung().ChayAsync();

        Assert.Equal(1, bo.Provider.SoLanTao);
        Assert.Equal(1, bo.Dons.SoLanGoi);
        Assert.Equal(2, s.SubmitAttemptCount);
        Assert.Equal(ShipmentStatus.Created, s.Status);
        Assert.DoesNotContain(bo.Log.Dong, d => d.NoiDung.Contains(DauToanRejected, StringComparison.Ordinal));
    }

    [Fact]
    public async Task TC96_nhanh_con_lai_BR013__vuot_tran_lich_su_lan_KHONG_toan_Rejected__giu_Warning_VUOT_TRAN_kem_0104_va_0_log_TOAN_REJECTED()
    {
        using var bo = new Bo();
        var s = bo.ThemSubmitFailed(soLan: ShippingHubSettingNames.Defaults.MaxSubmitAttempts);
        bo.ThemAttempt(s, ShipmentAttemptResult.TransientFailure, 1, "eCommerce:Shipping:0113");
        bo.ThemAttempt(s, ShipmentAttemptResult.Rejected, 2, "eCommerce:Shipping:0102");

        await bo.Dung().ChayAsync();

        Assert.Equal(0, bo.Provider.SoLanTao);
        Assert.Equal(ShippingHubSettingNames.Defaults.MaxSubmitAttempts, s.SubmitAttemptCount);
        Assert.Contains(bo.Log.Dong, d => d.Muc == LogLevel.Warning && d.NoiDung.Contains(DauVuotTran, StringComparison.Ordinal)
                                          && d.NoiDung.Contains(ShippingHubErrorCodes.SubmitAttemptsExceeded, StringComparison.Ordinal));
        Assert.DoesNotContain(bo.Log.Dong, d => d.NoiDung.Contains(DauToanRejected, StringComparison.Ordinal));
    }

    [Fact]
    public async Task TC98_b_BR028_BR027_Lich_su_lan_Transient_roi_Rejected_duoi_tran__job_VAN_nhat__1_loi_goi_hang_Transient__dem_3__them_1_attempt__0_log_TOAN_REJECTED()
    {
        using var bo = new Bo();
        var s = bo.ThemSubmitFailed(soLan: 2);
        bo.ThemAttempt(s, ShipmentAttemptResult.TransientFailure, 1, "eCommerce:Shipping:0113");
        bo.ThemAttempt(s, ShipmentAttemptResult.Rejected, 2, "eCommerce:Shipping:0101");
        bo.Provider.Tao = _ => TamLoi();
        Assert.False(ShipmentAttempts.ChacChanHangChuaTao([ShipmentAttemptResult.TransientFailure, ShipmentAttemptResult.Rejected])); // đối chứng: KHÔNG xét "attempt cuối"

        await bo.Dung().ChayAsync();

        Assert.Equal(1, bo.Provider.SoLanTao);                       // job NHẶT
        Assert.Equal(3, s.SubmitAttemptCount);
        Assert.Equal(3, bo.Attempts.TatCa.Count);                    // thêm đúng 1 attempt
        Assert.Equal(ShipmentAttemptResult.TransientFailure, bo.Attempts.TatCa.Single(a => a.AttemptNo == 3).Result);
        Assert.DoesNotContain(bo.Log.Dong, d => d.NoiDung.Contains(DauToanRejected, StringComparison.Ordinal));
    }

    [Fact]
    public async Task TC98_c_BR028_D131_4_Lich_su_lan_dung_request_loi_o_job__giu_SubmitFailed__dem_2__0_attempt_moi__0_loi_goi_hang__log_Warning_REQUEST()
    {
        using var bo = new Bo();
        var s = bo.ThemSubmitFailed(soLan: 2);
        bo.ThemAttempt(s, ShipmentAttemptResult.TransientFailure, 1, "eCommerce:Shipping:0113");
        bo.ThemAttempt(s, ShipmentAttemptResult.Rejected, 2, "eCommerce:Shipping:0101");
        bo.Cua.Nem = true;                                            // cửa mã NÉM khi job dựng request

        var loi = await bo.Dung().ChayAsync();

        Assert.Equal(0, loi);
        Assert.Equal(1, bo.Dons.SoLanGoi);                           // job NHẶT ⇒ đã đọc đơn
        Assert.True(bo.Cua.SoLanGoi >= 1);                           // và đã đi tới dựng request (điểm đo có tồn tại)
        Assert.Equal(0, bo.Provider.SoLanTao);
        Assert.Equal(ShipmentStatus.SubmitFailed, s.Status);
        Assert.Equal(2, s.SubmitAttemptCount);
        Assert.Equal(2, bo.Attempts.TatCa.Count);                    // 0 attempt mới
        Assert.True(bo.CoLog(LogLevel.Warning, "[SHP-RETRY-REQUEST]"));
        Assert.DoesNotContain(bo.Log.Dong, d => d.NoiDung.Contains(DauToanRejected, StringComparison.Ordinal));
    }

    [Fact]
    public async Task TC73_Tran_100_van_don_moi_nhip__vuot_phan_con_lai_de_nhip_sau()
    {
        using var bo = new Bo();
        for (var i = 0; i < ShipmentSubmitRetryJob.MaxThuLaiMoiNhip + 1; i++)
            bo.ThemSubmitFailed();

        await bo.Dung().ChayAsync();

        Assert.Equal(ShipmentSubmitRetryJob.MaxThuLaiMoiNhip, bo.Provider.SoLanTao);
        Assert.Equal(1, bo.Ships.TatCa.Count(x => x.Status == ShipmentStatus.SubmitFailed));
        Assert.Equal(ShipmentSubmitRetryJob.MaxThuLaiMoiNhip + 1, bo.Do.DocGauge());   // gauge đếm TRƯỚC khi xử lý ⇒ 101 (phần dư vẫn "đang chờ")
    }

    // ═════════════════════════════════════ khoá SkipIfBusy ═════════════════════════════════════

    [Fact]
    public async Task TC73_Khoa_tenant_ban__bo_qua_nhip__0_goi_hang__lock_skipped_module_shipping__log_SKIP__gauge_van_co_so()
    {
        using var bo = new Bo();
        var s = bo.ThemSubmitFailed();
        bo.Khoa.BanTheoTen.Add(ShippingHubLockKeys.SubmitRetry(null));

        var loi = await bo.Dung().ChayAsync();

        Assert.Equal(0, loi);
        Assert.Equal(0, bo.Provider.SoLanTao);
        Assert.Equal(0, bo.Dons.SoLanGoi);
        Assert.Equal(ShipmentStatus.SubmitFailed, s.Status);
        Assert.Equal(1, s.SubmitAttemptCount);
        Assert.Equal(1, bo.Do.DemLockSkipped("shipping"));
        Assert.Equal(0, bo.Do.DemLockSkipped("loyalty"));
        Assert.True(bo.CoLog(LogLevel.Warning, "[SHP-RETRY-SKIP]"));
        Assert.Empty(bo.Guard.Khoa);                                 // chưa tới guard idempotency
        Assert.Equal(1, bo.Do.DocGauge());                           // đếm TRƯỚC khoá ⇒ nhịp bị bỏ vẫn có số
    }

    [Fact]
    public async Task TC73_Khoa_shipment_create_ban__bo_qua_dung_van_don_do__van_don_kia_van_chay__lock_skipped_1()
    {
        using var bo = new Bo();
        var ban = bo.ThemSubmitFailed();
        var ranh = bo.ThemSubmitFailed();
        bo.Khoa.BanTheoTen.Add(ShippingHubLockKeys.ShipmentCreate(null, ban.OrderId));

        await bo.Dung().ChayAsync();

        var request = Assert.Single(bo.Provider.DaTao);
        Assert.Equal(ranh.ClientOrderCode, request.ClientOrderCode);
        Assert.Equal(ShipmentStatus.SubmitFailed, ban.Status);
        Assert.Equal(1, ban.SubmitAttemptCount);
        Assert.Equal(1, bo.Do.DemLockSkipped("shipping"));
    }

    // ═════════════════════════════════════ idempotency theo kỳ ═════════════════════════════════════

    [Fact]
    public async Task TC73_Idempotency_cung_ky__chay_lan_2_KHONG_goi_hang_them__khoa_RetrySubmit_host_ky()
    {
        using var bo = new Bo();
        var s = bo.ThemSubmitFailed();
        bo.Provider.Tao = _ => TamLoi();                             // vẫn SubmitFailed (còn trong diện) ⇒ không có guard thì nhịp 2 sẽ gọi lại
        var job = bo.Dung();

        await job.ChayAsync();
        Assert.Equal(1, bo.Provider.SoLanTao);
        Assert.Equal(ShipmentStatus.SubmitFailed, s.Status);

        await job.ChayAsync();                                       // cùng đồng hồ ⇒ cùng kỳ ⇒ guard trả kết quả cũ
        Assert.Equal(1, bo.Provider.SoLanTao);
        Assert.Equal(2, s.SubmitAttemptCount);

        var chuKy = ShippingHubSettingNames.Defaults.SubmitRetryPeriodSeconds;
        var ky = (long)(Moc - DateTime.UnixEpoch).TotalSeconds / chuKy;
        Assert.Contains($"{ShipmentSubmitRetryJob.ScopeIdempotency}|host:{ky}", bo.Guard.Khoa);

        bo.Dong.Now = Moc.AddSeconds(chuKy);                         // kỳ kế ⇒ chạy tiếp
        await job.ChayAsync();
        Assert.Equal(2, bo.Provider.SoLanTao);
    }

    // ═════════════════════════════════════ Submitting mồ côi ═════════════════════════════════════

    [Fact]
    public async Task TC73_Submitting_mo_coi_co_lookup_TIM_THAY__tra_theo_ClientOrderCode__Pha3_Created_DuplicateIgnored__0_goi_tao_hang()
    {
        using var bo = new Bo(lookup: true);
        var s = bo.ThemSubmitting(phutTruoc: 60);
        bo.Lookup!.Tra = _ => CarrierLookupResult.Existing("GHN-LOOKUP-1", 21000m, "VND");

        await bo.Dung().ChayAsync();

        Assert.Equal(new[] { s.ClientOrderCode }, bo.Lookup.DaTra);
        Assert.Equal(0, bo.Provider.SoLanTao);                       // KHÔNG tự gọi lại hãng tạo
        Assert.Equal(ShipmentStatus.Created, s.Status);
        Assert.Equal("GHN-LOOKUP-1", s.ProviderTrackingCode);
        var a = Assert.Single(bo.Attempts.TatCa);
        Assert.Equal(ShipmentAttemptResult.DuplicateIgnored, a.Result);
        Assert.Equal(s.SubmitAttemptCount, a.AttemptNo);
        Assert.Single(bo.Bus.DaPhat);
        Assert.Equal(1, bo.Do.Dem(eCommerceMetricNames.ShippingShipmentDuplicateIgnoredTotal));
    }

    [Fact]
    public async Task TC73_Submitting_mo_coi_co_lookup_KHONG_THAY__Pha3_SubmitFailed_Transient__nhip_sau_thu_lai_co_chu_dich()
    {
        using var bo = new Bo(lookup: true);
        var s = bo.ThemSubmitting(phutTruoc: 60);
        bo.Lookup!.Tra = _ => CarrierLookupResult.NotFound();

        await bo.Dung().ChayAsync();

        Assert.Single(bo.Lookup.DaTra);
        Assert.Equal(0, bo.Provider.SoLanTao);
        Assert.Equal(ShipmentStatus.SubmitFailed, s.Status);
        Assert.Equal(ShipmentAttemptResult.TransientFailure, Assert.Single(bo.Attempts.TatCa).Result);
        Assert.Equal(1, bo.Do.Dem(eCommerceMetricNames.ShippingCarrierCallFailedTotal, Ghn, "transient"));
    }

    [Fact]
    public async Task TC73_Submitting_mo_coi_KHONG_co_lookup__log_SHP_SUBMITTING_MO_COI__metric_not_configured__0_goi_hang__giu_Submitting()
    {
        using var bo = new Bo(lookup: false);
        var s = bo.ThemSubmitting(phutTruoc: 60);

        await bo.Dung().ChayAsync();

        Assert.Equal(0, bo.Provider.SoLanTao);
        Assert.Equal(0, bo.Dons.SoLanGoi);
        Assert.Equal(ShipmentStatus.Submitting, s.Status);
        Assert.Equal(1, s.SubmitAttemptCount);
        Assert.Empty(bo.Attempts.TatCa);
        Assert.True(bo.CoLog(LogLevel.Warning, "[SHP-SUBMITTING-MO-COI]"));
        Assert.Equal(1, bo.Do.Dem(eCommerceMetricNames.ShippingCarrierCallFailedTotal, Ghn, "not_configured"));
        Assert.Equal(1, bo.Do.DocGauge());                           // gauge vẫn đếm dòng mồ côi
    }

    [Fact]
    public async Task TC73_Submitting_chua_qua_StuckSubmittingMinutes__KHONG_dung_toi__ke_ca_khi_co_lookup()
    {
        using var bo = new Bo(lookup: true);
        var s = bo.ThemSubmitting(phutTruoc: ShippingHubSettingNames.Defaults.StuckSubmittingMinutes - 1);

        await bo.Dung().ChayAsync();

        Assert.Empty(bo.Lookup!.DaTra);
        Assert.Equal(0, bo.Provider.SoLanTao);
        Assert.Equal(ShipmentStatus.Submitting, s.Status);
        Assert.Empty(bo.Attempts.TatCa);
        Assert.False(bo.CoLog(LogLevel.Warning, "[SHP-SUBMITTING-MO-COI]"));
        Assert.Equal(1, bo.Do.DocGauge());                           // vẫn đếm là đang chờ
    }

    [Fact]
    public async Task TC73_Submitting_dung_moc_bien__du_StuckSubmittingMinutes_thi_xu_ly__setting_doi_duoc_bien()
    {
        using var bo = new Bo(lookup: true);
        var s = bo.ThemSubmitting(phutTruoc: 5);
        bo.Settings.GiaTri[ShippingHubSettingNames.StuckSubmittingMinutes] = "5";   // đúng biên: luc - moc == 5 phút ⇒ ≥ ⇒ xử lý
        bo.Lookup!.Tra = _ => CarrierLookupResult.NotFound();

        await bo.Dung().ChayAsync();

        Assert.Single(bo.Lookup.DaTra);
        Assert.Equal(ShipmentStatus.SubmitFailed, s.Status);
    }

    // ═════════════════════════════════════ gauge shipping_shipments_pending_submit ═════════════════════════════════════

    [Fact]
    public async Task TC80_Gauge_dem_SubmitFailed_trong_dien_job_cong_moi_Submitting__khong_dem_Draft_Created_hay_SubmitFailed_vuot_tran()
    {
        using var bo = new Bo();
        bo.ThemSubmitFailed();
        bo.ThemSubmitFailed(soLan: 4);
        bo.ThemSubmitFailed(soLan: 5);                               // vượt trần ⇒ KHÔNG đếm
        bo.ThemSubmitting(phutTruoc: 1);                             // chưa mồ côi nhưng vẫn "đang chờ" ⇒ đếm
        bo.ThemDraft();
        var created = bo.ThemDraft();
        Dat(created, nameof(Shipment.Status), ShipmentStatus.Created);
        bo.Khoa.BanTheoTen.Add(ShippingHubLockKeys.SubmitRetry(null));   // giữ trạng thái đứng yên — chỉ đo gauge

        await bo.Dung().ChayAsync();

        Assert.Equal(3, bo.Do.DocGauge());
    }

    [Fact]
    public async Task TC80_Gauge_rong__ghi_0_khi_dem_xong_khong_co_gi_cho()
    {
        using var bo = new Bo();
        bo.Do.Metrics.SetShippingShipmentsPendingSubmit(9);          // số cũ
        bo.ThemDraft();

        var loi = await bo.Dung().ChayAsync();

        Assert.Equal(0, loi);
        Assert.Equal(0, bo.Do.DocGauge());                           // đếm xong, KHÔNG có gì ⇒ ghi 0 (khác "lỗi đếm")
    }

    [Fact]
    public async Task TC80_Gauge_loi_dem__KHONG_ghi__giu_so_cu__tenant_loi_duoc_bao()
    {
        using var bo = new Bo();
        bo.ThemSubmitFailed();
        bo.Do.Metrics.SetShippingShipmentsPendingSubmit(777);
        bo.Settings.NemKhiDoc = ten => ten == ShippingHubSettingNames.MaxSubmitAttempts;   // làm hỏng bước đếm của tenant

        var loi = await bo.Dung().ChayAsync();

        Assert.Equal(1, loi);
        Assert.Equal(777, bo.Do.DocGauge());                         // một số thấp giả còn tệ hơn số cũ
        Assert.Equal(0, bo.Provider.SoLanTao);
        Assert.Contains(bo.Log.Dong, d => d.Muc == LogLevel.Error && d.NoiDung.Contains("[SHP-RETRY-LOI]", StringComparison.Ordinal));
    }

    [Fact]
    public void TC80_Gauge_ten_co_trong_All_va_KyHieu_va_XC005_va_SRS_13_co_dung_4_ten_shipping_da_dang_ky()
    {
        Assert.Contains(eCommerceMetricNames.ShippingShipmentsPendingSubmit, eCommerceMetricNames.All);
        Assert.Equal("shipping_shipments_pending_submit", eCommerceMetricNames.ShippingShipmentsPendingSubmit);

        var goc = ShippingHubHamThuanTests.GocRepo();
        var xc005 = File.ReadAllText(Path.Combine(goc, "docs", "features", "cross-cutting", "XC-005-observability-log-metric.md"));
        var dongXc = xc005.Split('\n').Where(l => l.TrimStart().StartsWith("| `shipping_shipments_pending_submit`", StringComparison.Ordinal)).ToList();
        Assert.Single(dongXc);
        Assert.Contains("Gauge", dongXc[0], StringComparison.Ordinal);

        // 4 tên của bảng "Metric phát ra" (SRS §13) đều đã là tên có thật trong eCommerceMetricNames.All.
        var srs = File.ReadAllText(Path.Combine(goc, "docs", "features", "shipping", "shp-001-adapter-ghn-tinh-phi-van-don.md"));
        var tenSrs = Regex.Matches(srs, @"^\| `(shipping_[a-z_]+)` \|", RegexOptions.Multiline).Select(m => m.Groups[1].Value).Distinct().ToList();
        Assert.Equal(4, tenSrs.Count);
        Assert.All(tenSrs, t =>
        {
            Assert.Contains(t, eCommerceMetricNames.All);
            Assert.Contains($"| `{t}`", xc005, StringComparison.Ordinal);   // mỗi tên có dòng ở XC-005 §5.1
        });
    }

    // ═════════════════════════════════════ worker ═════════════════════════════════════

    private sealed class WorkerGia(AbpAsyncTimer timer, IServiceScopeFactory f) : ShipmentSubmitRetryWorker(timer, f)
    {
        public AbpAsyncTimer Dong => Timer;
        public Task ChayAsync(PeriodicBackgroundWorkerContext c) => DoWorkAsync(c);
    }

    [Fact]
    public void Worker_ctor__chu_ky_mac_dinh_tu_Setting_default__RunOnStart_true_luat_CHN002()
    {
        var sp = new ServiceCollection().BuildServiceProvider();
        var w = new WorkerGia(new AbpAsyncTimer(), sp.GetRequiredService<IServiceScopeFactory>());

        Assert.True(w.Dong.RunOnStart);                                        // luật CHN-002/S10: chạy một nhịp ngay khi khởi động
        Assert.Equal(ShippingHubSettingNames.Defaults.SubmitRetryPeriodSeconds * 1000, w.Dong.Period);
    }

    [Fact]
    public async Task Worker_DoWork__chay_job_roi_DOC_chu_ky_tu_Setting_moi_nhip__doi_Setting_co_hieu_luc_nhip_ke()
    {
        using var bo = new Bo();
        bo.ThemSubmitFailed();
        bo.Settings.GiaTri[ShippingHubSettingNames.SubmitRetryPeriodSeconds] = "120";
        var job = bo.Dung();

        var sc = new ServiceCollection();
        sc.AddLogging();
        sc.AddSingleton(job);
        var sp = sc.BuildServiceProvider();
        var w = new WorkerGia(new AbpAsyncTimer(), sp.GetRequiredService<IServiceScopeFactory>());
        w.LazyServiceProvider = new Volo.Abp.DependencyInjection.AbpLazyServiceProvider(sp);

        await w.ChayAsync(new PeriodicBackgroundWorkerContext(sp));

        Assert.Equal(1, bo.Provider.SoLanTao);                                 // job được chạy
        Assert.Equal(120_000, w.Dong.Period);

        bo.Settings.GiaTri[ShippingHubSettingNames.SubmitRetryPeriodSeconds] = "abc";   // hỏng ⇒ về mặc định
        await w.ChayAsync(new PeriodicBackgroundWorkerContext(sp));
        Assert.Equal(ShippingHubSettingNames.Defaults.SubmitRetryPeriodSeconds * 1000, w.Dong.Period);
    }

    private sealed class QuanLyWorkerGia : IBackgroundWorkerManager
    {
        public List<Type> DaThem { get; } = [];
        public bool IsRunning => true;
        public Task StartAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task StopAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task AddAsync(IBackgroundWorker worker, CancellationToken cancellationToken = default)
        {
            DaThem.Add(worker.GetType());
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task Worker_dang_ky_o_ShippingHubApplicationModule__thieu_dong_AddBackgroundWorker_thi_job_khong_bao_gio_chay()
    {
        var quanLy = new QuanLyWorkerGia();
        var sc = new ServiceCollection();
        sc.AddLogging();
        sc.AddSingleton<ICancellationTokenProvider>(NullCancellationTokenProvider.Instance);
        sc.AddSingleton<IBackgroundWorkerManager>(quanLy);
        sc.AddTransient<AbpAsyncTimer>();
        sc.AddTransient<ShipmentSubmitRetryWorker>();
        sc.AddTransient<ShipmentReconcileWorker>();
        sc.AddTransient<eCommerce.ShippingHub.Webhooks.ShipmentEventRetryWorker>();
        sc.AddTransient<CodReconcileWorker>();
        sc.AddTransient<CodStaleRequestWorker>();
        sc.AddOptions();
        sc.Configure<ShippingHubWorkersOptions>(o => o.Enabled = true);   // D-534: cờ tường minh (mặc định false)
        var sp = sc.BuildServiceProvider();

        await new ShippingHubApplicationModule().OnApplicationInitializationAsync(new ApplicationInitializationContext(sp));

        Assert.Equal(
            [typeof(ShipmentSubmitRetryWorker), typeof(ShipmentReconcileWorker), typeof(eCommerce.ShippingHub.Webhooks.ShipmentEventRetryWorker), typeof(CodReconcileWorker), typeof(CodStaleRequestWorker)],
            quanLy.DaThem);
    }

    [Fact]
    public void Job_va_Worker_la_ha_tang_noi_bo__khong_AppService_khong_Authorize__chi_ChayAsync_va_DocChuKyGiayAsync_la_diem_vao_public()
    {
        Assert.True(typeof(ITransientDependency).IsAssignableFrom(typeof(ShipmentSubmitRetryJob)));
        Assert.False(typeof(Volo.Abp.Application.Services.IApplicationService).IsAssignableFrom(typeof(ShipmentSubmitRetryJob)));
        Assert.True(typeof(AsyncPeriodicBackgroundWorkerBase).IsAssignableFrom(typeof(ShipmentSubmitRetryWorker)));
        var congKhai = typeof(ShipmentSubmitRetryJob).GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly)
            .Select(m => m.Name).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        Assert.Equal(["ChayAsync", "DocChuKyGiayAsync"], congKhai);
    }
}
