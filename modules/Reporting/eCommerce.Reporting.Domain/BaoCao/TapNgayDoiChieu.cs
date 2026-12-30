namespace eCommerce.Reporting;

/// <summary>**TẬP NGÀY CỦA L3** (`REP-003-arch` §5.6, "Nhịp đêm"). Không bao giờ quá hôm qua.</summary>
public static class TapNgayDoiChieu
{
    /// <param name="homNay">Ngày kinh doanh lúc nhịp bắt đầu.</param>
    /// <param name="lookback">Số ngày gần nhất tới hôm qua luôn được so, kể cả ngày `DaChot`.</param>
    /// <param name="lanVuaGhi">Khoảng ngày các lượt của làn ghi trong 24 giờ; làn không ghi ngày `DaChot` nên bỏ các ngày đó.</param>
    /// <param name="ngayThem">Phần riêng của phép chiếu.</param>
    /// <returns>Ngày phân biệt, tăng dần.</returns>
    public static IReadOnlyList<DateOnly> Tinh(
        DateOnly homNay, int lookback, IEnumerable<(DateOnly Tu, DateOnly Den)> lanVuaGhi, IEnumerable<DateOnly> ngayThem,
        IReadOnlyList<KyDaChot> kyChot)
    {
        ArgumentNullException.ThrowIfNull(lanVuaGhi);
        ArgumentNullException.ThrowIfNull(ngayThem);
        ArgumentNullException.ThrowIfNull(kyChot);

        var tap = new SortedSet<DateOnly>(ngayThem.Where(x => x < homNay));

        for (var i = 1; i <= lookback; i++)
        {
            tap.Add(homNay.AddDays(-i));
        }

        foreach (var (tu, den) in lanVuaGhi)
        {
            for (var ngay = tu; ngay <= den && ngay < homNay; ngay = ngay.AddDays(1))
            {
                if (LuatKyChot.TimKy(kyChot, ngay) is null)
                {
                    tap.Add(ngay);
                }
            }
        }

        return tap.ToList();
    }

    /// <summary>
    /// Ngày làn tồn kho bỏ vì kỳ chốt mà bút toán mới ghi có chạm tới: ngày `DaChot` sớm nhất từ
    /// <paramref name="ngayButToanSomNhat"/>, cùng ngày cuối của mỗi kỳ chốt từ đó trở đi.
    /// </summary>
    public static IReadOnlyList<DateOnly> KyChotBiCham(
        DateOnly homNay, DateOnly? ngayButToanSomNhat, IReadOnlyList<KyDaChot> kyChot)
    {
        ArgumentNullException.ThrowIfNull(kyChot);

        if (ngayButToanSomNhat is not { } som)
        {
            return [];
        }

        var biCham = kyChot.Where(x => x.Den >= som).ToList();

        if (biCham.Count == 0)
        {
            return [];
        }

        var somNhat = biCham.Min(x => x.Tu > som ? x.Tu : som);

        return biCham.Select(x => x.Den).Append(somNhat).Where(x => x < homNay).Distinct().Order().ToList();
    }

    /// <summary>
    /// Cắt tập ngày tăng dần thành các đoạn liền nhau. Bộ so giữ số dư và giá vốn theo khoảng liền, nên mỗi đoạn dùng một bộ so.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<DateOnly>> ChiaDoanLien(IReadOnlyList<DateOnly> ngayTangDan)
    {
        ArgumentNullException.ThrowIfNull(ngayTangDan);

        var cacDoan = new List<IReadOnlyList<DateOnly>>();
        var doan = new List<DateOnly>();

        foreach (var ngay in ngayTangDan)
        {
            if (doan.Count > 0 && ngay != doan[^1].AddDays(1))
            {
                cacDoan.Add(doan);
                doan = [];
            }

            doan.Add(ngay);
        }

        if (doan.Count > 0)
        {
            cacDoan.Add(doan);
        }

        return cacDoan;
    }
}
