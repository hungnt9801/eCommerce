using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace eCommerce.Loyalty;

/// <summary>
/// **Lô điểm** (`LoyCreditLots`, `D3`) — sổ **phụ hạn dùng** để biết *lô nào bị tiêu / lô nào hết hạn*; **không** phải
/// nguồn số dư (`D-45` ①). Mọi nguồn **tăng** điểm tạo lô; mọi nguồn **giảm** điểm giảm lô (`D-167`/`D-168`).
/// `ExpiresAtUtc` NULL = không hết hạn (`BR-020`). `xmin` làm token đồng thời ở lát `W31-2a-2` (cột bóng).
/// </summary>
public class LoyaltyPointCreditLot : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid AccountId { get; private set; }

    /// <summary>Bút toán `Earn`/`Adjust (+)` sinh lô — unique: 1 sự kiện cộng ⇒ đúng 1 lô.</summary>
    public Guid SourceLedgerEntryId { get; private set; }

    public decimal OriginalAmount { get; private set; }
    public decimal RemainingAmount { get; private set; }
    public DateTime EarnedAtUtc { get; private set; }
    public DateTime? ExpiresAtUtc { get; private set; }

    protected LoyaltyPointCreditLot()
    {
    }

    public LoyaltyPointCreditLot(
        Guid id,
        Guid? tenantId,
        Guid accountId,
        Guid sourceLedgerEntryId,
        decimal originalAmount,
        DateTime earnedAtUtc,
        DateTime? expiresAtUtc) : base(id)
    {
        // CK_LoyCreditLots_Amount: OriginalAmount > 0 (điểm <= 0 KHÔNG sinh lô — D-494).
        if (originalAmount <= 0m)
            throw new BusinessException(LoyaltyErrorCodes.InvalidLedgerSign).WithData("originalAmount", originalAmount);
        if (expiresAtUtc is { } han && han <= earnedAtUtc)
            throw new ArgumentException("ExpiresAtUtc phải sau EarnedAtUtc.", nameof(expiresAtUtc));

        TenantId = tenantId;
        AccountId = accountId;
        SourceLedgerEntryId = sourceLedgerEntryId;
        OriginalAmount = originalAmount;
        RemainingAmount = originalAmount;
        EarnedAtUtc = earnedAtUtc;
        ExpiresAtUtc = expiresAtUtc;
    }

    /// <summary>Lô đã quá hạn tại <paramref name="nowUtc"/> (`ExpiresAtUtc &lt;= now`); NULL = không bao giờ.</summary>
    public bool IsExpiredAt(DateTime nowUtc) => ExpiresAtUtc is { } han && han <= nowUtc;

    /// <summary>Trừ <paramref name="amount"/> khỏi `RemainingAmount` (tiêu / giảm lô). Không bao giờ âm — vượt ⇒ lỗi lập trình.</summary>
    internal void Reduce(decimal amount)
    {
        if (amount <= 0m || amount > RemainingAmount)
            throw new InvalidOperationException($"Giảm lô {Id} không hợp lệ: {amount} (còn {RemainingAmount}).");
        RemainingAmount -= amount;
    }

    /// <summary>
    /// Hoàn <paramref name="amount"/> về **đúng lô đã tiêu** (`VoidRedeem`, `BR-016`) — giữ `ExpiresAtUtc` gốc;
    /// không vượt `OriginalAmount`.
    /// </summary>
    public void Restore(decimal amount)
    {
        if (amount <= 0m || RemainingAmount + amount > OriginalAmount)
            throw new InvalidOperationException($"Hoàn lô {Id} không hợp lệ: {amount} (còn {RemainingAmount}/{OriginalAmount}).");
        RemainingAmount += amount;
    }

    /// <summary>
    /// Hết hạn: chỉ khi `ExpiresAtUtc &lt;= now`; trả số điểm **thực** bị thu (để ghi bút toán `Expire`) và đưa lô về `0`.
    /// Lô chưa hết hạn/không có hạn ⇒ trả `0`, **không** đổi.
    /// </summary>
    public decimal ExpireRemaining(DateTime nowUtc)
    {
        if (!IsExpiredAt(nowUtc) || RemainingAmount <= 0m)
            return 0m;
        var thu = RemainingAmount;
        RemainingAmount = 0m;
        return thu;
    }
}
