using System.Reflection;
using eCommerce.ShippingHub.Webhooks;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.DependencyInjection;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// 🚨 **KIẾN TRÚC B1 — "làm tầng xử lý nhưng KHÔNG nối endpoint công khai" (P10)** — `SHP-002-arch` §2.3 (lát `W21-2c1`, phiên `N250`, vai `qa`).
/// Khoá bằng REFLECTION: (1) trong MỌI assembly `eCommerce*` đã nạp, **0** kiểu/method có `[AllowAnonymous]` ngoài allowlist (allowlist của các assembly này RỖNG —
/// các cửa công khai thật nằm ở `eCommerce.Web`/`HttpApi.Host`, đã có `AllowlistCongKhaiTests` quét nguồn); (2) `ShipmentWebhookReceiver`/`ShipmentEventProcessor` (cái sau chưa có ⇒
/// kiểm cái có, và tự kiểm nó ngay khi xuất hiện) KHÔNG cài `IApplicationService`/`IRemoteService`, KHÔNG `[RemoteService]`, KHÔNG `[AllowAnonymous]` ⇒ ConventionalControllers
/// không sinh route; (3) `ShippingHub.Application.Contracts` không có kiểu webhook nào ⇒ `HttpApi` không có gì để dựng controller ẩn danh; (4) DI: transient, bên trong `Application`.
/// </summary>
public class ShippingHubWebhookKienTrucTests
{
    /// <summary>
    /// Nền `[AllowAnonymous]` ĐÃ CÓ trong các assembly `eCommerce*` đang nạp (test project tham chiếu `eCommerce.Web` và `eCommerce.HttpApi`) tại thời điểm lát `W21-2c1`.
    /// 6 kiểu `Web` = đúng allowlist của `AllowlistCongKhaiTests` (quét nguồn); `SystemController.Ping` (`GET /api/v1/system/ping`, phase 0) KHÔNG nằm trong phép quét nguồn đó
    /// (chỉ quét `Web/Controllers` + `HttpApi.Host`) ⇒ ghi ở đây để reflection thấy đủ. 🚫 KHÔNG có kiểu `ShippingHub` nào — thêm `[AllowAnonymous]` (kể cả webhook) ⇒ phải sửa danh sách này có ý thức (P10).
    /// </summary>
    private static readonly string[] NenAllowAnonymousDaCo =
    [
        "eCommerce.HttpApi.Controllers.SystemController.Ping",
        "eCommerce.Web.Controllers.CatMediaController",
        "eCommerce.Web.Controllers.HealthStatusController",
        "eCommerce.Web.Controllers.LoiController",
        "eCommerce.Web.Controllers.RobotsController",
        "eCommerce.Web.Controllers.SanPhamController",
        "eCommerce.Web.Controllers.SitemapController",
    ];

    private static IReadOnlyList<Assembly> NapAssemblyECommerce()
    {
        var thay = new Dictionary<string, Assembly>(StringComparer.Ordinal);
        var hangDoi = new Queue<Assembly>();
        hangDoi.Enqueue(typeof(ShippingHubWebhookKienTrucTests).Assembly);
        while (hangDoi.Count > 0)
        {
            var a = hangDoi.Dequeue();
            foreach (var r in a.GetReferencedAssemblies())
            {
                if (r.Name is null || !r.Name.StartsWith("eCommerce", StringComparison.Ordinal) || thay.ContainsKey(r.Name))
                    continue;
                Assembly? loaded = null;
                try
                {
                    loaded = Assembly.Load(r);
                }
                catch (FileNotFoundException)
                {
                    // assembly tham chiếu nhưng không được dùng thật lúc chạy ⇒ không có kiểu để quét
                }

                if (loaded is null)
                    continue;
                thay[r.Name] = loaded;
                hangDoi.Enqueue(loaded);
            }
        }

        return thay.Values.OrderBy(a => a.GetName().Name, StringComparer.Ordinal).ToList();
    }

    private static IEnumerable<Type> KieuCuaAssembly(Assembly a)
    {
        try
        {
            return a.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(t => t is not null)!;
        }
    }

    private static bool CoAllowAnonymous(MemberInfo m)
        => m.GetCustomAttributes(inherit: false).Any(x => x.GetType().Name == "AllowAnonymousAttribute");

    private static readonly Type Receiver = typeof(ShipmentWebhookReceiver);

