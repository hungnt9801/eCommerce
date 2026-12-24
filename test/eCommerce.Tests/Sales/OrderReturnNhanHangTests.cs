using System.Reflection;
using eCommerce.Inventory;
using eCommerce.Orders;
using eCommerce.Sales;
using eCommerce.Sales.Dtos;
using eCommerce.Tests.AddressSync.HaTang;
using eCommerce.Tests.Pricing.HaTang;
using eCommerce.Web.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Volo.Abp.Users;

namespace eCommerce.Tests.Sales;

/// <summary>
/// `SAL-006` lát `W30-2c` — nhận hàng nhiều đợt: luật số đợt và số luỹ kế (TC-41), kế hoạch chứng từ kho (TC-45, TC-34 (vi)),
/// lời gọi cổng của app service, quyền `Return.Receive`. Bút toán, unique và rollback thật nằm ở `eCommerce.IntegrationTests`.
/// </summary>
public class OrderReturnNhanHangTests
{
    private static readonly Guid Ai = Guid.NewGuid();
    private static readonly Guid Kho = Guid.NewGuid();
    private const ReturnDisposition Restock = ReturnDisposition.Restock;
    private const ReturnDisposition Damaged = ReturnDisposition.Damaged;

    private static OrderReturn PhieuDaDuyet(string so = "RT-20261224-1")
    {
        var phieu = new OrderReturn(Guid.NewGuid(), Guid.NewGuid(), so, "web", Kho, "HANG_LOI", null, "K", new string('a', 64), "Staff", Ai);
        phieu.Duyet("Staff", Ai);
        return phieu;
    }

    private static OrderReturnLine Dong(OrderReturn phieu, int soLuong = 3, string sku = "SKU-1")
        => new(Guid.NewGuid(), phieu.Id, Guid.NewGuid(), sku, soLuong, 100_000m, 0m, 0m, soLuong, 0);

    private static IReadOnlyList<(OrderReturnLine Dong, int Delta)> Nhan(
        OrderReturn phieu, int dot, bool du, params (OrderReturnLine, int, ReturnDisposition)[] dong)
        => phieu.NhanHang("Staff", Ai, dot, dong, du, DateTime.UtcNow);

    // ── Luật số đợt + số luỹ kế (TC-41) ──────────────────────────────────────────────────────────

    [Fact]
    public void TC41_hai_dot__tra_phan_tang_them__khong_tra_luy_ke()
    {
        var phieu = PhieuDaDuyet();
        var dong = Dong(phieu);

        Assert.Equal(1, Assert.Single(Nhan(phieu, 1, false, (dong, 1, Restock))).Delta);
        Assert.Equal(2, Assert.Single(Nhan(phieu, 2, true, (dong, 3, Restock))).Delta);

        Assert.Equal((3, 2), (dong.ReceivedQuantity, phieu.LastReceiptRevision));
        Assert.Equal(ReturnLifecycleStatus.Received, phieu.Status);
    }

    [Fact]
    public void TC41_vii_gui_lai_dot_cuoi_sau_khi_Received__rong__khong_doi_gi()
    {
        var phieu = PhieuDaDuyet();
        var dong = Dong(phieu, 2);
        Nhan(phieu, 1, true, (dong, 2, Restock));
        var version = phieu.Version;

        Assert.Empty(Nhan(phieu, 1, true, (dong, 2, Restock)));

        Assert.Equal((version, 1), (phieu.Version, phieu.LastReceiptRevision));
    }

