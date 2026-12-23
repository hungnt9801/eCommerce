namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// Trạng thái <b>yêu cầu đổi COD</b> <c>ShpCodAdjustments.Status</c> (<c>int</c> NOT NULL — <c>shp-003</c> §3.1, §5.2).
/// 🚨 <b>Enum lưu DB — số đích danh</b> (<c>D-17</c>): chỉ thêm ở <b>cuối</b>. Partial UNIQUE <c>…_Open</c> và 3 CHECK của bảng dùng đúng các số này
/// ⇒ đổi số = migration + sửa index/CHECK. Test reflection chốt từng cặp tên→số.
/// </summary>
public enum CodAdjustmentStatus
{
    /// <summary>Đã ghi ý định, chưa có kết quả của hãng.</summary>
    Requested = 0,

    /// <summary>Chờ người có <c>.Approve</c> duyệt (về <c>0</c> / Setting trống / vượt ngưỡng) — ghi thẳng lúc INSERT.</summary>
    PendingApproval = 1,

    /// <summary>Hãng đã gửi OTP, chờ người nhập.</summary>
    OtpSent = 2,

    /// <summary>Hãng báo OTP sai, chưa chạm trần — còn được thử lại.</summary>
    OtpFailed = 3,

    /// <summary>🔒 Quá hạn OTP hoặc chạm trần số lần thử (hấp thụ).</summary>
    OtpExpired = 4,

    /// <summary>🔒 Hãng đã áp số mới, có bằng chứng <b>đọc lại</b> (hấp thụ).</summary>
    Confirmed = 5,

    /// <summary>Không biết hãng đã áp hay chưa ⇒ chờ đối soát; <b>không</b> thử lại mù.</summary>
    Unknown = 6,

    /// <summary>🔒 Hãng từ chối dứt khoát / đối soát thấy số cũ / kế toán đóng tay (hấp thụ).</summary>
    Failed = 7,

    /// <summary>🔒 Người duyệt từ chối (hấp thụ).</summary>
    Rejected = 8,
}

/// <summary>
/// Trạng thái <b>số tiền COD</b> <c>ShpCodRecords.Status</c> (<c>int</c> NOT NULL — <c>shp-003</c> §3.3, §5.2).
/// 🚨 <b>Enum lưu DB — số đích danh</b> (<c>D-17</c>): chỉ thêm ở <b>cuối</b>; index partial và 2 CHECK của bảng dùng đúng các số này.
/// </summary>
public enum ShipmentCodRecordStatus
{
    /// <summary>Chưa đủ căn cứ "đã thu".</summary>
    Pending = 0,

    /// <summary>Đã thu: dòng đối soát <c>REC-003</c> khớp <b>và</b> vận đơn <c>Delivered</c> đã xác nhận (<c>D-114</c>/P4).</summary>
    Collected = 1,

    /// <summary>Hãng đã chuyển tiền.</summary>
    Remitted = 2,

    /// <summary>🔒 Tiền về tài khoản khớp (hấp thụ).</summary>
    Reconciled = 3,

    /// <summary>🔒 Vận đơn huỷ/hoàn (hấp thụ).</summary>
    Cancelled = 4,
}

/// <summary>
/// Kết cục MỘT lần đối soát COD của một vận đơn (<c>shp-003</c> §3.2 #12, #13, #17). <b>Không lưu DB</b> (chỉ DTO/OpenAPI) nhưng giữ luật "số đích danh, chỉ thêm ở cuối" vì là hợp đồng với FE.
/// </summary>
public enum CodReconcileOutcome
{
    /// <summary>Vận đơn không có yêu cầu nào ở <c>Unknown</c> — 0 lời gọi hãng.</summary>
    NothingToReconcile = 0,

    /// <summary>Hãng giữ số mới ⇒ yêu cầu <c>Confirmed</c>.</summary>
    Confirmed = 1,

    /// <summary>Hãng vẫn giữ số cũ ⇒ yêu cầu <c>Failed</c>.</summary>
    Failed = 2,

    /// <summary>Số của hãng khác cả số cũ lẫn số mới ⇒ giữ <c>Unknown</c>, có dòng lệch.</summary>
    AmountMismatch = 3,

    /// <summary>Không đọc được số của hãng (chưa cấu hình / lỗi) ⇒ giữ <c>Unknown</c>.</summary>
    NotReadable = 4,

    /// <summary>Hãng giữ số mới nhưng sổ ta không còn ở số cũ ⇒ không ghi đè, giữ <c>Unknown</c>, có dòng lệch.</summary>
    LedgerChanged = 5,
}
