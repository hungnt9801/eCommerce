using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace eCommerce.Loyalty;

/// <summary>
/// **Lô tiêu điểm** (`LoyRedemptions`, `D4`: ghi nợ NGAY, hoàn lại bằng `Void`). Máy trạng thái (SRS §3):
/// `Pending → Applied | Rejected`, `Applied → Voided`; `Rejected`/`Voided` là **trạng thái hấp thụ**;
/// `Applied → Expired` **bị cấm**. Mọi chuyển sai **NÉM** `0010` (`BR-011`, quy ước #11) — không nuốt, không `false`.
/// </summary>
public class LoyaltyRedemption : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid AccountId { get; private set; }
    public Guid CustomerId { get; private set; }
    public decimal Amount { get; private set; }
    public LoyaltyRedemptionStatus Status { get; private set; }

    /// <summary>Khoá do **bên gọi** truyền (Sales/Pos) — unique theo tenant, thiếu ⇒ `0006`.</summary>
    public string IdempotencyKey { get; private set; } = default!;

    public Guid? OrderId { get; private set; }
    public Guid? RetailBillId { get; private set; }

    /// <summary>Thời điểm tạo/áp dụng (cột `timestamptz` không null theo SRS §5.2) — làm mới khi `Applied`.</summary>
    public DateTime AppliedAtUtc { get; private set; }

    public DateTime? VoidedAtUtc { get; private set; }

    /// <summary>Dấu *"đã chứng minh đơn tồn tại"* (`D-164`) — job mồ côi không quét lại.</summary>
    public DateTime? OrphanCheckedAtUtc { get; private set; }

    public decimal BalanceAfter { get; private set; }
    public string? VoidReason { get; private set; }
    public byte[]? RowVersion { get; private set; }

    protected LoyaltyRedemption()
    {
    }

    /// <summary>
    /// `[*] → Pending` (SRS §3 hàng 1): khoá idempotency thiếu ⇒ **NÉM** `0006`; số điểm `&lt;= 0` ⇒ `0003`;
    /// tài khoản không `Active` ⇒ `0009`; một chứng từ nguồn (đơn **hoặc** hoá đơn POS, không cả hai —
    /// `CK_LoyRedemptions_MotNguon`).
    /// </summary>
    public static LoyaltyRedemption Begin(
        Guid id,
        LoyaltyAccount account,
        decimal amount,
        string idempotencyKey,
        Guid? orderId,
        Guid? retailBillId,
        DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            throw new BusinessException(LoyaltyErrorCodes.MissingIdempotencyKey);
        if (idempotencyKey.Length > LoyaltyConsts.IdempotencyKeyToiDa)
            throw new ArgumentException("IdempotencyKey tối đa 256 ký tự.", nameof(idempotencyKey));
        account.EnsureCanTransact();
        if (amount <= 0m)
            throw new BusinessException(LoyaltyErrorCodes.InvalidRedeemAmount).WithData("amount", amount);
        if (orderId is not null && retailBillId is not null)
            throw new ArgumentException("Một lô tiêu chỉ gắn một nguồn: OrderId hoặc RetailBillId.");

        return new LoyaltyRedemption
        {
            Id = id,
            TenantId = account.TenantId,
            AccountId = account.Id,
            CustomerId = account.CustomerId,
            Amount = amount,
            Status = LoyaltyRedemptionStatus.Pending,
            IdempotencyKey = idempotencyKey,
            OrderId = orderId,
            RetailBillId = retailBillId,
            AppliedAtUtc = nowUtc
        };
    }

    /// <summary>`Pending → Applied` (cổng đã ghi `ICustomerLedger` + phân bổ lô). Sai nguồn ⇒ **NÉM** `0010`.</summary>
    public void MarkApplied(decimal balanceAfter, DateTime nowUtc)
    {
        EnsureFrom(LoyaltyRedemptionStatus.Pending, LoyaltyRedemptionStatus.Applied);
        if (balanceAfter < 0m)
            throw new BusinessException(LoyaltyErrorCodes.BalanceMismatch).WithData("balanceAfter", balanceAfter);
        Status = LoyaltyRedemptionStatus.Applied;
        BalanceAfter = balanceAfter;
        AppliedAtUtc = nowUtc;
    }

    /// <summary>`Pending → Rejected` (số dư không đủ / tài khoản khoá). Sai nguồn ⇒ **NÉM** `0010`.</summary>
    public void MarkRejected()
    {
        EnsureFrom(LoyaltyRedemptionStatus.Pending, LoyaltyRedemptionStatus.Rejected);
        Status = LoyaltyRedemptionStatus.Rejected;
    }

    /// <summary>
    /// `Applied → Voided` (SRS §3 hàng 4): cần lý do (`Void`/`OrphanReconcile`) — thiếu ⇒ **NÉM** `0008`;
    /// trạng thái ≠ `Applied` ⇒ **NÉM** `0010`.
    /// </summary>
    public void MarkVoided(string reason, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new BusinessException(LoyaltyErrorCodes.MissingReference).WithData("field", nameof(reason));
        EnsureFrom(LoyaltyRedemptionStatus.Applied, LoyaltyRedemptionStatus.Voided);
        Status = LoyaltyRedemptionStatus.Voided;
        VoidReason = reason;
        VoidedAtUtc = nowUtc;
    }

    /// <summary>
    /// `Applied → Expired` (SRS §3 hàng 5): **điểm đã tiêu không hết hạn** — luôn **NÉM** `0010` (lỗi lập trình nghiêm trọng).
    /// Method tồn tại để **mọi** đường đi tới chuyển này đều lộ lỗi thay vì no-op.
    /// </summary>
    public void MarkExpired()
        => throw SaiChuyen("Expired");

    /// <summary>Đánh dấu đã chứng minh đơn tồn tại (`D-164`). Chỉ cho `Applied` có `OrderId`; ngược lại ⇒ **NÉM** `0010`.</summary>
    public void MarkOrphanChecked(DateTime nowUtc)
    {
        if (Status != LoyaltyRedemptionStatus.Applied || OrderId is null)
            throw SaiChuyen("OrphanChecked");
        OrphanCheckedAtUtc = nowUtc;
    }

    private void EnsureFrom(LoyaltyRedemptionStatus expected, LoyaltyRedemptionStatus to)
    {
        // `Voided`/`Rejected` là trạng thái hấp thụ: không nằm trong tập nguồn hợp lệ của bất kỳ chuyển nào ⇒ NÉM.
        if (Status != expected)
            throw SaiChuyen(to.ToString());
    }

    private BusinessException SaiChuyen(string to)
        => new BusinessException(LoyaltyErrorCodes.InvalidRedemptionTransition)
            .WithData("from", Status.ToString())
            .WithData("to", to);
}
