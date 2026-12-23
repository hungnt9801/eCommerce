using System.ComponentModel.DataAnnotations;
using eCommerce.ShippingHub.Shipments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Uow;

namespace eCommerce.HttpApi.Controllers;

/// <summary>
/// **`SHP-001` / `W20-2f-2`** — bề mặt vận đơn <c>/api/v1/shipping/**</c> (SRS §6.2): 5 route lát `2f-2` (tạo · huỷ · chi tiết · danh sách · nhật ký gọi hãng) + 6 route lát `W20-2g`
/// (2 ước tính phí · 2 hãng · 2 bảng giá — `GET`/`PUT` carriers, `GET`/`POST` rates; nhập bảng giá ở `POST rates/import`).
///
/// 🔐 Class <c>[Authorize]</c> (không policy); MỖI action <c>[Authorize(&lt;quyền của method app service cùng tên&gt;)]</c>; 0 <c>[AllowAnonymous]</c> (BR-016).
/// 🚨 Mỗi action chỉ UỶ QUYỀN 1:1 sang <see cref="IShipmentAppService"/> (hoặc <see cref="IShipmentCodAppService"/> cho COD — <c>SHP-003</c>) — controller KHÔNG đụng repository/<c>DbContext</c>, KHÔNG tự map lỗi
/// (Host map <c>eCommerce:Shipping:*</c> → HTTP ở khối <c>AbpExceptionHttpStatusCodeOptions</c>).
/// 📌 Route cố định <c>/api/v1/shipping/...</c> (`D-525`; không dùng đường quy ước <c>/api/app</c>) ⇒ <c>ShipmentAppService</c> gắn <c>[RemoteService(IsEnabled = false)]</c> để
/// ConventionalControllers KHÔNG sinh route thứ hai (arch §3.1). Trả <c>PagedResultDto</c> của hợp đồng (không bọc <c>ApiPage</c>).
/// </summary>
[ApiController]
[Route("api/v1/shipping")]
[Authorize]
public class ShipmentController : AbpControllerBase
{
    private readonly IShipmentAppService _shipments;
    private readonly IShipmentCodAppService _cod;

    public ShipmentController(IShipmentAppService shipments, IShipmentCodAppService cod)
    {
        _shipments = shipments;
        _cod = cod;
    }

    /// <summary>⭐ Tạo vận đơn cho đơn (idempotent — đã có vận đơn hiệu lực ⇒ trả vận đơn hiện có). Body chỉ có <c>note</c> (tuỳ chọn). 🔐 <c>Shipping.Shipments.Create</c>.</summary>
    [HttpPost("orders/{orderId:guid}/shipments")]
    [Authorize(eCommerceConsts.Permissions.Shipping.ShipmentsCreate)]
    // 🚨 PHẢI cùng thuộc tính với `ShipmentAppService.CreateShipmentAsync` (`D-503` Q3, `D-515` (1)): UoW ambient do bộ lọc MVC mở cho `POST` mặc định LÀ transactional
    // và có TRƯỚC interceptor app service (interceptor chỉ "tham gia") ⇒ thiếu dòng này, lời gọi hãng nằm trong transaction mở suốt 10 s × 3 và bản ghi chống trùng không commit sớm (BR-002).
    [UnitOfWork(isTransactional: false)]
    public Task<ShipmentDto> CreateAsync(Guid orderId, [FromBody] CreateShipmentDto? input)
        => _shipments.CreateShipmentAsync(orderId, input ?? new CreateShipmentDto());

    /// <summary>Huỷ vận đơn trước khi hãng lấy hàng; <c>reason</c> bắt buộc (≤ 500). Trạng thái không huỷ được ⇒ <c>0105</c>. 🔐 <c>Shipping.Shipments.Cancel</c>.</summary>
    [HttpPost("shipments/{id:guid}/cancel")]
    [Authorize(eCommerceConsts.Permissions.Shipping.ShipmentsCancel)]
    // 🚨 PHẢI cùng thuộc tính với `ShipmentAppService.CancelShipmentAsync` (cùng lý do với `CreateAsync`).
    [UnitOfWork(isTransactional: false)]
    public Task<ShipmentDto> CancelAsync(Guid id, [FromBody] CancelShipmentRequest input)
        => _shipments.CancelShipmentAsync(id, input.Reason);

    /// <summary>Chi tiết vận đơn (kèm <c>canCancel</c>, <c>D-520</c>). 🔐 <c>Shipping.Shipments.View</c>.</summary>
    [HttpGet("shipments/{id:guid}")]
    [Authorize(eCommerceConsts.Permissions.Shipping.ShipmentsView)]
    public Task<ShipmentDto> GetAsync(Guid id)
        => _shipments.GetAsync(id);

