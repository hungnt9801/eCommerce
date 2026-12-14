namespace eCommerce.ShippingHub;

/// <summary>
/// Tên khoá phân tán của module (SRS §8.2, bảng "Khoá phân tán dùng trong feature"). 🚨 <b>KHÔNG</b> tiền tố <c>ecommerce:</c> — host đã đặt
/// <c>AbpDistributedLockOptions.KeyPrefix = "ecommerce:"</c> và ABP ghép <c>KeyPrefix + name</c> (không dấu phân cách). Tenant <c>null</c> ⇒ <c>"host"</c> (khuôn <c>PromotionLockKeys</c>).
/// </summary>
public static class ShippingHubLockKeys
{
    /// <summary>MỘT chỗ gõ <c>"host"</c> (<see cref="ShippingHubConsts.HostTenantKey"/>, dùng chung với resolver tenant của webhook — <c>D-536</c> AQ3).</summary>
    private const string Host = ShippingHubConsts.HostTenantKey;

    /// <summary><c>shipping:shipment-create:{tenantId}:{orderId}</c> — tuần tự hoá Pha 2→3 cho một đơn.</summary>
    public static string ShipmentCreate(Guid? tenantId, Guid orderId)
        => $"shipping:shipment-create:{Tenant(tenantId)}:{orderId}";

    /// <summary><c>shipping:submit-retry:{tenantId}</c> — job thử lại (SkipIfBusy).</summary>
    public static string SubmitRetry(Guid? tenantId)
        => $"shipping:submit-retry:{Tenant(tenantId)}";

    /// <summary><c>shipping:rate-sync:{providerCode}:{tenantId}</c> — đồng bộ bảng giá.</summary>
    public static string RateSync(string providerCode, Guid? tenantId)
        => $"shipping:rate-sync:{Required(providerCode)}:{Tenant(tenantId)}";

    /// <summary><c>shipping:provider-config:{providerCode}</c> — hạ tầng, theo hãng.</summary>
    public static string ProviderConfig(string providerCode)
        => $"shipping:provider-config:{Required(providerCode)}";

    private static string Tenant(Guid? tenantId) => tenantId?.ToString() ?? Host;

    private static string Required(string providerCode)
    {
        if (string.IsNullOrWhiteSpace(providerCode))
            throw new ArgumentException("providerCode bắt buộc.", nameof(providerCode));
        return providerCode;
    }
}
