using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace eCommerce.ShippingHub.Carriers;

/// <summary>
/// <b>Hãng vận chuyển</b> (<c>ShpCarriers</c>, SRS §5.2) — DỮ LIỆU, không hard-code (BR-011). <c>TenantId = null</c> = dùng chung / 1 tenant.
/// 🚨 <c>IsEnabled = false</c> ⇒ fail-closed (E1). Token KHÔNG lưu ở DB (BR-015) — chỉ <see cref="ConfigKey"/> tra <c>ShippingHubOptions.Providers</c>.
/// Lát <c>W20-2c</c>: chỉ dữ liệu + bất biến khởi tạo.
/// </summary>
public class ShpCarrier : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public string ProviderCode { get; private set; } = default!;
    public string DisplayName { get; private set; } = default!;
    public bool IsEnabled { get; private set; }
    public CarrierAddressModel AddressModel { get; private set; }
    public string ConfigKey { get; private set; } = default!;

    protected ShpCarrier()
    {
    }

    public ShpCarrier(
        Guid id,
        Guid? tenantId,
        string providerCode,
        string displayName,
        CarrierAddressModel addressModel,
        string configKey,
        bool isEnabled = false) : base(id)
    {
        TenantId = tenantId;
        ProviderCode = ShippingHubGuard.Required(providerCode, nameof(providerCode), ShippingHubConsts.ProviderCodeMaxLength);
        DisplayName = ShippingHubGuard.Required(displayName, nameof(displayName), ShippingHubConsts.DisplayNameMaxLength);
        ConfigKey = ShippingHubGuard.Required(configKey, nameof(configKey), ShippingHubConsts.ConfigKeyMaxLength);
        AddressModel = ShippingHubGuard.DefinedEnum(addressModel, nameof(addressModel));
        IsEnabled = isEnabled;
    }
}
