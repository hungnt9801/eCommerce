namespace eCommerce.ShippingHub.Deliveries;

/// <summary>
/// Đọc mốc giao của vận đơn cho báo cáo (<c>shp-002</c> §7.4, <c>D-567</c>). Chỉ trả vận đơn <c>Delivered</c> đã được đối soát xác nhận.
/// KHÔNG kế thừa <c>IApplicationService</c> ⇒ không route, không permission: gọi in-process, quyền kiểm ở app service bên gọi; 0 ghi, 0 khoá.
/// Tenant = <c>ICurrentTenant</c> qua data filter <c>IMultiTenant</c> (cấm tắt filter); input không có <c>TenantId</c>.
/// Đầu vào sai ⇒ NÉM <see cref="ArgumentException"/> (hoặc lớp con) trước mọi truy vấn; cổng không tự bỏ trùng.
/// </summary>
public interface IDeliveredShipmentReader
{
    /// <summary>
    /// Vận đơn có mốc giao HOẶC <c>ConfirmedAtUtc</c> trong nửa khoảng <c>[FromUtc, ToUtc)</c>; trang keyset theo <c>(ConfirmedAtUtc, ShipmentId)</c>, thứ tự do DB quyết.
    /// Một đơn có thể còn vận đơn đã giao khác NGOÀI cửa sổ ⇒ chọn vận đơn đại diện của đơn trên kết quả <see cref="GetByOrderIdsAsync"/>, không trên một trang.
    /// </summary>
    Task<DeliveredShipmentPageDto> GetPageAsync(GetDeliveredShipmentPageInput input, CancellationToken ct = default);

    /// <summary>
    /// Theo tập đơn (1..1000, không trùng). Đơn không có vận đơn đã giao ⇒ vắng mặt; đơn có nhiều vận đơn đã giao ⇒ trả ĐỦ, bên gọi chọn dòng có
    /// <c>(ConfirmedAtUtc, ShipmentId)</c> nhỏ nhất. Thứ tự <c>(ConfirmedAtUtc, ShipmentId)</c>.
    /// </summary>
    Task<IReadOnlyList<DeliveredShipmentDto>> GetByOrderIdsAsync(IReadOnlyCollection<Guid> orderIds, CancellationToken ct = default);
}

public sealed class GetDeliveredShipmentPageInput
{
    /// <summary>GỒM; <c>Kind</c> phải <c>Utc</c>.</summary>
    public required DateTime FromUtc { get; init; }

    /// <summary>KHÔNG gồm; <c>FromUtc &lt; ToUtc</c>.</summary>
    public required DateTime ToUtc { get; init; }

    /// <summary>Con trỏ = phần tử cuối trang trước; cùng có hoặc cùng trống với <see cref="AfterShipmentId"/>.</summary>
    public DateTime? AfterConfirmedAtUtc { get; init; }

    public Guid? AfterShipmentId { get; init; }

    /// <summary>1..1000.</summary>
    public int PageSize { get; init; } = 1000;
}

public sealed class DeliveredShipmentPageDto
{
    public required IReadOnlyList<DeliveredShipmentDto> Items { get; init; }

    /// <summary><c>true</c> ⇒ gọi lại với con trỏ = phần tử cuối của <see cref="Items"/>.</summary>
    public required bool HasMore { get; init; }
}

public sealed class DeliveredShipmentDto
{
    public required Guid ShipmentId { get; init; }
    public required Guid OrderId { get; init; }

    /// <summary>
    /// Mốc giao = <c>ProviderDeliveredAtUtc ?? ConfirmedAtUtc</c>, luôn ≤ <see cref="ConfirmedAtUtc"/>.
    /// Khác <c>ShipmentDeliveredEto.DeliveredAtUtc</c> (= thời điểm xác nhận).
    /// </summary>
    public required DateTime DeliveryEventAtUtc { get; init; }

    public required DateTime ConfirmedAtUtc { get; init; }
}
