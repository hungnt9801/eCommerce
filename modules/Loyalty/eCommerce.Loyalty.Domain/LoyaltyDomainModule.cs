using Volo.Abp.Domain;
using Volo.Abp.Modularity;

namespace eCommerce.Loyalty;

/// <summary>
/// Module <b>Loyalty</b> — tầng Domain (`LOY-001`, `LOY-001-arch` §2): tài khoản/lô/sổ điểm, máy trạng thái,
/// hàm thuần (earn `Floor2`, tiêu FIFO, giảm lô `D-167`, thu hồi luỹ kế `D-165`), mã lỗi, khoá phân tán, hằng.
///
/// 🔒 Ranh giới (arch §2): Domain CHỈ tham chiếu `eCommerce.Kernel` + `eCommerce.Domain.Shared`;
/// **0** tham chiếu Messaging/Sales/Customers/Pos.
/// </summary>
[DependsOn(
    typeof(AbpDddDomainModule),
    typeof(eCommerce.Kernel.eCommerceKernelModule),
    typeof(eCommerceDomainSharedModule)
)]
public class LoyaltyDomainModule : AbpModule
{
}
