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

    /// <summary>
    /// SHP-002 (<c>SHP-002-arch</c> §3.4): provider cài thêm <see cref="IShippingCarrierStatusReader"/> ⇒ trả; không ⇒ <c>null</c> (GHN hôm nay — endpoint tra trạng thái chưa xác minh, Q1/R3-2) ⇒ đối soát <c>NotSupported</c>.
    /// 📌 Thành viên có cài đặt mặc định <c>null</c> để các lớp giả của test hiện có (<c>SHP-001</c>) KHÔNG vỡ; <c>ShippingCarrierProviderFactory</c> ghi đè.
    /// </summary>
    IShippingCarrierStatusReader? TryGetStatusReader(string providerCode) => null;
}
