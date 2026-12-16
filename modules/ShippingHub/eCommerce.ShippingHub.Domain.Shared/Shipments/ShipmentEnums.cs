namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// Trạng thái vận đơn (<c>ShpShipments.Status</c>, <c>int</c> NOT NULL) — dùng chung <c>SHP-001</c>/<c>SHP-002</c>.
/// 🚨 <b>Số đích danh</b> (<c>shp-002</c> §5.2, <c>D-114</c> Q16, <c>SHP-001-arch</c> §4): enum lưu DB (<c>D-17</c>) — đã dùng thì KHÔNG đổi số,
/// chỉ thêm ở <b>cuối</b>. Số KHÔNG xếp theo tiến độ (<c>DeliveryFailed = 4</c>, <c>Redelivery = 5</c> quay về <c>OutForDelivery = 3</c>) ⇒
/// "tiến/lùi" không so số. Test reflection chốt từng giá trị.
/// </summary>
public enum ShipmentStatus
{
    Created = 0,
    PickedUp = 1,
    InTransit = 2,
    OutForDelivery = 3,
    DeliveryFailed = 4,
    Redelivery = 5,
    Returning = 6,
    Delivered = 7,
    Returned = 8,
    Cancelled = 9,

    // ── Thêm bởi SHP-001 (cuối dải — D-17) ──
    Draft = 10,
    Submitting = 11,
    SubmitFailed = 12,
}

/// <summary>
/// Nguồn của lần đổi trạng thái (<c>ShpShipments.StatusSource</c>, <c>int</c> NOT NULL). Căn cứ CHECK BR-004 của <c>SHP-002</c>:
/// chỉ <see cref="Reconciliation"/> đặt được <c>ConfirmedAtUtc</c>. <see cref="Command"/> = 4 (<c>D-516</c> (2)) là lệnh của ta
/// ("chưa có nguồn hãng") — <b>số 4 cố định</b>, tên tạm (BA chọn tên cuối).
/// </summary>
public enum ShipmentStatusSource
{
    Webhook = 0,
    Reconciliation = 1,
    Manual = 2,
    Pull = 3,
    Command = 4,
}

/// <summary>Kết cục một dòng nhật ký <c>ShpShipmentCreateAttempts.Result</c> (SRS §5.2). Số đích danh; chỉ thêm ở cuối.</summary>
public enum ShipmentAttemptResult
{
    Created = 0,
    Rejected = 1,
    TransientFailure = 2,
    DuplicateIgnored = 3,
    Cancelled = 4,
}

/// <summary>
/// Kết cục MỘT lần đối soát một vận đơn (<c>ReconcileResultDto.Outcome</c>; <c>SHP-002-arch</c> §3.1, §5.3, <c>D-540</c> (B), S25). <b>Không lưu DB</b> (chỉ DTO/OpenAPI) nhưng giữ luật
/// "số đích danh, chỉ thêm ở cuối" vì là hợp đồng <c>schema.d.ts</c>/FE. Thứ tự ưu tiên khi trùng nhánh: <c>NotEligible</c> → <c>Busy</c>/<c>NotSupported</c> → <c>CarrierFailed</c> → <c>DiscrepancyFound</c> → <c>Applied</c> → <c>Unchanged</c>.
/// </summary>
public enum ShipmentReconcileOutcome
{
    /// <summary>Đã đổi <c>Status</c> (gồm xác nhận <c>Delivered</c>/<c>Returned</c> từ chờ).</summary>
    Applied = 0,

    /// <summary>Hãng cùng trạng thái / <c>IgnoredStale</c> / nhánh trùng <c>23505</c> <c>UX_ShpShipmentEvents_…</c>.</summary>
    Unchanged = 1,

    /// <summary>Chèn lệch hoặc cập nhật <c>LastSeenAtUtc</c>; vừa đổi trạng thái vừa lệch ⇒ <c>DiscrepancyFound</c> thắng.</summary>
    DiscrepancyFound = 2,

    /// <summary>Gọi hãng không thành công (gồm hãng "không tìm thấy" — <c>0204</c>).</summary>
    CarrierFailed = 3,

    /// <summary><c>TryGetStatusReader(provider) == null</c>.</summary>
    NotSupported = 4,

    /// <summary>Khoá <c>shipment-create</c> bận hoặc guard <c>DangXuLy</c>.</summary>
    Busy = 5,

    /// <summary>
    /// S25 (<c>D-542</c> (4)(b), <c>D-547</c>): vận đơn chưa có mã hãng hoặc đã hấp thụ. Ba đường:
    /// (1) bước 1b của đường tay <c>TriggerReconcileAsync</c> — kiểm TRƯỚC khoá <c>shipment-create</c> + guard: 0 khoá, 0 bản ghi guard, 0 gọi hãng, 0 đổi đếm;
    /// (2) <b>muộn</b> — hấp thụ giữa chừng (webhook) trước khi <c>ShipmentReconciler</c> đọc ảnh (chung job + tay): chưa gọi hãng, <c>RunId = null</c>, 0 ghi, đếm giữ;
    /// (3) <b>muộn</b> — sau khi gọi hãng THÀNH CÔNG (đã tốn một lần gọi hãng), đọc lại trong UoW thấy không còn đủ điều kiện: 0 ghi, <c>RunId = null</c>, đếm giữ.
    /// Hai đường muộn không bảo đảm "0 gọi hãng". Gọi hãng THẤT BẠI trên vận đơn hấp thụ giữa chừng ⇒ <c>CarrierFailed</c> (không đếm), không phải <c>NotEligible</c>. Không phải <see cref="Unchanged"/>.
    /// </summary>
    NotEligible = 6,
}
