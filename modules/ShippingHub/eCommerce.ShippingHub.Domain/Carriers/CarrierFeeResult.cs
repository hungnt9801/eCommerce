namespace eCommerce.ShippingHub.Carriers;

/// <summary>
/// Kết quả TÍNH PHÍ (<c>D-129</c>) — <b>nguyên văn</b> <c>SHP-001</c> §6.1, cùng khuôn lỗi với <see cref="CarrierCreateShipmentResult"/>/<see cref="CarrierCancelResult"/>.
/// Bất biến giữ Ở CTOR (KHÔNG để từng adapter tự giữ; dựng sai ⇒ NÉM, lỗi lập trình):
/// <c>Success = true</c> ⇔ <c>FailureKind = None</c> ∧ <c>Fee ≠ null</c> ∧ <c>Fee ≥ 0</c> ∧ <c>CurrencyCode</c> khác rỗng ∧ <c>FailureCode = null</c>;
/// <c>Success = false</c> ⇒ <c>FailureKind ≠ None</c> ∧ <c>FailureCode</c> khác rỗng ∧ <c>Fee = null</c> (không có "phí một nửa").
/// <c>FailureMessage</c> ĐÃ CHE (BR-012). Chỉ <c>Success = true</c> mới được ghi cache (BR-024, <c>D-116</c>). Thuộc tính chỉ-đọc ⇒ <c>with</c> không bỏ qua bất biến.
/// </summary>
public sealed record CarrierFeeResult
{
    public bool Success { get; }
    public decimal? Fee { get; }
    public string? CurrencyCode { get; }
    public string? FailureCode { get; }
    public CarrierFailureKind FailureKind { get; }
    public string? FailureMessage { get; }

    public CarrierFeeResult(
        bool success,
        decimal? fee,
        string? currencyCode,
        string? failureCode,
        CarrierFailureKind failureKind,
        string? failureMessage)
    {
        ShippingHubGuard.DefinedEnum(failureKind, nameof(failureKind));
        if (success)
        {
            if (failureKind != CarrierFailureKind.None)
                throw new ArgumentException("Success = true ⇒ FailureKind = None (D-129).", nameof(failureKind));
            if (fee is null)
                throw new ArgumentException("Success = true ⇒ Fee bắt buộc (D-129).", nameof(fee));
            if (fee < 0m)
                throw new ArgumentOutOfRangeException(nameof(fee), fee, "Fee không được âm (D-129).");
            if (string.IsNullOrWhiteSpace(currencyCode))
                throw new ArgumentException("Success = true ⇒ CurrencyCode bắt buộc (D-129).", nameof(currencyCode));
            if (failureCode is not null)
                throw new ArgumentException("Success = true ⇒ FailureCode = null (D-129).", nameof(failureCode));
        }
        else
        {
            if (failureKind == CarrierFailureKind.None)
                throw new ArgumentException("Success = false ⇒ FailureKind ≠ None (D-129).", nameof(failureKind));
            if (string.IsNullOrWhiteSpace(failureCode))
                throw new ArgumentException("Success = false ⇒ FailureCode khác rỗng (D-129).", nameof(failureCode));
            if (fee is not null)
                throw new ArgumentException("Success = false ⇒ Fee = null — không có \"phí một nửa\" (D-129).", nameof(fee));
        }

        Success = success;
        Fee = fee;
        CurrencyCode = currencyCode;
        FailureCode = failureCode;
        FailureKind = failureKind;
        FailureMessage = failureMessage;
    }

    public static CarrierFeeResult Ok(decimal fee, string currencyCode)
        => new(true, fee, currencyCode, null, CarrierFailureKind.None, null);

    public static CarrierFeeResult Failure(CarrierFailureKind kind, string failureCode, string? failureMessage)
        => new(false, null, null, failureCode, kind, failureMessage);
}
