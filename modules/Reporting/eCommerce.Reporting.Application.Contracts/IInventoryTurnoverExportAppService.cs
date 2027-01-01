using Volo.Abp.Application.Services;
using Volo.Abp.Content;

namespace eCommerce.Reporting.Inventory;

/// <summary>
/// **XUẤT XLSX TỒN KHO LUÂN CHUYỂN** (`REP-003` §6.2), đòi đủ `Reports.Default`, `Reports.InventoryTurnover` và
/// `Reports.Export` (`D-766`); cột giá vốn chỉ khi người gọi còn có `Reports.GrossMargin`.
/// Tách khỏi <see cref="IInventoryTurnoverReportAppService"/> vì trả tệp chứ không trả trang số.
/// </summary>
public interface IInventoryTurnoverExportAppService : IApplicationService
{
    Task<IRemoteStreamContent> ExportAsync(ExportInventoryTurnoverInput input);
}
