namespace eCommerce.Reporting;

public enum LoaiKyVongQuay
{
    Tuan = 0,
    Thang = 1,
    Quy = 2
}

/// <summary>
/// **KỲ VÒNG QUAY** (`rep-003` §5.2, `D-723`): tuần thứ Hai tới Chủ nhật, tháng và quý dương lịch. Nhiều nhất ba kỳ cùng ngày
/// cuối, khác nhau ở <see cref="Tu"/>.
/// </summary>
public sealed record KyVongQuay(LoaiKyVongQuay Loai, DateOnly Tu, DateOnly Den)
{
    public int SoNgay => Den.DayNumber - Tu.DayNumber + 1;

    /// <summary>Tiền tố `FactKey` của đối chiếu (`REP-003-arch` §5.6): thiếu nó thì lệch của quý bị coi là trùng dòng của tháng.</summary>
    public string TienTo => Loai switch
    {
        LoaiKyVongQuay.Tuan => "T",
        LoaiKyVongQuay.Thang => "H",
        LoaiKyVongQuay.Quy => "Q",
        _ => throw new ArgumentOutOfRangeException(nameof(Loai), Loai, "Loại kỳ không khai.")
    };

    /// <summary>Các kỳ có ngày cuối đúng bằng <paramref name="ngay"/>. Ngày không phải cuối kỳ nào ⇒ rỗng.</summary>
    public static IReadOnlyList<KyVongQuay> KetThucTai(DateOnly ngay)
    {
        var ky = new List<KyVongQuay>(3);

        if (ngay.DayOfWeek == DayOfWeek.Sunday)
        {
            ky.Add(new KyVongQuay(LoaiKyVongQuay.Tuan, ngay.AddDays(-6), ngay));
        }

        if (ngay.Day == DateTime.DaysInMonth(ngay.Year, ngay.Month))
        {
            ky.Add(new KyVongQuay(LoaiKyVongQuay.Thang, new DateOnly(ngay.Year, ngay.Month, 1), ngay));

            if (ngay.Month % 3 == 0)
            {
                ky.Add(new KyVongQuay(LoaiKyVongQuay.Quy, new DateOnly(ngay.Year, ngay.Month - 2, 1), ngay));
            }
        }

        return ky;
    }
}
