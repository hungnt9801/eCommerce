namespace eCommerce.Address.Carrier;

/// <summary>
/// 🚨 **CỬA MÃ `D-110`** — tra mã địa chỉ hãng theo **khoá tự nhiên của snapshot** `(SchemaVersion, cấp, mã)`
/// thay vì Guid đơn vị (`ADDR-002` §6.1, `SHP-001-arch.md` §3.2, lát `W20-2a`).
///
/// 🔒 **VÌ SAO LÀ INTERFACE RIÊNG, KHÔNG THÊM VÀO <see cref="ICarrierAddressResolver"/>:** test `D-232` chốt
/// `ICarrierAddressResolver` **đúng 1 method** (đường Guid, bên gọi đã có Id). `SHP-001` đọc snapshot giao
/// trên đơn — snapshot **không** có Guid đơn vị (`D-110` (5)) ⇒ phải có cửa nhận **mã**.
///
/// 🔑 **MỘT logic, hai cửa vào:** hiện thực dùng lại **đúng** hàm thuần `TraNguoc` của `D-89` + mapper của `D-232`
/// ⇒ cùng đơn vị, cửa mã và cửa Guid trả **cùng** kết quả / cùng mã lỗi (`D-110` ⑥ (d)).
///
/// 📌 Nội bộ, **không** `IApplicationService` ⇒ **0** route HTTP (khuôn `IAddressDirectory`).
/// 📌 Project `Application.Contracts` **KHÔNG** tham chiếu `Address.Domain` ⇒ `Level` là **`int`** ở biên.
/// 📌 Bên gọi duy nhất: `ShipmentRequestBuilder` của `SHP-001` (bọc `BusinessException` thành
/// `eCommerce:Shipping:0102` + `InnerErrorCode`).
/// </summary>
public interface ICarrierAddressCodeDirectory
{
    /// <summary>
    /// Tra **ngược** theo mã: (mã hãng, phiên bản + cấp + mã đơn vị của ta) → mã địa chỉ hãng dùng cho vận đơn.
    /// 🚨 **FAIL-CLOSED** — NÉM thay vì trả `null`/chọn bừa:
    /// `Address:0001` (không thấy đơn vị) · `Address:0002` (mã/`Level` không hợp lệ) · `Address:0005` (phiên bản sai) ·
    /// `0505` · `0501` · `0504` · `0502` · `0510` (cùng `TraNguoc` của `D-89`).
    /// 🔒 **Cấm** tra chéo phiên bản: dùng **đúng** `SchemaVersion` của snapshot.
    /// </summary>
    Task<CarrierAddressCodeResultDto> ResolveCarrierAddressCodeByCodeAsync(
        ResolveCarrierAddressCodeByCodeRequest request, CancellationToken ct = default);
}

/// <summary>
/// Đầu vào cửa mã (`D-110` (1)). `Level` = **số** của `AdministrativeLevel` (1 = Tinh, 2 = Xa, 3 = QuanHuyen);
/// ngoài miền ⇒ NÉM `Address:0002`.
/// </summary>
public sealed record ResolveCarrierAddressCodeByCodeRequest(
    string CarrierCode, int SchemaVersion, int Level, string Code);
