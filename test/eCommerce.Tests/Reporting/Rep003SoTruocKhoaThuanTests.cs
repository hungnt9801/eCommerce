using eCommerce.Reporting;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-003` lát 8c — hai hàm thuần của lượt so trước khoá (`REP-003-arch` §5.7.4; `D-755`, `D-769`):
/// <see cref="PhamViDauVan"/> (khoảng ngày phải canh, ngày phải so lại) và <see cref="SoDoiChieu.Gon"/> (rút gọn kết quả).
/// </summary>
public class Rep003SoTruocKhoaThuanTests
{
    private static DateOnly T9(int ngay) => new(2026, 9, ngay);

    private static DauVanO O(BangDauVan bang, DateOnly ngay, int bam = 1) => new(bang, ngay, 1, bam);

    // ═════════════════════════ PhamViDauVan ═════════════════════════

    /// <summary>13/09/2026 là Chủ nhật; 30/09/2026 là thứ Tư, cuối tháng và cuối quý.</summary>
    [Theory]
    [InlineData("2026-09-14", "2026-09-16", "2026-09-14", "2026-09-14")]   // không ngày cuối kỳ nào
    [InlineData("2026-09-13", "2026-09-14", "2026-09-06", "2026-09-07")]   // kỳ tuần: ảnh tồn thêm một ngày liền trước
    [InlineData("2026-09-30", "2026-09-30", "2026-06-30", "2026-07-01")]   // cuối quý: lùi tới đầu quý
    public void PhamVi_lui_toi_dau_ky_vong_quay_ket_thuc_trong_khoang(
        string tu, string den, string tuAnhTon, string tuFact)
    {
        var pv = PhamViDauVan.Tinh(DateOnly.Parse(tu), DateOnly.Parse(den), coRep003: true);

        Assert.Equal((DateOnly.Parse(tuAnhTon), DateOnly.Parse(tuFact), true), (pv.TuAnhTon, pv.TuFact, pv.CoRep003));
    }

    [Fact]
    public void PhamVi_cong_tac_tat__khong_lui_du_ky_la_cuoi_quy()
    {
        var pv = PhamViDauVan.Tinh(T9(30), T9(30), coRep003: false);

        Assert.Equal((T9(30), T9(30), false), (pv.TuAnhTon, pv.TuFact, pv.CoRep003));
    }

    [Fact]
    public void NgaySoLai_khong_doi_gi__rong_ca_hai()
    {
        var pv = PhamViDauVan.Tinh(T9(13), T9(14), coRep003: true);
        var doc = new[] { O(BangDauVan.OGop, T9(13)), O(BangDauVan.AnhTon, T9(8)) };

        var (moi, chiVongQuay) = pv.NgaySoLai(doc, [.. doc]);

        Assert.Empty(moi);
        Assert.Empty(chiVongQuay);
    }

    [Fact]
    public void NgaySoLai_o_chi_co_mot_ben_cung_la_doi__tang_dan()
    {
        var pv = PhamViDauVan.Tinh(T9(14), T9(16), coRep003: true);

        var (moi, chiVongQuay) = pv.NgaySoLai(
            [O(BangDauVan.OKenh, T9(16))], [O(BangDauVan.OGop, T9(14))]);

        Assert.Equal([T9(14), T9(16)], moi);
        Assert.Empty(chiVongQuay);
    }

    /// <summary>Ảnh tồn hay fact của ngày trước kỳ chỉ làm đổi vòng quay; bảng khác thì không.</summary>
    [Theory]
    [InlineData(BangDauVan.AnhTon, 6, true)]       // ngày liền trước kỳ tuần 07..13
    [InlineData(BangDauVan.AnhTon, 5, false)]
    [InlineData(BangDauVan.FactBan, 7, true)]
    [InlineData(BangDauVan.FactBan, 6, false)]
    [InlineData(BangDauVan.OGop, 8, false)]
    [InlineData(BangDauVan.OKenh, 8, false)]
    [InlineData(BangDauVan.VongQuay, 8, false)]
    public void NgaySoLai_ngay_truoc_ky_chot__chi_keo_VongQuay_khi_bo_so_vong_quay_doc_no(
        BangDauVan bang, int ngay, bool keo)
    {
        var pv = PhamViDauVan.Tinh(T9(13), T9(14), coRep003: true);

        var (moi, chiVongQuay) = pv.NgaySoLai([], [O(bang, T9(ngay))]);

        Assert.Empty(moi);
        Assert.Equal(keo ? [T9(13)] : Array.Empty<DateOnly>(), chiVongQuay);
    }

    [Fact]
    public void NgaySoLai_ngay_trong_ky__so_moi_phep_chieu_va_VongQuay_o_ngay_cuoi_ky_chua_no()
    {
        var pv = PhamViDauVan.Tinh(T9(12), T9(14), coRep003: true);

        var (moi, chiVongQuay) = pv.NgaySoLai([], [O(BangDauVan.FactBan, T9(12))]);

        Assert.Equal([T9(12)], moi);
        Assert.Equal([T9(13)], chiVongQuay);

        // Chính ngày cuối kỳ đổi thì đã nằm trong danh sách mọi phép chiếu, không lặp.
        var (moi13, chi13) = pv.NgaySoLai([], [O(BangDauVan.FactBan, T9(13))]);
        Assert.Equal([T9(13)], moi13);
        Assert.Empty(chi13);
    }

    [Fact]
    public void NgaySoLai_cong_tac_tat__khong_co_phan_VongQuay()
    {
        var pv = PhamViDauVan.Tinh(T9(13), T9(14), coRep003: false);

        var (moi, chiVongQuay) = pv.NgaySoLai([], [O(BangDauVan.FactBan, T9(14))]);

        Assert.Equal([T9(14)], moi);
        Assert.Empty(chiVongQuay);
    }

    // ═════════════════════════ SoDoiChieu.Gon ═════════════════════════

    private static LechSo Lech(RepMismatchKind loai, string khoa)
        => new(RepProjection.TonKhoNgay, loai, khoa, 1m, 2m);

    private static DongMo Mo(RepMismatchKind loai, string khoa)
        => new(Guid.NewGuid(), RepProjection.TonKhoNgay, T9(14), loai, khoa);

    [Fact]
    public void Gon_khong_so_duoc__khong_dong_khong_moi()
    {
        var gon = SoDoiChieu.Gon(KetQuaSoNgay.KhongSoDuoc, [Mo(RepMismatchKind.SoLuong, "a")], tran: 2);

        Assert.Equal(0, gon.SoLech);
        Assert.Empty(gon.IdDuocDong);
        Assert.Empty(gon.Moi);
    }

    [Fact]
    public void Gon_SoLech_dem_truoc_khi_loc_va_cat__tran_tinh_rieng_tung_loai()
    {
        var ketQua = KetQuaSoNgay.DaSo(
            [
                Lech(RepMismatchKind.SoLuong, "a"), Lech(RepMismatchKind.SoLuong, "b"), Lech(RepMismatchKind.SoLuong, "c"),
                Lech(RepMismatchKind.SoLuong, "d"), Lech(RepMismatchKind.GiaTri, "a")
            ],
            RepMismatchKind.SoLuong, RepMismatchKind.GiaTri);

        var gon = SoDoiChieu.Gon(ketQua, [Mo(RepMismatchKind.SoLuong, "a")], tran: 2);

        Assert.Equal(5, gon.SoLech);
        Assert.Equal(
            [(RepMismatchKind.SoLuong, 3, "b,c"), (RepMismatchKind.GiaTri, 1, "a")],
            gon.Moi.Select(x => (x.Kind, x.TongThat, string.Join(',', x.Dong.Select(d => d.FactKey)))));
        Assert.Empty(gon.IdDuocDong);
    }

    /// <summary>Dòng mở còn lệch nhưng nằm sau trần thì vẫn không được đóng.</summary>
    [Fact]
    public void Gon_dong_mo_con_lech_vuot_tran__khong_bi_dong()
    {
        var ketQua = KetQuaSoNgay.DaSo(
            [Lech(RepMismatchKind.SoLuong, "a"), Lech(RepMismatchKind.SoLuong, "b"), Lech(RepMismatchKind.SoLuong, "c")],
            RepMismatchKind.SoLuong);
        var khop = Mo(RepMismatchKind.SoLuong, "z");

        var gon = SoDoiChieu.Gon(ketQua, [Mo(RepMismatchKind.SoLuong, "c"), khop], tran: 1);

        Assert.Equal([khop.Id], gon.IdDuocDong);
    }

    [Fact]
    public void Gon_loai_khong_kiem__khong_dong__khoa_lap_chi_mot_dong_moi()
    {
        var ketQua = KetQuaSoNgay.DaSo(
            [Lech(RepMismatchKind.SoLuong, "a"), Lech(RepMismatchKind.SoLuong, "a")], RepMismatchKind.SoLuong);

        var gon = SoDoiChieu.Gon(ketQua, [Mo(RepMismatchKind.SuKienTre, "k")], tran: 5);

        Assert.Empty(gon.IdDuocDong);
        Assert.Equal((2, 1), (gon.SoLech, Assert.Single(gon.Moi).TongThat));
    }
}
