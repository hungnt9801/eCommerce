using eCommerce.Inventory;
using eCommerce.Kernel.Money;
using eCommerce.Reporting;
using Volo.Abp;

namespace eCommerce.Tests.Reporting;

/// <summary>Ba hàm thuần của lát 4a (`REP-003-arch` §5.3): tính tồn một ngày, giá trị tồn, tập ngày của làn L1.</summary>
public class TinhTonNgayTests
{
    private static readonly DateOnly Ngay = new(2026, 12, 10);
    private static readonly Guid KhoA = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid KhoB = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");
    private static readonly IRoundingPolicy LamTron = new RoundHalfAwayFromZeroPolicy();

    private static PhatSinhKho Ps(StockMovementType loai, decimal soLuong, Guid? kho = null, string sku = "SKU-1")
    {
        var dau = StockMovementEffect.Of(loai);

        return new PhatSinhKho(
            kho ?? KhoA, sku, loai, soLuong,
            soLuong * dau.OnHand, soLuong * dau.Reserved, soLuong * dau.Holding, soLuong * dau.Damaged);
    }

    private static SoDuKho Du(decimal onHand, decimal reserved = 0, decimal holding = 0, decimal damaged = 0, Guid? kho = null,
        string sku = "SKU-1")
        => new(kho ?? KhoA, sku, onHand, reserved, holding, damaged);

    [Fact]
    public void TC37_SaleQty_chi_gom_ba_loai_xuat_ban()
    {
        StockMovementType[] loaiKhac =
        [
            StockMovementType.TransferIn, StockMovementType.TransferOut, StockMovementType.SupplierReturnOut,
            StockMovementType.OtherOut, StockMovementType.StocktakeLoss, StockMovementType.DamagedIn,
            StockMovementType.DamagedOut, StockMovementType.WarrantyHold, StockMovementType.Hold
        ];
        List<PhatSinhKho> ps =
        [
            Ps(StockMovementType.Sale, 3), Ps(StockMovementType.RetailSaleOut, 2), Ps(StockMovementType.ShippingOut, 2),
            .. loaiKhac.Select(x => Ps(x, 1))
        ];

        var ton = Assert.Single(TinhTonNgay.Tinh(Ngay, [Du(100)], ps));

        Assert.Equal((7m, 1m, 1m, 0m, 0m, 0m),
            (ton.SaleQty, ton.TransferInQty, ton.TransferOutQty, ton.ReceiptQty, ton.ReturnQty, ton.AdjustmentDelta));
        Assert.Equal(100m + ps.Sum(x => x.OnHandDelta), ton.CuoiNgay.OnHand);
        Assert.Equal(100m, ton.OpeningQty);
    }

    [Fact]
    public void Cot_phan_ra_va_bon_chieu_cong_don_tu_so_du_dau()
    {
        var ton = Assert.Single(TinhTonNgay.Tinh(
            Ngay,
            [Du(10, reserved: 2, holding: 1, damaged: 1)],
            [
                Ps(StockMovementType.Receipt, 5), Ps(StockMovementType.CustomerReturn, 1), Ps(StockMovementType.Adjustment, 2),
                Ps(StockMovementType.Reservation, 4), Ps(StockMovementType.ReservationRelease, 1),
                Ps(StockMovementType.Hold, 2), Ps(StockMovementType.HoldRelease, 1),
                Ps(StockMovementType.DamagedIn, 3), Ps(StockMovementType.DamagedOut, 1)
            ]));

        Assert.Equal((10m, 5m, 1m, 2m), (ton.OpeningQty, ton.ReceiptQty, ton.ReturnQty, ton.AdjustmentDelta));
        Assert.Equal(Du(17, reserved: 5, holding: 2, damaged: 3), ton.CuoiNgay);
        Assert.Equal(17m - 5m - 2m - 3m, ton.ClosingAvailable);
    }

    [Fact]
    public void Cap_khong_phat_sinh_van_co_dong__cap_moi_trong_ngay_cung_co__xep_theo_kho_SKU()
    {
        var ton = TinhTonNgay.Tinh(
            Ngay,
            [Du(0, kho: KhoB, sku: "DA-VE-0"), Du(3, sku: "Z")],
            [Ps(StockMovementType.Receipt, 4, sku: "a"), Ps(StockMovementType.Receipt, 1, kho: KhoB, sku: "M")]);

        Assert.Equal(
            [(KhoA, "Z", 3m, 3m), (KhoA, "a", 0m, 4m), (KhoB, "DA-VE-0", 0m, 0m), (KhoB, "M", 0m, 1m)],
            ton.Select(x => (x.CuoiNgay.KhoId, x.CuoiNgay.Sku, x.OpeningQty, x.CuoiNgay.OnHand)));
    }

