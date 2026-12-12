using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace eCommerce.Loyalty;

/// <summary>
/// **App service điểm thưởng — CHỈ CÁC METHOD ĐỌC** (`LOY-001` §6.1, `LOY-001-arch` §3.4; lát `W31-2c` lượt ①). Method **ghi**
/// (`Redeem`/`Void`/`Adjust`/`Approve`/`Reject`) khai ở lượt ② cùng hiện thực — **không** khai trước (không stub).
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
}
