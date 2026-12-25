using eCommerce.Orders;
using eCommerce.Settings;
using eCommerce.Tests.AddressSync.HaTang;
using eCommerce.Tests.Pricing.HaTang;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;

namespace eCommerce.Tests.Sales;

/// <summary>
/// `SAL-006` lát `W30-2a` — trục **tiền** của phiếu trả, guard `Return:0012`, hai cạnh `SAL-003` CR-3 và CR-2.
/// Hàng rào DB, bản đồ mã HTTP và đường "không đứt" trên PostgreSQL thật nằm ở `eCommerce.IntegrationTests`.
/// </summary>
public class OrderReturnTienHoanTests
{
    private static readonly Guid Ai = Guid.NewGuid();

    private static OrderReturn Tao(decimal? tongDeNghi = 200_000m)
    {
        var phieu = new OrderReturn(
            Guid.NewGuid(), Guid.NewGuid(), "RT-20261224-1", "web", Guid.NewGuid(), "HANG_LOI",
            null, "K-W302A", new string('a', 64), "Staff", Ai);

        if (tongDeNghi is { } tong)
        {
            phieu.KhoiTaoTienHoan(tong);
        }

        return phieu;
    }

    /// <summary>Chưa duyệt thì không hoàn (`D-681`) ⇒ ca hoàn tiền dựng phiếu đã duyệt.</summary>
    private static OrderReturn TaoDaDuyet()
    {
        var phieu = Tao();
        phieu.Duyet("Staff", Ai);
        return phieu;
    }

    private static void NhanDu(OrderReturn phieu)
    {
        phieu.Duyet("Staff", Ai);
        var dong = new OrderReturnLine(Guid.NewGuid(), phieu.Id, Guid.NewGuid(), "SKU-1", 2, 100_000m, 0m, 0m, 2, 0);
        phieu.NhanHang("Staff", Ai, 1, [(dong, 2, ReturnDisposition.Restock)], daNhanDuTatCaDong: true, DateTime.UtcNow);
    }

    /// <summary>`Processing`/`Unknown`/`Failed` chưa có đường sinh ra ở lát này (2e/2f) ⇒ đặt thẳng để khoá guard.</summary>
    private static void DatTrucTien(OrderReturn phieu, ReturnRefundStatus trangThai)
        => typeof(OrderReturn).GetProperty(nameof(OrderReturn.RefundStatus))!.SetValue(phieu, trangThai);

    private static string Ma(Action viec) => Assert.Throws<BusinessException>(viec).Code!;

    // ── Trục tiền (BR-SAL-006-001, 010, 015) ─────────────────────────────────────────────────────

    [Fact]
    public void Khoi_tao__khong_co_gi_de_hoan_NotRequired__con_lai_Pending__chi_mot_lan()
    {
        Assert.Equal(ReturnRefundStatus.NotRequired, Tao(0m).RefundStatus);

        var phieu = Tao(1m);
        Assert.Equal(ReturnRefundStatus.Pending, phieu.RefundStatus);
        Assert.Equal(0, phieu.Version);
        Assert.Equal(SalesErrorCodes.PhieuTraKhongHopLe, Ma(() => phieu.KhoiTaoTienHoan(1m)));
    }

    [Fact]
    public void TC50_bang_canh_tien__DUNG_13_canh_nay__khong_them_khong_bot()
    {
        const ReturnRefundStatus khong = ReturnRefundStatus.NotRequired;
        const ReturnRefundStatus cho = ReturnRefundStatus.Pending;
        const ReturnRefundStatus dang = ReturnRefundStatus.Processing;
        const ReturnRefundStatus xong = ReturnRefundStatus.Succeeded;
        const ReturnRefundStatus hong = ReturnRefundStatus.Failed;
        const ReturnRefundStatus mo = ReturnRefundStatus.Unknown;

        (ReturnRefundStatus, ReturnRefundStatus)[] mongDoi =
        [
            (cho, dang), (hong, dang),
            (dang, xong), (dang, cho), (dang, hong), (dang, mo),
            (mo, xong), (mo, hong), (mo, cho),
            (cho, khong), (cho, xong), (hong, khong), (hong, xong)
        ];

        var tatCa = Enum.GetValues<ReturnRefundStatus>();
        var canh = (from tu in tatCa from den in tatCa where ReturnRefundStateMachine.CoCanh(tu, den) select (tu, den)).ToList();

        Assert.Equal(mongDoi.OrderBy(x => x), canh.OrderBy(x => x));
    }

    [Fact]
    public void Enum_luu_DB__so_dich_danh()
    {
        Assert.Equal(
            [0, 1, 2, 3, 4, 5],
            new[]
            {
                ReturnRefundStatus.NotRequired, ReturnRefundStatus.Pending, ReturnRefundStatus.Processing,
                ReturnRefundStatus.Succeeded, ReturnRefundStatus.Failed, ReturnRefundStatus.Unknown
            }.Select(x => (int)x));
        Assert.Equal(
            [0, 1, 2, 3],
            new[]
            {
                OrderRefundStatus.Processing, OrderRefundStatus.Succeeded, OrderRefundStatus.Failed, OrderRefundStatus.Unknown
            }.Select(x => (int)x));
    }

    [Fact]
    public void TC27_ba_truc_cua_phieu__khong_co_setter_cong_khai()
    {
        foreach (var ten in new[] { nameof(OrderReturn.Status), nameof(OrderReturn.GoodsStatus), nameof(OrderReturn.RefundStatus) })
        {
            Assert.Null(typeof(OrderReturn).GetProperty(ten)!.GetSetMethod(nonPublic: false));
        }
    }