    /// <summary>Danh sách vận đơn (lọc theo đơn/trạng thái/hãng/khoảng ngày tạo; sắp xếp cố định mới → cũ, <c>D-523</c>). 🔐 <c>Shipping.Shipments.View</c>.</summary>
    [HttpGet("shipments")]
    [Authorize(eCommerceConsts.Permissions.Shipping.ShipmentsView)]
    public Task<PagedResultDto<ShipmentDto>> GetListAsync([FromQuery] GetShipmentsInput input)
        => _shipments.GetListAsync(input);

    /// <summary>Nhật ký gọi hãng của một vận đơn — CHỈ ĐỌC (append-only). 🔐 <c>Shipping.Shipments.View</c>.</summary>
    [HttpGet("shipments/{id:guid}/create-attempts")]
    [Authorize(eCommerceConsts.Permissions.Shipping.ShipmentsView)]
    public Task<PagedResultDto<ShipmentCreateAttemptDto>> GetCreateAttemptsAsync(Guid id)
        => _shipments.GetCreateAttemptsAsync(id);

    // ═══════════ Lát W20-2g: ước tính phí · hãng · bảng giá (uỷ quyền 1:1, không UoW ghi riêng — không gọi hãng ngoài transaction ở các action này, trừ ước tính chỉ ĐỌC) ═══════════

    /// <summary>⚠️ Ước tính phí THEO ĐƠN (<c>isEstimate = true</c>; hãng lỗi ⇒ <c>200</c> + <c>failureReason</c>, không <c>5xx</c> — BR-025). 🔐 <c>Shipping.Shipments.Estimate</c>.</summary>
    [HttpPost("shipments/estimate-order-fee")]
    [Authorize(eCommerceConsts.Permissions.Shipping.ShipmentsEstimate)]
    public Task<ShippingFeeEstimateDto> EstimateOrderFeeAsync([FromBody] EstimateOrderShippingFeeDto input)
        => _shipments.EstimateOrderFeeAsync(input);

    /// <summary>⚠️ Ước tính phí CHO GIỎ (chưa có đơn; theo <c>addressId</c> + tổng cân). 🔐 <c>Shipping.Shipments.Estimate</c>.</summary>
    [HttpPost("shipments/estimate-cart-fee")]
    [Authorize(eCommerceConsts.Permissions.Shipping.ShipmentsEstimate)]
    public Task<ShippingFeeEstimateDto> EstimateCartFeeAsync([FromBody] EstimateCartShippingFeeDto input)
        => _shipments.EstimateCartFeeAsync(input);

    /// <summary>Danh sách hãng của tenant (không secret — BR-015). 🔐 <c>Shipping.Carriers.View</c>.</summary>
    [HttpGet("carriers")]
    [Authorize(eCommerceConsts.Permissions.Shipping.CarriersView)]
    public Task<ListResultDto<CarrierDto>> GetCarriersAsync()
        => _shipments.GetCarriersAsync();

    /// <summary>Đổi cấu hình hãng (bật/tắt, mô hình địa chỉ — audit; lệch options ⇒ <c>0101</c>). 🔐 <c>Shipping.Carriers.Manage</c>.</summary>
    [HttpPut("carriers")]
    [Authorize(eCommerceConsts.Permissions.Shipping.CarriersManage)]
    public Task<CarrierDto> UpsertCarrierAsync([FromBody] UpsertCarrierDto input)
        => _shipments.UpsertCarrierAsync(input);

    /// <summary>Bảng giá ước tính (chỉ để TẠM TÍNH — ADR-04), thứ tự cố định. 🔐 <c>Shipping.Rates.View</c>.</summary>
    [HttpGet("rates")]
    [Authorize(eCommerceConsts.Permissions.Shipping.RatesView)]
    public Task<PagedResultDto<ShippingRateDto>> GetRatesAsync([FromQuery] GetShippingRatesInput input)
        => _shipments.GetRatesAsync(input);

    /// <summary>Nhập bảng giá idempotent (cùng nội dung ⇒ <c>alreadyImported = true</c>). 🔐 <c>Shipping.Rates.Manage</c>.</summary>
    [HttpPost("rates/import")]
    [Authorize(eCommerceConsts.Permissions.Shipping.RatesManage)]
    public Task<ImportShippingRatesResultDto> ImportRatesAsync([FromBody] ImportShippingRatesDto input)
        => _shipments.ImportRatesAsync(input);

