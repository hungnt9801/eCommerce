namespace eCommerce.Sales;

/// <summary>
/// **CỔNG ĐỌC ĐƠN CHO VẬN CHUYỂN** (`D-108`, `D-514`; `SHP-001-arch` §3.3; lát `W20-2b`).
///
/// Bên gọi duy nhất: `ShippingHub` (tạo vận đơn + ước tính phí theo đơn) qua `Sales.Application.Contracts`.
///
/// 🔒 **Nội bộ, KHÔNG `IApplicationService`** ⇒ **0** route HTTP (khuôn <see cref="IOrderExistenceProbe"/>).
/// 🔒 **Chỉ đọc**: không kiểm quyền (quyền ở bên gọi), không ghi, 0 đổi schema `Ord*`.
/// 🔒 **Tenant-aware**: tra trong tenant hiện tại của `ICurrentTenant` (bên gọi tự `Change(tenant)` nếu cần).
/// 🚨 Namespace **`eCommerce.Sales`** — **không** `eCommerce.Orders` (trùng namespace entity `Order`, `D-514` (1)).
/// </summary>
public interface IOrderShippingDirectory
{
    /// <summary>
    /// Đọc dữ liệu đơn cần cho vận chuyển. `null` = **không có đơn** trong tenant hiện tại
    /// (không tồn tại, thuộc tenant khác, hoặc đã xoá mềm).
    /// </summary>
    Task<OrderShippingSourceDto?> GetAsync(Guid orderId, CancellationToken ct = default);
}

/// <summary>
/// Dữ liệu đơn dùng để dựng yêu cầu vận chuyển. `Delivery = null` ⇒ ShippingHub NÉM `0107` (`D-108` (5)).
/// </summary>
/// <param name="OrderId">Id đơn.</param>
/// <param name="OrderNumber">Số đơn hiển thị (`Order.Number`).</param>
/// <param name="ChannelCode">Mã kênh (`Order.ChannelCode`).</param>
/// <param name="Currency">Tiền tệ đơn (`Order.Currency`).</param>
/// <param name="CodAmount">`Order.CodAmount` — `null` ⇒ ShippingHub NÉM `0109`.</param>
/// <param name="OrderWeightGram">`Order.WeightGram` — nguồn khối lượng ưu tiên (Q5).</param>
/// <param name="Lines">Các dòng đơn.</param>
/// <param name="Delivery">Snapshot nơi nhận; `null` khi đơn chưa có snapshot giao (hôm nay: luôn `null`).</param>
public sealed record OrderShippingSourceDto(
    Guid OrderId,
    string OrderNumber,
    string? ChannelCode,
    string Currency,
    decimal? CodAmount,
    int? OrderWeightGram,
    IReadOnlyList<OrderShippingLineDto> Lines,
    OrderDeliverySnapshotDto? Delivery);

/// <summary>Một dòng đơn. `Quantity` là `decimal` (`D-31`) dù `OrderLine.Quantity` còn `int`; `UnitWeightGram = null` tới `SAL-002`/`CAT-001`.</summary>
public sealed record OrderShippingLineDto(string Sku, decimal Quantity, int? UnitWeightGram);

/// <summary>Bản sao các trường `DiaChiSnapshotDto` (`D-108` (1)) — do `SAL-002` điền sau; chữ ký không đổi (`D-514` (2)).</summary>
public sealed record OrderDeliverySnapshotDto(
    string RecipientName,
    string RecipientPhone,
    int SchemaVersion,
    string? TinhCode,
    string? TenTinh,
    string? HuyenCode,
    string? TenHuyen,
    string? XaCode,
    string? TenXa,
    string? SoNhaDuong,
    string DiaChiDayDu);
