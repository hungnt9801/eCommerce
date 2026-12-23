using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>Vỏ giờ của <see cref="CodReconcileJob"/>; chu kỳ đọc từ Setting <c>ShippingHub.Cod.ReconcilePeriodSeconds</c> mỗi nhịp. Đăng ký ở <c>ShippingHubApplicationModule</c>.</summary>
public class CodReconcileWorker : AsyncPeriodicBackgroundWorkerBase
{
    public CodReconcileWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = ShippingHubSettingNames.Defaults.CodReconcilePeriodSeconds * 1000;
        Timer.RunOnStart = true;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        Logger.LogInformation("JOB {Job}: bắt đầu một nhịp.", CodReconcileJob.TenJob);

        var job = workerContext.ServiceProvider.GetRequiredService<CodReconcileJob>();
        var nhomLoi = await job.ChayAsync();

        var chuKyGiay = await job.DocChuKyGiayAsync();
        Timer.Period = chuKyGiay * 1000;

        Logger.LogInformation("JOB {Job}: xong nhịp — {NhomLoi} nhóm lỗi; nhịp kế sau {ChuKy}s.", CodReconcileJob.TenJob, nhomLoi, chuKyGiay);
    }
}
