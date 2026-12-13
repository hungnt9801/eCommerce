namespace eCommerce.ShippingHub.Carriers;

/// <summary>
/// Kết quả TRA vận đơn theo <c>ClientOrderCode</c> (<see cref="IShippingCarrierLookup"/>). 🔶 SRS §6.1 nêu tên kiểu nhưng KHÔNG khai trường ⇒ hình dạng dưới đây là
/// <b>đề xuất của BE lát <c>W20-2e</c></b> (cùng khuôn lỗi <c>D-129</c>), chờ BA chốt; hôm nay KHÔNG adapter nào cài ⇒ chưa có người dùng thật.
/// Bất biến (ném <see cref="ArgumentException"/> nếu dựng sai): <c>Success = true</c> ⇒ <c>FailureKind = None</c> ∧ <c>FailureCode = null</c>;
/// <c>Found = true</c> ⇒ <c>Success</c> ∧ mã vận đơn khác rỗng; <c>Success = false</c> ⇒ <c>Found = false</c> ∧ <c>FailureKind ≠ None</c> ∧ <c>FailureCode</c> khác rỗng.
/// <c>Success = true, Found = false</c> = hãng xác nhận KHÔNG có vận đơn với mã này.
/// </summary>
public sealed record CarrierLookupResult
{
    public bool Success { get; }
    public bool Found { get; }
    public string? ProviderTrackingCode { get; }
    public decimal? ActualShippingFee { get; }
    public string? CurrencyCode { get; }
    public string? FailureCode { get; }
    public CarrierFailureKind FailureKind { get; }
    public string? FailureMessage { get; }

    public CarrierLookupResult(
        bool success,
        bool found,
        string? providerTrackingCode,
        decimal? actualShippingFee,
        string? currencyCode,
        string? failureCode,
        CarrierFailureKind failureKind,
        string? failureMessage)
    {
        ShippingHubGuard.DefinedEnum(failureKind, nameof(failureKind));
        if (success)
        {
            if (failureKind != CarrierFailureKind.None || failureCode is not null)
                throw new ArgumentException("Success = true ⇒ FailureKind = None và FailureCode = null (D-129).", nameof(success));
            if (found && string.IsNullOrWhiteSpace(providerTrackingCode))
                throw new ArgumentException("Found = true ⇒ ProviderTrackingCode bắt buộc.", nameof(providerTrackingCode));
            if (actualShippingFee is < 0m)
                throw new ArgumentOutOfRangeException(nameof(actualShippingFee), "Phí không được âm.");
        }
        else
        {
            if (found)
                throw new ArgumentException("Success = false ⇒ Found = false.", nameof(found));
            if (failureKind == CarrierFailureKind.None || string.IsNullOrWhiteSpace(failureCode))
                throw new ArgumentException("Success = false ⇒ FailureKind ≠ None và FailureCode khác rỗng (D-129).", nameof(failureKind));
        }

        Success = success;
        Found = found;
        ProviderTrackingCode = providerTrackingCode;
        ActualShippingFee = actualShippingFee;
        CurrencyCode = currencyCode;
        FailureCode = failureCode;
        FailureKind = failureKind;
        FailureMessage = failureMessage;
    }

    public static CarrierLookupResult NotFound() => new(true, false, null, null, null, null, CarrierFailureKind.None, null);

    public static CarrierLookupResult Existing(string providerTrackingCode, decimal? actualShippingFee, string? currencyCode)
        => new(true, true, providerTrackingCode, actualShippingFee, currencyCode, null, CarrierFailureKind.None, null);

    public static CarrierLookupResult Failure(CarrierFailureKind kind, string failureCode, string? failureMessage)
        => new(false, false, null, null, null, failureCode, kind, failureMessage);
}
