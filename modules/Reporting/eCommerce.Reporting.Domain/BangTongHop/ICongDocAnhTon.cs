namespace eCommerce.Reporting;

/// <summary>Phần của một dòng ảnh tồn cuối ngày mà bộ so cần.</summary>
public sealed record DongAnhTon(
    Guid KhoId, string Sku, decimal ClosingOnHand, decimal ClosingReserved, decimal ClosingAvailable, decimal? InventoryValueAmount);

/// <summary>
/// **CỔNG ĐỌC ẢNH TỒN** (`REP-003-arch` §5.6, `D-744`), hợp đồng nội bộ `Reporting`: đọc thẳng, không dựng entity.
/// Tenant luôn lấy từ `ICurrentTenant`, kể cả khi bên gọi đã tắt bộ lọc tenant của ABP.
/// </summary>
public interface ICongDocAnhTon
{
    /// <summary>Mọi dòng của một ngày kinh doanh, không theo thứ tự nào.</summary>
    /// <exception cref="InvalidOperationException">Không có UoW.</exception>
    Task<IReadOnlyList<DongAnhTon>> DocNgayAsync(DateOnly ngay, CancellationToken ct = default);
}
