using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;

namespace eCommerce.ShippingHub.Webhooks;

/// <summary>
/// Kết quả tra <c>{tenantCode}</c> của URL webhook. <c>Resolved = true</c> ⇒ <c>TenantId</c> (<c>null</c> = host). <c>Resolved = false</c> ⇒ từ chối <c>0207</c>, HTTP 404, nhãn <c>unknown_tenant</c>.
/// </summary>
public sealed record WebhookTenantResolution(bool Resolved, Guid? TenantId)
{
    public static WebhookTenantResolution Host() => new(true, null);
    public static WebhookTenantResolution Tenant(Guid id) => new(true, id);
    public static WebhookTenantResolution Unknown() => new(false, null);
}

/// <summary>Đổi <c>{tenantCode}</c> trong URL webhook thành tenant (<c>D-536</c> AQ3, BR-011).</summary>
public interface IWebhookTenantResolver
{
    Task<WebhookTenantResolution> ResolveAsync(string tenantCode, CancellationToken cancellationToken = default);
}

/// <summary>
/// <c>host</c>/<c>HOST</c> (không phân biệt hoa/thường, hằng <see cref="ShippingHubConsts.HostTenantKey"/> dùng CHUNG với <c>ShippingHubLockKeys</c>) ⇒ <c>TenantId = null</c>, không cần bản ghi tenant.
/// 🔒 <b>Chống mơ hồ:</b> nếu <see cref="ITenantStore"/> CÓ tenant tên <c>host</c> ⇒ từ chối + log <c>Error</c> (0 dòng — không ghi nhầm tenant). Mã khác ⇒ <see cref="ITenantStore"/> theo tên đã chuẩn hoá;
/// không thấy / <c>IsActive = false</c> ⇒ từ chối. ABP 10.7: <c>FindAsync(string normalizedName)</c> nhận tên ĐÃ CHUẨN HOÁ ⇒ qua <see cref="ITenantNormalizer"/>.
/// </summary>
public class WebhookTenantResolver : IWebhookTenantResolver, ITransientDependency
{
    private readonly ITenantStore _store;
    private readonly ITenantNormalizer _normalizer;
    private readonly ILogger<WebhookTenantResolver> _logger;

    public WebhookTenantResolver(ITenantStore store, ITenantNormalizer normalizer, ILogger<WebhookTenantResolver> logger)
    {
        _store = store;
        _normalizer = normalizer;
        _logger = logger;
    }

    public async Task<WebhookTenantResolution> ResolveAsync(string tenantCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(tenantCode))
            return WebhookTenantResolution.Unknown();

        var code = tenantCode.Trim();
        var normalized = _normalizer.NormalizeName(code);
        if (string.IsNullOrWhiteSpace(normalized))
            return WebhookTenantResolution.Unknown();

        var found = await _store.FindAsync(normalized);

        if (string.Equals(code, ShippingHubConsts.HostTenantKey, StringComparison.OrdinalIgnoreCase))
        {
            if (found is null)
                return WebhookTenantResolution.Host();

            // Có tenant thật tên "host" ⇒ không biết người gọi muốn host hay tenant đó ⇒ fail-closed.
            _logger.LogError(
                "tenantCode host mơ hồ: tồn tại tenant tên '{TenantCode}' (không phân biệt hoa/thường) — từ chối webhook, 0 dòng. ErrorCode={ErrorCode}",
                ShippingHubConsts.HostTenantKey, ShippingHubErrorCodes.WebhookNotConfigured);
            return WebhookTenantResolution.Unknown();
        }

        return found is { IsActive: true } ? WebhookTenantResolution.Tenant(found.Id) : WebhookTenantResolution.Unknown();
    }
}
