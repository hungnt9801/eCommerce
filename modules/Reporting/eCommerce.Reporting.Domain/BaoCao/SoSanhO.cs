namespace eCommerce.Reporting;

/// <summary>
/// "Ô giống hệt" (`REP-002-arch` §5.4) — hàm thuần: bản vừa tính của một ô `(BusinessDate, Nguon)` có trùng bản đang lưu không. Trùng ⇒
/// lượt không xoá–chèn ô đó, nhờ vậy đọc lại 3 ngày mỗi nhịp không ghi lại dữ liệu và không thêm `RepRunLog`.
/// </summary>
public static class SoSanhO
{
    public static bool GiongHet(
        IReadOnlyCollection<RptFactSalesLine> dongDangLuu,
        RptAggDailySales? gopDangLuu,
        IReadOnlyCollection<RptFactSalesLine> dongMoi,
        RptAggDailySales? gopMoi)
    {
        ArgumentNullException.ThrowIfNull(dongDangLuu);
        ArgumentNullException.ThrowIfNull(dongMoi);

        if (dongDangLuu.Count != dongMoi.Count || !Equals(AnhGop.Tu(gopDangLuu), AnhGop.Tu(gopMoi)))
        {
            return false;
        }

        var dangLuu = dongDangLuu.ToDictionary(x => x.SourceLineId, AnhDong.Tu);

        return dongMoi.All(x => dangLuu.TryGetValue(x.SourceLineId, out var cu) && cu == AnhDong.Tu(x));
    }

    /// <summary>
    /// Đưa về thang của cột trước khi so: chứng từ nguồn giữ 4 chữ số thập phân, cột fact giữ 2. So số thô thì ô có đơn giá lẻ luôn
    /// "khác" bản đọc từ DB và bị ghi lại ở mọi nhịp. PostgreSQL cũng làm tròn nửa ra xa số 0.
    /// </summary>
    private static decimal Tron(decimal so, int thang) => Math.Round(so, thang, MidpointRounding.AwayFromZero);

    private static decimal? Tron(decimal? so, int thang) => so is { } x ? Tron(x, thang) : null;

    /// <summary>Mọi cột nghiệp vụ của một fact. `CostMissing` không có ở đây: CHECK buộc nó khớp `CostUnitAmount`.</summary>
    private sealed record AnhDong(
        Guid DocumentId,
        string DocumentNumber,
        Guid? WarehouseId,
        Guid? StaffId,
        Guid? CustomerId,
        string Sku,
        string? ProductName,
        decimal Quantity,
        decimal UnitPrice,
        decimal LineDiscount,
        decimal LineAmount,
        decimal? VatPercent,
        decimal VatAmount,
        decimal? CostUnitAmount,
        DateTime OccurredAtUtc)
    {
        public static AnhDong Tu(RptFactSalesLine x) => new(
            x.DocumentId, x.DocumentNumber, x.WarehouseId, x.StaffId, x.CustomerId, x.Sku, x.ProductName,
            Tron(x.Quantity, 3), Tron(x.UnitPrice, 2), Tron(x.LineDiscount, 2), Tron(x.LineAmount, 2),
            Tron(x.VatPercent, 2), Tron(x.VatAmount, 2), Tron(x.CostUnitAmount, 4), x.OccurredAtUtc);
    }

    /// <summary>
    /// Mọi cột của dòng gộp trừ mốc ghi `AggregatedAtUtc`. Năm cột phí `NULL` (ô tổng hợp trước khi có cột phí) tự nhiên khác bản mới:
    /// job luôn tính ra số.
    /// </summary>
    private sealed record AnhGop(
        int DocumentCount,
        int LineCount,
        decimal Quantity,
        decimal LineAmountTotal,
        decimal DocumentDiscountTotal,
        decimal Revenue,
        decimal VatTotal,
        decimal? ChannelFeeAmount,
        decimal? ShippingFeeActualAmount,
        int? SettlementPendingCount,
        int? ShippingFeeMissingCount,
        int? ChannelFeeMissingCount)
    {
        public static AnhGop? Tu(RptAggDailySales? x) => x is null
            ? null
            : new AnhGop(
                x.DocumentCount, x.LineCount, Tron(x.Quantity, 3), Tron(x.LineAmountTotal, 2), Tron(x.DocumentDiscountTotal, 2),
                Tron(x.Revenue, 2), Tron(x.VatTotal, 2), Tron(x.ChannelFeeAmount, 2), Tron(x.ShippingFeeActualAmount, 2),
                x.SettlementPendingCount, x.ShippingFeeMissingCount, x.ChannelFeeMissingCount);
    }
}
