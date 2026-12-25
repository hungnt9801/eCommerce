using eCommerce.Application.Sales;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Orders;
using eCommerce.PaymentHub;
using eCommerce.Sales;
using eCommerce.Sales.Dtos;
using eCommerce.Sales.Events;
using eCommerce.Settings;
using eCommerce.Tests.AddressSync.HaTang;
using eCommerce.Tests.Pricing.HaTang;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;
using Volo.Abp.Users;

namespace eCommerce.Tests.Sales;

/// <summary>
/// `D-666` (`BR-SAL-006-014`, `NFR-SAL-006-008`, `BR-SAL-003-007`): phiếu trả, lịch sử phiếu, lịch sử trục 4 của đơn, lần hoàn
/// và sự kiện mang mã tương quan của thao tác, cắt 64 ký tự. Phát qua `OrderReturnEventPublisher` thật.
/// </summary>
public class OrderReturnCorrelationTests
{
    private static readonly Guid Ai = Guid.NewGuid();

    private sealed class Bo
    {
        public RepoGia<OrderReturn> Phieu { get; } = new();
        public RepoGia<OrderReturnLine> Dong { get; } = new();
        public RepoGia<OrderReturnHistory> LichSu { get; } = new();
        public RepoGia<OrderRefund> LanHoan { get; } = new();
        public EventBusGia Bus { get; } = new();
        public ICorrelationIdProvider MaTuongQuan { get; } = new DefaultCorrelationIdProvider();
        public UowManagerTra Uow { get; } = new();
        public Order Don { get; }
        public OrderLine DongDon { get; }
        public OrderReturnService XuLy { get; }
        public OrderReturnAppService Sut { get; }

        public Bo()
        {
            Don = new Order(Guid.NewGuid(), "WEB-D666", "web");
            foreach (var buoc in new[]
                     {
                         FulfillmentStatus.Confirmed, FulfillmentStatus.Packing, FulfillmentStatus.AwaitingPickup,
                         FulfillmentStatus.OutForDelivery, FulfillmentStatus.Delivered
                     })
            {
                Don.ChuyenThucHien(buoc, StatusActorType.Staff, Ai, "X", occurredAtUtc: DateTime.UtcNow.AddHours(-1));
            }

            DongDon = Don.AddLine(Guid.NewGuid(), "SKU-1", 2, 100_000m);
            typeof(OrderLine).GetProperty(nameof(OrderLine.OrderId))!.SetValue(DongDon, Don.Id);

            var rDon = new RepoGia<Order>();
            rDon.Them(Don);
            var rDongDon = new RepoGia<OrderLine>();
            rDongDon.Them(DongDon);
            var lichSuDon = new RepoGia<OrderStatusHistory>();
            foreach (var ls in Don.StatusHistory)
            {
                lichSuDon.Them(ls);
            }

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<IUnitOfWorkManager>(Uow);
            services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
            services.AddSingleton<ICorrelationIdProvider>(MaTuongQuan);
            services.AddSingleton<IOrderReturnEventPublisher>(new OrderReturnEventPublisher(Bus, MaTuongQuan));
            services.AddSingleton<IRepository<OrderStatusHistory, Guid>>(lichSuDon);
            services.AddSingleton<IRepository<OrderRefund, Guid>>(LanHoan);
            services.AddSingleton<ISettingProvider>(new SettingGia(new()
            {
                [TenChinhSach.DonHang_CuaSoDoiTra_Ngay] = "7", [TenChinhSach.TraHang_DoiNhanHangMoiHoan] = "true"
            }));
            services.AddSingleton<ICurrentUser>(new NguoiDungDiaChiGia { Id = Ai });
            var lazy = new AbpLazyServiceProvider(services.BuildServiceProvider());

            XuLy = new OrderReturnService(
                Phieu, Dong, LichSu, rDon, rDongDon, new KhoaPhanTanGia(),
                new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance)) { LazyServiceProvider = lazy };
            var cong = new CongHoanTienGia
            {
                SoDu = new RefundableBalanceDto
                {
                    PaymentTransactionId = Guid.NewGuid(), ProviderCode = "vnpay", Currency = "VND", CollectedAmount = 200_000m
                }
            };
            Sut = new OrderReturnAppService(Phieu, Dong, XuLy, null!, new CongDiemGia(), LanHoan, cong, MaTuongQuan)
            {
                LazyServiceProvider = lazy
            };
        }

