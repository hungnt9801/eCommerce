using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>Cửa vận đơn của <c>ShippingHub</c></b> — MỘT interface dùng chung <c>SHP-001</c>/<c>SHP-002</c>/<c>SHP-004</c> (<c>D-116</c>, <c>D-118</c>); <c>SHP-001</c> là chủ tệp
/// (SRS §6.1 bảng "phần do <c>SHP-001</c> sở hữu"). 🔒 <b>KHÔNG</b> có <c>ChangeCodAmountAsync</c> (ADR-07, BR-014).
/// 📌 Lát <c>W20-2f-1</c>: 5 method tạo/huỷ/đọc. Lát <c>W20-2g</c> (additive, không đổi chữ ký đã có): <c>EstimateOrderFeeAsync</c>/<c>EstimateCartFeeAsync</c> (ước tính phí) ·
/// <c>GetCarriersAsync</c>/<c>UpsertCarrierAsync</c> (cấu hình hãng) · <c>GetRatesAsync</c>/<c>ImportRatesAsync</c> (bảng giá ước tính).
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

    // ═══════════ Ước tính phí (W20-2g) — `Shipments.Estimate` ═══════════

    /// <summary>⚠️ CHỈ ƯỚC TÍNH (<c>IsEstimate = true</c>, ADR-04). Hãng lỗi ⇒ KHÔNG ném: <c>FailureReason</c> = mã lỗi, không cache (BR-025). Cấu hình hãng/mô hình địa chỉ lệch ⇒ <c>FailureReason = 0101</c>.</summary>
    Task<ShippingFeeEstimateDto> EstimateOrderFeeAsync(EstimateOrderShippingFeeDto input);

    /// <summary>Ước tính cho giỏ (chưa có đơn) theo <c>AddressId</c> — ngoại lệ <c>D-108</c> (3); địa chỉ không tồn tại/chưa chuẩn hoá ⇒ <c>0102</c>.</summary>
    Task<ShippingFeeEstimateDto> EstimateCartFeeAsync(EstimateCartShippingFeeDto input);

    // ═══════════ Hãng + bảng giá (W20-2g) ═══════════

    /// <summary>Danh sách hãng của tenant (<c>Carriers.View</c>).</summary>
    Task<ListResultDto<CarrierDto>> GetCarriersAsync();

    /// <summary>Đổi cấu hình hãng (<c>Carriers.Manage</c>); đổi <c>IsEnabled</c>/<c>AddressModel</c> ⇒ audit.</summary>
    Task<CarrierDto> UpsertCarrierAsync(UpsertCarrierDto input);

    /// <summary>Bảng giá ước tính, phân trang, thứ tự cố định (<c>Rates.View</c>).</summary>
    Task<PagedResultDto<ShippingRateDto>> GetRatesAsync(GetShippingRatesInput input);

    /// <summary>Nhập bảng giá idempotent (<c>Rates.Manage</c>) — cùng nội dung ⇒ <c>AlreadyImported</c>.</summary>
    Task<ImportShippingRatesResultDto> ImportRatesAsync(ImportShippingRatesDto input);

    // ═══════════ SHP-002 (lát W21-2e) — 8 method, 7 quyền mới (SRS §6.1, SHP-002-arch §3.1) ═══════════

    /// <summary>Lịch sử sự kiện của vận đơn — CHỈ ĐỌC, append-only (<c>Shipments.View</c>). Tra theo <c>(ProviderCode, ProviderTrackingCode)</c>; chưa có mã hãng ⇒ rỗng. KHÔNG trả <c>RawPayloadMasked</c>/<c>SourceIp</c>.</summary>
    Task<PagedResultDto<ShipmentEventDto>> GetEventsAsync(GetShipmentEventsInput input);

    /// <summary>
    /// ⭐ Đối soát NGAY một vận đơn (<c>Shipments.Reconcile</c>) — CÙNG <c>ShipmentReconciler</c> với job. Bước 1b (S25): chưa có mã hãng / đã hấp thụ ⇒ <c>NotEligible</c> TRƯỚC khoá + guard (0 gọi hãng);
    /// khoá <c>shipment-create</c> bận hoặc guard <c>DangXuLy</c> ⇒ <c>Busy</c>; bấm lại cùng phút ⇒ kết quả cũ, <c>IsReplay = true</c>; <c>xmin</c> lệch ⇒ NÉM <c>0205</c> (409). <c>RunId = "man:yyyyMMddHHmm"</c>.
    /// </summary>
    Task<ReconcileResultDto> TriggerReconcileAsync(Guid shipmentId);

    /// <summary>Sửa tay trạng thái KHÔNG ảnh hưởng tiền (<c>Shipments.Override</c>); <c>Reason</c> bắt buộc + audit. Đích <c>Delivered</c>/<c>Returned</c>/<c>Cancelled</c> ⇒ <c>0206</c>; nguồn hấp thụ ⇒ <c>0208</c>; cạnh sai/<c>xmin</c> lệch ⇒ <c>0205</c>; khoá bận ⇒ <c>eCommerce:Lock:0001</c>.</summary>
    Task<ShipmentDto> OverrideStatusAsync(OverrideShipmentStatusDto input);

    /// <summary>Danh sách lệch (<c>Discrepancies.View</c>), mới nhất trước.</summary>
    Task<PagedResultDto<DiscrepancyDto>> GetDiscrepanciesAsync(GetDiscrepanciesInput input);

    /// <summary>Đánh dấu lệch đã xử lý (<c>Discrepancies.Resolve</c>) — ghi <c>ResolutionNote</c> (đã che) + audit; đã xử lý ⇒ trả dòng hiện có, KHÔNG ghi đè.</summary>
    Task<DiscrepancyDto> ResolveDiscrepancyAsync(ResolveDiscrepancyDto input);

    /// <summary>Danh sách ánh xạ mã trạng thái hãng (<c>StatusMappings.View</c>).</summary>
    Task<PagedResultDto<CarrierStatusMappingDto>> GetStatusMappingsAsync(GetStatusMappingsInput input);

    /// <summary>Tạo/đóng-khung-và-thay ánh xạ (<c>StatusMappings.Manage</c>; bật <c>IsConfirmedByCarrier</c> cần thêm <c>StatusMappings.Approve</c>) — cấm sửa đè khung hiệu lực; có audit.</summary>
    Task<CarrierStatusMappingDto> UpsertStatusMappingAsync(UpsertStatusMappingDto input);

    /// <summary>Duyệt "xác nhận cuối" cho một ánh xạ (<c>StatusMappings.Approve</c>; ảnh hưởng tiền — BR-004) + audit (ai · cũ · mới · khi nào). Đã duyệt ⇒ trả dòng hiện có.</summary>
    Task<CarrierStatusMappingDto> ApproveStatusMappingAsync(Guid id);
}
