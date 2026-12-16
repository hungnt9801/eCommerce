using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>NHẬT KÝ APPEND-ONLY</b> mỗi lần gọi hãng tạo/huỷ vận đơn (<c>ShpShipmentCreateAttempts</c>, SRS §5.2) — dấu vết DUY NHẤT chứng minh ta
/// đã gọi hãng hay chưa (ADR-02 Pha 2). 🔒 KHÔNG có setter công khai cho <see cref="ClientOrderCode"/>, <see cref="RequestPayloadHash"/>,
/// <see cref="AttemptNo"/>, <see cref="OccurredAtUtc"/>, <see cref="ProviderTrackingCode"/> (và mọi cột khác): chỉ ctor; repository chỉ <c>InsertAsync</c>
/// (sửa sai ⇒ ghi dòng mới). <c>ShipmentId</c> là FK <b>trong</b> module (Restrict).
///
/// Bất biến khởi tạo phản chiếu CHECK: <c>AttemptNo</c> theo <c>Result</c> (huỷ = 0, còn lại ≥ 1) · <c>Created</c> ⇒ có <c>ProviderTrackingCode</c> ·
/// <c>RequestPayloadHash</c> = SHA-256 hex thường. Ánh xạ <c>FailureKind → Result</c> (<c>D-130</c>) thuộc <c>ShipmentFailureMapper</c> (<c>W20-2d</c>).
/// </summary>
public class ShipmentCreateAttempt : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid ShipmentId { get; private set; }

    /// <summary>Dòng thử tạo: <c>SubmitAttemptCount</c> đã commit ở Pha 2 (≥ 1). Dòng huỷ (<see cref="ShipmentAttemptResult.Cancelled"/>): <c>0</c>.</summary>
    public int AttemptNo { get; private set; }

    public string ClientOrderCode { get; private set; } = default!;
    public ShipmentAttemptResult Result { get; private set; }

    /// <summary>Mã hãng trả ở LẦN GỌI ĐÓ (<c>D-517</c> (2)); <c>null</c> khi kết cục không mang mã hợp lệ.</summary>
    public string? ProviderTrackingCode { get; private set; }

    public string? FailureCode { get; private set; }

    /// <summary>🚨 Đã cắt ngắn + đã che (cấm PII) — bên ghi chịu trách nhiệm.</summary>
    public string? FailureMessage { get; private set; }

    public string RequestPayloadHash { get; private set; } = default!;
    public int DurationMs { get; private set; }
    public string? CorrelationId { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }

    /// <summary>Optimistic concurrency — <c>xmin</c>.</summary>
    public uint RowVersion { get; private set; }

    protected ShipmentCreateAttempt()
    {
    }

    public ShipmentCreateAttempt(
        Guid id,
        Guid? tenantId,
        Guid shipmentId,
        int attemptNo,
        string clientOrderCode,
        ShipmentAttemptResult result,
        string? providerTrackingCode,
        string? failureCode,
        string? failureMessage,
        string requestPayloadHash,
        int durationMs,
        string? correlationId,
        DateTime occurredAtUtc) : base(id)
    {
        if (shipmentId == Guid.Empty)
            throw new ArgumentException("ShipmentId bắt buộc.", nameof(shipmentId));
        ShippingHubGuard.DefinedEnum(result, nameof(result));
        // CK_ShpShipmentCreateAttempts_AttemptNo: (Result = Cancelled AND AttemptNo = 0) OR (Result <> Cancelled AND AttemptNo >= 1).
        var hopLe = result == ShipmentAttemptResult.Cancelled ? attemptNo == 0 : attemptNo >= 1;
        if (!hopLe)
            throw new ArgumentOutOfRangeException(nameof(attemptNo), attemptNo, "AttemptNo: huỷ = 0, còn lại ≥ 1.");
        // CK_ShpShipmentCreateAttempts_Created_TrackingCode: Result = Created ⇒ phải có mã.
        if (result == ShipmentAttemptResult.Created && string.IsNullOrWhiteSpace(providerTrackingCode))
            throw new ArgumentException("Attempt Created bắt buộc có ProviderTrackingCode.", nameof(providerTrackingCode));
        if (providerTrackingCode is not null && string.IsNullOrWhiteSpace(providerTrackingCode))
            throw new ArgumentException("ProviderTrackingCode rỗng/khoảng trắng phải là null (không ghi chuỗi rỗng).", nameof(providerTrackingCode));
        if (durationMs < 0)
            throw new ArgumentOutOfRangeException(nameof(durationMs), "DurationMs không được âm.");

        TenantId = tenantId;
        ShipmentId = shipmentId;
        AttemptNo = attemptNo;
        ClientOrderCode = ShippingHubGuard.Required(clientOrderCode, nameof(clientOrderCode), ShippingHubConsts.ClientOrderCodeMaxLength);
        Result = result;
        ProviderTrackingCode = ShippingHubGuard.Optional(providerTrackingCode, nameof(providerTrackingCode), ShippingHubConsts.ProviderTrackingCodeMaxLength);
        FailureCode = ShippingHubGuard.Optional(failureCode, nameof(failureCode), ShippingHubConsts.FailureCodeMaxLength);
        FailureMessage = ShippingHubGuard.Optional(failureMessage, nameof(failureMessage), ShippingHubConsts.FailureMessageMaxLength);
        RequestPayloadHash = ShippingHubGuard.Sha256Hex(requestPayloadHash, nameof(requestPayloadHash));
        DurationMs = durationMs;
        CorrelationId = ShippingHubGuard.Optional(correlationId, nameof(correlationId), ShippingHubConsts.CorrelationIdMaxLength);
        OccurredAtUtc = occurredAtUtc;
    }
}
