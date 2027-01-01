using Volo.Abp.Application.Services;

namespace eCommerce.Reporting.Inventory;

/// <summary>
/// **API TỒN KHO LUÂN CHUYỂN** (`REP-003` §6.1) — `/api/v1/reports/inventory-turnover/**`. Chỉ đọc read-model. Mọi method đòi
/// `Reports.InventoryTurnover`; số giá vốn chỉ ở <see cref="GetTurnoverCostAsync"/> và
/// <see cref="GetSlowMovingCostAsync"/>, đòi thêm `Reports.GrossMargin`.
/// </summary>
public interface IInventoryTurnoverReportAppService : IApplicationService
{
    Task<InventoryTurnoverPageDto> GetTurnoverAsync(GetInventoryTurnoverInput input);

    Task<InventoryTurnoverCostPageDto> GetTurnoverCostAsync(GetInventoryTurnoverInput input);

    Task<InventoryDailySnapshotPageDto> GetDailySnapshotsAsync(GetInventoryDailyInput input);

    /// <summary>Hàng `Slow`, `Dead`, xếp theo ngày tồn giảm dần, không bán trong kỳ đứng đầu.</summary>
    Task<SlowMovingStockPageDto> GetSlowMovingAsync(GetSlowMovingInput input);

    /// <summary>Cùng tập dòng, xếp theo giá trị tồn giảm dần, thiếu giá vốn đứng cuối.</summary>
    Task<SlowMovingStockCostPageDto> GetSlowMovingCostAsync(GetSlowMovingInput input);

    /// <summary>Một dòng tổng sáu nhóm tuổi tồn theo bộ lọc, không có danh sách SKU, không tiền (`D-762`).</summary>
    Task<InventoryAgingDto> GetAgingAsync(GetInventoryAgingInput input);

    /// <summary>Mọi kho của tenant, gồm kho đã ngừng, xếp theo mã; không đòi quyền kho (`D-767` (2)).</summary>
    Task<IReadOnlyList<InventoryReportWarehouseDto>> GetWarehousesAsync();
}
