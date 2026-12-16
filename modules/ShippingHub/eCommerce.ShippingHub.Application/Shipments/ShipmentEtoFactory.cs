using eCommerce.Kernel.Events;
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

    // ───────────────────────── SHP-002 (W21-2c2) — 4 hàm dựng, hàm THUẦN (0 I/O, 0 thời gian, 0 Guid) ─────────────────────────

    /// <summary>
    /// Bộ ETO cần phát cho MỘT lần áp sự kiện hãng (<c>SHP-002-arch</c> §3.3): rỗng nếu <see cref="ProviderEventDecision.StatusChanged"/> = <c>false</c>
    /// (<c>IgnoredStale</c>/<c>PendingConfirmation</c>/<c>Unchanged</c> — và <c>Rejected</c>: NÉM <c>0205</c> nên không có quyết định); ngược lại
    /// <see cref="ShipmentStatusChangedEto"/>, kèm <see cref="ShipmentDeliveredEto"/>/<see cref="ShipmentReturnedEto"/> CHỈ khi <c>Status</c> mới là <c>Delivered</c>/<c>Returned</c>
    /// VÀ <c>StatusSource = Reconciliation</c> (BR-004). Thứ tự: changed trước, delivered/returned sau. <paramref name="shipment"/> phải là bản ĐÃ cập nhật.
    /// </summary>
    /// <exception cref="InvalidOperationException">Quyết định <c>Applied</c> mà <c>shipment.Status ≠ decision.ToStatus</c> hoặc thiếu mã hãng (lỗi lập trình).</exception>
    public static IReadOnlyList<INotificationEvent> ForProviderEvent(Shipment shipment, ProviderEventDecision decision, ShipmentEvent providerEvent)
    {
        ArgumentNullException.ThrowIfNull(shipment);
        ArgumentNullException.ThrowIfNull(decision);
        ArgumentNullException.ThrowIfNull(providerEvent);

        if (!decision.StatusChanged)
            return [];

        var list = new List<INotificationEvent> { StatusChanged(shipment, decision, providerEvent) };
        if (shipment.StatusSource == ShipmentStatusSource.Reconciliation)
        {
            if (shipment.Status == ShipmentStatus.Delivered)
                list.Add(Delivered(shipment, decision, providerEvent));
            else if (shipment.Status == ShipmentStatus.Returned)
                list.Add(Returned(shipment, decision, providerEvent));
        }

        return list;
    }

    public static ShipmentStatusChangedEto StatusChanged(Shipment s, ProviderEventDecision decision, ShipmentEvent providerEvent)
    {
        CheckApplied(s, decision, providerEvent);
        return new ShipmentStatusChangedEto
        {
            TenantId = s.TenantId,
            ShipmentId = s.Id,
            OrderId = s.OrderId,
            ChannelCode = s.ChannelCode,
            ProviderCode = s.ProviderCode,
            TrackingCode = s.ProviderTrackingCode!,
            FromStatus = decision.FromStatus,
            ToStatus = s.Status,
            StatusSource = s.StatusSource,
            ConfirmedAtUtc = s.ConfirmedAtUtc,
            OccurredAtUtc = OccurredAt(providerEvent),
            CorrelationId = providerEvent.CorrelationId,
        };
    }

    /// <exception cref="InvalidOperationException">Không phải <c>Delivered</c> + <c>Reconciliation</c> + có <c>ConfirmedAtUtc</c> (BR-004, lỗi lập trình).</exception>
    public static ShipmentDeliveredEto Delivered(Shipment s, ProviderEventDecision decision, ShipmentEvent providerEvent)
    {
        CheckApplied(s, decision, providerEvent);
        var confirmed = RequireConfirmed(s, ShipmentStatus.Delivered);
        return new ShipmentDeliveredEto
        {
            TenantId = s.TenantId,
            ShipmentId = s.Id,
            OrderId = s.OrderId,
            ChannelCode = s.ChannelCode,
            ProviderCode = s.ProviderCode,
            TrackingCode = s.ProviderTrackingCode!,
            FromStatus = decision.FromStatus,
            ToStatus = s.Status,
            StatusSource = s.StatusSource,
            ConfirmedAtUtc = s.ConfirmedAtUtc,
            OccurredAtUtc = OccurredAt(providerEvent),
            CodAmount = s.CodAmount,
            CodCurrency = s.CodCurrency,
            DeliveredAtUtc = confirmed,
            CorrelationId = providerEvent.CorrelationId,
        };
    }

    /// <exception cref="InvalidOperationException">Không phải <c>Returned</c> + <c>Reconciliation</c> + có <c>ConfirmedAtUtc</c> (BR-004, lỗi lập trình).</exception>
    public static ShipmentReturnedEto Returned(Shipment s, ProviderEventDecision decision, ShipmentEvent providerEvent)
    {
        CheckApplied(s, decision, providerEvent);
        var confirmed = RequireConfirmed(s, ShipmentStatus.Returned);
        return new ShipmentReturnedEto
        {
            TenantId = s.TenantId,
            ShipmentId = s.Id,
            OrderId = s.OrderId,
            ChannelCode = s.ChannelCode,
            ProviderCode = s.ProviderCode,
            TrackingCode = s.ProviderTrackingCode!,
            FromStatus = decision.FromStatus,
            ToStatus = s.Status,
            StatusSource = s.StatusSource,
            ConfirmedAtUtc = s.ConfirmedAtUtc,
            OccurredAtUtc = OccurredAt(providerEvent),
            ReturnedAtUtc = confirmed,
            CorrelationId = providerEvent.CorrelationId,
        };
    }

    /// <summary>Dựng từ dòng lệch VỪA CHÈN (bên gọi chỉ gọi khi chèn dòng MỚI — BR-013: thấy lại lệch mở thì KHÔNG phát).</summary>
    public static ShipmentDiscrepancyFoundEto DiscrepancyFound(ShipmentDiscrepancy d)
    {
        ArgumentNullException.ThrowIfNull(d);
        return new ShipmentDiscrepancyFoundEto
        {
            TenantId = d.TenantId,
            ShipmentId = d.ShipmentId,
            Kind = d.Kind,
            ExpectedStatus = d.ExpectedStatus,
            ActualStatus = d.ActualStatus,
            ExpectedAmount = d.ExpectedAmount,
            ActualAmount = d.ActualAmount,
            Currency = d.Currency,
            DetectedAtUtc = d.DetectedAtUtc,
            ActualCurrency = d.ActualCurrency,
        };
    }

    /// <summary><c>ProviderOccurredAtUtc ?? ReceivedAtUtc</c> (cùng mốc <c>ApplyProviderEvent</c> dùng để so cũ/mới).</summary>
    private static DateTime OccurredAt(ShipmentEvent e) => e.ProviderOccurredAtUtc ?? e.ReceivedAtUtc;

    private static void CheckApplied(Shipment s, ProviderEventDecision decision, ShipmentEvent providerEvent)
    {
        ArgumentNullException.ThrowIfNull(s);
        ArgumentNullException.ThrowIfNull(decision);
        ArgumentNullException.ThrowIfNull(providerEvent);
        if (!decision.StatusChanged || s.Status != decision.ToStatus || s.ProviderTrackingCode is null)
            throw new InvalidOperationException("ETO trạng thái chỉ dựng được từ Shipment ĐÃ Applied (Status = ToStatus) và có mã hãng (lỗi lập trình).");
    }

    private static DateTime RequireConfirmed(Shipment s, ShipmentStatus expected)
    {
        if (s.Status != expected || s.StatusSource != ShipmentStatusSource.Reconciliation || s.ConfirmedAtUtc is not { } at)
            throw new InvalidOperationException($"ETO {expected} chỉ dựng được khi Status = {expected}, StatusSource = Reconciliation và có ConfirmedAtUtc (BR-004; lỗi lập trình).");
        return at;
    }
}
