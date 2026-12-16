namespace eCommerce.ShippingHub.Carriers;

/// <summary>
/// S6: khả năng TRA theo <c>ClientOrderCode</c> = interface TUỲ CHỌN (thêm, KHÔNG đổi <see cref="IShippingCarrierProvider"/>) — SRS §7.3, A2.
/// GHN CHƯA cài (API tra chưa xác minh — R3-2) ⇒ <see cref="IShippingCarrierProviderFactory.TryGetLookup"/> trả <c>null</c>.
/// </summary>
public interface IShippingCarrierLookup
{
    string ProviderCode { get; }

    Task<CarrierLookupResult> LookupByClientOrderCodeAsync(string clientOrderCode, CancellationToken ct = default);
}
