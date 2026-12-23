using eCommerce.Kernel.Events;

namespace eCommerce.ShippingHub.Events;

/// <summary>
/// Phần chung của các ETO đổi COD (<c>shp-003</c> §7.1). 🔔 <b>THÔNG BÁO</b> (<c>D-628</c>): mọi trường nghiệp vụ là cột của <c>ShpCodAdjustments</c>/<c>ShpShipments</c> ghi CÙNG transaction,
/// chỉ <see cref="EventId"/> và <see cref="OccurredOn"/> là trường bao. Consumer ra quyết định tiền phải tự fail-closed (NÉM ⇒ inbox thử lại) và có đường đọc lại. 🔒 Không trường nào mang OTP.
/// </summary>
public abstract class CodAdjustmentEtoBase : INotificationEvent
{
    public Guid EventId { get; set; }
    public DateTime OccurredOn { get; set; }

    /// <summary>= <c>ShpCodAdjustments.Id</c>.</summary>
    public Guid AggregateId { get; set; }

    /// <summary>= <c>AttemptNo</c> của yêu cầu trong vận đơn.</summary>
    public int AggregateVersion { get; set; }

    public Guid? TenantId { get; set; }
    public string? ChannelCode { get; set; }
    public string? CorrelationId { get; set; }
    public Guid ShipmentId { get; set; }
    public Guid OrderId { get; set; }
    public string ProviderCode { get; set; } = default!;
    public decimal OldCodAmount { get; set; }
    public decimal NewCodAmount { get; set; }
    public string Currency { get; set; } = default!;

    /// <summary>Lý do đổi — bản đã che.</summary>
    public string Reason { get; set; } = default!;

    public Guid RequestedBy { get; set; }
}

/// <summary>Đã ghi yêu cầu đổi COD (<c>Requested</c> hoặc <c>PendingApproval</c>). Khoá chống trùng phía nhận: <c>CodAdjust:{AggregateId}</c>.</summary>
public class CodAdjustmentRequestedEto : CodAdjustmentEtoBase;

/// <summary>
/// COD đã đổi, có bằng chứng đọc lại từ hãng; <c>ShpShipments.CodAmount</c> đã là <see cref="CodAdjustmentEtoBase.NewCodAmount"/>. Khoá chống trùng phía nhận: <c>CodAdjustConfirmed:{TenantId}:{AggregateId}</c>.
/// </summary>
public class CodAdjustmentConfirmedEto : CodAdjustmentEtoBase
{
    public DateTime ConfirmedAtUtc { get; set; }
    public int OtpAttemptCount { get; set; }
}

/// <summary>Yêu cầu kết thúc mà COD không đổi (<c>Failed</c>/<c>Rejected</c>/<c>OtpExpired</c>). Khoá chống trùng phía nhận: <c>CodAdjustFailed:{TenantId}:{AggregateId}</c>.</summary>
public class CodAdjustmentFailedEto : CodAdjustmentEtoBase
{
    /// <summary>Mã lỗi; <c>null</c> khi người duyệt từ chối.</summary>
    public string? FailureCode { get; set; }

    /// <summary>Thông điệp hãng hoặc lý do từ chối — bản đã che.</summary>
    public string? FailureReason { get; set; }
}

/// <summary>
/// COD của vận đơn đã thu, có dòng đối soát khớp làm bằng chứng (<c>ShpCodRecords</c>: <c>Pending → Collected</c>). 🔔 <b>THÔNG BÁO</b> (<c>D-628</c>). KHÔNG phải căn cứ ghi sổ tiền (<c>D-608</c>).
/// Khoá chống trùng phía nhận: <c>CodCollected:{TenantId}:{ShipmentId}</c>.
/// </summary>
public class CodCollectedEto : INotificationEvent
{
    public Guid EventId { get; set; }
    public DateTime OccurredOn { get; set; }
    public Guid? TenantId { get; set; }
    public Guid ShipmentId { get; set; }
    public Guid OrderId { get; set; }
    public string ProviderCode { get; set; } = default!;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = default!;
    public DateTime CollectedAtUtc { get; set; }

    /// <summary>Trường bao: <c>ShpCodRecords</c> không có cột này.</summary>
    public string? CorrelationId { get; set; }
}