    // ═══════════ Lát W21-2e (SHP-002, SRS §6.2, D-525): 8 route — uỷ quyền 1:1 sang `IShipmentAppService`, `[Authorize]` cấp class + từng action ═══════════

    /// <summary>Lịch sử sự kiện của vận đơn — CHỈ ĐỌC (append-only); KHÔNG trả <c>rawPayloadMasked</c>/<c>sourceIp</c> (BR-006). 🔐 <c>Shipping.Shipments.View</c>.</summary>
    [HttpGet("shipments/{id:guid}/events")]
    [Authorize(eCommerceConsts.Permissions.Shipping.ShipmentsView)]
    public Task<PagedResultDto<ShipmentEventDto>> GetEventsAsync(Guid id, [FromQuery] PagedResultRequestDto paging)
        => _shipments.GetEventsAsync(new GetShipmentEventsInput
        {
            ShipmentId = id,
            SkipCount = paging?.SkipCount ?? 0,
            MaxResultCount = paging?.MaxResultCount ?? new PagedResultRequestDto().MaxResultCount,
        });

    /// <summary>⭐ Đối soát NGAY (cùng code với job). Chưa có mã hãng / đã hấp thụ ⇒ <c>200</c> + <c>outcome = NotEligible</c>; bận ⇒ <c>Busy</c>; bấm lại cùng phút ⇒ <c>isReplay = true</c>; <c>xmin</c> lệch ⇒ <c>409</c> (<c>0205</c>). 🔐 <c>Shipping.Shipments.Reconcile</c>.</summary>
    [HttpPost("shipments/{id:guid}/reconcile")]
    [Authorize(eCommerceConsts.Permissions.Shipping.ShipmentsReconcile)]
    // 🚨 PHẢI cùng thuộc tính với `ShipmentAppService.TriggerReconcileAsync` (`D-503` Q3, cùng lý do `CreateAsync`): lời gọi hãng nằm NGOÀI transaction; bản ghi guard commit sớm.
    [UnitOfWork(isTransactional: false)]
    public Task<ReconcileResultDto> ReconcileAsync(Guid id)
        => _shipments.TriggerReconcileAsync(id);

    /// <summary>Sửa tay trạng thái KHÔNG ảnh hưởng tiền (A5): <c>Reason</c> bắt buộc + audit; đích <c>Delivered</c>/<c>Returned</c>/<c>Cancelled</c> ⇒ <c>400</c> (<c>0206</c>). 🔐 <c>Shipping.Shipments.Override</c>.</summary>
    [HttpPost("shipments/{id:guid}/override-status")]
    [Authorize(eCommerceConsts.Permissions.Shipping.ShipmentsOverride)]
    public Task<ShipmentDto> OverrideStatusAsync(Guid id, [FromBody] OverrideShipmentStatusRequest input)
        => _shipments.OverrideStatusAsync(new OverrideShipmentStatusDto { ShipmentId = id, TargetStatus = input.TargetStatus, Reason = input.Reason });

    /// <summary>Danh sách lệch (mới nhất trước). 🔐 <c>Shipping.Discrepancies.View</c>.</summary>
    [HttpGet("discrepancies")]
    [Authorize(eCommerceConsts.Permissions.Shipping.DiscrepanciesView)]
    public Task<PagedResultDto<DiscrepancyDto>> GetDiscrepanciesAsync([FromQuery] GetDiscrepanciesInput input)
        => _shipments.GetDiscrepanciesAsync(input);

    /// <summary>Đánh dấu lệch đã xử lý (<c>resolutionNote</c> bắt buộc, được che dữ liệu nhạy cảm). 🔐 <c>Shipping.Discrepancies.Resolve</c>.</summary>
    [HttpPost("discrepancies/{id:guid}/resolve")]
    [Authorize(eCommerceConsts.Permissions.Shipping.DiscrepanciesResolve)]
    public Task<DiscrepancyDto> ResolveDiscrepancyAsync(Guid id, [FromBody] ResolveDiscrepancyRequest input)
        => _shipments.ResolveDiscrepancyAsync(new ResolveDiscrepancyDto { Id = id, ResolutionNote = input.ResolutionNote });

    /// <summary>Danh sách ánh xạ mã trạng thái hãng (D6). 🔐 <c>Shipping.StatusMappings.View</c>.</summary>
    [HttpGet("status-mappings")]
    [Authorize(eCommerceConsts.Permissions.Shipping.StatusMappingsView)]
    public Task<PagedResultDto<CarrierStatusMappingDto>> GetStatusMappingsAsync([FromQuery] GetStatusMappingsInput input)
        => _shipments.GetStatusMappingsAsync(input);

