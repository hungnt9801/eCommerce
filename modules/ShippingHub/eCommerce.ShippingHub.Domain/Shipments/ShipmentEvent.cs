using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// ⭐ <b>SỔ THEO DÕI APPEND-ONLY</b> một sự kiện trạng thái vận đơn (<c>ShpShipmentEvents</c> — <c>shp-002</c> §5.2, BR-005; <c>SHP-002-arch</c> §2.2/§4).
/// <c>Entity&lt;Guid&gt;, IMultiTenant</c> (<c>D-541</c> #12) — <b>không</b> <c>AggregateRoot</c>/<c>ConcurrencyStamp</c>/<c>ExtraProperties</c>/giao diện audit ABP (ABP đổi các cột
/// đó ở mọi <c>UPDATE</c> ⇒ trigger danh sách trắng từ chối). <c>RowVersion</c> = <c>xmin</c> (cột hệ thống, ngoài <c>to_jsonb(NEW)</c>).
///
/// 🔒 Bất biến: mọi cột bằng chứng (<c>ProviderCode</c>, <c>ProviderEventId</c>, mã/thời điểm hãng, <c>ReceivedAtUtc</c>, <c>PayloadHash</c>, <c>RawPayloadMasked</c>,
/// <c>SourceIp</c>, <c>CorrelationId</c>) CHỈ gán ở hàm khởi tạo. ĐÚNG 5 cột xử lý (<see cref="Status"/>, <see cref="AttemptCount"/>, <see cref="ProcessedAtUtc"/>,
/// <see cref="FailureCode"/>, <see cref="MappedStatus"/>) đổi qua <see cref="DanhDau"/> / <see cref="TangSoLanXuLy"/> và CHỈ khi <see cref="Status"/> = <c>Received</c> — sai ⇒ NÉM.
/// Dòng đối soát/sửa tay chèn thẳng ở trạng thái cuối: dựng (<c>Received</c>) rồi <see cref="DanhDau"/> trong bộ nhớ trước <c>InsertAsync</c> (trigger chỉ chặn <c>UPDATE</c>/<c>DELETE</c>).
/// <c>RawPayloadMasked</c> phải đi qua <c>ShipmentWebhookPayloadMasker</c> TRƯỚC khi vào đây (BR-006) — entity không tự che.
/// </summary>
public class ShipmentEvent : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public string ProviderCode { get; private set; } = default!;
    public string ProviderEventId { get; private set; } = default!;
    public string? ProviderTrackingCode { get; private set; }
    public string? ProviderStatusCode { get; private set; }

    /// <summary>Trạng thái nội bộ sau ánh xạ — <c>null</c> = không ánh xạ được (⇒ <c>Discrepancy(UnmappedStatusCode)</c>, NFR-010) hoặc chưa xử lý.</summary>
    public ShipmentStatus? MappedStatus { get; private set; }

    public DateTime? ProviderOccurredAtUtc { get; private set; }
    public DateTime ReceivedAtUtc { get; private set; }
    public DateTime? ProcessedAtUtc { get; private set; }
    public ShipmentEventStatus Status { get; private set; }
    public int AttemptCount { get; private set; }

    /// <summary>SHA-256 hex thường của thân gốc đã chuẩn hoá (<c>CHECK ~ '^[0-9a-f]{64}$'</c>).</summary>
    public string PayloadHash { get; private set; } = default!;

    public int PayloadHashVersion { get; private set; }

    /// <summary>🚨 Thân ĐÃ CHE (BR-006) — cấm lưu thô; cấm trả qua DTO (<c>ShipmentEventDto</c> không có trường này — TC-48 (b)).</summary>
    public string RawPayloadMasked { get; private set; } = default!;

    /// <summary>IP nguồn đã kiểm allowlist (điều tra) — cấm trả qua DTO.</summary>
    public string? SourceIp { get; private set; }

    public string? FailureCode { get; private set; }
    public string? CorrelationId { get; private set; }

    /// <summary>Optimistic concurrency — <c>xmin</c>.</summary>
    public uint RowVersion { get; private set; }

    protected ShipmentEvent()
    {
    }

    /// <summary>Dòng mới ở <see cref="ShipmentEventStatus.Received"/>, <c>AttemptCount = 0</c>. Dựng sai (độ dài/hash/phiên bản) là lỗi lập trình ⇒ <see cref="ArgumentException"/>.</summary>
    public ShipmentEvent(
        Guid id,
        Guid? tenantId,
        string providerCode,
        string providerEventId,
        string? providerTrackingCode,
        string? providerStatusCode,
        DateTime? providerOccurredAtUtc,
        DateTime receivedAtUtc,
        string payloadHash,
        int payloadHashVersion,
        string rawPayloadMasked,
        string? sourceIp,
        string? correlationId) : base(id)
    {
        if (payloadHashVersion < 1)
            throw new ArgumentOutOfRangeException(nameof(payloadHashVersion), payloadHashVersion, "PayloadHashVersion phải ≥ 1.");
        ArgumentNullException.ThrowIfNull(rawPayloadMasked);

        TenantId = tenantId;
        ProviderCode = ShippingHubGuard.Required(providerCode, nameof(providerCode), ShippingHubConsts.ProviderCodeMaxLength);
        ProviderEventId = ShippingHubGuard.Required(providerEventId, nameof(providerEventId), ShippingHubConsts.ProviderEventIdMaxLength);
        ProviderTrackingCode = ShippingHubGuard.Optional(providerTrackingCode, nameof(providerTrackingCode), ShippingHubConsts.ProviderTrackingCodeMaxLength);
        ProviderStatusCode = ShippingHubGuard.Optional(providerStatusCode, nameof(providerStatusCode), ShippingHubConsts.ProviderStatusCodeMaxLength);
        ProviderOccurredAtUtc = providerOccurredAtUtc;
        ReceivedAtUtc = receivedAtUtc;
        PayloadHash = ShippingHubGuard.Sha256Hex(payloadHash, nameof(payloadHash));
        PayloadHashVersion = payloadHashVersion;
        RawPayloadMasked = rawPayloadMasked;
        SourceIp = ShippingHubGuard.Optional(sourceIp, nameof(sourceIp), ShippingHubConsts.SourceIpMaxLength);
        CorrelationId = ShippingHubGuard.Optional(correlationId, nameof(correlationId), ShippingHubConsts.CorrelationIdMaxLength);

        Status = ShipmentEventStatus.Received;
        AttemptCount = 0;
    }

    /// <summary>
    /// MỘT method đổi trạng thái xử lý (SRS §3.3): <c>Received</c> → <c>Applied</c> | <c>IgnoredStale</c> | <c>PendingConfirmation</c> | <c>Rejected</c> | <c>Unmatched</c>.
    /// <c>Rejected</c>/<c>Unmatched</c> bắt buộc <paramref name="failureCode"/> (vd <c>0205</c>, <c>0210</c>, <c>eCommerce:Messaging:0001</c>, <c>0204</c>).
    /// </summary>
    /// <exception cref="InvalidOperationException"><see cref="Status"/> ≠ <c>Received</c> (dòng đã hấp thụ — DB cũng từ chối bằng trigger <c>23001</c>).</exception>
    /// <exception cref="ArgumentException">Đích là <c>Received</c>/<c>Duplicate</c> (giữ chỗ, v1 không ghi)/giá trị lạ; thiếu mã lỗi cho <c>Rejected</c>/<c>Unmatched</c>; mã &gt; 64 ký tự.</exception>
    public void DanhDau(ShipmentEventStatus status, string? failureCode, ShipmentStatus? mappedStatus, DateTime processedAtUtc)
    {
        ShippingHubGuard.DefinedEnum(status, nameof(status));
        if (status is ShipmentEventStatus.Received or ShipmentEventStatus.Duplicate)
            throw new ArgumentOutOfRangeException(nameof(status), status, "Đích phải là trạng thái hấp thụ đã dùng (Duplicate giữ chỗ — v1 không ghi).");
        if (mappedStatus is { } m)
            ShippingHubGuard.DefinedEnum(m, nameof(mappedStatus));
        var code = ShippingHubGuard.Optional(failureCode, nameof(failureCode), ShippingHubConsts.FailureCodeMaxLength);
        if ((status is ShipmentEventStatus.Rejected or ShipmentEventStatus.Unmatched) && string.IsNullOrWhiteSpace(code))
            throw new ArgumentException($"{status} bắt buộc có FailureCode (BR-003 — có dấu vết).", nameof(failureCode));

        EnsureReceived(nameof(DanhDau), status);

        Status = status;
        FailureCode = code;
        MappedStatus = mappedStatus;
        ProcessedAtUtc = processedAtUtc;
    }

    /// <summary><c>AttemptCount++</c> (E7: <c>xmin</c> lệch ⇒ dòng giữ <c>Received</c>, job nhặt lại). Chỉ khi <c>Received</c>.</summary>
    /// <returns>Số lần sau khi tăng.</returns>
    /// <exception cref="InvalidOperationException"><see cref="Status"/> ≠ <c>Received</c>.</exception>
    public int TangSoLanXuLy()
    {
        EnsureReceived(nameof(TangSoLanXuLy), null);
        AttemptCount++;
        return AttemptCount;
    }

    private void EnsureReceived(string thaoTac, ShipmentEventStatus? dich)
    {
        if (Status != ShipmentEventStatus.Received)
        {
            throw new InvalidOperationException(
                $"ShipmentEvent {Id}: {thaoTac} chỉ được khi Status = Received (hiện {Status}{(dich is null ? "" : $", đích {dich}")}) — dòng sổ append-only (BR-005).");
        }
    }
}
