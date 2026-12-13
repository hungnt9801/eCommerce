using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace eCommerce.ShippingHub.Contracts;

/// <summary>
/// Module tầng Contracts của <c>ShippingHub</c> (<c>SHP-001-arch</c> §2, B3). Khung — <c>IShipmentAppService</c> + DTO + ETO dựng ở <c>W20-2f</c>.
/// 🔒 CHỈ phụ thuộc <c>ShippingHubDomainSharedModule</c> + ABP Ddd.Application.Contracts + Kernel — KHÔNG <c>ShippingHub.Domain</c>.
/// </summary>
[DependsOn(
    typeof(ShippingHubDomainSharedModule),
    typeof(AbpDddApplicationContractsModule)
)]
public class ShippingHubApplicationContractsModule : AbpModule
{
}
