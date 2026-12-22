using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>Cửa COD của <c>ShippingHub</c></b> (<c>shp-003</c> §6.1) — interface thứ hai mà <c>D-118</c> cho phép; KHÔNG khai method vận đơn (dùng <see cref="IShipmentAppService"/>, kể cả danh sách/đóng lệch).
/// Quyền theo từng method ở hiện thực (<c>eCommerce.Shipping.Cod.*</c>, SRS §9).
/// 📌 Đang có 5 method (lát <c>W28-2b2</c>). Xác thực OTP (<c>2c</c>), đóng tay <c>Unknown</c> và đối soát ngay (<c>2d</c>) được thêm khi có hiện thực — không khai trước để không có cửa trả kết quả giả.
/// </summary>
public interface IShipmentCodAppService : IApplicationService
{
    /// <summary>COD hiện hành của vận đơn + yêu cầu đổi đang mở (nếu có).</summary>
    Task<ShipmentCodDto> GetAsync(Guid shipmentId);

    /// <summary>Lịch sử yêu cầu đổi COD của một vận đơn, mới nhất trước — CHỈ ĐỌC (append-only).</summary>
    Task<PagedResultDto<CodAdjustmentDto>> GetAdjustmentsAsync(GetCodAdjustmentsInput input);

    /// <summary>
    /// Yêu cầu đổi COD. Cần duyệt ⇒ <c>PendingApproval</c> (0 lời gọi hãng); hãng cần OTP ⇒ <c>OtpSent</c>; hãng không cần OTP ⇒ đổi rồi đọc lại (<c>Confirmed</c>, hoặc <c>Unknown</c> khi không khớp).
    /// Gửi lại cùng <c>RequestKey</c> + nội dung ⇒ trả yêu cầu cũ. Hãng từ chối/không rõ kết quả ⇒ trạng thái đã ghi RỒI mới ném mã.
    /// </summary>
    Task<CodAdjustmentDto> RequestAdjustmentAsync(Guid shipmentId, RequestCodAdjustmentDto input);

    /// <summary>Duyệt yêu cầu <c>PendingApproval</c> rồi chạy tiếp bước gọi hãng trong cùng lời gọi. Không chờ duyệt ⇒ <c>0305</c>; tự duyệt khi Setting cấm ⇒ <c>0302</c>.</summary>
    Task<CodAdjustmentDto> ApproveAdjustmentAsync(Guid adjustmentId);

    /// <summary>Từ chối yêu cầu <c>PendingApproval</c> kèm lý do; 0 lời gọi hãng. Không chờ duyệt ⇒ <c>0305</c>; lý do ngắn ⇒ <c>0312</c>.</summary>
    Task<CodAdjustmentDto> RejectAdjustmentAsync(Guid adjustmentId, CodReasonDto input);
}
