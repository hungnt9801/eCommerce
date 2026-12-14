using System.Globalization;
using Volo.Abp.Settings;

namespace eCommerce.ShippingHub;

/// <summary>
/// Khai <b>18 Setting</b> (8 của <c>SHP-001</c> + 10 của <c>SHP-002</c> lát <c>W21-2a</c>: 8 ngưỡng + <c>WebhookIpAllowlist.ghn</c>/<c>.ghtk</c>) ngưỡng vận hành của <c>ShippingHub</c> (<c>SHP-001-arch</c> §3.7; mặc định đề xuất CHƯA ĐO, đo lại sau pilot — SRS §6.4).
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
            Dinh(ShippingHubSettingNames.FeeEstimateCacheTtlSeconds, ShippingHubSettingNames.Defaults.FeeEstimateCacheTtlSeconds, phamVi),

            // SHP-002 (shp-002 §6.3 (b), SHP-002-arch §3.5 — W21-2a): 8 ngưỡng + 1 allowlist IP cho MỖI ProviderCode đã biết (ghn, ghtk), mặc định rỗng ⇒ 0207.
            Dinh(ShippingHubSettingNames.ReconcilePeriodSeconds, ShippingHubSettingNames.Defaults.ReconcilePeriodSeconds, phamVi),
            Dinh(ShippingHubSettingNames.ReconcileBatchSize, ShippingHubSettingNames.Defaults.ReconcileBatchSize, phamVi),
            Dinh(ShippingHubSettingNames.MaxReconcileAttempts, ShippingHubSettingNames.Defaults.MaxReconcileAttempts, phamVi),
            Dinh(ShippingHubSettingNames.StuckInTransitHours, ShippingHubSettingNames.Defaults.StuckInTransitHours, phamVi),
            Dinh(ShippingHubSettingNames.UnprocessedEventRetryMinutes, ShippingHubSettingNames.Defaults.UnprocessedEventRetryMinutes, phamVi),
            Dinh(ShippingHubSettingNames.MaxEventProcessAttempts, ShippingHubSettingNames.Defaults.MaxEventProcessAttempts, phamVi),
            Dinh(ShippingHubSettingNames.UnmatchedEventWarnMinutes, ShippingHubSettingNames.Defaults.UnmatchedEventWarnMinutes, phamVi),
            Dinh(ShippingHubSettingNames.MaxWebhookBodyBytes, ShippingHubSettingNames.Defaults.MaxWebhookBodyBytes, phamVi),
            DinhChuoi(ShippingHubSettingNames.WebhookIpAllowlistGhn, ShippingHubSettingNames.Defaults.WebhookIpAllowlist, phamVi),
            DinhChuoi(ShippingHubSettingNames.WebhookIpAllowlistGhtk, ShippingHubSettingNames.Defaults.WebhookIpAllowlist, phamVi));
    }

    private static SettingDefinition Dinh(string ten, int macDinh, string[] phamVi)
        => new SettingDefinition(ten, macDinh.ToString(CultureInfo.InvariantCulture)).WithProviders(phamVi);

    private static SettingDefinition DinhChuoi(string ten, string macDinh, string[] phamVi)
        => new SettingDefinition(ten, macDinh).WithProviders(phamVi);
}