    /// <summary>§2.3: quét ĐỦ assembly (điểm đo có tồn tại: ≥ 15 assembly `eCommerce*`, gồm ShippingHub.Application + HttpApi) và 0 `[AllowAnonymous]` mới.</summary>
    [Fact]
    public void BR012_2_3_trong_moi_assembly_eCommerce_dang_nap_0_AllowAnonymous_ngoai_allowlist()
    {
        var assemblies = NapAssemblyECommerce();
        var ten = assemblies.Select(a => a.GetName().Name!).ToList();

        // Điểm đo CÓ tồn tại — nếu quét rỗng thì "0 vi phạm" vô nghĩa.
        Assert.True(assemblies.Count >= 15, $"chỉ quét được {assemblies.Count} assembly: {string.Join(", ", ten)}");
        Assert.Contains("eCommerce.ShippingHub.Application", ten);
        Assert.Contains("eCommerce.ShippingHub.Domain", ten);
        Assert.Contains("eCommerce.HttpApi", ten);

        var viPham = new List<string>();
        foreach (var a in assemblies)
        {
            foreach (var t in KieuCuaAssembly(a))
            {
                if (CoAllowAnonymous(t))
                    viPham.Add(t.FullName!);
                foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    if (CoAllowAnonymous(m))
                        viPham.Add(t.FullName + "." + m.Name);
                }
            }
        }

