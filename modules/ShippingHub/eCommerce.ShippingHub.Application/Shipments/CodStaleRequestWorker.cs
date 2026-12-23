using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>Vỏ giờ của <see cref="CodStaleRequestJob"/>; chu kỳ đọc từ Setting <c>ShippingHub.Cod.ReconcilePeriodSeconds</c> mỗi nhịp. Đăng ký ở <c>ShippingHubApplicationModule</c>.</summary>
public class CodStaleRequestWorker : AsyncPeriodicBackgroundWorkerBase
{
    public CodStaleRequestWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = ShippingHubSettingNames.Defaults.CodReconcilePeriodSeconds * 1000;
        Timer.RunOnStart = true;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        Logger.LogInformation("JOB {Job}: bắt đầu một nhịp.", CodStaleRequestJob.TenJob);

        var job = workerContext.ServiceProvider.GetRequiredService<CodStaleRequestJob>();
        var tenantLoi = await job.ChayAsync();

        var chuKyGiay = await job.DocChuKyGiayAsync();
        Timer.Period = chuKyGiay * 1000;

        Logger.LogInformation("JOB {Job}: xong nhịp — {TenantLoi} tenant lỗi; nhịp kế sau {ChuKy}s.", CodStaleRequestJob.TenJob, tenantLoi, chuKyGiay);
    }
}
