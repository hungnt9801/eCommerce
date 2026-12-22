using Microsoft.Extensions.DependencyInjection;

namespace eCommerce.ShippingHub.Carriers.Cod;

/// <summary>Một dòng của bảng đăng ký client COD (<c>ProviderCode</c> → kiểu). Code sản phẩm: 0 dòng (<c>D-630</c>).</summary>
public sealed record CodProviderClientRegistration(string ProviderCode, Type ClientType);

/// <summary>
/// Chọn <see cref="ICodProviderClient"/> theo mã hãng — khuôn <c>ShippingCarrierProviderFactory</c>. Không đăng ký ⇒ <see cref="TryGet"/> trả <c>null</c>;
/// đăng ký sai (mã rỗng, trùng mã, kiểu không cài cổng) ⇒ NÉM lúc dựng.
/// </summary>
public sealed class CodProviderClientFactory : ICodProviderClientFactory
{
    private readonly IServiceProvider _serviceProvider;
    private readonly Dictionary<string, Type> _clients = new(StringComparer.OrdinalIgnoreCase);

    public CodProviderClientFactory(IServiceProvider serviceProvider, IEnumerable<CodProviderClientRegistration> registrations)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        ArgumentNullException.ThrowIfNull(registrations);

        foreach (var r in registrations)
        {
            if (string.IsNullOrWhiteSpace(r.ProviderCode))
                throw new InvalidOperationException("ProviderCode của client COD đăng ký không được rỗng.");
            if (r.ClientType is null || !typeof(ICodProviderClient).IsAssignableFrom(r.ClientType))
                throw new InvalidOperationException($"Kiểu đăng ký cho '{r.ProviderCode}' không cài {nameof(ICodProviderClient)}.");
            if (!_clients.TryAdd(r.ProviderCode, r.ClientType))
                throw new InvalidOperationException($"Trùng ProviderCode '{r.ProviderCode}' trong bảng client COD.");
        }
    }

    public ICodProviderClient? TryGet(string providerCode)
    {
        if (string.IsNullOrWhiteSpace(providerCode) || !_clients.TryGetValue(providerCode, out var type))
            return null;

        var client = (ICodProviderClient)_serviceProvider.GetRequiredService(type);
        if (!string.Equals(client.ProviderCode, providerCode, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Client COD '{type.Name}' khai ProviderCode '{client.ProviderCode}' khác mã đăng ký '{providerCode}'.");
        }

        return client;
    }
}
