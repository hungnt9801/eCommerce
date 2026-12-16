namespace eCommerce.Sales;

/// <summary>
/// **CỔNG ĐỌC "ĐƠN CÒN TỒN TẠI?"** (`LOY-001-arch` §1.2 #6, `D-164` (3), `D-490` (1)(b)).
///
/// Bên gọi duy nhất: worker lô tiêu điểm mồ côi của `Loyalty` — nó cần **bằng chứng** rằng đơn của một lô tiêu điểm
/// `Applied` *có tồn tại* trước khi bỏ qua, và chỉ `void` khi bằng chứng cho thấy đơn **không** tồn tại.
///
/// 🔒 **Chỉ đọc**: không kiểm quyền (worker hệ thống, không có người dùng), không đổi schema `Ord*`, không ghi gì.
/// 🔒 **Tenant-aware**: tra trong tenant hiện tại của `ICurrentTenant` (bên gọi tự `Change(tenant)` trước khi gọi).
/// 🚨 **Fail-closed là việc của bên gọi**: hiện thực KHÔNG nuốt lỗi — DB hỏng ⇒ **ném**, bên gọi hiểu là "không có bằng chứng" ⇒ 0 void.
/// Đơn **xoá mềm** vẫn tính là *tồn tại* (thà không void còn hơn void nhầm lô tiêu của một đơn thật).
/// </summary>
public interface IOrderExistenceProbe
{
    /// <summary>
    /// Trong số <paramref name="orderIds"/>, trả **tập** các `orderId` **hiện có** ở tenant hiện tại.
    /// Id không có trong tập trả về = *đã chứng minh không tồn tại* (kể cả đã xoá cứng). Danh sách rỗng ⇒ tập rỗng, không truy vấn DB.
    /// </summary>
    Task<IReadOnlySet<Guid>> LocateExistingAsync(IReadOnlyCollection<Guid> orderIds, CancellationToken cancellationToken = default);
}
