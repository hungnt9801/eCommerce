using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace eCommerce.ShippingHub.Carriers;

/// <summary>
/// Hàm thuần lập khoá cache phí ước tính (BR-SHP-001-024, <c>SHP-001</c> §6.1, TC-58).
/// <list type="number">
/// <item>Không chuẩn hoá lại: nhận ĐÚNG cái provider nhận (trim/null-hoá ở bước dựng request).</item>
/// <item>Mã hoá KHÔNG va chạm, tiền tố độ dài từng trường, theo thứ tự <c>TenantId</c>, <c>ProviderCode</c>, rồi các trường của <see cref="CarrierFeeRequest"/>
/// theo thứ tự khai báo (trừ <c>CorrelationId</c>): <c>null ⇒ "-"</c>; giá trị ⇒ <c>"{n}:{v}"</c>, <c>n</c> = số byte UTF-8 của <c>v</c>.
/// <c>TenantId</c> dạng Guid <c>"N"</c>; số nguyên dạng bất biến văn hoá.</item>
/// <item>Khoá = <c>"shipping:fee-estimate:v1:"</c> + SHA-256 hex chữ thường của chuỗi (2).</item>
/// </list>
/// 🚨 CẤM ghép trần các trường bằng nối chuỗi/Join (va chạm: <c>(1250, 250000)</c> với <c>(12502, 50000)</c>). Đổi quy tắc ⇒ tăng <c>v1</c>.
/// </summary>
public static class FeeEstimateCacheKey
{
    public const string Prefix = "shipping:fee-estimate:v1:";

    private const string NullMarker = "-";

    public static string Build(Guid? tenantId, string providerCode, CarrierFeeRequest request)
    {
        ArgumentNullException.ThrowIfNull(providerCode);
        ArgumentNullException.ThrowIfNull(request);

        var sb = new StringBuilder(256);
        Append(sb, tenantId?.ToString("N"));
        Append(sb, providerCode);
        Append(sb, request.FromProvinceCode);
        Append(sb, request.FromDistrictCode);
        Append(sb, request.FromWardCode);
        Append(sb, request.ToProvinceCode);
        Append(sb, request.ToDistrictCode);
        Append(sb, request.ToWardCode);
        Append(sb, request.ProviderServiceId);
        Append(sb, request.TotalWeightGrams.ToString(CultureInfo.InvariantCulture));
        Append(sb, request.CodAmountMinorUnits?.ToString(CultureInfo.InvariantCulture));
        Append(sb, request.CurrencyCode);

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString()));
        return Prefix + Convert.ToHexStringLower(hash);
    }

    private static void Append(StringBuilder sb, string? value)
    {
        if (value is null)
        {
            sb.Append(NullMarker);
            return;
        }

        sb.Append(Encoding.UTF8.GetByteCount(value).ToString(CultureInfo.InvariantCulture)).Append(':').Append(value);
    }
}
