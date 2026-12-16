namespace eCommerce.ShippingHub.Webhooks;

/// <summary>Đầu vào xác thực (<c>shp-002</c> §6.1 — nguyên chữ ký SRS).</summary>
public sealed record WebhookVerificationContext(
    string RawBody,
    string SourceIp,
    string? HashToken,
    string TenantCode,
    IReadOnlyDictionary<string, string> Headers);

/// <summary>
/// Kết quả xác thực (<c>shp-002</c> §6.1 — nguyên chữ ký SRS). 📌 Các trường <c>ProviderEventId</c>…<c>RawPayloadMasked</c> do SRS khai nhưng receiver B1 <b>không</b> dùng:
/// sự kiện chuẩn đến từ <see cref="IShipmentWebhookVerifier.ParseAsync"/>, thân đã che do <see cref="ShipmentWebhookPayloadMasker"/> (đường duy nhất). Dựng bằng <see cref="Accept"/>/<see cref="Reject"/>.
/// </summary>
public sealed record WebhookVerificationResult(
    bool Accepted,
    string? FailureCode,
    string? FailureReason,
    string? ProviderEventId,
    string? ProviderTrackingCode,
    string? ProviderStatusCode,
    DateTime? ProviderOccurredAtUtc,
    decimal? CodAmount,
    string RawPayloadMasked)
{
    /// <summary>Chấp nhận (các lớp xác thực đều qua).</summary>
    public static WebhookVerificationResult Accept()
        => new(true, null, null, null, null, null, null, null, string.Empty);

    /// <summary>Từ chối với MỘT trong 6 nhãn <see cref="WebhookFailureReasons"/>; mã lỗi suy từ nhãn.</summary>
    /// <exception cref="ArgumentException">Nhãn ngoài tập hữu hạn (giữ cardinality metric).</exception>
    public static WebhookVerificationResult Reject(string failureReason)
    {
        var code = WebhookFailureReasons.CodeOf(failureReason)
                   ?? throw new ArgumentException($"Nhãn '{failureReason}' không thuộc 6 nhãn hữu hạn của webhook.", nameof(failureReason));
        return new(false, code, failureReason, null, null, null, null, null, string.Empty);
    }
}

/// <summary>
/// Sự kiện chuẩn của ta sau <see cref="IShipmentWebhookVerifier.ParseAsync"/> (<c>SHP-002-arch</c> §3.2). <c>ProviderEventId</c> có thể <c>null</c> (hãng không cấp ⇒ khoá <c>"h:" + PayloadHash</c>);
/// <c>ProviderTrackingCode</c> và <c>ProviderStatusCode</c> BẮT BUỘC (thiếu ⇒ <c>0203</c> ở receiver).
/// </summary>
public sealed record ProviderShipmentEvent(
    string? ProviderEventId,
    string? ProviderTrackingCode,
    string? ProviderStatusCode,
    DateTime? ProviderOccurredAtUtc,
    decimal? CodAmount,
    string? CodCurrency,
    string? Reason);

/// <summary>
/// <b>6 nhãn hữu hạn</b> của lý do từ chối webhook (<c>shp-002</c> §6.1/§13, nhãn <c>reason</c> của <c>shipping_webhook_rejected_total</c>) + mã lỗi tương ứng.
/// Nhãn ngoài tập này KHÔNG được vào metric (cardinality).
/// </summary>
public static class WebhookFailureReasons
{
    public const string IpNotAllowed = "ip_not_allowed";
    public const string BadToken = "bad_token";
    public const string TooLarge = "too_large";
    public const string Malformed = "malformed";
    public const string NotConfigured = "not_configured";
    public const string UnknownTenant = "unknown_tenant";

    /// <summary>Đúng 6 nhãn.</summary>
    public static readonly IReadOnlyList<string> All =
        [IpNotAllowed, BadToken, TooLarge, Malformed, NotConfigured, UnknownTenant];

    /// <summary>Mã lỗi <c>eCommerce:Shipping:02NN</c> của nhãn; nhãn lạ ⇒ <c>null</c>. <c>unknown_tenant</c> dùng <c>0207</c> (HTTP 404 do receiver mang, không ném).</summary>
    public static string? CodeOf(string? reason) => reason switch
    {
        IpNotAllowed => ShippingHubErrorCodes.WebhookIpNotAllowed,
        BadToken => ShippingHubErrorCodes.WebhookBadToken,
        TooLarge => ShippingHubErrorCodes.WebhookTooLarge,
        Malformed => ShippingHubErrorCodes.WebhookMalformed,
        NotConfigured => ShippingHubErrorCodes.WebhookNotConfigured,
        UnknownTenant => ShippingHubErrorCodes.WebhookNotConfigured,
        _ => null,
    };
}
