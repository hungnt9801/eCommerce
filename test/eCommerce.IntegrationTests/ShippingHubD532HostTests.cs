using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using System.Net;
using System.Text;
using eCommerce.Address.Carrier;
using eCommerce.Kernel.Locking;
using eCommerce.Kernel.Observability;
using eCommerce.Messaging.Idempotency;
using eCommerce.Sales;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Carriers;
using eCommerce.ShippingHub.Carriers.Ghn;
using eCommerce.ShippingHub.Shipments;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `SHP-001` lát `W20-4` vòng sửa `D-532` (phiên `N244`, vai `qa`) — **Host THẬT trong tiến trình** (PostgreSQL 17 + Redis 7 thật qua <c>LoyaltyHostFixture</c>, DB do `DbMigrator`).
/// <c>ShipmentAppService</c> THẬT (repo/UoW/khoá Redis/<c>IIdempotencyGuard</c>/outbox thật). Chỉ thay: cổng đọc đơn, cửa mã địa chỉ, factory hãng
/// (provider kịch bản HOẶC <c>GhnCarrierProvider</c> thật + handler HTTP giả đếm lời gọi — 0 lời gọi GHN thật). Không "allow all".
/// Phủ: TC-15, TC-86 (E8 chạy thật qua đường tạo, khoá nợ Pha 1), TC-88…TC-91 (huỷ dưới khoá + nhánh lệch "hãng Ok, ghi DB thất bại"), TC-94 (mô phỏng chưa cho phép ⇒ <c>0101</c>).
/// </summary>
[Collection("loyalty-host")]
public class ShippingHubD532HostTests(LoyaltyHostFixture ha)
{
    // ═════════════════════════ hạ tầng (khuôn `ShippingHubLat2f2HostTests`/`Lat2hHostTests`) ═════════════════════════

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

    private sealed class CuaMaGia : ICarrierAddressCodeDirectory
    {
        public Task<CarrierAddressCodeResultDto> ResolveCarrierAddressCodeByCodeAsync(ResolveCarrierAddressCodeByCodeRequest request, CancellationToken ct = default)
        {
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

    /// <summary>Bọc khoá Redis THẬT, ghi tên khoá được xin (TC-91). Không thay hành vi khoá.</summary>
    private sealed class KhoaGhi(IAbpDistributedLock inner) : IAbpDistributedLock
    {
        public ConcurrentBag<string> DaXin { get; } = new();

        public Task<IAbpDistributedLockHandle?> TryAcquireAsync(string name, TimeSpan timeout = default, CancellationToken cancellationToken = default)
        {
            DaXin.Add(name);
            return inner.TryAcquireAsync(name, timeout, cancellationToken);
        }
    }

    private static ShippingHubOptions Options(bool live = false, bool allowSim = true) => new()
    {
        Providers =
        {
            ["ghn"] = new ShippingHubProviderOptions
            {
                Enabled = true,
                AddressModel = CarrierAddressModel.TwoLevel,
                EnableLiveCalls = live,
                AllowSimulation = allowSim,
                BaseUrl = "https://ghn.invalid",
                ApiToken = "tok-bi-mat-qa",
                ShopId = "123",
                CreatePath = "/create",
                CancelPath = "/cancel",
                FeePath = "/fee",
                FromAddress = new ShippingHubFromAddressOptions
                {
                    Name = "Kho QA", Phone = "0900000000", AddressLine = "1 Kho", SchemaVersion = 1, ProvinceCode = "KP", DistrictCode = "KD", WardCode = "KX",
                },
            },
        },
    };

    private static OrderShippingSourceDto Don(Guid id)
        => new(id, "DH-" + id.ToString("N")[..6], "pos", "VND", 250000m, 1000,
            new[] { new OrderShippingLineDto("SKU-A", 3m, 900) },
            new OrderDeliverySnapshotDto("Nguyen Van A", "0911111111", 1, "T01", "Tinh", null, null, "X01", "Xa", "5 Duong", "5 Duong, Xa, Tinh"));

    private static ShipmentDeliverySnapshot Snapshot()
        => new("Nguyen Van A", "0911111111", 1, "T01", null, "X01", "Tinh", null, "Xa", "5 Duong", "5 Duong, Xa, Tinh");

    private async Task DatCarrierAsync()
    {
        await using var cmd = ha.Nguon.CreateCommand("""update "ShpCarriers" set "IsEnabled" = true, "AddressModel" = $1 where "ProviderCode" = 'ghn'""");
        cmd.Parameters.AddWithValue((int)CarrierAddressModel.TwoLevel);
        Assert.Equal(1, await cmd.ExecuteNonQueryAsync());
    }

    private ShipmentAppService Dung(IServiceProvider sp, ShippingHubOptions options, IShippingCarrierProvider provider, Guid orderId, IAbpDistributedLock? khoa = null)
    {
        var svc = new ShipmentAppService(
            sp.GetRequiredService<IRepository<Shipment, Guid>>(),
            sp.GetRequiredService<IRepository<ShipmentCreateAttempt, Guid>>(),
            sp.GetRequiredService<IRepository<ShpCarrier, Guid>>(),
            new DonGia(id => id == orderId ? Don(orderId) : null),
            new ShipmentRequestBuilder(new CuaMaGia()),
            new CongHai(provider),
            new OptionsGia(options),
            khoa ?? sp.GetRequiredService<IAbpDistributedLock>(),
            sp.GetRequiredService<IIdempotencyGuard>(),
            sp.GetRequiredService<IDistributedEventBus>(),
            sp.GetRequiredService<ICorrelationIdProvider>());
        svc.LazyServiceProvider = sp.GetRequiredService<IAbpLazyServiceProvider>();
        return svc;
    }

    /// <summary>Gọi app service trong UoW <c>isTransactional: false</c> — đúng thuộc tính của controller (<c>D-503</c> Q3).</summary>
    private async Task<T> ChayAsync<T>(IShippingCarrierProvider provider, Guid orderId, Func<ShipmentAppService, Task<T>> viec, ShippingHubOptions? options = null, IAbpDistributedLock? khoa = null)
    {
        using var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        var svc = Dung(sp, options ?? Options(), provider, orderId, khoa);
        using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: false);
        var kq = await viec(svc);
        await uow.CompleteAsync();
        return kq;
    }

