using System.Reflection;
using eCommerce.Application.Sales;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Orders;
using eCommerce.Sales;
using eCommerce.Tests.AddressSync.HaTang;
using eCommerce.Tests.Pricing.HaTang;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;
using Volo.Abp.Users;

namespace eCommerce.Tests.Sales;

/// <summary>
/// `SAL-006` lát `W30-2d` — sổ khách của đơn giao vận: cửa chuyển `Delivered` (TC-38 (i)–(iv)), đóng phiếu gọi `B2` (TC-38 (v)),
/// guard đóng (TC-54 (iv), TC-55 (ii)) và vế đơn hàng của đối chiếu số dư. Rollback/đồng thời thật ở `eCommerce.IntegrationTests`.
/// </summary>
public class DonHangSoKhachTests
{
    private static readonly Guid Ai = Guid.NewGuid();
    private static readonly Guid Khach = Guid.NewGuid();

    private static readonly FulfillmentStatus[] TruocGiao =
        [FulfillmentStatus.Confirmed, FulfillmentStatus.Packing, FulfillmentStatus.AwaitingPickup, FulfillmentStatus.OutForDelivery];

    /// <summary>Đơn 3 × 100.000, giảm cấp đơn 30.000, thuế 24.000, ship 15.000 ⇒ tiền hàng 270.000. Đang giao.</summary>
    private static Order DonDangGiao(Guid? khach)
    {
        var don = new Order(Guid.NewGuid(), "WEB-W302D", "web") { CustomerId = khach };
        var dong = don.AddLine(Guid.NewGuid(), "SKU-1", 3, 100_000m);
        typeof(OrderLine).GetProperty(nameof(OrderLine.OrderId))!.SetValue(dong, don.Id);
        don.SetDiscount(30_000m);
        don.SetTotals(24_000m, 15_000m);
        foreach (var b in TruocGiao)
        {
            don.ChuyenThucHien(b, StatusActorType.Staff, Ai, "X");
        }

        return don;
    }

    // ── Cửa chuyển trục thực hiện ────────────────────────────────────────────────────────────────

    private sealed class CuaChuyen
    {
        public RepoGia<Order> Don { get; } = new();
        public CongDiemGia Cong { get; } = new();
        public OrderFulfillmentTransition Sut => new(Don, Cong);

        public Task<OrderStatusHistory> GiaoAsync(Order don, FulfillmentStatus moi = FulfillmentStatus.Delivered)
            => Sut.ChuyenAsync(don, moi, StatusActorType.Staff, Ai, "DA_GIAO", "ghi chú", "corr-1", new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public async Task TC38_i_giao_don_co_khach__B1_mot_lan_dung_tham_so__dat_dau__giu_lich_su()
    {
        var c = new CuaChuyen();
        var don = DonDangGiao(Khach);

        var lichSu = await c.GiaoAsync(don);

        Assert.Equal([(Khach, don.Id, 270_000m, 0m, 0m, "ORD:WEB-W302D")], c.Cong.B1);
        Assert.NotNull(don.CustomerLedgerPostedAtUtc);
        Assert.Equal(DateTimeKind.Utc, don.CustomerLedgerPostedAtUtc!.Value.Kind);
        Assert.Equal(FulfillmentStatus.Delivered, don.FulfillmentStatus);
        Assert.Equal(("DA_GIAO", "ghi chú", "corr-1", 2026), (lichSu.ReasonCode, lichSu.ReasonText, lichSu.CorrelationId, lichSu.OccurredAtUtc.Year));
    }

    [Fact]
    public async Task TC38_ii_don_khong_khach__hanh_vi_nhu_cu__0_loi_goi__0_lan_luu()
    {
        var c = new CuaChuyen();
        var don = DonDangGiao(null);

        await c.GiaoAsync(don);

        Assert.Equal(FulfillmentStatus.Delivered, don.FulfillmentStatus);
        Assert.Null(don.CustomerLedgerPostedAtUtc);
        Assert.Equal((0, 0), (c.Cong.TongSoLanGoi, c.Don.SoLanSua));
    }

    [Fact]
    public async Task Trang_thai_khac_Delivered__khong_goi_cong()
    {
        var c = new CuaChuyen();
        var don = DonDangGiao(Khach);

        await c.GiaoAsync(don, FulfillmentStatus.DeliveryFailed);

        Assert.Null(don.CustomerLedgerPostedAtUtc);
        Assert.Equal(0, c.Cong.TongSoLanGoi);
    }

    [Fact]
    public async Task TC38_iii_cong_NEM__NEM_ra_ngoai__khong_dat_dau()
    {
        var c = new CuaChuyen { Cong = { NemB1 = new BusinessException("eCommerce:Loyalty:0002") } };
        var don = DonDangGiao(Khach);

        Assert.Equal("eCommerce:Loyalty:0002", (await Assert.ThrowsAsync<BusinessException>(() => c.GiaoAsync(don))).Code);
        Assert.Null(don.CustomerLedgerPostedAtUtc);
    }

    /// <summary>Đơn được lưu **trước** cổng điểm: người khác vừa sửa đơn thì ra mã của đơn, cổng không được gọi.</summary>
    [Fact]
    public async Task Don_vua_bi_sua__NEM_Order_0002_truoc_cong__0_loi_goi()
    {
        var c = new CuaChuyen { Don = { NemKhiSua = new AbpDbConcurrencyException("lệch") } };
        var don = DonDangGiao(Khach);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => c.GiaoAsync(don));

        Assert.Equal(OrderErrorCodes.XungDotPhienBan, loi.Code);
        Assert.Null(loi.InnerException);
        Assert.Null(don.CustomerLedgerPostedAtUtc);
        Assert.Equal(0, c.Cong.TongSoLanGoi);
    }

