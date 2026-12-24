using System.Diagnostics;
using eCommerce.Application.Contracts.Sales;
using eCommerce.Orders;
using eCommerce.Web.Controllers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Volo.Abp.AspNetCore.Mvc.UI.Layout;

namespace eCommerce.Tests.Sales;

/// <summary>`SAL-006` TC-48 phần màn MVC (`D-653` (3)) — N2.</summary>
public class DonHangControllerTraHangTests
{
    [Fact]
    public async Task TraHang_bi_chan__ve_trang_chi_tiet_kem_ma_va_ly_do__rollback()
    {
        var uow = new UowDem();
        var c = WebTraHangRollbackTests.GanTempData(
            new DonHangController(MvcGia.Nem<IDonHangAppService>(), null!, null!, uow));

        var kq = Assert.IsType<RedirectToActionResult>(await c.TraHang(Guid.NewGuid(), Guid.NewGuid()));

        Assert.Equal(nameof(DonHangController.ChiTiet), kq.ActionName);
        Assert.Equal(1, uow.SoLanRollback);
        var loi = (string)c.TempData["LoiDonHang"]!;
        Assert.Contains(MvcGia.Ma, loi, StringComparison.Ordinal);
        Assert.Contains("lý do nghiệp vụ", loi, StringComparison.Ordinal);
    }

    /// <summary>
    /// (iv) Render **HTML thật** từ view đã biên dịch trong `eCommerce.Web`: đơn đã giao không có form trả hàng cũ, còn liên
    /// kết phiếu trả; đơn chưa giao vẫn có form (nếu không, ca này xanh cả khi form bị bỏ hẳn).
    /// </summary>
    [Theory]
    [InlineData(FulfillmentStatus.Delivered, false)]
    [InlineData(FulfillmentStatus.Confirmed, true)]
    [InlineData(FulfillmentStatus.OutForDelivery, true)]
    public async Task TC48_iv_man_chi_tiet_don__da_giao_thi_khong_co_nut_tra_hang(FulfillmentStatus trangThai, bool coNut)
    {
        var don = new DonHangDto
        {
            Id = Guid.NewGuid(), Number = "WEB-TC48", Status = "Confirmed", FulfillmentStatus = trangThai
        };

        var html = await RenderViewAsync("/Views/DonHang/ChiTiet.cshtml", don,
            ("Loi", "Không trả hàng được: [eCommerce:Order:0010]"), ("CoQuyenLichSu", false));

        Assert.Contains("WEB-TC48", html, StringComparison.Ordinal);
        Assert.Equal(coNut, html.Contains("id=\"nut-tra-hang\"", StringComparison.Ordinal));
        Assert.Equal(coNut, html.Contains($"action=\"/DonHang/TraHang/{don.Id}\"", StringComparison.Ordinal));
        Assert.Contains("id=\"lien-ket-phieu-tra\" href=\"/TraHang\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"loi-don-hang\"", html, StringComparison.Ordinal);
    }

    /// <summary>Render view đã biên dịch của `eCommerce.Web` ra chuỗi HTML, không host và không layout của theme.</summary>
    internal static async Task<string> RenderViewAsync<TModel>(
        string duongDan, TModel model, params (string Khoa, object GiaTri)[] viewData)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        var nghe = new DiagnosticListener("tc48");
        services.AddSingleton(nghe);
        services.AddSingleton<DiagnosticSource>(nghe);
        services.AddSingleton<IWebHostEnvironment>(new MoiTruongGia());
        services.AddControllersWithViews().AddApplicationPart(typeof(DonHangController).Assembly);
        services.AddSingleton<IUrlHelperFactory>(new UrlGia());
        services.AddScoped<IPageLayout, PageLayout>();
        // `_ViewImports` bật tag helper Bootstrap của ABP (bám cả thẻ `table` thường) — dịch vụ của chúng do module ABP đăng ký.
        var bootstrap = typeof(Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Table.AbpTableStyleTagHelper).Assembly;
        foreach (var kieu in bootstrap.GetTypes().Where(t => !t.IsAbstract && t.Name.EndsWith("TagHelperService", StringComparison.Ordinal)))
        {
            services.AddTransient(kieu);
        }

        await using var sp = services.BuildServiceProvider();
        using var scope = sp.CreateScope();
        var http = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        var action = new ActionContext(http, new RouteData(), new ActionDescriptor());

        var view = scope.ServiceProvider.GetRequiredService<IRazorViewEngine>()
            .GetView(executingFilePath: null, viewPath: duongDan, isMainPage: false);
        Assert.True(view.Success, "Không tìm thấy view đã biên dịch.");

        var duLieu = new ViewDataDictionary<TModel>(new EmptyModelMetadataProvider(), new ModelStateDictionary())
        {
            Model = model
        };
        foreach (var (khoa, giaTri) in viewData)
        {
            duLieu[khoa] = giaTri;
        }
        var tam = scope.ServiceProvider.GetRequiredService<ITempDataDictionaryFactory>().GetTempData(http);
        await using var ra = new StringWriter();

        await view.View!.RenderAsync(new ViewContext(action, view.View, duLieu, tam, ra, new HtmlHelperOptions()));

        return ra.ToString();
    }

    /// <summary>Không có bảng route: mọi `Url.Action` trả `/{controller}`.</summary>
    private sealed class UrlGia : IUrlHelperFactory
    {
        public IUrlHelper GetUrlHelper(ActionContext context) => new Url(context);

        private sealed class Url(ActionContext context) : IUrlHelper
        {
            public ActionContext ActionContext => context;

            public string? Action(UrlActionContext actionContext) => "/" + actionContext.Controller;

            public string? Content(string? contentPath) => contentPath;

            public bool IsLocalUrl(string? url) => true;

            public string? Link(string? routeName, object? values) => throw new NotSupportedException();

            public string? RouteUrl(UrlRouteContext routeContext) => throw new NotSupportedException();
        }
    }

    private sealed class MoiTruongGia : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = typeof(DonHangController).Assembly.GetName().Name!;
        public string EnvironmentName { get; set; } = "Production";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }
}
