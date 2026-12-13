using System.Text.RegularExpressions;

namespace eCommerce.ShippingHub.Carriers;

/// <summary>
/// Hàm che <c>FailureMessage</c>/nội dung trả về của hãng TRƯỚC khi vào kết quả adapter, attempt hay log (BR-SHP-001-012, SRS §12) — khuôn
/// <c>PaymentTransaction.MaskSensitiveData</c> (PaymentHub; module ShippingHub không tham chiếu được nên sao chép KHUÔN, không sao chép mã).
/// 📌 Giảm thiểu, KHÔNG phải bảo đảm: không coi chuỗi đã che là "an toàn để in" (XC-005 BR-005). Hàm thuần, tất định, không ném.
/// Ba lớp: (1) trường JSON có tên nhạy cảm/PII (<c>"token":"…"</c>); (2) chuỗi số ≥ 9 chữ số (SĐT, số thẻ…) — giữ 4 số cuối; (3) các giá trị bí mật đã biết (token cấu hình) thay nguyên văn.
/// </summary>
public static class CarrierFailureMessageMasker
{
    /// <summary>Trần độ dài sau khi che (cột <c>FailureMessage</c> — <see cref="ShippingHubConsts.FailureMessageMaxLength"/>).</summary>
    public const int MaxLength = ShippingHubConsts.FailureMessageMaxLength;

    private const string Mask = "***";

    private static readonly Regex SensitiveJsonField = new(
        """(?i)("(?:password|secret|client_secret|token|api_token|access_token|refresh_token|authorization|otp|pin|card_?number|cvv|cvc|[a-z_]*phone|to_name|from_name|[a-z_]*address)"\s*:\s*")[^"]*(")""",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex LongDigitRun = new(@"\d(?:[ -]?\d){8,18}", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static string? Apply(string? message, params string?[] knownSecrets)
    {
        if (string.IsNullOrEmpty(message))
            return message;

        var masked = message;

        // Lớp 3 trước để token nằm lẻ trong chuỗi (không có khoá JSON) cũng mất.
        foreach (var secret in knownSecrets)
        {
            if (!string.IsNullOrEmpty(secret))
                masked = masked.Replace(secret, Mask, StringComparison.Ordinal);
        }

        masked = SensitiveJsonField.Replace(masked, "$1" + Mask + "$2");
        masked = LongDigitRun.Replace(masked, m => Mask + m.Value[^4..]);

        return masked.Length <= MaxLength ? masked : masked[..MaxLength];
    }
}
