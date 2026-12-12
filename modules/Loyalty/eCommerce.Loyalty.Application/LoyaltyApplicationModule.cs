using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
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
    }
}
