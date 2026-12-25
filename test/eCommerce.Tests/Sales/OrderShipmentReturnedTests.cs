using System.Diagnostics.Metrics;
using System.Reflection;
using System.Text.Json;
using eCommerce.Application.Sales;
using eCommerce.Kernel.Observability;
using eCommerce.Marketplace;
using eCommerce.Messaging;
using eCommerce.Messaging.DeadLetter;
using eCommerce.Messaging.Idempotency;
using eCommerce.Orders;
using eCommerce.ShippingHub.Events;
using eCommerce.ShippingHub.Shipments;
using eCommerce.ShippingHub.Tests;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Tests.AddressSync.HaTang;
using eCommerce.Tests.Pricing.HaTang;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;

namespace eCommerce.Tests.Sales;

/// <summary>
/// `SAL-006` lát `W30-2h` — handler `ShipmentReturnedEto` (`SAL-006-arch` §5.7, `D-651`): TC-12, TC-46, TC-47 ở tầng dịch vụ và vế Sales
/// của `shp-002` TC-32. Commit/rollback thật thuộc tầng Integration PostgreSQL.
/// Phủ `BR-SAL-006-002` (đơn chỉ đổi qua hàm miền), `BR-SAL-006-003` (biên vào idempotent), `BR-SAL-006-014` (mã tương quan).
/// </summary>
public class OrderShipmentReturnedTests
{
    private static readonly Guid TenantA = Guid.Parse("aaaaaaa0-0000-0000-0000-00000000000a");
    private static readonly Guid TenantB = Guid.Parse("bbbbbbb0-0000-0000-0000-00000000000b");
    private const string CorrelationSuKien = "corr-shp-qa";

    private sealed class NhatKy<T> : ILogger<T>
    {
        public List<(LogLevel Muc, string Tin)> Dong { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Dong.Add((logLevel, formatter(state, exception)));
    }

    /// <summary>Bọc kho đơn giả: lưu đơn NÉM lỗi đã đặt (lỗi DB, xung đột phiên bản).</summary>
    public class KhoLuuHong : DispatchProxy
    {
        public object Trong { get; set; } = null!;
        public Exception? Loi { get; set; }

        protected override object? Invoke(MethodInfo? method, object?[]? args)
            => method!.Name == "UpdateAsync" && Loi is not null ? Task.FromException<Order>(Loi) : method.Invoke(Trong, args);
    }

    private sealed class Rig : IDisposable
    {
        public KhoLuuHong LuuHong { get; }
        public TenantDiaChiCoChange Tenant { get; } = new();
        public OrderCodAdjustmentTests.RepoDonProxy Kho { get; }
        public UowManagerTra Uow { get; } = new();
        public RepoGia<DeadLetterMessage> Dlq { get; } = new();
        public CodRepoProxy<DeadLetterMessage> DlqProxy { get; }
        public InMemoryIdempotencyStore KhoGuard { get; } = new();
        public KhoaPhanTanGia Khoa { get; } = new();
        public CorrelationGia Correlation { get; } = new("corr-nen");
        public NhatKy<OrderShipmentReturnedHandler> Log { get; } = new();
        public List<string> Metric { get; } = [];
        public int SoLanCommit { get; private set; }
        public OrderShipmentReturnedHandler Sut { get; }

        private readonly MeterListener _listener = new();