    /// <summary>Đã nhận 2/3 `Restock` ở đợt 1. Mỗi ca sai đúng một điều.</summary>
    [Theory]
    [InlineData(1, 3, Restock)]                                  // (i) phát lại, khác số luỹ kế
    [InlineData(1, 2, Damaged)]                                  // (i) phát lại, khác cách xử lý
    [InlineData(1, 0, ReturnDisposition.Unset)]                  // phát lại đợt rỗng: đợt đó chưa từng được ghi
    [InlineData(3, 3, Restock)]                                  // (ii) nhảy
    [InlineData(0, 3, Restock)]                                  // (ii) lùi / thiếu
    [InlineData(2, 3, Damaged)]                                  // (iii) đổi cách xử lý
    [InlineData(2, 2, Restock)]                                  // (iv) không tăng
    [InlineData(2, 0, ReturnDisposition.Unset)]                  // (iv) không tăng
    [InlineData(2, 1, Restock)]                                  // (viii) giảm
    public void TC41_dot_sai__NEM_Sales_0010__khong_doi_gi(int dot, int soLuong, ReturnDisposition xuLy)
    {
        var phieu = PhieuDaDuyet();
        var dong = Dong(phieu);
        Nhan(phieu, 1, false, (dong, 2, Restock));
        var version = phieu.Version;

        var loi = Assert.Throws<BusinessException>(() => Nhan(phieu, dot, false, (dong, soLuong, xuLy)));

        Assert.Equal("eCommerce:Sales:0010", loi.Code);
        Assert.Equal((2, Restock), (dong.ReceivedQuantity, dong.Disposition));
        Assert.Equal((version, 1), (phieu.Version, phieu.LastReceiptRevision));
    }

    [Fact]
    public void Dong_sau_sai__dong_truoc_cung_khong_doi()
    {
        var phieu = PhieuDaDuyet();
        var (tot, hong) = (Dong(phieu), Dong(phieu));

        Assert.Throws<BusinessException>(() => Nhan(phieu, 1, false, (tot, 1, Restock), (hong, 4, Restock)));

        Assert.Equal((0, ReturnDisposition.Unset), (tot.ReceivedQuantity, tot.Disposition));
        Assert.Null(phieu.LastReceiptRevision);
    }

    // ── Kế hoạch chứng từ (TC-45, TC-34 (vi)) ────────────────────────────────────────────────────

    [Fact]
    public void TC45_dot_tron__Restock_truoc__L_sau__gop_SKU_trong_tung_nhanh__bo_dong_khong_tang()
    {
        var phieu = PhieuDaDuyet();
        var (a1, a2, loiA, ncc, dung) = (Dong(phieu, 3, "A"), Dong(phieu, 3, "A"), Dong(phieu, 3, "A"), Dong(phieu, 3, "B"), Dong(phieu, 3, "C"));
        Nhan(phieu, 1, false, (dung, 1, Restock));

        var ke = KeHoachNhapHangTra.Lap(phieu.ReturnNumber, 2, Nhan(phieu, 2, false,
            (loiA, 1, Damaged), (a1, 1, Restock), (a2, 2, Restock), (ncc, 3, ReturnDisposition.ReturnToSupplier), (dung, 1, Restock)));

        Assert.Equal(["TH-RT-20261224-1-2", "TH-RT-20261224-1-2-L"], ke.Select(x => x.So));
        Assert.Equal([false, true], ke.Select(x => x.HangLoi));
        Assert.Equal([("A", 3)], ke[0].Dong);
        Assert.Equal([a1.Id, a2.Id], ke[0].DongTraIds);
        Assert.Equal([("A", 1), ("B", 3)], ke[1].Dong);
        Assert.Equal([loiA.Id, ncc.Id], ke[1].DongTraIds);
    }

    [Theory]
    [InlineData(59, Restock, true)]             // `TH-` + 59 + `-1` = 64
    [InlineData(60, Restock, false)]
    [InlineData(57, Damaged, true)]             // thêm `-L` = 64
    [InlineData(58, Damaged, false)]
    public void So_chung_tu_qua_64__NEM__khong_cat(int doDai, ReturnDisposition xuLy, bool duoc)
    {
        var phieu = PhieuDaDuyet(new string('9', doDai));
        var phanTang = Nhan(phieu, 1, false, (Dong(phieu), 1, xuLy));

        if (duoc)
        {
            Assert.Equal(64, Assert.Single(KeHoachNhapHangTra.Lap(phieu.ReturnNumber, 1, phanTang)).So.Length);
        }
        else
        {
            Assert.Equal("eCommerce:Sales:0010",
                Assert.Throws<BusinessException>(() => KeHoachNhapHangTra.Lap(phieu.ReturnNumber, 1, phanTang)).Code);
        }
    }

