using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Dtos;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// Ước tính phí <b>THEO ĐƠN</b> (<c>D-108</c>): CHỈ <c>OrderId</c> — địa chỉ/COD/dòng hàng/cân đọc từ đơn qua hợp đồng Sales, KHÔNG nhận từ API (TC-36 quét DTO này).
/// </summary>
public class EstimateOrderShippingFeeDto
{
    [Required]
    public Guid OrderId { get; set; }
}

/// <summary>
/// Ước tính phí <b>CHO GIỎ</b> (chưa có đơn — ngoại lệ duy nhất của <c>D-108</c> (3)): nhận <c>AddressId</c> (đọc <c>IAddressDirectory.TimTheoIdAsync</c>) + tổng cân (gram).
/// Chỉ ước tính, không chốt (ADR-04); không có COD (<c>CodAmountMinorUnits = null</c>).
/// </summary>
public class EstimateCartShippingFeeDto
{
    [Required]
    public Guid AddressId { get; set; }

    /// <summary>Tổng cân nặng giỏ (gram, số nguyên ≥ 1).</summary>
    [Range(1, int.MaxValue)]
    public int TotalWeightGrams { get; set; }
}

/// <summary>
/// Kết quả ước tính phí (SRS §6.1): ⚠️ <b>luôn</b> <c>IsEstimate = true</c> — <b>cấm</b> dùng để chốt sổ (ADR-04). Hãng lỗi KHÔNG làm ném lỗi cứng cho checkout (BR-025, <c>D-129</c>):
/// <c>Fee = null</c> + <c>FailureReason</c> = mã lỗi (<c>eCommerce:Shipping:01xx</c>) + <c>FailureMessage</c> đã che (BR-012, trung tính — server không bản địa hoá, <c>D-524</c>); kết quả lỗi KHÔNG được cache.
/// </summary>
public class ShippingFeeEstimateDto
{
    public decimal? Fee { get; set; }
    public string? CurrencyCode { get; set; }
    public bool IsEstimate { get; set; } = true;
    public string ProviderCode { get; set; } = default!;
    public DateTime EstimatedAtUtc { get; set; }
    public string? FailureReason { get; set; }
    public string? FailureMessage { get; set; }
}
