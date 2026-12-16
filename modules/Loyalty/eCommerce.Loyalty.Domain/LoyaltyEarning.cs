using Volo.Abp;

namespace eCommerce.Loyalty;

/// <summary>Một sự kiện cộng điểm: **đúng 1** bút toán `Earn`/`Adjust (+)` + **đúng 1** lô (`§8.1 #4`).</summary>
public sealed record LoyaltyEarning(LoyaltyPointLedgerEntry Entry, LoyaltyPointCreditLot Lot);

/// <summary>Dựng cặp bút toán + lô cho sự kiện cộng điểm (thuần — id/đồng hồ do người gọi truyền).</summary>
public static class LoyaltyEarningFactory
{
    /// <summary>
    /// Cộng điểm: tài khoản không `Active` ⇒ **NÉM** `0009` (`TC-08`). `points &lt;= 0` ⇒ trả <c>null</c> — **0** bút toán,
    /// **0** lô (`CK_..._Sign` `Earn &gt; 0`; `D-494`) — người gọi **vẫn** gọi sổ khách đúng 1 lần. Ngược lại: lô có
    /// `ExpiresAtUtc = rule.ComputeExpiry(...)` (NULL = không hết hạn, `BR-020`).
    /// </summary>
    public static LoyaltyEarning? Earn(
        LoyaltyAccount account,
        LoyaltyProgramRule rule,
        decimal points,
        decimal balanceAfter,
        string referenceType,
        string referenceId,
        Guid entryId,
        Guid lotId,
        DateTime nowUtc,
        LoyaltyLedgerEntryType entryType = LoyaltyLedgerEntryType.Earn)
    {
        account.EnsureCanTransact();
        if (entryType != LoyaltyLedgerEntryType.Earn && entryType != LoyaltyLedgerEntryType.Adjust)
            throw new BusinessException(LoyaltyErrorCodes.InvalidLedgerSign).WithData("entryType", entryType.ToString());
        if (points <= 0m)
            return null;

        var entry = LoyaltyPointLedgerEntry.Create(
            entryId, account.TenantId, account.Id, account.CustomerId, entryType, points, balanceAfter,
            referenceType, referenceId, rule.Id, nowUtc);
        var lot = new LoyaltyPointCreditLot(
            lotId, account.TenantId, account.Id, entry.Id, points, nowUtc, rule.ComputeExpiry(nowUtc));
        return new LoyaltyEarning(entry, lot);
    }
}
