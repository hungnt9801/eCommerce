namespace eCommerce.Reporting;

/// <summary>
/// **CỔNG CHÈN LÔ** ảnh tồn cuối ngày (`REP-003-arch` §5.3, `D-744`), hợp đồng nội bộ `Reporting`.
///
/// Dòng chèn qua cổng KHÔNG phát sự kiện entity và audit của ABP: <c>InsertManyAsync</c> giữ một sự kiện cho mỗi dòng và khử
/// trùng bằng `O(n²)` lúc hoàn tất UoW. Bảng là `Entity` trơn, không ai nghe; ai cần nghe sự kiện của bảng này phải sửa cổng trước.
/// </summary>
public interface ICongGhiAnhTon
{
    /// <summary>Chèn trong giao dịch của UoW hiện tại; không xoá gì.</summary>
    /// <exception cref="InvalidOperationException">
    /// Không có UoW giao dịch; có dòng khác tenant hiện tại; hoặc DB chèn số dòng khác số đã đưa vào.
    /// </exception>
    Task ChenAsync(IReadOnlyList<RptInventoryDailySnapshot> dong, CancellationToken ct = default);
}
