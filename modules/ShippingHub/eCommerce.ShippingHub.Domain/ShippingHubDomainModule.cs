using Volo.Abp.Domain;
using Volo.Abp.Modularity;

namespace eCommerce.ShippingHub;

/// <summary>
/// Module <b>ShippingHub</b> — tầng Domain (<c>SHP-001-arch</c> §2): 5 entity <c>Shp*</c> (lát <c>W20-2c</c>); máy trạng thái, hàm thuần,
/// cổng adapter dựng ở <c>W20-2d</c>/<c>W20-2e</c>.
/// 🔒 Domain CHỈ tham chiếu <c>ShippingHub.Domain.Shared</c> + ABP Ddd.Domain + <c>eCommerce.Kernel</c>; 0 tham chiếu module khác.
/// </summary>
[DependsOn(
    typeof(AbpDddDomainModule),
    typeof(ShippingHubDomainSharedModule),
    typeof(eCommerce.Kernel.eCommerceKernelModule)
)]
public class ShippingHubDomainModule : AbpModule
{
}