        public async Task ThaoTacAsync(string ma, Func<Task> viec)
        {
            using var _ = MaTuongQuan.Change(ma);
            using var u = Uow.MoUowNgoai();
            await viec();
            await u.CompleteAsync();
        }

        /// <summary>`TaoPhieuAsync` tự mở UoW của nó.</summary>
        public async Task<OrderReturn> TaoAsync(string ma)
        {
            using var _ = MaTuongQuan.Change(ma);
            return await XuLy.TaoPhieuAsync(
                Don.Id, Guid.NewGuid(), "HANG_LOI", null, [(DongDon.Id, 2)], "K-1", StatusActorType.Staff, Ai, _ => Task.CompletedTask);
        }

        public async Task<OrderReturn> ChayCaVongAsync(string ma)
        {
            var phieu = await TaoAsync(ma);
            await ThaoTacAsync(ma, () => XuLy.DuyetAsync(phieu.Id, StatusActorType.Staff, Ai, _ => Task.CompletedTask));
            await ThaoTacAsync(ma, () => XuLy.NhanHangAsync(
                phieu.Id, 1, [(Dong.TatCa.Single().Id, 2, ReturnDisposition.Restock)], StatusActorType.Staff, Ai));
            await ThaoTacAsync(ma, () => Sut.GhiNhanHoanTienAsync(
                phieu.Id, new GhiNhanHoanTienInput { AttemptNo = 1, SoTien = 200_000m, EvidenceReference = "UNC-1" }));
            await ThaoTacAsync(ma, () => XuLy.DongAsync(phieu.Id, StatusActorType.Staff, Ai));
            return phieu;
        }

        /// <summary>Lịch sử trục 4 của đơn (trạng thái đích, mã).</summary>
        public List<(int Den, string Ma)> LichSuTruc4
            => Don.StatusHistory.Where(x => x.Axis == "Closure").Select(x => (x.ToStatus, x.CorrelationId)).ToList();

        public List<(int Den, string Ma)> EtoTruc4
            => ((IGeneratesDomainEvents)Don).GetDistributedEvents().Select(x => x.EventData).OfType<OrderStatusChangedEto>()
                .Where(x => x.Axis == "Closure").Select(x => (x.ToStatus, x.CorrelationId)).ToList();

