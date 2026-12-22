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

    // ── SHP-002 (SHP-002-arch §3.5, D-536 AQ1) — THỨ TỰ GIÀNH CỐ ĐỊNH, không vòng:
    //    B2 webhook:    ShipmentCreate (chờ 0, chỉ khi Created) → khoá guard idempotency.
    //    B3 job:        ReconcileRun (SkipIfBusy) → khoá guard đối soát → ShipmentCreate (chờ 0, mỗi vận đơn Created).
    //    Đường tay:     ShipmentCreate (chờ 0, chỉ khi Created) → khoá guard shipping:reconcile-manual:{ProviderCode} (D-540 (A)(1)).
    //    Sửa tay:       ShipmentOverride → ShipmentCreate (cả hai chờ LockWaitSeconds; ShipmentCreate chỉ khi Created).
    //    SHP-001 tạo/huỷ chỉ lấy ShipmentCreate rồi guard shipping:create ⇒ cùng chiều.

    /// <summary><c>shipping:reconcile:{providerCode}:{tenantId|host}</c> — job đối soát (SkipIfBusy, E9).</summary>
    public static string ReconcileRun(string providerCode, Guid? tenantId)
        => $"shipping:reconcile:{Required(providerCode)}:{Tenant(tenantId)}";

    /// <summary><c>shipping:event-retry:{tenantId|host}</c> — job nhặt lại dòng <c>Received</c> (SkipIfBusy).</summary>
    public static string UnprocessedEventRetry(Guid? tenantId)
        => $"shipping:event-retry:{Tenant(tenantId)}";

    /// <summary><c>shipping:shipment:{tenantId|host}:{shipmentId}</c> — sửa tay một vận đơn (lấy TRƯỚC <see cref="ShipmentCreate"/>).</summary>
    public static string ShipmentOverride(Guid? tenantId, Guid shipmentId)
        => $"shipping:shipment:{Tenant(tenantId)}:{shipmentId}";

    /// <summary><c>shipping:discrepancy-resolve:{tenantId|host}:{discrepancyId:N}</c> — <c>ResolveDiscrepancyAsync</c> (đọc lại + commit trong khoá; <c>D-548</c> (5)); bận ⇒ <c>eCommerce:Lock:0001</c>.</summary>
    public static string DiscrepancyResolve(Guid? tenantId, Guid discrepancyId)
        => $"shipping:discrepancy-resolve:{Tenant(tenantId)}:{discrepancyId:N}";

    // ── SHP-003 (SHP-003-arch §3.7) — THỨ TỰ GIÀNH CỐ ĐỊNH:
    //    Yêu cầu/duyệt/xác thực/đóng tay: CodAdjustment (chờ LockWaitSeconds) → khoá guard idempotency.
    //    Đối soát tay:                    CodAdjustment (chờ LockWaitSeconds).
    //    Job đối soát:                    CodReconcileRun (SkipIfBusy) → CodAdjustment (chờ 0, mỗi vận đơn).
    //    Job yêu cầu treo:                CodAdjustRetry (SkipIfBusy) → CodAdjustment (chờ 0).

    /// <summary><c>shipping:cod-adjust:{tenantId|host}:{shipmentId}</c> — mọi thao tác đổi COD của một vận đơn, giữ suốt lời gọi hãng.</summary>
    public static string CodAdjustment(Guid? tenantId, Guid shipmentId)
        => $"shipping:cod-adjust:{Tenant(tenantId)}:{shipmentId}";

    /// <summary><c>shipping:cod-reconcile:{providerCode}:{tenantId|host}</c> — job đối soát COD (SkipIfBusy).</summary>
    public static string CodReconcileRun(string providerCode, Guid? tenantId)
        => $"shipping:cod-reconcile:{Required(providerCode)}:{Tenant(tenantId)}";

    /// <summary><c>shipping:cod-adjust-retry:{tenantId|host}</c> — job nhặt yêu cầu đổi COD treo (SkipIfBusy).</summary>
    public static string CodAdjustRetry(Guid? tenantId)
        => $"shipping:cod-adjust-retry:{Tenant(tenantId)}";

    private static string Tenant(Guid? tenantId) => tenantId?.ToString() ?? Host;

    private static string Required(string providerCode)
    {
        if (string.IsNullOrWhiteSpace(providerCode))
            throw new ArgumentException("providerCode bắt buộc.", nameof(providerCode));
        return providerCode;
    }
}
