using eCommerce.DbMigrator;

namespace eCommerce.IntegrationTests;

/// <summary>
/// BR-019 — quy tắc phân loại môi trường (hàm thuần, không cần Docker). Chỉ chuỗi `Development`
/// (trim, không phân biệt hoa thường) là phát triển; còn lại fail-closed.
/// </summary>
public class Wp53LaMoiTruongPhatTrienTests
{
    [Theory]
    [InlineData("Development", true)]
    [InlineData("development", true)]
    [InlineData("DEVELOPMENT", true)]
    [InlineData("  Development \t", true)]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("Dev", false)]
    [InlineData("Staging", false)]
    [InlineData("Production", false)]
    [InlineData("Development2", false)]
    [InlineData("Non-Development", false)]
    public void BR019_chi_chuoi_Development_la_moi_truong_phat_trien(string? moiTruong, bool ketQua) =>
        Assert.Equal(ketQua, eCommerceIdentityDataSeedContributor.LaMoiTruongPhatTrien(moiTruong));
}
