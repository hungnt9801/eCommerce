using Volo.Abp;

namespace eCommerce.ShippingHub.Carriers;

/// <summary>
/// Tương thích mô hình địa chỉ giữa cấu hình (<c>ShpCarriers.AddressModel</c>, DB — nguồn chọn số cấp mã cho builder) và điều hãng hỗ trợ (<c>SupportedAddressModel</c>, options) — <c>D-521</c> (6). Hàm thuần.
/// </summary>
public static class CarrierAddressModels
{
    /// <summary>Tương thích ⇔ bằng nhau <b>hoặc</b> hãng hỗ trợ <see cref="CarrierAddressModel.Both"/>.</summary>
    public static bool TuongThich(CarrierAddressModel cauHinh, CarrierAddressModel hangHoTro)
        => cauHinh == hangHoTro || hangHoTro == CarrierAddressModel.Both;

    /// <summary>Lệch ⇒ NÉM <c>0101</c> (<c>CarrierNotConfigured</c>, fail-closed) kèm <c>addressModel</c>/<c>supportedAddressModel</c>. Gọi ở Pha 0 — trước mọi ghi và lời gọi hãng.</summary>
    /// <exception cref="BusinessException"><c>eCommerce:Shipping:0101</c>.</exception>
    public static void EnsureTuongThich(string providerCode, CarrierAddressModel cauHinh, CarrierAddressModel hangHoTro)
    {
        if (!TuongThich(cauHinh, hangHoTro))
        {
            throw new BusinessException(ShippingHubErrorCodes.CarrierNotConfigured)
                .WithData("provider", providerCode)
                .WithData("addressModel", cauHinh.ToString())
                .WithData("supportedAddressModel", hangHoTro.ToString());
        }
    }
}
