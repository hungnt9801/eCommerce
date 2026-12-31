namespace eCommerce.Reporting;

/// <summary>
/// **TẬP Ô CỦA LÀN VÒNG QUAY** (`REP-003-arch` §5.4): mỗi ô là một ngày cuối kỳ. Chỉ kỳ đã kết thúc (`D-723` (4)); ô có ngày
/// cuối thuộc kỳ `DaChot` thì bỏ (`D-723` (1)).
/// </summary>
public static class TapNgayVongQuay
{
    /// <param name="homNay">Ngày kinh doanh hiện tại; kỳ kết thúc từ hôm nay trở đi không vào tập.</param>
    /// <param name="ketThucThieuDong">Ngày cuối của các kỳ kết thúc trong cửa sổ đọc lại mà chưa có dòng.</param>
    /// <param name="ngayTonVuaGhi">Ngày ảnh tồn vừa ghi: chạm kỳ khi nằm trong `[Tu − 1, Den]`.</param>
    /// <param name="ngayGiaVonDoi">Ngày có ô doanh thu vừa tổng hợp (giá vốn bán đổi): chạm kỳ khi nằm trong `[Tu, Den]`.</param>
    /// <returns>Ngày cuối kỳ phân biệt, tăng dần, và số ô bị bỏ vì kỳ chốt.</returns>
    public static TapNgay Tinh(
        DateOnly homNay,
        IEnumerable<DateOnly> ketThucThieuDong,
        IReadOnlyCollection<DateOnly> ngayTonVuaGhi,
        IReadOnlyCollection<DateOnly> ngayGiaVonDoi,
        IReadOnlyList<KyDaChot> kyChot)
    {
        ArgumentNullException.ThrowIfNull(ketThucThieuDong);
        ArgumentNullException.ThrowIfNull(ngayTonVuaGhi);
        ArgumentNullException.ThrowIfNull(ngayGiaVonDoi);
        ArgumentNullException.ThrowIfNull(kyChot);

        var tap = new SortedSet<DateOnly>(ketThucThieuDong.Where(x => x < homNay));
        var doi = ngayTonVuaGhi.Concat(ngayGiaVonDoi).ToList();

        if (doi.Count > 0)
        {
            // Kỳ chạm một ngày đổi phải kết thúc từ ngày đó trở đi.
            for (var ngay = doi.Min(); ngay < homNay; ngay = ngay.AddDays(1))
            {
                if (KyVongQuay.KetThucTai(ngay).Any(ky =>
                        ngayTonVuaGhi.Any(x => x >= ky.Tu.AddDays(-1) && x <= ky.Den)
                        || ngayGiaVonDoi.Any(x => x >= ky.Tu && x <= ky.Den)))
                {
                    tap.Add(ngay);
                }
            }
        }

        var cacNgay = tap.Where(x => LuatKyChot.TimKy(kyChot, x) is null).ToList();

        return new TapNgay(cacNgay, tap.Count - cacNgay.Count);
    }
}