    /// <summary>TC-34 (vii) — hai hàm gắn chứng từ không nhận dòng của nhánh kia.</summary>
    [Fact]
    public void TC34_vii_gan_chung_tu_dung_nhanh()
    {
        var phieu = PhieuDaDuyet();
        var (tot, loi, chuaNhan) = (Dong(phieu), Dong(phieu), Dong(phieu));
        Nhan(phieu, 1, false, (tot, 1, Restock), (loi, 1, Damaged));
        var ct = Guid.NewGuid();

        Assert.Throws<BusinessException>(() => loi.GanChungTuKho(ct));
        Assert.Throws<BusinessException>(() => tot.GanChungTuHangLoi(ct));
        Assert.Throws<BusinessException>(() => chuaNhan.GanChungTuHangLoi(ct));
        Assert.Throws<BusinessException>(() => loi.GanChungTuHangLoi(Guid.Empty));

        loi.GanChungTuHangLoi(ct);
        Assert.Equal((ct, null), (loi.LedgerEntryId, tot.LedgerEntryId));
    }

    // ── App service: lời gọi cổng ────────────────────────────────────────────────────────────────

    private sealed class CongGia : ICustomerReturnGateway
    {
        public List<(string So, bool HangLoi, string Dong, Guid Id)> LanGoi { get; } = [];
        public bool HangLoiNem { get; set; }

        public Task<Guid> NhapHangKhachTraAsync(
            Guid warehouseId, string number, IReadOnlyCollection<(string Sku, int Quantity)> lines, DateTime atUtc, string? note = null)
            => Ghi(warehouseId, number, lines, false);

        public Task<Guid> NhapHangLoiKhachTraAsync(
            Guid warehouseId, string number, IReadOnlyCollection<(string Sku, int Quantity)> lines, DateTime atUtc, string? note = null)
            => HangLoiNem ? throw new BusinessException("kho-hong") : Ghi(warehouseId, number, lines, true);

        private Task<Guid> Ghi(Guid kho, string so, IReadOnlyCollection<(string Sku, int Quantity)> dong, bool hangLoi)
        {
            Assert.Equal(Kho, kho);
            var id = Guid.NewGuid();
            LanGoi.Add((so, hangLoi, string.Join(",", dong.Select(x => $"{x.Sku}x{x.Quantity}")), id));
            return Task.FromResult(id);
        }
    }

    private sealed class Bo
    {
        public required CongGia Cong { get; init; }
        public required Order Don { get; init; }
        public List<OrderReturnLine> DongTra { get; } = [];
        public required OrderReturn Phieu { get; init; }
        public required OrderReturnAppService Sut { get; init; }
        public required UowManagerTra Uow { get; init; }

        /// <summary>Mỗi lời gọi một UoW, như interceptor: khoá phiếu giữ tới hết UoW.</summary>
        public async Task<OrderReturnDto> NhanAsync(int dot, params (OrderReturnLine Dong, int SoLuong, string XuLy)[] dong)
        {
            using var u = Uow.MoUowNgoai();
            var kq = await Sut.NhanHangAsync(Phieu.Id, new ReceiveOrderReturnInput
            {
                ReceiptRevision = dot,
                Lines = dong.Select(x => new ReceiveOrderReturnLineInput
                {
                    ReturnLineId = x.Dong.Id, ReceivedQuantity = x.SoLuong, Disposition = x.XuLy
                }).ToList()
            });
            await u.CompleteAsync();
            return kq;
        }
    }