    [Fact]
    public void Hoan_mot_phan_roi_du__Pending_roi_Succeeded__moi_lan_tang_Version_hai()
    {
        var phieu = TaoDaDuyet();

        phieu.GhiNhanHoanTien(50_000m, ReturnRefundMethod.Manual, 200_000m);
        Assert.Equal(ReturnRefundStatus.Pending, phieu.RefundStatus);
        Assert.Equal(3, phieu.Version);

        phieu.GhiNhanHoanTien(150_000m, ReturnRefundMethod.Manual, 200_000m);
        Assert.Equal(ReturnRefundStatus.Succeeded, phieu.RefundStatus);
        Assert.Equal(200_000m, phieu.RefundedAmount);
        Assert.Equal(5, phieu.Version);

        // Hấp thụ: trần còn rộng vẫn không hoàn thêm ⇒ chặn là do trạng thái, không phải do trần.
        Assert.Equal(SalesErrorCodes.PhieuTraKhongHopLe,
            Ma(() => phieu.GhiNhanHoanTien(1m, ReturnRefundMethod.Manual, 999_000m)));
        Assert.Equal(200_000m, phieu.RefundedAmount);
    }

    [Fact]
    public void Hoan_vuot_so_de_nghi__NEM_Return_0007__khong_ghi_gi()
    {
        var phieu = TaoDaDuyet();

        Assert.Equal("eCommerce:Return:0007",
            Ma(() => phieu.GhiNhanHoanTien(200_001m, ReturnRefundMethod.Manual, 200_000m)));
        Assert.Equal(0m, phieu.RefundedAmount);
        Assert.Equal(ReturnRefundStatus.Pending, phieu.RefundStatus);
        Assert.Equal(1, phieu.Version);
    }

    [Fact]
    public void Hoan_vuot_do_CONG_DON__NEM_Return_0007()
    {
        var phieu = TaoDaDuyet();
        phieu.GhiNhanHoanTien(150_000m, ReturnRefundMethod.Manual, 200_000m);

        Assert.Equal("eCommerce:Return:0007",
            Ma(() => phieu.GhiNhanHoanTien(50_001m, ReturnRefundMethod.Manual, 200_000m)));
        Assert.Equal(150_000m, phieu.RefundedAmount);
        Assert.Equal(3, phieu.Version);
    }

    /// <summary>BR-SAL-006-010 — làm tròn về đồng (nửa ra xa 0) **rồi mới** so trần: số được so cũng là số được lưu.</summary>
    [Theory]
    [InlineData(200_000.4, 200_000, ReturnRefundStatus.Succeeded)]
    [InlineData(49_999.5, 50_000, ReturnRefundStatus.Pending)]
    public void Hoan_so_le__lam_tron_ve_dong_roi_moi_so_tran_va_luu(double nhap, int daLuu, ReturnRefundStatus trangThai)
    {
        var phieu = TaoDaDuyet();

        phieu.GhiNhanHoanTien((decimal)nhap, ReturnRefundMethod.Manual, 200_000m);

        Assert.Equal((decimal)daLuu, phieu.RefundedAmount);
        Assert.Equal(trangThai, phieu.RefundStatus);
    }

    /// <summary>BR-SAL-006-010 — 200.000,5 tròn lên 200.001 (vượt trần); 0,4 tròn về 0 (không phải hoàn tiền).</summary>
    [Theory]
    [InlineData(200_000.5, "eCommerce:Return:0007")]
    [InlineData(0.4, "eCommerce:Sales:0010")]
    public void Hoan_so_le__sau_lam_tron_vuot_tran_hoac_bang_0__NEM__khong_doi_gi(double nhap, string ma)
    {
        var phieu = TaoDaDuyet();

        Assert.Equal(ma, Ma(() => phieu.GhiNhanHoanTien((decimal)nhap, ReturnRefundMethod.Manual, 200_000m)));

        Assert.Equal(0m, phieu.RefundedAmount);
        Assert.Equal(ReturnRefundStatus.Pending, phieu.RefundStatus);
        Assert.Equal(1, phieu.Version);
    }

    [Fact]
    public void Hoan_tien_phieu_NotRequired__NEM_0010()
        => Assert.Equal(SalesErrorCodes.PhieuTraKhongHopLe,
            Ma(() => Tao(0m).GhiNhanHoanTien(1m, ReturnRefundMethod.Manual, 0m)));

    [Fact]
    public void Dong_phieu_khi_tien_chua_nga_ngu__NEM_Return_0012__hoan_du_thi_dong()
    {
        var phieu = Tao();
        NhanDu(phieu);

        Assert.Equal("eCommerce:Return:0012", Ma(() => phieu.Dong("Staff", Ai, DateTime.UtcNow)));
        Assert.Equal(ReturnLifecycleStatus.Received, phieu.Status);

        phieu.GhiNhanHoanTien(200_000m, ReturnRefundMethod.Manual, 200_000m);
        phieu.Dong("Staff", Ai, DateTime.UtcNow);

        Assert.Equal(ReturnLifecycleStatus.Closed, phieu.Status);
    }

