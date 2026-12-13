using eCommerce.Kernel.Events;
using eCommerce.ShippingHub.Carriers;

namespace eCommerce.ShippingHub.Events;

/// <summary>
/// Pha 3 thành công (<c>Status = Created</c>) — SRS §7.1. 🔔 <b>THÔNG BÁO</b> (<c>INotificationEvent</c>, <c>D-515</c> (2)): mọi trường đã nằm ở
/// <c>ShpShipments</c> + <c>ShpShipmentCreateAttempts</c> CÙNG transaction; mất sự kiện chỉ mất việc báo. Phát qua outbox TRONG UoW Pha 3. Tiền = <c>decimal</c> + mã tiền tệ;
/// payload ≤ 100 KB (không dòng hàng, không payload hãng). Consumer (<c>SAL-003</c>/<c>NOT-002</c>) phải dùng <c>IIdempotencyGuard</c> khoá <c>Shipment:{ShipmentId}:Created</c>.
/// </summary>
public class ShipmentCreatedEto : INotificationEvent
{
    public Guid? TenantId { get; set; }
    public Guid ShipmentId { get; set; }
    public Guid OrderId { get; set; }
    public string? OrderNumber { get; set; }
    public string? ChannelCode { get; set; }
    public string ProviderCode { get; set; } = default!;
    public string ClientOrderCode { get; set; } = default!;
    public string ProviderTrackingCode { get; set; } = default!;
    public decimal ShippingFee { get; set; }
    public string ShippingFeeCurrency { get; set; } = default!;
    public decimal CodAmount { get; set; }
    public string CodCurrency { get; set; } = default!;
    public int? TotalWeightGrams { get; set; }
    public DateTime? SlaDueAtUtc { get; set; }

    /// <summary>
    /// Dấu phiên bản để consumer bỏ bản cũ (<c>XC-002</c> D6/BR-014), dạng chuỗi <c>"{SubmitAttemptCount}:{(int)Status}"</c> — cả hai thành phần là cột của <c>ShpShipments</c>
    /// (<c>Shipment</c> không có <c>ConcurrencyStamp</c> công khai; <c>xmin</c> chưa biết trước commit). SRS §7.1 chưa định nghĩa nghĩa ⇒ câu hỏi mở của BE.
    /// </summary>
    public string? AggregateVersion { get; set; }

    public string? CorrelationId { get; set; }
}

/// <summary>
/// Pha 3 thất bại (E3/E4/E5) — SRS §7.1: như <see cref="ShipmentCreatedEto"/> + <c>FailureCode</c>/<c>FailureKind</c>/<c>AttemptCount</c>. 🔔 THÔNG BÁO (<c>INotificationEvent</c>).
/// <c>FailureKind</c> lấy từ <c>ShipmentFailureMapper</c> (ca "thành công thiếu mã/phí" ⇒ <see cref="CarrierFailureKind.Transient"/>, KHÔNG <c>None</c> của adapter — S1).
/// 🚫 KHÔNG có <c>ProviderTrackingCode</c> (<c>D-517</c> (4)) — mã ca S11 chỉ đọc qua <c>ShipmentCreateAttemptDto</c>. Consumer khoá <c>Shipment:{ShipmentId}:CreationFailed:{AttemptCount}</c>.
/// </summary>
public class ShipmentCreationFailedEto : INotificationEvent
{
    public Guid? TenantId { get; set; }
    public Guid ShipmentId { get; set; }
    public Guid OrderId { get; set; }
    public string? OrderNumber { get; set; }
    public string? ChannelCode { get; set; }
    public string ProviderCode { get; set; } = default!;
    public string ClientOrderCode { get; set; } = default!;
    public decimal CodAmount { get; set; }
    public string CodCurrency { get; set; } = default!;
    public int? TotalWeightGrams { get; set; }
    public string FailureCode { get; set; } = default!;
    public CarrierFailureKind FailureKind { get; set; }

    /// <summary>Số lần GỌI hãng đã commit (<c>SubmitAttemptCount</c>) — khoá consumer <c>CreationFailed:{attemptNo}</c>.</summary>
    public int AttemptCount { get; set; }

    /// <summary>Như <see cref="ShipmentCreatedEto.AggregateVersion"/>.</summary>
    public string? AggregateVersion { get; set; }
    public string? CorrelationId { get; set; }
}

/// <summary>Huỷ thành công (A4) — SRS §7.1. 🔔 THÔNG BÁO (<c>INotificationEvent</c>). Consumer khoá <c>Shipment:{ShipmentId}:Cancelled</c>. <c>Reason</c> do người dùng nhập (không PII được kiểm ở tầng gọi).</summary>
public class ShipmentCancelledEto : INotificationEvent
{
    public Guid? TenantId { get; set; }
    public Guid ShipmentId { get; set; }
    public Guid OrderId { get; set; }
    public string ProviderCode { get; set; } = default!;
    public string Reason { get; set; } = default!;
    public DateTime CancelledAtUtc { get; set; }
    /// <summary>Như <see cref="ShipmentCreatedEto.AggregateVersion"/>.</summary>
    public string? AggregateVersion { get; set; }
    public string? CorrelationId { get; set; }
}
