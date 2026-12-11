using eCommerce.Observability;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `D-439` ⑥ (`WEB-001` BR-020): lớp che chỉ có tác dụng trên provider ĐÃ BỌC. Ca này dựng DI của Host thật
/// (đủ đồ thị module, **không** khởi chạy, không mở kết nối nào) và khẳng định mọi `ILoggerProvider` đều là
/// <see cref="DemLoiGhiLogProvider"/> ⇒ ai đăng ký provider SAU `ThemDemLoiGhiLog` thì ca này đỏ.
/// </summary>
[Collection("wp53")]
public class D439HostLoggerProviderTests
{
    [Fact]
    public async Task D439_BR020_moi_ILoggerProvider_cua_Host_la_DemLoiGhiLogProvider()
    {
        var thuMuc = Directory.CreateTempSubdirectory("wp53-host-").FullName;

        try
        {
            // Địa chỉ chết có chủ đích: ca này không được phép chạm DB/Redis nào.
            const string ketNoiChet =
                "Host=127.0.0.1;Port=1;Database=wp53_khong_ton_tai;Username=khong;Password=khong;Timeout=1";
            Wp53MoiTruongFixture.ChepCauHinhHost(thuMuc, ketNoiChet, "127.0.0.1:1");

            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                ContentRootPath = thuMuc,
                EnvironmentName = Environments.Development,
            });

            // Đè cả biến môi trường kế thừa (shell máy dev có thể đặt sẵn chuỗi trỏ DB dev).
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = ketNoiChet,
                ["Redis:Configuration"] = "127.0.0.1:1",
            });

            // Fail-closed trước khi dựng module: mọi chuỗi kết nối hiệu lực phải là địa chỉ chết ở trên.
            Assert.All(
                builder.Configuration.GetSection("ConnectionStrings").GetChildren(),
                x => Assert.Equal(ketNoiChet, x.Value));
            Assert.Equal(ketNoiChet, builder.Configuration.GetConnectionString("Default"));

            builder.Host.UseAutofac();
            await builder.AddApplicationAsync<eCommerceHttpApiHostModule>();

            await using var app = builder.Build();

            var cacProvider = app.Services.GetServices<ILoggerProvider>().ToList();

            Assert.NotEmpty(cacProvider);
            Assert.All(cacProvider, p => Assert.IsType<DemLoiGhiLogProvider>(p));
        }
        finally
        {
            Directory.Delete(thuMuc, recursive: true);
        }
    }
}
