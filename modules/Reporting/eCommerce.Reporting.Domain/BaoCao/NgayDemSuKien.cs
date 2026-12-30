namespace eCommerce.Reporting;

/// <param name="Ngay">Ngày của ô mà sự kiện được đếm vào.</param>
/// <param name="ThuocAnhChot">Sự kiện nằm trong ảnh đã chốt của kỳ chứa <paramref name="Ngay"/>: vẫn đếm khi tính ô và đối chiếu.</param>
public readonly record struct NgayDem(DateOnly Ngay, bool ThuocAnhChot);

/// <summary>
/// **NGÀY ĐẾM CỦA SỰ KIỆN ĐƠN VÀ TIỀN HOÀN** (`REP-003-arch` §5.5, `D-577` (3)(4)): một cài đặt cho tập ngày, tính ô và bộ so.
/// Sự kiện ghi nhận sau lúc chốt kỳ của ngày gốc thì dời sang ngày ghi nhận; mốc được so với giờ chốt của CHÍNH kỳ chứa ngày đích.
/// </summary>
public static class NgayDemSuKien
{
    /// <param name="ngayGoc">Ngày kinh doanh của mốc nghiệp vụ.</param>
    /// <param name="mocHeThongUtc">Lúc hệ thống ghi nhận sự kiện.</param>
    /// <param name="kyChot">Mọi kỳ `DaChot` của tenant.</param>
    public static NgayDem Tinh(DateOnly ngayGoc, DateTime mocHeThongUtc, IReadOnlyList<KyDaChot> kyChot, int gioLech)
    {
        if (LuatKyChot.TimKy(kyChot, ngayGoc) is not { } kyGoc)
        {
            return new NgayDem(ngayGoc, false);
        }

        if (mocHeThongUtc <= kyGoc.ChotLucUtc)
        {
            return new NgayDem(ngayGoc, true);
        }

        var ngayGhi = NgayKinhDoanh.TuUtc(mocHeThongUtc, gioLech);

        // `false` ở ngày thuộc kỳ đã chốt là CỐ Ý: bên ghi phải gặp cổng `0011`, không được lọc im lặng (`D-577` (5)).
        return new NgayDem(ngayGhi, LuatKyChot.TimKy(kyChot, ngayGhi) is { } kyGhi && mocHeThongUtc <= kyGhi.ChotLucUtc);
    }
}
