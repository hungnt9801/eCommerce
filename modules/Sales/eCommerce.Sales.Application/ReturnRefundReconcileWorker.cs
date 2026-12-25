using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;

namespace eCommerce.Application.Sales;

/// <summary>Vỏ giờ của <see cref="ReturnRefundReconcileJob"/>. Đăng ký ở `SalesApplicationModule`, sau cờ `Sales:Workers:Enabled`.</summary>
public class ReturnRefundReconcileWorker : AsyncPeriodicBackgroundWorkerBase
{
    public ReturnRefundReconcileWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = (int)ReturnRefundReconcileJob.Nhip.TotalMilliseconds;
        Timer.RunOnStart = true;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        Logger.LogInformation("JOB {Job}: bắt đầu một nhịp.", ReturnRefundReconcileJob.TenJob);

        var soLoi = await workerContext.ServiceProvider.GetRequiredService<ReturnRefundReconcileJob>().ChayAsync();

        Logger.LogInformation("JOB {Job}: xong nhịp, {SoLoi} lỗi.", ReturnRefundReconcileJob.TenJob, soLoi);
    }
}
