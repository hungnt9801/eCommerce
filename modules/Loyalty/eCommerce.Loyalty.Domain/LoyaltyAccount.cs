using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace eCommerce.Loyalty;

/// <summary>
/// **Tài khoản điểm** (`LoyAccounts`) — chỉ **đăng ký + trạng thái**; **KHÔNG** cột `Balance`/`Debt`
/// (số điểm duy nhất là `Customer.Points`, `D-45` ①). Mọi chuyển trạng thái sai **NÉM** (`BR-011`).
/// </summary>
public class LoyaltyAccount : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid CustomerId { get; private set; }
    public LoyaltyAccountStatus Status { get; private set; }

    /// <summary>`xmin` (arch §4) — chỉ bảo vệ trạng thái/đăng ký, **không** giữ số dư (D6).</summary>
    public byte[]? RowVersion { get; private set; }

    protected LoyaltyAccount()
    {
    }

    public LoyaltyAccount(Guid id, Guid? tenantId, Guid customerId) : base(id)
    {
        if (customerId == Guid.Empty)
            throw new BusinessException(LoyaltyErrorCodes.MissingReference).WithData("field", nameof(customerId));
        TenantId = tenantId;
        CustomerId = customerId;
        Status = LoyaltyAccountStatus.Active;
    }

    /// <summary>
    /// Guard **cộng và tiêu**: `Suspended`/`Closed` ⇒ **NÉM** `0009` — **cấm** im lặng bỏ qua (SRS §3, hàng 5).
    /// </summary>
    public void EnsureCanTransact()
    {
        if (Status != LoyaltyAccountStatus.Active)
            throw new BusinessException(LoyaltyErrorCodes.AccountNotActive).WithData("status", Status.ToString());
    }

    /// <summary>`Active → Suspended` (cần lý do). Sai nguồn/thiếu lý do ⇒ **NÉM** `0011`.</summary>
    public void Suspend(string reason)
        => Transition(LoyaltyAccountStatus.Active, LoyaltyAccountStatus.Suspended, reason);

    /// <summary>`Suspended → Active` (cần lý do). Sai nguồn/thiếu lý do ⇒ **NÉM** `0011`.</summary>
    public void Reactivate(string reason)
        => Transition(LoyaltyAccountStatus.Suspended, LoyaltyAccountStatus.Active, reason);

    /// <summary>
    /// `Active`/`Suspended → Closed`: chỉ khi **không còn điểm chưa dùng** (`Σ RemainingAmount &lt;= 0`) **và** không có
    /// yêu cầu điều chỉnh đang chờ ⇒ ngược lại **NÉM** `0012`. `Closed → …` là trạng thái hấp thụ ⇒ **NÉM** `0011`.
    /// </summary>
    public void Close(decimal unusedPoints, bool hasPendingAdjustment)
    {
        if (Status == LoyaltyAccountStatus.Closed)
            throw SaiChuyen(LoyaltyAccountStatus.Closed);
        if (unusedPoints > 0m || hasPendingAdjustment)
            throw new BusinessException(LoyaltyErrorCodes.AccountHasUnusedPoints)
                .WithData("unused", unusedPoints);
        Status = LoyaltyAccountStatus.Closed;
    }

    private void Transition(LoyaltyAccountStatus from, LoyaltyAccountStatus to, string reason)
    {
        if (Status != from || string.IsNullOrWhiteSpace(reason))
            throw SaiChuyen(to);
        Status = to;
    }

    private BusinessException SaiChuyen(LoyaltyAccountStatus to)
        => new BusinessException(LoyaltyErrorCodes.InvalidAccountTransition)
            .WithData("from", Status.ToString())
            .WithData("to", to.ToString());
}
