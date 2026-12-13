using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using eCommerce.Address.Carrier;
using eCommerce.Messaging.Idempotency;
using eCommerce.Kernel.Observability;
using eCommerce.Sales;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Carriers;
using eCommerce.ShippingHub.Shipments;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;
using Volo.Abp;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `SHP-001` lát `W20-2h` ĐỢT 2 (phiên `N242`, vai `qa`) — **Host THẬT trong tiến trình** (`LoyaltyHostFixture`: PostgreSQL 17 + Redis 7 container riêng của Testcontainers,
/// DB sinh bằng `DbMigrator` thật; KHÔNG đụng DB dev). `ShipmentAppService` THẬT (repo/UoW/khoá Redis/`IIdempotencyGuard`/outbox thật); chỉ thay cổng đọc đơn, cửa mã địa chỉ và hãng
/// (provider kịch bản) — không có "allow all". Phủ: TC-05 (đồng thời cùng một đơn ⇒ 1 vận đơn), TC-09 (Pha 2 đã commit trước khi gọi hãng + 0 transaction mở),
/// TC-80 (điểm phát `DuplicateIgnored`/`FeeDiscrepancy` SAU commit Pha 3).
/// </summary>
[Collection("loyalty-host")]
public class ShippingHubLat2hHostTests(LoyaltyHostFixture ha)
{
    // ═════════════════════════ hạ tầng (khuôn `ShippingHubLat2f2HostTests`) ═════════════════════════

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

    /// <summary>Provider kịch bản; <c>Tre</c> ≠ 0 ⇒ trì hoãn (báo <c>DaVao</c> trước) để quan sát DB khi "đang chờ hãng".</summary>
    private sealed class ProviderKichBan : IShippingCarrierProvider
    {
        public Func<CarrierCreateShipmentRequest, CarrierCreateShipmentResult> Tao { get; set; } =
            r => new CarrierCreateShipmentResult(true, false, "GHN-" + r.ClientOrderCode, 25000m, "VND", null, null, null, CarrierFailureKind.None, null);

        public TimeSpan Tre { get; set; }
        public TaskCompletionSource DaVao { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int SoLanTao;
        public string ProviderCode => "ghn";
        public CarrierAddressModel SupportedAddressModel => CarrierAddressModel.Both;
        public Task<CarrierFeeResult> GetFeeAsync(CarrierFeeRequest request, CancellationToken ct = default) => throw new NotSupportedException();

        public async Task<CarrierCreateShipmentResult> CreateShipmentAsync(CarrierCreateShipmentRequest request, CancellationToken ct = default)
        {
            Interlocked.Increment(ref SoLanTao);
            DaVao.TrySetResult();
            if (Tre > TimeSpan.Zero)
                await Task.Delay(Tre, ct);
            return Tao(request);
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
                AllowSimulation = true, // D-532 #4: cấu hình fixture (mô phỏng phải bật rõ).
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

    private ShipmentAppService Dung(IServiceProvider sp, IShippingCarrierProvider provider, Guid orderId)
    {
        var svc = new ShipmentAppService(
            sp.GetRequiredService<IRepository<Shipment, Guid>>(),
            sp.GetRequiredService<IRepository<ShipmentCreateAttempt, Guid>>(),
            sp.GetRequiredService<IRepository<ShpCarrier, Guid>>(),
            new DonGia(id => id == orderId ? Don(orderId) : null),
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
    private async Task<ShipmentDto> TaoAsync(IShippingCarrierProvider provider, Guid orderId)
    {
        using var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        var svc = Dung(sp, provider, orderId);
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

    private async Task<Guid> VanDonCuaDonAsync(Guid orderId)
    {
        await using var cmd = ha.Nguon.CreateCommand("""select "Id" from "ShpShipments" where "OrderId" = $1 order by "Generation" desc limit 1""");
        cmd.Parameters.AddWithValue(orderId);
        return (Guid)(await cmd.ExecuteScalarAsync())!;
    }

    private async Task<int?> TrangThaiAsync(Guid orderId)
    {
        await using var cmd = ha.Nguon.CreateCommand("""select "Status" from "ShpShipments" where "OrderId" = $1 order by "Generation" desc limit 1""");
        cmd.Parameters.AddWithValue(orderId);
        return (int?)await cmd.ExecuteScalarAsync();
    }

    /// <summary>Số kết nối KHÁC (cùng DB) đang ở trạng thái `idle in transaction` — transaction mở nhưng không chạy lệnh (đúng thứ BR-002 cấm trong lúc chờ HTTP).</summary>
    private Task<long> DemTransactionMoAsync()
        => DemAsync("""
            select count(*) from pg_stat_activity
            where datname = current_database() and pid <> pg_backend_pid() and xact_start is not null and state like 'idle in transaction%'
            """);

    private async Task ChenDraftAsync(Guid orderId, decimal? uocTinh)
    {
        using var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
        await sp.GetRequiredService<IRepository<Shipment, Guid>>().InsertAsync(
            new Shipment(Guid.NewGuid(), null, orderId, "DH-" + orderId.ToString("N")[..6], 1, "pos", "ghn", ShipmentCodes.TaoClientOrderCode(orderId, 1),
                250000m, "VND", DateTime.UtcNow, 1000, uocTinh, Snapshot()),
            autoSave: true);
        await uow.CompleteAsync();
    }

    // ═════════════════════════ TC-05 — đồng thời cùng một đơn ═════════════════════════

    /// <summary>
    /// NFR-SHP-001-003 / BR-003/004: `1000` lời gọi cùng `orderId` (song song, tối đa 32 cùng lúc — nhóm kết nối Npgsql mặc định 100) ⇒ đúng 1 `Shipment`, 1 attempt `Created`,
    /// đúng 1 lần gọi hãng, 0 lỗi. Đủ N = 1000 như NFR (không giảm).
    /// </summary>
    [Fact]
    public async Task TC05_NFR003_BR003_BR004_1000_loi_goi_cung_mot_don__dung_1_Shipment_1_attempt_Created_1_lan_goi_hang_0_loi()
    {
        await DatCarrierAsync();
        var p = new ProviderKichBan();
        var orderId = Guid.NewGuid();
        var loi = new ConcurrentBag<string>();
        var ids = new ConcurrentBag<Guid>();

        await Parallel.ForEachAsync(Enumerable.Range(0, 1000), new ParallelOptions { MaxDegreeOfParallelism = 32 }, async (_, _) =>
        {
            try
            {
                ids.Add((await TaoAsync(p, orderId)).Id);
            }
            catch (Exception ex)
            {
                loi.Add(ex.GetType().Name + ": " + ex.Message);
            }
        });

        Assert.True(loi.IsEmpty, $"{loi.Count} lời gọi lỗi, ví dụ: {string.Join(" | ", loi.Distinct().Take(3))}");
        Assert.Equal(1000, ids.Count);
        var id = Assert.Single(ids.Distinct());
        Assert.Equal(1, await DemAsync("""select count(*) from "ShpShipments" where "OrderId" = $1""", orderId));
        Assert.Equal(1, await DemAsync("""select count(*) from "ShpShipmentCreateAttempts" where "ShipmentId" = $1 and "Result" = $2""", id, (int)ShipmentAttemptResult.Created));
        Assert.Equal(1, p.SoLanTao);
        Assert.Equal((int)ShipmentStatus.Created, await TrangThaiAsync(orderId));
    }

    // ═════════════════════════ TC-09 — Pha 2 đã commit, 0 transaction mở lúc chờ hãng ═════════════════════════

    [Fact]
    public async Task TC09_BR002_NFR004_Hang_tre_2s__ket_noi_khac_doc_thay_Submitting_va_0_transaction_mo_cua_request()
    {
        await DatCarrierAsync();

        // Đối chứng của bộ dò: một transaction cố ý mở ở kết nối riêng PHẢI bị thấy — nếu không, "0" bên dưới không có nghĩa.
        await using (var kn = await ha.Nguon.OpenConnectionAsync())
        await using (var tx = await kn.BeginTransactionAsync())
        {
            await using var c = new NpgsqlCommand("select 1", kn, tx);
            await c.ExecuteScalarAsync();
            Assert.True(await DemTransactionMoAsync() >= 1, "bộ dò pg_stat_activity không thấy transaction mở cố ý ⇒ phép đo 0 không đáng tin.");
        }

        Assert.Equal(0, await DemTransactionMoAsync()); // nền: sau khi đóng, không còn transaction nào mở

        var p = new ProviderKichBan { Tre = TimeSpan.FromSeconds(2) };
        var orderId = Guid.NewGuid();
        var tao = Task.Run(() => TaoAsync(p, orderId));

        await p.DaVao.Task.WaitAsync(TimeSpan.FromSeconds(30)); // hãng ĐANG bị gọi (đang trì hoãn 2 s)
        var luc = Stopwatch.StartNew();
        var trangThai = await TrangThaiAsync(orderId);
        var moTrongLucCho = await DemTransactionMoAsync();
        Assert.True(luc.Elapsed < TimeSpan.FromSeconds(1.5), "phép đo phải xảy ra TRONG 2 s chờ hãng.");
        Assert.False(tao.IsCompleted, "request đã xong trước khi đo ⇒ phép đo không nằm trong cửa sổ chờ hãng.");

        Assert.Equal((int)ShipmentStatus.Submitting, trangThai); // Pha 2 đã COMMIT: kết nối khác đọc thấy
        Assert.Equal(0, moTrongLucCho);                          // 0 transaction mở của request lúc chờ hãng

        var dto = await tao;
        Assert.Equal(ShipmentStatus.Created, dto.Status);
        Assert.Equal(1, p.SoLanTao);
    }

    // ═════════════════════════ TC-80 — điểm phát metric sau commit Pha 3 ═════════════════════════

    private sealed class NgheMetric : IDisposable
    {
        private readonly MeterListener _l = new();
        public ConcurrentBag<(string Ten, string? Provider, int? TrangThaiLucPhat)> Ghi { get; } = new();

        public NgheMetric(NpgsqlDataSource nguon, Func<int?> trangThai)
        {
            _l.InstrumentPublished = (i, l) =>
            {
                if (i.Meter.Name == eCommerceMetrics.MeterName
                    && i.Name is eCommerceMetricNames.ShippingShipmentDuplicateIgnoredTotal or eCommerceMetricNames.ShippingFeeDiscrepancyTotal)
                    l.EnableMeasurementEvents(i);
            };
            _l.SetMeasurementEventCallback<long>((i, v, tags, _) =>
            {
                string? provider = null;
                foreach (var t in tags)
                    if (t.Key == eCommerceMetricTags.Provider)
                        provider = t.Value as string;
                for (var k = 0; k < v; k++)
                    Ghi.Add((i.Name, provider, trangThai())); // đọc DB NGAY lúc điểm đo phát ra
            });
            _l.Start();
            _ = nguon;
        }

        public int Dem(string ten) => Ghi.Count(x => x.Ten == ten);

        public void Dispose() => _l.Dispose();
    }

    private int? TrangThaiDongBoAsync(Guid orderId)
    {
        using var cmd = ha.Nguon.CreateCommand("""select "Status" from "ShpShipments" where "OrderId" = $1 order by "Generation" desc limit 1""");
        cmd.Parameters.AddWithValue(orderId);
        return (int?)cmd.ExecuteScalar();
    }

    [Fact]
    public async Task TC80_BR004_Hang_bao_trung_AlreadyExisted__DuplicateIgnored_phat_dung_1_lan_SAU_commit_Pha3_vi_luc_phat_DB_da_Created()
    {
        await DatCarrierAsync();
        var orderId = Guid.NewGuid();
        var p = new ProviderKichBan { Tao = r => new CarrierCreateShipmentResult(true, true, "GHN-DUP-" + r.ClientOrderCode, 25000m, "VND", null, null, null, CarrierFailureKind.None, null) };
        using var nghe = new NgheMetric(ha.Nguon, () => TrangThaiDongBoAsync(orderId));

        var dto = await TaoAsync(p, orderId);

        Assert.Equal(ShipmentStatus.Created, dto.Status);
        Assert.Equal(1, nghe.Dem(eCommerceMetricNames.ShippingShipmentDuplicateIgnoredTotal));
        var diem = Assert.Single(nghe.Ghi, x => x.Ten == eCommerceMetricNames.ShippingShipmentDuplicateIgnoredTotal);
        Assert.Equal("ghn", diem.Provider);
        Assert.Equal((int)ShipmentStatus.Created, diem.TrangThaiLucPhat); // đã commit Pha 3 lúc phát (nếu phát trước commit ⇒ Submitting)
        Assert.Equal(1, await DemAsync("""select count(*) from "ShpShipmentCreateAttempts" where "ShipmentId" = $1 and "Result" = $2""", dto.Id, (int)ShipmentAttemptResult.DuplicateIgnored));
        Assert.Equal(0, nghe.Dem(eCommerceMetricNames.ShippingFeeDiscrepancyTotal)); // Draft do app tạo không có phí ước tính
    }

    [Fact]
    public async Task TC80_BR009_Phi_hang_lech_phi_uoc_tinh__FeeDiscrepancy_phat_1_lan_sau_commit__phi_bang_nhau_thi_0_lan()
    {
        await DatCarrierAsync();

        var orderLech = Guid.NewGuid();
        await ChenDraftAsync(orderLech, uocTinh: 20000m);
        using (var nghe = new NgheMetric(ha.Nguon, () => TrangThaiDongBoAsync(orderLech)))
        {
            var dto = await TaoAsync(new ProviderKichBan(), orderLech); // hãng báo 25000 ≠ ước tính 20000
            Assert.Equal(ShipmentStatus.Created, dto.Status);
            Assert.Equal(25000m, dto.ShippingFee);
            var diem = Assert.Single(nghe.Ghi, x => x.Ten == eCommerceMetricNames.ShippingFeeDiscrepancyTotal);
            Assert.Equal("ghn", diem.Provider);
            Assert.Equal((int)ShipmentStatus.Created, diem.TrangThaiLucPhat);
            Assert.Equal(0, nghe.Dem(eCommerceMetricNames.ShippingShipmentDuplicateIgnoredTotal));
        }

        var orderBang = Guid.NewGuid();
        await ChenDraftAsync(orderBang, uocTinh: 25000m);
        using (var nghe = new NgheMetric(ha.Nguon, () => TrangThaiDongBoAsync(orderBang)))
        {
            var dto = await TaoAsync(new ProviderKichBan(), orderBang); // hãng báo 25000 = ước tính
            Assert.Equal(ShipmentStatus.Created, dto.Status);
            Assert.Equal(0, nghe.Dem(eCommerceMetricNames.ShippingFeeDiscrepancyTotal));
        }
    }
}
