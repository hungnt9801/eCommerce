using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace eCommerce.ShippingHub.EntityFrameworkCore;

/// <summary>
/// Project mapping EF cho 5 bảng <c>Shp*</c> (<c>SHP-001-arch</c> §4): <c>ConfigureShippingHub</c> (gọi MỘT lần từ <c>eCommerceDbContext</c>),
/// 5 <c>DbSet</c> ở DbContext hợp nhất và migration <c>Added_ShippingHub_CarriersAndShipments</c> (một chủ migration, lát <c>W20-2c</c> lượt sau).
/// </summary>
[DependsOn(
    typeof(ShippingHubDomainModule),
    typeof(AbpEntityFrameworkCoreModule)
)]
public class ShippingHubEntityFrameworkCoreModule : AbpModule
{
}
