using eCommerce.ShippingHub.Shipments;

namespace eCommerce.ShippingHub.Webhooks;

/// <summary>
/// Một webhook thô vào receiver B1 (<c>SHP-002-arch</c> §3.2) — Application, KHÔNG ở Contracts (§2.3, P10: chưa có kiểu nào để dựng controller ẩn danh).
/// <c>BodyLength</c> do bên gọi đo TRƯỚC khi đọc thân (kiểm kích thước không cần đọc thân vào bộ nhớ — TC-15); <c>HashToken</c> lấy từ URL (KHÔNG BAO GIỜ log).
/// </summary>
public sealed record WebhookInbound(
    string ProviderCode,
    string TenantCode,
    string RawBody,
    long BodyLength,
    string SourceIp,
    string? HashToken,
    IReadOnlyDictionary<string, string> Headers);

/// <summary>
/// Kết quả B1. <c>Accepted = true</c> ⇒ HTTP 200: dòng mới (<c>EventStatus = Received</c>, <c>ShipmentEventId</c> có giá trị) HOẶC webhook trùng/xung đột (A1/E8 — 0 dòng mới, hai trường này <c>null</c>).
/// <c>Accepted = false</c> ⇒ <c>HttpStatus</c> 400/403/404/413 + <c>FailureCode</c> (<c>eCommerce:Shipping:02NN</c>), 0 dòng. Receiver TRẢ kết quả, không ném (arch §3.5 mã <c>0207</c> + 404).
/// </summary>
public sealed record WebhookReceiveResult(
    bool Accepted,
    int HttpStatus,
    string? FailureCode,
    ShipmentEventStatus? EventStatus,
    Guid? ShipmentEventId,
    string CorrelationId);
