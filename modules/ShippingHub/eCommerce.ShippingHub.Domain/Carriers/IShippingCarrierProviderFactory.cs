namespace eCommerce.ShippingHub.Carriers;

/// <summary>
/// Chọn provider theo mã hãng (khuôn <c>IChannelConnectorFactory</c>). Thêm hãng mới = thêm một implementation (<c>SHP-004</c>), KHÔNG sửa lõi.
/// </summary>
public interface IShippingCarrierProviderFactory
{
    /// <summary>Provider của mã hãng. Mã lạ ⇒ NÉM <c>BusinessException(eCommerce:Shipping:0101)</c> (fail-closed).</summary>
    IShippingCarrierProvider Get(string providerCode);

    bool IsSupported(string providerCode);

    /// <summary>S6: provider cài thêm <see cref="IShippingCarrierLookup"/> ⇒ trả; không ⇒ <c>null</c> (GHN hôm nay — API tra chưa xác minh, R3-2).</summary>
    IShippingCarrierLookup? TryGetLookup(string providerCode);
}
