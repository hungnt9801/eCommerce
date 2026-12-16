using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Application;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.DistributedLocking;
using Volo.Abp.EventBus;
using Volo.Abp.Modularity;

namespace eCommerce.Loyalty;

/// <summary>
/// **MODULE `Loyalty` — APPLICATION** (`LOY-001-arch` §2, B6). Khung ở lát `W31-2a-1`.
///
/// 🔒 `DependsOn` đúng danh sách B6; **không** `DependsOn` `CustomersApplicationModule` (gọi `ICustomerLedger`
/// qua Contracts, không kéo module Customers vào đồ thị DI — khuôn `PosApplicationModule`).
/// </summary>
[DependsOn(
    typeof(LoyaltyDomainModule),
    typeof(Contracts.LoyaltyApplicationContractsModule),
    typeof(AbpDddApplicationModule),
    typeof(AbpBackgroundWorkersModule),
    typeof(AbpDistributedLockingModule),
    typeof(AbpEventBusModule)
)]
public class LoyaltyApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // Lượt ②: mặc định không có header ⇒ `redeem` NÉM `0006`; Host đăng ký đè bản đọc HTTP (khuôn `AddressApplicationModule`).
        context.Services.TryAddTransient<ILoyaltyIdempotencyKeyAccessor, KhongCoIdempotencyKey>();

        // Lượt ③a: cờ vận hành `Loyalty:Workers:Enabled` (mặc định false) — khuôn `PromotionOptions` (`PromotionsApplicationModule`).
        Configure<LoyaltyWorkersOptions>(context.Services.GetConfiguration().GetSection(LoyaltyWorkersOptions.Section));
    }

    /// <summary>
    /// 🚨 **ĐĂNG KÝ WORKER — THIẾU DÒNG NÀY THÌ JOB KHÔNG BAO GIỜ CHẠY** và không có lỗi biên dịch (khuôn `PromotionsApplicationModule`).
    /// Bọc cờ <c>Loyalty:Workers:Enabled</c>: **TẮT** (mặc định) ⇒ không đăng ký worker nào.
    /// </summary>
    public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        var tuyChon = context.ServiceProvider.GetRequiredService<IOptions<LoyaltyWorkersOptions>>().Value;
        if (!tuyChon.Enabled)
        {
            return;
        }

        await context.AddBackgroundWorkerAsync<LoyaltyExpiryWorker>();
        // 🆕 `D-164` (3) / `D-490` (1)(b) — đối soát lô tiêu mồ côi (auto-void vẫn TẮT riêng theo tenant).
        await context.AddBackgroundWorkerAsync<LoyaltyOrphanRedemptionWorker>();
    }
}
