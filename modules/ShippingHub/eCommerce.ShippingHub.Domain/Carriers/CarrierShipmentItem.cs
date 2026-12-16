namespace eCommerce.ShippingHub.Carriers;

/// <summary>
/// Một dòng hàng gửi hãng — <b>nguyên văn</b> <c>SHP-001</c> §6.1. <c>Quantity</c> là <c>decimal(18,3)</c> (<c>D-31</c>); <c>WeightGrams</c> là cân nặng MỘT đơn vị (gram, int).
/// Bất biến: <c>Sku</c> khác rỗng, <c>Quantity &gt; 0</c> (BR-023), <c>WeightGrams ≥ 0</c> (SKU 0 g hợp lệ — tổng kiểm ở <c>ShipmentWeight</c>).
/// </summary>
public sealed record CarrierShipmentItem
{
    public string Sku { get; }
    public decimal Quantity { get; }
    public int WeightGrams { get; }

    public CarrierShipmentItem(string sku, decimal quantity, int weightGrams)
    {
        Sku = ShippingHubGuard.Required(sku, nameof(sku), ShippingHubConsts.DisplayNameMaxLength);
        if (quantity <= 0m)
            throw new ArgumentOutOfRangeException(nameof(quantity), quantity, "Quantity phải > 0 (BR-023).");
        if (weightGrams < 0)
            throw new ArgumentOutOfRangeException(nameof(weightGrams), weightGrams, "WeightGrams không được âm.");

        Quantity = quantity;
        WeightGrams = weightGrams;
    }
}
