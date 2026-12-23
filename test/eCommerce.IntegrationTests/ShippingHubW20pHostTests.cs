using eCommerce.Address.Carrier;
using eCommerce.Messaging.Idempotency;
using eCommerce.Sales;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Carriers;
using eCommerce.ShippingHub.Shipments;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `SHP-001` lát `W20-p` (phiên `N262`, vai `qa`; `D-511` (a′) ĐÃ CHỐT ở `D-555` ①, BR-SHP-001-028) — **Host THẬT trong tiến trình** (PostgreSQL 17 + Redis 7 thật qua
/// <c>LoyaltyHostFixture</c>, DB do `DbMigrator`). <c>ShipmentAppService</c> THẬT (repo/UoW/khoá Redis/<c>IIdempotencyGuard</c>/outbox thật); chỉ thay cổng đọc đơn,
/// cửa mã địa chỉ và hãng (provider kịch bản đếm lời gọi) — 0 "allow all". Phủ phía app service của guard §3.2 #1: TC-97 (toàn <c>Rejected</c> dưới trần ⇒ <c>Generation + 1</c>),
/// TC-98 (a) (lịch sử lẫn dưới trần ⇒ A5, KHÔNG <c>Generation + 1</c>, KHÔNG <c>0108</c>), TC-63 (toàn <c>Rejected</c> vượt trần ⇒ <c>Generation + 1</c>; đối chứng lẫn vượt trần ⇒ <c>0108</c>).
/// Khuôn hạ tầng: <c>ShippingHubD532HostTests</c>.
/// </summary>
[Collection("loyalty-host")]
public class ShippingHubW20pHostTests(LoyaltyHostFixture ha)
{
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
        public List<CarrierCreateShipmentRequest> DaTao { get; } = new();
        public int SoLanTao => DaTao.Count;
        public string ProviderCode => "ghn";
        public CarrierAddressModel SupportedAddressModel => CarrierAddressModel.Both;
        public Task<CarrierFeeResult> GetFeeAsync(CarrierFeeRequest request, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<CarrierCreateShipmentResult> CreateShipmentAsync(CarrierCreateShipmentRequest request, CancellationToken ct = default)
        {
            lock (DaTao)
                DaTao.Add(request);
            return Task.FromResult(new CarrierCreateShipmentResult(true, false, "GHN-" + request.ClientOrderCode, 25000m, "VND", null, null, null, CarrierFailureKind.None, null));
        }

        public Task<CarrierCancelResult> CancelShipmentAsync(CarrierCancelRequest request, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class CongHai(IShippingCarrierProvider p) : IShippingCarrierProviderFactory
    {
        public IShippingCarrierProvider Get(string providerCode) => p;
        public bool IsSupported(string providerCode) => string.Equals(providerCode, "ghn", StringComparison.OrdinalIgnoreCase);
        public IShippingCarrierLookup? TryGetLookup(string providerCode) => null;
    }

    private static ShippingHubOptions Options() => new()
    {
        Providers =
        {
            ["ghn"] = new ShippingHubProviderOptions
            {
                Enabled = true,
                AddressModel = CarrierAddressModel.TwoLevel,
                EnableLiveCalls = false,
                AllowSimulation = true,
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

    private ShipmentAppService Dung(IServiceProvider sp, IShippingCarrierProvider provider, Guid orderId, IOrderShippingDirectory? thuMuc = null)
    {
        var svc = new ShipmentAppService(
            sp.GetRequiredService<IRepository<Shipment, Guid>>(),
            sp.GetRequiredService<IRepository<ShipmentCreateAttempt, Guid>>(),
            sp.GetRequiredService<IRepository<ShpCarrier, Guid>>(),
            thuMuc ?? new DonGia(id => id == orderId ? Don(orderId) : null),
            new ShipmentRequestBuilder(new CuaMaGia()),
            new CongHai(provider),
            new OptionsGia(Options()),
            sp.GetRequiredService<IAbpDistributedLock>(),
            sp.GetRequiredService<IIdempotencyGuard>(),
            sp.GetRequiredService<IDistributedEventBus>(),
            sp.GetRequiredService<ICorrelationIdProvider>());
        svc.LazyServiceProvider = sp.GetRequiredService<IAbpLazyServiceProvider>();
        return svc;
    }

    /// <summary>Gọi app service trong UoW <c>isTransactional: false</c> — đúng thuộc tính của controller (<c>D-503</c> Q3).</summary>
    private async Task<ShipmentDto> TaoAsync(IShippingCarrierProvider provider, Guid orderId, Func<IServiceProvider, IOrderShippingDirectory>? thuMuc = null)
    {
        using var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        var svc = Dung(sp, provider, orderId, thuMuc?.Invoke(sp));
        using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: false);
        var kq = await svc.CreateShipmentAsync(orderId, new CreateShipmentDto());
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

    /// <summary>
    /// Gieo vận đơn generation 1 ở <c>SubmitFailed</c> qua thực thể THẬT (<c>Draft → Submitting → SubmitFailed</c>), đặt <c>SubmitAttemptCount</c> = <paramref name="soLan"/>,
    /// cùng các attempt (<c>AttemptNo</c> 1…n theo thứ tự) với kết quả/mã lỗi cho trước — qua repo thật trong transaction thật.
    /// </summary>
    private async Task<Guid> GieoSubmitFailedAsync(Guid orderId, int soLan, params (ShipmentAttemptResult Kq, string Ma)[] attempts)
    {
        var s = new Shipment(Guid.NewGuid(), null, orderId, "DH-" + orderId.ToString("N")[..6], 1, "pos", "ghn", ShipmentCodes.TaoClientOrderCode(orderId, 1),
            250000m, "VND", DateTime.UtcNow.AddHours(-2), 1000, null, Snapshot());
        s.ApplyCreateSubmitting(ShipmentStatus.Draft, 5);
        s.ApplyCreateFailed("eCommerce:Shipping:0103", "gieo");
        typeof(Shipment).GetProperty(nameof(Shipment.SubmitAttemptCount))!.SetValue(s, soLan);

        using var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
        await sp.GetRequiredService<IRepository<Shipment, Guid>>().InsertAsync(s, autoSave: true);
        var no = 0;
        foreach (var (kq, ma) in attempts)
        {
            no++;
            await sp.GetRequiredService<IRepository<ShipmentCreateAttempt, Guid>>().InsertAsync(
                new ShipmentCreateAttempt(Guid.NewGuid(), null, s.Id, no, s.ClientOrderCode, kq, null, ma, "gieo", new string('a', 64), 10, "corr-w20p", DateTime.UtcNow.AddMinutes(-90 + no)),
                autoSave: true);
        }

        await uow.CompleteAsync();
        return s.Id;
    }

    private Task<long> DemVanDonAsync(Guid orderId) => DemAsync("""select count(*) from "ShpShipments" where "OrderId" = $1""", orderId);

    private Task<long> DemAttemptAsync(Guid shipmentId) => DemAsync("""select count(*) from "ShpShipmentCreateAttempts" where "ShipmentId" = $1""", shipmentId);

    private async Task<(int Status, int Dem)> TrangThaiVaDemAsync(Guid shipmentId)
    {
        await using var cmd = ha.Nguon.CreateCommand("""select "Status", "SubmitAttemptCount" from "ShpShipments" where "Id" = $1""");
        cmd.Parameters.AddWithValue(shipmentId);
        await using var r = await cmd.ExecuteReaderAsync();
        Assert.True(await r.ReadAsync());
        return (r.GetInt32(0), r.GetInt32(1));
    }

    private const string Ma0102 = "eCommerce:Shipping:0102";
    private const string Ma0101 = "eCommerce:Shipping:0101";
    private const string Ma0113 = "eCommerce:Shipping:0113";

    // ═════════════════════════ TC-97 / TC-63 — toàn Rejected ⇒ Generation + 1 bất kể trần ═════════════════════════

    [Theory]
    [InlineData(1)]   // TC-97: dưới trần (MaxSubmitAttempts = 5)
    [InlineData(5)]   // TC-63: vượt trần — không đổi so với (b)
    public async Task TC97_TC63_BR028_BR022_D511_a_Toan_Rejected__tao_lai_Generation_2__provider_nhan_ma_duoi_2__0_NEM_0108__van_don_cu_va_attempt_giu_nguyen(int soLan)
    {
        await DatCarrierAsync();
        var orderId = Guid.NewGuid();
        var cuId = await GieoSubmitFailedAsync(orderId, soLan, (ShipmentAttemptResult.Rejected, Ma0102));
        var p = new ProviderKichBan();

        var dto = await TaoAsync(p, orderId);                                   // KHÔNG NÉM 0108

        Assert.Equal(2, dto.Generation);
        Assert.NotEqual(cuId, dto.Id);
        Assert.Equal(ShipmentStatus.Created, dto.Status);
        Assert.EndsWith("-2", dto.ClientOrderCode, StringComparison.Ordinal);
        var request = Assert.Single(p.DaTao);                                   // provider nhận mã -2
        Assert.Equal(ShipmentCodes.TaoClientOrderCode(orderId, 2), request.ClientOrderCode);
        Assert.Equal(2, await DemVanDonAsync(orderId));
        Assert.Equal(((int)ShipmentStatus.SubmitFailed, soLan), await TrangThaiVaDemAsync(cuId));   // vận đơn cũ giữ SubmitFailed, đếm không đổi
        Assert.Equal(1, await DemAttemptAsync(cuId));                                              // attempt cũ không đổi
    }

    [Fact]
    public async Task TC63_doi_chung_BR022_D109_4_Vuot_tran_lich_su_lan_Transient_Rejected_chua_tra_duoc_hang__NEM_0108_VanDonCuChuaRoKetQua__0_Shipment_moi__0_loi_goi_hang()
    {
        await DatCarrierAsync();
        var orderId = Guid.NewGuid();
        var cuId = await GieoSubmitFailedAsync(orderId, 5, (ShipmentAttemptResult.TransientFailure, Ma0113), (ShipmentAttemptResult.Rejected, Ma0102));
        var p = new ProviderKichBan();

        var ex = await Assert.ThrowsAsync<BusinessException>(() => TaoAsync(p, orderId));

        Assert.Equal(ShippingHubErrorCodes.VanDonCuChuaRoKetQua, ex.Code);
        Assert.Equal(0, p.SoLanTao);
        Assert.Equal(1, await DemVanDonAsync(orderId));
        Assert.Equal(((int)ShipmentStatus.SubmitFailed, 5), await TrangThaiVaDemAsync(cuId));
    }

    // ═════════════════════════ TC-98 (a) — lịch sử lẫn dưới trần ⇒ A5 ═════════════════════════

    [Fact]
    public async Task TC98_a_BR028_BR022_D109_4_Lich_su_lan_Transient_roi_Rejected_duoi_tran__A5_tra_van_don_hien_co__0_Shipment_moi__0_loi_goi_hang__khong_NEM_0108()
    {
        await DatCarrierAsync();
        var orderId = Guid.NewGuid();
        var cuId = await GieoSubmitFailedAsync(orderId, 2, (ShipmentAttemptResult.TransientFailure, Ma0113), (ShipmentAttemptResult.Rejected, Ma0101));
        var p = new ProviderKichBan();

        var dto = await TaoAsync(p, orderId);                                   // KHÔNG NÉM 0108 (chưa vượt trần)

        Assert.Equal(cuId, dto.Id);                                             // A5: trả vận đơn hiện có
        Assert.Equal(1, dto.Generation);
        Assert.Equal(ShipmentStatus.SubmitFailed, dto.Status);
        Assert.Equal(0, p.SoLanTao);                                            // 0 lời gọi tạo
        Assert.Equal(1, await DemVanDonAsync(orderId));                         // 0 Shipment mới
        Assert.Equal(((int)ShipmentStatus.SubmitFailed, 2), await TrangThaiVaDemAsync(cuId));
        Assert.Equal(2, await DemAttemptAsync(cuId));
    }

    // ═════════════════════════ SHP-003 TC-37 — vận đơn Generation = 2 đọc COD MỚI của đơn ═════════════════════════

    /// <summary>Đường Sales THẬT (<c>OrderShippingDirectory</c>) cho số tiền; chỉ bù snapshot giao vì <c>Order</c> chưa có (<c>D-514</c>).</summary>
    private sealed class DonThatCoDiaChi(IOrderShippingDirectory that) : IOrderShippingDirectory
    {
        public async Task<OrderShippingSourceDto?> GetAsync(Guid orderId, CancellationToken ct = default)
            => await that.GetAsync(orderId, ct) is { } don
                ? don with { OrderWeightGram = 1000, Lines = Don(orderId).Lines, Delivery = Don(orderId).Delivery }
                : null;
    }

    [Fact]
    public async Task TC37_doi_COD_Confirmed_roi_tao_lai__Generation_2_mang_COD_moi()
    {
        await DatCarrierAsync();
        var orderId = Guid.NewGuid();
        using (var scope = ha.Di.CreateScope())
        {
            var sp = scope.ServiceProvider;
            using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
            var order = new eCommerce.Orders.Order(orderId, "COD-" + orderId.ToString("N")[..16], "pos");
            order.DatVanChuyen(codAmount: 250000m);
            await sp.GetRequiredService<IRepository<eCommerce.Orders.Order, Guid>>().InsertAsync(order, autoSave: true);
            await uow.CompleteAsync();
        }

        static IOrderShippingDirectory ThuMuc(IServiceProvider sp) => new DonThatCoDiaChi(sp.GetRequiredService<IOrderShippingDirectory>());

        // Vận đơn generation 1 (SubmitFailed toàn Rejected ⇒ được tạo lại) mang COD cũ.
        var cuId = await GieoSubmitFailedAsync(orderId, 1, (ShipmentAttemptResult.Rejected, Ma0102));

        using (var scope = ha.Di.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<eCommerce.Application.Sales.OrderCodAdjustmentHandler>().HandleEventAsync(new eCommerce.ShippingHub.Events.CodAdjustmentConfirmedEto
            {
                EventId = Guid.NewGuid(), AggregateId = Guid.NewGuid(), TenantId = null, OrderId = orderId, ShipmentId = cuId,
                ProviderCode = "ghn", OldCodAmount = 250000m, NewCodAmount = 300000m, Currency = "VND",
            });
        }

        var dto = await TaoAsync(new ProviderKichBan(), orderId, ThuMuc);

        Assert.Equal(2, dto.Generation);
        Assert.Equal(1, await DemAsync("""select count(*) from "ShpShipments" where "Id" = $1 and "CodAmount" = 300000""", dto.Id));
        Assert.Equal(1, await DemAsync("""select count(*) from "ShpShipments" where "Id" = $1 and "CodAmount" = 250000""", cuId));
    }
}
