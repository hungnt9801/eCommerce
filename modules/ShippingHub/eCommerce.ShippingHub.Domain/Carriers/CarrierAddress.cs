namespace eCommerce.ShippingHub.Carriers;

/// <summary>
/// Địa chỉ TRUNG TÍNH — mang CẢ 2 cấp và 3 cấp (ADR-06), KHÔNG có trường riêng của GHN — <b>nguyên văn</b> <c>SHP-001</c> §6.1. Các trường <c>*Code</c> là MÃ CỦA HÃNG
/// từ cửa mã <c>D-110</c> (BR-020). 🔒 <c>D-108</c>: tên/SĐT/địa chỉ lấy từ SNAPSHOT trên đơn, KHÔNG từ DTO vào của API (BR-021).
/// Bất biến (<c>D-129</c> tinh thần: dựng sai ⇒ lỗi lập trình): <c>RecipientName</c>/<c>RecipientPhone</c>/<c>AddressLine</c> khác rỗng.
/// </summary>
public sealed record CarrierAddress
{
    public string RecipientName { get; }
    public string RecipientPhone { get; }
    public string AddressLine { get; }
    public string? ProvinceCode { get; }
    public string? ProvinceName { get; }
    /// <summary>Cấp huyện — <c>null</c> với mô hình 2 cấp.</summary>
    public string? DistrictCode { get; }
    public string? DistrictName { get; }
    public string? WardCode { get; }
    public string? WardName { get; }

    public CarrierAddress(
        string recipientName,
        string recipientPhone,
        string addressLine,
        string? provinceCode,
        string? provinceName,
        string? districtCode,
        string? districtName,
        string? wardCode,
        string? wardName)
    {
        RecipientName = ShippingHubGuard.Required(recipientName, nameof(recipientName), ShippingHubConsts.RecipientNameMaxLength);
        RecipientPhone = ShippingHubGuard.Required(recipientPhone, nameof(recipientPhone), ShippingHubConsts.RecipientPhoneMaxLength);
        AddressLine = ShippingHubGuard.Required(addressLine, nameof(addressLine), ShippingHubConsts.DeliveryDiaChiDayDuMaxLength);
        ProvinceCode = provinceCode;
        ProvinceName = provinceName;
        DistrictCode = districtCode;
        DistrictName = districtName;
        WardCode = wardCode;
        WardName = wardName;
    }
}
