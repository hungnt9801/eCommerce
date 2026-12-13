namespace eCommerce.ShippingHub.Carriers;

/// <summary>
/// Đầu vào TẠO vận đơn — <b>nguyên văn</b> <c>SHP-001</c> §6.1 (<c>D-131</c>/BR-027): dựng ĐÚNG MỘT LẦN bởi một hàm dựng ở app, dưới khoá, TRƯỚC khi commit <c>Submitting</c>;
/// provider nhận nguyên instance, CẤM dựng lại / tra cửa mã lần hai. <c>ClientOrderCode</c> là khoá chống trùng ỔN ĐỊNH (BR-003).
/// <c>CodAmountMinorUnits</c> là số NGUYÊN minor units, KHÔNG decimal (BR-008).
/// Bất biến (dựng sai ⇒ NÉM lỗi lập trình): <c>ClientOrderCode</c>/<c>CorrelationId</c> khác rỗng và trong độ dài cột; <c>ToAddress</c>/<c>FromAddress</c>/<c>Items</c> khác null (phần tử khác null);
/// <c>TotalWeightGrams &gt; 0</c> (0110 đã kiểm ở Pha 0); <c>CodAmountMinorUnits ≥ 0</c>; <c>CurrencyCode</c> khớp <c>^[A-Z]{3}$</c>.
/// 📌 Giới hạn riêng của hãng (GHN ≤ 50 ký tự cho <c>ClientOrderCode</c>) do ADAPTER kiểm — ném, cấm cắt/băm (<c>D-109</c> (1)).
/// </summary>
public sealed record CarrierCreateShipmentRequest
{
    public string ClientOrderCode { get; }
    public CarrierAddress ToAddress { get; }
    public CarrierAddress FromAddress { get; }
    public int TotalWeightGrams { get; }
    public long CodAmountMinorUnits { get; }
    public string CurrencyCode { get; }
    public string? ProviderServiceId { get; }
    public string? Note { get; }
    public IReadOnlyList<CarrierShipmentItem> Items { get; }
    public string CorrelationId { get; }

    public CarrierCreateShipmentRequest(
        string clientOrderCode,
        CarrierAddress toAddress,
        CarrierAddress fromAddress,
        int totalWeightGrams,
        long codAmountMinorUnits,
        string currencyCode,
        string? providerServiceId,
        string? note,
        IReadOnlyList<CarrierShipmentItem> items,
        string correlationId)
    {
        ClientOrderCode = ShippingHubGuard.Required(clientOrderCode, nameof(clientOrderCode), ShippingHubConsts.ClientOrderCodeMaxLength);
        ToAddress = toAddress ?? throw new ArgumentNullException(nameof(toAddress));
        FromAddress = fromAddress ?? throw new ArgumentNullException(nameof(fromAddress));
        if (totalWeightGrams <= 0)
            throw new ArgumentOutOfRangeException(nameof(totalWeightGrams), totalWeightGrams, "TotalWeightGrams phải > 0.");
        if (codAmountMinorUnits < 0)
            throw new ArgumentOutOfRangeException(nameof(codAmountMinorUnits), codAmountMinorUnits, "CodAmountMinorUnits không được âm.");
        CurrencyCode = ShippingHubGuard.CurrencyCode(currencyCode, nameof(currencyCode));
        ProviderServiceId = ShippingHubGuard.Optional(providerServiceId, nameof(providerServiceId), ShippingHubConsts.ProviderServiceIdMaxLength);
        ArgumentNullException.ThrowIfNull(items);
        if (items.Any(i => i is null))
            throw new ArgumentException("Items không được chứa phần tử null.", nameof(items));
        CorrelationId = ShippingHubGuard.Required(correlationId, nameof(correlationId), ShippingHubConsts.CorrelationIdMaxLength);

        TotalWeightGrams = totalWeightGrams;
        CodAmountMinorUnits = codAmountMinorUnits;
        Note = note;
        Items = items.ToArray();
    }
}
