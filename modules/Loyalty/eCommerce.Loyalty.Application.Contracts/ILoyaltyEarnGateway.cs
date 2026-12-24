using Volo.Abp;

namespace eCommerce.Loyalty;

/// <summary>
/// **CỔNG GHI ĐIỂM THƯỞNG CHO MODULE KHÁC** (`LOY-001-arch` §3.1, `D-168`) — `Pos` (A1–A3) và `Sales` (B1, B2) gọi **in-process,
/// cùng UoW với chứng từ**; **không** phải app service, **không** route HTTP. 🚨 KHÔNG kế thừa `IApplicationService` ⇒
/// `ConventionalControllers` không sinh route; `[RemoteService(IsEnabled = false)]` là lưới thứ hai (khuôn
/// `IVoucherRedemptionService`). Quyền đã kiểm ở app service gọi (`Pos.Sell`…) nên cổng **không** `[Authorize]`.
///
/// 🔒 Mọi lỗi **NÉM** (fail-closed) ⇒ rollback chứng từ. Điểm do **server tính**: cổng **không** nhận số điểm tích/thu hồi
/// từ ngoài (`D-168` (3)); `DiemSuDung` là **ý định tiêu** của khách, cổng kiểm số dư khả dụng.
/// 📌 Chỉ thêm method khi có bên gọi thật.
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

    /// <summary>
    /// **A2 — huỷ hoá đơn bán lẻ POS** (gọi sau `RetailBill.Huy() == true`). `CustomerId = null` ⇒ trả 0, **0** ghi. Ngược lại: đọc `E`
    /// (`Earn` của hoá đơn, không có ⇒ 0) trừ phần đã thu ở các phiếu trả `RetailReturnIds` (`E_còn`) và lô tiêu của hoá đơn (không có ⇒ 0);
    /// gọi sổ khách **đúng 1 lần** (`DaoBanHangCoKetQuaAsync`, kể cả `E_còn = 0` và đã tiêu = 0); `VoidRedeem` hoàn **đúng các lô** đã tiêu rồi
    /// (khi `E_còn &gt; 0`) `Reversal` đúng số điểm tích **thực đã đảo** + giảm lô (`D-167` (3)).
    /// </summary>
    /// <exception cref="BusinessException">`0005` xung đột/khoá bận · `0008` thiếu/sai tham chiếu · `0010` lô tiêu không ở `Applied` ·
    /// `0014` lệch số dư — và lỗi của sổ khách (`Customers:*`).</exception>
    Task<KetQuaHuyDiemBanLe> HuyDiemHoaDonBanLeAsync(HuyDiemBanLeInput input);

    /// <summary>
    /// **A3 — trả hàng bán lẻ POS.** `customerId = null` ⇒ trả 0, **0** ghi. `T`/`V`/`vTruoc` do Pos tính theo dòng (`D-491` (2));
    /// `E` = `Earn` của hoá đơn. `diemThuHoi = Floor2(E×V/T) − Floor2(E×vTruoc/T)` (`E &lt;= 0` ∨ `T == 0` ⇒ 0, không ghi `Reversal`);
    /// gọi sổ khách **đúng 1 lần** với `tienHangTra`/`noGiam` nguyên (kể cả no-op điểm); `diemThuHoi &gt; 0` ⇒ 1 `Reversal` = −số **thực** đã đảo + giảm lô.
    /// </summary>
    /// <exception cref="BusinessException">`0005` xung đột/khoá bận · `0008` thiếu tham chiếu · `0014` lệch số dư ·
    /// `0015` `T &lt; 0` ∨ `vTruoc &lt; 0` ∨ `V &lt; vTruoc` ∨ `V &gt; T` — và lỗi của sổ khách (`Customers:*`).</exception>
    Task<KetQuaDaoDiem> GhiNhanDaoDiemTraHangBanLeAsync(
        Guid? customerId, Guid retailBillId, Guid retailReturnId,
        decimal t, decimal v, decimal vTruoc, decimal tienHangTra, decimal noGiam, string nguon);

    /// <summary>
    /// **B1 — đơn `Sales` giao thành công** (`D-133`, `SAL-006` BR-023). Như A1 với chứng từ là đơn (`ReferenceType = Order`), tính theo
    /// giờ gọi. **Không** idempotent theo lời gọi: bên gọi giữ dấu `OrdOrders.CustomerLedgerPostedAtUtc`; unique của bút toán là lớp hai.
    /// </summary>
    /// <param name="tienHang">`Subtotal − DiscountTotal` của đơn (VND, `&gt;= 0`).</param>
    /// <exception cref="BusinessException">Như A1.</exception>
    Task<KetQuaDiemDonHang> GhiNhanDiemDonHangAsync(
        Guid? customerId, Guid orderId, decimal tienHang, decimal diemSuDung, decimal noTang, string nguon);

    /// <summary>
    /// **B2 — đóng phiếu trả của đơn `Sales`** (`D-167`). Như A3 với `Earn` lấy theo đơn; doanh số trừ khỏi sổ khách là `v − vTruoc`.
    /// </summary>
    /// <param name="t">Tiền hàng của cả đơn.</param>
    /// <param name="v">Σ tiền hàng đã trả luỹ kế, **kể cả** phiếu này.</param>
    /// <param name="vTruoc">Σ tiền hàng đã trả **trước** phiếu này.</param>
    /// <exception cref="BusinessException">Như A3; riêng `0015` ném **kể cả khi đơn không có `Earn`**, vì `v − vTruoc` là số tiền ghi
    /// vào sổ khách.</exception>
    Task<KetQuaDaoDiem> GhiNhanDaoDiemTraHangAsync(
        Guid? customerId, Guid orderId, Guid returnId, decimal t, decimal v, decimal vTruoc, decimal noGiam, string nguon);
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

