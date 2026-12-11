using System.Reflection;
using System.Text.Json;
using eCommerce.Address;
using eCommerce.HttpApi.Controllers;
using eCommerce.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Authorization.Permissions;

namespace eCommerce.Tests.AddressNormalization;

/// <summary>
/// `ADDR-003` lát **S7** — bề mặt `/api/v1/address-normalization/**` đúng allowlist **8** route (`D-482`) và
/// `TC-22` (BR-13): app service có `[Authorize]` cấp class + permission đã định nghĩa. Phản chiếu + đọc tệp hợp
/// đồng, không Host/DB; ma trận `401`/`403`/`200` ở `eCommerce.IntegrationTests/AddressNormalizationHttpTests.cs`.
/// </summary>
public class AddressNormalizationV1SurfaceTests
{
    private const string RouteGoc = "api/v1/address-normalization";

    private static readonly string[] Allowlist =
    [
        "GET review-queue",
        "GET candidates",
        "GET review-wards",
        "POST confirm",
        "POST reject",
        "POST import-unit-mappings",
        "GET unit-mapping-imports",
        "GET mappings"
    ];

    private static List<(string Verb, string Template, MethodInfo Method)> RouteCuaController()
        => typeof(AddressNormalizationController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName)
            .Select(m => (Method: m, Http: m.GetCustomAttributes<HttpMethodAttribute>().SingleOrDefault()))
            .Select(x => (
                x.Http?.HttpMethods.Single() ?? "?", x.Http?.Template ?? string.Empty, x.Method))
            .ToList();

    [Fact]
    public void D482_controller_co_dung_8_action_trong_allowlist_va_khong_co_normalize()
    {
        var route = RouteCuaController();

        Assert.Equal(
            Allowlist.Order(StringComparer.Ordinal),
            route.Select(r => $"{r.Verb} {r.Template}").Order(StringComparer.Ordinal));
        Assert.DoesNotContain(route, r => r.Method.Name == nameof(IAddressNormalizationAppService.NormalizeAsync));
        Assert.Equal(
            RouteGoc, typeof(AddressNormalizationController).GetCustomAttribute<RouteAttribute>()!.Template);
        Assert.Single(typeof(AddressNormalizationController).GetCustomAttributes<RouteAttribute>());
    }

    [Fact]
    public void D482_BR013_quyen_tung_action_bang_dung_quyen_method_app_service_cung_ten()
    {
        Assert.All(RouteCuaController(), r =>
        {
            var cuaService = typeof(AddressNormalizationAppService).GetMethod(r.Method.Name);
            Assert.NotNull(cuaService);

            var mong = Assert.Single(cuaService.GetCustomAttributes<AuthorizeAttribute>()).Policy;
            var thuc = Assert.Single(r.Method.GetCustomAttributes<AuthorizeAttribute>()).Policy;

            Assert.False(string.IsNullOrWhiteSpace(mong));
            Assert.Equal(mong, thuc);
        });
    }

    [Fact]
    public void D482_BR013_class_Authorize_khong_policy_va_khong_AllowAnonymous()
    {
        var lop = typeof(AddressNormalizationController);

        // Class chỉ đòi đăng nhập: CSKH chỉ có `Normalization.Review` (`D-471`).
        Assert.Null(Assert.Single(lop.GetCustomAttributes<AuthorizeAttribute>()).Policy);
        Assert.Empty(lop.GetCustomAttributes<AllowAnonymousAttribute>());
        Assert.All(RouteCuaController(), r => Assert.Empty(r.Method.GetCustomAttributes<AllowAnonymousAttribute>()));

        // Chỉ đi qua app service — không repository/DbContext.
        var thamSo = Assert.Single(lop.GetConstructors()).GetParameters();
        Assert.Equal([typeof(IAddressNormalizationAppService)], thamSo.Select(x => x.ParameterType));
    }

    [Fact]
    public void D482_openapi_v1_khop_controller_hai_chieu_khong_normalize_khong_header_idempotency()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(
            GocRepo(), "packages", "api-client", "openapi.v1.json")));
        var path = doc.RootElement.GetProperty("paths").EnumerateObject().ToList();

        Assert.DoesNotContain(path, p => p.Name.Contains("normalize", StringComparison.OrdinalIgnoreCase));

        var cuaDiaChi = path
            .Where(p => p.Name.StartsWith("/" + RouteGoc, StringComparison.Ordinal))
            .SelectMany(p => p.Value.EnumerateObject().Select(op => (
                Cap: $"{op.Name.ToUpperInvariant()} {p.Name[(RouteGoc.Length + 2)..]}",
                Op: op.Value)))
            .ToList();

        Assert.Equal(
            Allowlist.Order(StringComparer.Ordinal), cuaDiaChi.Select(x => x.Cap).Order(StringComparer.Ordinal));
        Assert.All(cuaDiaChi, x => Assert.DoesNotContain("Idempotency-Key", x.Op.GetRawText()));
    }

    [Fact]
    public void TC22_BR013_app_service_cua_Address_co_Authorize_cap_class_va_quyen_da_dinh_nghia()
    {
        var boiCanh = new PermissionDefinitionContext(new ServiceCollection().BuildServiceProvider());
        new eCommercePermissionDefinitionProvider().Define(boiCanh);
        var daDinhNghia = boiCanh.Groups.Values
            .SelectMany(g => g.GetPermissionsWithChildren())
            .Select(p => p.Name)
            .ToHashSet(StringComparer.Ordinal);

        var dichVu = typeof(AddressNormalizationAppService).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && t.Name.EndsWith("AppService", StringComparison.Ordinal))
            .ToList();

        Assert.Contains(typeof(AddressNormalizationAppService), dichVu);
        Assert.All(dichVu, t =>
        {
            Assert.NotEmpty(t.GetCustomAttributes<AuthorizeAttribute>(inherit: true));

            var quyen = t.GetCustomAttributes<AuthorizeAttribute>(inherit: true)
                .Concat(t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .SelectMany(m => m.GetCustomAttributes<AuthorizeAttribute>(inherit: true)))
                .Select(a => a.Policy)
                .Where(p => !string.IsNullOrWhiteSpace(p));

            Assert.All(quyen, p => Assert.Contains(p!, daDinhNghia));
        });
    }

    private static string GocRepo()
    {
        var thuMuc = new DirectoryInfo(AppContext.BaseDirectory);

        while (thuMuc is not null)
        {
            if (File.Exists(Path.Combine(thuMuc.FullName, "eCommerce.slnx")))
            {
                return thuMuc.FullName;
            }

            thuMuc = thuMuc.Parent;
        }

        throw new DirectoryNotFoundException("Không tìm thấy `eCommerce.slnx` — phép kiểm vô nghĩa.");
    }
}