    private Task<ShipmentDto> TaoAsync(IShippingCarrierProvider provider, Guid orderId, ShippingHubOptions? options = null)
        => ChayAsync(provider, orderId, s => s.CreateShipmentAsync(orderId, new CreateShipmentDto()), options);

    private async Task<long> DemAsync(string sql, params object[] thamSo)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        foreach (var t in thamSo)
            cmd.Parameters.AddWithValue(t);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    private Task<long> DemAttemptAsync(Guid shipmentId, ShipmentAttemptResult? kq = null)
        => kq is null
            ? DemAsync("""select count(*) from "ShpShipmentCreateAttempts" where "ShipmentId" = $1""", shipmentId)
            : DemAsync("""select count(*) from "ShpShipmentCreateAttempts" where "ShipmentId" = $1 and "Result" = $2""", shipmentId, (int)kq.Value);

    private Task<long> DemOutboxAsync(string tenEto, Guid shipmentId)
        => DemAsync("""select count(*) from "AbpEventOutbox" where "EventName" ilike $1 and convert_from("EventData", 'UTF8') ilike $2""", "%" + tenEto + "%", "%" + shipmentId + "%");

    private async Task<int> TrangThaiAsync(Guid shipmentId)
    {
        await using var cmd = ha.Nguon.CreateCommand("""select "Status" from "ShpShipments" where "Id" = $1""");
        cmd.Parameters.AddWithValue(shipmentId);
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    private async Task<Guid> VanDonCuaDonAsync(Guid orderId)
    {
        await using var cmd = ha.Nguon.CreateCommand("""select "Id" from "ShpShipments" where "OrderId" = $1 order by "Generation" desc limit 1""");
        cmd.Parameters.AddWithValue(orderId);
        return (Guid)(await cmd.ExecuteScalarAsync())!;
    }

    private async Task<(decimal? PhiHang, decimal? UocTinh)> PhiAsync(Guid shipmentId)
    {
        await using var cmd = ha.Nguon.CreateCommand("""select "ShippingFee", "EstimatedShippingFee" from "ShpShipments" where "Id" = $1""");
        cmd.Parameters.AddWithValue(shipmentId);
        await using var r = await cmd.ExecuteReaderAsync();
        Assert.True(await r.ReadAsync());
        return (r.IsDBNull(0) ? null : r.GetDecimal(0), r.IsDBNull(1) ? null : r.GetDecimal(1));
    }

    private async Task ChenDraftAsync(Guid orderId, decimal? uocTinh, Guid? tenantId = null)
    {
        using var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        using var doiTenant = sp.GetRequiredService<ICurrentTenant>().Change(tenantId);
        using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
        await sp.GetRequiredService<IRepository<Shipment, Guid>>().InsertAsync(
            new Shipment(Guid.NewGuid(), tenantId, orderId, "DH-" + orderId.ToString("N")[..6], 1, "pos", "ghn", ShipmentCodes.TaoClientOrderCode(orderId, 1),
                250000m, "VND", DateTime.UtcNow, 1000, uocTinh, Snapshot()),
            autoSave: true);
        await uow.CompleteAsync();
    }

    /// <summary>Nghe counter <c>shipping_fee_discrepancy_total{provider}</c> của Meter thật (Host). Lọc theo <paramref name="provider"/> + cửa sổ thời gian của ca (mỗi ca dùng listener riêng).</summary>
    private sealed class NgheLechPhi : IDisposable
    {
        private readonly MeterListener _l = new();
        private long _tong;

        public NgheLechPhi()
        {
            _l.InstrumentPublished = (i, l) =>
            {
                if (i.Meter.Name == eCommerceMetrics.MeterName && i.Name == eCommerceMetricNames.ShippingFeeDiscrepancyTotal)
                    l.EnableMeasurementEvents(i);
            };
            _l.SetMeasurementEventCallback<long>((_, v, tags, _) =>
            {
                foreach (var t in tags)
                    if (t.Key == eCommerceMetricTags.Provider && t.Value as string == "ghn")
                        Interlocked.Add(ref _tong, v);
            });
            _l.Start();
        }

        public long Tong => Interlocked.Read(ref _tong);

        public void Dispose() => _l.Dispose();
    }

    // ═════════════════════════ TC-15 / TC-86 — E8 (D-532 #1) ═════════════════════════

    [Theory]
    [InlineData(38500, 1)] // lệch: ước tính 37000 ≠ hãng 38500 ⇒ metric +1, KHÔNG ném
    [InlineData(37000, 0)] // đối chứng: 37000 = 37000 ⇒ metric +0
    public async Task TC15_BR009_E8_qua_CreateShipmentAsync__Draft_uoc_tinh_37000__Created_phi_hang_ghi_nhan_uoc_tinh_giu_nguyen__metric_lech_phi(int phiHang, int metricMong)
    {
        await DatCarrierAsync();
        var orderId = Guid.NewGuid();
        await ChenDraftAsync(orderId, uocTinh: 37000m);
        var p = new ProviderKichBan { Tao = r => new CarrierCreateShipmentResult(true, false, "GHN-" + r.ClientOrderCode, phiHang, "VND", null, null, null, CarrierFailureKind.None, null) };
        using var nghe = new NgheLechPhi();

        var dto = await TaoAsync(p, orderId); // KHÔNG NÉM khi lệch

        Assert.Equal(ShipmentStatus.Created, dto.Status);
        Assert.Equal((decimal?)phiHang, dto.ShippingFee);        // số CHỐT = số của hãng (ADR-04)
        Assert.Equal(37000m, dto.EstimatedShippingFee);          // ước tính KHÔNG bị ghi đè
        var (phiDb, uocDb) = await PhiAsync(dto.Id);
        Assert.Equal((decimal?)phiHang, phiDb);
        Assert.Equal(37000m, uocDb);
        Assert.Equal(metricMong, nghe.Tong);                     // 1 khi lệch, 0 khi bằng nhau
        Assert.Equal(1, p.SoLanTao);
    }

    [Fact]
    public async Task TC86_BR024_BR009_Pha1_khong_co_nguon_uoc_tinh__don_moi_EstimatedShippingFee_null__metric_lech_phi_0__app_service_khong_co_phu_thuoc_cache()
    {
        await DatCarrierAsync();
        var orderId = Guid.NewGuid();
        var p = new ProviderKichBan();
        using var nghe = new NgheLechPhi();

        var dto = await TaoAsync(p, orderId);

        Assert.Equal(ShipmentStatus.Created, dto.Status);
        Assert.Null(dto.EstimatedShippingFee);
        Assert.Null((await PhiAsync(dto.Id)).UocTinh);
        Assert.Equal(0, nghe.Tong);

        // 0 truy cập cache (như TC-57): app service KHÔNG nhận thành phần cache nào ở ctor (ước tính chỉ resolve lười ở EstimateOrderFeeAsync).
        var ctor = typeof(ShipmentAppService).GetConstructors().Single();
        Assert.DoesNotContain(ctor.GetParameters(), x => x.ParameterType.Name.Contains("Cache", StringComparison.OrdinalIgnoreCase));
    }

    // ═════════════════════════ TC-88…TC-91 — huỷ dưới khoá (D-532 #3) ═════════════════════════

    [Fact]
    public async Task TC88_BR005_BR017_E6_Huy_khoa_ShipmentCreate_dang_bi_giu__NEM_Lock_0001__0_loi_goi_huy__van_Created__0_attempt_moi__0_outbox_huy()
    {
        await DatCarrierAsync();
        var orderId = Guid.NewGuid();
        var p = new ProviderKichBan();
        var created = await TaoAsync(p, orderId);
        var attemptTruoc = await DemAttemptAsync(created.Id);

        // Một "người khác" (đường tạo/thử lại/huỷ khác) đang giữ khoá của ĐƠN này trên Redis thật.
        await using var giu = await ha.Di.GetRequiredService<IAbpDistributedLock>().TryAcquireAsync(ShippingHubLockKeys.ShipmentCreate(null, orderId), TimeSpan.FromSeconds(5));
        Assert.NotNull(giu); // điểm đo có tồn tại: giữ được khoá

        var ex = await Assert.ThrowsAsync<BusinessException>(() => ChayAsync(p, orderId, s => s.CancelShipmentAsync(created.Id, "khach doi y")));

        Assert.Equal(LockErrorCodes.KhongGianhDuocKhoa, ex.Code);
        Assert.Equal(0, p.SoLanHuy);                                                         // 0 lời gọi huỷ sang hãng
        Assert.Equal((int)ShipmentStatus.Created, await TrangThaiAsync(created.Id));
        Assert.Equal(attemptTruoc, await DemAttemptAsync(created.Id));
        Assert.Equal(0, await DemOutboxAsync("ShipmentCancelled", created.Id));
    }

    [Fact]
    public async Task TC89_BR005_BR006_BR017_Huy_lan_2_cung_shipmentId__NEM_0105__tong_1_loi_goi_huy_sang_hang__dung_1_attempt_Cancelled()
    {
        await DatCarrierAsync();
        var orderId = Guid.NewGuid();
        var p = new ProviderKichBan();
        var created = await TaoAsync(p, orderId);

        var lan1 = await ChayAsync(p, orderId, s => s.CancelShipmentAsync(created.Id, "khach doi y"));
        Assert.Equal(ShipmentStatus.Cancelled, lan1.Status);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => ChayAsync(p, orderId, s => s.CancelShipmentAsync(created.Id, "huy lan hai")));

        Assert.Equal(ShippingHubErrorCodes.InvalidStatusTransition, ex.Code);
        Assert.Equal(1, p.SoLanHuy);                                                         // tổng 1 lời gọi huỷ sang hãng
        Assert.Equal(1, await DemAttemptAsync(created.Id, ShipmentAttemptResult.Cancelled));
        Assert.Equal(1, await DemOutboxAsync("ShipmentCancelled", created.Id));
    }

