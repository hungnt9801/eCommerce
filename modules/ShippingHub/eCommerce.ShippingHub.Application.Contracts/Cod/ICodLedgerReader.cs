using eCommerce.ShippingHub.Shipments;

namespace eCommerce.ShippingHub.Cod;

/// <summary>
/// Đọc sổ COD (<c>shp-003</c> §6.1, BR-23) — ĐÚNG HAI method, là cửa đọc DUY NHẤT của module khác vào <b>sổ COD</b> (<c>ShpCodRecords</c> kèm vận đơn của nó);
/// mốc giao hàng đọc qua <see cref="Deliveries.IDeliveredShipmentReader"/>.
/// KHÔNG kế thừa <c>IApplicationService</c> ⇒ không route, không permission: gọi in-process, quyền kiểm ở app service bên gọi; chạy trong UoW của bên gọi, 0 ghi, 0 khoá.
/// Tenant = <c>ICurrentTenant</c> qua data filter <c>IMultiTenant</c> (cấm tắt filter); input không có <c>TenantId</c>.
/// Đầu vào sai ⇒ NÉM <see cref="ArgumentException"/>/<see cref="ArgumentOutOfRangeException"/> trước mọi truy vấn (lỗi lập trình của bên gọi).
/// Số tiền có phần lẻ (dữ liệu hỏng) ⇒ NÉM <c>eCommerce:Shipping:0111</c>, không làm tròn, không trả danh sách thiếu dòng.
/// </summary>
public interface ICodLedgerReader
{
    /// <summary>
    /// <c>D-125</c>: theo hãng + nửa khoảng <c>[FromUtc, ToUtc)</c> của <c>ConfirmedAtUtc</c>, chỉ vận đơn <c>Delivered</c> đã xác nhận, dòng COD <c>Amount &gt; 0</c> và khác <c>Cancelled</c>;
    /// trang keyset theo <c>(ConfirmedAtUtc, ShipmentId)</c>, thứ tự do DB quyết.
    /// </summary>
    Task<CodLedgerPageDto> GetConfirmedDeliveredPageAsync(GetCodLedgerPageInput input, CancellationToken ct = default);

    /// <summary>
    /// <c>D-563</c>: theo hãng + danh sách mã vận đơn (1..1000), KHÔNG lọc trạng thái/xác nhận/số tiền; ≤ 1 phần tử mỗi mã; mã không thấy ⇒ vắng mặt; một câu SQL;
    /// thứ tự <c>(TrackingCode, ShipmentId)</c>.
    /// </summary>
    Task<IReadOnlyList<CodLedgerEntryDto>> GetByTrackingCodesAsync(GetCodLedgerByTrackingCodesInput input, CancellationToken ct = default);
}

public sealed class GetCodLedgerPageInput
{
    /// <summary>= <c>ShpShipments.ProviderCode</c>.</summary>
    public required string CarrierCode { get; init; }

    /// <summary>GỒM; <c>Kind</c> phải <c>Utc</c>.</summary>
    public required DateTime FromUtc { get; init; }

    /// <summary>KHÔNG gồm; <c>FromUtc &lt; ToUtc</c>.</summary>
    public required DateTime ToUtc { get; init; }

    /// <summary>Con trỏ = phần tử cuối trang trước; cùng có hoặc cùng trống với <see cref="AfterShipmentId"/>.</summary>
    public DateTime? AfterConfirmedAtUtc { get; init; }

    public Guid? AfterShipmentId { get; init; }

    /// <summary>1..1000.</summary>
    public int PageSize { get; init; } = 500;
}

public sealed class GetCodLedgerByTrackingCodesInput
{
    /// <summary>= <c>ShpShipments.ProviderCode</c>.</summary>
    public required string CarrierCode { get; init; }

    /// <summary>1..1000 mã, khớp CHÍNH XÁC (ordinal), không trùng.</summary>
    public required IReadOnlyCollection<string> TrackingCodes { get; init; }
}

public sealed class CodLedgerPageDto
{
    public required IReadOnlyList<CodLedgerEntryDto> Items { get; init; }

    /// <summary><c>true</c> ⇒ gọi lại với con trỏ = phần tử cuối của <see cref="Items"/>.</summary>
    public required bool HasMore { get; init; }
}

public sealed class CodLedgerEntryDto
{
    public required Guid ShipmentId { get; init; }
    public required Guid OrderId { get; init; }

    /// <summary><c>ShpShipments.ProviderTrackingCode</c>.</summary>
    public required string TrackingCode { get; init; }

    /// <summary><c>ShpCodRecords.Amount</c> quy ra đồng nguyên (BR-09).</summary>
    public required long CodAmountMinorUnits { get; init; }

    public required string Currency { get; init; }

    /// <summary>Theo kỳ: luôn khác <c>Cancelled</c>; theo mã: có thể <c>Cancelled</c>.</summary>
    public required ShipmentCodRecordStatus Status { get; init; }

    /// <summary>Theo kỳ: luôn có; theo mã: <c>null</c> = chưa xác nhận.</summary>
    public required DateTime? ConfirmedAtUtc { get; init; }
}
