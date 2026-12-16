namespace eCommerce.ShippingHub.Carriers;

/// <summary>
/// Cổng adapter hãng vận chuyển — <b>nguyên văn</b> <c>SHP-001</c> §6.1 (ADR-01, ADR-06; <c>B6</c>: giữ ĐÚNG chữ ký, khả năng thêm = interface tuỳ chọn riêng
/// như <see cref="IShippingCarrierLookup"/>). Bên gọi CHỈ là <c>ShippingHub.Application</c> (app service, job) — không module nào khác gọi hãng trực tiếp (BR-001).
/// 🚨 Vì sao phải là abstraction: GHN (2 cấp, có cờ "địa chỉ mới") KHÁC GHTK (3 cấp, chưa xác minh); nhét chi tiết GHN vào app service thì <c>SHP-004</c> phải SỬA LÕI.
/// </summary>
public interface IShippingCarrierProvider
{
    /// <summary>Mã hãng: <c>"ghn"</c>, <c>"ghtk"</c>… Phải khớp <c>ShpCarriers.ProviderCode</c>.</summary>
    string ProviderCode { get; }

    /// <summary>Mô hình địa chỉ hãng chấp nhận — để tầng trên biết địa chỉ này có gửi được không (E2).</summary>
    CarrierAddressModel SupportedAddressModel { get; }

    /// <summary>Lấy phí. KHÔNG ghi DB, KHÔNG đổi trạng thái. Lỗi hãng ⇒ trả <see cref="CarrierFeeResult"/> <c>Success = false</c>, không ném (<c>D-129</c>).</summary>
    Task<CarrierFeeResult> GetFeeAsync(CarrierFeeRequest request, CancellationToken ct = default);

    /// <summary>⭐ Tạo vận đơn. BẮT BUỘC idempotent theo <see cref="CarrierCreateShipmentRequest.ClientOrderCode"/> (BR-SHP-001-003/004).</summary>
    Task<CarrierCreateShipmentResult> CreateShipmentAsync(CarrierCreateShipmentRequest request, CancellationToken ct = default);

    /// <summary>Huỷ vận đơn — CHỈ hợp lệ khi hãng CHƯA lấy hàng (A4).</summary>
    Task<CarrierCancelResult> CancelShipmentAsync(CarrierCancelRequest request, CancellationToken ct = default);
}
