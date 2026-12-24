using eCommerce.Sales.Dtos;
using Volo.Abp.Application.Services;

namespace eCommerce.Sales;

/// <summary>
/// 🆕 **`S14` — HỢP ĐỒNG PHIẾU TRẢ HÀNG (RMA)** (`SAL-006`).
///
/// 🔐 Quyền ở **lớp hiện thực**: yêu cầu trả = `Orders.ReturnRequest` · duyệt/từ chối/đóng = `Orders.ReturnApprove` · nhận
/// hàng = `Orders.Return.Receive` · hoàn tay/chốt tiền hoàn = `Orders.Return.RefundManual` (tách **người yêu cầu ≠ người duyệt** —
/// `BR-013`).
/// </summary>
public interface IOrderReturnAppService : IApplicationService
{
    /// <summary>Danh sách phiếu trả, lọc theo đơn (tuỳ chọn).</summary>
    Task<List<OrderReturnDto>> GetListAsync(Guid? orderId = null);

    Task<OrderReturnDto> GetAsync(Guid id);

    /// <summary>
    /// Tạo phiếu trả. **NÉM** `Sales:0010`/`Sales:0011` khi dữ liệu sai hoặc **trả vượt** số đã mua.
    /// 🔒 Idempotent theo `IdempotencyKey`.
    /// </summary>
    Task<OrderReturnDto> TaoPhieuAsync(CreateOrderReturnInput input);

    Task<OrderReturnDto> DuyetAsync(Guid id);

    Task<OrderReturnDto> TuChoiAsync(Guid id, LyDoTraHangInput input);

    Task<OrderReturnDto> HuyAsync(Guid id, LyDoTraHangInput input);

    /// <summary>
    /// Ghi nhận **một đợt** hàng hoàn đã về (số luỹ kế từng dòng + cách xử lý) và nhập kho phần tăng thêm, cùng một UoW.
    /// Gửi lại đúng đợt vừa ghi với đúng nội dung ⇒ trả phiếu hiện tại, 0 ghi; số đợt hoặc nội dung sai ⇒ NÉM `Sales:0010`.
    /// </summary>
    Task<OrderReturnDto> NhanHangAsync(Guid id, ReceiveOrderReturnInput input);

    /// <summary>
    /// Đóng phiếu khi hàng đã về đủ và tiền hoàn đã ngã ngũ; đơn đã ghi sổ khách thì trừ doanh số và điểm của khách trong cùng
    /// UoW. NÉM `Sales:0010` (hàng chưa về, khách không gửi hàng, phiếu cũ sai tiền), `Return:0012` (tiền chưa ngã ngũ), hoặc lỗi
    /// của cổng điểm.
    /// </summary>
    Task<OrderReturnDto> DongAsync(Guid id);

    /// <summary>
    /// Ghi nhận **một lần** đã hoàn tiền ngoài cổng, bắt buộc có chứng từ; đơn có giao dịch đã thu thì ghi luôn vào giao dịch đó.
    /// Gửi lại đúng lần cuối với đúng nội dung ⇒ trả phiếu hiện tại, 0 ghi. NÉM `Sales:0010` (sai số lần, lần trước chưa rõ, phiếu cũ
    /// sai tiền, hàng chưa về đủ), `Return:0013` (thiếu chứng từ), `Return:0007` (vượt trần), `Payment:0011` (giao dịch còn lần hoàn
    /// chưa rõ kết quả).
    /// </summary>
    Task<OrderReturnDto> GhiNhanHoanTienAsync(Guid id, GhiNhanHoanTienInput input);

    /// <summary>
    /// "Chốt tiền hoàn": xác nhận không trả thêm nữa để đóng được phiếu (đơn COD chưa thu, khách bỏ phần còn lại). Bắt buộc lý do.
    /// </summary>
    Task<OrderReturnDto> ChotTienHoanAsync(Guid id, ChotTienHoanInput input);
}
