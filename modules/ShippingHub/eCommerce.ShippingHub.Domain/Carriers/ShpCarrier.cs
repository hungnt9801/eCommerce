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

    /// <summary>
    /// Đổi cấu hình (<c>UpsertCarrierAsync</c>, lát <c>W20-2g</c>): tên hiển thị (<c>null</c> = giữ), bật/tắt, mô hình địa chỉ. <c>ProviderCode</c>/<c>ConfigKey</c> BẤT BIẾN.
    /// Hàm này KHÔNG kiểm tương thích với options hãng — việc đó ở app service (<see cref="CarrierAddressModels.EnsureTuongThich"/>).
    /// </summary>
    /// <returns><c>true</c> nếu <c>IsEnabled</c> hoặc <c>AddressModel</c> đổi (bên gọi ghi audit).</returns>
    public bool Reconfigure(string? displayName, bool isEnabled, CarrierAddressModel addressModel)
    {
        ShippingHubGuard.DefinedEnum(addressModel, nameof(addressModel));
        if (displayName is not null)
            DisplayName = ShippingHubGuard.Required(displayName, nameof(displayName), ShippingHubConsts.DisplayNameMaxLength);

        var doi = IsEnabled != isEnabled || AddressModel != addressModel;
        IsEnabled = isEnabled;
        AddressModel = addressModel;
        return doi;
    }
}