        public Rig()
        {
            var repo = DispatchProxy.Create<IRepository<Order, Guid>, OrderCodAdjustmentTests.RepoDonProxy>();
            Kho = (OrderCodAdjustmentTests.RepoDonProxy)(object)repo;
            Kho.Tenant = Tenant;
            var trong = repo;
            repo = DispatchProxy.Create<IRepository<Order, Guid>, KhoLuuHong>();
            LuuHong = (KhoLuuHong)(object)repo;
            LuuHong.Trong = trong;
            var (dlqRepo, dlqProxy) = CodRepoProxy<DeadLetterMessage>.Tao(Dlq);
            DlqProxy = dlqProxy;
            Uow.KhiCommit = () => SoLanCommit++;

            var meter = new Meter("w302h-" + Guid.NewGuid());
            _listener.InstrumentPublished = (ins, l) =>
            {
                if (ReferenceEquals(ins.Meter, meter))
                {
                    l.EnableMeasurementEvents(ins);
                }
            };
            _listener.SetMeasurementEventCallback<long>((ins, so, nhan, _) =>
                Metric.Add($"{ins.Name}|{string.Join(',', nhan.ToArray().Select(x => $"{x.Key}={x.Value}"))}|{so}"));
            _listener.Start();

            var guard = new IdempotencyGuard(KhoGuard, Khoa, new ShpFixedClockQa(new DateTime(2026, 12, 25, 0, 0, 0, DateTimeKind.Utc)));
            var dlq = new DeadLetterWriter(dlqRepo, SimpleGuidGenerator.Instance, Uow, Correlation, NullLogger<DeadLetterWriter>.Instance);
            Sut = new OrderShipmentReturnedHandler(
                repo, new OrderFulfillmentTransition(repo, new CongDiemGia()), guard, dlq, Uow, Tenant, Correlation, Log,
                new eCommerceMetrics(meter));
        }

        public Order Them(FulfillmentStatus trangThai, Guid? tenant = null)
        {
            var don = Don(trangThai, tenant);
            Kho.Don[don.Id] = don;
            return don;
        }

        public void Dispose() => _listener.Dispose();
    }

    private static Order Don(FulfillmentStatus den, Guid? tenant = null)
    {
        var don = new Order(Guid.NewGuid(), "WEB-" + Guid.NewGuid().ToString("N")[..8], "web", tenant);
        FulfillmentStatus[] duongChung =
            [FulfillmentStatus.Confirmed, FulfillmentStatus.Packing, FulfillmentStatus.AwaitingPickup, FulfillmentStatus.OutForDelivery];
        FulfillmentStatus[] duong = den switch
        {
            FulfillmentStatus.Pending => [],
            FulfillmentStatus.Delivered => [.. duongChung, FulfillmentStatus.Delivered],
            FulfillmentStatus.DeliveryFailed => [.. duongChung, FulfillmentStatus.DeliveryFailed],
            FulfillmentStatus.Returning => [.. duongChung, FulfillmentStatus.Returning],
            FulfillmentStatus.ReturnConfirmed => [.. duongChung, FulfillmentStatus.Returning, FulfillmentStatus.ReturnConfirmed],
            FulfillmentStatus.Returned =>
                [.. duongChung, FulfillmentStatus.Returning, FulfillmentStatus.ReturnConfirmed, FulfillmentStatus.Returned],
            _ => duongChung[..(Array.IndexOf(duongChung, den) + 1)]
        };

        foreach (var buoc in duong)
        {
            don.ChuyenThucHien(buoc, StatusActorType.SystemJob, null, "DUNG");
        }

        Assert.Equal(den, don.FulfillmentStatus);
        return don;
    }

    private static void Dat(Order don, string ten, object giaTri) => typeof(Order).GetProperty(ten)!.SetValue(don, giaTri);

    private static ShipmentReturnedEto SuKien(
        Order don, string maVanDon = "T1", ShipmentStatusSource nguon = ShipmentStatusSource.Reconciliation, bool daXacNhan = true) => new()
    {
        TenantId = don.TenantId,
        OrderId = don.Id,
        ShipmentId = Guid.NewGuid(),
        ProviderCode = "ghn",
        TrackingCode = maVanDon,
        FromStatus = ShipmentStatus.Delivered,          // cố ý sai: đường đi phải tính từ trạng thái của ĐƠN
        ToStatus = ShipmentStatus.Returned,
        StatusSource = nguon,
        ConfirmedAtUtc = daXacNhan ? new DateTime(2026, 12, 25, 0, 0, 0, DateTimeKind.Utc) : null,
        CorrelationId = CorrelationSuKien,
    };

    private static List<OrderStatusHistory> Moi(Order don, int truoc) => [.. don.StatusHistory.Skip(truoc)];

    // ───────────────────────────── TC-12: chưa đối soát ─────────────────────────────

