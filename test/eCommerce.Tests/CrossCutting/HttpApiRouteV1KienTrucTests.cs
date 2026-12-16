using System.Reflection;
using eCommerce.HttpApi.Controllers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;

namespace eCommerce.Tests.CrossCutting;

/// <summary>
/// **Khoá `D-13` / `D-525`** (phiên `N240`, vai `qa`): MỌI controller của assembly `eCommerce.HttpApi` có `[Route]` cấp class bắt đầu
/// bằng <c>api/v1</c> (đúng ranh giới đoạn: <c>api/v1</c> hoặc <c>api/v1/...</c>, không phải <c>api/v10</c>), và không action nào
/// ghi đè bằng route tuyệt đối (<c>/...</c> hoặc <c>~/...</c>) để thoát khỏi tiền tố.
///
/// Ngoại lệ có tên (KHÔNG thuộc assembly `eCommerce.HttpApi` nên ngoài phạm vi ca này, không cần miễn trừ trong danh sách):
/// <list type="bullet">
/// <item><c>VnPayIpnController</c> (assembly `eCommerce.HttpApi.Host`) — IPN của cổng thanh toán, route do bên thứ ba cấu hình;</item>
/// <item>controller MVC của `eCommerce.Web` (<c>health-status</c>, <c>pay-gia-lap</c>, <c>sitemap.xml</c>, <c>robots.txt</c>, trang Razor) — không phải API JSON.</item>
/// </list>
/// Danh sách <see cref="NgoaiLeCoTen"/> trong assembly `HttpApi` hiện RỖNG; thêm phần tử phải kèm lý do và người duyệt.
/// </summary>
public class HttpApiRouteV1KienTrucTests
{
    /// <summary>tên controller → lý do. RỖNG: 16 controller của HttpApi đều phải ở dưới <c>api/v1</c>.</summary>
    private static readonly Dictionary<string, string> NgoaiLeCoTen = new();

    private static Type[] Controllers() => typeof(ShipmentController).Assembly.GetTypes()
        .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract && !NgoaiLeCoTen.ContainsKey(t.Name))
        .OrderBy(t => t.Name, StringComparer.Ordinal).ToArray();

    private static bool DuoiApiV1(string template) =>
        template == "api/v1" || template.StartsWith("api/v1/", StringComparison.Ordinal);

    [Fact]
    public void D13_D525_Assembly_HttpApi_co_controller_de_kiem_khong_rong()
    {
        var ten = Controllers().Select(t => t.Name).ToArray();
        Assert.True(ten.Length >= 16, $"Kỳ vọng ≥ 16 controller, thấy {ten.Length}: {string.Join(", ", ten)}");
        Assert.Contains(nameof(ShipmentController), ten);
    }

    [Fact]
    public void D13_D525_Moi_controller_HttpApi_co_Route_cap_class_duoi_api_v1()
    {
        var sai = new List<string>();
        foreach (var t in Controllers())
        {
            var routes = t.GetCustomAttributes<RouteAttribute>(inherit: false).ToArray();
            if (routes.Length != 1 || !DuoiApiV1(routes[0].Template))
                sai.Add($"{t.Name}: [{string.Join(", ", routes.Select(r => r.Template))}]");
        }

        Assert.True(sai.Count == 0, "Controller có [Route] cấp class không phải 1 route dưới api/v1 (D-13/D-525): " + string.Join(" | ", sai));
    }

    [Fact]
    public void D13_D525_Khong_action_nao_thoat_tien_to_bang_route_tuyet_doi()
    {
        var sai = new List<string>();
        foreach (var t in Controllers())
        foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        foreach (var a in m.GetCustomAttributes<RouteAttribute>(inherit: false).Cast<IRouteTemplateProvider>()
                     .Concat(m.GetCustomAttributes<HttpMethodAttribute>(inherit: false)))
        {
            var tpl = a.Template;
            if (tpl is not null && (tpl.StartsWith('/') || tpl.StartsWith('~')))
                sai.Add($"{t.Name}.{m.Name}: {tpl}");
        }

        Assert.True(sai.Count == 0, "Action ghi đè route tuyệt đối (thoát api/v1): " + string.Join(" | ", sai));
    }
}
