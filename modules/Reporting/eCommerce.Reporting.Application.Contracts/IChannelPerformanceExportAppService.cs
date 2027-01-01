using Volo.Abp.Application.Services;
using Volo.Abp.Content;

namespace eCommerce.Reporting.Channels;

/// <summary>
/// **XUẤT XLSX HIỆU SUẤT KÊNH** (`REP-003` §6.2), đòi đủ `Reports.Default`, `Reports.ChannelPerformance` và
/// `Reports.Export` (`D-766`); cột lãi gộp chỉ khi người gọi còn có `Reports.GrossMargin`.
/// Tách khỏi <see cref="IChannelPerformanceReportAppService"/> vì trả tệp chứ không trả số.
/// </summary>
public interface IChannelPerformanceExportAppService : IApplicationService
{
    Task<IRemoteStreamContent> ExportAsync(ExportChannelPerformanceInput input);
}
