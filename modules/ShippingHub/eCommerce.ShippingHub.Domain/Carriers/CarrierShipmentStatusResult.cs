namespace eCommerce.ShippingHub.Carriers;

/// <summary>
/// Kết quả ĐỌC trạng thái vận đơn ở hãng (<see cref="IShippingCarrierStatusReader"/>; <c>SHP-002-arch</c> §3.4). Bất biến khuôn <c>D-129</c> — dựng sai ⇒ <see cref="ArgumentException"/> (lỗi lập trình):
/// <c>Success = true</c> ⇒ <c>FailureKind = None</c> ∧ <c>FailureCode = null</c>; <c>Found = true</c> ⇒ <c>Success</c> ∧ <c>ProviderStatusCode</c> khác rỗng;
/// <c>Success = true, Found = false</c> = hãng xác nhận KHÔNG có vận đơn (mọi trường trạng thái/COD đều <c>null</c>); <c>Success = false</c> ⇒ <c>Found = false</c> ∧ <c>FailureKind ≠ None</c> ∧ <c>FailureCode</c> khác rỗng.
/// COD: có <see cref="CodAmount"/> ⇒ bắt buộc <see cref="CodCurrency"/> (ISO-4217, KHÔNG mượn loại tiền của ta — <c>D-544</c> Q5); không có ⇒ <see cref="CodCurrency"/> cũng <c>null</c>.
/// 📌 <see cref="Reason"/> (tham số CUỐI của hàm khởi tạo, <c>D-546</c> (1)) là lý do hãng gửi kèm — CHỈ cờ trong bộ nhớ: <c>ShipmentReconciler</c> dùng <c>!string.IsNullOrWhiteSpace(Reason)</c> làm <c>hasCarrierReason</c>
/// để chứng minh guard #4 của <c>DeliveryFailed</c> (thiếu ⇒ <c>ApplyProviderEvent</c> NÉM <c>0205</c> <c>MissingCarrierReason</c>, fail-closed); khác <c>null</c> chỉ khi <c>Success ∧ Found</c>; không lưu/log/ETO/DTO.
/// </summary>
public sealed record CarrierShipmentStatusResult
{
    public bool Success { get; }
    public bool Found { get; }
    public string? ProviderStatusCode { get; }

    /// <summary>Thời điểm hãng báo trạng thái (UTC; không <see cref="DateTimeKind.Local"/>). <c>null</c> ⇒ đối soát dùng thời điểm nhận làm mốc #14.</summary>
    public DateTime? ProviderOccurredAtUtc { get; }

    public decimal? CodAmount { get; }
    public string? CodCurrency { get; }
    public CarrierFailureKind FailureKind { get; }
    public string? FailureCode { get; }
    public string? FailureMessage { get; }

    /// <summary>
    /// Lý do hãng gửi kèm (vd <c>DeliveryFailed</c>) — CHỈ trong bộ nhớ, dùng làm CỜ <c>hasCarrierReason</c> (<c>D-546</c> (1)); <b>không</b> lưu/log/ETO/DTO/<c>RawPayloadMasked</c> (P7). Khác <c>null</c> chỉ khi <c>Success ∧ Found</c>.
    /// </summary>
    public string? Reason { get; }

    public CarrierShipmentStatusResult(
        bool success,
        bool found,
        string? providerStatusCode,
        DateTime? providerOccurredAtUtc,
        decimal? codAmount,
        string? codCurrency,
        CarrierFailureKind failureKind,
        string? failureCode,
        string? failureMessage,
        string? reason = null)
    {
        ShippingHubGuard.DefinedEnum(failureKind, nameof(failureKind));
        if (success)
        {
            if (failureKind != CarrierFailureKind.None || failureCode is not null)
                throw new ArgumentException("Success = true ⇒ FailureKind = None và FailureCode = null (D-129).", nameof(success));

            if (found)
            {
                ShippingHubGuard.Required(providerStatusCode, nameof(providerStatusCode), ShippingHubConsts.ProviderStatusCodeMaxLength);
                if (providerOccurredAtUtc is { Kind: DateTimeKind.Local })
                    throw new ArgumentException("ProviderOccurredAtUtc phải là UTC (không Local).", nameof(providerOccurredAtUtc));
                if (codAmount is < 0m)
                    throw new ArgumentOutOfRangeException(nameof(codAmount), "COD không được âm.");
                if (codAmount is null && codCurrency is not null)
                    throw new ArgumentException("Không có CodAmount thì CodCurrency phải null.", nameof(codCurrency));
                if (codAmount is not null)
                    ShippingHubGuard.CurrencyCode(codCurrency, nameof(codCurrency));
            }
            else if (providerStatusCode is not null || providerOccurredAtUtc is not null || codAmount is not null || codCurrency is not null)
            {
                throw new ArgumentException("Found = false ⇒ mọi trường trạng thái/COD phải null.", nameof(found));
            }
        }
        else
        {
            if (found)
                throw new ArgumentException("Success = false ⇒ Found = false.", nameof(found));
            if (failureKind == CarrierFailureKind.None || string.IsNullOrWhiteSpace(failureCode))
                throw new ArgumentException("Success = false ⇒ FailureKind ≠ None và FailureCode khác rỗng (D-129).", nameof(failureKind));
            if (providerStatusCode is not null || providerOccurredAtUtc is not null || codAmount is not null || codCurrency is not null)
                throw new ArgumentException("Success = false ⇒ mọi trường trạng thái/COD phải null.", nameof(success));
        }

        if (reason is not null && !(success && found))
            throw new ArgumentException("Reason chỉ được khác null khi Success ∧ Found (D-546 (1), khuôn D-129).", nameof(reason));

        Success = success;
        Found = found;
        ProviderStatusCode = providerStatusCode;
        ProviderOccurredAtUtc = providerOccurredAtUtc;
        CodAmount = codAmount;
        CodCurrency = codCurrency;
        FailureKind = failureKind;
        FailureCode = failureCode;
        FailureMessage = failureMessage;
        Reason = reason;
    }

    /// <summary>Hãng xác nhận KHÔNG có vận đơn với mã này (<c>Success = true, Found = false</c>).</summary>
    public static CarrierShipmentStatusResult NotFound()
        => new(true, false, null, null, null, null, CarrierFailureKind.None, null, null);

    /// <summary>Hãng trả trạng thái: <paramref name="providerStatusCode"/> khác rỗng; <paramref name="cod"/> + <paramref name="currency"/> cùng có hoặc cùng <c>null</c>.</summary>
    public static CarrierShipmentStatusResult Status(string providerStatusCode, DateTime? occurredAtUtc, decimal? cod, string? currency, string? reason = null)
        => new(true, true, providerStatusCode, occurredAtUtc, cod, currency, CarrierFailureKind.None, null, null, reason);

    public static CarrierShipmentStatusResult Failure(CarrierFailureKind kind, string failureCode, string? failureMessage)
        => new(false, false, null, null, null, null, kind, failureCode, failureMessage);
}
