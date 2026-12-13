using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Carriers;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;

namespace eCommerce.DbMigrator;

/// <summary>
/// **SEED HÃNG `ghn`** (`SHP-001-arch` §4, bảng `ShpCarriers`; lát `W20-2c`).
///
/// 🚨 Seed **tắt sẵn**: <c>IsEnabled = false</c> (fail-closed, E1) — bật hãng là hành động của người vận hành sau khi có token
/// (token KHÔNG lưu DB, BR-015: chỉ <c>ConfigKey = "ghn"</c> tra <c>ShippingHubOptions.Providers</c>). Đây cũng là đường lùi (1) của §4.1.
/// <c>AddressModel = TwoLevel</c> (ADR-06).
///
/// 🔑 **IDEMPOTENT THEO <c>(TenantId, ProviderCode)</c>** — khớp unique index <c>UX_ShpCarriers_TenantId_ProviderCode</c> (NND), không theo
/// <c>count()</c>. <c>IDataSeeder</c> đã <c>CurrentTenant.Change(context.TenantId)</c> nên filter tenant của ABP tự áp cho <c>AnyAsync</c>.
/// 📌 Chỉ seed ở **host** (<c>TenantId = null</c>, dùng chung) — chạy cho tenant cụ thể thì bỏ qua, tránh nhân bản dòng theo tenant.
/// </summary>
public class ShippingCarrierDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly IRepository<ShpCarrier, Guid> _carriers;
    private readonly IGuidGenerator _guidGenerator;

    public ShippingCarrierDataSeedContributor(
        IRepository<ShpCarrier, Guid> carriers,
        IGuidGenerator guidGenerator)
    {
        _carriers = carriers;
        _guidGenerator = guidGenerator;
    }

    public async Task SeedAsync(DataSeedContext context)
    {
        if (context.TenantId is not null)
        {
            return;
        }

        if (await _carriers.AnyAsync(c => c.TenantId == null && c.ProviderCode == ShippingHubConsts.GhnProviderCode))
        {
            return;
        }

        await _carriers.InsertAsync(
            new ShpCarrier(
                _guidGenerator.Create(),
                tenantId: null,
                providerCode: ShippingHubConsts.GhnProviderCode,
                displayName: "Giao Hàng Nhanh",
                addressModel: CarrierAddressModel.TwoLevel,
                configKey: ShippingHubConsts.GhnProviderCode,
                isEnabled: false),
            autoSave: true);
    }
}
