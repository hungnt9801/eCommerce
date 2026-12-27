using eCommerce.Reporting;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-002-arch` §4.4 (`D-578`, `D-696`) — phần thuần của luật đóng dòng lệch: <see cref="SoDoiChieu.ChonDongDong"/> đủ ba trạng
/// thái và <see cref="RepConsistencyCheck.DongDoDoiChieuKhop"/>. Đường DB thật: TC-96 ở `ReportingCongKyChotHostTests`.
/// </summary>
public class SoDoiChieuDongDongTests
{
    private const string Khoa = "ban-hang:2026-09-15";

    private static readonly DateOnly Ngay = new(2026, 9, 15);
    private static readonly DateTime Luc = new(2026, 9, 16, 1, 0, 0, DateTimeKind.Utc);

    private static RepConsistencyCheck Dong(RepMismatchKind kind, string khoa = Khoa)
        => RepConsistencyCheck.GhiNhan(Guid.NewGuid(), Ngay, RepProjection.BanHang, kind, khoa, 2m, 1m, Luc);

    private static LechSo Lech(RepMismatchKind kind, string khoa = Khoa) => new(RepProjection.BanHang, kind, khoa, 2m, 1m);

    private static KetQuaSoNgay DaSoBanHang(params LechSo[] lech)
        => KetQuaSoNgay.DaSo(lech, RepMismatchKind.SoDong, RepMismatchKind.SoChungTu, RepMismatchKind.DoanhThu);

    [Fact]
    public void Khong_so_duoc__khong_dong_dong_nao_du_loai_lech_co_trong_tap()
    {
        var dangMo = new[] { Dong(RepMismatchKind.AnhTonKho), Dong(RepMismatchKind.SoDong) };

        Assert.Empty(SoDoiChieu.ChonDongDong(KetQuaSoNgay.KhongSoDuoc, dangMo));

        // Chính trạng thái chặn, không phải tập loại rỗng.
        var tapDay = KetQuaSoNgay.KhongSoDuoc with
        {
            LoaiDaKiem = new HashSet<RepMismatchKind> { RepMismatchKind.AnhTonKho, RepMismatchKind.SoDong }
        };
        Assert.Empty(SoDoiChieu.ChonDongDong(tapDay, dangMo));
    }

    [Fact]
    public void Khop__dong_het_dong_thuoc_loai_da_kiem__loai_ngoai_tap_giu_mo()
    {
        var soDong = Dong(RepMismatchKind.SoDong);
        var doanhThu = Dong(RepMismatchKind.DoanhThu);
        var ketQua = DaSoBanHang();

        Assert.Equal(TrangThaiSo.Khop, ketQua.TrangThai);
        Assert.Equal(
            [soDong, doanhThu],
            SoDoiChieu.ChonDongDong(ketQua, [soDong, Dong(RepMismatchKind.SuKienTre), doanhThu, Dong(RepMismatchKind.AnhTonKho)]));
        Assert.Empty(SoDoiChieu.ChonDongDong(ketQua, []));
    }

    [Fact]
    public void Lech__chi_giu_mo_dong_trung_ca_loai_lan_khoa()
    {
        var conLech = Dong(RepMismatchKind.DoanhThu);
        var hetLech = Dong(RepMismatchKind.SoDong);
        var khacKhoa = Dong(RepMismatchKind.DoanhThu, "ban-hang:khoa-cu");
        var ketQua = DaSoBanHang(Lech(RepMismatchKind.DoanhThu));

        Assert.Equal(TrangThaiSo.Lech, ketQua.TrangThai);
        Assert.Equal([hetLech, khacKhoa], SoDoiChieu.ChonDongDong(ketQua, [conLech, hetLech, khacKhoa]));
    }

    [Fact]
    public void Dong_da_dong_tu_truoc__khong_chon_lai()
    {
        var daDong = Dong(RepMismatchKind.SoDong);
        daDong.DanhDauDaXuLy(Guid.NewGuid(), Luc);

        Assert.Empty(SoDoiChieu.ChonDongDong(DaSoBanHang(), [daDong]));
    }

    [Fact]
    public void DongDoDoiChieuKhop__dat_gio_de_trong_nguoi__goi_lai_khong_doi()
    {
        var dong = Dong(RepMismatchKind.SoDong);

        dong.DongDoDoiChieuKhop(Luc);
        dong.DongDoDoiChieuKhop(Luc.AddHours(1));

        Assert.Equal((Luc, (Guid?)null), (dong.ResolvedAtUtc!.Value, dong.ResolvedBy));
    }

    [Fact]
    public void DongDoDoiChieuKhop__dong_da_co_nguoi_dong_tay__giu_nguyen_nguoi_va_gio()
    {
        var nguoi = Guid.NewGuid();
        var dong = Dong(RepMismatchKind.SoDong);

        dong.DanhDauDaXuLy(nguoi, Luc);
        dong.DongDoDoiChieuKhop(Luc.AddHours(1));

        Assert.Equal((Luc, (Guid?)nguoi), (dong.ResolvedAtUtc!.Value, dong.ResolvedBy));
    }
}
