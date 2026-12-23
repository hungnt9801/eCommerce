using eCommerce.ShippingHub.Events;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>Đổi <see cref="ShipmentCodAdjustment"/> ra DTO — MỘT chỗ.</summary>
public static class CodAdjustmentMapper
{
    public static CodAdjustmentDto ToDto(ShipmentCodAdjustment a) => new()
    {
        Id = a.Id,
        ShipmentId = a.ShipmentId,
        AttemptNo = a.AttemptNo,
        Status = a.Status,
        OldCodAmount = a.OldCodAmount,
        NewCodAmount = a.NewCodAmount,
        Currency = a.Currency,
        Reason = a.Reason,
        RequiresOtp = a.RequiresOtp,
        OtpExpiresAtUtc = a.OtpExpiresAtUtc,
        OtpAttemptCount = a.OtpAttemptCount,
        RequestedBy = a.RequestedBy,
        RequestedAtUtc = a.RequestedAtUtc,
        ApprovedBy = a.ApprovedBy,
        ApprovedAtUtc = a.ApprovedAtUtc,
        ClosedBy = a.ClosedBy,
        ClosedAtUtc = a.ClosedAtUtc,
        ConfirmedAtUtc = a.ConfirmedAtUtc,
        FailureCode = a.FailureCode,
        FailureReason = a.FailureReason,
    };
}

/// <summary>Dựng ETO đổi COD từ entity ĐÃ cập nhật, trong UoW đổi trạng thái (<c>SHP-003-arch</c> §3.3). Sai trạng thái ⇒ <see cref="InvalidOperationException"/> (lỗi lập trình).</summary>
public static class CodEtoFactory
{
    public static CodAdjustmentRequestedEto Requested(ShipmentCodAdjustment a, Shipment s, Guid eventId, DateTime occurredOn)
    {
        Expect(a, CodAdjustmentStatus.Requested, CodAdjustmentStatus.PendingApproval);
        return Fill(new CodAdjustmentRequestedEto(), a, s, eventId, occurredOn);
    }

    public static CodAdjustmentConfirmedEto Confirmed(ShipmentCodAdjustment a, Shipment s, Guid eventId, DateTime occurredOn)
    {
        Expect(a, CodAdjustmentStatus.Confirmed);
        return Fill(new CodAdjustmentConfirmedEto { ConfirmedAtUtc = a.ConfirmedAtUtc!.Value, OtpAttemptCount = a.OtpAttemptCount }, a, s, eventId, occurredOn);
    }

    public static CodAdjustmentFailedEto Failed(ShipmentCodAdjustment a, Shipment s, Guid eventId, DateTime occurredOn)
    {
        Expect(a, CodAdjustmentStatus.Failed, CodAdjustmentStatus.Rejected, CodAdjustmentStatus.OtpExpired);
        return Fill(new CodAdjustmentFailedEto { FailureCode = a.FailureCode, FailureReason = a.FailureReason }, a, s, eventId, occurredOn);
    }

    /// <param name="record">Dòng COD vừa sang <c>Collected</c>.</param>
    /// <param name="s">Vận đơn của chính dòng đó.</param>
    /// <param name="eventId">Định danh sự kiện.</param>
    /// <param name="occurredOn">Thời điểm phát (UTC).</param>
    /// <param name="correlationId">Của sự kiện dẫn tới lần chuyển này; <c>ShpCodRecords</c> không có cột tương ứng.</param>
    public static CodCollectedEto Collected(ShipmentCodRecord record, Shipment s, Guid eventId, DateTime occurredOn, string? correlationId)
    {
        if (record.Status != ShipmentCodRecordStatus.Collected || record.ShipmentId != s.Id)
            throw new InvalidOperationException("CodCollectedEto chỉ dựng được từ dòng COD đã Collected và vận đơn của chính nó.");

        return new CodCollectedEto
        {
            EventId = eventId,
            OccurredOn = occurredOn,
            TenantId = record.TenantId,
            ShipmentId = record.ShipmentId,
            OrderId = record.OrderId,
            ProviderCode = s.ProviderCode,
            Amount = record.Amount,
            Currency = record.Currency,
            CollectedAtUtc = record.CollectedAtUtc!.Value,
            CorrelationId = correlationId,
        };
    }

    private static T Fill<T>(T eto, ShipmentCodAdjustment a, Shipment s, Guid eventId, DateTime occurredOn) where T : CodAdjustmentEtoBase
    {
        if (a.ShipmentId != s.Id)
            throw new InvalidOperationException("ETO đổi COD phải dựng với vận đơn của chính yêu cầu.");

        eto.EventId = eventId;
        eto.OccurredOn = occurredOn;
        eto.AggregateId = a.Id;
        eto.AggregateVersion = a.AttemptNo;
        eto.TenantId = a.TenantId;
        eto.ChannelCode = s.ChannelCode;
        eto.CorrelationId = a.CorrelationId;
        eto.ShipmentId = a.ShipmentId;
        eto.OrderId = s.OrderId;
        eto.ProviderCode = s.ProviderCode;
        eto.OldCodAmount = a.OldCodAmount;
        eto.NewCodAmount = a.NewCodAmount;
        eto.Currency = a.Currency;
        eto.Reason = a.Reason;
        eto.RequestedBy = a.RequestedBy;
        return eto;
    }

    private static void Expect(ShipmentCodAdjustment a, params CodAdjustmentStatus[] allowed)
    {
        if (!allowed.Contains(a.Status))
            throw new InvalidOperationException($"Không dựng được ETO này từ yêu cầu đang ở {a.Status}.");
    }
}
