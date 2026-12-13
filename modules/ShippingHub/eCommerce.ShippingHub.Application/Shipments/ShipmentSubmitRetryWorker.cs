using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>WORKER THỬ LẠI TẠO VẬN ĐƠN</b> (<c>SHP-001-arch</c> §5.4, <c>W20-2h</c>) — chỉ là VỎ GIỜ (khuôn <c>LoyaltyOrphanRedemptionWorker</c>); nghiệp vụ ở <see cref="ShipmentSubmitRetryJob"/>.
/// Chu kỳ đọc từ ABP Setting <c>ShippingHub.SubmitRetryPeriodSeconds</c> (mặc định 300 s) MỖI nhịp; <c>RunOnStart = true</c> (luật CHN-002/S10: mọi worker định kỳ chạy một nhịp ngay khi khởi động).
/// 🚨 Đăng ký ở <c>ShippingHubApplicationModule.OnApplicationInitializationAsync</c> — thiếu dòng đó thì job không bao giờ chạy và không có lỗi nào.
/// </summary>
public class ShipmentSubmitRetryWorker : AsyncPeriodicBackgroundWorkerBase
{
    public ShipmentSubmitRetryWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = ShippingHubSettingNames.Defaults.SubmitRetryPeriodSeconds * 1000;
        Timer.RunOnStart = true;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        Logger.LogInformation("JOB {Job}: bắt đầu một nhịp.", ShipmentSubmitRetryJob.TenJob);

        var job = workerContext.ServiceProvider.GetRequiredService<ShipmentSubmitRetryJob>();
        var tenantLoi = await job.ChayAsync();

        // Chu kỳ lấy từ Setting mỗi nhịp (đổi Setting có hiệu lực từ nhịp kế).
        var chuKyGiay = await job.DocChuKyGiayAsync();
        Timer.Period = chuKyGiay * 1000;

        Logger.LogInformation("JOB {Job}: xong nhịp — {TenantLoi} tenant lỗi; nhịp kế sau {ChuKy}s.", ShipmentSubmitRetryJob.TenJob, tenantLoi, chuKyGiay);
    }
}
