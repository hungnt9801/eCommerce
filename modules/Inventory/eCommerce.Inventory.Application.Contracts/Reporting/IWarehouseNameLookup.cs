namespace eCommerce.Inventory.Reporting;

/// <summary>
/// Tra mã, tên kho cho báo cáo tồn (<c>REP-003-arch</c> §6.3, <c>D-767</c> (1)). Gồm cả kho đã ngừng vì báo cáo còn số của các
/// kỳ trước; không trả địa chỉ, không trả trạng thái.
/// KHÔNG kế thừa <c>IApplicationService</c> ⇒ không route, không permission: gọi in-process trong UoW của bên gọi, quyền kiểm ở
/// bên gọi. Tenant = <c>ICurrentTenant</c> qua data filter <c>IMultiTenant</c> (cấm tắt filter).
/// </summary>
public interface IWarehouseNameLookup
{
    /// <summary>
    /// Kho theo tập id, gồm kho đã ngừng. Tối đa 1000 id; rỗng ⇒ rỗng, không truy vấn. Id không thấy (kể cả kho của tenant khác
    /// hoặc đã xoá) ⇒ vắng mặt. <c>null</c> hoặc quá trần ⇒ <see cref="ArgumentException"/>, trước mọi truy vấn.
    /// </summary>
    Task<IReadOnlyList<WarehouseNameDto>> GetByIdsAsync(IReadOnlyCollection<Guid> warehouseIds, CancellationToken ct = default);

    /// <summary>Mọi kho của tenant hiện tại, gồm kho đã ngừng, xếp theo Code (Ordinal). Không phân trang, không cắt bớt.</summary>
    Task<IReadOnlyList<WarehouseNameDto>> GetAllAsync(CancellationToken ct = default);
}

public sealed class WarehouseNameDto
{
    public required Guid Id { get; init; }
    public required string Code { get; init; }
    public required string Name { get; init; }
}
