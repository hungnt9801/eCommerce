namespace eCommerce.Address;

/// <summary>Cấu hình vận hành của `ADDR-003` (section `Address:Normalization`).</summary>
public class AddressNormalizationOptions
{
    public const string TenSection = "Address:Normalization";

    public const int NhipMacDinhPhut = 60;

    /// <summary>Nhịp worker lưới quét (phút). `&lt;= 0` ⇒ dùng mặc định.</summary>
    public int JobPeriodMinutes { get; set; } = NhipMacDinhPhut;
}
