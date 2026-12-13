using System.Globalization;
using Volo.Abp.Settings;

namespace eCommerce.ShippingHub;

/// <summary>
/// Khai <b>8 Setting</b> ngưỡng vận hành của <c>ShippingHub</c> (<c>SHP-001-arch</c> §3.7; mặc định đề xuất CHƯA ĐO, đo lại sau pilot — SRS §6.4).
/// ABP tự đăng ký mọi <see cref="SettingDefinitionProvider"/> theo quy ước (khuôn <c>LoyaltySettingDefinitionProvider</c>) — bảng <c>AbpSettings</c> đã có, 0 migration.
/// 📌 Phạm vi Default | Configuration | Global | Tenant (loại trừ user). 🚫 KHÔNG khai <c>ShipmentCreateLockTtlSeconds</c> (chưa có cơ chế — §3.7).
/// </summary>
public class ShippingHubSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        var phamVi = new[]
        {
            DefaultValueSettingValueProvider.ProviderName,
            ConfigurationSettingValueProvider.ProviderName,
            GlobalSettingValueProvider.ProviderName,
            TenantSettingValueProvider.ProviderName
        };

        context.Add(
            Dinh(ShippingHubSettingNames.SubmitRetryPeriodSeconds, ShippingHubSettingNames.Defaults.SubmitRetryPeriodSeconds, phamVi),
            Dinh(ShippingHubSettingNames.MaxSubmitAttempts, ShippingHubSettingNames.Defaults.MaxSubmitAttempts, phamVi),
            Dinh(ShippingHubSettingNames.StuckSubmittingMinutes, ShippingHubSettingNames.Defaults.StuckSubmittingMinutes, phamVi),
            Dinh(ShippingHubSettingNames.RateSyncPeriodSeconds, ShippingHubSettingNames.Defaults.RateSyncPeriodSeconds, phamVi),
            Dinh(ShippingHubSettingNames.CallTimeoutSeconds, ShippingHubSettingNames.Defaults.CallTimeoutSeconds, phamVi),
            Dinh(ShippingHubSettingNames.MaxRetries, ShippingHubSettingNames.Defaults.MaxRetries, phamVi),
            Dinh(ShippingHubSettingNames.LockWaitSeconds, ShippingHubSettingNames.Defaults.LockWaitSeconds, phamVi),
            Dinh(ShippingHubSettingNames.FeeEstimateCacheTtlSeconds, ShippingHubSettingNames.Defaults.FeeEstimateCacheTtlSeconds, phamVi));
    }

    private static SettingDefinition Dinh(string ten, int macDinh, string[] phamVi)
        => new SettingDefinition(ten, macDinh.ToString(CultureInfo.InvariantCulture)).WithProviders(phamVi);
}
