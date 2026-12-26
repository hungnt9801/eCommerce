using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>Vận đơn</b> (<c>ShpShipments</c>) — do <c>SHP-001</c> tạo, <c>SHP-002</c> cập nhật trạng thái (ADR-09: MỘT chủ bảng, đủ cột
/// <c>shp-002</c> §5.2 ⇒ <c>WP-21</c> không cần <c>ALTER</c>). <c>OrderId</c> là <c>Guid</c> thô (0 FK sang Sales — B1).
///
/// 📌 Lát <c>W20-2c</c>: dữ liệu + hàm khởi tạo (Pha 1 = dòng <c>Draft</c>, <c>StatusSource = Command</c>, <c>SubmitAttemptCount = 0</c>).
/// Lát <c>W20-2d</c>: máy trạng thái giai đoạn TẠO (<c>ApplyCreate*</c>, <c>ApplyCancel</c>) — chuyển sai NÉM <c>0105</c> qua <see cref="ShipmentStateMachine"/>;
/// <c>Status</c> setter private ⇒ KHÔNG có chuyển ngầm (SRS §8.1 #8). Mã đơn nhận từ bên gọi (<see cref="ShipmentCodes.TaoClientOrderCode"/>), không tự sinh ở đây.
/// Các hàm <c>ApplyCreate*</c>/<c>ApplyCancel</c> chỉ đổi đối tượng trong bộ nhớ; chốt đồng thời ở DB là <c>UPDATE … WHERE Status = @expected</c> + <c>RowVersion</c> của app service (0 dòng ⇒ <c>0105</c>).
/// 🚨 <c>ShippingFee</c>/<c>ShippingFeeCurrency</c> nullable, CẤM mặc định <c>0</c> (G3, <c>D-516</c> (1)); <c>CodAmount</c>/<c>CodCurrency</c> ghi MỘT lần (BR-014).
/// <c>RowVersion</c> = <c>xmin</c>.
/// Lát <c>W21-2a</c> (<c>SHP-002</c>): máy trạng thái GIAO (<see cref="ApplyProviderEvent"/>, <see cref="ConfirmFromReconciliation"/>, <see cref="ClearPendingConfirm"/>,
/// <see cref="OverrideStatus"/>) qua <see cref="ShipmentDeliveryStateMachine"/> — sai NÉM <c>0205</c>/<c>0206</c>/<c>0208</c>; 0 cột mới (<c>SHP-002-arch</c> §4).
/// </summary>
public class Shipment : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid OrderId { get; private set; }
    public string? OrderNumber { get; private set; }

    /// <summary>Số thứ tự <c>Shipment</c> của đơn (<c>D-109</c>); ≥ 1, bất biến.</summary>
    public int Generation { get; private set; }

    public string? ChannelCode { get; private set; }
    public string ProviderCode { get; private set; } = default!;

    /// <summary>Mã đơn phía ta gửi hãng (<c>"{orderId:N}-{generation}"</c>, <c>D-109</c>) — bất biến.</summary>
    public string ClientOrderCode { get; private set; } = default!;

    public string? ProviderTrackingCode { get; private set; }
    public ShipmentStatus Status { get; private set; }
    public ShipmentStatusSource StatusSource { get; private set; }
    public DateTime? ConfirmedAtUtc { get; private set; }

    /// <summary>
    /// Mốc giao: thời điểm hãng báo <c>Delivered</c> của lần đối soát xác nhận (<c>D-567</c>), luôn ≤ <see cref="ConfirmedAtUtc"/>; chỉ <see cref="XacNhanDoiSoat"/> ghi.
    /// <c>null</c> ở vận đơn <c>Delivered</c> = dòng có trước khi thêm cột, hoặc mốc hãng trước <see cref="CreatedAtUtc"/> ⇒ bên đọc dùng <see cref="ConfirmedAtUtc"/>.
    /// </summary>
    public DateTime? ProviderDeliveredAtUtc { get; private set; }

    public ShipmentStatus? PendingConfirmStatus { get; private set; }
    public string? ProviderStatusCode { get; private set; }
    public DateTime? LastProviderEventAtUtc { get; private set; }
    public DateTime? SlaDueAtUtc { get; private set; }
    public int ReconcileAttemptCount { get; private set; }
    public DateTime? LastReconciledAtUtc { get; private set; }

    public decimal CodAmount { get; private set; }
    public string CodCurrency { get; private set; } = default!;

    /// <summary>Lần gần nhất <b>đọc lại</b> xác nhận COD từ hãng (<c>SHP-003</c> D4); <c>null</c> = chưa đổi COD lần nào. Chỉ cửa so-và-đặt COD của <c>SHP-003</c> ghi, cùng câu lệnh với <see cref="CodAmount"/>.</summary>
    public DateTime? CodLastConfirmedAtUtc { get; private set; }

    public decimal? ShippingFee { get; private set; }
    public string? ShippingFeeCurrency { get; private set; }
    public decimal? EstimatedShippingFee { get; private set; }
    public int SubmitAttemptCount { get; private set; }
    public int? TotalWeightGrams { get; private set; }

    // ── Snapshot giao hàng (G1) ──
    public string? RecipientName { get; private set; }
    public string? RecipientPhone { get; private set; }
    public int? DeliverySchemaVersion { get; private set; }
    public string? DeliveryTinhCode { get; private set; }
    public string? DeliveryHuyenCode { get; private set; }
    public string? DeliveryXaCode { get; private set; }
    public string? DeliveryTenTinh { get; private set; }
    public string? DeliveryTenHuyen { get; private set; }
    public string? DeliveryTenXa { get; private set; }
    public string? DeliverySoNhaDuong { get; private set; }
    public string? DeliveryDiaChiDayDu { get; private set; }

    public string? FailureCode { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Optimistic concurrency — ánh xạ <c>xmin</c> của PostgreSQL (<c>IsRowVersion()</c>), KHÔNG tạo cột thật.</summary>
    public uint RowVersion { get; private set; }

    protected Shipment()
    {
    }

    /// <summary>
    /// Pha 1 — dòng <see cref="ShipmentStatus.Draft"/> (<see cref="ShipmentStatusSource.Command"/>, chưa có phí/mã hãng).
    /// Bất biến khởi tạo phản chiếu CHECK DB: <c>Generation ≥ 1</c>, <c>ClientOrderCode ≠ ''</c>, <c>CodAmount ≥ 0</c>, tiền tệ ISO-4217.
    /// </summary>
    public Shipment(
        Guid id,
        Guid? tenantId,
        Guid orderId,
        string? orderNumber,
        int generation,
        string? channelCode,
        string providerCode,
        string clientOrderCode,
        decimal codAmount,
        string codCurrency,
        DateTime createdAtUtc,
        int? totalWeightGrams = null,
        decimal? estimatedShippingFee = null,
        ShipmentDeliverySnapshot? delivery = null) : base(id)
    {
        if (orderId == Guid.Empty)
            throw new ArgumentException("OrderId bắt buộc.", nameof(orderId));
        if (generation < 1)
            throw new ArgumentOutOfRangeException(nameof(generation), "Generation phải ≥ 1 (D-109).");
        if (codAmount < 0m)
            throw new ArgumentOutOfRangeException(nameof(codAmount), "CodAmount không được âm.");
        if (estimatedShippingFee is < 0m)
            throw new ArgumentOutOfRangeException(nameof(estimatedShippingFee), "EstimatedShippingFee không được âm.");
        if (totalWeightGrams is < 0)
            throw new ArgumentOutOfRangeException(nameof(totalWeightGrams), "TotalWeightGrams không được âm.");

        TenantId = tenantId;
        OrderId = orderId;
        OrderNumber = ShippingHubGuard.Optional(orderNumber, nameof(orderNumber), ShippingHubConsts.OrderNumberMaxLength);
        Generation = generation;
        ChannelCode = ShippingHubGuard.Optional(channelCode, nameof(channelCode), ShippingHubConsts.ChannelCodeMaxLength);
        ProviderCode = ShippingHubGuard.Required(providerCode, nameof(providerCode), ShippingHubConsts.ProviderCodeMaxLength);
        ClientOrderCode = ShippingHubGuard.Required(clientOrderCode, nameof(clientOrderCode), ShippingHubConsts.ClientOrderCodeMaxLength);
        CodAmount = codAmount;
        CodCurrency = ShippingHubGuard.CurrencyCode(codCurrency, nameof(codCurrency));
        CreatedAtUtc = createdAtUtc;
        TotalWeightGrams = totalWeightGrams;
        EstimatedShippingFee = estimatedShippingFee;

        Status = ShipmentStatus.Draft;
        StatusSource = ShipmentStatusSource.Command;
        ReconcileAttemptCount = 0;
        SubmitAttemptCount = 0;

        if (delivery is not null)
        {
            RecipientName = ShippingHubGuard.Optional(delivery.RecipientName, nameof(delivery.RecipientName), ShippingHubConsts.RecipientNameMaxLength);
            RecipientPhone = ShippingHubGuard.Optional(delivery.RecipientPhone, nameof(delivery.RecipientPhone), ShippingHubConsts.RecipientPhoneMaxLength);
            DeliverySchemaVersion = delivery.SchemaVersion;
            DeliveryTinhCode = ShippingHubGuard.Optional(delivery.TinhCode, nameof(delivery.TinhCode), ShippingHubConsts.DeliveryCodeMaxLength);
            DeliveryHuyenCode = ShippingHubGuard.Optional(delivery.HuyenCode, nameof(delivery.HuyenCode), ShippingHubConsts.DeliveryCodeMaxLength);
            DeliveryXaCode = ShippingHubGuard.Optional(delivery.XaCode, nameof(delivery.XaCode), ShippingHubConsts.DeliveryCodeMaxLength);
            DeliveryTenTinh = ShippingHubGuard.Optional(delivery.TenTinh, nameof(delivery.TenTinh), ShippingHubConsts.DeliveryNameMaxLength);
            DeliveryTenHuyen = ShippingHubGuard.Optional(delivery.TenHuyen, nameof(delivery.TenHuyen), ShippingHubConsts.DeliveryNameMaxLength);
            DeliveryTenXa = ShippingHubGuard.Optional(delivery.TenXa, nameof(delivery.TenXa), ShippingHubConsts.DeliveryNameMaxLength);
            DeliverySoNhaDuong = ShippingHubGuard.Optional(delivery.SoNhaDuong, nameof(delivery.SoNhaDuong), ShippingHubConsts.DeliverySoNhaDuongMaxLength);
            DeliveryDiaChiDayDu = ShippingHubGuard.Optional(delivery.DiaChiDayDu, nameof(delivery.DiaChiDayDu), ShippingHubConsts.DeliveryDiaChiDayDuMaxLength);
        }
    }

    // ─────────────────────────── Máy trạng thái giai đoạn TẠO (SHP-001 §3.2) ───────────────────────────

    /// <summary>
    /// Pha 2 — <c>Draft|SubmitFailed → Submitting</c> (§3.2 #2, #5): <c>StatusSource = Command</c>, <c>SubmitAttemptCount++</c> (số lần GỌI hãng, <c>D-109</c> (3)).
    /// <paramref name="expectedStatus"/> = <c>Draft</c> (HTTP) hoặc <c>SubmitFailed</c> (job) — phản chiếu <c>WHERE Status = @expected</c>.
    /// </summary>
    /// <exception cref="BusinessException"><c>0105</c> khi <see cref="Status"/> ≠ <paramref name="expectedStatus"/> (đã có người khác ghi) hoặc cạnh không có trong bảng
    /// (vd <c>Created</c>, <c>Cancelled</c>, <c>Submitting</c> → <c>Submitting</c>); <c>0104</c> khi <c>SubmitFailed</c> đã vượt trần <paramref name="maxSubmitAttempts"/> (E5).</exception>
    public void ApplyCreateSubmitting(ShipmentStatus expectedStatus, int maxSubmitAttempts)
    {
        if (maxSubmitAttempts < 1)
            throw new ArgumentOutOfRangeException(nameof(maxSubmitAttempts), maxSubmitAttempts, "MaxSubmitAttempts phải ≥ 1.");

        EnsureCurrent(expectedStatus, ShipmentStatus.Submitting);
        ShipmentStateMachine.EnsureAllowed(Status, ShipmentStatus.Submitting);

        if (Status == ShipmentStatus.SubmitFailed && SubmitAttemptCount >= maxSubmitAttempts)
        {
            throw new BusinessException(ShippingHubErrorCodes.SubmitAttemptsExceeded)
                .WithData("submitAttemptCount", SubmitAttemptCount)
                .WithData("maxSubmitAttempts", maxSubmitAttempts);
        }

        Status = ShipmentStatus.Submitting;
        StatusSource = ShipmentStatusSource.Command;
        SubmitAttemptCount++;
    }

    /// <summary>
    /// Pha 3 thành công — <c>Submitting → Created</c> (§3.2 #3): gán <see cref="ProviderTrackingCode"/> (CHỈ ở cạnh này — <c>D-517</c> (3)), <see cref="ShippingFee"/>/<see cref="ShippingFeeCurrency"/>
    /// (có phí ⇒ thoả <c>CK_ShpShipments_PhiKhiCoTrangThaiHang</c>), <see cref="SlaDueAtUtc"/> nếu hãng báo; xoá dấu vết lỗi của lần thử trước.
    /// Tham số đã được <see cref="ShipmentFailureMapper"/> kiểm ⇒ sai ở đây là lỗi lập trình (<see cref="ArgumentException"/>), KHÔNG phải nghiệp vụ.
    /// </summary>
    /// <exception cref="BusinessException"><c>0105</c> khi <see cref="Status"/> ≠ <c>Submitting</c> (đã có người khác ghi).</exception>
    public void ApplyCreateSucceeded(string providerTrackingCode, decimal shippingFee, string shippingFeeCurrency, DateTime? slaDueAtUtc = null)
    {
        var code = ShippingHubGuard.Required(providerTrackingCode, nameof(providerTrackingCode), ShippingHubConsts.ProviderTrackingCodeMaxLength);
        if (shippingFee < 0m)
            throw new ArgumentOutOfRangeException(nameof(shippingFee), "ShippingFee không được âm.");
        var currency = ShippingHubGuard.CurrencyCode(shippingFeeCurrency, nameof(shippingFeeCurrency));

        ShipmentStateMachine.EnsureAllowed(Status, ShipmentStatus.Created);

        Status = ShipmentStatus.Created;
        StatusSource = ShipmentStatusSource.Command;
        ProviderTrackingCode = code;
        ShippingFee = shippingFee;
        ShippingFeeCurrency = currency;
        SlaDueAtUtc = slaDueAtUtc;
        FailureCode = null;
        FailureReason = null;
    }

    /// <summary>
    /// Pha 3 thất bại — <c>Submitting → SubmitFailed</c> (§3.2 #3/#4): ghi <see cref="FailureCode"/>/<see cref="FailureReason"/> (đã che — BR-012).
    /// 🚨 KHÔNG gán <see cref="ProviderTrackingCode"/> (kể cả nhánh S11 có mã — mã chỉ vào attempt, <c>D-517</c> (3)).
    /// </summary>
    /// <exception cref="BusinessException"><c>0105</c> khi <see cref="Status"/> ≠ <c>Submitting</c>.</exception>
    public void ApplyCreateFailed(string failureCode, string? failureReason)
    {
        var code = ShippingHubGuard.Required(failureCode, nameof(failureCode), ShippingHubConsts.FailureCodeMaxLength);
        var reason = ShippingHubGuard.Optional(failureReason, nameof(failureReason), ShippingHubConsts.FailureReasonMaxLength);

        ShipmentStateMachine.EnsureAllowed(Status, ShipmentStatus.SubmitFailed);

        Status = ShipmentStatus.SubmitFailed;
        StatusSource = ShipmentStatusSource.Command;
        FailureCode = code;
        FailureReason = reason;
    }

    /// <summary>
    /// Vị từ MỘT chỗ "huỷ được" (§3.2 #6/#8, fail-closed): <c>Draft</c>, hoặc <c>Created</c> mà hãng CHƯA có sự kiện nào
    /// (<see cref="LastProviderEventAtUtc"/> = <c>null</c>) và KHÔNG có trạng thái chờ đối soát (<see cref="PendingConfirmStatus"/> = <c>null</c>).
    /// Public để app service gọi TRƯỚC lời gọi hãng huỷ; <see cref="ApplyCancel"/> dùng lại đúng vị từ này.
    /// </summary>
    public bool CoTheHuy()
        => Status == ShipmentStatus.Draft
           || (Status == ShipmentStatus.Created && LastProviderEventAtUtc is null && PendingConfirmStatus is null);

    /// <summary>
    /// Huỷ — <c>Draft|Created → Cancelled</c> (§3.2 #6/#8). <b>Không</b> từ <c>Submitting</c>/<c>SubmitFailed</c>/<c>Cancelled</c>/trạng thái <c>SHP-002</c> ⇒ <c>0105</c>.
    /// Điều kiện "hãng chưa lấy hàng" = <see cref="CoTheHuy"/> (Created + chưa có sự kiện hãng + không chờ đối soát); sai ⇒ <c>0105</c>.
    /// Lời gọi hãng huỷ (Created) nằm ở app service, NGOÀI entity; entity chỉ ghi kết quả đã được hãng xác nhận.
    /// </summary>
    /// <exception cref="BusinessException"><c>0105</c> khi <see cref="Status"/> ≠ <paramref name="expectedStatus"/> hoặc cạnh không hợp lệ.</exception>
    public void ApplyCancel(ShipmentStatus expectedStatus)
    {
        EnsureCurrent(expectedStatus, ShipmentStatus.Cancelled);
        ShipmentStateMachine.EnsureAllowed(Status, ShipmentStatus.Cancelled);
        if (!CoTheHuy())
        {
            throw new BusinessException(ShippingHubErrorCodes.InvalidStatusTransition)
                .WithData("from", Status.ToString())
                .WithData("to", ShipmentStatus.Cancelled.ToString())
                .WithData("reason", "ProviderEventRecorded");
        }

        Status = ShipmentStatus.Cancelled;
        StatusSource = ShipmentStatusSource.Command;
    }

    // ─────────────────────────── Máy trạng thái giai đoạn GIAO (SHP-002 §3.2, SHP-002-arch §5.5/§5.6 — lát W21-2a) ───────────────────────────
    // Chỉ đổi đối tượng trong bộ nhớ; chốt đồng thời ở DB = UpdateAsync + RowVersion (xmin) của bên gọi (khuôn ShipmentSubmitPipeline.cs:75-90):
    // xmin lệch khi CompleteAsync ⇒ 0205 (E7). KHÔNG có UPDATE thô.

    /// <summary>
    /// Áp MỘT sự kiện hãng (webhook / đối soát / kéo) — thứ tự kiểm SRS §3.2 (<c>SHP-002-arch</c> §5.6):
    /// <b>#14</b> mốc đã kẹp <c>min(providerOccurredAtUtc, receivedAtUtc)</c> (<c>D-551</c> A2; thiếu mốc hãng ⇒ <c>receivedAtUtc</c>) &lt; <see cref="LastProviderEventAtUtc"/> ⇒ <see cref="ProviderEventDecisionKind.IgnoredStale"/> (không đổi gì, không ném; <b>ngoại lệ C2</b>: nguồn <c>Reconciliation</c> ∧ đích <c>Delivered</c>/<c>Returned</c> ∧ vận đơn chưa hấp thụ ⇒ bỏ kiểm #14) →
    /// <b>#17</b> <paramref name="target"/> = <see cref="Status"/> (máy giao vận, kể cả hấp thụ) ⇒ <see cref="ProviderEventDecisionKind.Unchanged"/> (<c>D-543</c> Q1: không ném;
    /// hấp thụ ⇒ 0 trường đổi; không hấp thụ ⇒ chỉ <see cref="LastProviderEventAtUtc"/> = max(cũ, mốc) + <see cref="ProviderStatusCode"/>) →
    /// <b>#11–#13</b> hấp thụ (<c>T ≠ S</c>) ⇒ NÉM <c>0205</c> → <c>Draft</c>/<c>Submitting</c>/<c>SubmitFailed</c> ⇒ <c>0205</c> → cạnh trực tiếp #1–#10 hoặc #16 theo
    /// <see cref="ShipmentDeliveryStateMachine"/> (không đến được ⇒ <c>0205</c>) → <c>T = DeliveryFailed</c> thiếu <paramref name="hasCarrierReason"/> ⇒ <c>0205</c> →
    /// <c>T ∈ {Delivered, Returned}</c>: nguồn ≠ <c>Reconciliation</c> ⇒ <see cref="PendingConfirmStatus"/> = <c>T</c>, <c>Status</c> GIỮ
    /// (<see cref="ProviderEventDecisionKind.PendingConfirmation"/>, BR-004); <c>Reconciliation</c> ⇒ <c>Status = T</c>, <c>StatusSource = Reconciliation</c>,
    /// <c>ConfirmedAtUtc = nowUtc</c>, <c>PendingConfirmStatus = null</c> (thoả <c>CK_ShpShipments_BR004</c>) → còn lại ⇒ <c>Status = T</c>, <c>StatusSource = source</c>.
    /// Áp được (<see cref="ProviderEventDecisionKind.Applied"/>) ⇒ <see cref="LastProviderEventAtUtc"/> = max(cũ, mốc sự kiện), <see cref="ProviderStatusCode"/> = mã thô.
    /// 📌 <see cref="ProviderEventDecisionKind.PendingConfirmation"/> KHÔNG dời <see cref="LastProviderEventAtUtc"/>/<see cref="ProviderStatusCode"/> (<c>Status</c> không đổi — webhook
    /// <c>Delivered</c> giả mang mốc tương lai không được biến sự kiện thật về sau thành <c>IgnoredStale</c>). Cạnh #2 <c>Created → Cancelled</c> áp được cho nguồn hãng
    /// (không qua <see cref="CoTheHuy"/> — sự thật hãng báo, <c>D-541</c> #3).
    /// </summary>
    /// <param name="target">Trạng thái nội bộ sau ánh xạ mã hãng.</param>
    /// <param name="source"><c>Webhook</c> | <c>Reconciliation</c> | <c>Pull</c>.</param>
    /// <param name="providerStatusCode">Mã thô của hãng (≤ 64) — <c>null</c> ⇒ giữ mã cũ.</param>
    /// <param name="providerOccurredAtUtc">Thời điểm hãng báo (UTC) — <c>null</c> ⇒ dùng <paramref name="receivedAtUtc"/> làm mốc #14; lớn hơn <paramref name="receivedAtUtc"/> ⇒ bị kẹp về <paramref name="receivedAtUtc"/>; <c>Kind = Local</c> ⇒ <see cref="ArgumentException"/>.</param>
    /// <param name="receivedAtUtc">Thời điểm ta nhận (UTC).</param>
    /// <param name="hasCarrierReason">Hãng có gửi lý do (guard #4 khi <c>T = DeliveryFailed</c>).</param>
    /// <param name="nowUtc">Thời điểm xác nhận (<c>ConfirmedAtUtc</c>) khi đối soát xác nhận <c>Delivered</c>/<c>Returned</c>.</param>
    /// <exception cref="BusinessException"><c>eCommerce:Shipping:0205</c> — hấp thụ với <c>T ≠ S</c>, ngoài máy giao vận, không đến được, thiếu lý do <c>DeliveryFailed</c>.</exception>
    /// <exception cref="ArgumentException"><paramref name="source"/> = <c>Manual</c>/<c>Command</c>; enum lạ; mã thô &gt; 64 ký tự; một trong ba thời điểm có <c>Kind = Local</c> (<c>D-551</c>).</exception>
    public ProviderEventDecision ApplyProviderEvent(
        ShipmentStatus target,
        ShipmentStatusSource source,
        string? providerStatusCode,
        DateTime? providerOccurredAtUtc,
        DateTime receivedAtUtc,
        bool hasCarrierReason,
        DateTime nowUtc)
    {
        ShippingHubGuard.DefinedEnum(target, nameof(target));
        ShippingHubGuard.DefinedEnum(source, nameof(source));
        if (source is ShipmentStatusSource.Manual or ShipmentStatusSource.Command)
            throw new ArgumentException("ApplyProviderEvent chỉ nhận nguồn hãng (Webhook/Reconciliation/Pull); sửa tay dùng OverrideStatus.", nameof(source));
        var code = ShippingHubGuard.Optional(providerStatusCode, nameof(providerStatusCode), ShippingHubConsts.ProviderStatusCodeMaxLength);

        // D-551 A2: mốc so sánh #14 là thời điểm tuyệt đối ⇒ `Kind = Local` mơ hồ (phụ thuộc múi giờ máy) ⇒ NÉM, 0 trường đổi.
        // `Unspecified` giữ nguyên (bên gọi quy Unspecified ⇒ Utc — không đổi ở đây).
        RequireNotLocal(providerOccurredAtUtc, nameof(providerOccurredAtUtc));
        RequireNotLocal(receivedAtUtc, nameof(receivedAtUtc));
        RequireNotLocal(nowUtc, nameof(nowUtc));

        var from = Status;

        // D-551 A2 — mốc đã KẸP: sự kiện không thể xảy ra sau lúc ta nhận ⇒ min(ProviderOccurredAtUtc, ReceivedAtUtc). Mốc tương lai của hãng
        // (giờ VN không offset +7 h, đồng hồ lệch) không được biến sự kiện thật về sau thành IgnoredStale. Cột sổ giữ NGUYÊN giá trị hãng (bên gọi).
        var mocSuKien = providerOccurredAtUtc is { } hang && hang < receivedAtUtc ? hang : receivedAtUtc;

        // D-551 C2 — ngoại lệ #14: đối soát (nguồn chủ động) báo đích KẾT THÚC (Delivered/Returned) trên vận đơn CHƯA hấp thụ ⇒ trạng thái hãng trả qua API
        // là trạng thái hiện tại, KHÔNG phải sự kiện "cũ" (webhook trung gian mốc 10:05 đã áp, hãng trả Delivered mốc 10:00 vẫn phải xác nhận được).
        // Webhook/Pull vẫn chịu #14; vận đơn đã hấp thụ vẫn chịu #14 (D-543 Q2). Phần sau (#17 → EnsureAllowed 0205 → XacNhanDoiSoat) giữ nguyên thứ tự.
        var boQua14 = source == ShipmentStatusSource.Reconciliation
                      && (target is ShipmentStatus.Delivered or ShipmentStatus.Returned)
                      && !ShipmentDeliveryStateMachine.IsAbsorbing(from);

        // #14 — sự kiện cũ hơn mốc đã áp ⇒ bỏ qua CÓ ghi vết (bên gọi: IgnoredStale + log Information + metric). Không phải lỗi (D10).
        if (!boQua14 && LastProviderEventAtUtc is { } moc && mocSuKien < moc)
            return new ProviderEventDecision(ProviderEventDecisionKind.IgnoredStale, from, target, SkippedSteps: false);

        // #17 (D-543 Q1) — hãng báo CÙNG trạng thái ta đang giữ (gửi lặp at-least-once, nhiều mã con ánh xạ một trạng thái) ⇒ Unchanged, KHÔNG ném 0205.
        // Chỉ trong máy giao vận (Created…Returning + hấp thụ); Draft/Submitting/SubmitFailed rơi xuống EnsureAllowed ⇒ 0205 (fail-closed, mapping cũng cấm các đích này).
        if (target == from && (ShipmentDeliveryStateMachine.IsActive(from) || ShipmentDeliveryStateMachine.IsAbsorbing(from)))
        {
            // Hấp thụ: 0 trường đổi (vd hãng báo huỷ sau khi SHP-001 đã huỷ; Delivered tới sau khi đối soát đã xác nhận).
            // Không hấp thụ: chỉ tiến mốc + mã con của hãng; KHÔNG đổi Status/StatusSource/ConfirmedAtUtc/PendingConfirmStatus.
            if (!ShipmentDeliveryStateMachine.IsAbsorbing(from))
            {
                if (LastProviderEventAtUtc is null || mocSuKien > LastProviderEventAtUtc.Value)
                    LastProviderEventAtUtc = mocSuKien;
                ProviderStatusCode = code ?? ProviderStatusCode;
            }

            return new ProviderEventDecision(ProviderEventDecisionKind.Unchanged, from, target, SkippedSteps: false);
        }

        // #11–#13 hấp thụ, Draft/Submitting/SubmitFailed, cạnh trực tiếp / #16 — sai ⇒ 0205.
        var boBuoc = ShipmentDeliveryStateMachine.EnsureAllowed(from, target, source);

        // #4 (và #16 vào DeliveryFailed): bắt buộc có lý do từ hãng.
        if (target == ShipmentStatus.DeliveryFailed && !hasCarrierReason)
        {
            throw new BusinessException(ShippingHubErrorCodes.DeliveryStatusTransitionInvalid)
                .WithData("from", from.ToString())
                .WithData("to", target.ToString())
                .WithData("source", source.ToString())
                .WithData("reason", "MissingCarrierReason");
        }

        if (target is ShipmentStatus.Delivered or ShipmentStatus.Returned)
        {
            // #6/#10/#16 — BR-004: webhook một mình KHÔNG đổi Status; chờ đối soát xác nhận.
            if (source != ShipmentStatusSource.Reconciliation)
            {
                PendingConfirmStatus = target;
                return new ProviderEventDecision(ProviderEventDecisionKind.PendingConfirmation, from, target, boBuoc);
            }

            XacNhanDoiSoat(target, mocSuKien, nowUtc);
        }
        else
        {
            Status = target;
            StatusSource = source;
        }

        if (LastProviderEventAtUtc is null || mocSuKien > LastProviderEventAtUtc.Value)
            LastProviderEventAtUtc = mocSuKien;
        ProviderStatusCode = code ?? ProviderStatusCode;

        return new ProviderEventDecision(ProviderEventDecisionKind.Applied, from, target, boBuoc);
    }

    /// <summary>Ngưỡng lệch đồng hồ hãng được log <c>Warning</c> (<c>D-551</c> A2): <c>ProviderOccurredAtUtc &gt; ReceivedAtUtc + ngưỡng</c>. Chỉ quan sát (0 metric); bên gọi (B2, đối soát) dùng.</summary>
    public static readonly TimeSpan ProviderClockSkewWarnThreshold = TimeSpan.FromMinutes(5);

    private static void RequireNotLocal(DateTime? value, string paramName)
    {
        if (value is { Kind: DateTimeKind.Local })
            throw new ArgumentException("Thời điểm phải là UTC (Kind = Utc/Unspecified), không nhận Kind = Local (D-551).", paramName);
    }

    /// <summary>
    /// Đối soát xác nhận <c>Delivered</c>/<c>Returned</c> (BR-004, #6/#10/#16) KHÔNG kèm sự kiện hãng có mốc thời gian: kiểm đồ thị như
    /// <see cref="ApplyProviderEvent"/> với nguồn <c>Reconciliation</c> (hấp thụ / không đến được ⇒ <c>0205</c>), rồi <c>Status = T</c>,
    /// <c>StatusSource = Reconciliation</c>, <c>ConfirmedAtUtc = nowUtc</c>, <c>PendingConfirmStatus = null</c>. Không đổi <see cref="LastProviderEventAtUtc"/>.
    /// Không có mốc hãng ⇒ <see cref="ProviderDeliveredAtUtc"/> = <paramref name="nowUtc"/> (đích <c>Delivered</c>).
    /// Không bắt buộc đang có <see cref="PendingConfirmStatus"/> (TC-30: mất webhook vẫn đóng được qua đối soát).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="target"/> ∉ {<c>Delivered</c>, <c>Returned</c>}.</exception>
    /// <exception cref="BusinessException"><c>eCommerce:Shipping:0205</c>.</exception>
    public ProviderEventDecision ConfirmFromReconciliation(ShipmentStatus target, DateTime nowUtc)
    {
        if (target is not (ShipmentStatus.Delivered or ShipmentStatus.Returned))
            throw new ArgumentOutOfRangeException(nameof(target), target, "Chỉ xác nhận Delivered/Returned (BR-004).");

        var from = Status;
        var boBuoc = ShipmentDeliveryStateMachine.EnsureAllowed(from, target, ShipmentStatusSource.Reconciliation);
        XacNhanDoiSoat(target, mocSuKienUtc: nowUtc, nowUtc);
        return new ProviderEventDecision(ProviderEventDecisionKind.Applied, from, target, boBuoc);
    }

    /// <summary>
    /// Đối soát thấy hãng CHƯA giao/trả trong khi webhook đã báo (<see cref="PendingConfirmStatus"/> ≠ <c>null</c>) ⇒ xoá trạng thái chờ về <c>null</c>
    /// (bên gọi ghi <c>Discrepancy(WebhookOnly)</c> cùng UoW — SRS §5.2 cột <c>PendingConfirmStatus</c>, arch §5.3). <c>Status</c> không đổi.
    /// </summary>
    /// <returns>Trạng thái chờ vừa xoá (dùng cho <c>ExpectedStatus</c>/<c>ActualStatus</c> của lệch).</returns>
    /// <exception cref="BusinessException"><c>eCommerce:Shipping:0205</c> khi không có gì đang chờ (gọi sai / luồng khác đã xoá) — không im lặng.</exception>
    public ShipmentStatus ClearPendingConfirm()
    {
        if (PendingConfirmStatus is not { } dangCho)
        {
            throw new BusinessException(ShippingHubErrorCodes.DeliveryStatusTransitionInvalid)
                .WithData("from", Status.ToString())
                .WithData("reason", "NoPendingConfirmation");
        }

        PendingConfirmStatus = null;
        return dangCho;
    }

    /// <summary>"Đủ điều kiện đối soát" = <see cref="ShipmentDeliveryStateMachine.IsReconcileEligible"/> áp lên chính vận đơn này (cùng vị từ với job B3 và đường tay — S25).</summary>
    public bool CoTheDoiSoat() => ShipmentDeliveryStateMachine.IsReconcileEligible(Status, ProviderTrackingCode);

    /// <summary>
    /// Gọi hãng đối soát <b>thành công</b> (kể cả hãng trả "chưa đổi"): <see cref="ReconcileAttemptCount"/> = 0 (đếm thất bại LIÊN TIẾP — SRS §5.2) và <see cref="LastReconciledAtUtc"/> = <paramref name="nowUtc"/>.
    /// Không đổi <see cref="Status"/> (đổi trạng thái đi <see cref="ApplyProviderEvent"/>). Không ném khi trạng thái bất kỳ (bên gọi đã kiểm <see cref="CoTheDoiSoat"/> trong cùng UoW).
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="nowUtc"/> có <see cref="DateTimeKind.Local"/>.</exception>
    public void RecordReconcileSuccess(DateTime nowUtc)
    {
        if (nowUtc.Kind == DateTimeKind.Local)
            throw new ArgumentException("Thời điểm phải là UTC (không Local).", nameof(nowUtc));

        ReconcileAttemptCount = 0;
        LastReconciledAtUtc = nowUtc;
    }

    /// <summary>
    /// Gọi hãng đối soát <b>thất bại</b> (hoặc hãng trả "không tìm thấy" — S20): <see cref="ReconcileAttemptCount"/>++ và ghi <see cref="FailureReason"/> (ĐÃ CHE — bên gọi chịu trách nhiệm, BR-012).
    /// KHÔNG đổi <see cref="LastReconciledAtUtc"/> (SRS §5.2: mốc "lần đối soát gần nhất" chỉ dời khi gọi thành công) và KHÔNG đổi <see cref="Status"/>/<see cref="FailureCode"/> (cột của giai đoạn tạo).
    /// </summary>
    /// <returns><see cref="ReconcileAttemptCount"/> SAU khi tăng (bên gọi so với <c>MaxReconcileAttempts</c>).</returns>
    /// <exception cref="ArgumentException"><paramref name="failureReason"/> dài hơn <see cref="ShippingHubConsts.FailureReasonMaxLength"/>.</exception>
    public int RecordReconcileFailure(string? failureReason)
    {
        FailureReason = ShippingHubGuard.Optional(failureReason, nameof(failureReason), ShippingHubConsts.FailureReasonMaxLength);
        ReconcileAttemptCount++;
        return ReconcileAttemptCount;
    }

    /// <summary>
    /// <b>Sửa tay</b> của CSKH (A5, <c>SHP-002-arch</c> §5.5) — thứ tự kiểm cố định (<c>D-541</c> #3):
    /// (1) <b>đầu tiên</b> <paramref name="target"/> ∈ {<c>Delivered</c>, <c>Returned</c>, <c>Cancelled</c>} ⇒ <c>0206</c> (huỷ CHỈ qua <c>CancelShipmentAsync</c> — gọi hãng + <see cref="CoTheHuy"/>);
    /// (2) <see cref="Status"/> hấp thụ ⇒ <c>0208</c>; (3) chỉ cạnh trực tiếp #1, #3, #4, #5, #7, #8, #9 (không #16) — sai ⇒ <c>0205</c>
    /// (kể cả <paramref name="target"/> = <see cref="Status"/> — lỗi người dùng, 409; KHÔNG có <c>Unchanged</c> cho sửa tay, <c>D-543</c> Q1 (5)).
    /// Đích được = {<c>PickedUp</c>, <c>InTransit</c>, <c>OutForDelivery</c>, <c>DeliveryFailed</c>, <c>Redelivery</c>, <c>Returning</c>}.
    /// Áp ⇒ <c>Status = T</c>, <c>StatusSource = Manual</c>; KHÔNG đặt <see cref="ConfirmedAtUtc"/>, KHÔNG đổi <see cref="LastProviderEventAtUtc"/>/<see cref="PendingConfirmStatus"/>.
    /// <paramref name="reason"/> bắt buộc (≤ <see cref="ShippingHubConsts.OverrideReasonMaxLength"/>) — lưu ở audit ABP (bảng không có cột lý do);
    /// <paramref name="nowUtc"/> giữ theo chữ ký arch §5.5 (<c>ShpShipments</c> không có cột thời điểm sửa — thời điểm vào dòng <c>manual:*</c> do bên gọi ghi).
    /// </summary>
    /// <exception cref="BusinessException"><c>0206</c> → <c>0208</c> → <c>0205</c> (theo thứ tự trên).</exception>
    /// <exception cref="ArgumentException"><paramref name="reason"/> rỗng/quá dài; enum lạ.</exception>
    public ProviderEventDecision OverrideStatus(ShipmentStatus target, string reason, DateTime nowUtc)
    {
        ShippingHubGuard.DefinedEnum(target, nameof(target));

        if (target is ShipmentStatus.Delivered or ShipmentStatus.Returned or ShipmentStatus.Cancelled)
        {
            throw new BusinessException(ShippingHubErrorCodes.ManualStatusNotAllowed)
                .WithData("from", Status.ToString())
                .WithData("to", target.ToString());
        }

        ShippingHubGuard.Required(reason, nameof(reason), ShippingHubConsts.OverrideReasonMaxLength);

        if (ShipmentDeliveryStateMachine.IsAbsorbing(Status))
        {
            throw new BusinessException(ShippingHubErrorCodes.ShipmentAlreadyTerminal)
                .WithData("from", Status.ToString())
                .WithData("to", target.ToString());
        }

        var from = Status;
        ShipmentDeliveryStateMachine.EnsureAllowed(from, target, ShipmentStatusSource.Manual);

        Status = target;
        StatusSource = ShipmentStatusSource.Manual;
        return new ProviderEventDecision(ProviderEventDecisionKind.Applied, from, target, SkippedSteps: false);
    }

    /// <summary>BR-004 — CHỈ đường đối soát: <c>Status</c> + <c>StatusSource = Reconciliation</c> + <c>ConfirmedAtUtc</c> cùng lúc; xoá trạng thái chờ. Đích <c>Delivered</c> ghi thêm <see cref="ProviderDeliveredAtUtc"/>.</summary>
    /// <param name="target"><c>Delivered</c> | <c>Returned</c>.</param>
    /// <param name="mocSuKienUtc">Mốc của CHÍNH sự kiện đang xác nhận — không lấy <see cref="LastProviderEventAtUtc"/>: webhook trước đó có thể mang mốc muộn hơn.</param>
    /// <param name="nowUtc">Thời điểm xác nhận.</param>
    private void XacNhanDoiSoat(ShipmentStatus target, DateTime mocSuKienUtc, DateTime nowUtc)
    {
        Status = target;
        StatusSource = ShipmentStatusSource.Reconciliation;
        ConfirmedAtUtc = nowUtc;
        PendingConfirmStatus = null;
        if (target == ShipmentStatus.Delivered)
        {
            // Kẹp với nowUtc để không bao giờ trái CK_ShpShipments_ProviderDeliveredAt; mốc trước lúc tạo vận đơn là vô lý ⇒ để trống.
            var moc = mocSuKienUtc < nowUtc ? mocSuKienUtc : nowUtc;
            ProviderDeliveredAtUtc = moc < CreatedAtUtc ? null : moc;
        }
    }

    /// <summary><c>WHERE Status = @expected</c> trong bộ nhớ: trạng thái hiện tại khác dự kiến ⇒ <c>0105</c> (E7 — đã có luồng khác ghi trước).</summary>
    private void EnsureCurrent(ShipmentStatus expectedStatus, ShipmentStatus target)
    {
        if (Status != expectedStatus)
        {
            throw new BusinessException(ShippingHubErrorCodes.InvalidStatusTransition)
                .WithData("from", Status.ToString())
                .WithData("expected", expectedStatus.ToString())
                .WithData("to", target.ToString());
        }
    }
}
