using Volo.Abp;

namespace eCommerce.Loyalty;

/// <summary>
/// **CỔNG GHI ĐIỂM THƯỞNG CHO MODULE KHÁC** (`LOY-001-arch` §3.1, `D-168`) — `Pos` (và sau này `Sales`) gọi **in-process,
/// cùng UoW với chứng từ**; **không** phải app service, **không** route HTTP. 🚨 KHÔNG kế thừa `IApplicationService` ⇒
/// `ConventionalControllers` không sinh route; `[RemoteService(IsEnabled = false)]` là lưới thứ hai (khuôn
/// `IVoucherRedemptionService`). Quyền đã kiểm ở app service gọi (`Pos.Sell`…) nên cổng **không** `[Authorize]`.
///
/// 🔒 Mọi lỗi **NÉM** (fail-closed) ⇒ rollback chứng từ. Điểm do **server tính**: cổng **không** nhận số điểm tích/thu hồi
/// từ ngoài (`D-168` (3)); `DiemSuDung` là **ý định tiêu** của khách, cổng kiểm số dư khả dụng.
/// 📌 Chỉ thêm method khi có bên gọi thật (A2/A3 ở lát sau; B1/B2 thuộc WP-30).
/// </summary>
[RemoteService(IsEnabled = false)]
public interface ILoyaltyEarnGateway
{
    /// <summary>
    /// **A1 — bán lẻ POS.** `CustomerId = null` ⇒ trả 0, **0** ghi. Ngược lại: lấy/tạo tài khoản, (nếu tiêu) kiểm số dư +
    /// tạo lô tiêu FIFO, tính `DiemTich = Floor2(TienHang × EarningRate)` theo rule hiệu lực tại `OccurredAtUtc`, gọi sổ khách
    /// **đúng 1 lần** (kể cả `DiemTich &lt;= 0`), ghi `Redeem`/`Earn` + lô.
    /// </summary>
    /// <exception cref="BusinessException">`0001` thiếu điểm · `0002` không có rule · `0005` xung đột/khoá bận ·
    /// `0008` thiếu tham chiếu · `0009` tài khoản không `Active` · `0014` lệch số dư — và lỗi của sổ khách (`Customers:*`).</exception>
    Task<KetQuaDiemBanLe> GhiNhanDiemHoaDonBanLeAsync(GhiNhanDiemBanLeInput input);
}

/// <summary>
/// Đầu vào A1. `TienHang` = `Subtotal − DiscountTotal` của hoá đơn (VND, `&gt;= 0`); `DiemSuDung` = số điểm khách muốn dùng
/// (`&gt;= 0`); `NoTang` = công nợ phát sinh; `Nguon` = nhãn log (`POS:{số HĐ}`); `OccurredAtUtc` = thời điểm chứng từ (UTC).
/// </summary>
public sealed record GhiNhanDiemBanLeInput(
    Guid? CustomerId,
    Guid RetailBillId,
    decimal TienHang,
    decimal DiemSuDung,
    decimal NoTang,
    string Nguon,
    DateTime OccurredAtUtc);

/// <summary>
/// Kết quả A1: `DiemTich` (server tính, có thể 0), `DiemSuDung` (đã tiêu), `RedemptionId`/`EarnEntryId` (null khi không có
/// lô tiêu / không ghi `Earn`).
/// </summary>
public sealed record KetQuaDiemBanLe(decimal DiemTich, decimal DiemSuDung, Guid? RedemptionId, Guid? EarnEntryId);
