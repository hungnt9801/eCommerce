using System.Diagnostics.Metrics;
using eCommerce.Application.Sales;
using eCommerce.Kernel.Observability;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Orders;
using eCommerce.PaymentHub;
using eCommerce.Sales;
using eCommerce.Sales.Dtos;
using eCommerce.Settings;
using eCommerce.Tests.AddressSync.HaTang;
using eCommerce.Tests.Pricing.HaTang;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;
using Volo.Abp.Users;

namespace eCommerce.Tests.Sales;

/// <summary>
/// Bộ dựng cho `SAL-006` lát `W30-2f`: app service và dịch vụ miền thật, cổng `PaymentHub` giả, repository trong bộ nhớ.
/// Repository trong bộ nhớ **không** rollback: điều gì còn lại trong DB sau lỗi thì đo ở `eCommerce.IntegrationTests`.
/// </summary>
internal sealed class BoHoanQuaCong : IDisposable
{
    public static readonly Guid Ai = Guid.NewGuid();

    public RepoGia<OrderReturn> Phieu { get; } = new();
    public RepoGia<OrderReturnLine> Dong { get; } = new();
    public RepoGia<OrderReturnHistory> LichSu { get; } = new();
    public RepoGia<OrderRefund> LanHoan { get; } = new();
    public CongHoanTienGia Cong { get; } = new();
    public SuKienPhieuTraGia SuKien { get; } = new();
    public UowManagerTra Uow { get; } = new();
    public KhoaPhanTanGia Khoa { get; } = new();
    public CorrelationGia Correlation { get; } = new("corr-2f");
    public List<string> Metric { get; } = [];
    public Meter Meter { get; }
    public eCommerceMetrics Metrics { get; }
    public OrderReturn P { get; }
    public OrderReturnService XuLy { get; }
    public OrderReturnAppService Sut { get; }

    /// <summary>Số UoW đã commit thành công hoặc đang cố commit.</summary>
    public int SoLanCommit { get; private set; }

    private readonly MeterListener _listener = new();

    /// <summary>
    /// Phiếu 2 × 100.000, đã duyệt; đơn đã thu 200.000 qua cổng, cờ hoàn qua cổng bật. <paramref name="daDuyet"/> = `false` ⇒
    /// phiếu còn `Requested`, hàng ở trạng thái ban đầu và <paramref name="hang"/> bị bỏ qua.
    /// </summary>
    public BoHoanQuaCong(
        ReturnGoodsStatus hang = ReturnGoodsStatus.Received,
        string? bat = "true",
        string? toiDa = null,
        string? doiNhanHang = "true",
        decimal? daThu = 200_000m,
        string kenh = "web",
        bool daDuyet = true)
    {
        var don = new Order(Guid.NewGuid(), "WEB-W302F", "web");
        P = new OrderReturn(Guid.NewGuid(), don.Id, "RT-1", kenh, Guid.NewGuid(), "HANG_LOI", null, "K", new string('a', 64), "Staff", Ai);
        var dong = new OrderReturnLine(Guid.NewGuid(), P.Id, Guid.NewGuid(), "SKU-1", 2, 100_000m, 0m, 0m, 2, 0);
        P.KhoiTaoTienHoan(200_000m);
        if (daDuyet)
        {
            P.Duyet("Staff", Ai);
            if (hang is ReturnGoodsStatus.Received or ReturnGoodsStatus.PartiallyReceived)
            {
                var du = hang == ReturnGoodsStatus.Received;
                P.NhanHang("Staff", Ai, 1, [(dong, du ? 2 : 1, ReturnDisposition.Restock)], du, DateTime.UtcNow);
            }
            else
            {
                Dat(P, nameof(OrderReturn.GoodsStatus), hang);
            }
        }

        Phieu.Them(P);
        Dong.Them(dong);
        var rDon = new RepoGia<Order>();
        rDon.Them(don);

        if (daThu is { } tien)
        {
            Cong.SoDu = new RefundableBalanceDto
            {
                PaymentTransactionId = Guid.NewGuid(), ProviderCode = "vnpay", Currency = "VND", CollectedAmount = tien
            };
        }

        Meter = new Meter("w302f-" + Guid.NewGuid());
        _listener.InstrumentPublished = (ins, l) =>
        {
            if (ReferenceEquals(ins.Meter, Meter))
            {
                l.EnableMeasurementEvents(ins);
            }
        };
        _listener.SetMeasurementEventCallback<long>((ins, so, nhan, _) =>
            Metric.Add($"{ins.Name}|{string.Join(',', nhan.ToArray().Select(x => $"{x.Key}={x.Value}"))}|{so}"));
        _listener.Start();
        Metrics = new eCommerceMetrics(Meter);
        Uow.KhiCommit = () => SoLanCommit++;

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Metrics);
        services.AddSingleton<IUnitOfWorkManager>(Uow);
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        services.AddSingleton<IOrderReturnEventPublisher>(SuKien);
        services.AddSingleton<IRepository<OrderRefund, Guid>>(LanHoan);
        services.AddSingleton<ISettingProvider>(new SettingGia(new()
        {
            [TenChinhSach.TraHang_BatHoanQuaCong] = bat,
            [TenChinhSach.TraHang_SoLanHoanToiDa] = toiDa,
            [TenChinhSach.TraHang_DoiNhanHangMoiHoan] = doiNhanHang
        }));
        services.AddSingleton<ICurrentUser>(new NguoiDungDiaChiGia { Id = Ai });
        services.AddSingleton<ICorrelationIdProvider>(Correlation);
        var lazy = new AbpLazyServiceProvider(services.BuildServiceProvider());
        XuLy = new OrderReturnService(
            Phieu, Dong, LichSu, rDon, new RepoGia<OrderLine>(), Khoa,
            new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance)) { LazyServiceProvider = lazy };
        Sut = new OrderReturnAppService(Phieu, Dong, XuLy, null!, new CongDiemGia(), LanHoan, Cong, Correlation)
        {
            LazyServiceProvider = lazy
        };
    }

    public static void Dat(object entity, string ten, object? giaTri) => entity.GetType().GetProperty(ten)!.SetValue(entity, giaTri);

    public Task<OrderReturnDto> HoanCongAsync(int lan, decimal soTien)
        => Sut.HoanQuaCongAsync(P.Id, new HoanQuaCongInput { AttemptNo = lan, SoTien = soTien });

    public async Task<OrderReturnDto> HoanTayAsync(int lan, decimal soTien, string chungTu = "UNC-1")
    {
        using var u = Uow.MoUowNgoai();
        var kq = await Sut.GhiNhanHoanTienAsync(
            P.Id, new GhiNhanHoanTienInput { AttemptNo = lan, SoTien = soTien, EvidenceReference = chungTu });
        await u.CompleteAsync();
        return kq;
    }

    public OrderRefund Lan(int lan) => LanHoan.TatCa.Single(x => x.AttemptNo == lan);

    public List<OrderReturnHistory> LichSuTien => [.. LichSu.TatCa.Where(x => x.Axis == "Refund").OrderBy(x => x.VersionAfter)];

    public void Dispose() => _listener.Dispose();
}
