using Volo.Abp.Application.Services;

namespace eCommerce.Reporting.Channels;

/// <summary>
/// **API HIỆU SUẤT KÊNH** (`REP-003` §6.1) — `/api/v1/reports/channel-performance/**`. Chỉ đọc read-model. Mọi method đòi
/// `Reports.ChannelPerformance`; lãi gộp chỉ ở các method `*Margin*`, đòi thêm `Reports.GrossMargin`.
/// </summary>
public interface IChannelPerformanceReportAppService : IApplicationService
{
    Task<ChannelPerformancePageDto> GetDailyAsync(GetChannelPerformanceInput input);

    Task<ChannelPerformanceMarginPageDto> GetDailyMarginAsync(GetChannelPerformanceInput input);

    /// <summary>Tổng kỳ và so sánh kênh, xếp theo doanh thu ròng.</summary>
    Task<ChannelPerformanceSummaryDto> GetSummaryAsync(GetChannelPerformanceInput input);

    /// <summary>Cùng tập kênh, xếp theo lãi gộp 2, thiếu giá vốn đứng cuối.</summary>
    Task<ChannelPerformanceSummaryMarginDto> GetSummaryMarginAsync(GetChannelPerformanceInput input);

    Task<IReadOnlyList<ChannelTrendPointDto>> GetTrendAsync(GetChannelTrendInput input);

    Task<IReadOnlyList<ChannelTrendMarginPointDto>> GetTrendMarginAsync(GetChannelTrendInput input);
}
