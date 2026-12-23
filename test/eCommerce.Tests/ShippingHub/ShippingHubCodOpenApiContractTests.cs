using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using eCommerce.HttpApi.Controllers;
using Microsoft.AspNetCore.Mvc.Routing;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-003` — hợp đồng <c>packages/api-client/openapi.v1.json</c> (đầu vào sinh <c>schema.d.ts</c>) phải khai đủ mọi route COD của <see cref="ShipmentController"/>.
/// Cổng <c>pnpm gen:api</c> chỉ so <c>schema.d.ts</c> với tệp này ⇒ quên chụp lại hợp đồng thì không cổng nào đỏ.
/// </summary>
public class ShippingHubCodOpenApiContractTests
{
    [Fact]
    public void openapi_v1_khai_du_8_route_COD_cua_controller()
    {
        var goc = new DirectoryInfo(AppContext.BaseDirectory);
        while (goc is not null && !File.Exists(Path.Combine(goc.FullName, "eCommerce.slnx")))
            goc = goc.Parent;
        Assert.NotNull(goc);
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(goc.FullName, "packages", "api-client", "openapi.v1.json")));
        var paths = doc.RootElement.GetProperty("paths");

        var route = typeof(ShipmentController).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .SelectMany(m => m.GetCustomAttributes<HttpMethodAttribute>())
            .Where(a => a.Template is { } t && t.Contains("cod", StringComparison.Ordinal))
            .Select(a => (Verb: a.HttpMethods.Single().ToLowerInvariant(), Path: "/api/v1/shipping/" + Regex.Replace(a.Template!, ":[a-z]+}", "}")))
            .ToList();

        Assert.Equal(8, route.Count);
        var thieu = route.Where(r => !paths.TryGetProperty(r.Path, out var p) || !p.TryGetProperty(r.Verb, out _)).Select(r => $"{r.Verb.ToUpperInvariant()} {r.Path}");
        Assert.Empty(thieu);
    }
}
