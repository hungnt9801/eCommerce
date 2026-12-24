using System.Text.RegularExpressions;

namespace eCommerce.Tests.CrossCutting;

/// <summary>
/// 🚨 **KIẾN TRÚC MODULE `Sales`** (`P0 #1`, 24/10/2026 — lát cắt 1: Domain + Contracts + Application).
/// ⚠️ Module tham chiếu `Inventory.Domain`/`Pricing.Domain` (dịch vụ miền) — nợ có ý thức, ghi ở `audit-gd1`.
/// 🚧 Mapping EF **còn ở host** — lát cắt kế tiếp.
/// </summary>
public class SalesModuleKienTrucTests
{
    private static string GocRepo()
    {
        var thuMuc = new DirectoryInfo(AppContext.BaseDirectory);
        while (thuMuc is not null)
        {
            if (File.Exists(Path.Combine(thuMuc.FullName, "eCommerce.slnx"))) return thuMuc.FullName;
            thuMuc = thuMuc.Parent;
        }
        throw new DirectoryNotFoundException("KHÔNG TÌM THẤY `eCommerce.slnx` ⇒ phép kiểm VO NGHIA.");
    }

    [Theory]
    [InlineData("eCommerce.Sales.Domain")]
    [InlineData("eCommerce.Sales.Application.Contracts")]
    [InlineData("eCommerce.Sales.Application")]
    [InlineData("eCommerce.Sales.EntityFrameworkCore")]
    public void Module_Sales_PHAI_co_du_4_project(string ten)
    {
        var duongDan = Path.Combine(GocRepo(), "modules", "Sales", ten, $"{ten}.csproj");
        Assert.True(File.Exists(duongDan), $"KHÔNG TÌM THẤY project `{ten}`.");
    }

