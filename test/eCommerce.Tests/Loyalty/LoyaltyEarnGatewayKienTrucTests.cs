using System.Reflection;
using System.Xml.Linq;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace eCommerce.Loyalty.Tests;

/// <summary>
/// `LOY-001` lát `2b-2` — **bất biến kiến trúc** của cổng A1 (`LOY-001-arch` §2, §3.1 "Không phải app service"), khoá bằng reflection + đọc
/// `csproj`: cổng KHÔNG sinh route HTTP; Contracts không kéo Domain; `Loyalty.Application` chỉ phụ thuộc `Customers.Application.Contracts`.
/// </summary>
public class LoyaltyEarnGatewayKienTrucTests
{
    private static readonly Assembly Contracts = typeof(ILoyaltyEarnGateway).Assembly;
    private static readonly Assembly Application = typeof(LoyaltyEarnGateway).Assembly;

    private static string GocRepo()
    {
        var thuMuc = new DirectoryInfo(AppContext.BaseDirectory);
        while (thuMuc is not null && !File.Exists(Path.Combine(thuMuc.FullName, "eCommerce.slnx")))
        {
            thuMuc = thuMuc.Parent;
        }

        Assert.NotNull(thuMuc);
        return thuMuc!.FullName;
    }

    private static string[] ProjectReferences(string csprojTuongDoi)
    {
        var tep = Path.Combine(GocRepo(), csprojTuongDoi.Replace('/', Path.DirectorySeparatorChar));
        Assert.True(File.Exists(tep), $"Thiếu {csprojTuongDoi}");
        return XDocument.Load(tep).Descendants("ProjectReference")
            .Select(x => (string)x.Attribute("Include")!)
            .Select(x => Path.GetFileNameWithoutExtension(x.Replace('\\', '/')))
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToArray();
    }

    [Fact]
    public void BR018_cong_KHONG_phai_IRemoteService_va_khong_phai_ApplicationService()
    {
        Assert.False(typeof(IRemoteService).IsAssignableFrom(typeof(LoyaltyEarnGateway)));
        Assert.False(typeof(IApplicationService).IsAssignableFrom(typeof(LoyaltyEarnGateway)));
        Assert.False(typeof(ApplicationService).IsAssignableFrom(typeof(LoyaltyEarnGateway)));
        Assert.False(typeof(IRemoteService).IsAssignableFrom(typeof(ILoyaltyEarnGateway)));
        Assert.False(typeof(IApplicationService).IsAssignableFrom(typeof(ILoyaltyEarnGateway)));
        Assert.True(typeof(ILoyaltyEarnGateway).IsAssignableFrom(typeof(LoyaltyEarnGateway)));
    }

    [Theory]
    [InlineData(typeof(LoyaltyEarnGateway))]
    [InlineData(typeof(ILoyaltyEarnGateway))]
    public void BR018_lop_va_interface_deu_co_RemoteService_IsEnabled_false_luoi_thu_hai(Type kieu)
    {
        var attr = kieu.GetCustomAttribute<RemoteServiceAttribute>(inherit: false);

        Assert.NotNull(attr);
        Assert.False(attr!.IsEnabled);
    }

    [Fact]
    public void BR018_cong_khong_gan_Authorize_quyen_da_kiem_o_app_service_goi_no()
    {
        Assert.Null(typeof(LoyaltyEarnGateway).GetCustomAttribute<AuthorizeAttribute>(inherit: true));
        Assert.Null(typeof(ILoyaltyEarnGateway).GetCustomAttribute<AuthorizeAttribute>(inherit: true));
    }