    [Fact]
    public async Task TC90_BR005_BR012_BR019_Hang_Ok_nhung_commit_NEM__0105_kem_carrierCancelled_true__van_Created__0_attempt_Cancelled__0_ShipmentCancelledEto()
    {
        await DatCarrierAsync();
        var orderId = Guid.NewGuid();
        var created = await TaoAsync(new ProviderKichBan(), orderId);
        // Trong lúc hãng "xác nhận huỷ", một người khác ghi sự kiện hãng vào Shipment qua kết nối riêng ⇒ ApplyCancel(Created) ở Pha commit NÉM 0105.
        var p = new ProviderKichBan
        {
            Huy = _ =>
            {
                using var cmd = ha.Nguon.CreateCommand("""update "ShpShipments" set "LastProviderEventAtUtc" = now() at time zone 'utc' where "Id" = $1""");
                cmd.Parameters.AddWithValue(created.Id);
                Assert.Equal(1, cmd.ExecuteNonQuery());
                return CarrierCancelResult.Ok();
            },
        };

        var ex = await Assert.ThrowsAsync<BusinessException>(() => ChayAsync(p, orderId, s => s.CancelShipmentAsync(created.Id, "khach doi y")));

        Assert.Equal(ShippingHubErrorCodes.InvalidStatusTransition, ex.Code);                // GIỮ mã 0105
        Assert.Equal(true, ex.Data["carrierCancelled"]);                                     // dấu hiệu đối soát tay cho UI/WP-21
        Assert.Equal(1, p.SoLanHuy);                                                         // hãng ĐÃ được gọi và trả Ok
        Assert.Equal((int)ShipmentStatus.Created, await TrangThaiAsync(created.Id));         // DB vẫn Created
        Assert.Equal(0, await DemAttemptAsync(created.Id, ShipmentAttemptResult.Cancelled));
        Assert.Equal(0, await DemOutboxAsync("ShipmentCancelled", created.Id));
    }

