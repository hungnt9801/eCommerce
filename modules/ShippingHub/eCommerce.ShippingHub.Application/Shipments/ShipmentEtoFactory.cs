using eCommerce.ShippingHub.Events;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// Dựng ETO <b>từ entity ĐÃ cập nhật</b> trong UoW Pha 3/huỷ (<c>SHP-001-arch</c> §3.5). Mọi trường đã được <see cref="ShipmentFailureMapper"/> + máy trạng thái <see cref="Shipment"/> bảo đảm
/// ⇒ KHÔNG có nhánh NÉM nghiệp vụ; chỉ còn <see cref="InvalidOperationException"/> cho lỗi lập trình không thể chạm (entity chưa ở trạng thái tương ứng).
/// <c>AggregateVersion</c> = <c>"{SubmitAttemptCount}:{(int)Status}"</c> (cả hai là cột <c>ShpShipments</c>).
/// </summary>
public static class ShipmentEtoFactory
{
    /// <summary>Định danh để TRUY VẾT, KHÔNG đơn điệu — consumer không so thứ tự (D-522 (2)).</summary>
    public static string AggregateVersion(Shipment s) => $"{s.SubmitAttemptCount}:{(int)s.Status}";

    public static ShipmentCreatedEto Created(Shipment s, string? correlationId)
    {
        ArgumentNullException.ThrowIfNull(s);
        if (s.Status != ShipmentStatus.Created || s.ProviderTrackingCode is null || s.ShippingFee is null || s.ShippingFeeCurrency is null)
            throw new InvalidOperationException("ShipmentCreatedEto chỉ dựng được từ Shipment đã Created đủ mã + phí (lỗi lập trình).");

        return new ShipmentCreatedEto
        {
            TenantId = s.TenantId,
            ShipmentId = s.Id,
            OrderId = s.OrderId,
            OrderNumber = s.OrderNumber,
            ChannelCode = s.ChannelCode,
            ProviderCode = s.ProviderCode,
            ClientOrderCode = s.ClientOrderCode,
            ProviderTrackingCode = s.ProviderTrackingCode,
            ShippingFee = s.ShippingFee.Value,
            ShippingFeeCurrency = s.ShippingFeeCurrency,
            CodAmount = s.CodAmount,
            CodCurrency = s.CodCurrency,
            TotalWeightGrams = s.TotalWeightGrams,
            SlaDueAtUtc = s.SlaDueAtUtc,
            AggregateVersion = AggregateVersion(s),
            CorrelationId = correlationId,
        };
    }

    public static ShipmentCreationFailedEto Failed(Shipment s, ShipmentCreateOutcome outcome, string? correlationId)
    {
        ArgumentNullException.ThrowIfNull(s);
        ArgumentNullException.ThrowIfNull(outcome);
        if (s.Status != ShipmentStatus.SubmitFailed || outcome.LaThanhCong || string.IsNullOrWhiteSpace(outcome.FailureCode))
            throw new InvalidOperationException("ShipmentCreationFailedEto chỉ dựng được từ Shipment SubmitFailed + outcome thất bại có mã (lỗi lập trình).");

        return new ShipmentCreationFailedEto
        {
            TenantId = s.TenantId,
            ShipmentId = s.Id,
            OrderId = s.OrderId,
            OrderNumber = s.OrderNumber,
            ChannelCode = s.ChannelCode,
            ProviderCode = s.ProviderCode,
            ClientOrderCode = s.ClientOrderCode,
            CodAmount = s.CodAmount,
            CodCurrency = s.CodCurrency,
            TotalWeightGrams = s.TotalWeightGrams,
            FailureCode = outcome.FailureCode,
            FailureKind = outcome.EtoKind,
            AttemptCount = s.SubmitAttemptCount,
            AggregateVersion = AggregateVersion(s),
            CorrelationId = correlationId,
        };
    }

    /// <summary>
    /// <c>CancelledAtUtc</c> = <c>cancelAttempt.OccurredAtUtc</c> (cùng giá trị ghi DB — D-522 (3)); 0 <c>Reason</c>. <paramref name="cancelAttempt"/> phải là dòng huỷ của chính <paramref name="s"/> (lỗi lập trình nếu không).
    /// </summary>
    public static ShipmentCancelledEto Cancelled(Shipment s, ShipmentCreateAttempt cancelAttempt, string? correlationId)
    {
        ArgumentNullException.ThrowIfNull(s);
        ArgumentNullException.ThrowIfNull(cancelAttempt);
        if (s.Status != ShipmentStatus.Cancelled
            || cancelAttempt.Result != ShipmentAttemptResult.Cancelled
            || cancelAttempt.ShipmentId != s.Id)
            throw new InvalidOperationException("ShipmentCancelledEto chỉ dựng được từ Shipment đã Cancelled + dòng attempt huỷ của chính nó (lỗi lập trình).");

        return new ShipmentCancelledEto
        {
            TenantId = s.TenantId,
            ShipmentId = s.Id,
            OrderId = s.OrderId,
            ProviderCode = s.ProviderCode,
            CancelledAtUtc = cancelAttempt.OccurredAtUtc,
            AggregateVersion = AggregateVersion(s),
            CorrelationId = correlationId,
        };
    }
}