    [Fact]
    public void Module_Sales_KHONG_duoc_tham_chieu_src_Domain()
    {
        var thuMuc = Path.Combine(GocRepo(), "modules", "Sales");
        var viPham = Directory.GetFiles(thuMuc, "*.csproj", SearchOption.AllDirectories)
            .SelectMany(tep => Regex.Matches(File.ReadAllText(tep), "ProjectReference Include=\"([^\"]+)\"")
                .Select(m => new { Tep = Path.GetFileName(tep), DuongDan = m.Groups[1].Value }))
            .Where(x => x.DuongDan.Contains("src\\eCommerce.Domain\\", StringComparison.OrdinalIgnoreCase)
                        || x.DuongDan.Contains("src/eCommerce.Domain/", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.True(viPham.Count == 0, "module Sales tham chiếu host (CẤM):\n  "
            + string.Join("\n  ", viPham.Select(x => $"{x.Tep}: {x.DuongDan}")));
    }

    [Theory]
    [InlineData("Order.cs")]
    [InlineData("OrderStatusHistory.cs")]
    [InlineData("MarketplaceEventLog.cs")]
    public void Entity_da_chuyen_KHONG_con_trong_host(string ten)
    {
        var duongDan = Path.Combine(GocRepo(), "src", "eCommerce.Domain", "Entities", "Orders", ten);
        Assert.False(File.Exists(duongDan), $"`{ten}` vẫn ở host.");
    }

    [Fact]
    public void Host_DbContext_KHONG_con_mapping_Orders()
    {
        // 🔒 Lát cắt 2 (24/10/2026): mapping đơn hàng/sàn phải nằm trong MODULE.
        var duongDan = Path.Combine(GocRepo(), "src", "eCommerce.EntityFrameworkCore", "eCommerceDbContext.cs");
        var noiDung = File.ReadAllText(duongDan);

        Assert.DoesNotContain("builder.Entity<Orders.Order>", noiDung);
        Assert.DoesNotContain("builder.Entity<Orders.MarketplaceEventLog>", noiDung);
        Assert.Contains("ConfigureSales(builder)", noiDung);
    }

    [Fact]
    public void Module_Sales_KHONG_tham_chieu_Domain_module_khac()
    {
        // ✅ 26/10/2026 — đã gỡ nợ: dùng `IStockReservationGateway` + `IPriceCalculationAppService` (Contracts).
        var thuMuc = Path.Combine(GocRepo(), "modules", "Sales");
        var viPham = Directory.GetFiles(thuMuc, "*.csproj", SearchOption.AllDirectories)
            .SelectMany(tep => Regex.Matches(File.ReadAllText(tep), "ProjectReference Include=\"([^\"]+)\"")
                .Select(m => new { Tep = Path.GetFileName(tep), DuongDan = m.Groups[1].Value }))
            .Where(x => x.DuongDan.Contains("Inventory.Domain", StringComparison.OrdinalIgnoreCase)
                        || x.DuongDan.Contains("Pricing.Domain", StringComparison.OrdinalIgnoreCase)
                        || x.DuongDan.Contains("Customers.Domain", StringComparison.OrdinalIgnoreCase)
                        || x.DuongDan.Contains("ChannelHub.Domain", StringComparison.OrdinalIgnoreCase)
                        || x.DuongDan.Contains("PaymentHub.Domain", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.True(viPham.Count == 0, "module Sales còn tham chiếu Domain module khác:\n  "
            + string.Join("\n  ", viPham.Select(x => $"{x.Tep}: {x.DuongDan}")));
    }

    // ── `SHP-003` lát `W28-2f` (`D-626`, `SHP-003-arch.md` §2.1): ngoại lệ DUY NHẤT tới ShippingHub ──────────

    [Fact]
    public void Sales_chi_tham_chieu_ShippingHub_Application_Contracts()
    {
        var thuMuc = Path.Combine(GocRepo(), "modules", "Sales");
        var thamChieu = Directory.GetFiles(thuMuc, "*.csproj", SearchOption.AllDirectories)
            .SelectMany(tep => Regex.Matches(File.ReadAllText(tep), "ProjectReference Include=\"([^\"]+)\"")
                .Select(m => m.Groups[1].Value.Replace('\\', '/').Split('/')[^1]))
            .Where(x => x.Contains("ShippingHub", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.Equal(["eCommerce.ShippingHub.Application.Contracts.csproj"], thamChieu);
    }

    [Fact]
    public void Sales_chi_dung_namespace_eCommerce_ShippingHub_Events()
    {
        var thuMuc = Path.Combine(GocRepo(), "modules", "Sales");
        var sep = Path.DirectorySeparatorChar;
        var dung = Directory.GetFiles(thuMuc, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{sep}obj{sep}") && !f.Contains($"{sep}bin{sep}"))
            // Bỏ chú thích; bắt cả `using` lẫn tên viết đầy đủ/nửa đầy đủ trong mã.
            .SelectMany(f => Regex.Matches(Regex.Replace(File.ReadAllText(f), "//.*", string.Empty), @"\bShippingHub\b(\.\w+)?")
                .Select(m => new { Tep = Path.GetFileName(f), m.Value }))
            .ToList();

        Assert.Contains(dung, x => x.Value == "ShippingHub.Events");
        var viPham = dung.Where(x => x.Value != "ShippingHub.Events").ToList();
        Assert.True(viPham.Count == 0, "module Sales dùng kiểu ShippingHub ngoài `Events`:\n  "
            + string.Join("\n  ", viPham.Select(x => $"{x.Tep}: {x.Value}")));
    }

    // ── `SAL-006` lát `W30-2d` (`SAL-006-arch.md` §2 B2/B3; TC-38 (vii), `LOY-001` TC-51) ──────────

    /// <summary>Mã C# của module, bỏ chú thích: (tên tệp, nội dung).</summary>
    private static List<(string Tep, string Ma)> MaCuaModule(string module)
    {
        var sep = Path.DirectorySeparatorChar;
        var ds = Directory.GetFiles(Path.Combine(GocRepo(), "modules", module), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{sep}obj{sep}") && !f.Contains($"{sep}bin{sep}"))
            .Select(f => (Path.GetFileName(f), Regex.Replace(File.ReadAllText(f), "//.*", string.Empty)))
            .ToList();
        Assert.NotEmpty(ds);
        return ds;
    }

    private static List<string> ThamChieu(string module, string chua)
        => Directory.GetFiles(Path.Combine(GocRepo(), "modules", module), "*.csproj", SearchOption.AllDirectories)
            .SelectMany(tep => Regex.Matches(File.ReadAllText(tep), "ProjectReference Include=\"([^\"]+)\"")
                .Select(m => Path.GetFileName(tep) + " -> " + m.Groups[1].Value.Replace('\\', '/').Split('/')[^1]))
            .Where(x => x.Split(" -> ")[1].Contains(chua, StringComparison.Ordinal))
            .ToList();

    [Fact]
    public void Sales_khong_goi_ICustomerLedger()
        => Assert.DoesNotContain(MaCuaModule("Sales"), x => Regex.IsMatch(x.Ma, @"\bI?CustomerLedger\b"));

    /// <summary>`SAL-006-arch` §2 B2: Sales chỉ thấy sổ thanh toán qua `IPaymentRefundPort`, không chạm hai entity của `PaymentHub`.</summary>
    [Fact]
    public void Sales_khong_dung_PaymentTransaction_PaymentRefund()
    {
        Assert.DoesNotContain(MaCuaModule("Sales"), x => Regex.IsMatch(x.Ma, @"\b(PaymentTransaction|PaymentRefund)\b"));
        Assert.Contains(MaCuaModule("Sales"), x => Regex.IsMatch(x.Ma, @"\bIPaymentRefundPort\b"));       // phép quét có thấy mã thật
    }

    [Fact]
    public void Sales_chi_dung_Loyalty_qua_ILoyaltyEarnGateway()
    {
        Assert.Equal(["eCommerce.Sales.Application.csproj -> eCommerce.Loyalty.Application.Contracts.csproj"], ThamChieu("Sales", "Loyalty"));

        var kieu = typeof(eCommerce.Application.Sales.OrderFulfillmentTransition).Assembly.GetTypes()
            .SelectMany(KieuDung).Where(t => t.Assembly == typeof(eCommerce.Loyalty.ILoyaltyEarnGateway).Assembly).Distinct().ToList();

        Assert.Equal(["ILoyaltyEarnGateway", "KetQuaDaoDiem", "KetQuaDiemDonHang"], kieu.Select(x => x.Name).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Customers_chi_dung_hop_dong_Sales_qua_ISalesCustomerTurnoverReader()
    {
        Assert.Equal(["eCommerce.Customers.Application.csproj -> eCommerce.Sales.Application.Contracts.csproj"], ThamChieu("Customers", "Sales"));

        var kieu = typeof(eCommerce.Customers.CustomerAppService).Assembly.GetTypes()
            .SelectMany(KieuDung).Where(t => t.Assembly == typeof(eCommerce.Sales.ISalesCustomerTurnoverReader).Assembly).Distinct().ToList();

        Assert.Equal(["ISalesCustomerTurnoverReader"], kieu.Select(x => x.Name));
    }

    /// <summary>Kiểu xuất hiện ở trường, tham số và giá trị trả về (kể cả bên trong kiểu generic).</summary>
    private static IEnumerable<Type> KieuDung(Type t)
    {
        const System.Reflection.BindingFlags tatCa = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic
            | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly;
        var tho = t.GetFields(tatCa).Select(f => f.FieldType)
            .Concat(t.GetConstructors(tatCa).SelectMany(c => c.GetParameters()).Select(p => p.ParameterType))
            .Concat(t.GetMethods(tatCa).SelectMany(m => m.GetParameters().Select(p => p.ParameterType).Append(m.ReturnType)));
        return tho.SelectMany(x => x.IsGenericType ? x.GetGenericArguments().Append(x) : [x]);
    }

    /// <summary>TC-38 (vii): một cửa chuyển trục thực hiện, một chỗ gọi `B1`, một chỗ gọi `B2`.</summary>
    [Theory]
    [InlineData(".ChuyenThucHien(", "OrderFulfillmentTransition.cs")]
    [InlineData("GhiNhanDiemDonHangAsync(", "OrderFulfillmentTransition.cs")]
    [InlineData("GhiNhanDaoDiemTraHangAsync(", "OrderReturnAppService.cs")]
    [InlineData("RecordManualAsync(", "IPaymentRefundPort.cs,OrderReturnAppService.cs,PaymentRefundPort.cs")]
    [InlineData(".RegisterRefund(", "PaymentRefundRecorder.cs")]
    [InlineData("DanhDauDaGhiSoKhach(", "Order.cs,OrderFulfillmentTransition.cs")]
    public void Mot_cho_goi_duy_nhat(string goi, string tepChoPhep)
    {
        var sep = Path.DirectorySeparatorChar;
        // Quét cả `src` lẫn MỌI module, trừ `Loyalty` (nơi khai và hiện thực cổng): gọi vòng từ module khác cũng là phá một cửa.
        var tep = new[] { "src", "modules" }
            .SelectMany(goc => Directory.GetFiles(Path.Combine(GocRepo(), goc), "*.cs", SearchOption.AllDirectories))
            .Where(f => !f.Contains($"{sep}obj{sep}") && !f.Contains($"{sep}bin{sep}") && !f.Contains($"{sep}Loyalty{sep}"))
            .Where(f => Regex.Replace(File.ReadAllText(f), "//.*", string.Empty).Contains(goi, StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .Order(StringComparer.Ordinal);

        Assert.Equal(tepChoPhep.Split(','), tep);
    }

    /// <summary>B5: cổng/port mới không sinh route.</summary>
    [Theory]
    [InlineData(typeof(eCommerce.Sales.ISalesCustomerTurnoverReader))]
    [InlineData(typeof(eCommerce.Application.Sales.SalesCustomerTurnoverReader))]
    [InlineData(typeof(eCommerce.Application.Sales.OrderFulfillmentTransition))]
    [InlineData(typeof(eCommerce.PaymentHub.IPaymentRefundPort))]
    [InlineData(typeof(eCommerce.PaymentHub.PaymentRefundPort))]
    public void Cong_moi_khong_thanh_route(Type kieu)
    {
        Assert.False(typeof(Volo.Abp.IRemoteService).IsAssignableFrom(kieu));

        if (kieu != typeof(eCommerce.Application.Sales.OrderFulfillmentTransition))
        {
            Assert.True(Volo.Abp.RemoteServiceAttribute.IsExplicitlyDisabledFor(kieu));
        }
    }
}