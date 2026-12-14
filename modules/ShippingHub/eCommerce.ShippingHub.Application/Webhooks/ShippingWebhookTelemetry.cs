using eCommerce.Kernel.Observability;

namespace eCommerce.ShippingHub.Webhooks;

/// <summary>
/// Điểm phát metric webhook vận đơn của <c>SHP-002</c> §13 (B1). Nhãn HỮU HẠN <c>provider</c> (mã hãng đã đăng ký verifier, hoặc <c>unknown</c> — CẤM giá trị do người gửi quyết định),
/// <c>reason</c> ∈ <see cref="WebhookFailureReasons.All"/>, <c>result</c> ∈ {<c>duplicate</c>, <c>payload_conflict</c>} ở B1. CẤM mã vận đơn/tenant/IP làm nhãn.
/// Metric <c>null</c> (test/DI không đăng ký) ⇒ im lặng; lỗi ở lớp metric KHÔNG được làm hỏng nghiệp vụ (BR-014 — quyết định chỉ dựa trên DB).
/// </summary>
public static class ShippingWebhookTelemetry
{
    /// <summary>Nhãn <c>provider</c> khi chưa có verifier nào khớp mã trong URL.</summary>
    public const string UnknownProvider = "unknown";

    public const string ResultDuplicate = "duplicate";
    public const string ResultPayloadConflict = "payload_conflict";

    public static void Rejected(eCommerceMetrics? metrics, string provider, string reason)
    {
        try
        {
            metrics?.ShippingWebhookRejected.Add(
                1,
                new KeyValuePair<string, object?>(eCommerceMetricTags.Provider, provider),
                new KeyValuePair<string, object?>(eCommerceMetricTags.Reason, reason));
        }
        catch (Exception)
        {
            // BR-014: metric là quan sát, không phải nguồn sự thật — nuốt có chủ đích.
        }
    }

    public static void Received(eCommerceMetrics? metrics, string provider, string result)
    {
        try
        {
            metrics?.ShippingWebhookReceived.Add(
                1,
                new KeyValuePair<string, object?>(eCommerceMetricTags.Provider, provider),
                new KeyValuePair<string, object?>(eCommerceMetricTags.Result, result));
        }
        catch (Exception)
        {
            // BR-014 — như trên.
        }
    }
}
