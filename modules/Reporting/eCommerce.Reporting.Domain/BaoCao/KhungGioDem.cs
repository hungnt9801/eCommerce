namespace eCommerce.Reporting;

/// <summary>
/// Khung giờ đêm `[01:00, 05:00)` giờ Việt Nam của việc nặng `REP-003`. Khung chỉ chặn lúc BẮT ĐẦU; lượt đã bắt đầu thì chạy
/// hết (`D-740`).
/// </summary>
public static class KhungGioDem
{
    public const int GioMo = 1;

    public const int GioDong = 5;

    /// <summary>04:30 giờ Việt Nam của <paramref name="ngay"/>: từ giờ này L3 so dù làn chưa xong (`REP-003-arch` §5.6).</summary>
    public static DateTime MocKhongChoLanUtc(DateOnly ngay, int gioLech)
        => NgayKinhDoanh.BatDauUtc(ngay, gioLech).AddHours(4).AddMinutes(30);

    /// <summary>05:00 giờ Việt Nam của <paramref name="ngay"/>, đổi ra UTC.</summary>
    public static DateTime HanUtc(DateOnly ngay, int gioLech) => NgayKinhDoanh.BatDauUtc(ngay, gioLech).AddHours(GioDong);

    public static bool TrongKhung(DateTime utc, int gioLech)
    {
        var ngay = NgayKinhDoanh.TuUtc(utc, gioLech);

        return utc >= NgayKinhDoanh.BatDauUtc(ngay, gioLech).AddHours(GioMo) && utc < HanUtc(ngay, gioLech);
    }
}
