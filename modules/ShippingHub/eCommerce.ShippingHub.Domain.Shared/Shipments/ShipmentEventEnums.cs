namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// Trạng thái xử lý một dòng sổ sự kiện <c>ShpShipmentEvents.Status</c> (<c>int</c> NOT NULL — <c>shp-002</c> §5.2, §3.3; <c>SHP-002-arch</c> §2.2).
/// 🚨 <b>Enum lưu DB — số đích danh</b> (<c>D-17</c>): đã dùng thì KHÔNG đổi số, chỉ thêm ở <b>cuối</b>. Trigger append-only (BR-005) cứng theo
/// <c>OLD."Status" &lt;&gt; 0</c> ⇒ <see cref="Received"/> PHẢI là <c>0</c>. Test reflection chốt từng cặp tên→số.
/// </summary>
public enum ShipmentEventStatus
{
    /// <summary>Đã ghi vết (B1), chờ xử lý — trạng thái DUY NHẤT cho phép đổi 5 cột xử lý.</summary>
    Received = 0,

    /// <summary>Đã áp dụng vào vận đơn.</summary>
    Applied = 1,

    /// <summary>🔒 Giữ chỗ — v1 KHÔNG ghi dòng nào ở trạng thái này (webhook trùng không có dòng riêng — SRS A1).</summary>
    Duplicate = 2,

    /// <summary>Sự kiện đến muộn (cũ hơn mốc đã áp dụng) ⇒ bỏ qua (A2, D10).</summary>
    IgnoredStale = 3,

    /// <summary>Bị từ chối (cạnh sai / không ánh xạ được / vượt trần <c>MaxEventProcessAttempts</c>) — kèm <c>FailureCode</c>.</summary>
    Rejected = 4,

    /// <summary>Không khớp vận đơn quá <c>UnmatchedEventWarnMinutes</c> (A4, <c>0204</c>) — KHÔNG xoá (dấu vết duy nhất).</summary>
    Unmatched = 5,

    /// <summary><c>Delivered</c>/<c>Returned</c> từ webhook — chờ đối soát xác nhận (BR-004). Thêm cuối (<c>D-17</c>).</summary>
    PendingConfirmation = 6,
}

/// <summary>
/// Loại lệch phát hiện khi đối soát <c>ShpDiscrepancies.Kind</c> (<c>int</c> NOT NULL — <c>shp-002</c> §5.2; <c>SHP-002-arch</c> §2.2).
/// 🚨 <b>Enum lưu DB — số đích danh</b> (<c>D-17</c>): chỉ thêm ở <b>cuối</b>, không xoá/đổi số. Test reflection chốt từng cặp tên→số.
/// </summary>
public enum ShipmentDiscrepancyKind
{
    /// <summary>Trạng thái ta giữ ≠ trạng thái hãng trả.</summary>
    StatusMismatch = 0,

    /// <summary>Không xác nhận được tiến triển từ hãng: quá <c>StuckInTransitHours</c> chưa đổi trạng thái <b>HOẶC</b> chạm <c>MaxReconcileAttempts</c> (gọi hãng thất bại / không tìm thấy liên tiếp; <c>ActualStatus = NULL</c>) — <c>D-546</c> (2).</summary>
    StuckInTransit = 1,

    /// <summary>Webhook báo nhưng đối soát không xác nhận.</summary>
    WebhookOnly = 2,

    /// <summary>Tiền COD lệch (so qua <c>Money.Equals</c> cùng <c>Currency</c> — BR-007, cấm <c>==</c>).</summary>
    AmountMismatch = 3,

    /// <summary>Không ánh xạ được <c>ProviderStatusCode</c> (<c>0210</c>, NFR-010).</summary>
    UnmappedStatusCode = 4,

    /// <summary>🔒 Giữ chỗ — v1 KHÔNG ghi (<c>D-536</c> AQ4): sự kiện không khớp chỉ có dòng <c>ShpShipmentEvents.Status = Unmatched</c> + log + metric (TC-50).</summary>
    UnmatchedEvent = 5,

    /// <summary><c>SHP-003</c>: yêu cầu đổi COD được hãng báo <c>200</c> nhưng <b>đọc lại không</b> thấy số mới. Thêm cuối (<c>D-17</c>).</summary>
    CodAdjustNotApplied = 6,

    /// <summary><c>SHP-003</c>: hãng timeout/5xx/quota/không gửi được OTP khi đổi COD ⇒ không xác định (D11).</summary>
    CodAdjustUnknown = 7,
}
