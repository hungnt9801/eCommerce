using eCommerce.Reporting.Channels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc;

namespace eCommerce.HttpApi.Controllers;

/// <summary>
/// **HIỆU SUẤT KÊNH** (`REP-003` §6.2) — `/api/v1/reports/channel-performance`, chỉ `GET`. Lãi gộp chỉ ở `margin`,
/// `summary/margin`, `trend/margin`, đòi thêm `Reports.GrossMargin`.
/// </summary>
[ApiController]
[Route("api/v1/reports/channel-performance")]
[Authorize(eCommerceConsts.Permissions.Reports.Default)]
public class ChannelPerformanceReportsController : AbpControllerBase
{
    private readonly IChannelPerformanceReportAppService _baoCao;

    public ChannelPerformanceReportsController(IChannelPerformanceReportAppService baoCao)
    {
        _baoCao = baoCao;
    }

    /// <summary>Ngày × kênh × shop (`?tuNgay=&amp;denNgay=&amp;channelCode=&amp;channelShopId=`).</summary>
    [HttpGet]
    [Authorize(eCommerceConsts.Permissions.Reports.ChannelPerformance)]
    public Task<ChannelPerformancePageDto> GetDailyAsync([FromQuery] GetChannelPerformanceInput input)
        => _baoCao.GetDailyAsync(input);

    /// <summary>Cùng hàng cộng lãi gộp 1, lãi gộp 2.</summary>
    [HttpGet("margin")]
    [Authorize(eCommerceConsts.Permissions.Reports.ChannelPerformance)]
    [Authorize(eCommerceConsts.Permissions.Reports.GrossMargin)]
    public Task<ChannelPerformanceMarginPageDto> GetDailyMarginAsync([FromQuery] GetChannelPerformanceInput input)
        => _baoCao.GetDailyMarginAsync(input);

    /// <summary>Tổng kỳ và so sánh kênh, xếp theo doanh thu ròng.</summary>
    [HttpGet("summary")]
    [Authorize(eCommerceConsts.Permissions.Reports.ChannelPerformance)]
    public Task<ChannelPerformanceSummaryDto> GetSummaryAsync([FromQuery] GetChannelPerformanceInput input)
        => _baoCao.GetSummaryAsync(input);

    /// <summary>Tổng kỳ có lãi gộp, xếp kênh theo lãi gộp 2.</summary>
    [HttpGet("summary/margin")]
    [Authorize(eCommerceConsts.Permissions.Reports.ChannelPerformance)]
    [Authorize(eCommerceConsts.Permissions.Reports.GrossMargin)]
    public Task<ChannelPerformanceSummaryMarginDto> GetSummaryMarginAsync([FromQuery] GetChannelPerformanceInput input)
        => _baoCao.GetSummaryMarginAsync(input);

    /// <summary>Xu hướng theo ngày, tuần, tháng (`?donVi=`).</summary>
    [HttpGet("trend")]
    [Authorize(eCommerceConsts.Permissions.Reports.ChannelPerformance)]
    public Task<IReadOnlyList<ChannelTrendPointDto>> GetTrendAsync([FromQuery] GetChannelTrendInput input)
        => _baoCao.GetTrendAsync(input);

    /// <summary>Xu hướng có lãi gộp.</summary>
    [HttpGet("trend/margin")]
    [Authorize(eCommerceConsts.Permissions.Reports.ChannelPerformance)]
    [Authorize(eCommerceConsts.Permissions.Reports.GrossMargin)]
    public Task<IReadOnlyList<ChannelTrendMarginPointDto>> GetTrendMarginAsync([FromQuery] GetChannelTrendInput input)
        => _baoCao.GetTrendMarginAsync(input);
}