/// <summary>Kết quả B1; nghĩa từng trường như <see cref="KetQuaDiemBanLe"/>.</summary>
public sealed record KetQuaDiemDonHang(decimal DiemTich, decimal DiemSuDung, Guid? RedemptionId, Guid? EarnEntryId);

/// <summary>
/// Đầu vào A2. `TienHang` = `Subtotal − DiscountTotal` (VND, `&gt;= 0`); `NoGiam` = công nợ giảm khi huỷ (`&gt;= 0`); `Nguon` = nhãn log
/// (`POS-HUY:{số HĐ}`); `RetailReturnIds` = Id **mọi** phiếu trả của hoá đơn do Pos tự đọc (rỗng khi chưa có — `D-495`);
/// `OccurredAtUtc` = thời điểm huỷ (UTC), `null` ⇒ giờ máy.
/// </summary>
public sealed record HuyDiemBanLeInput(
    Guid? CustomerId,
    Guid RetailBillId,
    decimal TienHang,
    decimal NoGiam,
    string Nguon,
    IReadOnlyCollection<Guid> RetailReturnIds,
    DateTime? OccurredAtUtc = null);

/// <summary>
/// Kết quả A2: `DiemDaDao` = số điểm **tích** thực đã đảo (`&gt;= 0`, đúng độ lớn `Reversal`; kẹp ở 0 có thể nhỏ hơn `E_còn`);
/// `DiemTieuHoanLai` = số điểm đã tiêu được hoàn (`VoidRedeem`, `0` khi hoá đơn không tiêu điểm).
/// </summary>
public sealed record KetQuaHuyDiemBanLe(decimal DiemDaDao, decimal DiemTieuHoanLai);

/// <summary>
/// Kết quả A3 và B2: `DiemThuHoi` = số điểm **yêu cầu** thu hồi theo công thức (danh nghĩa); `DiemDaDao` = số **thực** đã đảo
/// sau kẹp ở 0 (dùng cho `RetailReturn.GanDiemThuHoi`).
/// </summary>
public sealed record KetQuaDaoDiem(decimal DiemThuHoi, decimal DiemDaDao);
