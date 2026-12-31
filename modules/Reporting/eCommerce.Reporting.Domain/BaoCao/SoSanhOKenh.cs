namespace eCommerce.Reporting;

/// <summary>
/// "Ngày giống hệt" của làn hiệu suất kênh (`REP-003-arch` §5.5) — hàm thuần: các ô vừa tính của một ngày có trùng các ô đang lưu ở
/// MỌI cột số và cờ không. Trùng ⇒ làn không ghi lại ngày đó.
/// </summary>
public static class SoSanhOKenh
{
    public static bool GiongHet(IReadOnlyCollection<RptChannelDailyPerformance> dangLuu, IReadOnlyList<SoOKenh> moi)
    {
        ArgumentNullException.ThrowIfNull(dangLuu);
        ArgumentNullException.ThrowIfNull(moi);

        // Phí sàn thực tế chưa có nguồn: bộ ghi luôn để trống, nên ô đang mang số là ô khác.
        if (dangLuu.Count != moi.Count || dangLuu.Any(x => x.ChannelFeeActualAmount is not null))
        {
            return false;
        }

        // (ngày, kênh, shop) là duy nhất ở cả hai vế, nên cùng số dòng và chứa đủ là trùng.
        var cu = dangLuu.Select(x => TronTheoCot(Doc(x))).ToHashSet();

        return moi.All(x => cu.Contains(TronTheoCot(x)));
    }

    internal static SoOKenh Doc(RptChannelDailyPerformance x) => new(
        x.ChannelCode, x.ChannelShopId, x.GrossOrders, x.CancelledOrders, x.ReturnedOrders, x.UnitsSold, x.RevenueOrderCount,
        x.GrossRevenueAmount, x.DiscountAmount, x.TaxAmount, x.ShippingCollectedAmount, x.ChannelFeeEstimatedAmount,
        x.NetRevenueAmount, x.RefundAmount, x.AovAmount, x.GrossMargin1Amount, x.GrossMargin2Amount, x.ShippingFeeMissingCount,
        x.ChannelFeeMissingCount, x.CostMissing, x.SettlementPending, x.CodUnreconciled, x.UnclassifiedTaxSkuCount);

    /// <summary>Về thang của cột `numeric(18,4)`, số lượng `numeric(18,3)`; PostgreSQL làm tròn nửa ra xa số 0.</summary>
    internal static SoOKenh TronTheoCot(SoOKenh x) => x with
    {
        UnitsSold = Math.Round(x.UnitsSold, 3, MidpointRounding.AwayFromZero),
        GrossRevenueAmount = Tien(x.GrossRevenueAmount),
        DiscountAmount = Tien(x.DiscountAmount),
        TaxAmount = Tien(x.TaxAmount),
        ShippingCollectedAmount = Tien(x.ShippingCollectedAmount),
        ChannelFeeEstimatedAmount = Tien(x.ChannelFeeEstimatedAmount),
        NetRevenueAmount = Tien(x.NetRevenueAmount),
        RefundAmount = Tien(x.RefundAmount),
        AovAmount = Tien(x.AovAmount),
        GrossMargin1Amount = Tien(x.GrossMargin1Amount),
        GrossMargin2Amount = Tien(x.GrossMargin2Amount)
    };

    private static decimal Tien(decimal so) => Math.Round(so, 4, MidpointRounding.AwayFromZero);

    private static decimal? Tien(decimal? so) => so is { } x ? Tien(x) : null;
}
