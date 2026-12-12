using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace eCommerce.Loyalty.EntityFrameworkCore;

/// <summary>
/// Project mapping EF cho 7 bảng `Loy*` (`LOY-001-arch` §4). **Khung ở lát `W31-2a-1`**: `ConfigureLoyalty`,
/// 7 `DbSet` và migration `Added_Loyalty_Points` thuộc lát `W31-2a-2` (một chủ migration).
/// </summary>
[DependsOn(
    typeof(LoyaltyDomainModule),
    typeof(AbpEntityFrameworkCoreModule)
)]
public class LoyaltyEntityFrameworkCoreModule : AbpModule
{
}
