using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;

namespace eCommerce.Application.Sales;

/// <summary>Vỏ giờ của <see cref="ReturnOverdueJob"/>. Đăng ký ở `SalesApplicationModule`, sau cờ `Sales:Workers:Enabled`.</summary>
public class ReturnOverdueWorker : AsyncPeriodicBackgroundWorkerBase
{
    public ReturnOverdueWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = (int)ReturnOverdueJob.Nhip.TotalMilliseconds;
        Timer.RunOnStart = true;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        Logger.LogInformation("JOB {Job}: bắt đầu một nhịp.", ReturnOverdueJob.TenJob);

        var soLoi = await workerContext.ServiceProvider.GetRequiredService<ReturnOverdueJob>().ChayAsync();

        Logger.LogInformation("JOB {Job}: xong nhịp, {SoLoi} lỗi.", ReturnOverdueJob.TenJob, soLoi);
    }
}
