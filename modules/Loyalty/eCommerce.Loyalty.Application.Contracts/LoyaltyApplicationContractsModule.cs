using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace eCommerce.Loyalty.Contracts;

/// <summary>Module tầng Contracts của `Loyalty` (`LOY-001-arch` §2). Khung — hợp đồng cổng/app service dựng ở `W31-2b`/`2c`.</summary>
[DependsOn(
    typeof(AbpDddApplicationContractsModule)
)]
public class LoyaltyApplicationContractsModule : AbpModule
{
}
