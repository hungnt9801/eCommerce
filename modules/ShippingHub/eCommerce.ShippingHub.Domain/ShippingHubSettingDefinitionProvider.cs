using System.Globalization;
using Volo.Abp.Settings;

namespace eCommerce.ShippingHub;

/// <summary>
/// Khai <b>25 Setting</b> (7 của <c>SHP-003</c> lát <c>W28-2a</c> + 8 của <c>SHP-001</c> + 10 của <c>SHP-002</c> lát <c>W21-2a</c>: 8 ngưỡng + <c>WebhookIpAllowlist.ghn</c>/<c>.ghtk</c>) ngưỡng vận hành của <c>ShippingHub</c> (<c>SHP-001-arch</c> §3.7; mặc định đề xuất CHƯA ĐO, đo lại sau pilot — SRS §6.4).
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
            DinhChuoi(ShippingHubSettingNames.WebhookIpAllowlistGhtk, ShippingHubSettingNames.Defaults.WebhookIpAllowlist, phamVi),

            // SHP-003 (shp-003 §6.3): mặc định TRỐNG/tắt ⇒ fail-closed; giá trị go-live đặt theo tenant, KHÔNG seed.
            DinhChuoi(ShippingHubSettingNames.CodApprovalThresholdAmount, ShippingHubSettingNames.Defaults.CodApprovalThresholdAmount, phamVi),
            DinhChuoi(ShippingHubSettingNames.CodMaxAdjustmentsPerShipmentPerDay, ShippingHubSettingNames.Defaults.CodMaxAdjustmentsPerShipmentPerDay, phamVi),
            DinhChuoi(ShippingHubSettingNames.CodRequireDistinctApprover, ShippingHubSettingNames.Defaults.CodRequireDistinctApprover, phamVi),
            DinhChuoi(ShippingHubSettingNames.CodOtpTtlSeconds, ShippingHubSettingNames.Defaults.CodOtpTtlSeconds, phamVi),
            DinhChuoi(ShippingHubSettingNames.CodOtpMaxAttempts, ShippingHubSettingNames.Defaults.CodOtpMaxAttempts, phamVi),
            Dinh(ShippingHubSettingNames.CodStaleRequestMinutes, ShippingHubSettingNames.Defaults.CodStaleRequestMinutes, phamVi),
            Dinh(ShippingHubSettingNames.CodReconcilePeriodSeconds, ShippingHubSettingNames.Defaults.CodReconcilePeriodSeconds, phamVi));
    }

    private static SettingDefinition Dinh(string ten, int macDinh, string[] phamVi)
        => new SettingDefinition(ten, macDinh.ToString(CultureInfo.InvariantCulture)).WithProviders(phamVi);

    private static SettingDefinition DinhChuoi(string ten, string macDinh, string[] phamVi)
        => new SettingDefinition(ten, macDinh).WithProviders(phamVi);
}
