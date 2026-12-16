namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>Bản sao snapshot giao hàng đã gửi hãng</b> (nhóm cột G1, SRS §5.2; <c>D-108</c> (6), <c>D-77</c>): tên + SĐT người nhận,
/// <c>SchemaVersion</c>, mã/tên tỉnh-huyện-xã, số nhà-đường, địa chỉ đầy đủ. Tất cả nullable. 🚨 PII ⇒ thuộc nợ ẩn danh <c>ADDR-004</c>.
/// Ghi MỘT lần ở Pha 1, bất biến; <b>không</b> dựng lại từ <c>AddrCarrierMappings</c>.
/// </summary>
public sealed record ShipmentDeliverySnapshot(
    string? RecipientName,
    string? RecipientPhone,
    int? SchemaVersion,
    string? TinhCode,
    string? HuyenCode,
    string? XaCode,
    string? TenTinh,
    string? TenHuyen,
    string? TenXa,
    string? SoNhaDuong,
    string? DiaChiDayDu);
