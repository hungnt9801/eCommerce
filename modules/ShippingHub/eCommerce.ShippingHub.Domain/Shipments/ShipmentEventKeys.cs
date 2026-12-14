using System.Globalization;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// Khoá <b>ổn định</b> của dòng sổ sự kiện và lượt đối soát (<c>shp-002</c> §5.2, §7.3; <c>SHP-002-arch</c> §4/§5.3) — MỘT chỗ gõ tiền tố. Hàm thuần, tất định;
/// <b>cấm</b> <c>Guid.NewGuid()</c> trong khoá chống trùng (BR-002) — riêng dòng sửa tay nhận id do bên gọi sinh (không có khoá tự nhiên, chống trùng bằng khoá phân tán + <c>xmin</c>).
/// Độ dài: <c>ProviderEventId</c> ≤ 128 (<c>reconcile:</c> job 55, tay 59 ký tự), <c>RunId</c> ≤ 40.
/// </summary>
public static class ShipmentEventKeys
{
    private const string HashPrefix = "h:";
    private const string ReconcilePrefix = "reconcile:";
    private const string ManualPrefix = "manual:";
    private const string ManualRunPrefix = "man:";
    private const string WebhookRunPrefix = "evt:";
    private const string RunIdFormat = "yyyyMMddHHmm";

    /// <summary>
    /// <c>ProviderEventId</c> của dòng webhook: id hãng cấp; hãng không cấp (<c>null</c>/rỗng/khoảng trắng) ⇒ <c>"h:" + payloadHash</c> (<c>D-114</c> R2).
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="payloadHash"/> không phải SHA-256 hex thường; id hãng &gt; 128 ký tự.</exception>
    public static string ProviderEventId(string? providerEventId, string payloadHash)
    {
        var hash = ShippingHubGuard.Sha256Hex(payloadHash, nameof(payloadHash));
        if (string.IsNullOrWhiteSpace(providerEventId))
            return HashPrefix + hash;
        return ShippingHubGuard.Required(providerEventId, nameof(providerEventId), ShippingHubConsts.ProviderEventIdMaxLength);
    }

    /// <summary><c>ProviderEventId</c> của dòng do đối soát: <c>reconcile:{runId}:{shipmentId:N}</c>.</summary>
    /// <exception cref="ArgumentException"><paramref name="runId"/> rỗng/&gt; 40; <paramref name="shipmentId"/> rỗng.</exception>
    public static string Reconcile(string runId, Guid shipmentId)
    {
        var run = ShippingHubGuard.Required(runId, nameof(runId), ShippingHubConsts.RunIdMaxLength);
        if (shipmentId == Guid.Empty)
            throw new ArgumentException("ShipmentId bắt buộc.", nameof(shipmentId));
        return $"{ReconcilePrefix}{run}:{shipmentId:N}";
    }

    /// <summary><c>ProviderEventId</c> của dòng sửa tay: <c>manual:{id:N}</c> (id do bên gọi sinh — TC-28/TC-46 đếm dòng theo tiền tố <see cref="IsManual"/>).</summary>
    public static string Manual(Guid id)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Id bắt buộc.", nameof(id));
        return $"{ManualPrefix}{id:N}";
    }

    /// <summary>Dòng sửa tay (tiền tố <c>manual:</c>).</summary>
    public static bool IsManual(string? providerEventId)
        => providerEventId is not null && providerEventId.StartsWith(ManualPrefix, StringComparison.Ordinal);

    /// <summary>Dòng do đối soát (tiền tố <c>reconcile:</c>).</summary>
    public static bool IsReconcile(string? providerEventId)
        => providerEventId is not null && providerEventId.StartsWith(ReconcilePrefix, StringComparison.Ordinal);

    /// <summary><c>RunId</c> của kỳ job: <c>yyyyMMddHHmm</c> (UTC, 12 ký tự).</summary>
    /// <exception cref="ArgumentException"><paramref name="utc"/> có <see cref="DateTimeKind.Local"/>.</exception>
    public static string JobRunId(DateTime utc) => Utc(utc).ToString(RunIdFormat, CultureInfo.InvariantCulture);

    /// <summary><c>RunId</c> của <c>TriggerReconcileAsync</c>: <c>man:yyyyMMddHHmm</c> (UTC, 16 ký tự — TC-53 (b): <c>2026-12-14T08:05Z</c> ⇒ <c>man:202612140805</c>).</summary>
    public static string ManualRunId(DateTime utc) => ManualRunPrefix + JobRunId(utc);

    /// <summary><c>RunId</c> của lệch phát hiện ở luồng webhook: <c>"evt:" + ShipmentEvents.Id</c> (định dạng <c>D</c>, 40 ký tự = trần cột).</summary>
    public static string WebhookRunId(Guid shipmentEventId)
    {
        if (shipmentEventId == Guid.Empty)
            throw new ArgumentException("ShipmentEventId bắt buộc.", nameof(shipmentEventId));
        return WebhookRunPrefix + shipmentEventId.ToString("D", CultureInfo.InvariantCulture);
    }

    private static DateTime Utc(DateTime value)
    {
        if (value.Kind == DateTimeKind.Local)
            throw new ArgumentException("Thời điểm phải là UTC (không Local).", nameof(value));
        return value;
    }
}