    [Theory]
    [InlineData(StockMovementType.Sale)]                    // OnHand âm
    [InlineData(StockMovementType.ReservationRelease)]      // Reserved âm
    [InlineData(StockMovementType.HoldRelease)]             // Holding âm
    [InlineData(StockMovementType.DamagedOut)]              // Damaged âm (OnHand đủ)
    [InlineData(StockMovementType.Reservation)]             // khả dụng âm
    public void So_am_thi_NEM_0006_kem_kho_SKU_ngay(StockMovementType loai)
    {
        var dau = loai == StockMovementType.DamagedOut ? Du(5) : Du(0);

        var loi = Assert.Throws<BusinessException>(() => TinhTonNgay.Tinh(Ngay, [dau], [Ps(loai, 1)]));

        Assert.Equal(ReportingErrorCodes.TonKhoAm, loi.Code);
        Assert.Equal((KhoA, "SKU-1", Ngay), ((Guid)loi.Data["kho"]!, (string)loi.Data["sku"]!, (DateOnly)loi.Data["ngay"]!));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(100, "USD")]
    [InlineData(100, null)]
    public void TC13_thieu_gia_von_hoac_khac_VND__gia_tri_trong(int? gia, string? loaiTien)
        => Assert.Null(GiaTriTon.Tinh(5, gia, loaiTien, LamTron));

    [Fact]
    public void TC13_gia_von_0_la_0__va_chi_lam_tron_mot_lan()
    {
        Assert.Equal(0m, GiaTriTon.Tinh(5, 0m, "VND", LamTron)!.Amount);
        // 3 × 33.333,5 = 100.000,5 ⇒ 100.001; làm tròn đơn giá trước thì ra 100.002.
        Assert.Equal(100_001m, GiaTriTon.Tinh(3, 33_333.5m, "vnd", LamTron)!.Amount);
    }

    private static readonly DateOnly HomNay = new(2026, 12, 29);

    private static IReadOnlyList<DateOnly> Khoang(DateOnly tu, DateOnly den)
        => Enumerable.Range(0, den.DayNumber - tu.DayNumber + 1).Select(i => tu.AddDays(i)).ToList();

    [Fact]
    public void Tap_ngay__chua_co_anh__30_ngay_toi_hom_qua()
    {
        var tap = TapNgayTonKho.Tinh(HomNay, new DateOnly(2020, 1, 1), null, null, []);

        Assert.Equal(Khoang(HomNay.AddDays(-30), HomNay.AddDays(-1)), tap.CacNgay);
        Assert.Equal(0, tap.SoNgayDaChot);
    }

    [Theory]
    [InlineData(null, 25, 26, 28)]   // không có bút toán mới: từ ngày sau ảnh lớn nhất
    [InlineData(10, 25, 10, 28)]     // bút toán lùi: từ ngày sớm nhất bị chạm
    [InlineData(27, 25, 26, 28)]     // bút toán mới hơn ảnh lớn nhất: không nhảy cóc
    [InlineData(1, 25, 5, 28)]       // không tính trước ngày ảnh nhỏ nhất (05/12)
    public void Tap_ngay__da_co_anh(int? butToan, int anhLonNhat, int tu, int den)
    {
        static DateOnly N(int d) => new(2026, 12, d);

        var tap = TapNgayTonKho.Tinh(HomNay, butToan is { } b ? N(b) : null, N(5), N(anhLonNhat), []);

        Assert.Equal(Khoang(N(tu), N(den)), tap.CacNgay);
    }

    [Fact]
    public void Tap_ngay__bo_ngay_thuoc_ky_DaChot_va_dem()
    {
        static DateOnly N(int d) => new(2026, 12, d);
        var ky = new KyDaChot(Guid.NewGuid(), N(22), N(23), DateTime.UtcNow);

        var tap = TapNgayTonKho.Tinh(HomNay, N(21), N(1), N(28), [ky]);

        Assert.Equal([N(21), N(24), N(25), N(26), N(27), N(28)], tap.CacNgay);
        Assert.Equal(2, tap.SoNgayDaChot);
    }

    [Fact]
    public void Tap_ngay__anh_da_toi_hom_qua_va_khong_co_but_toan__rong()
        => Assert.Empty(TapNgayTonKho.Tinh(HomNay, null, HomNay.AddDays(-9), HomNay.AddDays(-1), []).CacNgay);
}
