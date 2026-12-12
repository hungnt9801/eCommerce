using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace eCommerce.Loyalty;

/// <summary>
/// **Lô nào bị lô tiêu nào tiêu** (`LoyConsumptions`) — unique `(RedemptionId, CreditLotId)`, `Amount &gt; 0`.
/// Dùng để `VoidRedeem` hoàn **đúng các lô** (`BR-016`).
/// </summary>
public class LoyaltyPointConsumption : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid RedemptionId { get; private set; }
    public Guid CreditLotId { get; private set; }
    public decimal Amount { get; private set; }

    protected LoyaltyPointConsumption()
    {
    }

    public LoyaltyPointConsumption(Guid id, Guid? tenantId, Guid redemptionId, Guid creditLotId, decimal amount) : base(id)
    {
        if (amount <= 0m)
            throw new BusinessException(LoyaltyErrorCodes.InvalidRedeemAmount).WithData("amount", amount);
        TenantId = tenantId;
        RedemptionId = redemptionId;
        CreditLotId = creditLotId;
        Amount = amount;
    }
}
