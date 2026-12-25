using eCommerce.Sales;
using eCommerce.Sales.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Uow;

namespace eCommerce.HttpApi.Controllers;

/// <summary>
/// Phiếu trả hàng, bề mặt `/api/v1/order-returns` (`SAL-006` §6.2, `SAL-006-arch` §3.5). Uỷ quyền 1:1 cho
/// <see cref="IOrderReturnAppService"/>; app service tắt remote nên đây là route duy nhất.
/// </summary>
[ApiController]
[Route("api/v1/order-returns")]
[Authorize(eCommerceConsts.Permissions.Orders.Default)]
public class OrderReturnsController : AbpControllerBase
{
    private readonly IOrderReturnAppService _phieuTra;

    public OrderReturnsController(IOrderReturnAppService phieuTra) => _phieuTra = phieuTra;

    /// <summary>Danh sách: `page`, `pageSize`, `orderId`, `status`, `goodsStatus`, `refundStatus`, `fromUtc`, `toUtc`.</summary>
    [HttpGet]
    [Authorize(eCommerceConsts.Permissions.Orders.ReturnView)]
    public Task<PagedResultDto<OrderReturnDto>> GetPagedAsync([FromQuery] OrderReturnListInput input)
        => _phieuTra.GetPagedAsync(input);

    [HttpGet("{id:guid}")]
    [Authorize(eCommerceConsts.Permissions.Orders.ReturnView)]
    public Task<OrderReturnDto> GetAsync(Guid id) => _phieuTra.GetAsync(id);

    [HttpGet("{id:guid}/history")]
    [Authorize(eCommerceConsts.Permissions.Orders.ReturnView)]
    public Task<PagedResultDto<OrderReturnHistoryDto>> GetHistoryAsync(Guid id, [FromQuery] int skipCount = 0,
        [FromQuery] int maxResultCount = 50)
        => _phieuTra.GetHistoryAsync(id, new PagedResultRequestDto
        {
            SkipCount = skipCount < 0 ? 0 : skipCount,
            MaxResultCount = maxResultCount is < 1 or > 200 ? 50 : maxResultCount
        });

    /// <remarks>UoW ngoài không transaction: dịch vụ miền tự mở UoW để thử lại được khi trùng số phiếu.</remarks>
    [HttpPost]
    [Authorize(eCommerceConsts.Permissions.Orders.ReturnRequest)]
    [UnitOfWork(isTransactional: false)]
    public Task<OrderReturnDto> CreateAsync([FromBody] CreateOrderReturnInput input) => _phieuTra.TaoPhieuAsync(input);

    [HttpPost("{id:guid}/cancel")]
    [Authorize(eCommerceConsts.Permissions.Orders.ReturnRequest)]
    public Task<OrderReturnDto> CancelAsync(Guid id, [FromBody] LyDoTraHangInput input) => _phieuTra.HuyAsync(id, input);

    [HttpPost("{id:guid}/approve")]
    [Authorize(eCommerceConsts.Permissions.Orders.ReturnApprove)]
    public Task<OrderReturnDto> ApproveAsync(Guid id) => _phieuTra.DuyetAsync(id);

    [HttpPost("{id:guid}/reject")]
    [Authorize(eCommerceConsts.Permissions.Orders.ReturnApprove)]
    public Task<OrderReturnDto> RejectAsync(Guid id, [FromBody] LyDoTraHangInput input) => _phieuTra.TuChoiAsync(id, input);

    [HttpPost("{id:guid}/receipt")]
    [Authorize(eCommerceConsts.Permissions.Orders.ReturnReceive)]
    public Task<OrderReturnDto> ReceiveAsync(Guid id, [FromBody] ReceiveOrderReturnInput input)
        => _phieuTra.NhanHangAsync(id, input);

    [HttpPost("{id:guid}/refund/manual")]
    [Authorize(eCommerceConsts.Permissions.Orders.ReturnRefundManual)]
    public Task<OrderReturnDto> RecordManualRefundAsync(Guid id, [FromBody] GhiNhanHoanTienInput input)
        => _phieuTra.GhiNhanHoanTienAsync(id, input);

    [HttpPost("{id:guid}/refund/settle")]
    [Authorize(eCommerceConsts.Permissions.Orders.ReturnRefundManual)]
    public Task<OrderReturnDto> SettleRefundAsync(Guid id, [FromBody] ChotTienHoanInput input)
        => _phieuTra.ChotTienHoanAsync(id, input);

    /// <summary>Hoàn **qua cổng**. `200` chỉ khi tiền đã ra, mọi kết quả khác là lỗi (`D-670`).</summary>
    /// <remarks>Phải giữ UoW ngoài không transaction: lệnh gửi cổng nằm giữa hai UoW (`SAL-006-arch` §5.6).</remarks>
    [HttpPost("{id:guid}/refund")]
    [Authorize(eCommerceConsts.Permissions.Payments.Refund)]
    [UnitOfWork(isTransactional: false)]
    public Task<OrderReturnDto> RefundAsync(Guid id, [FromBody] HoanQuaCongInput input)
        => _phieuTra.HoanQuaCongAsync(id, input);

    [HttpPost("{id:guid}/close")]
    [Authorize(eCommerceConsts.Permissions.Orders.ReturnApprove)]
    public Task<OrderReturnDto> CloseAsync(Guid id) => _phieuTra.DongAsync(id);
}
