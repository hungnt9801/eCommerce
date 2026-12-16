namespace eCommerce.ShippingHub.Carriers;

/// <summary>
/// Huỷ CHỈ gọi được khi đã có mã vận đơn (<c>Shipment</c> ở <c>Created</c>, A4) — <b>nguyên văn</b> <c>SHP-001</c> §6.1. Trường hãng cần thật: chưa xác minh (Q2).
/// Bất biến: <c>ProviderTrackingCode</c> khác rỗng (không có mã ⇒ không gọi hãng), <c>ClientOrderCode</c>/<c>Reason</c>/<c>CorrelationId</c> khác rỗng.
/// </summary>
public sealed record CarrierCancelRequest
{
    public string ProviderTrackingCode { get; }
    public string ClientOrderCode { get; }
    public string Reason { get; }
    public string CorrelationId { get; }

    public CarrierCancelRequest(string providerTrackingCode, string clientOrderCode, string reason, string correlationId)
    {
        ProviderTrackingCode = ShippingHubGuard.Required(providerTrackingCode, nameof(providerTrackingCode), ShippingHubConsts.ProviderTrackingCodeMaxLength);
        ClientOrderCode = ShippingHubGuard.Required(clientOrderCode, nameof(clientOrderCode), ShippingHubConsts.ClientOrderCodeMaxLength);
        Reason = ShippingHubGuard.Required(reason, nameof(reason), ShippingHubConsts.FailureReasonMaxLength);
        CorrelationId = ShippingHubGuard.Required(correlationId, nameof(correlationId), ShippingHubConsts.CorrelationIdMaxLength);
    }
}
