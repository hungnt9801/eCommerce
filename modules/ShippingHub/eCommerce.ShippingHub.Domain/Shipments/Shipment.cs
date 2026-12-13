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
    public ShipmentStatus? PendingConfirmStatus { get; private set; }
    public string? ProviderStatusCode { get; private set; }
    public DateTime? LastProviderEventAtUtc { get; private set; }
    public DateTime? SlaDueAtUtc { get; private set; }
    public int ReconcileAttemptCount { get; private set; }
    public DateTime? LastReconciledAtUtc { get; private set; }

    public decimal CodAmount { get; private set; }
    public string CodCurrency { get; private set; } = default!;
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
