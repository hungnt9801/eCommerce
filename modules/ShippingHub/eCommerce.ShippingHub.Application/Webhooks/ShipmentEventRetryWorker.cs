using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;

namespace eCommerce.ShippingHub.Webhooks;

/// <summary>
/// <b>WORKER NHẶT LẠI SỰ KIỆN <c>Received</c></b> (<c>SHP-002-arch</c> §5.4/§6) — VỎ GIỜ khuôn <c>ShipmentSubmitRetryWorker</c>; nghiệp vụ ở <see cref="ShipmentEventRetryJob"/>.
/// Chu kỳ = Setting <c>ShippingHub.UnprocessedEventRetryMinutes</c> (mặc định 10 phút) đọc MỖI nhịp; <c>RunOnStart = true</c>.
/// 🚨 Chỉ đăng ký khi cờ <c>ShippingHub:Workers:Enabled = true</c> (<c>D-534</c>) ở <c>ShippingHubApplicationModule.OnApplicationInitializationAsync</c>.
/// </summary>
public class ShipmentEventRetryWorker : AsyncPeriodicBackgroundWorkerBase
{
    public ShipmentEventRetryWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = ShippingHubSettingNames.Defaults.UnprocessedEventRetryMinutes * 60 * 1000;
        Timer.RunOnStart = true;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        Logger.LogInformation("JOB {Job}: bắt đầu một nhịp.", ShipmentEventRetryJob.TenJob);

        var job = workerContext.ServiceProvider.GetRequiredService<ShipmentEventRetryJob>();
        var tenantLoi = await job.ChayAsync();

        var chuKyGiay = await job.DocChuKyGiayAsync();
        Timer.Period = chuKyGiay * 1000;

        Logger.LogInformation("JOB {Job}: xong nhịp — {TenantLoi} tenant lỗi; nhịp kế sau {ChuKy}s.", ShipmentEventRetryJob.TenJob, tenantLoi, chuKyGiay);
    }
}
