using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;

namespace eCommerce.Loyalty;

/// <summary>
/// **WORKER ĐỐI SOÁT LÔ TIÊU MỒ CÔI** (`D-164` (3), `D-490` (1)(b); `LOY-001-arch` §5.4) — **1 lần/ngày**; chỉ được đăng ký khi `Loyalty:Workers:Enabled = true`.
/// Phát hiện + báo luôn chạy khi worker bật; **auto-void TẮT** (Setting `Loyalty:OrphanAutoVoidEnabled = false`) ⇒ 0 ghi.
///
/// Worker chỉ là **vỏ giờ** (khuôn `StockReservationExpiryWorker`: `RunOnStart`, log vô điều kiện mỗi lượt); nghiệp vụ ở <see cref="LoyaltyOrphanRedemptionJob"/>.
/// </summary>
public class LoyaltyOrphanRedemptionWorker : AsyncPeriodicBackgroundWorkerBase
{
    /// <summary>Nhịp: 24 giờ.</summary>
    public const int NhipGio = 24;

    public LoyaltyOrphanRedemptionWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = NhipGio * 60 * 60 * 1000;
        Timer.RunOnStart = true;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        Logger.LogInformation("JOB {Job}: bắt đầu một lượt.", LoyaltyOrphanRedemptionJob.TenJob);

        var job = workerContext.ServiceProvider.GetRequiredService<LoyaltyOrphanRedemptionJob>();
        var tenantLoi = await job.ChayAsync();

        Logger.LogInformation("JOB {Job}: xong lượt — {TenantLoi} tenant lỗi.", LoyaltyOrphanRedemptionJob.TenJob, tenantLoi);
    }
}
