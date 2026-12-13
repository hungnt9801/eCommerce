using Volo.Abp.Application;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Caching;
using Volo.Abp.DistributedLocking;
using Volo.Abp.EventBus;
using Volo.Abp.Modularity;

namespace eCommerce.ShippingHub;

/// <summary>
/// <b>MODULE <c>ShippingHub</c> — APPLICATION</b> (<c>SHP-001-arch</c> §2, B5). Khung ở lát <c>W20-2c</c>.
///
/// 🔒 <c>DependsOn</c> đúng danh sách B5; <b>không</b> <c>DependsOn</c> module Application của <c>Address</c>/<c>Sales</c> (hiện thực
/// <c>ICarrierAddressCodeDirectory</c>/<c>IOrderShippingDirectory</c> do Host đăng ký — khuôn <c>PosApplicationModule</c>).
/// 📌 Đã nằm trong <c>[DependsOn]</c> của Host (lát <c>W20-2c-3</c>) nhưng chưa có app service/endpoint nào (lát <c>W20-2f</c>).
/// </summary>
[DependsOn(
    typeof(ShippingHubDomainModule),
    typeof(Contracts.ShippingHubApplicationContractsModule),
    typeof(AbpDddApplicationModule),
    typeof(AbpBackgroundWorkersModule),
    typeof(AbpDistributedLockingModule),
    typeof(AbpEventBusModule),
    typeof(AbpCachingModule)
)]
public class ShippingHubApplicationModule : AbpModule
{
}
