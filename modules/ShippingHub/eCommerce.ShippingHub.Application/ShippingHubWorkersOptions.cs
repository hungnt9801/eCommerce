namespace eCommerce.ShippingHub;

/// <summary>
/// Cờ vận hành worker ShippingHub (<c>D-534</c>, <c>SHP-002-arch</c> §6) — bind section <see cref="Section"/>. <b>Mặc định <c>false</c></b> (an toàn): <c>false</c> ⇒ KHÔNG worker nào đăng ký
/// (không thử lại tạo vận đơn, không đối soát, không nhặt lại sự kiện) + MỘT log <c>Warning</c> lúc khởi động. Một cờ cho mọi worker, cấp process; không thay Setting/cờ hãng.
/// <c>appsettings.json</c> không khai; <c>appsettings.Development.json</c> bật; Production/Staging bật khi đủ điều kiện <c>D-534</c> (4).
/// </summary>
public class ShippingHubWorkersOptions
{
    public const string Section = "ShippingHub:Workers";

    public bool Enabled { get; set; }
}
