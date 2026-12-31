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

    /// <summary>Kỳ loại <paramref name="loai"/> chứa <paramref name="ngay"/>, kể cả kỳ chưa kết thúc.</summary>
    public static KyVongQuay ChuaNgay(LoaiKyVongQuay loai, DateOnly ngay)
    {
        var thang = new DateOnly(ngay.Year, ngay.Month, 1);
        var (tu, den) = loai switch
        {
            // Thứ Hai là đầu tuần; `DayOfWeek.Sunday` = 0 nên lùi 6 ngày.
            LoaiKyVongQuay.Tuan => (ngay.AddDays(-(((int)ngay.DayOfWeek + 6) % 7)), ngay.AddDays((7 - (int)ngay.DayOfWeek) % 7)),
            LoaiKyVongQuay.Thang => (thang, thang.AddMonths(1).AddDays(-1)),
            LoaiKyVongQuay.Quy => (thang.AddMonths(-((ngay.Month - 1) % 3)), thang.AddMonths(3 - (ngay.Month - 1) % 3).AddDays(-1)),
            _ => throw new ArgumentOutOfRangeException(nameof(loai), loai, "Loại kỳ không khai.")
        };

        return new KyVongQuay(loai, tu, den);
    }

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
