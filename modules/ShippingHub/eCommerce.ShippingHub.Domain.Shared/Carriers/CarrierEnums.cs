namespace eCommerce.ShippingHub.Carriers;

/// <summary>
/// Mô hình địa chỉ hãng hỗ trợ (<c>ShpCarriers.AddressModel</c>, <c>int</c>) — ADR-06. Số đích danh (SRS §5.2); chỉ thêm ở cuối.
/// </summary>
public enum CarrierAddressModel
{
    TwoLevel = 0,
    ThreeLevel = 1,
    Both = 2,
}

/// <summary>Nguồn số liệu bảng giá (<c>ShpShippingRates.Source</c>, <c>int</c>). Số đích danh (SRS §5.2); chỉ thêm ở cuối.</summary>
public enum ShippingRateSource
{
    Manual = 0,
    SyncedFromCarrier = 1,
}

/// <summary>
/// Loại lỗi của kết quả adapter hãng (SRS §6.1, <c>D-130</c>) — dùng ở entity/ETO/DTO. Số đích danh theo SRS; chỉ thêm ở cuối.
/// Không lưu thành cột riêng; ánh xạ sang <c>ShipmentAttemptResult</c> do <c>ShipmentFailureMapper</c> (lát <c>W20-2d</c>).
/// </summary>
public enum CarrierFailureKind
{
    None = 0,
    Business = 1,
    Transient = 2,
    Configuration = 3,
}
