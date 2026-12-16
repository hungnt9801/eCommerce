using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace eCommerce.ShippingHub.Carriers;

/// <summary>
/// <b>Dịch vụ của hãng</b> (<c>ShpShippingServices</c>, SRS §5.2) — đồng bộ từ hãng; không seed (Q2). Khung hiệu lực <c>EffectiveFrom/To</c>
/// (cấm sửa đè bản ghi đang hiệu lực — luật ở lát <c>W20-2g</c>). <c>CarrierId</c> là FK <b>trong</b> module (Restrict).
/// </summary>
public class ShpShippingService : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid CarrierId { get; private set; }
    public string ProviderServiceId { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public bool IsEnabled { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public DateOnly? EffectiveTo { get; private set; }

    protected ShpShippingService()
    {
    }

    public ShpShippingService(
        Guid id,
        Guid? tenantId,
        Guid carrierId,
        string providerServiceId,
        string name,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo = null,
        bool isEnabled = true) : base(id)
    {
        if (carrierId == Guid.Empty)
            throw new ArgumentException("CarrierId bắt buộc.", nameof(carrierId));
        ShippingHubGuard.EffectiveWindow(effectiveFrom, effectiveTo);

        TenantId = tenantId;
        CarrierId = carrierId;
        ProviderServiceId = ShippingHubGuard.Required(providerServiceId, nameof(providerServiceId), ShippingHubConsts.ProviderServiceIdMaxLength);
        Name = ShippingHubGuard.Required(name, nameof(name), ShippingHubConsts.ServiceNameMaxLength);
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        IsEnabled = isEnabled;
    }
}
