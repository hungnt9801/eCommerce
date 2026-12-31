using eCommerce.Sales.Reporting;

namespace eCommerce.Reporting;

internal static class DocSuKienDon
{
    /// <summary>Đọc hết các trang sự kiện đếm đơn của nửa khoảng (con trỏ = phần tử cuối trang trước).</summary>
    public static async Task<List<OrderCountEventDto>> DocHetSuKienAsync(
        this IOrderReportReader don, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
    {
        var suKien = new List<OrderCountEventDto>();
        OrderCountEventDto? cuoi = null;

        while (true)
        {
            var trang = await don.GetCountEventsAsync(
                new GetOrderCountEventsInput
                {
                    FromUtc = fromUtc,
                    ToUtc = toUtc,
                    AfterRecordedAtUtc = cuoi?.RecordedAtUtc,
                    AfterOrderId = cuoi?.OrderId,
                    AfterKind = cuoi?.Kind
                },
                ct);

            suKien.AddRange(trang.Items);

            if (!trang.HasMore)
            {
                return suKien;
            }

            cuoi = trang.Items[^1];
        }
    }
}
