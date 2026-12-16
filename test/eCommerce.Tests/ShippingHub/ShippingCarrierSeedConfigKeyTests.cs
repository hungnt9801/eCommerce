using eCommerce.DbMigrator;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Carriers;
using eCommerce.Tests.Pricing.HaTang;
using Volo.Abp.Data;
using Volo.Abp.Guids;
using Xunit;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// **`SHP-001` `W20-4`, `D-531` ⑥(d)** — khoá giả định của Q27 (a): FE suy nhãn khối cấu hình `ShippingHub:Providers:«providerCode thường»`
/// nên MỌI hãng do seed tạo phải có <c>ConfigKey == ProviderCode</c> (`CarrierDto` không trả `ConfigKey`). Chạy
/// <c>ShippingCarrierDataSeedContributor</c> THẬT với repo giả in-memory (không PostgreSQL; bản PostgreSQL thật là
/// <c>PostgreSqlShippingHubSeedTests</c> ở IntegrationTests). Liên quan <b>BR-SHP-001-011</b>/<b>BR-SHP-001-015</b> (cấu hình theo dữ liệu, không token ở DB).
/// </summary>
public class ShippingCarrierSeedConfigKeyTests
{
    private sealed class GuidSeq : IGuidGenerator
    {
        public Guid Create() => Guid.NewGuid();
    }

    private static (ShippingCarrierDataSeedContributor Seed, RepoGia<ShpCarrier> Repo) Dung()
    {
        var repo = new RepoGia<ShpCarrier>();
        return (new ShippingCarrierDataSeedContributor(repo, new GuidSeq()), repo);
    }

    [Fact]
    public async Task D531_6d_moi_hang_do_seed_tao_co_ConfigKey_bang_ProviderCode()
    {
        var (seed, repo) = Dung();
        await seed.SeedAsync(new DataSeedContext(null));

        var hang = Assert.Single(repo.TatCa); // seed hiện chỉ có `ghn`; thêm hãng ⇒ vòng lặp dưới vẫn khoá luật
        foreach (var c in repo.TatCa)
            Assert.True(c.ConfigKey == c.ProviderCode, $"hãng '{c.ProviderCode}': ConfigKey='{c.ConfigKey}' ≠ ProviderCode (vỡ giả định Q27 (a) / khoiCauHinhHang của FE).");
        Assert.Equal("ghn", hang.ProviderCode);
        Assert.Equal(ShippingHubConsts.GhnProviderCode, hang.ConfigKey);
        Assert.False(hang.IsEnabled, "seed tắt sẵn (fail-closed E1).");
        Assert.Null(hang.TenantId);
    }

    [Fact]
    public async Task D531_6d_seed_idempotent_chay_lai_khong_chen_them_va_tenant_cu_the_bi_bo_qua()
    {
        var (seed, repo) = Dung();
        await seed.SeedAsync(new DataSeedContext(null));
        await seed.SeedAsync(new DataSeedContext(null));
        Assert.Equal(1, repo.SoLanChen);

        await seed.SeedAsync(new DataSeedContext(Guid.NewGuid())); // chạy cho tenant ⇒ bỏ qua
        Assert.Equal(1, repo.SoLanChen);
    }
}
