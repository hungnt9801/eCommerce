using System.ComponentModel.DataAnnotations;
using eCommerce.ShippingHub.Carriers;
using Volo.Abp.Application.Dtos;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// Đầu vào tạo vận đơn — CHỈ <c>Note</c> (<c>D-108</c>, BR-021): địa chỉ, người nhận, COD, tiền tệ, dòng hàng đọc từ ĐƠN qua hợp đồng Sales,
/// KHÔNG nhận từ API (nhân viên kho gõ COD khác đơn ⇒ hãng thu hộ sai tiền mà không guard nào chặn).
/// </summary>
public class CreateShipmentDto
{
    /// <summary>Ghi chú gửi hãng (tuỳ chọn). Không lưu ở <c>ShpShipments</c> (không có cột) — chỉ đi vào lời gọi hãng của lần gọi HTTP này.</summary>
    [StringLength(500)]
    public string? Note { get; set; }
}

/// <summary>
/// Vận đơn (SRS §6.2 response mẫu + <c>D-520</c>). 🔒 KHÔNG lộ <c>LastProviderEventAtUtc</c>/<c>PendingConfirmStatus</c> (nội bộ <c>SHP-002</c>) và KHÔNG mang snapshot giao hàng (PII, nợ ẩn danh <c>ADDR-004</c>).
/// <c>SHP-002</c> thêm trường theo kiểu additive. Tiền là <c>decimal</c> + mã tiền tệ; <c>ShippingFee</c> <c>null</c> cho tới khi hãng báo phí (G3).
/// </summary>
public class ShipmentDto : EntityDto<Guid>
{
    public Guid OrderId { get; set; }
    public string? OrderNumber { get; set; }
    public string? ChannelCode { get; set; }
    public string ProviderCode { get; set; } = default!;
    public int Generation { get; set; }
    public string ClientOrderCode { get; set; } = default!;

    /// <summary><c>null</c> cho tới khi <c>Created</c> (D-517 (3)): "có mã ⇔ đã <c>Created</c>".</summary>
    public string? ProviderTrackingCode { get; set; }

    public ShipmentStatus Status { get; set; }
    public ShipmentStatusSource StatusSource { get; set; }
    public decimal? ShippingFee { get; set; }
    public string? ShippingFeeCurrency { get; set; }
    public decimal? EstimatedShippingFee { get; set; }
    public decimal CodAmount { get; set; }
    public string CodCurrency { get; set; } = default!;
    public int SubmitAttemptCount { get; set; }
    public int? TotalWeightGrams { get; set; }
    public DateTime? SlaDueAtUtc { get; set; }
    public string? FailureCode { get; set; }
    public string? FailureReason { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    /// <summary>
    /// <b>Gợi ý UI tại lúc đọc</b> (<c>D-520</c>) = <c>Shipment.CoTheHuy()</c> — gán ở MỘT hàm map entity → DTO cho mọi đường trả <see cref="ShipmentDto"/>.
    /// Không thay guard: <c>CancelShipmentAsync</c> vẫn kiểm lại trước lời gọi hãng và NÉM <c>0105</c>. Không gộp permission <c>Cancel</c>.
    /// </summary>
    public bool CanCancel { get; set; }
}

/// <summary>Lọc danh sách vận đơn (SRS §6.1 <c>GetShipmentsInput</c>; <c>shp-002</c> §6.1: trạng thái/hãng/khoảng ngày/đơn). Thứ tự CỐ ĐỊNH (D-523 (12)): <c>CreatedAtUtc</c> ↓, <c>Generation</c> ↓, <c>Id</c> ↓ — không có <c>Sorting</c> (tham số công khai mà server bỏ qua là hợp đồng nói dối).</summary>
public class GetShipmentsInput : PagedResultRequestDto
{
    public Guid? OrderId { get; set; }
    public ShipmentStatus? Status { get; set; }

    [StringLength(32)]
    public string? ProviderCode { get; set; }

    public DateTime? CreatedFromUtc { get; set; }
    public DateTime? CreatedToUtc { get; set; }
}

/// <summary>
/// Một dòng nhật ký gọi hãng (<c>ShpShipmentCreateAttempts</c>) — CHỈ ĐỌC. <c>ProviderTrackingCode</c> (<c>D-517</c> (4), S16): mã hãng trả ở lần gọi đó,
/// gồm ca "có mã, thiếu phí" (S11) mà <see cref="ShipmentDto.ProviderTrackingCode"/> vẫn <c>null</c>. <c>FailureMessage</c> đã che (BR-012).
/// </summary>
public class ShipmentCreateAttemptDto : EntityDto<Guid>
{
    public Guid ShipmentId { get; set; }

    /// <summary>≥ 1 cho lần thử tạo; <c>0</c> cho dòng huỷ (<see cref="ShipmentAttemptResult.Cancelled"/>).</summary>
    public int AttemptNo { get; set; }

    public string ClientOrderCode { get; set; } = default!;
    public ShipmentAttemptResult Result { get; set; }
    public string? ProviderTrackingCode { get; set; }
    public string? FailureCode { get; set; }
    public string? FailureMessage { get; set; }
    public int DurationMs { get; set; }
    public string? CorrelationId { get; set; }
    public DateTime OccurredAtUtc { get; set; }
}
