using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>Cửa COD của <c>ShippingHub</c></b> (<c>shp-003</c> §6.1) — interface thứ hai mà <c>D-118</c> cho phép; KHÔNG khai method vận đơn (dùng <see cref="IShipmentAppService"/>, kể cả danh sách/đóng lệch).
/// Quyền theo từng method ở hiện thực (<c>eCommerce.Shipping.Cod.*</c>, SRS §9).
/// 📌 8 method (SRS §6.1).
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

    /// <summary>
    /// Gửi OTP kèm lời đổi COD rồi đọc lại từ hãng: khớp ⇒ <c>Confirmed</c>, không khớp ⇒ <c>Unknown</c> (không ném). OTP sai hoặc hết hiệu lực ⇒ <c>0303</c>; lần sai chạm trần ⇒ <c>0306</c> và yêu cầu đóng.
    /// Yêu cầu không chờ OTP, hoặc vận đơn không còn cho đổi ⇒ <c>0302</c>, 0 lời gọi hãng. Gửi lại sau khi đã có kết quả ⇒ trả trạng thái hiện hành.
    /// </summary>
    Task<CodAdjustmentDto> VerifyAdjustmentAsync(Guid adjustmentId, VerifyCodAdjustmentDto input);

    /// <summary>Duyệt yêu cầu <c>PendingApproval</c> rồi chạy tiếp bước gọi hãng trong cùng lời gọi. Không chờ duyệt ⇒ <c>0305</c>; tự duyệt khi Setting cấm ⇒ <c>0302</c>.</summary>
    Task<CodAdjustmentDto> ApproveAdjustmentAsync(Guid adjustmentId);

    /// <summary>Từ chối yêu cầu <c>PendingApproval</c> kèm lý do; 0 lời gọi hãng. Không chờ duyệt ⇒ <c>0305</c>; lý do ngắn ⇒ <c>0312</c>.</summary>
    Task<CodAdjustmentDto> RejectAdjustmentAsync(Guid adjustmentId, CodReasonDto input);

    /// <summary>
    /// Đóng tay yêu cầu <c>Unknown</c> kèm lý do: đối soát với hãng một lần trước; kết luận được (<c>Confirmed</c>/<c>Failed</c>) ⇒ trả kết quả đó, ngược lại <c>Failed</c> kèm người đóng.
    /// Không sửa <c>CodAmount</c>, không đóng dòng lệch. Không ở <c>Unknown</c> ⇒ <c>0302</c>; lý do ngắn ⇒ <c>0312</c>.
    /// </summary>
    Task<CodAdjustmentDto> CloseUnknownAdjustmentAsync(Guid adjustmentId, CodReasonDto input);

    /// <summary>Đối soát ngay yêu cầu <c>Unknown</c> của vận đơn (cùng luật với job). Vận đơn không có / chưa có mã hãng ⇒ <c>0301</c>.</summary>
    Task<CodReconcileResultDto> TriggerReconcileAsync(Guid shipmentId);
}
