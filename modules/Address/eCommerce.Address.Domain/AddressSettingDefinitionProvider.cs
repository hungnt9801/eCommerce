using Volo.Abp.Settings;

namespace eCommerce.Address;

/// <summary>Tên các **Setting của module `Address`** (không phải cấu hình `IConfiguration`).</summary>
public static class AddressSettingNames
{
    /// <summary>TTL cache tra cứu danh mục (giây) — mặc định **86 400** (24 h, `D-242`).</summary>
    public const string CacheTtlSeconds = "Address:Cache:TtlSeconds";

    /// <summary>`ADDR-003` — bật job soát lại sau lô ánh xạ mới. Mặc định **bật**; tắt = đường lùi.</summary>
    public const string RenormalizeJobEnabled = "Address.Normalization.RenormalizeJob.Enabled";

    /// <summary>`ADDR-003` A4 — bật job chuẩn hoá lô địa chỉ thô. Mặc định **tắt**.</summary>
    public const string BatchJobEnabled = "Address.Normalization.BatchJob.Enabled";

    /// <summary>`ADDR-003` — job hết hạn review. Mặc định **tắt**, chưa có job đọc cờ này (Q6 còn mở).</summary>
    public const string ReviewExpiryEnabled = "Address.Normalization.ReviewExpiry.Enabled";
}

/// <summary>
/// Khai báo Setting của `Address` — ABP tự đăng ký mọi `SettingDefinitionProvider` theo quy ước
/// (tiền lệ `PricingSettingDefinitionProvider`).
///
/// 📌 Phạm vi `Application | Tenant` (khuôn `D-218`): cho phép giá trị host-level **và** theo tenant,
/// **loại trừ user** — TTL cache là chính sách vận hành, không phải sở thích từng người.
/// </summary>
public class AddressSettingDefinitionProvider : SettingDefinitionProvider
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
            new SettingDefinition(AddressSettingNames.CacheTtlSeconds, "86400").WithProviders(phamVi));
        context.Add(
            new SettingDefinition(AddressSettingNames.RenormalizeJobEnabled, "true").WithProviders(phamVi));
        context.Add(
            new SettingDefinition(AddressSettingNames.BatchJobEnabled, "false").WithProviders(phamVi));
        context.Add(
            new SettingDefinition(AddressSettingNames.ReviewExpiryEnabled, "false").WithProviders(phamVi));
    }
}
