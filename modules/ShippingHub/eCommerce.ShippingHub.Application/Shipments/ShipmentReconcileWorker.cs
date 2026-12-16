using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>WORKER ĐỐI SOÁT CHỦ ĐỘNG</b> (<c>SHP-002-arch</c> §5.3/§6) — VỎ GIỜ khuôn <c>ShipmentSubmitRetryWorker</c>; nghiệp vụ ở <see cref="ShipmentReconcileJob"/>.
/// Chu kỳ = Setting <c>ShippingHub.ReconcilePeriodSeconds</c> (mặc định 900 s) đọc MỖI nhịp; <c>RunOnStart = true</c>.
/// 🚨 Chỉ đăng ký khi cờ <c>ShippingHub:Workers:Enabled = true</c> (<c>D-534</c>) ở <c>ShippingHubApplicationModule.OnApplicationInitializationAsync</c>.
/// </summary>
public class ShipmentReconcileWorker : AsyncPeriodicBackgroundWorkerBase
{
    public ShipmentReconcileWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = ShippingHubSettingNames.Defaults.ReconcilePeriodSeconds * 1000;
        Timer.RunOnStart = true;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        Logger.LogInformation("JOB {Job}: bắt đầu một nhịp.", ShipmentReconcileJob.TenJob);

        var job = workerContext.ServiceProvider.GetRequiredService<ShipmentReconcileJob>();
        var nhomLoi = await job.ChayAsync();

        var chuKyGiay = await job.DocChuKyGiayAsync();
        Timer.Period = chuKyGiay * 1000;

        Logger.LogInformation("JOB {Job}: xong nhịp — {NhomLoi} nhóm lỗi; nhịp kế sau {ChuKy}s.", ShipmentReconcileJob.TenJob, nhomLoi, chuKyGiay);
    }
}
