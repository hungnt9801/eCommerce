using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace eCommerce.Loyalty;

/// <summary>
/// **Yêu cầu điều chỉnh điểm có duyệt** (`LoyAdjustmentRequests`, `D-114` P1, `BR-024`). Chỉ `Applied` ghi **đúng một**
/// bút toán `Adjust` (ngoại lệ `D-494`: `Adjust (−)` mà `DiemDaDao = 0` vẫn `Approved → Applied`, 0 bút toán — việc ghi là
/// của tầng app). Mọi chuyển sai **NÉM** `0016`; thiếu `reason`/`ticketId` ⇒ `0017` (fail-closed).
/// </summary>
public class LoyaltyAdjustmentRequest : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid AccountId { get; private set; }
    public Guid CustomerId { get; private set; }

    /// <summary>Có dấu (`+` cộng / `−` trừ), `&lt;&gt; 0`.</summary>
    public decimal Amount { get; private set; }

    public string Reason { get; private set; } = default!;
    public string TicketId { get; private set; } = default!;
    public LoyaltyAdjustmentStatus Status { get; private set; }
    public Guid RequestedBy { get; private set; }
    public Guid? DecidedBy { get; private set; }
    public DateTime RequestedAtUtc { get; private set; }
    public DateTime? DecidedAtUtc { get; private set; }
    public DateTime? AppliedAtUtc { get; private set; }
    public byte[]? RowVersion { get; private set; }

    protected LoyaltyAdjustmentRequest()
    {
    }

    /// <summary>
    /// `[*] → PendingApproval | Applied` (SRS §3): ngưỡng **trống** (<c>null</c>) ⇒ **luôn** chờ duyệt (fail-closed, `TC-40`);
    /// `|amount| &gt; ngưỡng` ⇒ chờ duyệt (`TC-38`); `|amount| &lt;= ngưỡng` ⇒ `Applied` ngay (tầng app ghi bút toán).
    /// </summary>
    public static LoyaltyAdjustmentRequest Create(
        Guid id,
        LoyaltyAccount account,
        decimal amount,
        string reason,
        string ticketId,
        Guid requestedBy,
        decimal? approvalThreshold,
        DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(reason) || string.IsNullOrWhiteSpace(ticketId))
            throw new BusinessException(LoyaltyErrorCodes.AdjustmentMissingReason);
        if (reason.Length > LoyaltyConsts.ReasonToiDa || ticketId.Length > LoyaltyConsts.TicketIdToiDa)
            throw new ArgumentException("Reason tối đa 512, TicketId tối đa 64 ký tự.");
        if (!(amount > 0m || amount < 0m))
            throw new BusinessException(LoyaltyErrorCodes.InvalidLedgerSign).WithData("amount", amount);

        var mag = Math.Abs(amount);
        var tuDong = approvalThreshold is { } nguong && mag <= nguong;

        var r = new LoyaltyAdjustmentRequest
        {
            Id = id,
            TenantId = account.TenantId,
            AccountId = account.Id,
            CustomerId = account.CustomerId,
            Amount = amount,
            Reason = reason,
            TicketId = ticketId,
            RequestedBy = requestedBy,
            RequestedAtUtc = nowUtc,
            Status = tuDong ? LoyaltyAdjustmentStatus.Applied : LoyaltyAdjustmentStatus.PendingApproval
        };
        if (tuDong)
            r.AppliedAtUtc = nowUtc;
        return r;
    }

    /// <summary>
    /// `PendingApproval → Approved`. Setting `Loyalty:AdjustApprovalRequireDifferentUser` bật ⇒ người duyệt ≠ người tạo,
    /// vi phạm ⇒ **NÉM** `0016`. Duyệt lại / sai nguồn ⇒ **NÉM** `0016`.
    /// </summary>
    public void Approve(Guid approverId, bool requireDifferentUser, DateTime nowUtc)
    {
        EnsureFrom(LoyaltyAdjustmentStatus.PendingApproval, LoyaltyAdjustmentStatus.Approved);
        if (requireDifferentUser && approverId == RequestedBy)
            throw SaiChuyen(LoyaltyAdjustmentStatus.Approved);
        Status = LoyaltyAdjustmentStatus.Approved;
        DecidedBy = approverId;
        DecidedAtUtc = nowUtc;
    }

    /// <summary>`PendingApproval → Rejected` (cùng guard người duyệt như <see cref="Approve"/>).</summary>
    public void Reject(Guid approverId, bool requireDifferentUser, DateTime nowUtc)
    {
        EnsureFrom(LoyaltyAdjustmentStatus.PendingApproval, LoyaltyAdjustmentStatus.Rejected);
        if (requireDifferentUser && approverId == RequestedBy)
            throw SaiChuyen(LoyaltyAdjustmentStatus.Rejected);
        Status = LoyaltyAdjustmentStatus.Rejected;
        DecidedBy = approverId;
        DecidedAtUtc = nowUtc;
    }

    /// <summary>`Approved → Applied` — gọi **sau** khi tầng app ghi đúng một bút toán `Adjust` (hoặc 0 bút toán theo `D-494`). Chuyển từ trạng thái khác ⇒ **NÉM** `0016`.</summary>
    public void MarkApplied(DateTime nowUtc)
    {
        EnsureFrom(LoyaltyAdjustmentStatus.Approved, LoyaltyAdjustmentStatus.Applied);
        Status = LoyaltyAdjustmentStatus.Applied;
        AppliedAtUtc = nowUtc;
    }

    /// <summary>`PendingApproval`/`Approved → Cancelled` (người tạo hoặc Admin — kiểm quyền ở tầng app), cần lý do; sai ⇒ **NÉM** `0016`.</summary>
    public void Cancel(string reason, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(reason)
            || (Status != LoyaltyAdjustmentStatus.PendingApproval && Status != LoyaltyAdjustmentStatus.Approved))
            throw SaiChuyen(LoyaltyAdjustmentStatus.Cancelled);
        Status = LoyaltyAdjustmentStatus.Cancelled;
        DecidedAtUtc = nowUtc;
    }

    private void EnsureFrom(LoyaltyAdjustmentStatus expected, LoyaltyAdjustmentStatus to)
    {
        // Applied/Rejected/Cancelled là trạng thái hấp thụ — không thuộc tập nguồn của chuyển nào ⇒ NÉM.
        if (Status != expected)
            throw SaiChuyen(to);
    }

    private BusinessException SaiChuyen(LoyaltyAdjustmentStatus to)
        => new BusinessException(LoyaltyErrorCodes.InvalidAdjustmentTransition)
            .WithData("from", Status.ToString())
            .WithData("to", to.ToString());
}