    /// <summary>Tạo/đóng-khung-và-thay ánh xạ (cấm sửa đè khung hiệu lực); <c>isConfirmedByCarrier = true</c> cần THÊM quyền <c>Approve</c> (kiểm ở app service). 🔐 <c>Shipping.StatusMappings.Manage</c>.</summary>
    [HttpPut("status-mappings")]
    [Authorize(eCommerceConsts.Permissions.Shipping.StatusMappingsManage)]
    public Task<CarrierStatusMappingDto> UpsertStatusMappingAsync([FromBody] UpsertStatusMappingDto input)
        => _shipments.UpsertStatusMappingAsync(input);

    /// <summary>⭐ Duyệt "xác nhận cuối" của ánh xạ (ảnh hưởng ghi nhận doanh thu — BR-004) + audit. 🔐 <c>Shipping.StatusMappings.Approve</c>.</summary>
    [HttpPost("status-mappings/{id:guid}/approve")]
    [Authorize(eCommerceConsts.Permissions.Shipping.StatusMappingsApprove)]
    public Task<CarrierStatusMappingDto> ApproveStatusMappingAsync(Guid id)
        => _shipments.ApproveStatusMappingAsync(id);

    // ═══════════ SHP-003 (SRS §6.2): 8 route COD — uỷ quyền 1:1 sang `IShipmentCodAppService` ═══════════

    /// <summary>COD hiện hành của vận đơn + yêu cầu đổi đang mở. 🔐 <c>Shipping.Cod.View</c>.</summary>
    [HttpGet("shipments/{id:guid}/cod")]
    [Authorize(eCommerceConsts.Permissions.Shipping.CodView)]
    public Task<ShipmentCodDto> GetCodAsync(Guid id)
        => _cod.GetAsync(id);

    /// <summary>Lịch sử yêu cầu đổi COD — CHỈ ĐỌC, mới nhất trước. 🔐 <c>Shipping.Cod.View</c>.</summary>
    [HttpGet("shipments/{id:guid}/cod-adjustments")]
    [Authorize(eCommerceConsts.Permissions.Shipping.CodView)]
    public Task<PagedResultDto<CodAdjustmentDto>> GetCodAdjustmentsAsync(Guid id, [FromQuery] PagedResultRequestDto paging)
        => _cod.GetAdjustmentsAsync(new GetCodAdjustmentsInput { ShipmentId = id, SkipCount = paging.SkipCount, MaxResultCount = paging.MaxResultCount });

    /// <summary>
    /// ⭐ Yêu cầu đổi COD. <c>requestKey</c> trong body là khoá chống gửi trùng; header <c>Idempotency-Key</c> tuỳ chọn, chỉ là bản sao (khác body ⇒ <c>0315</c>).
    /// Hãng chưa cấu hình đổi COD ⇒ <c>400</c> (<c>0101</c>), 0 dòng. 🔐 <c>Shipping.Cod.Adjust</c>.
    /// </summary>
    [HttpPost("shipments/{id:guid}/cod-adjustments")]
    [Authorize(eCommerceConsts.Permissions.Shipping.CodAdjust)]
    // 🚨 PHẢI cùng thuộc tính với `ShipmentCodAppService` (`D-503` Q3, cùng lý do `CreateAsync`) — áp cho cả 6 action POST COD.
    [UnitOfWork(isTransactional: false)]
    public Task<CodAdjustmentDto> RequestCodAdjustmentAsync(Guid id, [FromBody] RequestCodAdjustmentDto input)
    {
        input.IdempotencyKeyHeader = Request.Headers.TryGetValue("Idempotency-Key", out var header) ? header.ToString() : null;
        return _cod.RequestAdjustmentAsync(id, input);
    }

    /// <summary>
    /// Gửi OTP của hãng để hoàn tất đổi COD, rồi đọc lại xác nhận. OTP sai/hết hiệu lực ⇒ <c>400</c> (<c>0303</c>); lần sai chạm trần ⇒ <c>429</c> (<c>0306</c>). OTP không được lưu, không được trả lại. 🔐 <c>Shipping.Cod.Adjust</c>.
    /// </summary>
    [HttpPost("cod-adjustments/{adjustmentId:guid}/verify")]
    [Authorize(eCommerceConsts.Permissions.Shipping.CodAdjust)]
    [UnitOfWork(isTransactional: false)]
    public Task<CodAdjustmentDto> VerifyCodAdjustmentAsync(Guid adjustmentId, [FromBody] VerifyCodAdjustmentDto input)
        => _cod.VerifyAdjustmentAsync(adjustmentId, input);