    [Fact]
    public async Task TC91_BR017_ADR08_Ten_khoa_huy_bang_ten_khoa_tao__host_va_tenant__0_tien_to_ecommerce()
    {
        await DatCarrierAsync();
        var tenantId = Guid.NewGuid();
        foreach (var tid in new Guid?[] { null, tenantId })
        {
            var orderId = Guid.NewGuid();
            await ChenDraftAsync(orderId, uocTinh: null, tenantId: tid);
            var khoa = new KhoaGhi(ha.Di.GetRequiredService<IAbpDistributedLock>());
            var p = new ProviderKichBan();
            using var doiTenant = ha.Di.GetRequiredService<ICurrentTenant>().Change(tid);
            var id = await VanDonCuaDonAsync(orderId);

            var dto = await ChayAsync(p, orderId, s => s.CancelShipmentAsync(id, "huy draft"), khoa: khoa);

            Assert.Equal(ShipmentStatus.Cancelled, dto.Status);
            var ten = Assert.Single(khoa.DaXin);
            Assert.Equal($"shipping:shipment-create:{(tid is null ? "host" : tid.ToString())}:{orderId}", ten);
            Assert.Equal(ShippingHubLockKeys.ShipmentCreate(tid, orderId), ten);            // đúng tên khoá của đường tạo (khuôn TC-73)
            Assert.DoesNotContain("ecommerce:", ten, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(0, p.SoLanHuy);                                                     // Draft: 0 lời gọi hãng
        }
    }

    // ═════════════════════════ TC-94 — mô phỏng chưa cho phép ⇒ 400 0101 (D-532 #4 (e)) ═════════════════════════

    [Fact]
    public async Task TC94_BR011_BR026_Tao_van_don_adapter_GHN_that_EnableLiveCalls_false_AllowSimulation_false__NEM_0101__0_Created__attempt_Rejected_0101__0_ShipmentCreatedEto__0_HTTP()
    {
        await DatCarrierAsync();
        var options = Options(live: false, allowSim: false);
        var handler = new HandlerGia(HttpStatusCode.InternalServerError, "x");
        using var scope = ha.Di.CreateScope();
        var ghn = new GhnCarrierProvider(new OptionsGia(options), new HttpClient(handler), scope.ServiceProvider.GetRequiredService<ISettingProvider>(), NullLogger<GhnCarrierProvider>.Instance, TimeProvider.System);
        var orderId = Guid.NewGuid();

        var ex = await Assert.ThrowsAsync<BusinessException>(() => TaoAsync(ghn, orderId, options));

        Assert.Equal(ShippingHubErrorCodes.CarrierNotConfigured, ex.Code);                    // 0101 ⇒ Host map 400 (TC70_HostMap)
        Assert.Equal(0, handler.SoLanGoi);
        var id = await VanDonCuaDonAsync(orderId);
        Assert.NotEqual((int)ShipmentStatus.Created, await TrangThaiAsync(id));               // 0 Shipment Created (không "vận đơn giả")
        Assert.Equal(0, await DemAsync("""select count(*) from "ShpShipments" where "OrderId" = $1 and "Status" = $2""", orderId, (int)ShipmentStatus.Created));
        Assert.Equal(1, await DemAttemptAsync(id, ShipmentAttemptResult.Rejected));           // BR-026: Configuration ⇒ Rejected + 0101
        Assert.Equal(0, await DemAttemptAsync(id, ShipmentAttemptResult.Created));
        Assert.Equal(0, await DemOutboxAsync("ShipmentCreated", id));
    }
}
