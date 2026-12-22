namespace eCommerce.ShippingHub;

/// <summary>
/// <b>MÃ LỖI CỦA MODULE SHIPPINGHUB</b> (<c>SHP-001</c> §6.3, <c>D-114</c> Q7) — dải <c>eCommerce:Shipping:01xx</c> của <c>SHP-001</c>
/// (<c>SHP-002</c> = <c>02xx</c> — đã khai <c>0201</c>–<c>0210</c>; <c>SHP-003</c> = <c>03xx</c> — đã khai <c>0301</c>–<c>0315</c>; <c>SHP-004</c> = <c>04xx</c>, cùng khai trong class này khi tới lượt).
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

    // ── SHP-003 (dải 03xx — đổi COD, SRS §6.2, SHP-003-arch §3.6). Map HTTP ở Host: cả 15 mã. Hãng chưa cấu hình ⇒ dùng lại 0101; COD lẻ ⇒ dùng lại 0111 ──

    /// <summary>Không tìm thấy vận đơn / vận đơn chưa có mã hãng / hãng trả không tìm thấy khi đổi COD (khác <c>0204</c> của webhook — <c>D-120</c>/Q14). HTTP <c>400</c>. Thông điệp: <c>Không tìm thấy vận đơn {trackingCode} của hãng {provider}.</c></summary>
    public const string CodShipmentNotFound = "eCommerce:Shipping:0301";

    /// <summary>Trạng thái vận đơn/yêu cầu hoặc quy tắc duyệt không cho đổi COD; hãng từ chối quyền/trạng thái; chuyển sau hấp thụ; đóng tay khi không <c>Unknown</c>. HTTP <c>400</c>. Thông điệp: <c>Không thể đổi tiền thu hộ: trạng thái hoặc quy tắc duyệt hiện tại không cho phép.</c></summary>
    public const string CodChangeNotPermitted = "eCommerce:Shipping:0302";

    /// <summary>OTP sai (chưa chạm trần), quá hạn, hoặc xác thực trên yêu cầu đã <c>OtpExpired</c>. HTTP <c>400</c>. Thông điệp: <c>Mã OTP không đúng hoặc đã hết hiệu lực.</c></summary>
    public const string CodOtpInvalidOrExpired = "eCommerce:Shipping:0303";

    /// <summary>Vượt trần số lần đổi COD của vận đơn trong ngày (<c>D-600</c>, <c>D-624</c>). HTTP <c>429</c>. Thông điệp: <c>Vận đơn đã vượt số lần đổi tiền thu hộ cho phép trong ngày.</c></summary>
    public const string CodAdjustDailyLimitExceeded = "eCommerce:Shipping:0304";

    /// <summary>Duyệt/từ chối yêu cầu không ở <c>PendingApproval</c> (<c>D-564</c> (1)); người thiếu quyền ra <c>403</c> của ABP, không ra mã này. HTTP <c>409</c>. Thông điệp: <c>Yêu cầu đổi tiền thu hộ không ở trạng thái chờ duyệt.</c></summary>
    public const string CodAdjustNotPendingApproval = "eCommerce:Shipping:0305";

    /// <summary>Lần sai OTP làm chạm trần số lần thử ⇒ yêu cầu bị khoá (chỉ ở lần đó; lần sau ⇒ <c>0303</c>). HTTP <c>429</c>. Thông điệp: <c>Đã vượt số lần thử OTP. Vui lòng tạo yêu cầu mới.</c></summary>
    public const string CodOtpAttemptsExceeded = "eCommerce:Shipping:0306";

    /// <summary>Hãng yêu cầu OTP nhưng không gửi được OTP. HTTP <c>400</c>. Thông điệp: <c>Không gửi được OTP tới số điện thoại đăng ký của tài khoản hãng.</c></summary>
    public const string CodOtpNotSent = "eCommerce:Shipping:0307";

    /// <summary>Số tiền âm, vượt trần hãng, khác loại tiền, hoặc trùng số hiện tại (<c>D-625</c>). HTTP <c>400</c>. Thông điệp: <c>Số tiền thu hộ không hợp lệ, trùng số hiện tại, hoặc vượt giới hạn của hãng.</c></summary>
    public const string CodAmountInvalid = "eCommerce:Shipping:0308";

    /// <summary>Hãng timeout/5xx/không đọc được (yêu cầu đã sang <c>Unknown</c>), hoặc xung đột <c>xmin</c> khi ghi chuyển trạng thái — tải lại yêu cầu. HTTP <c>409</c>. Thông điệp: <c>Yêu cầu đổi tiền thu hộ vừa thay đổi hoặc chưa xác định được kết quả từ hãng; vui lòng tải lại yêu cầu để xem trạng thái.</c></summary>
    public const string CodAdjustStateUnknown = "eCommerce:Shipping:0309";

    /// <summary>Lệch tiền khi đối soát dòng <c>REC-003</c>, hoặc chuyển <c>ShpCodRecords</c> không đủ điều kiện (§3.3). HTTP <c>400</c>. Thông điệp: <c>Số tiền thu hộ không khớp với dữ liệu của hãng hoặc chưa đủ điều kiện đối soát.</c></summary>
    public const string CodAmountMismatch = "eCommerce:Shipping:0310";

    /// <summary>Hãng báo hết hạn mức API khi đổi COD. HTTP <c>429</c>. Thông điệp: <c>Hãng vận chuyển đang giới hạn số lần gọi, hệ thống sẽ đối soát lại.</c></summary>
    public const string CodProviderQuotaExceeded = "eCommerce:Shipping:0311";

    /// <summary>Lý do thiếu hoặc dưới <see cref="ShippingHubConsts.ReasonMinLength"/> ký tự (yêu cầu, từ chối, đóng tay). HTTP <c>400</c>. Thông điệp: <c>Lý do phải có ít nhất 10 ký tự.</c></summary>
    public const string CodReasonTooShort = "eCommerce:Shipping:0312";

    /// <summary>Vận đơn đã có yêu cầu đổi COD chưa hấp thụ (gồm <c>23505</c> của partial UNIQUE <c>…_Open</c>). HTTP <c>409</c>. Thông điệp: <c>Vận đơn đang có một yêu cầu đổi tiền thu hộ chưa hoàn tất.</c></summary>
    public const string CodAdjustInProgress = "eCommerce:Shipping:0313";

    /// <summary>So-và-đặt <c>CodAmount</c> ảnh hưởng 0 dòng: COD của vận đơn đã đổi giữa chừng. HTTP <c>409</c>. Thông điệp: <c>Tiền thu hộ của vận đơn đã thay đổi; hệ thống sẽ đối soát lại.</c></summary>
    public const string CodAmountChangedConcurrently = "eCommerce:Shipping:0314";

    /// <summary>Thiếu/rỗng/quá 64 ký tự <c>RequestKey</c>, hoặc header <c>Idempotency-Key</c> khác body (<c>D-120</c>). HTTP <c>400</c>. Thông điệp: <c>Thiếu mã chống gửi trùng của yêu cầu.</c></summary>
    public const string CodRequestKeyInvalid = "eCommerce:Shipping:0315";
}
