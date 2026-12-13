namespace eCommerce.ShippingHub;

/// <summary>
/// <b>MÃ LỖI CỦA MODULE SHIPPINGHUB</b> (<c>SHP-001</c> §6.3, <c>D-114</c> Q7) — dải <c>eCommerce:Shipping:01xx</c> của <c>SHP-001</c>
/// (<c>SHP-002</c> = <c>02xx</c>, <c>SHP-003</c> = <c>03xx</c>, <c>SHP-004</c> = <c>04xx</c>, cùng khai trong class này khi tới lượt).
/// Module <b>tự sở hữu</b> hằng (mẫu <c>LoyaltyErrorCodes</c>); chỉ khai hằng — logic ném lỗi ở Domain/Application.
/// Map HTTP ở khối map của Host (lát <c>W20-2f</c>): mã không map ⇒ ABP trả <c>403</c> bị hiểu thành "không có quyền".
/// 🚫 <c>eCommerce:Lock:0001</c> là mã của <c>XC-003</c>, KHÔNG thuộc class này.
/// </summary>
public static class ShippingHubErrorCodes
{
    /// <summary>Hãng chưa được cấu hình (thiếu <c>BaseUrl</c>/token/<c>ShopId</c>/<c>FromAddress</c>) — fail-closed. HTTP <c>400</c>.</summary>
    public const string CarrierNotConfigured = "eCommerce:Shipping:0101";

    /// <summary>Địa chỉ không hợp lệ với mô hình địa chỉ của hãng / lỗi cửa mã <c>Address</c> (<c>D-110</c>). HTTP <c>400</c>.</summary>
    public const string InvalidAddressForCarrier = "eCommerce:Shipping:0102";

    /// <summary>
    /// Hãng từ chối <b>yêu cầu</b> (tính phí / tạo / huỷ) mà adapter không có mã riêng; hoặc "thành công" thiếu mã-phí-tiền tệ (<c>D-130</c>, S11/S17); hoặc từ chối kèm mã vận đơn hợp lệ (S18).
    /// Nghĩa theo <c>D-519</c> (1) — giá trị, tên hằng và HTTP <c>400</c> không đổi. Thông điệp: <c>Hãng vận chuyển từ chối yêu cầu: {reason}.</c>
    /// </summary>
    public const string CarrierRejected = "eCommerce:Shipping:0103";

    /// <summary>Vượt trần <c>MaxSubmitAttempts</c> — cần người xử lý. HTTP <c>409</c>.</summary>
    public const string SubmitAttemptsExceeded = "eCommerce:Shipping:0104";

    /// <summary>Chuyển trạng thái không hợp lệ / <c>UPDATE … WHERE Status</c> 0 dòng. HTTP <c>409</c>.</summary>
    public const string InvalidStatusTransition = "eCommerce:Shipping:0105";

    /// <summary>Yêu cầu đổi COD (cấm tự động hoá — ADR-07). HTTP <c>400</c>.</summary>
    public const string CodChangeNotAllowed = "eCommerce:Shipping:0106";

    /// <summary><c>DonChuaCoDiaChiGiao</c> — đơn thiếu snapshot giao hàng (<c>D-108</c>). HTTP <c>400</c>.</summary>
    public const string DonChuaCoDiaChiGiao = "eCommerce:Shipping:0107";

    /// <summary><c>VanDonCuChuaRoKetQua</c> — vận đơn trước chưa rõ kết quả tại hãng (<c>D-109</c>). HTTP <c>409</c>.</summary>
    public const string VanDonCuChuaRoKetQua = "eCommerce:Shipping:0108";

    /// <summary><c>DonChuaChotCod</c> — <c>Order.CodAmount = null</c> (Q18, <c>D-114</c>). HTTP <c>400</c>.</summary>
    public const string DonChuaChotCod = "eCommerce:Shipping:0109";

    /// <summary><c>DonThieuCanNang</c> — không xác định được cân nặng đơn (Q5, <c>D-114</c>). HTTP <c>400</c>.</summary>
    public const string DonThieuCanNang = "eCommerce:Shipping:0110";

    /// <summary><c>CodKhongLaSoNguyenVnd</c> — COD có phần thập phân khi đổi sang số nguyên VND (Q17, <c>D-114</c>). HTTP <c>400</c>.</summary>
    public const string CodKhongLaSoNguyenVnd = "eCommerce:Shipping:0111";

    /// <summary><c>CanNangVuotGioiHan</c> — Σ cân nặng vượt <c>int.MaxValue</c> (BR-023, <c>D-116</c>). HTTP <c>400</c>.</summary>
    public const string CanNangVuotGioiHan = "eCommerce:Shipping:0112";

    /// <summary><c>HangKhongPhanHoi</c> — adapter GHN lỗi tạm thời (5xx/timeout/mạng) (<c>D-512</c>). HTTP <c>502</c>.</summary>
    public const string HangKhongPhanHoi = "eCommerce:Shipping:0113";
}