    [Theory]
    [InlineData(ReturnRefundStatus.Pending)]
    [InlineData(ReturnRefundStatus.Processing)]
    [InlineData(ReturnRefundStatus.Failed)]
    [InlineData(ReturnRefundStatus.Unknown)]
    public void TC22_dong_phieu_voi_moi_trang_thai_tien_chua_xong__NEM_Return_0012(ReturnRefundStatus trangThai)
    {
        var phieu = Tao();
        NhanDu(phieu);
        DatTrucTien(phieu, trangThai);
        var version = phieu.Version;

        Assert.Equal("eCommerce:Return:0012", Ma(() => phieu.Dong("Staff", Ai, DateTime.UtcNow)));

        Assert.Equal(ReturnLifecycleStatus.Received, phieu.Status);
        Assert.Null(phieu.ClosedAtUtc);
        Assert.Equal(version, phieu.Version);
    }

    [Fact]
    public void Dong_phieu_khong_co_gi_de_hoan__dong_duoc()
    {
        var phieu = Tao(0m);
        NhanDu(phieu);

        phieu.Dong("Staff", Ai, DateTime.UtcNow);

        Assert.Equal(ReturnLifecycleStatus.Closed, phieu.Status);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TC21_dong_khi_hang_chua_ve__NEM_0010__du_tien_da_hoan_du_hay_chua(bool daHoanDu)
    {
        var phieu = Tao();
        phieu.Duyet("Staff", Ai);

        if (daHoanDu)
        {
            phieu.GhiNhanHoanTien(200_000m, ReturnRefundMethod.Manual, 200_000m);
        }

        Assert.Equal(SalesErrorCodes.PhieuTraKhongHopLe, Ma(() => phieu.Dong("Staff", Ai, DateTime.UtcNow)));
        Assert.Equal(ReturnLifecycleStatus.Approved, phieu.Status);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TC50_ii_tu_choi_hoac_huy__Pending_ve_NotRequired__Version_chi_tang_mot(bool tuChoi)
    {
        var phieu = Tao();

        if (tuChoi)
        {
            phieu.TuChoi("Staff", Ai, "Không đủ điều kiện");
        }
        else
        {
            phieu.Huy("Staff", Ai, "Khách đổi ý");
        }

        Assert.Equal(ReturnRefundStatus.NotRequired, phieu.RefundStatus);
        Assert.Equal(1, phieu.Version);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Tu_choi_hoac_huy_khi_da_co_tien_ra__NEM_Return_0012__khong_doi_gi(bool tuChoi)
    {
        var phieu = Tao();
        // Phiếu `Requested` không còn hoàn được (`D-681`), nhưng dữ liệu ghi trước đó có thể đã ra tiền ⇒ đặt thẳng để khoá guard.
        typeof(OrderReturn).GetProperty(nameof(OrderReturn.RefundedAmount))!.SetValue(phieu, 10_000m);

        Assert.Equal("eCommerce:Return:0012", Ma(() => TuChoiHoacHuy(phieu, tuChoi)));

        Assert.Equal(ReturnLifecycleStatus.Requested, phieu.Status);
        Assert.Equal(ReturnRefundStatus.Pending, phieu.RefundStatus);
        Assert.Equal(0, phieu.Version);
    }

    [Fact]
    public void Huy_phieu_da_duyet_va_da_hoan__NEM_Return_0012__khong_doi_gi()
    {
        var phieu = TaoDaDuyet();
        phieu.GhiNhanHoanTien(10_000m, ReturnRefundMethod.Manual, 200_000m);

        Assert.Equal("eCommerce:Return:0012", Ma(() => phieu.Huy("Staff", Ai, "Khách đổi ý")));

        Assert.Equal(ReturnLifecycleStatus.Approved, phieu.Status);
        Assert.Equal(ReturnRefundStatus.Pending, phieu.RefundStatus);
        Assert.Equal(3, phieu.Version);
    }

    /// <summary>TC-58 (`D-681`): cả hai đường hoàn, ở tầng entity; chốt tiền hoàn thì không đòi duyệt.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TC58_phieu_chua_duyet__khong_hoan__NEM_Sales_0010(bool quaCong)
    {
        var phieu = Tao();

        Assert.Equal(SalesErrorCodes.PhieuTraKhongHopLe, Ma(() =>
        {
            if (quaCong)
            {
                phieu.BatDauHoanQuaCong();
            }
            else
            {
                phieu.GhiNhanHoanTien(1m, ReturnRefundMethod.Manual, 200_000m);
            }
        }));

        Assert.Equal((0m, ReturnRefundStatus.Pending, 0), (phieu.RefundedAmount, phieu.RefundStatus, phieu.Version));

        phieu.ChotTienHoan("Khách bỏ");
        Assert.Equal(ReturnRefundStatus.NotRequired, phieu.RefundStatus);
    }

    [Theory]
    [InlineData(true, ReturnRefundStatus.Processing)]
    [InlineData(true, ReturnRefundStatus.Unknown)]
    [InlineData(false, ReturnRefundStatus.Processing)]
    [InlineData(false, ReturnRefundStatus.Unknown)]
    [InlineData(false, ReturnRefundStatus.Failed)]
    public void Tu_choi_hoac_huy_khi_dang_hoan__chua_ghi_dong_nao__van_NEM_Return_0012(
        bool tuChoi, ReturnRefundStatus trangThai)
    {
        var phieu = Tao();
        DatTrucTien(phieu, trangThai);

        Assert.Equal("eCommerce:Return:0012", Ma(() => TuChoiHoacHuy(phieu, tuChoi)));

        Assert.Equal(ReturnLifecycleStatus.Requested, phieu.Status);
        Assert.Equal(trangThai, phieu.RefundStatus);
        Assert.Equal(0, phieu.Version);
    }

    private static void TuChoiHoacHuy(OrderReturn phieu, bool tuChoi)
    {
        if (tuChoi)
        {
            phieu.TuChoi("Staff", Ai, "Không đủ điều kiện");
        }
        else
        {
            phieu.Huy("Staff", Ai, "Khách đổi ý");
        }
    }

    // ── SAL-003 CR-3 + CR-2 (`sal-003` TC-31…TC-35) ──────────────────────────────────────────────

    private static Order DonDaGiao(params ReturnStatus[] duong)
    {
        var don = new Order(Guid.NewGuid(), "WEB-W302A", "web");
        don.ChuyenThucHien(FulfillmentStatus.Confirmed, StatusActorType.Staff, Ai, "X");
        don.ChuyenThucHien(FulfillmentStatus.Packing, StatusActorType.Staff, Ai, "X");
        don.ChuyenThucHien(FulfillmentStatus.AwaitingPickup, StatusActorType.Staff, Ai, "X");
        don.ChuyenThucHien(FulfillmentStatus.OutForDelivery, StatusActorType.Staff, Ai, "X");
        don.ChuyenThucHien(FulfillmentStatus.Delivered, StatusActorType.Staff, Ai, "X");

        foreach (var buoc in duong)
        {
            don.ChuyenKetThuc(buoc, StatusActorType.Staff, Ai, "X");
        }

        return don;
    }

    private static Order DonKetThuc(string kieu)
    {
        switch (kieu)
        {
            case "Returned":
                return DonDaGiao(ReturnStatus.ReturnRequested, ReturnStatus.ReturnApproved, ReturnStatus.Returned);
            case "ReturnRejected":
                return DonDaGiao(ReturnStatus.ReturnRequested, ReturnStatus.ReturnRejected);
            default:
                var don = new Order(Guid.NewGuid(), "WEB-W302A-H", "web");
                don.HuyDon(StatusActorType.Staff, Ai, "KHACH_HUY");
                return don;
        }
    }

    [Theory]
    [InlineData(ReturnStatus.ReturnRequested)]
    [InlineData(ReturnStatus.ReturnRequested, ReturnStatus.ReturnApproved)]
    public void TC34_huy_tra_ve_Open__tao_lai_duoc(params ReturnStatus[] duong)
    {
        var don = DonDaGiao(duong);
        var version = don.ClosureVersion;
        var soLichSu = don.StatusHistory.Count;

        var lichSu = don.ChuyenKetThuc(ReturnStatus.Open, StatusActorType.Staff, Ai, "HUY_TRA");

        Assert.Equal(ReturnStatus.Open, don.ReturnStatus);
        Assert.Equal(version + 1, don.ClosureVersion);
        Assert.Equal(soLichSu + 1, don.StatusHistory.Count);
        Assert.Equal("HUY_TRA", lichSu.ReasonCode);
        Assert.Equal(OrderStatus.Completed, don.Status);
        Assert.Equal("Thành công",
            OrderStateMachine.NhanHienThi(don.FulfillmentStatus, don.ReturnStatus, don.IsCancelled));
        don.ChuyenKetThuc(ReturnStatus.ReturnRequested, StatusActorType.Staff, Ai, "X");
    }

    [Fact]
    public void TC35_truc_ket_thuc_dung_9_canh__chi_hai_canh_ve_Open()
    {
        var tatCa = Enum.GetValues<ReturnStatus>();
        var canh = (from tu in tatCa
                    from den in tatCa
                    where OrderStateMachine.CoCanh(OrderAxis.Closure, (int)tu, (int)den)
                    select (tu, den)).ToList();

        Assert.Equal(9, canh.Count);
        Assert.Equal(
            [ReturnStatus.ReturnRequested, ReturnStatus.ReturnApproved],
            canh.Where(c => c.den == ReturnStatus.Open).Select(c => c.tu).OrderBy(x => x));
    }

    [Fact]
    public void TC35_ve_Open_tu_trang_thai_khac__NEM__khong_them_lich_su()
    {
        var motPhan = DonDaGiao(ReturnStatus.ReturnRequested, ReturnStatus.ReturnApproved, ReturnStatus.PartiallyReturned);

        foreach (var (don, ma) in new[]
                 {
                     (DonDaGiao(), OrderErrorCodes.ChuyenTrangThaiKhongHopLe),
                     (motPhan, OrderErrorCodes.ChuyenTrangThaiKhongHopLe),
                     (DonKetThuc("Returned"), OrderErrorCodes.TrangThaiHapThu),
                     (DonKetThuc("ReturnRejected"), OrderErrorCodes.TrangThaiHapThu),
                     (DonKetThuc("Cancelled"), OrderErrorCodes.TrangThaiHapThu)
                 })
        {
            var soLichSu = don.StatusHistory.Count;

            Assert.Equal(ma, Ma(() => don.ChuyenKetThuc(ReturnStatus.Open, StatusActorType.Staff, Ai, "HUY_TRA")));
            Assert.Equal(soLichSu, don.StatusHistory.Count);
        }
    }

    [Theory]
    [InlineData("Returned")]
    [InlineData("ReturnRejected")]
    [InlineData("Cancelled")]
    public void TC31_CR2_don_da_ket_thuc__truc_doi_soat_van_ghi_duoc(string kieu)
    {
        var don = DonKetThuc(kieu);
        var (ketThuc, daHuy, trangThai) = (don.ReturnStatus, don.IsCancelled, don.Status);
        var soLichSu = don.StatusHistory.Count;

        don.ChuyenDoiSoat(ReconciliationStatus.Matched, StatusActorType.SystemJob, null, "DOI_SOAT");

        Assert.Equal(ReconciliationStatus.Matched, don.ReconciliationStatus);
        Assert.Equal(1, don.ReconciliationVersion);
        Assert.Equal(soLichSu + 1, don.StatusHistory.Count);
        Assert.Equal((ketThuc, daHuy, trangThai), (don.ReturnStatus, don.IsCancelled, don.Status));
        // Hấp thụ riêng của trục 3 vẫn còn.
        Assert.Equal(OrderErrorCodes.TrangThaiHapThu,
            Ma(() => don.ChuyenDoiSoat(ReconciliationStatus.Mismatched, StatusActorType.SystemJob, null, "X")));
    }

    [Theory]
    [InlineData("Returned")]
    [InlineData("ReturnRejected")]
    [InlineData("Cancelled")]
    public void TC32_CR2_truc_khac_van_bi_chan__truc_tai_chinh_van_ghi_duoc(string kieu)
    {
        var don = DonKetThuc(kieu);
        var soLichSu = don.StatusHistory.Count;

        Assert.Equal(OrderErrorCodes.TrangThaiHapThu,
            Ma(() => don.ChuyenThucHien(FulfillmentStatus.Returning, StatusActorType.Staff, Ai, "X")));
        Assert.Equal(OrderErrorCodes.TrangThaiHapThu,
            Ma(() => don.ChuyenKetThuc(ReturnStatus.ReturnRequested, StatusActorType.Staff, Ai, "X")));
        Assert.Equal(soLichSu, don.StatusHistory.Count);
        Assert.True(don.DatTrangThaiThanhToan(PaymentStatus.Paid));
    }

    [Theory]
    [InlineData(ReturnStatus.ReturnRejected, "Thành công")]
    [InlineData(ReturnStatus.ReturnRequested, "Đang hoàn")]
    [InlineData(ReturnStatus.ReturnApproved, "Đang hoàn")]
    [InlineData(ReturnStatus.PartiallyReturned, "Đang hoàn")]
    public void TC33_CR2_nhan_don_da_giao(ReturnStatus ketThuc, string nhan)
        => Assert.Equal(nhan, OrderStateMachine.NhanHienThi(FulfillmentStatus.Delivered, ketThuc, false));

    // ── Dịch vụ phiếu trả (repository giả) — không có unique/CHECK/UoW thật; phần đó ở integration ──

    private sealed class Bo
    {
        public RepoGia<OrderReturn> Phieu { get; } = new();
        public RepoGia<OrderReturnLine> Dong { get; } = new();
        public RepoGia<OrderReturnHistory> LichSu { get; } = new();
        public RepoGia<Order> Don { get; } = new();
        public RepoGia<OrderLine> DongDon { get; } = new();
        public required DichVuTungUow Sut { get; set; }
        public required Order DonGoc { get; set; }
        public required OrderLine DongGoc { get; set; }
    }

    /// <summary>Mỗi thao tác một UoW đã commit, như app service thật: khoá theo phiếu giữ tới hết UoW nên gọi liền hai thao tác
    /// trong **một** UoW là tự chặn chính mình.</summary>
    private sealed class DichVuTungUow(OrderReturnService sut, UowManagerTra uow, RepoGia<OrderRefund> lanHoan)
    {
        public Task<OrderReturn> TaoPhieuAsync(
            Guid donId, Guid khoId, string lyDo, string? ghiChu, (Guid, int)[] dong, string khoa,
            StatusActorType kieu, Guid? ai, DateTime? luc = null)
            => sut.TaoPhieuAsync(donId, khoId, lyDo, ghiChu, dong, khoa, kieu, ai, _ => Task.CompletedTask, luc);

        public Task<OrderReturn> DuyetAsync(Guid id, StatusActorType kieu, Guid? ai)
            => ChayAsync(() => sut.DuyetAsync(id, kieu, ai, _ => Task.CompletedTask));

        public Task<OrderReturn> TuChoiAsync(Guid id, string lyDo, StatusActorType kieu, Guid? ai)
            => ChayAsync(() => sut.TuChoiAsync(id, lyDo, kieu, ai));

        public Task<OrderReturn> HuyAsync(Guid id, string lyDo, StatusActorType kieu, Guid? ai)
            => ChayAsync(() => sut.HuyAsync(id, lyDo, kieu, ai));

        public Task<OrderReturn> NhanHangAsync(
            Guid id, (Guid, int, ReturnDisposition)[] ketQua, StatusActorType kieu, Guid? ai)
            => ChayAsync(async () => (await sut.NhanHangAsync(id, 1, ketQua, kieu, ai)).Phieu);

        public Task<OrderReturn> DongAsync(Guid id, StatusActorType kieu, Guid? ai)
            => ChayAsync(() => sut.DongAsync(id, kieu, ai));

        public Task<OrderReturn> GhiNhanHoanTienAsync(Guid id, decimal soTien, StatusActorType kieu, Guid? ai)
            => ChayAsync(() => sut.GhiNhanHoanTienAsync(
                id, new YeuCauHoanTay(lanHoan.TatCa.Count(x => x.ReturnId == id) + 1, soTien, "UNC-1"),
                (_, _, _) => Task.FromResult<GiaoDichDaHoan?>(null), kieu, ai));

        private async Task<OrderReturn> ChayAsync(Func<Task<OrderReturn>> viec)
        {
            using var u = uow.MoUowNgoai();
            var kq = await viec();
            await u.CompleteAsync();
            return kq;
        }
    }

    // ── `W30-4`: vế còn thiếu của TC-06, TC-42, TC-54 (vi), BR-014 ────────────────────────────────

    /// <summary>TC-06 (`D-140`), BR-SAL-006-001: đơn đã HUỶ bị chặn trước `ChuyenKetThuc`.</summary>
    [Fact]
    public async Task TC06_tao_phieu_cho_don_da_HUY__NEM_Sales_0010__khong_ghi_gi()
    {
        var bo = DungBo();
        typeof(Order).GetProperty(nameof(Order.IsCancelled))!.SetValue(bo.DonGoc, true);
        typeof(Order).GetProperty(nameof(Order.Status))!.SetValue(bo.DonGoc, OrderStatus.Cancelled);
        var soLichSuDon = bo.DonGoc.StatusHistory.Count;

        var loi = await Assert.ThrowsAsync<BusinessException>(() => TaoAsync(bo, 1, "K-1"));

        Assert.Equal("eCommerce:Sales:0010", loi.Code);
        Assert.Empty(bo.Phieu.TatCa);
        Assert.Empty(bo.Dong.TatCa);
        Assert.Empty(bo.LichSu.TatCa);
        Assert.Equal(0, bo.DongGoc.ReturnedQuantity);
        Assert.Equal(soLichSuDon, bo.DonGoc.StatusHistory.Count);
    }

    /// <summary>TC-42 (iii)(v)(xi), BR-SAL-006-001/004: phiếu trước bị từ chối hoặc đã đóng ⇒ không có phiếu thứ hai.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TC42_iii_v_phieu_truoc_Rejected_hoac_Closed__tao_phieu_2__NEM_Order_0006(bool daDong)
    {
        var bo = DungBo();
        var phieu = await TaoAsync(bo, 3, "K-1");

        if (daDong)
        {
            var dong = Assert.Single(bo.Dong.TatCa);
            await bo.Sut.DuyetAsync(phieu.Id, StatusActorType.Staff, Ai);
            await bo.Sut.NhanHangAsync(phieu.Id, [(dong.Id, 3, ReturnDisposition.Restock)], StatusActorType.Staff, Ai);
            await bo.Sut.GhiNhanHoanTienAsync(phieu.Id, 300_000m, StatusActorType.Staff, Ai);
            await bo.Sut.DongAsync(phieu.Id, StatusActorType.Staff, Ai);
            Assert.Equal(ReturnLifecycleStatus.Closed, phieu.Status);
        }
        else
        {
            await bo.Sut.TuChoiAsync(phieu.Id, "Không đủ điều kiện", StatusActorType.Staff, Ai);
        }

        var daGiu = bo.DongGoc.ReturnedQuantity;

        var loi = await Assert.ThrowsAsync<BusinessException>(() => TaoAsync(bo, 1, "K-2"));

        Assert.Equal(OrderErrorCodes.TrangThaiHapThu, loi.Code);
        Assert.Single(bo.Phieu.TatCa);
        Assert.Equal(daGiu, bo.DongGoc.ReturnedQuantity);
    }

    /// <summary>TC-42 (ix), BR-SAL-006-001: đã nhận một phần thì không huỷ được, không nhả giữ chỗ.</summary>
    [Fact]
    public async Task TC42_ix_huy_phieu_da_nhan_mot_phan__NEM_Sales_0010__khong_doi()
    {
        var bo = DungBo();
        var phieu = await TaoAsync(bo, 2, "K-1");
        var dong = Assert.Single(bo.Dong.TatCa);
        await bo.Sut.DuyetAsync(phieu.Id, StatusActorType.Staff, Ai);
        await bo.Sut.NhanHangAsync(phieu.Id, [(dong.Id, 1, ReturnDisposition.Restock)], StatusActorType.Staff, Ai);
        var truoc = (phieu.Status, phieu.Version, bo.DonGoc.ReturnStatus, bo.DongGoc.ReturnedQuantity, bo.LichSu.TatCa.Count());

        var loi = await Assert.ThrowsAsync<BusinessException>(
            () => bo.Sut.HuyAsync(phieu.Id, "Khách đổi ý", StatusActorType.Staff, Ai));

        Assert.Equal("eCommerce:Sales:0010", loi.Code);
        Assert.Equal(truoc, (phieu.Status, phieu.Version, bo.DonGoc.ReturnStatus, bo.DongGoc.ReturnedQuantity, bo.LichSu.TatCa.Count()));
        Assert.Equal(ReturnStatus.PartiallyReturned, bo.DonGoc.ReturnStatus);
    }

    /// <summary>
    /// BR-SAL-006-014: cả vòng đời, mọi dòng lịch sử phiếu có tác nhân, định danh, mã lý do (mã tương quan: các ca `D666_*`).
    /// TC-54 (vi): phiếu mới của đơn không có thuế/giảm cấp đơn mang hai cột phân bổ `0` và hoàn tay được.
    /// </summary>
    [Fact]
    public async Task BR014_TC54_vi_ca_vong__moi_dong_lich_su_co_tac_nhan_va_ly_do__phieu_moi_hoan_duoc()
    {
        var bo = DungBo();
        var phieu = await TaoAsync(bo, 1, "K-1");
        var dong = Assert.Single(bo.Dong.TatCa);
        Assert.Equal((0m, 0m), (dong.OrderDiscountAllocatedSnapshot, dong.OrderTaxAllocatedSnapshot));

        await bo.Sut.DuyetAsync(phieu.Id, StatusActorType.Staff, Ai);
        await bo.Sut.NhanHangAsync(phieu.Id, [(dong.Id, 1, ReturnDisposition.Restock)], StatusActorType.Staff, Ai);
        await bo.Sut.GhiNhanHoanTienAsync(phieu.Id, 100_000m, StatusActorType.Staff, Ai);
        await bo.Sut.DongAsync(phieu.Id, StatusActorType.Staff, Ai);

        Assert.Equal((100_000m, ReturnLifecycleStatus.Closed), (phieu.RefundedAmount, phieu.Status));
        var lichSu = bo.LichSu.TatCa.ToList();
        Assert.Equal(["Goods", "Lifecycle", "Refund"], lichSu.Select(x => x.Axis).Distinct().OrderBy(x => x, StringComparer.Ordinal));
        Assert.All(lichSu, x =>
        {
            Assert.Equal((nameof(StatusActorType.Staff), (Guid?)Ai), (x.ActorType, x.ActorId));
            Assert.False(string.IsNullOrWhiteSpace(x.ReasonCode));
        });
    }

    private static Bo DungBo()
    {
        var don = DonDaGiao();
        var dongDon = don.AddLine(Guid.NewGuid(), "SKU-1", 3, 100_000m);
        typeof(OrderLine).GetProperty(nameof(OrderLine.OrderId))!.SetValue(dongDon, don.Id);

        var bo = new Bo { Sut = null!, DonGoc = don, DongGoc = dongDon };
        bo.Don.Them(don);
        bo.DongDon.Them(dongDon);

        var uow = new UowManagerTra();
        var lichSuDon = new RepoGia<OrderStatusHistory>();
        foreach (var ls in don.StatusHistory)
        {
            lichSuDon.Them(ls);
        }

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IUnitOfWorkManager>(uow);
        services.AddSingleton<ISettingProvider>(new SettingGia(new() { [TenChinhSach.DonHang_CuaSoDoiTra_Ngay] = "7" }));
        services.AddSingleton<IRepository<OrderStatusHistory, Guid>>(lichSuDon);
        services.AddSingleton<IOrderReturnEventPublisher>(new SuKienPhieuTraGia());
        var lanHoan = new RepoGia<OrderRefund>();
        services.AddSingleton<IRepository<OrderRefund, Guid>>(lanHoan);
        services.AddSingleton<ICorrelationIdProvider>(new CorrelationGia());
        bo.Sut = new DichVuTungUow(new OrderReturnService(
            bo.Phieu, bo.Dong, bo.LichSu, bo.Don, bo.DongDon,
            new KhoaPhanTanGia(), new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance))
        {
            LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider())
        }, uow, lanHoan);

        return bo;
    }

    private static Task<OrderReturn> TaoAsync(Bo bo, int soLuong, string khoa)
        => bo.Sut.TaoPhieuAsync(
            bo.DonGoc.Id, Guid.NewGuid(), "HANG_LOI", null, [(bo.DongGoc.Id, soLuong)], khoa,
            StatusActorType.Staff, Ai);

    [Fact]
    public async Task Dich_vu__tao_duyet_nhan_hoan_dong__ghi_snapshot_va_lich_su_tien()
    {
        var bo = DungBo();
        bo.DongGoc.TangTra(1);                                  // một phần đã trả/giữ trước đó

        var phieu = await TaoAsync(bo, 2, "K-1");
        var dong = Assert.Single(bo.Dong.TatCa);

        Assert.Equal(3, dong.OrderLineQuantitySnapshot);
        Assert.Equal(1, dong.ReturnedBeforeQuantity);
        Assert.Equal(ReturnRefundStatus.Pending, phieu.RefundStatus);

        await bo.Sut.DuyetAsync(phieu.Id, StatusActorType.Staff, Ai);
        await bo.Sut.NhanHangAsync(phieu.Id, [(dong.Id, 2, ReturnDisposition.Damaged)], StatusActorType.Staff, Ai);

        var loi = await Assert.ThrowsAsync<BusinessException>(
            () => bo.Sut.DongAsync(phieu.Id, StatusActorType.Staff, Ai));
        Assert.Equal("eCommerce:Return:0012", loi.Code);

        await bo.Sut.GhiNhanHoanTienAsync(phieu.Id, 50_000m, StatusActorType.Staff, Ai);
        await bo.Sut.GhiNhanHoanTienAsync(phieu.Id, 150_000m, StatusActorType.Staff, Ai);
        await bo.Sut.DongAsync(phieu.Id, StatusActorType.Staff, Ai);

        Assert.Equal(ReturnLifecycleStatus.Closed, phieu.Status);
        var tien = bo.LichSu.TatCa.Where(x => x.Axis == "Refund").OrderBy(x => x.VersionAfter).ToList();
        Assert.Equal(
            [(1, 2), (2, 1), (1, 2), (2, 3)],
            tien.Select(x => (x.FromStatus, x.ToStatus)));
        Assert.Equal(4, tien.Select(x => x.VersionAfter).Distinct().Count());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Dich_vu__huy_phieu__don_ve_Open__nha_giu_cho__hai_dong_lich_su_cung_Version(bool daDuyet)
    {
        var bo = DungBo();
        var phieu = await TaoAsync(bo, 2, "K-1");

        if (daDuyet)
        {
            await bo.Sut.DuyetAsync(phieu.Id, StatusActorType.Staff, Ai);
        }

        await bo.Sut.HuyAsync(phieu.Id, "Khách đổi ý", StatusActorType.Staff, Ai);

        Assert.Equal(ReturnStatus.Open, bo.DonGoc.ReturnStatus);
        Assert.Equal("HUY_TRA", bo.DonGoc.StatusHistory.Last().ReasonCode);
        Assert.Equal((int)ReturnStatus.Open, bo.DonGoc.StatusHistory.Last().ToStatus);
        Assert.Equal(0, bo.DongGoc.ReturnedQuantity);
        Assert.Equal(ReturnRefundStatus.NotRequired, phieu.RefundStatus);
        var cuoi = bo.LichSu.TatCa.Where(x => x.VersionAfter == phieu.Version).ToList();
        Assert.Equal(["Lifecycle", "Refund"], cuoi.Select(x => x.Axis).OrderBy(x => x, StringComparer.Ordinal));

        // Đơn đã về `Open` ⇒ tạo phiếu khác được (số phiếu trùng là chuyện của DB thật — xem integration).
        var phieu2 = await TaoAsync(bo, 1, "K-2");
        Assert.Equal(ReturnStatus.ReturnRequested, bo.DonGoc.ReturnStatus);
        await bo.Sut.DuyetAsync(phieu2.Id, StatusActorType.Staff, Ai);
        await bo.Sut.NhanHangAsync(
            phieu2.Id, [(bo.Dong.TatCa.Single(x => x.ReturnId == phieu2.Id).Id, 1, ReturnDisposition.Damaged)], StatusActorType.Staff, Ai);

        // Trần hoàn chỉ tính dòng của **phiếu này** (100.000), không cộng dòng của phiếu đã huỷ (200.000).
        var loi = await Assert.ThrowsAsync<BusinessException>(
            () => bo.Sut.GhiNhanHoanTienAsync(phieu2.Id, 100_001m, StatusActorType.Staff, Ai));
        Assert.Equal("eCommerce:Return:0007", loi.Code);
    }

    /// <summary>Phiếu đã huỷ vẫn giữ số của nó (unique `ReturnNumber`) ⇒ phiếu sau cùng ngày lấy hậu tố kế tiếp.</summary>
    [Fact]
    public async Task Dich_vu__huy_roi_tao_lai_trong_ngay__so_phieu_hau_to_1_roi_2()
    {
        var bo = DungBo();
        var luc = new DateTime(2026, 12, 24, 3, 0, 0, DateTimeKind.Utc);
        Task<OrderReturn> TaoLuc(string khoa) => bo.Sut.TaoPhieuAsync(
            bo.DonGoc.Id, Guid.NewGuid(), "HANG_LOI", null, [(bo.DongGoc.Id, 1)], khoa,
            StatusActorType.Staff, Ai, luc);

        var dau = await TaoLuc("K-1");
        await bo.Sut.HuyAsync(dau.Id, "Khách đổi ý", StatusActorType.Staff, Ai);
        var sau = await TaoLuc("K-2");

        Assert.Equal("RT-20261224-1", dau.ReturnNumber);
        Assert.Equal("RT-20261224-2", sau.ReturnNumber);
    }

    [Fact]
    public async Task Dich_vu__tu_choi__truc_tien_NotRequired__hai_dong_lich_su_cung_Version__nha_giu_cho()
    {
        var bo = DungBo();
        var phieu = await TaoAsync(bo, 2, "K-1");

        await bo.Sut.TuChoiAsync(phieu.Id, "Không đủ điều kiện", StatusActorType.Staff, Ai);

        Assert.Equal(ReturnStatus.ReturnRejected, bo.DonGoc.ReturnStatus);
        Assert.Equal(ReturnRefundStatus.NotRequired, phieu.RefundStatus);
        Assert.Equal(0, bo.DongGoc.ReturnedQuantity);
        var cuoi = bo.LichSu.TatCa.Where(x => x.VersionAfter == phieu.Version).OrderBy(x => x.Axis, StringComparer.Ordinal).ToList();
        Assert.Equal(["Lifecycle", "Refund"], cuoi.Select(x => x.Axis));
        Assert.Equal(
            ((int)ReturnRefundStatus.Pending, (int)ReturnRefundStatus.NotRequired),
            (cuoi[1].FromStatus, cuoi[1].ToStatus));
    }

    /// <summary>`D-135` — ánh xạ chặt phiếu ↔ đơn khi huỷ. Hai ca "lệch chéo" là ca bảng cạnh **không** tự bắt.</summary>
    [Theory]
    [InlineData(false, ReturnStatus.ReturnApproved)]
    [InlineData(true, ReturnStatus.ReturnRequested)]
    [InlineData(false, ReturnStatus.Open)]
    public async Task Dich_vu__huy_phieu_lech_voi_don__NEM_Order_0001__truc_4_khong_doi(bool daDuyet, ReturnStatus trangThaiDon)
    {
        var bo = DungBo();
        var phieu = await TaoAsync(bo, 1, "K-1");

        if (daDuyet)
        {
            await bo.Sut.DuyetAsync(phieu.Id, StatusActorType.Staff, Ai);
        }

        typeof(Order).GetProperty(nameof(Order.ReturnStatus))!.SetValue(bo.DonGoc, trangThaiDon);

        var loi = await Assert.ThrowsAsync<BusinessException>(
            () => bo.Sut.HuyAsync(phieu.Id, "Khách đổi ý", StatusActorType.Staff, Ai));

        Assert.Equal(OrderErrorCodes.ChuyenTrangThaiKhongHopLe, loi.Code);
        Assert.Equal(trangThaiDon, bo.DonGoc.ReturnStatus);
    }
}
