using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>Vận đơn</b> (<c>ShpShipments</c>) — do <c>SHP-001</c> tạo, <c>SHP-002</c> cập nhật trạng thái (ADR-09: MỘT chủ bảng, đủ cột
/// <c>shp-002</c> §5.2 ⇒ <c>WP-21</c> không cần <c>ALTER</c>). <c>OrderId</c> là <c>Guid</c> thô (0 FK sang Sales — B1).
///
/// 📌 Lát <c>W20-2c</c>: <b>chỉ dữ liệu + hàm khởi tạo</b> (Pha 1 = dòng <c>Draft</c>, <c>StatusSource = Command</c>, <c>SubmitAttemptCount = 0</c>).
/// Máy trạng thái (NÉM <c>0105</c>), <c>ClientOrderCode</c>, mapper… là lát <c>W20-2d</c> — tên mã đơn nhận từ bên gọi, không tự sinh ở đây.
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
}
