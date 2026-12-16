using Volo.Abp.Modularity;

namespace eCommerce.ShippingHub;

/// <summary>
/// Module <b>ShippingHub</b> — tầng Domain.Shared (<c>SHP-001-arch</c> §2, <c>D-515</c> (3)): enum lưu DB, mã lỗi, hằng độ dài cột.
/// 🔒 CHỈ phụ thuộc ABP core — 0 tham chiếu project trong repo (test B3 kiểm <c>.csproj</c>).
/// Module rỗng (khuôn <c>eCommerceKernelModule</c>) — có mặt để assembly nằm trong ĐỒ THỊ MODULE ABP (thiếu ⇒ không quét DI).
/// </summary>
public class ShippingHubDomainSharedModule : AbpModule
{
}
