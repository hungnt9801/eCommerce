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
