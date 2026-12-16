using Microsoft.Extensions.DependencyInjection;

namespace eCommerce.ShippingHub.Webhooks;

/// <summary>Một dòng của bảng đăng ký verifier webhook (<c>ProviderCode</c> → kiểu). WP-21: 0 dòng (chưa có verifier thật — <c>D-533</c> (5)).</summary>
public sealed record ShipmentWebhookVerifierRegistration(string ProviderCode, Type VerifierType);

/// <summary>
/// Chọn <see cref="IShipmentWebhookVerifier"/> theo mã hãng — khuôn <c>ShippingCarrierProviderFactory</c>: bảng <c>Dictionary&lt;string, Type&gt;</c> khoá <c>ProviderCode</c> (KHÔNG phân biệt hoa/thường),
/// resolve qua <see cref="IServiceProvider"/>. Không đăng ký ⇒ <see cref="TryGet"/> trả <c>null</c> ⇒ receiver từ chối <c>0207</c> (fail-closed). Trùng mã ⇒ NÉM lúc dựng (lỗi cấu hình).
/// </summary>
public sealed class ShipmentWebhookVerifierFactory : IShipmentWebhookVerifierFactory
{
    private readonly IServiceProvider _serviceProvider;
    private readonly Dictionary<string, Type> _verifiers = new(StringComparer.OrdinalIgnoreCase);

    public ShipmentWebhookVerifierFactory(IServiceProvider serviceProvider, IEnumerable<ShipmentWebhookVerifierRegistration> registrations)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        ArgumentNullException.ThrowIfNull(registrations);

        foreach (var r in registrations)
        {
            if (string.IsNullOrWhiteSpace(r.ProviderCode))
                throw new InvalidOperationException("ProviderCode của verifier webhook đăng ký không được rỗng.");
            if (r.VerifierType is null || !typeof(IShipmentWebhookVerifier).IsAssignableFrom(r.VerifierType))
                throw new InvalidOperationException($"Kiểu đăng ký cho '{r.ProviderCode}' không cài {nameof(IShipmentWebhookVerifier)}.");
            if (!_verifiers.TryAdd(r.ProviderCode, r.VerifierType))
                throw new InvalidOperationException($"Trùng ProviderCode '{r.ProviderCode}' trong bảng verifier webhook.");
        }
    }

    public IShipmentWebhookVerifier? TryGet(string providerCode)
    {
        if (string.IsNullOrWhiteSpace(providerCode) || !_verifiers.TryGetValue(providerCode.Trim(), out var type))
            return null;

        var verifier = (IShipmentWebhookVerifier)_serviceProvider.GetRequiredService(type);
        if (!string.Equals(verifier.ProviderCode, providerCode.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Verifier '{type.Name}' khai ProviderCode '{verifier.ProviderCode}' khác mã đăng ký '{providerCode}'.");
        }

        return verifier;
    }
}