    private static Bo DungBo(params (string Sku, int SoLuong)[] dongTra)
    {
        var don = new Order(Guid.NewGuid(), "WEB-W302C", "web");
        foreach (var b in new[]
                 {
                     FulfillmentStatus.Confirmed, FulfillmentStatus.Packing, FulfillmentStatus.AwaitingPickup,
                     FulfillmentStatus.OutForDelivery, FulfillmentStatus.Delivered
                 })
        {
            don.ChuyenThucHien(b, StatusActorType.Staff, Ai, "X");
        }

        don.ChuyenKetThuc(ReturnStatus.ReturnRequested, StatusActorType.Staff, Ai, "X");
        don.ChuyenKetThuc(ReturnStatus.ReturnApproved, StatusActorType.Staff, Ai, "X");

        var phieu = new OrderReturn(Guid.NewGuid(), don.Id, "RT-1", "web", Kho, "HANG_LOI", null, "K", new string('a', 64), "Staff", Ai);
        phieu.Duyet("Staff", Ai);

        var (rPhieu, rDong, rDon) = (new RepoGia<OrderReturn>(), new RepoGia<OrderReturnLine>(), new RepoGia<Order>());
        rPhieu.Them(phieu);
        rDon.Them(don);
        foreach (var (sku, soLuong) in dongTra)
        {
            rDong.Them(Dong(phieu, soLuong, sku));
        }

        var uow = new UowManagerTra();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IUnitOfWorkManager>(uow);
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        services.AddSingleton(DispatchProxy.Create<ICurrentUser, NguoiDangNhap>());
        var lazy = new AbpLazyServiceProvider(services.BuildServiceProvider());

        var xuLy = new OrderReturnService(
            rPhieu, rDong, new RepoGia<OrderReturnHistory>(), rDon, new RepoGia<OrderLine>(),
            new KhoaPhanTanGia(), new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance)) { LazyServiceProvider = lazy };
        var cong = new CongGia();