    /// <summary>Duyệt yêu cầu đang chờ rồi gọi hãng trong cùng lời gọi. Không chờ duyệt ⇒ <c>409</c> (<c>0305</c>). 🔐 <c>Shipping.Cod.Approve</c>.</summary>
    [HttpPost("cod-adjustments/{adjustmentId:guid}/approve")]
    [Authorize(eCommerceConsts.Permissions.Shipping.CodApprove)]
    [UnitOfWork(isTransactional: false)]
    public Task<CodAdjustmentDto> ApproveCodAdjustmentAsync(Guid adjustmentId)
        => _cod.ApproveAdjustmentAsync(adjustmentId);

    /// <summary>Từ chối yêu cầu đang chờ, bắt buộc lý do ≥ 10 ký tự (<c>0312</c>); 0 lời gọi hãng. 🔐 <c>Shipping.Cod.Approve</c>.</summary>
    [HttpPost("cod-adjustments/{adjustmentId:guid}/reject")]
    [Authorize(eCommerceConsts.Permissions.Shipping.CodApprove)]
    [UnitOfWork(isTransactional: false)]
    public Task<CodAdjustmentDto> RejectCodAdjustmentAsync(Guid adjustmentId, [FromBody] CodReasonDto input)
        => _cod.RejectAdjustmentAsync(adjustmentId, input);

    /// <summary>Đóng tay yêu cầu <c>Unknown</c> sau một lần đối soát; không sửa <c>CodAmount</c>. Không ở <c>Unknown</c> ⇒ <c>400</c> (<c>0302</c>); lý do &lt; 10 ký tự ⇒ <c>0312</c>. 🔐 <c>Shipping.Cod.CloseUnknown</c>.</summary>
    [HttpPost("cod-adjustments/{adjustmentId:guid}/close-unknown")]
    [Authorize(eCommerceConsts.Permissions.Shipping.CodCloseUnknown)]
    [UnitOfWork(isTransactional: false)]
    public Task<CodAdjustmentDto> CloseUnknownCodAdjustmentAsync(Guid adjustmentId, [FromBody] CodReasonDto input)
        => _cod.CloseUnknownAdjustmentAsync(adjustmentId, input);

    /// <summary>Đối soát COD của vận đơn ngay với hãng. Vận đơn không có / chưa có mã hãng ⇒ <c>400</c> (<c>0301</c>). 🔐 <c>Shipping.Cod.Reconcile</c>.</summary>
    [HttpPost("shipments/{id:guid}/cod-reconcile")]
    [Authorize(eCommerceConsts.Permissions.Shipping.CodReconcile)]
    [UnitOfWork(isTransactional: false)]
    public Task<CodReconcileResultDto> ReconcileCodAsync(Guid id)
        => _cod.TriggerReconcileAsync(id);
}

/// <summary>Body sửa tay trạng thái (<c>shipmentId</c> lấy từ route): đích + <c>reason</c> bắt buộc (≤ 500) — kiểm lại ở app service.</summary>
public sealed class OverrideShipmentStatusRequest
{
    [Required]
    public ShipmentStatus TargetStatus { get; set; }

    [Required]
    [StringLength(500)] // = ShippingHubConsts.OverrideReasonMaxLength (HttpApi không tham chiếu Domain.Shared hằng này — khuôn CancelShipmentRequest)
    public string Reason { get; set; } = default!;
}

/// <summary>Body đánh dấu lệch đã xử lý (<c>id</c> lấy từ route): <c>resolutionNote</c> bắt buộc (≤ 2048) — kiểm lại ở app service.</summary>
public sealed class ResolveDiscrepancyRequest
{
    [Required]
    [StringLength(2048)]
    public string ResolutionNote { get; set; } = default!;
}

/// <summary>Body huỷ vận đơn (SRS §6.1 <c>CancelShipmentAsync(shipmentId, reason)</c>): chỉ <c>reason</c> — thiếu/rỗng/&gt; 500 ký tự ⇒ <c>400</c> (kiểm lại ở app service).</summary>
public sealed class CancelShipmentRequest
{
    [Required]
    [StringLength(500)] // = ShipmentAppService.CancelReasonMaxLength (Application không được tham chiếu từ HttpApi)
    public string Reason { get; set; } = default!;
}
