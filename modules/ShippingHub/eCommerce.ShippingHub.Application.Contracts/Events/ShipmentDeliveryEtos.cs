using eCommerce.Kernel.Events;
using eCommerce.ShippingHub.Shipments;

namespace eCommerce.ShippingHub.Events;

/// <summary>
/// Trạng thái vận đơn ĐỔI THẬT sau khi áp sự kiện hãng (webhook B2 / đối soát B3) — <c>SHP-002-arch</c> §3.3, SRS §7.1. 🔔 <b>THÔNG BÁO</b> (<c>INotificationEvent</c>, <c>D-536</c> AQ2):
/// mọi trường (trừ <see cref="FromStatus"/>) là cột của <c>ShpShipments</c> / <c>ShpShipmentEvents</c> ghi CÙNG transaction; mất sự kiện chỉ mất việc báo, không mất dữ liệu.
/// Phát qua outbox TRONG UoW xử lý. KHÔNG phát cho <c>IgnoredStale</c>/<c>PendingConfirmation</c>/<c>Rejected</c>/<c>Unchanged</c>.
/// 📌 <c>D-538</c>: ETO là <b>gợi ý</b> — consumer ghi tiền / lập chứng từ / đổi trạng thái nghiệp vụ phải đọc sự thật từ nguồn đọc lại được và có đường bắt kịp riêng.
/// </summary>
public class ShipmentStatusChangedEto : INotificationEvent
{
    public Guid? TenantId { get; set; }
    public Guid ShipmentId { get; set; }
    public Guid OrderId { get; set; }
    public string? ChannelCode { get; set; }
    public string ProviderCode { get; set; } = default!;
    public string TrackingCode { get; set; } = default!;

    /// <summary>
    /// NGOẠI LỆ CÓ TÊN DUY NHẤT của quy tắc "mọi thuộc tính ETO có cột nguồn" (<c>D-536</c> AQ2): <c>Status</c> <b>trước</b> <c>ApplyProviderEvent</c> — phái sinh, KHÔNG có cột.
    /// Consumer <b>CẤM</b> dùng để quyết định chuyển trạng thái (chỉ để hiển thị/đo).
    /// </summary>
    public ShipmentStatus FromStatus { get; set; }

    public ShipmentStatus ToStatus { get; set; }
    public ShipmentStatusSource StatusSource { get; set; }
    public DateTime? ConfirmedAtUtc { get; set; }

    /// <summary><c>ShpShipmentEvents.ProviderOccurredAtUtc ?? ReceivedAtUtc</c> của sự kiện gây đổi trạng thái.</summary>
    public DateTime OccurredAtUtc { get; set; }

    public string? CorrelationId { get; set; }
}

/// <summary>
/// Vận đơn <c>Delivered</c> ĐÃ ĐƯỢC XÁC NHẬN bằng đối soát (<c>StatusSource = Reconciliation</c>, BR-004) — phát <b>cùng</b> <see cref="ShipmentStatusChangedEto"/> trong một UoW.
/// Như <see cref="ShipmentStatusChangedEto"/> + <see cref="CodAmount"/>/<see cref="CodCurrency"/> (cột <c>ShpShipments</c>) + <see cref="DeliveredAtUtc"/> (= <c>ConfirmedAtUtc</c>). 🔔 THÔNG BÁO (<c>D-536</c> AQ2).
/// </summary>
public class ShipmentDeliveredEto : INotificationEvent
{
    public Guid? TenantId { get; set; }
    public Guid ShipmentId { get; set; }
    public Guid OrderId { get; set; }
    public string? ChannelCode { get; set; }
    public string ProviderCode { get; set; } = default!;
    public string TrackingCode { get; set; } = default!;

    /// <summary>Ngoại lệ có tên duy nhất — như <see cref="ShipmentStatusChangedEto.FromStatus"/>.</summary>
    public ShipmentStatus FromStatus { get; set; }

