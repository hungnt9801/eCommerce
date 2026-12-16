namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// Kết cục KHÔNG ném của <see cref="Shipment.ApplyProviderEvent"/> (<c>SHP-002-arch</c> §5.6) — ánh xạ 1-1 sang <see cref="ShipmentEventStatus"/> của dòng sổ:
/// <see cref="Applied"/> ⇒ <c>Applied</c>, <see cref="IgnoredStale"/> ⇒ <c>IgnoredStale</c>, <see cref="PendingConfirmation"/> ⇒ <c>PendingConfirmation</c>,
/// <see cref="Unchanged"/> ⇒ <c>Applied</c> (<c>D-543</c> Q1 — không thêm giá trị <see cref="ShipmentEventStatus"/>, không dùng <c>Duplicate</c>).
/// Nhánh sai NÉM <c>0205</c> (dòng <c>Rejected</c> do bên gọi đánh dấu). Không lưu DB; giá trị mới chỉ thêm ở CUỐI.
/// </summary>
public enum ProviderEventDecisionKind
{
    Applied = 0,
    IgnoredStale = 1,
    PendingConfirmation = 2,

    /// <summary>#17 — hãng báo cùng trạng thái ta đang giữ (<c>T == S</c>): dòng sự kiện <c>Applied</c>, 0 ETO, 0 <c>Discrepancy</c>, log <c>Information</c> (<c>D-543</c> Q1).</summary>
    Unchanged = 3,
}

/// <summary>
/// Quyết định của một lần áp sự kiện hãng / xác nhận đối soát / sửa tay.
/// <see cref="FromStatus"/> = <c>Status</c> <b>trước</b> lời gọi (nguồn duy nhất của <c>ShipmentStatusChangedEto.FromStatus</c> — <c>D-536</c> AQ2);
/// <see cref="ToStatus"/> = đích được yêu cầu (với <see cref="ProviderEventDecisionKind.PendingConfirmation"/>/<see cref="ProviderEventDecisionKind.IgnoredStale"/>
/// <c>Status</c> KHÔNG đổi — xem <see cref="StatusChanged"/>); <see cref="SkippedSteps"/> = chuyển nhiều bước #16 (log <c>Warning</c> + <c>shipping_status_skipped_total</c>).
/// </summary>
public sealed record ProviderEventDecision(
    ProviderEventDecisionKind Kind,
    ShipmentStatus FromStatus,
    ShipmentStatus ToStatus,
    bool SkippedSteps)
{
    /// <summary><c>Status</c> của vận đơn đã đổi thật ⇒ phát <c>ShipmentStatusChangedEto</c> (SHP-002-arch §3.3). <see cref="ProviderEventDecisionKind.Unchanged"/> ⇒ <c>false</c>.</summary>
    public bool StatusChanged => Kind == ProviderEventDecisionKind.Applied;

    /// <summary>Trạng thái dòng sổ tương ứng.</summary>
    public ShipmentEventStatus EventStatus => Kind switch
    {
        ProviderEventDecisionKind.Applied => ShipmentEventStatus.Applied,
        ProviderEventDecisionKind.IgnoredStale => ShipmentEventStatus.IgnoredStale,
        ProviderEventDecisionKind.PendingConfirmation => ShipmentEventStatus.PendingConfirmation,
        ProviderEventDecisionKind.Unchanged => ShipmentEventStatus.Applied,
        _ => throw new InvalidOperationException($"Kind lạ: {Kind}."),
    };
}
