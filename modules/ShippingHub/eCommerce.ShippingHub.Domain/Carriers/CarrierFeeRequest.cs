namespace eCommerce.ShippingHub.Carriers;

/// <summary>
/// Đầu vào TÍNH PHÍ — <b>nguyên văn</b> <c>SHP-001</c> §6.1. Chỉ MÃ HÃNG + số đo, KHÔNG có tên/SĐT/địa chỉ chữ (không PII, không làm vỡ khoá cache).
/// 🔑 Khoá cache phí (BR-024) = <c>TenantId</c> + <c>ProviderCode</c> + MỌI trường dưới đây TRỪ <see cref="CorrelationId"/> (xem <see cref="FeeEstimateCacheKey"/>).
/// <b>Thứ tự khai báo là hợp đồng</b> của hàm lập khoá — thêm/đổi thứ tự ⇒ tăng phiên bản khoá (<c>v1</c>).
/// 📌 Dựng ở lát <c>W20-2d</c> vì <see cref="FeeEstimateCacheKey"/> cần kiểu này; lát <c>W20-2e</c> dùng lại, KHÔNG dựng lại.
/// </summary>
public sealed record CarrierFeeRequest(
    string? FromProvinceCode,
    string? FromDistrictCode,
    string? FromWardCode,
    string? ToProvinceCode,
    string? ToDistrictCode,
    string? ToWardCode,
    string? ProviderServiceId,
    int TotalWeightGrams,
    long? CodAmountMinorUnits,
    string CurrencyCode,
    string CorrelationId);