    public ShipmentStatus ToStatus { get; set; }
    public ShipmentStatusSource StatusSource { get; set; }
    public DateTime? ConfirmedAtUtc { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    public decimal CodAmount { get; set; }
    public string CodCurrency { get; set; } = default!;

    /// <summary>= <c>ShpShipments.ConfirmedAtUtc</c>.</summary>
    public DateTime DeliveredAtUtc { get; set; }

    public string? CorrelationId { get; set; }
}

/// <summary>
/// Vận đơn <c>Returned</c> ĐÃ ĐƯỢC XÁC NHẬN bằng đối soát (<c>StatusSource = Reconciliation</c>) — như <see cref="ShipmentStatusChangedEto"/> + <see cref="ReturnedAtUtc"/> (= <c>ConfirmedAtUtc</c>).
/// 🚫 KHÔNG có COD (SRS-delta S6). 🔔 THÔNG BÁO (<c>D-536</c> AQ2).
/// </summary>
public class ShipmentReturnedEto : INotificationEvent
{
    public Guid? TenantId { get; set; }
    public Guid ShipmentId { get; set; }
    public Guid OrderId { get; set; }
    public string? ChannelCode { get; set; }
    public string ProviderCode { get; set; } = default!;
    public string TrackingCode { get; set; } = default!;

    /// <summary>Ngoại lệ có tên duy nhất — như <see cref="ShipmentStatusChangedEto.FromStatus"/>.</summary>
    public ShipmentStatus FromStatus { get; set; }

    public ShipmentStatus ToStatus { get; set; }
    public ShipmentStatusSource StatusSource { get; set; }
    public DateTime? ConfirmedAtUtc { get; set; }
    public DateTime OccurredAtUtc { get; set; }

    /// <summary>= <c>ShpShipments.ConfirmedAtUtc</c>.</summary>
    public DateTime ReturnedAtUtc { get; set; }

    public string? CorrelationId { get; set; }
}

/// <summary>
/// Ghi <b>dòng lệch MỚI</b> vào <c>ShpDiscrepancies</c> (BR-013): thấy lại lệch đang mở ⇒ chỉ <c>LastSeenAtUtc</c>, KHÔNG phát lại. 🔔 THÔNG BÁO (<c>D-536</c> AQ2) — mọi trường là cột của dòng lệch.
/// 📌 <c>ActualAmount</c> mang loại tiền riêng ở <see cref="ActualCurrency"/> (<c>ShpDiscrepancies.ActualCurrency</c>, <c>D-544</c> Q5; thêm cuối lớp ở lát <c>W21-2d0</c>, <c>D-545</c> Q13) — nợ ghi trong tài liệu đã đóng.
/// </summary>
public class ShipmentDiscrepancyFoundEto : INotificationEvent
{
    public Guid? TenantId { get; set; }
    public Guid ShipmentId { get; set; }
    public ShipmentDiscrepancyKind Kind { get; set; }
    public ShipmentStatus ExpectedStatus { get; set; }
    public ShipmentStatus? ActualStatus { get; set; }

    /// <summary>COD ta giữ — loại tiền ở <see cref="Currency"/>.</summary>
    public decimal? ExpectedAmount { get; set; }

    /// <summary>COD hãng báo.</summary>
    public decimal? ActualAmount { get; set; }

    /// <summary>Loại tiền (ISO-4217) của <see cref="ExpectedAmount"/>.</summary>
    public string? Currency { get; set; }

    public DateTime DetectedAtUtc { get; set; }

    /// <summary>
    /// Loại tiền (ISO-4217) của <see cref="ActualAmount"/> (<c>ShpDiscrepancies.ActualCurrency</c>, <c>D-544</c> Q5). Khác <see cref="Currency"/> (loại tiền của <see cref="ExpectedAmount"/>) ⇒ lệch loại tiền, KHÔNG quy đổi.
    /// Consumer <b>không</b> được gán <see cref="Currency"/> cho <see cref="ActualAmount"/>. <c>null</c> khi không có <see cref="ActualAmount"/>. Trường THÊM CUỐI (additive).
    /// </summary>
    public string? ActualCurrency { get; set; }
}
