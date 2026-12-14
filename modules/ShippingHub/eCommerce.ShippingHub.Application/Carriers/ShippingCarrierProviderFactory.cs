using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;

namespace eCommerce.ShippingHub.Carriers;

/// <summary>Một dòng của bảng đăng ký provider (<c>ProviderCode</c> → kiểu). Đăng ký lúc cấu hình module; nhiều dòng ⇒ nhiều hãng.</summary>
public sealed record ShippingCarrierProviderRegistration(string ProviderCode, Type ProviderType);

/// <summary>
/// Chọn <see cref="IShippingCarrierProvider"/> theo mã hãng — khuôn <c>ChannelConnectorFactory</c> (<c>SHP-001-arch</c> §3.4): bảng <c>Dictionary&lt;string, Type&gt;</c> khoá
/// <c>ProviderCode</c> (so KHÔNG phân biệt hoa/thường), resolve qua <see cref="IServiceProvider"/>. Thêm hãng = thêm một class + một dòng đăng ký, KHÔNG sửa tầng đơn hàng.
/// 🔒 Trùng <c>ProviderCode</c> ⇒ NÉM lúc dựng (lỗi cấu hình); <see cref="Get"/> mã lạ ⇒ <c>BusinessException(0101)</c> (fail-closed).
/// </summary>
public sealed class ShippingCarrierProviderFactory : IShippingCarrierProviderFactory
{
    private readonly IServiceProvider _serviceProvider;
    private readonly Dictionary<string, Type> _providers = new(StringComparer.OrdinalIgnoreCase);

    public ShippingCarrierProviderFactory(IServiceProvider serviceProvider, IEnumerable<ShippingCarrierProviderRegistration> registrations)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        ArgumentNullException.ThrowIfNull(registrations);

        foreach (var r in registrations)
        {
            if (string.IsNullOrWhiteSpace(r.ProviderCode))
                throw new InvalidOperationException("ProviderCode của provider đăng ký không được rỗng.");
            if (r.ProviderType is null || !typeof(IShippingCarrierProvider).IsAssignableFrom(r.ProviderType))
                throw new InvalidOperationException($"Kiểu đăng ký cho '{r.ProviderCode}' không cài {nameof(IShippingCarrierProvider)}.");
            if (!_providers.TryAdd(r.ProviderCode, r.ProviderType))
                throw new InvalidOperationException($"Trùng ProviderCode '{r.ProviderCode}' trong bảng provider hãng vận chuyển.");
        }
    }

    public bool IsSupported(string providerCode) => providerCode is not null && _providers.ContainsKey(providerCode);

    public IShippingCarrierProvider Get(string providerCode)
    {
        ArgumentNullException.ThrowIfNull(providerCode);

        if (!_providers.TryGetValue(providerCode, out var type))
        {
            throw new BusinessException(ShippingHubErrorCodes.CarrierNotConfigured)
                .WithData("providerCode", providerCode);
        }

        var provider = (IShippingCarrierProvider)_serviceProvider.GetRequiredService(type);
        if (!string.Equals(provider.ProviderCode, providerCode, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Provider '{type.Name}' khai ProviderCode '{provider.ProviderCode}' khác mã đăng ký '{providerCode}'.");
        }

        return provider;
    }

    public IShippingCarrierLookup? TryGetLookup(string providerCode)
        => IsSupported(providerCode) ? Get(providerCode) as IShippingCarrierLookup : null;

    public IShippingCarrierStatusReader? TryGetStatusReader(string providerCode)
        => IsSupported(providerCode) ? Get(providerCode) as IShippingCarrierStatusReader : null;
}
