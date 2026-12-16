using System.Security.Cryptography;
using System.Text;

namespace eCommerce.ShippingHub.Webhooks;

/// <summary>Cấu hình phần xác thực dùng chung của MỘT hãng — do verifier hãng đọc từ Setting/Options (Domain không biết nguồn).</summary>
/// <param name="MaxBodyBytes"><c>ShippingHub.MaxWebhookBodyBytes</c>.</param>
/// <param name="IpAllowlist"><c>ShippingHub.WebhookIpAllowlist.{providerCode}</c> (CIDR, phân cách dấu phẩy); rỗng ⇒ <c>0207</c>.</param>
/// <param name="HashToken"><c>ShippingHubProviderOptions.Webhook:HashToken</c> (secret ngoài); rỗng ⇒ <c>0207</c>.</param>
public sealed record ShipmentWebhookVerifierConfig(int MaxBodyBytes, string? IpAllowlist, string? HashToken);

/// <summary>
/// Lớp cơ sở verifier — phần KHÔNG phụ thuộc NCC (<c>SHP-002-arch</c> §3.2): kích thước (<c>0209</c>) → IP ∈ allowlist (rỗng ⇒ <c>0207</c>, ngoài ⇒ <c>0201</c>) → <c>HashToken</c> so hằng thời gian
/// (<see cref="CryptographicOperations.FixedTimeEquals"/>; thiếu cấu hình ⇒ <c>0207</c>, sai/thiếu ⇒ <c>0202</c>) → chữ ký riêng của hãng (<see cref="VerifySignatureAsync"/>, mặc định chấp nhận).
/// Verifier hãng chỉ cài <see cref="ProviderCode"/>, <see cref="GetConfigAsync"/>, <see cref="ParseAsync"/> (+ chữ ký riêng nếu có). 🔒 <see cref="VerifyAsync"/> KHÔNG virtual — thứ tự lớp là bất biến.
/// </summary>
public abstract class ShipmentWebhookVerifierBase : IShipmentWebhookVerifier
{
    public abstract string ProviderCode { get; }

    /// <summary>Đọc cấu hình xác thực của hãng (Setting + Options). Gọi một lần mỗi lần xác thực.</summary>
    protected abstract Task<ShipmentWebhookVerifierConfig> GetConfigAsync(CancellationToken cancellationToken);

    public abstract Task<ProviderShipmentEvent> ParseAsync(string rawBody, CancellationToken cancellationToken = default);

    /// <summary>Chữ ký riêng của hãng (HMAC…). Mặc định chấp nhận (hãng như GHTK không có chữ ký).</summary>
    protected virtual Task<WebhookVerificationResult> VerifySignatureAsync(WebhookVerificationContext context, CancellationToken cancellationToken)
        => Task.FromResult(WebhookVerificationResult.Accept());

    public async Task<WebhookVerificationResult> VerifyAsync(WebhookVerificationContext context, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        var config = await GetConfigAsync(cancellationToken);
        ArgumentNullException.ThrowIfNull(config);

        if (context.RawBody is not null && Encoding.UTF8.GetByteCount(context.RawBody) > config.MaxBodyBytes)
            return WebhookVerificationResult.Reject(WebhookFailureReasons.TooLarge);

        if (!WebhookIpAllowlist.IsConfigured(config.IpAllowlist))
            return WebhookVerificationResult.Reject(WebhookFailureReasons.NotConfigured);
        if (!WebhookIpAllowlist.Contains(config.IpAllowlist, context.SourceIp))
            return WebhookVerificationResult.Reject(WebhookFailureReasons.IpNotAllowed);

        if (string.IsNullOrWhiteSpace(config.HashToken))
            return WebhookVerificationResult.Reject(WebhookFailureReasons.NotConfigured);
        if (!TokenEquals(context.HashToken, config.HashToken))
            return WebhookVerificationResult.Reject(WebhookFailureReasons.BadToken);

        return await VerifySignatureAsync(context, cancellationToken);
    }

    /// <summary>So token hằng thời gian: băm SHA-256 hai phía (độ dài bằng nhau, không lộ độ dài token) rồi <see cref="CryptographicOperations.FixedTimeEquals"/>. Thiếu token ⇒ <c>false</c>.</summary>
    public static bool TokenEquals(string? provided, string expected)
    {
        if (string.IsNullOrEmpty(provided))
            return false;

        var a = SHA256.HashData(Encoding.UTF8.GetBytes(provided));
        var b = SHA256.HashData(Encoding.UTF8.GetBytes(expected));
        return CryptographicOperations.FixedTimeEquals(a, b);
    }
}