        var bo = new Bo
        {
            Phieu = phieu, Don = don, Uow = uow, Cong = cong,
            Sut = new OrderReturnAppService(rPhieu, rDong, xuLy, cong) { LazyServiceProvider = lazy }
        };
        bo.DongTra.AddRange(rDong.TatCa);
        return bo;
    }

    public class NguoiDangNhap : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? method, object?[]? args)
            => method!.Name == "get_" + nameof(ICurrentUser.Id) ? Ai : throw new NotSupportedException(method.Name);
    }

    [Fact]
    public async Task TC41_vi_cong_nhan_phan_tang_them__TC45_vi_khong_hai_loi_goi_cung_so()
    {
        var bo = DungBo(("A", 3), ("B", 2));
        var (a, b) = (bo.DongTra[0], bo.DongTra[1]);

        await bo.NhanAsync(1, (a, 1, "Restock"), (b, 1, "Damaged"));
        var dto = await bo.NhanAsync(2, (a, 3, "Restock"), (b, 2, "Damaged"));

        Assert.Equal(
            [("TH-RT-1-1", false, "Ax1"), ("TH-RT-1-1-L", true, "Bx1"), ("TH-RT-1-2", false, "Ax2"), ("TH-RT-1-2-L", true, "Bx1")],
            bo.Cong.LanGoi.Select(x => (x.So, x.HangLoi, x.Dong)));
        Assert.Equal((bo.Cong.LanGoi[2].Id, bo.Cong.LanGoi[3].Id), (a.LedgerEntryId, b.LedgerEntryId));
        Assert.Equal(("Received", 2), (dto.Status, dto.LastReceiptRevision));
    }

    /// <summary>"Nhận đủ" tính trên mọi dòng của phiếu, không chỉ các dòng gửi trong đợt (`S14F`).</summary>
    [Fact]
    public async Task Dot_chi_gui_mot_dong_du__phieu_va_don_con_mot_phan__dong_con_lai_ve_moi_Received()
    {
        var bo = DungBo(("A", 2), ("B", 2));

        var dot1 = await bo.NhanAsync(1, (bo.DongTra[0], 2, "Restock"));

        Assert.Equal(("Approved", "PartiallyReceived"), (dot1.Status, dot1.GoodsStatus));
        Assert.Equal(ReturnStatus.PartiallyReturned, bo.Don.ReturnStatus);

        var dot2 = await bo.NhanAsync(2, (bo.DongTra[1], 2, "Restock"));

        Assert.Equal(("Received", "Received"), (dot2.Status, dot2.GoodsStatus));
        Assert.Equal(ReturnStatus.Returned, bo.Don.ReturnStatus);
    }

    [Fact]
    public async Task TC20_phat_lai_cung_dot__khong_goi_cong_lan_nao_nua()
    {
        var bo = DungBo(("A", 1));

        for (var i = 0; i < 100; i++)
        {
            Assert.Equal(1, (await bo.NhanAsync(1, (bo.DongTra[0], 1, "Restock"))).LastReceiptRevision);
        }

        Assert.Single(bo.Cong.LanGoi);
    }

    [Fact]
    public async Task TC45_iii_nhanh_hang_loi_NEM__app_service_NEM_ra_ngoai()
    {
        var bo = DungBo(("A", 1), ("B", 1));
        bo.Cong.HangLoiNem = true;

        var loi = await Assert.ThrowsAsync<BusinessException>(
            () => bo.NhanAsync(1, (bo.DongTra[0], 1, "Restock"), (bo.DongTra[1], 1, "Damaged")));

        Assert.Equal("kho-hong", loi.Code);
    }

    [Theory]
    [InlineData("hai-lan")]             // một dòng gửi hai lần
    [InlineData("xu-ly-la")]            // `Enum.TryParse` nhận cả số ngoài dải
    public async Task Dau_vao_mo_ho__NEM_Sales_0010__khong_goi_cong(string ca)
    {
        var bo = DungBo(("A", 3));
        var a = bo.DongTra[0];

        var loi = await Assert.ThrowsAsync<BusinessException>(() => ca == "hai-lan"
            ? bo.NhanAsync(1, (a, 1, "Restock"), (a, 2, "Restock"))
            : bo.NhanAsync(1, (a, 1, "7")));

        Assert.Equal("eCommerce:Sales:0010", loi.Code);
        Assert.Empty(bo.Cong.LanGoi);
        Assert.Equal(0, a.ReceivedQuantity);
    }

    // ── Quyền + màn MVC ──────────────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData(nameof(OrderReturnAppService.NhanHangAsync), "eCommerce.Orders.Return.Receive")]
    [InlineData(nameof(OrderReturnAppService.DongAsync), "eCommerce.Orders.Manage")]
    public void Quyen_tung_thao_tac(string method, string quyen)
        => Assert.Equal(quyen, typeof(OrderReturnAppService).GetMethod(method)!.GetCustomAttribute<AuthorizeAttribute>()?.Policy);

    [Fact]
    public async Task Man_MVC__gui_dung_so_dot_cua_form()
    {
        var app = DispatchProxy.Create<IOrderReturnAppService, BatDotNhan>();
        var c = WebTraHangRollbackTests.GanTempData(new TraHangController(app, null!, null!, new UowDem()));

        await c.NhanHang(Guid.NewGuid(), null, 4, [Guid.NewGuid()], [2], ["Restock"]);

        var gui = ((BatDotNhan)(object)app).Nhan!;
        Assert.Equal((4, 2, "Restock"), (gui.ReceiptRevision, gui.Lines[0].ReceivedQuantity, gui.Lines[0].Disposition));
    }

    public class BatDotNhan : DispatchProxy
    {
        internal ReceiveOrderReturnInput? Nhan { get; private set; }

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            Nhan = (ReceiveOrderReturnInput)args![1]!;
            return Task.FromResult(new OrderReturnDto { ReturnNumber = "RT-1", Status = "Received", GoodsStatus = "Received" });
        }
    }
}
