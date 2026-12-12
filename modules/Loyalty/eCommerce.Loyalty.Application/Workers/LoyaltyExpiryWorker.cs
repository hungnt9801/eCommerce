using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;

namespace eCommerce.Loyalty;

/// <summary>
/// **WORKER HẾT HẠN ĐIỂM** (`LOY-001` `D10`; `LOY-001-arch` §5.4) — **1 lần/ngày**, **TẮT** mặc định (chỉ được đăng ký khi `Loyalty:Workers:Enabled = true`,
/// xem <c>LoyaltyApplicationModule.OnApplicationInitializationAsync</c> — thiếu dòng đăng ký thì job KHÔNG BAO GIỜ chạy và không có lỗi biên dịch).
///
/// Worker chỉ là **vỏ giờ**: toàn bộ nghiệp vụ ở <see cref="LoyaltyExpiryJob"/> (khoá job, idempotency theo kỳ, UoW mỗi khách).
/// `RunOnStart = true` an toàn: chạy lại cùng ngày (restart) bị idempotency `LoyaltyExpire:{t}:{kỳ}` chặn — không nhân đôi bút toán `Expire`.
/// </summary>
public class LoyaltyExpiryWorker : AsyncPeriodicBackgroundWorkerBase
{
    /// <summary>Nhịp: 24 giờ.</summary>
    public const int NhipGio = 24;

    public LoyaltyExpiryWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = NhipGio * 60 * 60 * 1000;
        Timer.RunOnStart = true;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        // 📌 LOG VÔ ĐIỀU KIỆN ở đầu mỗi lượt — phân biệt "job không chạy" với "chạy mà không có việc".
        Logger.LogInformation("JOB {Job}: bắt đầu một lượt.", LoyaltyExpiryJob.TenJob);

        var job = workerContext.ServiceProvider.GetRequiredService<LoyaltyExpiryJob>();
        var tenantLoi = await job.ChayAsync();

        Logger.LogInformation("JOB {Job}: xong lượt — {TenantLoi} tenant lỗi.", LoyaltyExpiryJob.TenJob, tenantLoi);
    }
}
