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
    /// Định danh phiên bản ĐỂ TRUY VẾT (<c>D-522</c> (2)), dạng chuỗi <c>"{SubmitAttemptCount}:{(int)Status}"</c> — cả hai thành phần là cột của <c>ShpShipments</c>
    /// (<c>Shipment</c> không có <c>ConcurrencyStamp</c> công khai). <b>KHÔNG đơn điệu</b> (<c>Status</c> không theo thứ tự tiến độ: <c>Created = 0</c>, <c>Cancelled = 9</c>, <c>Draft = 10</c>…;
    /// so chuỗi <c>"10:…" &lt; "9:…"</c>) ⇒ consumer <b>không</b> so sánh thứ tự và <b>không</b> dùng để bỏ bản cũ; cần trạng thái mới nhất thì đọc lại qua cổng đọc ShippingHub (<c>D-515</c> (2)(iii)).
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

    /// <summary>
    /// NGOẠI LỆ CÓ TÊN DUY NHẤT của quy tắc "mọi thuộc tính ETO có cột nguồn" (<c>D-515</c> (2)(i), <c>D-522</c> (3)(iii), nguồn <c>D-130</c> (3)(4)): lấy từ <c>ShipmentFailureMapper</c>
    /// (suy từ <c>ShpShipmentCreateAttempts.Result</c> + <c>FailureCode</c>); phần không suy được là phân biệt <c>Business</c>/<c>Configuration</c> của dòng <c>Rejected</c> — mất ETO chỉ mất phân biệt đó, <c>FailureCode</c> vẫn ở DB.
    /// Thêm ngoại lệ thứ hai ⇒ dòng <c>D-xx</c> mới.
    /// </summary>
    public CarrierFailureKind FailureKind { get; set; }

    /// <summary>Số lần GỌI hãng đã commit (<c>SubmitAttemptCount</c>) — khoá consumer <c>CreationFailed:{attemptNo}</c>.</summary>
    public int AttemptCount { get; set; }

    /// <summary>Như <see cref="ShipmentCreatedEto.AggregateVersion"/>.</summary>
    public string? AggregateVersion { get; set; }
    public string? CorrelationId { get; set; }
}

/// <summary>
/// Huỷ thành công (A4) — SRS §7.1. 🔔 THÔNG BÁO (<c>INotificationEvent</c>). Consumer khoá <c>Shipment:{ShipmentId}:Cancelled</c>. <c>D-522</c> (3): KHÔNG có <c>Reason</c> (chữ tự do có thể chứa PII, không cột nguồn);
/// <c>CancelledAtUtc</c> = <c>ShpShipmentCreateAttempts.OccurredAtUtc</c> của dòng huỷ.
/// </summary>
public class ShipmentCancelledEto : INotificationEvent
{
    public Guid? TenantId { get; set; }
    public Guid ShipmentId { get; set; }
    public Guid OrderId { get; set; }
    public string ProviderCode { get; set; } = default!;
    public DateTime CancelledAtUtc { get; set; }
    /// <summary>Như <see cref="ShipmentCreatedEto.AggregateVersion"/>.</summary>
    public string? AggregateVersion { get; set; }
    public string? CorrelationId { get; set; }
}