        var chuaDuyet = viPham.Except(NenAllowAnonymousDaCo).OrderBy(x => x, StringComparer.Ordinal).ToList();
        Assert.True(chuaDuyet.Count == 0, "`[AllowAnonymous]` mới CHƯA trong allowlist (mở cửa ra Internet — P10):\n" + string.Join("\n", chuaDuyet));
        Assert.True(viPham.Count(v => v.Contains("ShippingHub", StringComparison.Ordinal)) == 0, "ShippingHub KHÔNG được có `[AllowAnonymous]` ở WP-21 (P10 chưa được duyệt).");
        var duyetThua = NenAllowAnonymousDaCo.Except(viPham).ToList();
        Assert.True(duyetThua.Count == 0, "Allowlist có dòng KHÔNG còn `[AllowAnonymous]` tương ứng (khai dư): " + string.Join(", ", duyetThua));
    }

    /// <summary>§2.3 (đối chứng của bộ dò): bộ dò THẤY `[AllowAnonymous]` khi nó có mặt — nếu không, ca trên luôn xanh vô nghĩa.</summary>
    [Fact]
    public void BR012_2_3_bo_do_AllowAnonymous_thay_duoc_thuoc_tinh_that()
    {
        var attrType = Type.GetType("Microsoft.AspNetCore.Authorization.AllowAnonymousAttribute, Microsoft.AspNetCore.Authorization");
        Assert.NotNull(attrType);   // gói có mặt trong test host (qua ABP) — dò theo TÊN kiểu hoạt động
        Assert.True(CoAllowAnonymous(typeof(MauAnDanh)));
        Assert.False(CoAllowAnonymous(typeof(ShipmentWebhookReceiver)));
    }

    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    private sealed class MauAnDanh
    {
    }

    /// <summary>§2.3 + P10: MỌI kiểu ở namespace `eCommerce.ShippingHub.Webhooks` (Application + Domain) KHÔNG cài `IApplicationService`/`IRemoteService`, không `[RemoteService]`, không `[AllowAnonymous]`.</summary>
    [Fact]
    public void BR012_2_3_moi_kieu_o_namespace_Webhooks_khong_sinh_route__khong_IApplicationService_RemoteService_AllowAnonymous()
    {
        var kieu = new[] { typeof(ShipmentWebhookReceiver).Assembly, typeof(ShipmentWebhookVerifierBase).Assembly }
            .SelectMany(KieuCuaAssembly)
            .Where(t => t.Namespace == "eCommerce.ShippingHub.Webhooks")
            .ToList();

        Assert.Contains(typeof(ShipmentWebhookReceiver), kieu);
        Assert.Contains(typeof(ShipmentWebhookVerifierBase), kieu);
        Assert.Contains(typeof(WebhookTenantResolver), kieu);
        Assert.True(kieu.Count >= 12, "namespace Webhooks phải có ≥ 12 kiểu (đo có tồn tại), thực tế " + kieu.Count);

        foreach (var t in kieu)
        {
            Assert.False(typeof(IApplicationService).IsAssignableFrom(t), $"{t.FullName} cài IApplicationService ⇒ ConventionalControllers sinh route (P10).");
            Assert.False(typeof(IRemoteService).IsAssignableFrom(t), $"{t.FullName} cài IRemoteService.");
            Assert.Null(t.GetCustomAttribute<RemoteServiceAttribute>(inherit: true));
            Assert.False(CoAllowAnonymous(t), $"{t.FullName} có [AllowAnonymous].");
        }
    }

    /// <summary>§2.3: receiver (và processor khi có) — public class, transient DI, KHÔNG IApplicationService/[RemoteService]/[AllowAnonymous]/[Authorize]/[ApiController]/[Route].</summary>
    [Fact]
    public void BR012_2_3_ShipmentWebhookReceiver_public_transient_khong_route()
    {
        var processor = Receiver.Assembly.GetType("eCommerce.ShippingHub.Webhooks.ShipmentEventProcessor")
                        ?? Receiver.Assembly.GetType("eCommerce.ShippingHub.Shipments.ShipmentEventProcessor");   // W21-2c2: chưa có ⇒ kiểm cái có

        var can = new List<Type> { Receiver };
        if (processor is not null)
            can.Add(processor);

        foreach (var t in can)
        {
            Assert.True(t.IsPublic && t.IsClass && !t.IsAbstract, $"{t.Name} phải là class public (để test/job gọi thẳng).");
            Assert.True(typeof(ITransientDependency).IsAssignableFrom(t), $"{t.Name} phải ITransientDependency (khai báo vòng đời).");
            Assert.False(typeof(IApplicationService).IsAssignableFrom(t));
            Assert.False(typeof(IRemoteService).IsAssignableFrom(t));
            Assert.Null(t.GetCustomAttribute<RemoteServiceAttribute>(inherit: true));
            Assert.False(t.GetCustomAttributes(inherit: true).Any(a => a.GetType().Name is "AuthorizeAttribute" or "ApiControllerAttribute" or "RouteAttribute" or "AllowAnonymousAttribute"),
                $"{t.Name} gắn attribute web ⇒ có thể thành endpoint.");
            Assert.All(t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly),
                m => Assert.False(m.GetCustomAttributes(inherit: true).Any(a => a.GetType().Name.StartsWith("Http", StringComparison.Ordinal) && a.GetType().Name.EndsWith("Attribute", StringComparison.Ordinal)),
                    $"{t.Name}.{m.Name} gắn [Http*]."));
        }
    }

    /// <summary>§2.3: `ShippingHub.Application.Contracts` có **0** kiểu webhook ⇒ `HttpApi` không thấy kiểu nào để dựng controller ẩn danh (P10); và `HttpApi` không tham chiếu kiểu receiver/verifier.</summary>
    [Fact]
    public void BR012_2_3_Contracts_khong_co_kieu_webhook__HttpApi_khong_dung_receiver()
    {
        var contracts = typeof(eCommerce.ShippingHub.Contracts.ShippingHubApplicationContractsModule).Assembly;
        var kieuWebhook = KieuCuaAssembly(contracts)
            .Where(t => (t.Name.Contains("Webhook", StringComparison.OrdinalIgnoreCase) || t.Namespace?.Contains("Webhook", StringComparison.OrdinalIgnoreCase) == true)
                        && !t.Name.StartsWith("<", StringComparison.Ordinal))
            .Select(t => t.FullName)
            .ToList();
        Assert.Empty(kieuWebhook);

        // HttpApi (controller thật nằm ở đây): không có field/tham số/kiểu trả về nào thuộc namespace Webhooks của ShippingHub.
        var httpApi = typeof(eCommerce.eCommerceHttpApiModule).Assembly;
        var dung = new List<string>();
        foreach (var t in KieuCuaAssembly(httpApi))
        {
            var kieuLienQuan = t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Select(f => f.FieldType)
                .Concat(t.GetConstructors().SelectMany(c => c.GetParameters().Select(p => p.ParameterType)))
                .Concat(t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
                    .SelectMany(m => m.GetParameters().Select(p => p.ParameterType).Append(m.ReturnType)));
            if (kieuLienQuan.Any(k => k.Namespace == "eCommerce.ShippingHub.Webhooks"))
                dung.Add(t.FullName!);
        }

        Assert.True(dung.Count == 0, "HttpApi đã dựng đường vào webhook (P10 chưa được duyệt):\n" + string.Join("\n", dung));
    }
}
