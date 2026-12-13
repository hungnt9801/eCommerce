using System.ComponentModel.DataAnnotations;
using eCommerce.ShippingHub.Shipments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Uow;

namespace eCommerce.HttpApi.Controllers;

/// <summary>
/// **`SHP-001` / `W20-2f-2`** — bề mặt vận đơn <c>/api/v1/shipping/**</c> (SRS §6.2, 5 route của <c>SHP-001</c>: tạo · huỷ · chi tiết · danh sách · nhật ký gọi hãng).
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
}

/// <summary>Body huỷ vận đơn (SRS §6.1 <c>CancelShipmentAsync(shipmentId, reason)</c>): chỉ <c>reason</c> — thiếu/rỗng/&gt; 500 ký tự ⇒ <c>400</c> (kiểm lại ở app service).</summary>
public sealed class CancelShipmentRequest
{
    [Required]
    [StringLength(500)] // = ShipmentAppService.CancelReasonMaxLength (Application không được tham chiếu từ HttpApi)
    public string Reason { get; set; } = default!;
}
