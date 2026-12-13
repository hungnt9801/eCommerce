using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>Cửa vận đơn của <c>ShippingHub</c></b> — MỘT interface dùng chung <c>SHP-001</c>/<c>SHP-002</c>/<c>SHP-004</c> (<c>D-116</c>, <c>D-118</c>); <c>SHP-001</c> là chủ tệp
/// (SRS §6.1 bảng "phần do <c>SHP-001</c> sở hữu"). 🔒 <b>KHÔNG</b> có <c>ChangeCodAmountAsync</c> (ADR-07, BR-014).
/// 📌 Lát <c>W20-2f-1</c>: chỉ 5 method tạo/huỷ/đọc. <c>EstimateOrderFeeAsync</c>/<c>EstimateCartFeeAsync</c>/<c>GetCarriersAsync</c>/<c>UpsertCarrierAsync</c>/<c>GetRatesAsync</c>/<c>ImportRatesAsync</c>
/// thêm ở lát <c>W20-2g</c> (additive — thêm method vào interface, không đổi chữ ký đã có).
/// 🔐 Quyền theo từng method ở hiện thực (<c>eCommerce.Shipping.Shipments.*</c>, SRS §9).
/// </summary>
public interface IShipmentAppService : IApplicationService
{
    /// <summary>
    /// ⭐ Tạo vận đơn cho đơn <paramref name="orderId"/> (idempotent — A5: đã có vận đơn hiệu lực ⇒ trả vận đơn hiện có). 3 pha, gọi hãng NGOÀI transaction (ADR-02).
    /// Địa chỉ/COD/dòng hàng đọc từ đơn qua hợp đồng Sales (<c>D-108</c>) — KHÔNG từ DTO vào. Thất bại sau <c>Submitting</c>: commit mã đã ghi RỒI NÉM (<c>D-130</c>).
    /// </summary>
    Task<ShipmentDto> CreateShipmentAsync(Guid orderId, CreateShipmentDto input);

    /// <summary>Huỷ vận đơn (<c>Draft</c>/<c>Created</c> + <c>CoTheHuy()</c>); <paramref name="reason"/> bắt buộc. Trạng thái khác ⇒ <c>0105</c>.</summary>
    Task<ShipmentDto> CancelShipmentAsync(Guid shipmentId, string reason);

    Task<ShipmentDto> GetAsync(Guid id);

    Task<PagedResultDto<ShipmentDto>> GetListAsync(GetShipmentsInput input);

    /// <summary>Nhật ký gọi hãng — CHỈ ĐỌC (append-only ⇒ không có API sửa).</summary>
    Task<PagedResultDto<ShipmentCreateAttemptDto>> GetCreateAttemptsAsync(Guid shipmentId);
}
