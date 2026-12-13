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
/// 🚨 Mỗi action chỉ UỶ QUYỀN 1:1 sang <see cref="IShipmentAppService"/> — controller KHÔNG đụng repository/<c>DbContext</c>, KHÔNG tự map lỗi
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

    public ShipmentController(IShipmentAppService shipments)
        => _shipments = shipments;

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
}

/// <summary>Body huỷ vận đơn (SRS §6.1 <c>CancelShipmentAsync(shipmentId, reason)</c>): chỉ <c>reason</c> — thiếu/rỗng/&gt; 500 ký tự ⇒ <c>400</c> (kiểm lại ở app service).</summary>
public sealed class CancelShipmentRequest
{
    [Required]
    [StringLength(500)] // = ShipmentAppService.CancelReasonMaxLength (Application không được tham chiếu từ HttpApi)
    public string Reason { get; set; } = default!;
}