    /// <summary>`D-664`: tiền khác VND (kể cả mã lạ) mà có khách ⇒ NÉM trước mọi lần lưu và trước cổng điểm.</summary>
    [Theory]
    [InlineData("USD")]
    [InlineData("XYZ")]
    [InlineData("")]
    public async Task D664_tien_khac_VND_co_khach__NEM_Money_0001__0_luu__0_loi_goi(string tien)
    {
        var c = new CuaChuyen();
        var don = DonDangGiao(Khach);
        don.Currency = tien;

        var loi = await Assert.ThrowsAsync<BusinessException>(() => c.GiaoAsync(don));

        Assert.Equal(("eCommerce:Money:0001", "VND", tien, (object)don.Id),
            (loi.Code, loi.Data["expected"], loi.Data["actual"], loi.Data["orderId"]!));
        Assert.Null(don.CustomerLedgerPostedAtUtc);
        Assert.Equal((0, 0), (c.Cong.TongSoLanGoi, c.Don.SoLanSua));
    }

    [Fact]
    public async Task D664_USD_khong_khach__van_giao_duoc()
    {
        var c = new CuaChuyen();
        var don = DonDangGiao(null);
        don.Currency = "USD";

        await c.GiaoAsync(don);

        Assert.Equal(FulfillmentStatus.Delivered, don.FulfillmentStatus);
        Assert.Equal(0, c.Cong.TongSoLanGoi);
    }

    [Fact]
    public async Task D664_vnd_chu_thuong__ghi_so_binh_thuong()
    {
        var c = new CuaChuyen();
        var don = DonDangGiao(Khach);
        don.Currency = "vnd";

        await c.GiaoAsync(don);

        Assert.Single(c.Cong.B1);
        Assert.NotNull(don.CustomerLedgerPostedAtUtc);
    }

    /// <summary>Bước chuyển sai vẫn ra mã của đơn, không bị phép kiểm tiền tệ che.</summary>
    [Fact]
    public async Task D664_canh_sai_kiem_truoc_tien_te()
    {
        var don = new Order(Guid.NewGuid(), "WEB-3", "web") { CustomerId = Khach, Currency = "USD" };

        Assert.Equal(OrderErrorCodes.ChuyenTrangThaiKhongHopLe,
            (await Assert.ThrowsAsync<BusinessException>(() => new CuaChuyen().GiaoAsync(don))).Code);
    }

