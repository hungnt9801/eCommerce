using System.IO.Compression;
using System.Reflection;
using System.Xml.Linq;
using eCommerce.HttpApi.Controllers;
using eCommerce.Inventory.Reporting;
using eCommerce.Reporting;
using eCommerce.Reporting.Inventory;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-003` lát `10`, phần không cần CSDL: quyền của hai route xuất (TC-44, `D-766` ⑥ (i)) và của drift (TC-36, `D-184`),
/// tệp XLSX không có công thức, ô thiếu giá vốn là chữ (TC-39 (iv), `BR-REP-003-009`), ranh giới `ACC-001` (TC-35, `D-183`).
/// </summary>
public class Rep003Lat10Tests
{
    private const string Xem = eCommerceConsts.Permissions.Reports.Default;

    private static IEnumerable<string> Quyen(MemberInfo thanhVien)
        => thanhVien.GetCustomAttributes<AuthorizeAttribute>().Select(x => x.Policy!);

    // ═════════════════════════ quyền ═════════════════════════

    [Theory]
    [InlineData(typeof(InventoryTurnoverReportAppService), "ExportAsync", "ExportInventoryTurnoverAsync",
        "inventory-turnover/export", "eCommerce.Reports.InventoryTurnover")]
    [InlineData(typeof(eCommerce.Reporting.Channels.ChannelPerformanceReportAppService), "ExportAsync", "ExportChannelPerformanceAsync",
        "channel-performance/export", "eCommerce.Reports.ChannelPerformance")]
    public void TC44_D766_i_xuat_tep_dung_hai_quyen_o_ca_app_service_lan_controller(
        Type appService, string method, string action, string duong, string quyenXem)
    {
        string[] mongDoi = [quyenXem, "eCommerce.Reports.Export"];
        var ham = typeof(ReportsController).GetMethod(action)!;

        Assert.Equal(mongDoi.Order(StringComparer.Ordinal), Quyen(appService.GetMethod(method)!).Order(StringComparer.Ordinal));
        Assert.Equal(mongDoi.Order(StringComparer.Ordinal), Quyen(ham).Order(StringComparer.Ordinal));
        Assert.Equal(Xem, Assert.Single(Quyen(appService)));
        Assert.Equal(Xem, Assert.Single(Quyen(typeof(ReportsController))));
        Assert.Equal(duong, ham.GetCustomAttribute<HttpPostAttribute>()!.Template);
    }

    [Fact]
    public void TC36_D184_drift_doi_DriftInspect_o_ca_app_service_lan_controller__route_GET()
    {
        foreach (var kieu in new[] { typeof(ReportAdminAppService), typeof(ReportsController) })
        {
            Assert.Equal(Xem, Assert.Single(Quyen(kieu)));
            Assert.Equal("eCommerce.Reports.DriftInspect", Assert.Single(Quyen(kieu.GetMethod("GetDriftAsync")!)));
        }

        Assert.Equal("drift", typeof(ReportsController).GetMethod("GetDriftAsync")!.GetCustomAttribute<HttpGetAttribute>()!.Template);
    }

    // ═════════════════════════ tệp ═════════════════════════

    private static XNamespace Ns => "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    private static XDocument Sheet(Stream tep)
    {
        using var zip = new ZipArchive(tep, ZipArchiveMode.Read);
        using var luong = zip.GetEntry("xl/worksheets/sheet1.xml")!.Open();
        return XDocument.Load(luong);
    }

    [Theory]
    [InlineData("=1+1")]
    [InlineData("+1+1")]
    [InlineData("-1+1")]
    [InlineData("@SUM(A1)")]
    [InlineData("=HYPERLINK(\"http://x\")<&>")]
    public void Chuoi_giong_cong_thuc_van_la_chu__tep_khong_co_phan_tu_cong_thuc(string chuoi)
    {
        var xml = Sheet(XlsxDonGian.Ghi("t", [[chuoi, 12.5m, 3, null]]));

        var o = xml.Descendants(Ns + "c").ToList();
        Assert.Empty(xml.Descendants(Ns + "f"));
        Assert.Equal(3, o.Count);
        Assert.Equal(("inlineStr", chuoi), ((string?)o[0].Attribute("t"), o[0].Value));
        Assert.Equal((null, "12.5"), ((string?)o[1].Attribute("t"), o[1].Element(Ns + "v")!.Value));
        Assert.Equal((null, "3"), ((string?)o[2].Attribute("t"), o[2].Element(Ns + "v")!.Value));
    }

    private static InventoryTurnoverCostDto Dong(string sku, decimal? giaTri)
        => new()
        {
            Sku = sku,
            OpeningQty = 7m,
            ClosingQty = 5m,
            AverageQty = 6m,
            CoveredDays = 31,
            MovementClass = MovementClass.Unclassified,
            CostMissing = giaTri is null,
            CogsAmount = giaTri,
            OpeningValueAmount = giaTri,
            ClosingValueAmount = giaTri
        };

    private static List<IReadOnlyList<object?>> TepTonKho2Dong(bool coGiaVon)
        => TepTonKho.Dung(
                new InventoryTurnoverPageDto { TuNgay = new(2025, 3, 1), DenNgay = new(2025, 3, 31) },
                new ExportInventoryTurnoverInput(),
                [(Dong("DU", 13m), Guid.Empty), (Dong("THIEU", null), Guid.Empty)],
                coGiaVon,
                new Dictionary<Guid, WarehouseNameDto>(),
                kyCoSo: true)
            .ToList();

    [Fact]
    public void TC39_iv_dong_thieu_gia_von__o_va_tong_la_chu__khong_bo_qua_o_trong_khi_cong()
    {
        var tep = TepTonKho2Dong(coGiaVon: true);
        var tieuDe = tep.Single(x => x.Contains("Ghi chú")).ToList();
        var cot = tieuDe.IndexOf("Giá vốn hàng bán (VND)");
        var (du, thieu, tong) = (tep[^3], tep[^2], tep[^1]);

        foreach (var i in new[] { cot, cot + 1, cot + 2 })
        {
            Assert.Equal(13m, du[i]);
            Assert.Equal("—", thieu[i]);
            Assert.Equal("—", tong[i]);   // `SUM` bỏ ô trống sẽ ra 13
        }

        Assert.Equal("Tổng", tong[0]);
        Assert.Contains("Thiếu giá vốn ở 1 dòng", (string)tong[tieuDe.IndexOf("Ghi chú")]!, StringComparison.Ordinal);
    }

    [Fact]
    public void D766_iii_khong_co_GrossMargin__tep_ton_kho_khong_co_cot_va_khong_co_so_gia_von()
    {
        var tep = TepTonKho2Dong(coGiaVon: false);
        var tieuDe = tep.Single(x => x.Contains("Ghi chú"));

        Assert.DoesNotContain(tieuDe, x => ((string)x!).StartsWith("Giá ", StringComparison.Ordinal));
        Assert.DoesNotContain(tep.SelectMany(x => x), x => x is 13m);
        Assert.All(tep.Skip(tep.IndexOf(tieuDe) + 1), x => Assert.True(x.Count <= tieuDe.Count, $"Dòng {x.Count} ô, tiêu đề {tieuDe.Count} cột."));
    }

    // ═════════════════════════ TC-35 ═════════════════════════

    /// <summary>Vế `ACC-001` chưa quét được: kho chưa có `modules/AccountingHub`.</summary>
    [Fact]
    public void TC35_D183_module_Reporting_khong_dung_kieu_Accounting_hay_AccExport()
    {
        var goc = new DirectoryInfo(AppContext.BaseDirectory);

        while (goc is not null && !File.Exists(Path.Combine(goc.FullName, "eCommerce.slnx")))
        {
            goc = goc.Parent;
        }

        Assert.NotNull(goc);
        var tep = Directory.EnumerateFiles(Path.Combine(goc!.FullName, "modules", "Reporting"), "*.cs*", SearchOption.AllDirectories)
            .Where(x => !x.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !x.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .ToList();

        Assert.True(tep.Count > 50, $"Chỉ quét được {tep.Count} tệp.");
        var cam = new System.Text.RegularExpressions.Regex(@"\b(Accounting\w*|AccExport\w*)");
        Assert.DoesNotContain(tep, x => cam.IsMatch(File.ReadAllText(x)));
    }
}