    [Fact]
    public void BR018_moi_kieu_cu_the_hien_thuc_IRemoteService_trong_Loyalty_Application_phai_co_Authorize_hoac_RemoteService_tat()
    {
        var phamQuy = Application.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IRemoteService).IsAssignableFrom(t))
            .Where(t => t.GetCustomAttribute<AuthorizeAttribute>(inherit: true) is null
                        && t.GetCustomAttribute<RemoteServiceAttribute>(inherit: true) is not { IsEnabled: false })
            .Select(t => t.FullName)
            .ToArray();

        Assert.Empty(phamQuy);
    }

    [Fact]
    public void BR018_ILoyaltyEarnGateway_chi_co_5_phuong_thuc_A1_A2_A3_B1_B2()
    {
        // 🔁 THAY ĐỔI CÓ CHỦ ĐÍCH ở lát 2b-3 (`N224`): lát 2b-2 khoá "chỉ A1"; nay `be` thêm A2 (`HuyDiemHoaDonBanLeAsync`) + A3
        // (`GhiNhanDaoDiemTraHangBanLeAsync`) vì Pos là bên gọi thật (CR POS `W31-2b`).
        // 🔁 Lần hai, `W30-2d` (`N301`): thêm B1/B2 vì `Sales` là bên gọi thật (`D-490` (1)(a)).
        var ten = typeof(ILoyaltyEarnGateway).GetMethods().Select(m => m.Name).OrderBy(x => x, StringComparer.Ordinal).ToArray();

        Assert.Equal(
            ["GhiNhanDaoDiemTraHangAsync", "GhiNhanDaoDiemTraHangBanLeAsync", "GhiNhanDiemDonHangAsync", "GhiNhanDiemHoaDonBanLeAsync", "HuyDiemHoaDonBanLeAsync"],
            ten);
    }

    [Fact]
    public void BR018_Contracts_KHONG_tham_chieu_Domain_nao_ca()
    {
        var thamChieu = Contracts.GetReferencedAssemblies().Select(a => a.Name!).ToArray();
        Assert.DoesNotContain(thamChieu, n => n.EndsWith(".Domain", StringComparison.Ordinal) || n.Contains(".Domain.", StringComparison.Ordinal));

        // …và csproj chỉ có Kernel (không `ProjectReference` Domain nào).
        var csproj = ProjectReferences("modules/Loyalty/eCommerce.Loyalty.Application.Contracts/eCommerce.Loyalty.Application.Contracts.csproj");
        Assert.Equal(["eCommerce.Kernel"], csproj);
    }

    [Fact]
    public void BR018_Contracts_dto_ket_qua_khong_lo_kieu_Domain_ra_ngoai()
    {
        foreach (var kieu in new[]
                 {
                     typeof(GhiNhanDiemBanLeInput), typeof(KetQuaDiemBanLe), typeof(HuyDiemBanLeInput), typeof(KetQuaHuyDiemBanLe), typeof(KetQuaDaoDiem),
                     typeof(KetQuaDiemDonHang)
                 })
        {
            foreach (var p in kieu.GetProperties())
            {
                Assert.False(p.PropertyType.Assembly.GetName().Name!.Contains("Domain", StringComparison.Ordinal),
                    $"{kieu.Name}.{p.Name} lộ kiểu Domain {p.PropertyType.FullName}");
            }
        }
    }

    [Fact]
    public void BR018_Loyalty_Application_chi_phu_thuoc_Customers_Application_Contracts_khong_Customers_Domain_Application_Pos_Sales_Messaging()
    {
        var csproj = ProjectReferences("modules/Loyalty/eCommerce.Loyalty.Application/eCommerce.Loyalty.Application.csproj");

        Assert.Equal(
            [
                "eCommerce.Customers.Application.Contracts",
                "eCommerce.Domain.Shared",
                "eCommerce.Kernel",
                "eCommerce.Loyalty.Application.Contracts",
                "eCommerce.Loyalty.Domain",
                "eCommerce.Messaging.Domain", // ngoại lệ B2 có chủ D-490 (2)(i): CHỈ namespace `eCommerce.Messaging.Idempotency` (kiểm ở dưới)
                "eCommerce.Sales.Application.Contracts", // ngoại lệ B2 có chủ D-490 (2)(ii) (lượt ③a): CHỈ kiểu `IOrderExistenceProbe` (kiểm ở dưới)
            ],
            csproj);
        Assert.DoesNotContain(csproj, n => n is "eCommerce.Customers.Domain" or "eCommerce.Customers.Application");
        // Ngoại lệ ĐÍCH DANH (không phải nới để xanh — D-490 (2)(ii)): `Sales.Application.Contracts` là DUY NHẤT assembly Sales được tham chiếu;
        // Sales.Application / Sales.Domain / mọi csproj Sales khác vẫn CẤM trực tiếp.
        const string NgoaiLeSales = "eCommerce.Sales.Application.Contracts";
        Assert.DoesNotContain(csproj, n => n.Contains(".Pos.", StringComparison.Ordinal)
                                           || (n.Contains(".Sales.", StringComparison.Ordinal) && n != NgoaiLeSales)
                                           || (n.Contains(".Messaging.", StringComparison.Ordinal) && n != "eCommerce.Messaging.Domain"));
        Assert.DoesNotContain(csproj, n => n is "eCommerce.Sales.Application" or "eCommerce.Sales.Domain");

        // Biên dịch ra metadata: không assembly nào của các module bị cấm.
        var daBienDich = Application.GetReferencedAssemblies().Select(a => a.Name!).ToArray();
        string[] cam = ["eCommerce.Customers.Domain", "eCommerce.Customers.Application"];
        Assert.DoesNotContain(daBienDich, n => cam.Contains(n)
                                               || n.StartsWith("eCommerce.Pos.", StringComparison.Ordinal)
                                               || (n.StartsWith("eCommerce.Sales.", StringComparison.Ordinal) && n != NgoaiLeSales)
                                               || (n.StartsWith("eCommerce.Messaging.", StringComparison.Ordinal) && n != "eCommerce.Messaging.Domain"));
        Assert.Contains("eCommerce.Messaging.Domain", daBienDich); // ngoại lệ có chủ D-490 (2) có thật
        Assert.Contains(NgoaiLeSales, daBienDich); // ngoại lệ Sales (D-490 (2)(ii)) có thật — chống ngoại lệ "ma"
        Assert.DoesNotContain(daBienDich, n => n is "eCommerce.Sales.Application" or "eCommerce.Sales.Domain");

        // Ngoại lệ HẸP: mọi kiểu của Messaging.Domain mà Loyalty.Application dùng (trường/thuộc tính/tham số/trả về) phải ở namespace `eCommerce.Messaging.Idempotency`.
        const System.Reflection.BindingFlags tatCa = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic
            | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly;
        var kieuMessaging = new List<Type>();
        foreach (var kieu in Application.GetTypes())
        {
            kieuMessaging.AddRange(kieu.GetFields(tatCa).Select(f => f.FieldType));
            kieuMessaging.AddRange(kieu.GetProperties(tatCa).Select(p => p.PropertyType));
            kieuMessaging.AddRange(kieu.GetConstructors(tatCa).SelectMany(c => c.GetParameters()).Select(p => p.ParameterType));
            kieuMessaging.AddRange(kieu.GetMethods(tatCa).SelectMany(m => m.GetParameters().Select(p => p.ParameterType).Append(m.ReturnType)));
        }

        var dung = kieuMessaging.Where(t => t.Assembly.GetName().Name == "eCommerce.Messaging.Domain").Select(t => t.Namespace).Distinct().ToArray();
        Assert.NotEmpty(dung); // quét không rỗng (chống xanh vô nghĩa)
        Assert.All(dung, ns => Assert.Equal("eCommerce.Messaging.Idempotency", ns));

        // Ngoại lệ HẸP của Sales: mọi kiểu của Sales.Application.Contracts mà Loyalty.Application dùng phải là ĐÚNG `IOrderExistenceProbe` (không kiểu Sales nào khác).
        var kieuSales = kieuMessaging.Concat(Application.GetTypes().SelectMany(k => k.GetFields(tatCa).Select(f => f.FieldType)))
            .SelectMany(t => t.IsGenericType ? t.GetGenericArguments().Append(t) : [t])
            .Where(t => t.Assembly.GetName().Name == NgoaiLeSales)
            .Distinct()
            .ToArray();
        Assert.NotEmpty(kieuSales); // quét không rỗng
        Assert.All(kieuSales, t => Assert.Equal("eCommerce.Sales.IOrderExistenceProbe", t.FullName));
    }

    [Fact]
    public void BR018_cong_va_resolver_va_holder_la_ITransientDependency_de_DI_dang_ky_tu_dong()
    {
        foreach (var kieu in new[] { typeof(LoyaltyEarnGateway), typeof(LoyaltyAccountResolver), typeof(LoyaltyUowLockHolder) })
        {
            Assert.True(typeof(Volo.Abp.DependencyInjection.ITransientDependency).IsAssignableFrom(kieu), kieu.Name);
        }

        // `LoyaltyEarnGateway` được đăng ký theo interface của chính nó (quy ước ABP: `ILoyaltyEarnGateway` ⇐ `LoyaltyEarnGateway`).
        Assert.Contains(typeof(LoyaltyEarnGateway).GetInterfaces(), i => i == typeof(ILoyaltyEarnGateway));
    }

    [Fact]
    public void BR014_lop_Resolver_va_Holder_khong_lo_ra_la_app_service_khong_co_Authorize_can_thiet()
    {
        // Cả hai chỉ là lớp trợ giúp nội bộ: không IRemoteService ⇒ không bao giờ sinh route.
        Assert.False(typeof(IRemoteService).IsAssignableFrom(typeof(LoyaltyAccountResolver)));
        Assert.False(typeof(IRemoteService).IsAssignableFrom(typeof(LoyaltyUowLockHolder)));
    }
}