    /// <summary>TC-38 (iv), `LOY-001` TC-14: đơn quay lại `Delivered` 100 lần vẫn chỉ ghi sổ một lần.</summary>
    [Fact]
    public async Task TC38_iv_TC14_dau_da_co__khong_goi_lai()
    {
        var c = new CuaChuyen();
        var don = DonDangGiao(Khach);

        for (var i = 0; i < 100; i++)
        {
            await c.GiaoAsync(don);
            typeof(Order).GetProperty(nameof(Order.FulfillmentStatus))!.SetValue(don, FulfillmentStatus.OutForDelivery);
        }

        Assert.Single(c.Cong.B1);
    }

    [Fact]
    public async Task Canh_sai__NEM_Order_0001__khong_goi_cong()
    {
        var c = new CuaChuyen();
        var don = new Order(Guid.NewGuid(), "WEB-2", "web") { CustomerId = Khach };

        Assert.Equal(OrderErrorCodes.ChuyenTrangThaiKhongHopLe, (await Assert.ThrowsAsync<BusinessException>(() => c.GiaoAsync(don))).Code);
        Assert.Equal(0, c.Cong.TongSoLanGoi);
    }

    [Fact]
    public void Dau_so_khach_chi_dat_mot_lan__don_da_giao__co_khach()
    {
        var dangGiao = DonDangGiao(Khach);
        var khongKhach = DonDangGiao(null);
        khongKhach.ChuyenThucHien(FulfillmentStatus.Delivered, StatusActorType.Staff, Ai, "X");

        Assert.Throws<BusinessException>(() => dangGiao.DanhDauDaGhiSoKhach(DateTime.UtcNow));
        Assert.Throws<BusinessException>(() => khongKhach.DanhDauDaGhiSoKhach(DateTime.UtcNow));

        dangGiao.ChuyenThucHien(FulfillmentStatus.Delivered, StatusActorType.Staff, Ai, "X");
        dangGiao.DanhDauDaGhiSoKhach(DateTime.UtcNow);
        Assert.Throws<BusinessException>(() => dangGiao.DanhDauDaGhiSoKhach(DateTime.UtcNow));
    }

    // ── Đóng phiếu ───────────────────────────────────────────────────────────────────────────────

    private sealed class BoDong
    {
        public RepoGia<OrderReturn> Phieu { get; } = new();
        public RepoGia<OrderReturnLine> Dong { get; } = new();
        public RepoGia<OrderReturnHistory> LichSu { get; } = new();
        public RepoGia<Order> Don { get; } = new();
        public CongDiemGia Cong { get; } = new();
        public UowManagerTra Uow { get; } = new();
        public Order DonGoc { get; }
        public OrderReturnAppService Sut { get; }

        public BoDong(Guid? khach, bool daGhiSo = true)
        {
            DonGoc = DonDangGiao(khach);
            DonGoc.ChuyenThucHien(FulfillmentStatus.Delivered, StatusActorType.Staff, Ai, "X");
            if (daGhiSo)
            {
                DonGoc.DanhDauDaGhiSoKhach(DateTime.UtcNow);
            }

            Don.Them(DonGoc);

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<IUnitOfWorkManager>(Uow);
            services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
            services.AddSingleton<IOrderReturnEventPublisher>(new SuKienPhieuTraGia());
            services.AddSingleton(DispatchProxy.Create<ICurrentUser, OrderReturnNhanHangTests.NguoiDangNhap>());
            services.AddSingleton<ICorrelationIdProvider>(new CorrelationGia());
            services.AddSingleton<ISettingProvider>(new SettingGia());
            var lazy = new AbpLazyServiceProvider(services.BuildServiceProvider());
            var xuLy = new OrderReturnService(
                Phieu, Dong, LichSu, Don, new RepoGia<OrderLine>(), new KhoaPhanTanGia(),
                new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance)) { LazyServiceProvider = lazy };
            Sut = new OrderReturnAppService(
                Phieu, Dong, xuLy, null!, Cong, new RepoGia<OrderRefund>(), new CongHoanTienGia(), new CorrelationGia()) { LazyServiceProvider = lazy };
        }

