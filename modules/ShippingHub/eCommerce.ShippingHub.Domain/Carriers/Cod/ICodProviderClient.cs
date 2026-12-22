using eCommerce.ShippingHub.Shipments;

namespace eCommerce.ShippingHub.Carriers.Cod;

/// <summary>
/// Cổng đổi/đọc lại COD ở hãng — MỖI HÃNG MỘT IMPLEMENTATION (<c>shp-003</c> §6.1, <c>SHP-003-arch</c> §3.4). Yêu cầu OTP, trần COD và tập trạng thái cho đổi khác nhau theo hãng (BR-02).
/// 🔒 Code sản phẩm có <b>0</b> implementation: endpoint/OTP của GHN, GHTK chưa xác minh (Q1/Q2) và <c>D-630</c> cấm adapter mô phỏng ⇒ mọi mã hãng ra <c>0101</c>.
/// Mỗi lời gọi đổi chỉ gửi <b>đúng một</b> lần: không thử lại (Setting <c>MaxRetries</c> của <c>SHP-001</c> không áp ở đây — BR-11).
/// </summary>
public interface ICodProviderClient
{
    string ProviderCode { get; }

    /// <summary>Hãng có bắt OTP để đổi COD không, đọc từ cấu hình. <c>null</c> = chưa cấu hình ⇒ <c>0101</c>; CẤM coi <c>null</c> là <c>false</c>.</summary>
    bool? RequiresOtpToChangeCod { get; }

    /// <summary>Trần COD của hãng (đồng), đọc từ cấu hình.</summary>
    long? MaxCodAmountMinorUnits { get; }

    /// <summary>Hãng còn cho đổi COD khi vận đơn ở trạng thái này không.</summary>
    bool CanChangeCodInStatus(ShipmentStatus shipmentStatus);

    /// <summary>Bước 1 — yêu cầu hãng sinh và gửi OTP.</summary>
    Task<CodProviderOtpRequestResult> RequestOtpAsync(CodChangeRequest request, CancellationToken ct = default);

    /// <summary>Bước 2 — đổi COD kèm OTP. 🚨 <paramref name="otp"/> CẤM log, lưu, đưa vào kết quả hay thông điệp ngoại lệ (BR-04).</summary>
    Task<CodProviderChangeResult> ChangeCodWithOtpAsync(CodChangeRequest request, string otp, CancellationToken ct = default);

    /// <summary>Đổi một bước, chỉ khi <see cref="RequiresOtpToChangeCod"/> là <c>false</c>; ngược lại NÉM (lỗi lập trình).</summary>
    Task<CodProviderChangeResult> ChangeCodAsync(CodChangeRequest request, CancellationToken ct = default);

    /// <summary>Hãng có đường đọc lại COD không. Khác <c>true</c> ⇒ <c>0101</c>: không đọc lại được thì không bao giờ xác nhận được (BR-10).</summary>
    bool? SupportsReadBackCod { get; }

    /// <summary>Đọc COD hãng đang giữ. Gọi khi <see cref="SupportsReadBackCod"/> khác <c>true</c> ⇒ NÉM.</summary>
    Task<CodProviderSnapshot> ReadCodAsync(string providerTrackingCode, CancellationToken ct = default);
}

/// <summary>Chọn <see cref="ICodProviderClient"/> theo mã hãng (không phân biệt hoa/thường). Không có ⇒ <c>null</c> ⇒ bên gọi NÉM <c>0101</c> (fail-closed).</summary>
public interface ICodProviderClientFactory
{
    ICodProviderClient? TryGet(string providerCode);
}