    [Theory]
    [InlineData(ShipmentStatusSource.Webhook, false)]
    [InlineData(ShipmentStatusSource.Webhook, true)]
    [InlineData(ShipmentStatusSource.Pull, true)]
    [InlineData(ShipmentStatusSource.Command, true)]
    [InlineData(ShipmentStatusSource.Reconciliation, false)]
    [InlineData(ShipmentStatusSource.Manual, false)]
    public async Task TC12_chua_doi_soat__tu_choi__Warning_va_metric__0_ghi__khong_dau_doc_guard(ShipmentStatusSource nguon, bool daXacNhan)
    {
        using var r = new Rig();
        var don = r.Them(FulfillmentStatus.OutForDelivery);
        var truoc = don.StatusHistory.Count;

        await r.Sut.HandleEventAsync(SuKien(don, nguon: nguon, daXacNhan: daXacNhan));

        Assert.Equal(FulfillmentStatus.OutForDelivery, don.FulfillmentStatus);
        Assert.Empty(Moi(don, truoc));
        Assert.Equal((0, 0, 0), (r.Kho.SoLanSua, r.SoLanCommit, r.Dlq.SoLanChen));
        Assert.Contains("[SAL-006-HANG-HOAN-CHUA-XAC-NHAN]", Assert.Single(r.Log.Dong, x => x.Muc == LogLevel.Warning).Tin);
        Assert.Equal(["messaging_inbox_failed_total|module=sales,reason=shipment_return_unconfirmed|1"], r.Metric);

        // Bản đã đối soát của cùng vận đơn tới sau vẫn áp được.
        await r.Sut.HandleEventAsync(SuKien(don));
        Assert.Equal(FulfillmentStatus.ReturnConfirmed, don.FulfillmentStatus);
    }

    // ───────────────────────────── TC-46: đường đi ─────────────────────────────

    [Theory]
    [InlineData(FulfillmentStatus.AwaitingPickup, 3, ShipmentStatusSource.Reconciliation)]
    [InlineData(FulfillmentStatus.OutForDelivery, 2, ShipmentStatusSource.Reconciliation)]
    [InlineData(FulfillmentStatus.DeliveryFailed, 2, ShipmentStatusSource.Manual)]
    [InlineData(FulfillmentStatus.Returning, 1, ShipmentStatusSource.Reconciliation)]
    public async Task TC46_i_iv_vi__toi_ReturnConfirmed__SystemJob__giao_lai_0_lich_su(
        FulfillmentStatus tu, int soDong, ShipmentStatusSource nguon)
    {
        using var r = new Rig();
        var don = r.Them(tu, TenantA);
        var truoc = don.StatusHistory.Count;
        var trucKhac = (don.PaymentStatus, don.ReconciliationStatus, don.ReturnStatus, don.IsCancelled);
        r.Tenant.Id = TenantB;   // ngữ cảnh của nơi giao sự kiện không được ảnh hưởng
        var e = SuKien(don, nguon: nguon);

        await r.Sut.HandleEventAsync(e);

        var moi = Moi(don, truoc);
        Assert.Equal(FulfillmentStatus.ReturnConfirmed, don.FulfillmentStatus);
        Assert.Equal(soDong, moi.Count);
        Assert.All(moi, x => Assert.Equal(("SystemJob", (Guid?)null, "VAN_DON_HOAN", CorrelationSuKien),
            (x.ActorType, x.ActorId, x.ReasonCode, x.CorrelationId)));
        // Đúng cạnh, đúng thứ tự, bắt đầu từ trạng thái của ĐƠN.
        FulfillmentStatus[] dich =
            [FulfillmentStatus.OutForDelivery, FulfillmentStatus.Returning, FulfillmentStatus.ReturnConfirmed];
        Assert.Equal(dich[^soDong..].Select(x => (int)x), moi.Select(x => x.ToStatus));
        Assert.Equal(new[] { (int)tu }.Concat(moi.SkipLast(1).Select(x => x.ToStatus)), moi.Select(x => x.FromStatus));
        // `shp-002` TC-32 vế Sales: không bước nào nhập kho; `NhapHangHoan` chỉ có khi nhân viên đếm rồi chuyển `Returned`.
        Assert.All(moi, x => Assert.Equal(
            OrderStateMachine.TacDongKho.Khong, OrderStateMachine.TacDongKhoKhiVao((FulfillmentStatus)x.ToStatus)));
        Assert.Equal(OrderStateMachine.TacDongKho.NhapHangHoan, OrderStateMachine.TacDongKhoKhiVao(FulfillmentStatus.Returned));
        Assert.Equal(trucKhac, (don.PaymentStatus, don.ReconciliationStatus, don.ReturnStatus, don.IsCancelled));
        Assert.Equal(1, r.Kho.SoLanSua);
        Assert.Equal(TenantB, r.Tenant.Id);
        Assert.Contains((true, true), r.Uow.LanBegin);
        Assert.Equal(1, r.SoLanCommit);

        // Bản ghi guard: phạm vi `SHP`, khoá mang tenant, nhà cung cấp, mã vận đơn.
        Assert.NotNull(await r.KhoGuard.TimAsync(IdempotencyKey.Cua("SHP", $"{TenantA}:ghn:T1:Returned")));

        await r.Sut.HandleEventAsync(e);
        Assert.Equal(soDong, Moi(don, truoc).Count);
        Assert.Equal(1, r.Kho.SoLanSua);
        Assert.Equal(0, r.Dlq.SoLanChen);
    }

