namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>MỘT hàm map entity → <see cref="ShipmentDto"/></b> cho MỌI đường trả (<c>GetAsync</c>, <c>GetListAsync</c>, <c>CreateShipmentAsync</c>, <c>CancelShipmentAsync</c>, phản hồi <c>Submitting</c> S14) —
/// <c>CanCancel = Shipment.CoTheHuy()</c> gán ĐÚNG Ở ĐÂY (<c>D-520</c>); cấm viết lại biểu thức ở nơi khác. KHÔNG lộ <c>LastProviderEventAtUtc</c>/<c>PendingConfirmStatus</c>, KHÔNG mang snapshot giao (PII).
/// </summary>
public static class ShipmentDtoMapper
{
    public static ShipmentDto ToDto(Shipment s)
    {
        ArgumentNullException.ThrowIfNull(s);
        return new ShipmentDto
        {
            Id = s.Id,
            OrderId = s.OrderId,
            OrderNumber = s.OrderNumber,
            ChannelCode = s.ChannelCode,
            ProviderCode = s.ProviderCode,
            Generation = s.Generation,
            ClientOrderCode = s.ClientOrderCode,
            ProviderTrackingCode = s.ProviderTrackingCode,
            Status = s.Status,
            StatusSource = s.StatusSource,
            ShippingFee = s.ShippingFee,
            ShippingFeeCurrency = s.ShippingFeeCurrency,
            EstimatedShippingFee = s.EstimatedShippingFee,
            CodAmount = s.CodAmount,
            CodCurrency = s.CodCurrency,
            SubmitAttemptCount = s.SubmitAttemptCount,
            TotalWeightGrams = s.TotalWeightGrams,
            SlaDueAtUtc = s.SlaDueAtUtc,
            FailureCode = s.FailureCode,
            FailureReason = s.FailureReason,
            CreatedAtUtc = s.CreatedAtUtc,
            CanCancel = s.CoTheHuy(),
        };
    }

    public static ShipmentCreateAttemptDto ToDto(ShipmentCreateAttempt a)
    {
        ArgumentNullException.ThrowIfNull(a);
        return new ShipmentCreateAttemptDto
        {
            Id = a.Id,
            ShipmentId = a.ShipmentId,
            AttemptNo = a.AttemptNo,
            ClientOrderCode = a.ClientOrderCode,
            Result = a.Result,
            ProviderTrackingCode = a.ProviderTrackingCode,
            FailureCode = a.FailureCode,
            FailureMessage = a.FailureMessage,
            DurationMs = a.DurationMs,
            CorrelationId = a.CorrelationId,
            OccurredAtUtc = a.OccurredAtUtc,
        };
    }
}
