using eCommerce.Kernel.Money;

namespace eCommerce.Reporting;

public enum DonViXuHuong
{
    Ngay = 0,
    Tuan = 1,
    Thang = 2
}

/// <summary>
/// Số gộp từ nhiều ô kênh. <see cref="CostMissing"/> ⇒ hai cột lãi gộp trống. Phí sàn là Σ số đã biết, không ô nào có số ⇒ trống.
/// </summary>
public sealed record SoGopKenh(
    int GrossOrders,
    int CancelledOrders,
    int ReturnedOrders,
    decimal UnitsSold,
    int RevenueOrderCount,
    decimal GrossRevenueAmount,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal ShippingCollectedAmount,
    decimal? ChannelFeeEstimatedAmount,
    decimal? ChannelFeeActualAmount,
    decimal NetRevenueAmount,
    decimal RefundAmount,
    decimal? AovAmount,
    decimal? GrossMargin1Amount,
    decimal? GrossMargin2Amount,
    int ShippingFeeMissingCount,
    int ChannelFeeMissingCount,
    bool CostMissing,
    int CostMissingCellCount,
    bool SettlementPending,
    bool CodUnreconciled,
    bool HasUnclassifiedTaxSku);

/// <summary>Số gộp của một kênh (mọi shop) trong khoảng.</summary>
public sealed record NhomKenh(string ChannelCode, SoGopKenh So);

/// <summary>Một điểm xu hướng; hai đầu đã cắt theo khoảng đọc.</summary>
public sealed record DiemKenh(DateOnly Tu, DateOnly Den, SoGopKenh So);

/// <summary>
/// **GỘP Ô HIỆU SUẤT KÊNH** (`REP-003` §6.1 "luật gộp `NULL`"): hàm thuần cho tổng kỳ, so sánh kênh, xu hướng. Một ô thiếu giá vốn
/// thì tổng lãi gộp trống; không để `SUM` bỏ qua ô trống. Chỉ cộng ô đang có: ngày không có ô không sinh ra số `0`.
/// </summary>
public static class GopOKenh
{
    /// <summary>Không có ô nào ⇒ `null`, không phải một dòng toàn `0`.</summary>
    public static SoGopKenh? Gop(IReadOnlyCollection<RptChannelDailyPerformance> o)
    {
        ArgumentNullException.ThrowIfNull(o);

        return o.Count == 0 ? null : GopCoDong(o);
    }

    /// <summary>
    /// Gộp theo mã kênh. Xếp theo doanh thu ròng giảm dần; <paramref name="theoLaiGop2"/> thì theo lãi gộp 2 giảm dần, kênh
    /// thiếu giá vốn đứng cuối.
    /// </summary>
    public static IReadOnlyList<NhomKenh> TheoKenh(IEnumerable<RptChannelDailyPerformance> o, bool theoLaiGop2)
    {
        ArgumentNullException.ThrowIfNull(o);

        var nhom = o.GroupBy(x => x.ChannelCode, StringComparer.Ordinal)
            .Select(g => new NhomKenh(g.Key, GopCoDong(g.ToList())));

        var xep = theoLaiGop2
            ? nhom.OrderBy(x => x.So.GrossMargin2Amount is null)
                .ThenByDescending(x => x.So.GrossMargin2Amount)
                .ThenByDescending(x => x.So.NetRevenueAmount)
            : nhom.OrderByDescending(x => x.So.NetRevenueAmount);

        return xep.ThenBy(x => x.ChannelCode, StringComparer.Ordinal).ToList();
    }

    /// <summary>Điểm ngày, tuần (thứ Hai tới Chủ nhật) hoặc tháng, tăng dần; kỳ không có ô thì không có điểm.</summary>
    public static IReadOnlyList<DiemKenh> TheoKy(
        IEnumerable<RptChannelDailyPerformance> o, DonViXuHuong donVi, DateOnly tu, DateOnly den)
    {
        ArgumentNullException.ThrowIfNull(o);

        return o.GroupBy(x => KyCua(donVi, x.BusinessDate))
            .OrderBy(g => g.Key.Tu)
            .Select(g => new DiemKenh(
                g.Key.Tu < tu ? tu : g.Key.Tu, g.Key.Den > den ? den : g.Key.Den, GopCoDong(g.ToList())))
            .ToList();
    }