    [Theory]
    [InlineData(FulfillmentStatus.ReturnConfirmed, false)]
    [InlineData(FulfillmentStatus.Returned, false)]
    [InlineData(FulfillmentStatus.ReturnConfirmed, true)]     // bước 1 đứng trước bước 2: đơn đã kết thúc nhưng hàng đã về ⇒ bỏ qua
    public async Task TC46_v__da_ve_hang__bo_qua__log_Information__0_ghi(FulfillmentStatus tu, bool daHuy)
    {
        using var r = new Rig();
        var don = r.Them(tu);
        if (daHuy)
        {
            Dat(don, nameof(Order.IsCancelled), true);
        }

        var truoc = don.StatusHistory.Count;

        await r.Sut.HandleEventAsync(SuKien(don));

        Assert.Equal(tu, don.FulfillmentStatus);
        Assert.Empty(Moi(don, truoc));
        Assert.Equal((0, 0), (r.Kho.SoLanSua, r.Dlq.SoLanChen));
        Assert.Contains(r.Log.Dong, x => x.Muc == LogLevel.Information && x.Tin.Contains("[SAL-006-HANG-HOAN-BO-QUA]"));
    }

    // ───────────────────────────── TC-57: cùng vận đơn, khác đơn ⇒ DLQ (`D-674`) ─────────────────────────────

    /// <summary>`BR-SAL-006-003`: xung đột khoá idempotent là lỗi tất định ⇒ một dòng DLQ rồi kết thúc, sự kiện sau vẫn chạy.</summary>
    [Fact]
    public async Task TC57_cung_van_don_tro_sang_don_khac__mot_dong_DLQ_XungDotPayload__khong_NEM__khong_doi()
    {
        using var r = new Rig();
        var a = r.Them(FulfillmentStatus.Returning, TenantA);
        var b = r.Them(FulfillmentStatus.Returning, TenantA);
        var c = r.Them(FulfillmentStatus.Returning, TenantA);
        await r.Sut.HandleEventAsync(SuKien(a));
        var (lichSuA, lichSuB) = (a.StatusHistory.Count, b.StatusHistory.Count);
        var e = SuKien(b);

        await r.Sut.HandleEventAsync(e);

        Assert.Equal((FulfillmentStatus.ReturnConfirmed, lichSuA), (a.FulfillmentStatus, a.StatusHistory.Count));
        Assert.Equal((FulfillmentStatus.Returning, lichSuB), (b.FulfillmentStatus, b.StatusHistory.Count));
        Assert.Equal(1, r.Kho.SoLanSua);          // chỉ lần của A
        Assert.Equal(2, r.SoLanCommit);           // A và DLQ; UoW của guard cho B bị bỏ
        var dong = Assert.Single(r.Dlq.TatCa);
        Assert.Equal(("ShipmentReturnedEto", "SHP:ghn:T1:Returned", LyDoVaoDlq.XungDotPayload, (Guid?)TenantA, CorrelationSuKien),
            (dong.TenSuKien, dong.KhoaNghiepVu, dong.LyDo, dong.TenantId, dong.CorrelationId));
        Assert.Contains(MessagingErrorCodes.PayloadConflict, dong.MoTaLyDo);
        Assert.Contains("đã được xử lý cho đơn khác", dong.MoTaLyDo);
        var phatLai = JsonSerializer.Deserialize<ShipmentReturnedEto>(dong.PayloadJson)!;
        Assert.Equal((b.Id, e.ShipmentId, e.TrackingCode), (phatLai.OrderId, phatLai.ShipmentId, phatLai.TrackingCode));

        await r.Sut.HandleEventAsync(SuKien(c, "T2"));

        Assert.Equal(FulfillmentStatus.ReturnConfirmed, c.FulfillmentStatus);
        Assert.Single(r.Dlq.TatCa);
    }

