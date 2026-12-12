using eCommerce.HttpApi.Dtos;
using eCommerce.Loyalty;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Uow;

namespace eCommerce.HttpApi.Controllers;

/// <summary>
/// **`LOY-001` / `W31-2c` lượt ①+②** — bề mặt `/api/v1/loyalty/**` (**5 route ĐỌC** + **3 route GHI điều chỉnh**) cho màn Web Admin điểm thưởng (SRS §10, bề mặt 2).
///
/// 🔐 Class `[Authorize]` (không policy — khuôn `AddressNormalizationController`, `D-471`); **mỗi** action `[Authorize(<quyền của method app service
/// cùng tên>)]`: `balance`/`ledger`/`preview`/`reconciliation` ⇒ `Loyalty.View`; `adjustments` (đọc) + `adjust` ⇒ `Loyalty.Adjust`;
/// `approve`/`reject` ⇒ `Loyalty.Adjust.Approve`.
/// 🚫 **Không** mở `redeem`/`void` ở v1 (bên gọi là hệ thống — arch §3.4): chỉ có ở route ABP conventional `/api/app/loyalty/**`.
/// 🚨 Mọi đường đọc/ghi đi qua app service — controller **không** đụng repository/`DbContext`; lỗi nghiệp vụ do Host map HTTP
/// (`eCommerceHttpApiHostModule` khối `AbpExceptionHttpStatusCodeOptions`), controller **không** tự map.
/// 📌 Trả `ApiPage&lt;T&gt;` (`Items`/`Total`/`Page`/`PageSize`) — không phải `PagedResultDto` của ABP. Giữ nguyên route auto `/api/app/loyalty/**`.
/// </summary>
[ApiController]
[Route("api/v1/loyalty")]
[Authorize]
public class LoyaltyController : AbpControllerBase
{
    private readonly ILoyaltyAppService _loyalty;

    public LoyaltyController(ILoyaltyAppService loyalty)
        => _loyalty = loyalty;

    /// <summary>Điểm tích luỹ (`Customer.Points`) + `expiringSoon` của một khách; **không** có `debt` (`D-114` P13). Khách không tồn tại ⇒ `0004`. 🔐 `Loyalty.View`.</summary>
    [HttpGet("balance")]
    [Authorize(eCommerceConsts.Permissions.Loyalty.View)]
    public Task<LoyaltyBalanceDto> GetBalanceAsync([FromQuery] Guid customerId)
        => _loyalty.GetBalanceAsync(customerId);

    /// <summary>Nhật ký bút toán của một khách, `OccurredAtUtc` giảm dần (mặc định). 🔐 `Loyalty.View`.</summary>
    [HttpGet("ledger")]
    [Authorize(eCommerceConsts.Permissions.Loyalty.View)]
    public async Task<ApiPage<LoyaltyLedgerEntryDto>> GetLedgerAsync([FromQuery] LoyaltyLedgerQuery input)
    {
        var (page, pageSize, skipCount, maxResultCount) = LoyaltyApiPaging.ChuanHoa(input.Page, input.PageSize);

        var result = await _loyalty.GetLedgerAsync(new GetLoyaltyLedgerInput
        {
            CustomerId = input.CustomerId,
            Sorting = string.IsNullOrWhiteSpace(input.Sort) ? null : input.Sort,
            SkipCount = skipCount,
            MaxResultCount = maxResultCount
        });

        return new ApiPage<LoyaltyLedgerEntryDto>(result.Items, result.TotalCount, page, pageSize);
    }

    /// <summary>Xem trước số điểm dùng được cho checkout — **không** side effect. 🔐 `Loyalty.View`.</summary>
    [HttpPost("preview")]
    [Authorize(eCommerceConsts.Permissions.Loyalty.View)]
    public Task<RedeemPreviewDto> PreviewAsync([FromBody] PreviewRedeemDto input)
        => _loyalty.PreviewAsync(input);

