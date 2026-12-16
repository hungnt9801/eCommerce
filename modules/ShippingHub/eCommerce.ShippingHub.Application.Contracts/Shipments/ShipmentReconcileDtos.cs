namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// Kết quả đối soát MỘT vận đơn — trả về của <c>ShipmentReconciler.ReconcileAsync</c> (job + đường tay dùng chung) và của <c>TriggerReconcileAsync</c> (lát <c>W21-2e</c>);
/// <c>SHP-002-arch</c> §3.1, <c>D-540</c> (B). Chỉ DTO/OpenAPI (không lưu DB). Serialize JSON được (guard idempotency đường tay lưu kết quả này).
/// </summary>
public class ReconcileResultDto
{
    public Guid ShipmentId { get; set; }

    public ShipmentReconcileOutcome Outcome { get; set; }

    /// <summary>Sau đối soát (<c>Busy</c>/<c>NotSupported</c>/<c>CarrierFailed</c>/<c>NotEligible</c> ⇒ trạng thái hiện có).</summary>
    public ShipmentStatus Status { get; set; }

    public ShipmentStatus? PendingConfirmStatus { get; set; }

    /// <summary>Job <c>yyyyMMddHHmm</c> · tay <c>man:yyyyMMddHHmm</c>; <c>null</c> khi <c>Busy</c> hoặc <c>NotEligible</c>.</summary>
    public string? RunId { get; set; }

    /// <summary>Mã module đã che; CHỈ khi <c>CarrierFailed</c>.</summary>
    public string? FailureCode { get; set; }

    /// <summary><c>true</c> = bản phát lại của guard hoặc nhánh trùng <c>23505</c> <c>UX_ShpShipmentEvents_…</c> (§5.3).</summary>
    public bool IsReplay { get; set; }
}