    [Fact]
    public async Task TC57_cung_van_don_khac_don__ghi_DLQ_hong__NEM__0_ghi__phat_lai_duoc()
    {
        using var r = new Rig();
        var a = r.Them(FulfillmentStatus.Returning);
        var b = r.Them(FulfillmentStatus.Returning);
        await r.Sut.HandleEventAsync(SuKien(a));
        var lichSuB = b.StatusHistory.Count;
        var e = SuKien(b);
        r.DlqProxy.TruocChen = _ => throw new InvalidOperationException("DLQ hỏng (giả)");

        var loi = await Assert.ThrowsAsync<InvalidOperationException>(() => r.Sut.HandleEventAsync(e));

        Assert.Equal("DLQ hỏng (giả)", loi.Message);
        Assert.Equal((1, 1, 0), (r.SoLanCommit, r.Kho.SoLanSua, r.Dlq.SoLanChen));
        Assert.Equal((FulfillmentStatus.Returning, lichSuB), (b.FulfillmentStatus, b.StatusHistory.Count));

        r.DlqProxy.TruocChen = null;
        await r.Sut.HandleEventAsync(e);
        Assert.Equal(LyDoVaoDlq.XungDotPayload, Assert.Single(r.Dlq.TatCa).LyDo);
    }

    // ───────────────────────────── TC-47: không có đường đi ⇒ DLQ ─────────────────────────────

    private static void MotDongDlq(Rig r, Order don, ShipmentReturnedEto e)
    {
        var dong = Assert.Single(r.Dlq.TatCa);
        Assert.Equal(("ShipmentReturnedEto", "SHP:ghn:T1:Returned", LyDoVaoDlq.Khac, don.TenantId, CorrelationSuKien),
            (dong.TenSuKien, dong.KhoaNghiepVu, dong.LyDo, dong.TenantId, dong.CorrelationId));
        Assert.Equal(typeof(ShipmentReturnedEto), new DeadLetterEventTypeResolver().Giai(dong.TenSuKien));
        var phatLai = JsonSerializer.Deserialize<ShipmentReturnedEto>(dong.PayloadJson)!;
        Assert.Equal((e.OrderId, e.TrackingCode, e.StatusSource, e.ConfirmedAtUtc, e.TenantId),
            (phatLai.OrderId, phatLai.TrackingCode, phatLai.StatusSource, phatLai.ConfirmedAtUtc, phatLai.TenantId));
        // Chỉ UoW của DLQ được commit: UoW của guard + đơn bị bỏ.
        Assert.Equal(1, r.SoLanCommit);
    }