    /// <summary>
    /// `ReadModelBeforeChannelReport` (`D-761`): khoảng đọc có ngày D thuộc kỳ đã chốt K, cả tenant không có ô kênh ở D, và cả
    /// kỳ K không có ô kênh nào (kỳ chốt trước khi có báo cáo) hoặc D có doanh thu đơn hàng. Ngày nghỉ bán không bật cờ.
    /// </summary>
    /// <param name="ngayCoO">Ngày có ô kênh trên TRỌN các kỳ chốt giao khoảng đọc, không theo bộ lọc.</param>
    /// <param name="ngayCoDonHang">Ngày trong khoảng đọc có ô `RptAggDailySales` nguồn `DonHang`.</param>
    public static bool CoNgayChotThieuO(
        KhoangNgay khoang,
        IReadOnlyList<KyDaChot> kyChot,
        IReadOnlyCollection<DateOnly> ngayCoO,
        IReadOnlyCollection<DateOnly> ngayCoDonHang)
    {
        ArgumentNullException.ThrowIfNull(khoang);
        ArgumentNullException.ThrowIfNull(ngayCoO);
        ArgumentNullException.ThrowIfNull(ngayCoDonHang);

        return khoang.CacNgay().Any(x => LuatKyChot.TimKy(kyChot, x) is { } ky
            && !ngayCoO.Contains(x)
            && (ngayCoDonHang.Contains(x) || !ngayCoO.Any(o => o >= ky.Tu && o <= ky.Den)));
    }

    private static (DateOnly Tu, DateOnly Den) KyCua(DonViXuHuong donVi, DateOnly ngay)
    {
        if (donVi == DonViXuHuong.Ngay)
        {
            return (ngay, ngay);
        }

        var ky = KyVongQuay.ChuaNgay(
            donVi switch
            {
                DonViXuHuong.Tuan => LoaiKyVongQuay.Tuan,
                DonViXuHuong.Thang => LoaiKyVongQuay.Thang,
                _ => throw new ArgumentOutOfRangeException(nameof(donVi), donVi, "Đơn vị xu hướng không khai.")
            },
            ngay);

        return (ky.Tu, ky.Den);
    }

    private static SoGopKenh GopCoDong(IReadOnlyCollection<RptChannelDailyPerformance> o)
    {
        var thieuGiaVon = o.Count(x => x.CostMissing);
        var rong = o.Sum(x => x.NetRevenueAmount);
        var soDon = o.Sum(x => x.RevenueOrderCount);

        return new SoGopKenh(
            o.Sum(x => x.GrossOrders),
            o.Sum(x => x.CancelledOrders),
            o.Sum(x => x.ReturnedOrders),
            o.Sum(x => x.UnitsSold),
            soDon,
            o.Sum(x => x.GrossRevenueAmount),
            o.Sum(x => x.DiscountAmount),
            o.Sum(x => x.TaxAmount),
            o.Sum(x => x.ShippingCollectedAmount),
            TongDaBiet(o.Select(x => x.ChannelFeeEstimatedAmount)),
            TongDaBiet(o.Select(x => x.ChannelFeeActualAmount)),
            rong,
            o.Sum(x => x.RefundAmount),
            // Tính lại từ hai tổng, không bình quân các AOV ngày.
            TinhOKenh.Aov(Money.Vnd(rong), soDon),
            // Đếm ô thiếu TRƯỚC: `Sum` bỏ qua ô trống nên tự nó sẽ ra số thiếu mà không có cờ.
            thieuGiaVon > 0 ? null : o.Sum(x => x.GrossMargin1Amount),
            thieuGiaVon > 0 ? null : o.Sum(x => x.GrossMargin2Amount),
            o.Sum(x => x.ShippingFeeMissingCount),
            o.Sum(x => x.ChannelFeeMissingCount),
            thieuGiaVon > 0,
            thieuGiaVon,
            o.Any(x => x.SettlementPending),
            o.Any(x => x.CodUnreconciled),
            o.Any(x => x.UnclassifiedTaxSkuCount > 0));
    }

    /// <summary>Σ số đã biết; không số nào ⇒ trống. Cùng luật với phí sàn của một ô.</summary>
    private static decimal? TongDaBiet(IEnumerable<decimal?> so)
    {
        var daBiet = so.OfType<decimal>().ToList();

        return daBiet.Count == 0 ? null : daBiet.Sum();
    }
}