        public List<(Type Loai, string Ma)> EtoPhieu
            => Bus.DaPhat.Select(x => (x.DuLieu.GetType(), ((OrderReturnEtoBase)x.DuLieu).CorrelationId)).ToList();
    }

    /// <summary>Trọn vòng tạo → duyệt → nhận → hoàn → đóng dưới một mã.</summary>
    private static async Task KiemCaVongAsync(string maGui, string maGhi)
    {
        var bo = new Bo();

        await bo.ChayCaVongAsync(maGui);

        var phieu = Assert.Single(bo.Phieu.TatCa);
        Assert.Equal(ReturnLifecycleStatus.Closed, phieu.Status);
        Assert.Equal(maGhi, phieu.CorrelationId);

        Assert.Equal(
            ["Goods", "Lifecycle", "Lifecycle", "Lifecycle", "Lifecycle", "Refund", "Refund"],
            bo.LichSu.TatCa.Select(x => x.Axis).Order(StringComparer.Ordinal));
        Assert.All(bo.LichSu.TatCa, x => Assert.Equal(maGhi, x.CorrelationId));

        (int, string)[] truc4 =
        [
            ((int)ReturnStatus.ReturnRequested, maGhi), ((int)ReturnStatus.ReturnApproved, maGhi), ((int)ReturnStatus.Returned, maGhi)
        ];
        Assert.Equal(truc4, bo.LichSuTruc4);
        Assert.Equal(truc4, bo.EtoTruc4);

        Assert.Equal(maGhi, Assert.Single(bo.LanHoan.TatCa).CorrelationId);
        Assert.Equal(
            [
                (typeof(OrderReturnRequestedEto), maGhi), (typeof(OrderReturnApprovedEto), maGhi), (typeof(OrderReturnReceivedEto), maGhi),
                (typeof(RefundIssuedEto), maGhi), (typeof(OrderReturnedEto), maGhi)
            ],
            bo.EtoPhieu);
    }

    [Fact]
    public async Task D666_i_TC25_ca_vong__phieu_lich_su_don_lan_hoan_va_su_kien_cung_mot_ma()
        => await KiemCaVongAsync("corr-tc25", "corr-tc25");

    /// <summary>Mã do máy khách gửi dài hơn cột `varchar(64)`.</summary>
    [Fact]
    public async Task D666_ii_ma_100_ky_tu__thao_tac_thanh_cong__moi_noi_dung_64_ky_tu_dau()
    {
        var ma = string.Concat(Enumerable.Range(0, 10).Select(i => i + "abcdefghi"));
        Assert.Equal(100, ma.Length);

        await KiemCaVongAsync(ma, ma[..64]);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(63, 63)]
    [InlineData(64, 64)]
    [InlineData(65, 64)]
    public void D666_ii_cat_ma__dung_bien_64(int dai, int conLai)
        => Assert.Equal(new string('c', conLai), OrderReturnService.CatMaTuongQuan(new string('c', dai)));

    [Fact]
    public void D666_khong_co_ma__chuoi_rong()
        => Assert.Equal(string.Empty, OrderReturnService.CatMaTuongQuan(null));

    /// <summary>Mỗi thao tác một mã: dòng ghi ra mang mã của thao tác đang chạy, không chép mã lúc tạo phiếu.</summary>
    [Fact]
    public async Task D666_iii_tu_choi__lich_su_phieu_don_va_su_kien_mang_ma_cua_lan_tu_choi()
    {
        var bo = new Bo();
        var phieu = await bo.TaoAsync("corr-tao");

        await bo.ThaoTacAsync("corr-tu-choi", () => bo.XuLy.TuChoiAsync(phieu.Id, "Không đủ điều kiện", StatusActorType.Staff, Ai));

        Assert.Equal("corr-tao", phieu.CorrelationId);
        Assert.Equal(
            [("Lifecycle", "corr-tao"), ("Lifecycle", "corr-tu-choi"), ("Refund", "corr-tu-choi")],
            bo.LichSu.TatCa.Select(x => (x.Axis, x.CorrelationId)).OrderBy(x => x.Axis, StringComparer.Ordinal)
                .ThenBy(x => x.CorrelationId, StringComparer.Ordinal));
        (int, string)[] truc4 = [((int)ReturnStatus.ReturnRequested, "corr-tao"), ((int)ReturnStatus.ReturnRejected, "corr-tu-choi")];
        Assert.Equal(truc4, bo.LichSuTruc4);
        Assert.Equal(truc4, bo.EtoTruc4);
        Assert.Equal(
            [(typeof(OrderReturnRequestedEto), "corr-tao"), (typeof(OrderReturnRejectedEto), "corr-tu-choi")], bo.EtoPhieu);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task D666_iii_huy__lich_su_phieu_va_don_mang_ma_cua_lan_huy(bool daDuyet)
    {
        var bo = new Bo();
        var phieu = await bo.TaoAsync("corr-tao");
        if (daDuyet)
        {
            await bo.ThaoTacAsync("corr-duyet", () => bo.XuLy.DuyetAsync(phieu.Id, StatusActorType.Staff, Ai, _ => Task.CompletedTask));
        }

        await bo.ThaoTacAsync("corr-huy", () => bo.XuLy.HuyAsync(phieu.Id, "Khách đổi ý", StatusActorType.Staff, Ai));

        var lanHuy = bo.LichSu.TatCa.Where(x => x.ReasonCode == "HUY_TRA").ToList();
        Assert.Equal(["Lifecycle", "Refund"], lanHuy.Select(x => x.Axis).Order(StringComparer.Ordinal));
        Assert.All(lanHuy, x => Assert.Equal("corr-huy", x.CorrelationId));

        Assert.Equal(((int)ReturnStatus.Open, "corr-huy"), bo.LichSuTruc4[^1]);
        Assert.Equal(((int)ReturnStatus.Open, "corr-huy"), bo.EtoTruc4[^1]);
        Assert.Equal(daDuyet ? 3 : 2, bo.LichSuTruc4.Count);
        Assert.Equal(bo.LichSuTruc4, bo.EtoTruc4);
        if (daDuyet)
        {
            Assert.Equal(((int)ReturnStatus.ReturnApproved, "corr-duyet"), bo.LichSuTruc4[1]);
        }
    }
}
