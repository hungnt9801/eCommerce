using System.Text.RegularExpressions;
using eCommerce.Kernel.Money;
using eCommerce.Reporting;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-002` (`WP-32` lát 2e), phần thuần: gộp lãi gộp lúc đọc (`TongHopLaiGop`, `TinhLaiGop.LaiGop`). Phần app service và DTO:
/// `LaiGopDocAppServiceTests`; PostgreSQL thật: `ReportingCongKyChotHostTests.LaiGopDoc`.
/// </summary>
public class LaiGopTongHopTests
{
    private static readonly DateOnly D = new(2026, 12, 1);
    private static readonly DateOnly E = new(2026, 12, 2);
    private static readonly DateOnly F = new(2026, 12, 3);
    private static readonly DateTime Luc = new(2026, 12, 5, 3, 0, 0, DateTimeKind.Utc);
    private static readonly IRoundingPolicy LamTron = new RoundHalfAwayFromZeroPolicy();

    private static OLaiGop O(
        decimal doanhThu, DateOnly? ngay = null, NguonBaoCao nguon = NguonBaoCao.DonHang, int soChungTu = 1,
        decimal chietKhau = 0m, decimal phiSan = 0m, decimal phiShip = 0m, int coPhiSan = 0, int thieuShip = 0, int thieuSan = 0)
        => new(ngay ?? D, nguon, soChungTu, doanhThu, chietKhau, phiSan, phiShip, coPhiSan, thieuShip, thieuSan);

    /// <summary>Ô tổng hợp trước khi có cột phí.</summary>
    private static OLaiGop OCu(decimal doanhThu, DateOnly ngay, NguonBaoCao nguon = NguonBaoCao.DonHang, int soChungTu = 1)
        => new(ngay, nguon, soChungTu, doanhThu, 0m, null, null, null, null, null);

    private static NhomDongLaiGop Dong(
        string sku, decimal thanhTien, decimal? giaVon, decimal soLuong = 1m, int soDong = 1, DateOnly? ngay = null,
        NguonBaoCao nguon = NguonBaoCao.DonHang)
        => new(ngay ?? D, nguon, sku, soLuong, giaVon, soDong, thanhTien);

    private static SoLieuLaiGop Tinh(
        IReadOnlyCollection<OLaiGop> o, IReadOnlyCollection<NhomDongLaiGop> dong, bool locSku = false, params KyDaChot[] ky)
        => TongHopLaiGop.TinhPhamVi(o, dong, ky, locSku, LamTron);

    private static CauNoiLaiGop? Noi(IReadOnlyCollection<OLaiGop> o, IReadOnlyCollection<NhomDongLaiGop> dong, bool locSku = false)
        => TongHopLaiGop.CauNoi(Tinh(o, dong, locSku), TongHopLaiGop.TheoSku(o, dong, LamTron));

    private static KyDaChot KyCua(DateOnly ngay) => new(Guid.NewGuid(), ngay, ngay, Luc);

    // ═════════════════════════ LG2 cấp kỳ và cấp SKU ═════════════════════════

    [Fact]
    public void TC68_LG2_ky_mot_don__100000_tru_60000_tru_5000_tru_15000_bang_20000()
    {
        var kq = Tinh([O(100_000m, phiSan: 5_000m, phiShip: 15_000m)], [Dong("A", 100_000m, 60_000m)]);

        Assert.Equal(20_000m, kq.LaiGop);
        Assert.Equal((100_000m, 60_000m, 5_000m, 15_000m), (kq.DoanhThu, kq.GiaVon, kq.PhiSan, kq.PhiShip));
        Assert.Equal(0.2m, kq.TyLeLaiGop);
    }

    [Theory]
    [InlineData(null, 1, 1)]
    [InlineData(1, null, 1)]
    [InlineData(1, 1, null)]
    public void TC68_mot_so_hang_chua_biet__ham_tru_tra_null__khong_coi_la_0(int? giaVon, int? phiSan, int? phiShip)
    {
        static Money? Tien(int? x) => x is { } so ? Money.Vnd(so) : null;

        Assert.Null(TinhLaiGop.LaiGop(Money.Vnd(10m), Tien(giaVon), Tien(phiSan), Tien(phiShip)));
    }

    [Fact]
    public void TC69_loc_Sku__khong_co_lai_gop_sau_phi__OrderLevelFeesNotAllocated__lai_gop_dong_van_co()
    {
        OLaiGop[] o = [O(100_000m, phiSan: 5_000m, phiShip: 15_000m)];
        NhomDongLaiGop[] dong = [Dong("A", 60_000m, 30_000m), Dong("B", 40_000m, 30_000m)];

        var kq = Tinh(o, dong, locSku: true);

        Assert.Null(kq.LaiGop);
        Assert.Null(kq.TyLeLaiGop);
        Assert.True(kq.OrderLevelFeesNotAllocated);
        Assert.False(kq.CostMissing);
        Assert.Equal(30_000m, TongHopLaiGop.TheoSku(o, dong, LamTron).Single(x => x.Sku == "A").LaiGopDong);
        Assert.Null(Noi(o, dong, locSku: true));
        Assert.False(Tinh(o, dong).OrderLevelFeesNotAllocated);   // đối chứng: không lọc
    }

    // ═════════════════════════ Cầu nối (BR-003) ═════════════════════════

    private static readonly OLaiGop[] OCauNoi = [O(96_000m, chietKhau: 4_000m, phiSan: 5_000m, phiShip: 15_000m)];
    private static readonly NhomDongLaiGop[] DongCauNoi = [Dong("A", 60_000m, 30_000m), Dong("B", 40_000m, 30_000m)];

    [Fact]
    public void TC70_cau_noi_SKU_xuong_ky__40000_tru_4000_tru_5000_tru_15000_bang_16000()
    {
        var cau = Noi(OCauNoi, DongCauNoi);

        Assert.Equal(new CauNoiLaiGop(40_000m, 4_000m, 5_000m, 15_000m, 16_000m), cau);
        Assert.Equal(cau!.LaiGop, cau.TongLaiGopDong - cau.ChietKhauChungTu - cau.PhiSan - cau.PhiShip);
        Assert.Equal(cau.LaiGop, Tinh(OCauNoi, DongCauNoi).LaiGop);
    }

    /// <summary>`LaiGop` của cầu nối là số của kỳ: nếu tính lại từ các số hạng thì đẳng thức luôn đúng và che chỗ lệch.</summary>
    [Fact]
    public void TC70_o_lech_dong_1_dong__cau_noi_de_lo_cho_lech__khong_tu_can()
    {
        var cau = Noi([O(96_001m, chietKhau: 4_000m, phiSan: 5_000m, phiShip: 15_000m)], DongCauNoi)!;

        Assert.Equal(16_001m, cau.LaiGop);
        Assert.NotEqual(cau.LaiGop, cau.TongLaiGopDong - cau.ChietKhauChungTu - cau.PhiSan - cau.PhiShip);
    }

    [Theory]
    [InlineData(false)]   // ngày kỳ mở ⇒ FeesNotAggregated
    [InlineData(true)]    // ngày kỳ đã chốt ⇒ ReadModelBeforeGrossMargin
    public void TC70_them_mot_o_phi_NULL_vao_pham_vi__CauNoi_null(bool daChot)
    {
        OLaiGop[] o = [.. OCauNoi, OCu(10_000m, E)];
        NhomDongLaiGop[] dong = [.. DongCauNoi, Dong("A", 10_000m, 1_000m, ngay: E)];
        var tong = TongHopLaiGop.TinhPhamVi(o, dong, daChot ? [KyCua(E)] : [], false, LamTron);

        Assert.Null(TongHopLaiGop.CauNoi(tong, TongHopLaiGop.TheoSku(o, dong, LamTron)));
    }

    [Fact]
    public void TC70_mot_dong_thieu_gia_von__CauNoi_null()
        => Assert.Null(Noi(OCauNoi, [DongCauNoi[0], Dong("B", 40_000m, null)]));

    // ═════════════════════════ ô phí NULL (BR-002) ═════════════════════════

    [Fact]
    public void TC71_o_phi_NULL_o_ky_mo__LaiGop_null_va_FeesNotAggregated__khong_tru_phi_0()
    {
        var kq = Tinh([OCu(100_000m, D)], [Dong("A", 100_000m, 60_000m)]);

        Assert.Null(kq.LaiGop);
        Assert.Null(kq.TyLeLaiGop);
        Assert.Null(kq.GiaVon);
        Assert.Null(kq.PhiSan);
        Assert.Null(kq.PhiShip);
        Assert.True(kq.FeesNotAggregated);
        Assert.False(kq.ReadModelBeforeGrossMargin);
        Assert.Equal(100_000m, kq.DoanhThu);   // doanh thu không đổi
    }

    [Fact]
    public void TC79_chi_o_cu_thuoc_ky_da_chot__ReadModelBeforeGrossMargin__khong_bat_CostMissing()
    {
        var kq = Tinh([OCu(100_000m, D)], [Dong("A", 100_000m, null)], ky: KyCua(D));

        Assert.True(kq.ReadModelBeforeGrossMargin);
        Assert.False(kq.FeesNotAggregated);
        Assert.False(kq.CostMissing);
        Assert.Null(kq.LaiGop);
        Assert.Null(kq.GiaVon);
        Assert.Equal(100_000m, kq.DoanhThu);
    }

    [Fact]
    public void TC79_D_ky_chot_E_ky_mo_F_thieu_gia_that__ca_ba_co_true__hang_SKU_o_D_null_khong_nem()
    {
        OLaiGop[] o = [OCu(100_000m, D), OCu(50_000m, E), O(30_000m, F)];
        NhomDongLaiGop[] dong =
        [
            Dong("SKU-D", 100_000m, null, ngay: D), Dong("SKU-E", 50_000m, null, ngay: E), Dong("SKU-F", 30_000m, null, ngay: F)
        ];

        var kq = Tinh(o, dong, ky: KyCua(D));

        Assert.Equal((true, true, true), (kq.ReadModelBeforeGrossMargin, kq.FeesNotAggregated, kq.CostMissing));
        Assert.Null(kq.LaiGop);

        var hang = TongHopLaiGop.TheoSku(o, dong, LamTron).ToDictionary(x => x.Sku);
        Assert.Equal((null, null, false), (hang["SKU-D"].GiaVon, hang["SKU-D"].LaiGopDong, hang["SKU-D"].CostMissing));
        Assert.Equal((null, null, true), (hang["SKU-F"].GiaVon, hang["SKU-F"].LaiGopDong, hang["SKU-F"].CostMissing));
    }

    /// <summary>Cột cũ xét theo từng ô `(ngày, nguồn)`, không theo ngày: ô bán lẻ cùng ngày đã tổng hợp lại vẫn báo thiếu giá vốn.</summary>
    [Fact]
    public void TC79_cung_ngay_hai_nguon__chi_dong_cua_o_cu_duoc_bo_qua()
    {
        var kq = Tinh(
            [OCu(100_000m, D), O(20_000m, D, NguonBaoCao.BanLe)],
            [Dong("A", 100_000m, null), Dong("B", 20_000m, null, nguon: NguonBaoCao.BanLe)]);

        Assert.True(kq.CostMissing);
        Assert.True(kq.FeesNotAggregated);
    }

    // ═════════════════════════ thiếu giá vốn (BR-002, BR-003) ═════════════════════════

    [Fact]
    public void TC16_TC73_mot_dong_thieu_gia_von_trong_ky__GrossProfit_null_va_CostMissing__khong_thay_bang_0()
    {
        var kq = Tinh([O(100_000m)], [Dong("A", 60_000m, 30_000m), Dong("B", 40_000m, null)]);

        Assert.True(kq.CostMissing);
        Assert.Null(kq.GiaVon);
        Assert.Null(kq.LaiGop);
        Assert.Null(kq.TyLeLaiGop);
        Assert.Equal(100_000m, kq.DoanhThu);
    }

    [Fact]
    public void TC16_gia_von_0_la_gia_hop_le__LaiGop_co_so()
    {
        var kq = Tinh([O(100_000m)], [Dong("A", 100_000m, 0m)]);

        Assert.False(kq.CostMissing);
        Assert.Equal((0m, 100_000m), (kq.GiaVon, kq.LaiGop));
    }

    [Fact]
    public void TyLe_la_ty_so_chua_nhan_100__doanh_thu_0_thi_null()
    {
        Assert.Equal(0.4m, Tinh([O(100_000m)], [Dong("A", 100_000m, 60_000m)]).TyLeLaiGop);

        var khong = Tinh([O(0m)], [Dong("A", 0m, 100m)]);
        Assert.Equal(-100m, khong.LaiGop);
        Assert.Null(khong.TyLeLaiGop);
    }

    // ═════════════════════════ làm tròn (BR-005, D-566, D-714 ⑥ iii) ═════════════════════════

    [Theory]
    [InlineData("0.333", "10001", 7)]
    [InlineData("0.5", "1001", 3)]
    [InlineData("1.5", "3", 4)]
    [InlineData("0.001", "499.9999", 1000)]
    [InlineData("2.345", "12345.6789", 11)]
    public void TC50_COUNT_nhan_tien_dong_da_lam_tron_bang_tong_tung_dong(string soLuong, string gia, int soDong)
    {
        var sl = decimal.Parse(soLuong, System.Globalization.CultureInfo.InvariantCulture);
        var donGia = decimal.Parse(gia, System.Globalization.CultureInfo.InvariantCulture);

        var tungDong = Enumerable.Range(0, soDong).Sum(_ => TinhLaiGop.GiaVonDong(sl, donGia, LamTron).Amount);
        var gop = Tinh([O(1m)], [Dong("A", 1m, donGia, sl, soDong)]).GiaVon;

        Assert.Equal(tungDong, gop);
    }

    [Theory]
    [InlineData(true)]    // gộp một nhóm ba dòng
    [InlineData(false)]   // ba nhóm một dòng
    public void TC50_D714_ba_dong_0_5_nhan_1001__gia_von_1503__khong_lam_tron_o_tong(bool gop)
    {
        NhomDongLaiGop[] dong = gop
            ? [Dong("A", 3_000m, 1001m, 0.5m, soDong: 3)]
            : [.. new[] { "A", "B", "C" }.Select(x => Dong(x, 1_000m, 1001m, 0.5m))];

        Assert.Equal(1_503m, Tinh([O(3_000m)], dong).GiaVon);
    }

    /// <summary>Tiền dòng có hai chữ số thập phân đi thẳng tới kết quả; tầng đọc không làm tròn lại về đồng.</summary>
    [Fact]
    public void TC50_tang_doc_khong_lam_tron_lai_doanh_thu_va_lai_gop_dong()
    {
        OLaiGop[] o = [O(9_990.99m)];
        NhomDongLaiGop[] dong = [Dong("A", 9_990.99m, 100m, 0.333m, soDong: 3)];

        var kq = Tinh(o, dong);

        Assert.Equal((9_990.99m, 99m, 9_891.99m), (kq.DoanhThu, kq.GiaVon, kq.LaiGop));
        Assert.Equal(9_891.99m, TongHopLaiGop.TheoSku(o, dong, LamTron).Single().LaiGopDong);
        Assert.Equal(9_891.99m, Noi(o, dong)!.TongLaiGopDong);
    }

    // ═════════════════════════ độc lập VAT, phí sàn dự kiến (qua hàm gộp của job) ═════════════════════════

    private static ChungTuBanHangNguon Don(decimal? phiSan = null, decimal? phiShip = null, bool laDonSan = false,
        NguonBaoCao nguon = NguonBaoCao.DonHang)
        => new(nguon, Guid.NewGuid(), "DH", D, Luc, null, null, null, 0m, phiSan, phiShip, laDonSan);

    private static DongBanHangNguon DongCua(ChungTuBanHangNguon chungTu, decimal thanhTien = 100_000m, decimal? vat = null)
        => new(Guid.NewGuid(), chungTu.ChungTuId, "SKU-A", null, 1m, thanhTien, 0m, thanhTien, vat, thanhTien * (vat ?? 0m) / 100m);

    /// <summary>Gộp như job rồi đọc như báo cáo, mọi dòng cùng giá vốn 60.000.</summary>
    private static SoLieuLaiGop QuaJob(IReadOnlyList<ChungTuBanHangNguon> chungTu, IReadOnlyList<DongBanHangNguon> dong)
    {
        var ketQua = TongHopDoanhThu.TinhNgay(chungTu, dong);

        return Tinh(
            [.. ketQua.TongHop.Select(x => new OLaiGop(
                x.NgayKinhDoanh, x.Nguon, x.SoChungTu, x.DoanhThu, x.ChietKhauChungTu, x.PhiSan, x.PhiShipThucTe,
                x.SoDonCoPhiSan, x.SoDonThieuPhiShip, x.SoDonThieuPhiSan))],
            [.. ketQua.Dong.Select(x => new NhomDongLaiGop(x.NgayKinhDoanh, x.Nguon, x.Sku, x.SoLuong, 60_000m, 1, x.ThanhTienDong))]);
    }

    [Fact]
    public void TC38_hai_chung_tu_cung_tien_truoc_VAT__VAT_0_va_10__cung_lai_gop()
    {
        var don = Don(phiShip: 15_000m);

        var khongThue = QuaJob([don], [DongCua(don, vat: 0m)]);
        var coThue = QuaJob([don], [DongCua(don, vat: 10m)]);

        Assert.Equal(25_000m, khongThue.LaiGop);
        Assert.Equal(khongThue.LaiGop, coThue.LaiGop);
        Assert.Equal(khongThue.TyLeLaiGop, coThue.TyLeLaiGop);
    }

    [Fact]
    public void TC39_VatAmount_khac_0__LG2_bang_DT_tru_gia_von_tru_phi__ham_lai_gop_khong_nhac_thue()
    {
        var don = Don(phiSan: 5_000m, phiShip: 15_000m, laDonSan: true);

        Assert.Equal(100_000m - 60_000m - 5_000m - 15_000m, QuaJob([don], [DongCua(don, vat: 10m)]).LaiGop);

        var goc = new DirectoryInfo(AppContext.BaseDirectory);

        while (goc is not null && !File.Exists(Path.Combine(goc.FullName, "eCommerce.slnx")))
        {
            goc = goc.Parent;
        }

        foreach (var tep in new[] { "TinhLaiGop.cs", "TongHopLaiGop.cs" })
        {
            var ma = File.ReadAllLines(Path.Combine(
                    goc!.FullName, "modules", "Reporting", "eCommerce.Reporting.Domain", "BaoCao", tep))
                .Where(x => !x.TrimStart().StartsWith("//", StringComparison.Ordinal))
                .ToList();

            Assert.Contains(ma, x => x.Contains("LaiGop", StringComparison.Ordinal));   // lưới an toàn
            Assert.DoesNotContain(ma, x => Regex.IsMatch(x, "Vat|Tax|Thue"));
        }
    }

    [Fact]
    public void TC40_don_san_phi_du_kien_20000_chua_settlement__LG2_bang_LG1_tru_20000__SettlementPending()
    {
        var khongPhi = Don(phiShip: 0m);
        var san = Don(phiSan: 20_000m, phiShip: 0m, laDonSan: true);

        var lg1 = QuaJob([khongPhi], [DongCua(khongPhi)]);
        var lg2 = QuaJob([san], [DongCua(san)]);

        Assert.Equal(lg1.LaiGop - 20_000m, lg2.LaiGop);
        Assert.Equal((20_000m, true), (lg2.PhiSan, lg2.SettlementPending));
        Assert.False(lg1.SettlementPending);
    }

    // ═════════════════════════ đếm đơn chưa có số phí (D-692) ═════════════════════════

    [Fact]
    public void TC91_5_them_don_thieu_phi_doanh_thu_0__GrossProfit_SettlementPending_CostMissing_khong_doi()
    {
        var coPhi = Don(phiShip: 15_000m);
        var thieu = Don(laDonSan: true);
        var dongKhongDoanhThu = DongCua(thieu, thanhTien: 0m);

        var truoc = QuaJob([coPhi], [DongCua(coPhi)]);
        var ketQua = TongHopDoanhThu.TinhNgay([coPhi, thieu], [DongCua(coPhi), dongKhongDoanhThu]);
        var o = ketQua.TongHop.Single();
        // Dòng doanh thu 0 đi kèm giá vốn 0 để chỉ đo tác động của việc thiếu phí.
        var sau = Tinh(
            [new OLaiGop(o.NgayKinhDoanh, o.Nguon, o.SoChungTu, o.DoanhThu, o.ChietKhauChungTu, o.PhiSan, o.PhiShipThucTe,
                o.SoDonCoPhiSan, o.SoDonThieuPhiShip, o.SoDonThieuPhiSan)],
            [Dong("A", 100_000m, 60_000m), Dong("B", 0m, 0m)]);

        Assert.Equal((1, 1, 2), (sau.SoDonThieuPhiShip, sau.SoDonThieuPhiSan, sau.SoChungTuDonHang));
        Assert.Equal(25_000m, sau.LaiGop);
        Assert.Equal(
            (truoc.LaiGop, truoc.SettlementPending, truoc.CostMissing), (sau.LaiGop, sau.SettlementPending, sau.CostMissing));
    }

    [Fact]
    public void TC91_6_pham_vi_co_o_phi_NULL__hai_so_dem_cua_lai_gop_la_null()
    {
        var kq = Tinh([O(1m, thieuShip: 2, thieuSan: 1), OCu(1m, E)], []);

        Assert.Equal((null, null), (kq.SoDonThieuPhiShip, kq.SoDonThieuPhiSan));

        var du = Tinh([O(1m, thieuShip: 2, thieuSan: 1), O(1m, E, thieuShip: 3)], []);
        Assert.Equal((5, 1), (du.SoDonThieuPhiShip, du.SoDonThieuPhiSan));   // đối chứng
    }

    [Fact]
    public void TC91_8_OrderDocumentCount_chi_dem_o_DonHang__gom_ca_o_phi_NULL()
    {
        OLaiGop[] o = [O(1m, nguon: NguonBaoCao.BanLe, soChungTu: 2), O(1m, soChungTu: 3)];

        Assert.Equal(3, Tinh(o, []).SoChungTuDonHang);
        Assert.Equal(5, Tinh([.. o, OCu(1m, E, soChungTu: 2)], []).SoChungTuDonHang);
    }

    // ═════════════════════════ hàng SKU ═════════════════════════

    [Fact]
    public void TheoSku_gop_khong_phan_biet_hoa_thuong__thu_tu_thanh_tien_giam_dan_roi_Sku__so_luong_nhan_so_dong()
    {
        var hang = TongHopLaiGop.TheoSku(
            [O(1m)],
            [Dong("b", 50m, 1m, 2m, soDong: 3), Dong("C", 80m, 1m), Dong("B", 30m, 1m), Dong("A", 80m, 1m)],
            LamTron);

        Assert.Equal(["A", "B", "C"], hang.Select(x => x.Sku));
        Assert.Equal((80m, 7m), (hang[1].ThanhTien, hang[1].SoLuong));
    }
}