    /// <summary>Danh sách yêu cầu điều chỉnh điểm (tab "Yêu cầu chờ duyệt") — **chỉ đọc**. 🔐 `Loyalty.Adjust`.</summary>
    [HttpGet("adjustments")]
    [Authorize(eCommerceConsts.Permissions.Loyalty.Adjust)]
    public async Task<ApiPage<LoyaltyAdjustmentRequestDto>> GetAdjustmentsAsync([FromQuery] LoyaltyAdjustmentsQuery input)
    {
        var (page, pageSize, skipCount, maxResultCount) = LoyaltyApiPaging.ChuanHoa(input.Page, input.PageSize);

        var result = await _loyalty.GetAdjustmentsAsync(new GetLoyaltyAdjustmentsInput
        {
            Status = string.IsNullOrWhiteSpace(input.Status) ? null : input.Status,
            CustomerId = input.CustomerId,
            Sorting = string.IsNullOrWhiteSpace(input.Sort) ? null : input.Sort,
            SkipCount = skipCount,
            MaxResultCount = maxResultCount
        });

        return new ApiPage<LoyaltyAdjustmentRequestDto>(result.Items, result.TotalCount, page, pageSize);
    }

    /// <summary>
    /// Tạo yêu cầu điều chỉnh điểm. Thiếu `reason`/`ticketId` ⇒ `0017`; ngưỡng Setting trống ⇒ luôn `PendingApproval`; cùng `ticketId` + cùng nội dung ⇒ trả yêu cầu cũ
    /// (khác nội dung ⇒ `eCommerce:Messaging:0001`/409). 🔐 `Loyalty.Adjust`.
    /// </summary>
    [HttpPost("adjust")]
    [Authorize(eCommerceConsts.Permissions.Loyalty.Adjust)]
    // 🚨 PHẢI cùng thuộc tính với `LoyaltyAppService.AdjustAsync` (`D-503` Q3; `TC-58`): UoW ambient do bộ lọc MVC mở cho `POST` mặc định LÀ transactional và có
    // TRƯỚC interceptor app service (interceptor chỉ "tham gia") ⇒ thiếu dòng này, bản ghi chống trùng của guard không commit sớm và 2 request song song không thấy nhau.
    [UnitOfWork(isTransactional: false)]
    public Task<LoyaltyAdjustmentRequestDto> AdjustAsync([FromBody] AdjustPointsDto input)
        => _loyalty.AdjustAsync(input);

    /// <summary>Duyệt yêu cầu: `PendingApproval → Approved → Applied`, ghi đúng một `Adjust` (`D-494` cho ca trừ không còn điểm). Sai trạng thái ⇒ `0016`. 🔐 `Loyalty.Adjust.Approve`.</summary>
    [HttpPost("adjustments/{id:guid}/approve")]
    [Authorize(eCommerceConsts.Permissions.Loyalty.AdjustApprove)]
    public Task<LoyaltyAdjustmentRequestDto> ApproveAdjustmentAsync(Guid id)
        => _loyalty.ApproveAdjustmentAsync(id);

    /// <summary>Từ chối yêu cầu (`Rejected` là trạng thái cuối). Sai trạng thái ⇒ `0016`; thiếu lý do ⇒ `0017`. 🔐 `Loyalty.Adjust.Approve`.</summary>
    [HttpPost("adjustments/{id:guid}/reject")]
    [Authorize(eCommerceConsts.Permissions.Loyalty.AdjustApprove)]
    public Task<LoyaltyAdjustmentRequestDto> RejectAdjustmentAsync(Guid id, [FromBody] RejectAdjustmentDto input)
        => _loyalty.RejectAdjustmentAsync(id, input);

    /// <summary>Đối soát `pointsFromDirectory` ↔ `pointsFromLots` (gồm lô hết hạn chưa quét) — **chỉ đọc**. 🔐 `Loyalty.View`.</summary>
    [HttpGet("reconciliation")]
    [Authorize(eCommerceConsts.Permissions.Loyalty.View)]
    public Task<LoyaltyReconciliationDto> GetReconciliationAsync([FromQuery] Guid? customerId)
        => _loyalty.GetReconciliationAsync(customerId);
}
