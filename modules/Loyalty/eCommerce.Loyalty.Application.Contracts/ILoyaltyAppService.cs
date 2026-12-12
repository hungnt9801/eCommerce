using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace eCommerce.Loyalty;

/// <summary>
/// **App service điểm thưởng** (`LOY-001` §6.1, `LOY-001-arch` §3.4; lát `W31-2c`). Lượt ①: 5 method ĐỌC; lượt ②: 5 method GHI
/// (`Redeem`/`Void`/`Adjust`/`ApproveAdjustment`/`RejectAdjustment`) — method ghi là `virtual` ở hiện thực (audit log của Host).
///
/// 🔐 Hiện thực: `[Authorize]` ở **cấp class**, mỗi method `[Authorize(eCommerceConsts.Permissions.Loyalty.*)]`.
/// 📌 DTO **không** dùng enum của `Loyalty.Domain` (Contracts không tham chiếu Domain — arch §2): `EntryType`/`Status` là **chuỗi tên enum**.
/// 🚫 **Không** trả `debt` (`D-114` P13): `Customer.DebtBalance` là công nợ TIỀN, không phải nợ điểm.
/// </summary>
public interface ILoyaltyAppService : IApplicationService
{
    /// <summary>`GET balance` — `Loyalty.View`. `balance` = `Customer.Points` (qua `ICustomerDirectory`) + `expiringSoon`; khách không tồn tại ⇒ `0004`.</summary>
    Task<LoyaltyBalanceDto> GetBalanceAsync(Guid customerId);

    /// <summary>`GET ledger` — `Loyalty.View`. Nhật ký bút toán của một khách, `OccurredAtUtc` giảm dần (mặc định).</summary>
    Task<PagedResultDto<LoyaltyLedgerEntryDto>> GetLedgerAsync(GetLoyaltyLedgerInput input);

    /// <summary>`POST preview` — `Loyalty.View`. **Không** side effect: không ghi bút toán/lô/khoá/idempotency.</summary>
    Task<RedeemPreviewDto> PreviewAsync(PreviewRedeemDto input);

    /// <summary>`GET adjustments` — `Loyalty.Adjust`. Danh sách yêu cầu điều chỉnh (tab "Yêu cầu chờ duyệt"), **chỉ đọc** (`D-493`).</summary>
    Task<PagedResultDto<LoyaltyAdjustmentRequestDto>> GetAdjustmentsAsync(GetLoyaltyAdjustmentsInput input);

    /// <summary>`GET reconciliation` — `Loyalty.View`. `pointsFromDirectory` (sổ khách) so `pointsFromLots` (Σ lô, **gồm** lô hết hạn chưa quét); **chỉ đọc**.</summary>
    Task<LoyaltyReconciliationDto> GetReconciliationAsync(Guid? customerId);

    // ── Method GHI (lượt ②) ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// `POST redeem` — `Loyalty.Redeem`; header **bắt buộc** `Idempotency-Key` (thiếu ⇒ `0006`, BR-013). Kiểm theo **điểm** (`D-500`):
    /// `amount &lt;= 0` ⇒ `0003`, `&gt;` số dư khả dụng ⇒ `0001`, không rule hiệu lực ⇒ `0002`. **Không** mở `/api/v1` (bên gọi là hệ thống).
    /// </summary>
    Task<LoyaltyRedemptionDto> RedeemAsync(RedeemPointsDto input);

    /// <summary>`POST …/void` — `Loyalty.Redeem`. `Applied → Voided`, hoàn lô theo `Consumption`; `Voided`/`Rejected` ⇒ `0010`. UoW riêng (`D-164`).</summary>
    Task<LoyaltyRedemptionDto> VoidAsync(Guid id, VoidRedeemDto input);

    /// <summary>`POST adjust` — `Loyalty.Adjust`. Tạo yêu cầu; ngưỡng Setting **trống** ⇒ luôn `PendingApproval` (fail-closed); thiếu `reason`/`ticketId` ⇒ `0017`.</summary>
    Task<LoyaltyAdjustmentRequestDto> AdjustAsync(AdjustPointsDto input);

    /// <summary>`POST adjustments/{id}/approve` — `Loyalty.Adjust.Approve`. `PendingApproval → Approved → Applied`, ghi **đúng một** `Adjust` (`D-494` cho ca trừ không còn điểm); sai trạng thái ⇒ `0016`.</summary>
    Task<LoyaltyAdjustmentRequestDto> ApproveAdjustmentAsync(Guid id);

    /// <summary>`POST adjustments/{id}/reject` — `Loyalty.Adjust.Approve`. `PendingApproval → Rejected` (cuối); sai trạng thái ⇒ `0016`; thiếu lý do ⇒ `0017`.</summary>
    Task<LoyaltyAdjustmentRequestDto> RejectAdjustmentAsync(Guid id, RejectAdjustmentDto input);
}