    [Theory]
    [InlineData(FulfillmentStatus.Pending)]
    [InlineData(FulfillmentStatus.Confirmed)]
    [InlineData(FulfillmentStatus.Packing)]
    [InlineData(FulfillmentStatus.Delivered)]     // (i)
    public async Task TC47_i__khong_co_duong_di__mot_dong_DLQ__don_khong_doi__khong_NEM(FulfillmentStatus tu)
    {
        using var r = new Rig();
        var don = r.Them(tu, TenantA);
        var truoc = don.StatusHistory.Count;
        var e = SuKien(don);

        await r.Sut.HandleEventAsync(e);

        Assert.Equal(tu, don.FulfillmentStatus);
        Assert.Empty(Moi(don, truoc));
        Assert.Equal(0, r.Kho.SoLanSua);
        MotDongDlq(r, don, e);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]      // đơn có thật nhưng thuộc tenant khác
    public async Task TC47_ii__khong_thay_don__mot_dong_DLQ(bool donTenantKhac)
    {
        using var r = new Rig();
        var don = Don(FulfillmentStatus.Returning, TenantA);
        if (donTenantKhac)
        {
            r.Kho.Don[don.Id] = don;
        }

        var e = SuKien(don);
        e.TenantId = TenantB;

        await r.Sut.HandleEventAsync(e);

        Assert.Equal(FulfillmentStatus.Returning, don.FulfillmentStatus);
        Assert.Equal(TenantB, Assert.Single(r.Dlq.TatCa).TenantId);
    }

    [Fact]
    public async Task TC47_iii__sau_mot_dong_DLQ__su_kien_don_khac_van_chay()
    {
        using var r = new Rig();
        var hong = r.Them(FulfillmentStatus.Delivered);
        var sau = r.Them(FulfillmentStatus.Returning);

        await r.Sut.HandleEventAsync(SuKien(hong));
        await r.Sut.HandleEventAsync(SuKien(sau, "T2"));

        Assert.Equal(FulfillmentStatus.ReturnConfirmed, sau.FulfillmentStatus);
        Assert.Single(r.Dlq.TatCa);
    }

    [Fact]
    public async Task TC47_iv__ghi_DLQ_hong__NEM__0_ghi__phat_lai_duoc()
    {
        using var r = new Rig();
        var don = r.Them(FulfillmentStatus.Delivered);
        var e = SuKien(don);
        r.DlqProxy.TruocChen = _ => throw new InvalidOperationException("DLQ hỏng (giả)");

        var loi = await Assert.ThrowsAsync<InvalidOperationException>(() => r.Sut.HandleEventAsync(e));

        Assert.Equal("DLQ hỏng (giả)", loi.Message);
        Assert.Equal((0, 0, 0), (r.SoLanCommit, r.Kho.SoLanSua, r.Dlq.SoLanChen));

        r.DlqProxy.TruocChen = null;
        await r.Sut.HandleEventAsync(e);
        Assert.Single(r.Dlq.TatCa);
    }

    [Theory]
    [InlineData(FulfillmentStatus.AwaitingPickup, ReturnStatus.Returned)]
    [InlineData(FulfillmentStatus.AwaitingPickup, ReturnStatus.ReturnRejected)]
    [InlineData(FulfillmentStatus.AwaitingPickup, ReturnStatus.Cancelled)]
    [InlineData(FulfillmentStatus.AwaitingPickup, null)]                              // `IsCancelled`
    [InlineData(FulfillmentStatus.OutForDelivery, ReturnStatus.Returned)]
    [InlineData(FulfillmentStatus.OutForDelivery, null)]
    public async Task TC47_v__don_da_ket_thuc_ma_truc_1_con_do_dang__DLQ__khong_NEM_Order_0006(
        FulfillmentStatus truc1, ReturnStatus? trucKetThuc)
    {
        using var r = new Rig();
        var don = r.Them(truc1);
        if (trucKetThuc is { } t)
        {
            Dat(don, nameof(Order.ReturnStatus), t);
        }
        else
        {
            Dat(don, nameof(Order.IsCancelled), true);
        }

        var truoc = don.StatusHistory.Count;
        var e = SuKien(don);

        await r.Sut.HandleEventAsync(e);

        Assert.Equal(truc1, don.FulfillmentStatus);
        Assert.Empty(Moi(don, truoc));
        MotDongDlq(r, don, e);
    }