        /// <summary>Phiếu trả <paramref name="soLuong"/> cái, đã nhận đủ và đã hoàn đủ tiền (dòng tiền tính bằng code thật).</summary>
        public OrderReturn PhieuSanSang(string so, int soLuong, int truoc = 0)
        {
            var phieu = new OrderReturn(Guid.NewGuid(), DonGoc.Id, so, "web", Guid.NewGuid(), "HANG_LOI", null, so, new string('a', 64), "Staff", Ai);
            var dong = new OrderReturnLine(Guid.NewGuid(), phieu.Id, DonGoc.Lines.Single().Id, "SKU-1", soLuong,
                100_000m, 0m, 0m, 3, truoc, orderDiscountAllocated: 30_000m, orderTaxAllocated: 24_000m);
            phieu.KhoiTaoTienHoan(dong.RefundAmount, dong.TinhTienHoan("VND").Thue);
            phieu.Duyet("Staff", Ai);
            phieu.NhanHang("Staff", Ai, 1, [(dong, soLuong, ReturnDisposition.Restock)], true, DateTime.UtcNow);
            phieu.GhiNhanHoanTien(dong.RefundAmount, ReturnRefundMethod.Manual, dong.RefundAmount);
            Phieu.Them(phieu);
            Dong.Them(dong);
            return phieu;
        }

        public async Task DongAsync(Guid id)
        {
            using var u = Uow.MoUowNgoai();
            await Sut.DongAsync(id);
            await u.CompleteAsync();
        }
    }

    private static void Dat(object entity, string ten, object? giaTri)
        => entity.GetType().GetProperty(ten)!.SetValue(entity, giaTri);

    /// <summary>Hai phiếu liên tiếp: `V` luỹ kế, `V_trước` là phiếu đã đóng; tiền hàng **không** gồm thuế (`D-136`).</summary>
    [Fact]
    public async Task Dong_phieu__B2_dung_T_V_VTruoc__khong_gom_thue()
    {
        var bo = new BoDong(Khach);
        var p1 = bo.PhieuSanSang("RT-1", 1);
        var p2 = bo.PhieuSanSang("RT-2", 2, truoc: 1);
        Assert.Equal((98_000m, 8_000m), (p1.RefundedAmount, p1.TaxRefundedAmount));

        await bo.DongAsync(p1.Id);
        await bo.DongAsync(p2.Id);

        Assert.Equal(
            [
                (Khach, bo.DonGoc.Id, p1.Id, 270_000m, 90_000m, 0m, 0m, "RMA:RT-1"),
                (Khach, bo.DonGoc.Id, p2.Id, 270_000m, 270_000m, 90_000m, 0m, "RMA:RT-2")
            ],
            bo.Cong.B2);
        Assert.Equal(ReturnLifecycleStatus.Closed, p2.Status);
    }

    /// <summary>Phiếu chưa đóng của cùng đơn không được tính vào `V`.</summary>
    [Fact]
    public async Task Dong_phieu__phieu_khac_chua_dong_khong_tinh_vao_V()
    {
        var bo = new BoDong(Khach);
        var p1 = bo.PhieuSanSang("RT-1", 1);
        bo.PhieuSanSang("RT-2", 2, truoc: 1);

        await bo.DongAsync(p1.Id);

        Assert.Equal((90_000m, 0m), (Assert.Single(bo.Cong.B2).V, bo.Cong.B2[0].VTruoc));
    }

