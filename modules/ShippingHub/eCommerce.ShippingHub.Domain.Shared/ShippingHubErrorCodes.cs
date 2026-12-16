namespace eCommerce.ShippingHub;

/// <summary>
/// <b>MÃ LỖI CỦA MODULE SHIPPINGHUB</b> (<c>SHP-001</c> §6.3, <c>D-114</c> Q7) — dải <c>eCommerce:Shipping:01xx</c> của <c>SHP-001</c>
/// (<c>SHP-002</c> = <c>02xx</c> — đã khai <c>0201</c>–<c>0210</c>; <c>SHP-003</c> = <c>03xx</c>, <c>SHP-004</c> = <c>04xx</c>, cùng khai trong class này khi tới lượt).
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

    // ── SHP-002 (dải 02xx — webhook / trạng thái vận đơn, SRS §6.2, SHP-002-arch §3.5, D-539). Map HTTP ở Host: cả 10 mã, 0 ngoại lệ ──

    /// <summary>IP nguồn ngoài allowlist của hãng. HTTP <c>403</c>. Thông điệp: <c>Nguồn gửi không được phép.</c></summary>
    public const string WebhookIpNotAllowed = "eCommerce:Shipping:0201";

    /// <summary><c>HashToken</c> sai/thiếu. HTTP <c>403</c>. Thông điệp: <c>Mã xác thực không hợp lệ.</c></summary>
    public const string WebhookBadToken = "eCommerce:Shipping:0202";

    /// <summary>Payload webhook sai định dạng / thiếu trường bắt buộc. HTTP <c>400</c>.</summary>
    public const string WebhookMalformed = "eCommerce:Shipping:0203";

    /// <summary>
    /// Không tìm thấy vận đơn của sự kiện (A4, <c>Unmatched</c>) / hãng trả không tìm thấy khi đối soát. Nội bộ — webhook vẫn trả <c>200</c> (D4);
    /// lọt ra HTTP là lỗi lập trình ⇒ Host map <c>500</c> (không thành <c>403</c> "không có quyền").
    /// </summary>
    public const string ShipmentNotMatched = "eCommerce:Shipping:0204";

    /// <summary>
    /// Chuyển trạng thái <b>giao vận</b> không hợp lệ (SRS §3.2) / <c>UPDATE</c> 0 dòng / từ trạng thái hấp thụ — khác <see cref="InvalidStatusTransition"/> (<c>0105</c>, giai đoạn tạo).
    /// HTTP <c>409</c> (đường Web Admin); webhook/đối soát không ném qua HTTP (D4).
    /// </summary>
    public const string DeliveryStatusTransitionInvalid = "eCommerce:Shipping:0205";

    /// <summary>Sửa tay sang <c>Delivered</c>/<c>Returned</c>/<c>Cancelled</c> (kiểm đầu tiên, trước <c>0208</c>/<c>0205</c>). HTTP <c>400</c>.</summary>
    public const string ManualStatusNotAllowed = "eCommerce:Shipping:0206";

    /// <summary>Hãng chưa cấu hình webhook (allowlist/token/verifier) hoặc tenant trong URL không hợp lệ — fail-closed. HTTP <c>403</c> (ca <c>404 unknown_tenant</c> do kết quả receiver mang, không ném).</summary>
    public const string WebhookNotConfigured = "eCommerce:Shipping:0207";

    /// <summary>Chỉ cho sửa tay: vận đơn đã ở trạng thái hấp thụ. HTTP <c>409</c>.</summary>
    public const string ShipmentAlreadyTerminal = "eCommerce:Shipping:0208";

    /// <summary>Body webhook vượt <c>ShippingHub.MaxWebhookBodyBytes</c>. HTTP <c>413</c>.</summary>
    public const string WebhookTooLarge = "eCommerce:Shipping:0209";

    /// <summary>Không ánh xạ được <c>ProviderStatusCode</c> (⇒ <c>Discrepancy</c> + cảnh báo). Nội bộ (log/metric); lọt ra HTTP ⇒ Host map <c>500</c>.</summary>
    public const string UnmappedProviderStatus = "eCommerce:Shipping:0210";
}