    [Fact]
    public async Task Guard_dang_ban__NEM_de_inbox_thu_lai__0_ghi_0_DLQ()
    {
        using var r = new Rig();
        var don = r.Them(FulfillmentStatus.Returning);
        r.Khoa.LuonBan = true;

        var loi = await Assert.ThrowsAsync<BusinessException>(() => r.Sut.HandleEventAsync(SuKien(don)));

        Assert.Equal(MessagingErrorCodes.DangXuLy, loi.Code);
        Assert.Equal((0, 0), (r.SoLanCommit, r.Dlq.SoLanChen));
        Assert.Equal(FulfillmentStatus.Returning, don.FulfillmentStatus);
    }
    [Theory]
    [InlineData(ReturnStatus.ReturnRequested)]
    [InlineData(ReturnStatus.ReturnApproved)]
    [InlineData(ReturnStatus.PartiallyReturned)]
    public async Task Truc_4_chua_ket_thuc__van_toi_ReturnConfirmed__khong_DLQ(ReturnStatus truc4)
    {
        using var r = new Rig();
        var don = r.Them(FulfillmentStatus.Returning);
        Dat(don, nameof(Order.ReturnStatus), truc4);

        await r.Sut.HandleEventAsync(SuKien(don));

        Assert.Equal((FulfillmentStatus.ReturnConfirmed, truc4), (don.FulfillmentStatus, don.ReturnStatus));
        Assert.Equal(0, r.Dlq.SoLanChen);
    }

    /// <summary>`D-651` (4): lỗi DB và xung đột phiên bản KHÔNG phải "không có đường đi" ⇒ NÉM, cấm đẩy DLQ.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Loi_DB_khi_luu_don__NEM_de_inbox_thu_lai__0_DLQ_0_commit(bool xungDot)
    {
        using var r = new Rig();
        var don = r.Them(FulfillmentStatus.Returning);
        r.LuuHong.Loi = xungDot ? new AbpDbConcurrencyException("xung đột (giả)") : new InvalidOperationException("DB hỏng (giả)");

        var loi = await Assert.ThrowsAnyAsync<Exception>(() => r.Sut.HandleEventAsync(SuKien(don)));

        Assert.Same(r.LuuHong.Loi, loi);
        Assert.Equal((0, 0), (r.SoLanCommit, r.Dlq.SoLanChen));
    }

    [Fact]
    public async Task Hai_tenant_trung_ma_van_don__moi_ben_ap_rieng()
    {
        using var r = new Rig();
        var a = r.Them(FulfillmentStatus.Returning, TenantA);
        var b = r.Them(FulfillmentStatus.Returning, TenantB);

        await r.Sut.HandleEventAsync(SuKien(a));
        await r.Sut.HandleEventAsync(SuKien(b));

        Assert.Equal((FulfillmentStatus.ReturnConfirmed, FulfillmentStatus.ReturnConfirmed), (a.FulfillmentStatus, b.FulfillmentStatus));
    }

    /// <summary>`D-666` (1): cột `CorrelationId` là 64 ký tự; mã dài hơn mà không cắt thì sự kiện hỏng mãi vì lỗi DB.</summary>
    [Theory]
    [InlineData(FulfillmentStatus.Returning)]     // lịch sử đơn
    [InlineData(FulfillmentStatus.Delivered)]     // dòng DLQ
    public async Task D666_ma_tuong_quan_cua_su_kien_dai__cat_con_64__tra_lai_ma_cu(FulfillmentStatus tu)
    {
        using var r = new Rig();
        var don = r.Them(tu);
        var truoc = don.StatusHistory.Count;
        var e = SuKien(don);
        e.CorrelationId = new string('x', 100);

        await r.Sut.HandleEventAsync(e);

        var ma = tu == FulfillmentStatus.Returning
            ? Assert.Single(Moi(don, truoc)).CorrelationId
            : Assert.Single(r.Dlq.TatCa).CorrelationId;
        Assert.Equal(new string('x', 64), ma);
        Assert.Equal("corr-nen", r.Correlation.Get());
    }
}
