using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Orders;
using eCommerce.PaymentHub;
using eCommerce.PaymentHub.Payments;
using eCommerce.Sales;
using eCommerce.Sales.Dtos;
using eCommerce.Settings;
using eCommerce.Tests.AddressSync.HaTang;
using eCommerce.Tests.Pricing.HaTang;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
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
/// `D-667` (`BR-SAL-006-009`): lần hoàn khác chen vào làm vượt trần giao dịch ⇒ cổng NÉM `Payment:0002`, phiếu trả đổi thành
/// `Return:0007`; mã khác giữ nguyên. Cổng thanh toán giả; rollback thật thuộc integration.
/// </summary>
public class OrderReturnHoanChenNhauTests
{
    private static readonly Guid Ai = Guid.NewGuid();

    private sealed class Bo
    {
        public RepoGia<OrderReturn> Phieu { get; } = new();
        public RepoGia<OrderReturnHistory> LichSu { get; } = new();
        public RepoGia<OrderRefund> LanHoan { get; } = new();
        public SuKienPhieuTraGia SuKien { get; } = new();
        public CongHoanTienGia Cong { get; } = new();
        public UowManagerTra Uow { get; } = new();
        public OrderReturn P { get; }
        public OrderReturnAppService Sut { get; }

        /// <summary>Phiếu 2 × 100.000 đã duyệt và nhận đủ; đơn đã thu 200.000 qua cổng.</summary>
        public Bo()
        {
            var don = new Order(Guid.NewGuid(), "WEB-D667", "web");
            P = new OrderReturn(Guid.NewGuid(), don.Id, "RT-1", "web", Guid.NewGuid(), "HANG_LOI", null, "K", new string('a', 64), "Staff", Ai);
            var dong = new OrderReturnLine(Guid.NewGuid(), P.Id, Guid.NewGuid(), "SKU-1", 2, 100_000m, 0m, 0m, 2, 0);
            P.KhoiTaoTienHoan(200_000m);
            P.Duyet("Staff", Ai);
            P.NhanHang("Staff", Ai, 1, [(dong, 2, ReturnDisposition.Restock)], true, DateTime.UtcNow);

            Phieu.Them(P);
            var rDong = new RepoGia<OrderReturnLine>();
            rDong.Them(dong);
            var rDon = new RepoGia<Order>();
            rDon.Them(don);
            Cong.SoDu = new RefundableBalanceDto
            {
                PaymentTransactionId = Guid.NewGuid(), ProviderCode = "vnpay", Currency = "VND", CollectedAmount = 200_000m
            };

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<IUnitOfWorkManager>(Uow);
            services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
            services.AddSingleton<ICorrelationIdProvider>(new CorrelationGia());
            services.AddSingleton<IOrderReturnEventPublisher>(SuKien);
            services.AddSingleton<IRepository<OrderRefund, Guid>>(LanHoan);
            services.AddSingleton<ISettingProvider>(new SettingGia(new() { [TenChinhSach.TraHang_DoiNhanHangMoiHoan] = "true" }));
            services.AddSingleton<ICurrentUser>(new NguoiDungDiaChiGia { Id = Ai });
            var lazy = new AbpLazyServiceProvider(services.BuildServiceProvider());
            var xuLy = new OrderReturnService(
                Phieu, rDong, LichSu, rDon, new RepoGia<OrderLine>(), new KhoaPhanTanGia(),
                new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance)) { LazyServiceProvider = lazy };
            Sut = new OrderReturnAppService(Phieu, rDong, xuLy, null!, new CongDiemGia(), LanHoan, Cong, new CorrelationGia())
            {
                LazyServiceProvider = lazy
            };
        }

        public async Task HoanAsync(decimal soTien)
        {
            using var u = Uow.MoUowNgoai();
            await Sut.GhiNhanHoanTienAsync(P.Id, new GhiNhanHoanTienInput { AttemptNo = 1, SoTien = soTien, EvidenceReference = "UNC-1" });
            await u.CompleteAsync();
        }

        /// <summary>Hoàn khi cổng NÉM: trả lỗi ra ngoài, và chứng minh phiếu không để lại gì.</summary>
        public async Task<BusinessException> HoanKhiCongNemAsync(BusinessException loiCong)
        {
            Cong.NemKhiGhi = loiCong;
            var truoc = (P.RefundStatus, P.RefundedAmount, P.Version);

            var loi = await Assert.ThrowsAsync<BusinessException>(() => HoanAsync(150_000m));

            Assert.Equal(truoc, (P.RefundStatus, P.RefundedAmount, P.Version));
            Assert.Equal((0, 0, 0), (LanHoan.SoLanChen, LichSu.SoLanChen, SuKien.DaPhat.Count));
            return loi;
        }
    }

    [Fact]
    public async Task D667_i_cong_NEM_Payment_0002__ra_Return_0007__giu_loi_goc__0_ghi()
    {
        var bo = new Bo();
        var goc = new BusinessException(PaymentErrorCodes.HoanVuotSoDaThu);

        var loi = await bo.HoanKhiCongNemAsync(goc);

        Assert.Equal("eCommerce:Return:0007", loi.Code);
        Assert.Same(goc, loi.InnerException);
        Assert.Equal((bo.P.Id, 150_000m), ((Guid)loi.Data["returnId"]!, (decimal)loi.Data["soTien"]!));
        Assert.False(string.IsNullOrWhiteSpace((string?)loi.Data["lyDo"]));
    }

    /// <summary>Chỉ dịch đúng `Payment:0002`.</summary>
    [Theory]
    [InlineData("eCommerce:Payment:0011")]
    [InlineData("eCommerce:Payment:0010")]
    [InlineData("eCommerce:Money:0001")]
    public async Task D667_ii_cong_NEM_ma_khac__giu_nguyen__0_ghi(string ma)
    {
        var goc = new BusinessException(ma);

        var loi = await new Bo().HoanKhiCongNemAsync(goc);

        Assert.Same(goc, loi);
    }
}
