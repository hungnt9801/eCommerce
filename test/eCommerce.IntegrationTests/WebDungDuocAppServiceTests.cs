using eCommerce.Application.Contracts.Sales;
using eCommerce.Customers;
using eCommerce.Sales;
using eCommerce.Web;
using eCommerce.Web.Controllers;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace eCommerce.IntegrationTests;

/// <summary>
/// Tiến trình **Web** có đồ thị module riêng với Host: app service đổi ctor mà Web chưa nạp module tương ứng thì màn MVC trả `500`,
/// trong khi build và mọi test trên Host vẫn xanh.
/// </summary>
[Collection("loyalty-host")]
public class WebDungDuocAppServiceTests(LoyaltyHostFixture ha)
{
    [Fact]
    public async Task Web_dung_duoc_app_service_cua_cac_man_MVC()
    {
        var thuMuc = Directory.CreateTempSubdirectory("qa-web-di-");
        try
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                ContentRootPath = thuMuc.FullName, EnvironmentName = Environments.Development
            });
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = ha.MoiTruong.ChuoiKetNoi(ha.Db)
            });
            builder.Host.UseAutofac();
            await builder.AddApplicationAsync<eCommerceWebModule>();
            await using var app = builder.Build();
            using var scope = app.Services.CreateScope();

            foreach (var kieu in new[]
                     {
                         typeof(IOrderReturnAppService), typeof(IDonHangAppService), typeof(IOrderStatusAppService), typeof(ICustomerAppService)
                     })
            {
                Assert.NotNull(scope.ServiceProvider.GetRequiredService(kieu));
            }

            // Chính hai controller của `/TraHang`, `/DonHang` phải dựng được (`D-663`).
            foreach (var kieu in new[] { typeof(TraHangController), typeof(DonHangController) })
            {
                Assert.NotNull(ActivatorUtilities.CreateInstance(scope.ServiceProvider, kieu));
            }
        }
        finally
        {
            thuMuc.Delete(recursive: true);
        }
    }
}
