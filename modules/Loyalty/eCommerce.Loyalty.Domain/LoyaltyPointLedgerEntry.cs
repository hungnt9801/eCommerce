using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace eCommerce.Loyalty;

/// <summary>
/// **Nhật ký sự kiện điểm — APPEND-ONLY** (`LoyLedgerEntries`, `BR-004`, `D3`). **Không** phải nguồn số dư
/// (nguồn là `Customer.Points`); `BalanceAfter` chỉ là ảnh chụp để tra cứu.
///
/// 🔒 `CreationAuditedAggregateRoot` (không `IsDeleted`/`LastModification*`) + **0 setter public** + chỉ có factory
/// <see cref="Create"/> ⇒ **không có đường Update/Delete** ở domain; DB chặn thêm bằng trigger
/// `LoyLedgerEntries_AppendOnly` (lát `W31-2a-2`). Sửa sai bằng **bút toán đảo**, không sửa dòng.
/// </summary>
public class LoyaltyPointLedgerEntry : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid AccountId { get; private set; }
    public Guid CustomerId { get; private set; }
    public LoyaltyLedgerEntryType EntryType { get; private set; }

    /// <summary>Có dấu theo `EntryType` (xem <see cref="EnsureSign"/>). `numeric(18,2)`.</summary>
    public decimal AmountDelta { get; private set; }

    /// <summary>Ảnh chụp `Customer.Points` đọc lại **trong cùng UoW** sau khi cổng ghi — chỉ để tra cứu, **không** dùng để tính.</summary>
    public decimal BalanceAfter { get; private set; }

    public string ReferenceType { get; private set; } = default!;
    public string ReferenceId { get; private set; } = default!;
    public Guid? RuleId { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }
    public string? Note { get; private set; }

    protected LoyaltyPointLedgerEntry()
    {
    }

    public static LoyaltyPointLedgerEntry Create(
        Guid id,
        Guid? tenantId,
        Guid accountId,
        Guid customerId,
        LoyaltyLedgerEntryType entryType,
        decimal amountDelta,
        decimal balanceAfter,
        string referenceType,
        string referenceId,
        Guid? ruleId,
        DateTime occurredAtUtc,
        string? note = null)
    {
        EnsureSign(entryType, amountDelta);

        if (balanceAfter < 0m)
            throw new BusinessException(LoyaltyErrorCodes.BalanceMismatch).WithData("balanceAfter", balanceAfter);
        if (string.IsNullOrWhiteSpace(referenceType) || referenceType.Length > LoyaltyConsts.ReferenceTypeToiDa
            || string.IsNullOrWhiteSpace(referenceId) || referenceId.Length > LoyaltyConsts.ReferenceIdToiDa)
            throw new BusinessException(LoyaltyErrorCodes.MissingReference);
        if (note is { Length: > LoyaltyConsts.NoteToiDa })
            throw new ArgumentException("Note tối đa 512 ký tự.", nameof(note));

        return new LoyaltyPointLedgerEntry
        {
            Id = id,
            TenantId = tenantId,
            AccountId = accountId,
            CustomerId = customerId,
            EntryType = entryType,
            AmountDelta = amountDelta,
            BalanceAfter = balanceAfter,
            ReferenceType = referenceType,
            ReferenceId = referenceId,
            RuleId = ruleId,
            OccurredAtUtc = occurredAtUtc,
            Note = note
        };
    }

    /// <summary>
    /// Bảng guard dấu (SRS §3, khớp `CK_LoyLedgerEntries_Sign`): `Earn`/`VoidRedeem` `&gt; 0`; `Redeem`/`Expire` `&lt; 0`;
    /// `Reversal` `&lt;= 0` (chỉ ca kẹp `0` ghi đúng `0` — `D-167`); `Adjust` `&lt;&gt; 0`. Sai ⇒ **NÉM** `0013`.
    /// </summary>
    public static void EnsureSign(LoyaltyLedgerEntryType entryType, decimal amountDelta)
    {
        var hopLe = entryType switch
        {
            LoyaltyLedgerEntryType.Earn => amountDelta > 0m,
            LoyaltyLedgerEntryType.VoidRedeem => amountDelta > 0m,
            LoyaltyLedgerEntryType.Redeem => amountDelta < 0m,
            LoyaltyLedgerEntryType.Expire => amountDelta < 0m,
            LoyaltyLedgerEntryType.Reversal => amountDelta <= 0m,
            LoyaltyLedgerEntryType.Adjust => amountDelta > 0m || amountDelta < 0m,
            _ => false
        };

        if (!hopLe)
            throw new BusinessException(LoyaltyErrorCodes.InvalidLedgerSign)
                .WithData("entryType", entryType.ToString())
                .WithData("amountDelta", amountDelta);
    }

    /// <summary>`BalanceAfter` phải khớp `Customer.Points` đọc lại; lệch ⇒ **NÉM** `0014` (lỗi lập trình, không phải lỗi dữ liệu người dùng).</summary>
    public static void EnsureBalanceMatches(decimal balanceAfter, decimal customerPointsReRead)
    {
        if (balanceAfter < customerPointsReRead || balanceAfter > customerPointsReRead)
            throw new BusinessException(LoyaltyErrorCodes.BalanceMismatch)
                .WithData("balanceAfter", balanceAfter)
                .WithData("customerPoints", customerPointsReRead);
    }
}
