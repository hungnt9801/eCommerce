using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace eCommerce.Loyalty.EntityFrameworkCore;

/// <summary>
/// Project mapping EF cho 7 bảng `Loy*` (`LOY-001-arch` §4): `ConfigureLoyalty` (gọi một lần từ `eCommerceDbContext`),
/// 7 `DbSet` ở DbContext hợp nhất và migration `Added_Loyalty_Points` (một chủ migration, `W31-2a-2`).
/// </summary>
[DependsOn(
    typeof(LoyaltyDomainModule),
    typeof(AbpEntityFrameworkCoreModule)
)]
public class LoyaltyEntityFrameworkCoreModule : AbpModule
{
}