    [Theory]
    [InlineData(true)]          // TC-38 (v): đơn đã giao nhưng chưa từng ghi sổ (nhập từ Nhanh)
    [InlineData(false)]         // đơn không có khách
    public async Task TC38_v_khong_co_gi_de_dao__dong_duoc__0_B2(bool coKhach)
    {
        var bo = new BoDong(coKhach ? Khach : null, daGhiSo: false);
        var phieu = bo.PhieuSanSang("RT-1", 3);

        await bo.DongAsync(phieu.Id);

        Assert.Equal(ReturnLifecycleStatus.Closed, phieu.Status);
        Assert.Equal(0, bo.Cong.TongSoLanGoi);
        // Đơn không có dấu thì phiếu đã đóng của nó cũng không được trừ vào doanh số đối chiếu.
        var doc = new SalesCustomerTurnoverReader(
            bo.Don, bo.Phieu, bo.Dong, new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()));
        Assert.Equal((0m, 0m), await doc.GetAsync(Khach));
    }

    [Fact]
    public async Task B2_NEM__dong_phieu_NEM_ra_ngoai()
    {
        var bo = new BoDong(Khach) { Cong = { NemB2 = new BusinessException("cong-hong") } };

        Assert.Equal("cong-hong", (await Assert.ThrowsAsync<BusinessException>(() => bo.DongAsync(bo.PhieuSanSang("RT-1", 1).Id))).Code);
    }

    /// <summary>TC-55 (ii), `D-656` — kể cả khi tiền đã ngã ngũ và phiếu không phải phiếu cũ.</summary>
    [Fact]
    public async Task TC55_ii_NotReturned__khong_dong_duoc__0_ghi__van_huy_duoc()
    {
        var bo = new BoDong(Khach);
        var phieu = new OrderReturn(Guid.NewGuid(), bo.DonGoc.Id, "RT-1", "web", Guid.NewGuid(), "X", null, "K", new string('a', 64), "Staff", Ai);
        phieu.Duyet("Staff", Ai);
        Dat(phieu, nameof(OrderReturn.GoodsStatus), ReturnGoodsStatus.NotReturned);
        // Tiền đã ngã ngũ ⇒ chỉ còn guard hàng chặn được.
        Dat(phieu, nameof(OrderReturn.RefundStatus), ReturnRefundStatus.NotRequired);
        bo.Phieu.Them(phieu);
        var version = phieu.Version;

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.DongAsync(phieu.Id));

        Assert.Equal("eCommerce:Sales:0010", loi.Code);
        Assert.Equal((ReturnLifecycleStatus.Approved, version), (phieu.Status, phieu.Version));
        Assert.Equal((0, 0), (bo.LichSu.SoLanChen, bo.Cong.TongSoLanGoi));

        phieu.Huy("Staff", Ai, "Khách không gửi hàng");
        Assert.Equal(ReturnLifecycleStatus.Cancelled, phieu.Status);
    }

    /// <summary>TC-54 (iv), `AQ7` — chỉ cần **một** trong hai cột phân bổ `NULL`.</summary>
    [Theory]
    [InlineData(nameof(OrderReturnLine.OrderDiscountAllocatedSnapshot))]
    [InlineData(nameof(OrderReturnLine.OrderTaxAllocatedSnapshot))]
    public async Task TC54_iv_phieu_cu_sai_tien__khong_dong_duoc__0_ghi(string cotNull)
    {
        var bo = new BoDong(Khach);
        var phieu = bo.PhieuSanSang("RT-1", 1);
        Dat(bo.Dong.TatCa.Single(), cotNull, null);
        Dat(phieu, nameof(OrderReturn.RefundStatus), ReturnRefundStatus.NotRequired);
        var version = phieu.Version;

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.DongAsync(phieu.Id));

        Assert.Equal("eCommerce:Sales:0010", loi.Code);
        Assert.Equal((ReturnLifecycleStatus.Received, version), (phieu.Status, phieu.Version));
        Assert.Equal((0, 0), (bo.LichSu.SoLanChen, bo.Cong.TongSoLanGoi));
    }

    // ── Đối chiếu số dư ──────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Doanh_so_don_hang__chi_don_co_dau__tru_tien_hang_phieu_da_dong()
    {
        var bo = new BoDong(Khach);
        var p1 = bo.PhieuSanSang("RT-1", 1);
        bo.PhieuSanSang("RT-2", 2, truoc: 1);                               // chưa đóng ⇒ không tính
        await bo.DongAsync(p1.Id);

        var chuaGhi = DonDangGiao(Khach);
        var nguoiKhac = DonDangGiao(Guid.NewGuid());
        nguoiKhac.ChuyenThucHien(FulfillmentStatus.Delivered, StatusActorType.Staff, Ai, "X");
        nguoiKhac.DanhDauDaGhiSoKhach(DateTime.UtcNow);
        bo.Don.Them(chuaGhi);
        bo.Don.Them(nguoiKhac);

        var doc = new SalesCustomerTurnoverReader(
            bo.Don, bo.Phieu, bo.Dong, new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()));

        Assert.Equal((270_000m, 90_000m), await doc.GetAsync(Khach));
        Assert.Equal((0m, 0m), await doc.GetAsync(Guid.NewGuid()));
    }
}
