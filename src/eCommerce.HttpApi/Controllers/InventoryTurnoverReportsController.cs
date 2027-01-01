using eCommerce.Reporting.Inventory;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc;

namespace eCommerce.HttpApi.Controllers;

/// <summary>
/// **TỒN KHO LUÂN CHUYỂN** (`REP-003` §6.2) — `/api/v1/reports/inventory-turnover`, chỉ `GET`. Số giá vốn chỉ ở `cost`
/// và `slow-moving/cost`, đòi thêm `Reports.GrossMargin`.
/// </summary>
[ApiController]
[Route("api/v1/reports/inventory-turnover")]
[Authorize(eCommerceConsts.Permissions.Reports.Default)]
public class InventoryTurnoverReportsController : AbpControllerBase
{
    private readonly IInventoryTurnoverReportAppService _baoCao;

    public InventoryTurnoverReportsController(IInventoryTurnoverReportAppService baoCao)
    {
        _baoCao = baoCao;
    }

    /// <summary>Vòng quay, ngày tồn kho theo kỳ (`?loaiKy=&amp;ngay=&amp;warehouseId=&amp;sku=&amp;movementClass=`).</summary>
    [HttpGet]
    [Authorize(eCommerceConsts.Permissions.Reports.InventoryTurnover)]
    public Task<InventoryTurnoverPageDto> GetTurnoverAsync([FromQuery] GetInventoryTurnoverInput input)
        => _baoCao.GetTurnoverAsync(input);

    /// <summary>Cùng hàng cộng giá vốn hàng bán và giá trị tồn.</summary>
    [HttpGet("cost")]
    [Authorize(eCommerceConsts.Permissions.Reports.InventoryTurnover)]
    [Authorize(eCommerceConsts.Permissions.Reports.GrossMargin)]
    public Task<InventoryTurnoverCostPageDto> GetTurnoverCostAsync([FromQuery] GetInventoryTurnoverInput input)
        => _baoCao.GetTurnoverCostAsync(input);

    /// <summary>Tồn theo ngày, chỉ số lượng (`?tuNgay=&amp;denNgay=&amp;sku=&amp;warehouseId=`).</summary>
    [HttpGet("daily-snapshots")]
    [Authorize(eCommerceConsts.Permissions.Reports.InventoryTurnover)]
    public Task<InventoryDailySnapshotPageDto> GetDailySnapshotsAsync([FromQuery] GetInventoryDailyInput input)
        => _baoCao.GetDailySnapshotsAsync(input);

    /// <summary>Hàng chậm, hàng chết, cùng số SKU chưa phân loại được.</summary>
    [HttpGet("slow-moving")]
    [Authorize(eCommerceConsts.Permissions.Reports.InventoryTurnover)]
    public Task<SlowMovingStockPageDto> GetSlowMovingAsync([FromQuery] GetSlowMovingInput input)
        => _baoCao.GetSlowMovingAsync(input);

    /// <summary>Cùng tập dòng cộng giá vốn hàng bán và giá trị tồn.</summary>
    [HttpGet("slow-moving/cost")]
    [Authorize(eCommerceConsts.Permissions.Reports.InventoryTurnover)]
    [Authorize(eCommerceConsts.Permissions.Reports.GrossMargin)]
    public Task<SlowMovingStockCostPageDto> GetSlowMovingCostAsync([FromQuery] GetSlowMovingInput input)
        => _baoCao.GetSlowMovingCostAsync(input);

    /// <summary>Tuổi tồn cuối một ngày, tổng theo bộ lọc (`?ngay=&amp;warehouseId=&amp;sku=`).</summary>
    [HttpGet("aging")]
    [Authorize(eCommerceConsts.Permissions.Reports.InventoryTurnover)]
    public Task<InventoryAgingDto> GetAgingAsync([FromQuery] GetInventoryAgingInput input)
        => _baoCao.GetAgingAsync(input);

    /// <summary>Kho cho ô lọc và cột kho, gồm kho đã ngừng; không đòi quyền kho.</summary>
    [HttpGet("warehouses")]
    [Authorize(eCommerceConsts.Permissions.Reports.InventoryTurnover)]
    public Task<IReadOnlyList<InventoryReportWarehouseDto>> GetWarehousesAsync()
        => _baoCao.GetWarehousesAsync();
}
