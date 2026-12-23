using eCommerce.Kernel.Observability;
using eCommerce.ShippingHub.Shipments;

namespace eCommerce.ShippingHub.Webhooks;

/// <summary>
/// Điểm phát metric webhook/đối soát vận đơn của <c>SHP-002</c> §13 (B1 + <c>shipping_reconcile_discrepancy_total</c> của B2/B3). Nhãn HỮU HẠN <c>provider</c> (mã hãng đã đăng ký verifier, hoặc <c>unknown</c> — CẤM giá trị do người gửi quyết định),
/// <c>reason</c> ∈ <see cref="WebhookFailureReasons.All"/>, <c>result</c> ∈ {<c>duplicate</c>, <c>payload_conflict</c>} ở B1. CẤM mã vận đơn/tenant/IP làm nhãn.
/// Metric <c>null</c> (test/DI không đăng ký) ⇒ im lặng; lỗi ở lớp metric KHÔNG được làm hỏng nghiệp vụ (BR-014 — quyết định chỉ dựa trên DB).
/// </summary>
public static class ShippingWebhookTelemetry
{
    /// <summary>Nhãn <c>provider</c> khi chưa có verifier nào khớp mã trong URL.</summary>
    public const string UnknownProvider = "unknown";

    public const string ResultDuplicate = "duplicate";
    public const string ResultPayloadConflict = "payload_conflict";

    // ── B2 (W21-2c2): nhãn `result` còn lại của `shipping_webhook_received_total` (SRS §13) — chỉ dùng nhãn ĐÃ có trong hợp đồng ──
    public const string ResultApplied = "applied";
    public const string ResultStale = "stale";
    public const string ResultPendingConfirmation = "pending_confirmation";
    public const string ResultRejected = "rejected";

    /// <summary>Job nhặt lại: sự kiện không khớp vận đơn quá <c>UnmatchedEventWarnMinutes</c> (A4, <c>0204</c>).</summary>
    public const string ResultUnmatched = "unmatched";

    /// <summary>Nhãn <c>module</c> của <c>lock_skipped_total</c> (E9) — cùng giá trị với khoá <c>shipping:*</c>.</summary>
    public const string LockModule = "shipping";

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

    /// <summary>
    /// <c>shipping_reconcile_discrepancy_total{provider,kind}</c> — số lệch MỚI phát hiện (không đếm lần "thấy lại" lệch đang mở, BR-013). <c>kind</c> theo <see cref="KindLabel"/>
    /// (6 giá trị hữu hạn, SRS §13). Lỗi metric KHÔNG lan ra nghiệp vụ (BR-014).
    /// </summary>
    public static void DiscrepancyDetected(eCommerceMetrics? metrics, string provider, ShipmentDiscrepancyKind kind)
    {
        try
        {
            metrics?.ShippingReconcileDiscrepancy.Add(
                1,
                new KeyValuePair<string, object?>(eCommerceMetricTags.Provider, provider),
                new KeyValuePair<string, object?>(eCommerceMetricTags.Kind, KindLabel(kind)));
        }
        catch (Exception)
        {
            // BR-014 — như trên.
        }
    }

    /// <summary><c>shipping_status_skipped_total{provider,from,to}</c> — chuyển tiến nhiều bước (#16, <c>D-119</c>); <c>from</c>/<c>to</c> là SỐ enum <see cref="ShipmentStatus"/> (hữu hạn ≤ 13). Chỉ quan sát (BR-014).</summary>
    public static void StatusSkipped(eCommerceMetrics? metrics, string provider, ShipmentStatus from, ShipmentStatus to)
    {
        try
        {
            metrics?.ShippingStatusSkipped.Add(
                1,
                new KeyValuePair<string, object?>(eCommerceMetricTags.Provider, provider),
                new KeyValuePair<string, object?>(eCommerceMetricTags.FromStatus, ((int)from).ToString(System.Globalization.CultureInfo.InvariantCulture)),
                new KeyValuePair<string, object?>(eCommerceMetricTags.ToStatus, ((int)to).ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }
        catch (Exception)
        {
            // BR-014 — như trên.
        }
    }

    /// <summary><c>lock_skipped_total{module="shipping"}</c> (E9) — B2 gặp khoá <c>shipment-create</c> bận (<c>D-536</c> AQ1).</summary>
    public static void LockSkipped(eCommerceMetrics? metrics)
    {
        try
        {
            metrics?.LockSkipped.Add(1, new KeyValuePair<string, object?>(eCommerceMetricTags.Module, LockModule));
        }
        catch (Exception)
        {
            // BR-014 — như trên.
        }
    }

    /// <summary><c>shipping_reconcile_failed_total{provider}</c> — lời gọi <c>IShippingCarrierStatusReader</c> thất bại / hãng không tìm thấy / hãng chưa có reader (<c>NotSupported</c>) khi đối soát (SRS §13); đối soát COD (<c>SHP-003</c>) không đọc được số của hãng cũng đếm ở đây. Chỉ quan sát (BR-014).</summary>
    public static void ReconcileFailed(eCommerceMetrics? metrics, string provider)
    {
        try
        {
            metrics?.ShippingReconcileFailed.Add(1, new KeyValuePair<string, object?>(eCommerceMetricTags.Provider, provider));
        }
        catch (Exception)
        {
            // BR-014 — như trên.
        }
    }

    /// <summary><c>shipping_webhook_missing_total{provider}</c> — đối soát phải đóng <c>Delivered</c>/<c>Returned</c> mà webhook chưa báo đúng đích (SRS §12/§13, TC-30, <c>D-546</c> (5)): đo chất lượng webhook của hãng. Chỉ quan sát (BR-014).</summary>
    public static void WebhookMissing(eCommerceMetrics? metrics, string provider)
    {
        try
        {
            metrics?.ShippingWebhookMissing.Add(1, new KeyValuePair<string, object?>(eCommerceMetricTags.Provider, provider));
        }
        catch (Exception)
        {
            // BR-014 — như trên.
        }
    }

    /// <summary>Nhãn <c>kind</c> (SRS §13) — một chỗ gõ chuỗi; enum lạ ⇒ NÉM (không phát nhãn ngoài tập hữu hạn).</summary>
    public static string KindLabel(ShipmentDiscrepancyKind kind) => kind switch
    {
        ShipmentDiscrepancyKind.StatusMismatch => "status_mismatch",
        ShipmentDiscrepancyKind.StuckInTransit => "stuck",
        ShipmentDiscrepancyKind.WebhookOnly => "webhook_only",
        ShipmentDiscrepancyKind.AmountMismatch => "amount_mismatch",
        ShipmentDiscrepancyKind.UnmappedStatusCode => "unmapped_status",
        ShipmentDiscrepancyKind.UnmatchedEvent => "unmatched_event",
        ShipmentDiscrepancyKind.CodAdjustNotApplied => "cod_adjust_not_applied",
        ShipmentDiscrepancyKind.CodAdjustUnknown => "cod_adjust_unknown",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Loại lệch lạ — không có nhãn metric."),
    };
}
