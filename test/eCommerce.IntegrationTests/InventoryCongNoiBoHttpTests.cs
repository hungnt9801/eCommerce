using System.Net;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `SAL-006-arch` N6 trên HTTP thật: cổng nhập/xuất kho nội bộ không kiểm quyền nên không được có route. Đo bằng danh mục route mà
/// ABP tự công bố, có đối chứng dương để ca không xanh vì danh mục rỗng.
/// </summary>
[Collection("loyalty-http")]
public class InventoryCongNoiBoHttpTests(LoyaltyHttpHostFixture ha)
{
    [Fact]
    public async Task N6_cong_kho_noi_bo_KHONG_co_route()
    {
        using var phanHoi = await ha.Admin.GetAsync("/api/abp/api-definition");
        var danhMuc = await phanHoi.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, phanHoi.StatusCode);
        Assert.Contains("api/app/stock-document", danhMuc, StringComparison.Ordinal);
        Assert.DoesNotContain("api/app/customer-return-gateway", danhMuc, StringComparison.Ordinal);
        Assert.DoesNotContain("api/app/pos-stock-gateway", danhMuc, StringComparison.Ordinal);
    }
}
