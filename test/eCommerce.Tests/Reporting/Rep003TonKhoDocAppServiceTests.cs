using System.Reflection;
using System.Text.RegularExpressions;
using eCommerce.HttpApi.Controllers;
using eCommerce.Permissions;
using eCommerce.Reporting;
using eCommerce.Reporting.Inventory;
using eCommerce.Tests.Reporting.HaTang;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Timing;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-003` lát `9a` — biên đầu vào (TC-20), quyền khai báo và hình DTO (TC-44, `D-575` (2)), ranh giới chỉ-đọc (TC-01, TC-03),
/// mã lỗi dùng chung (TC-14). Số đọc trên PostgreSQL: `ReportingCongKyChotHostTests.TonKhoDoc`.
/// </summary>
public class Rep003TonKhoDocAppServiceTests
{
    private const string Xem = eCommerceConsts.Permissions.Reports.InventoryTurnover;
    private const string Lai = eCommerceConsts.Permissions.Reports.GrossMargin;

    /// <summary>10:00 ngày 10/12/2026 giờ VN. Không repo nào: mọi ca ở đây phải dừng trước khi đọc.</summary>
    private static InventoryTurnoverReportAppService DichVu()
        => new(null!, null!, null!, null!, null!, null!, null!, Options.Create(new ReportingOptions()), null!)
        {
            LazyServiceProvider = new AbpLazyServiceProvider(
                new ServiceCollection()
                    .AddSingleton<IClock>(new DongHoBaoCaoGia(new DateTime(2026, 12, 10, 3, 0, 0, DateTimeKind.Utc)))
                    .BuildServiceProvider())
        };

    private static async Task KhoangSaiAsync(Func<Task> goi, string ma = "eCommerce:Reports:0002")
        => Assert.Equal(ma, (await Assert.ThrowsAsync<BusinessException>(goi)).Code);

    [Fact]
    public async Task TC20_ky_tuong_lai__bon_route_vong_quay_va_hang_cham__0002()
    {
        var mai = new DateOnly(2026, 12, 11);
        var vong = new GetInventoryTurnoverInput { Ngay = mai };
        var cham = new GetSlowMovingInput { Ngay = mai };

        await KhoangSaiAsync(() => DichVu().GetTurnoverAsync(vong));
        await KhoangSaiAsync(() => DichVu().GetTurnoverCostAsync(vong));
        await KhoangSaiAsync(() => DichVu().GetSlowMovingAsync(cham));
        await KhoangSaiAsync(() => DichVu().GetSlowMovingCostAsync(cham));
    }

    [Theory]
    [InlineData(null, "2026-12-11", "A", "eCommerce:Reports:0002")]           // ngày tương lai
    [InlineData("2026-12-11", null, "A", "eCommerce:Reports:0002")]
    [InlineData("2026-12-05", "2026-12-01", "A", "eCommerce:Reports:0002")]   // From > To
    [InlineData("2025-10-01", "2026-11-05", "A", "eCommerce:Reports:0003")]   // 401 ngày
    [InlineData("2026-12-01", "2026-12-02", null, "eCommerce:Reports:0002")]  // nhiều ngày, không SKU
    [InlineData("2026-12-01", "2026-12-02", "   ", "eCommerce:Reports:0002")]
    public async Task TC20_ton_theo_ngay__khoang_sai__ma_loi(string? tu, string? den, string? sku, string ma)
    {
        var input = new GetInventoryDailyInput
        {
            TuNgay = tu is null ? null : DateOnly.ParseExact(tu, "yyyy-MM-dd"),
            DenNgay = den is null ? null : DateOnly.ParseExact(den, "yyyy-MM-dd"),
            Sku = sku
        };

        await KhoangSaiAsync(() => DichVu().GetDailySnapshotsAsync(input), ma);
    }

    [Theory]
    [InlineData("GetTurnoverAsync", "", false)]
    [InlineData("GetTurnoverCostAsync", "cost", true)]
    [InlineData("GetDailySnapshotsAsync", "daily-snapshots", false)]
    [InlineData("GetSlowMovingAsync", "slow-moving", false)]
    [InlineData("GetSlowMovingCostAsync", "slow-moving/cost", true)]
    [InlineData("GetAgingAsync", "aging", false)]
    [InlineData("GetWarehousesAsync", "warehouses", false)]
    public void TC44_D757_quyen_o_ca_app_service_lan_controller__route_chi_GET(string ten, string duong, bool coGiaVon)
    {
        string[] mongDoi = coGiaVon ? [Lai, Xem] : [Xem];

        foreach (var kieu in new[] { typeof(InventoryTurnoverReportAppService), typeof(InventoryTurnoverReportsController) })
        {
            Assert.Equal(eCommerceConsts.Permissions.Reports.Default, Assert.Single(Quyen(kieu)));
            Assert.Equal(mongDoi.Order(StringComparer.Ordinal), Quyen(kieu.GetMethod(ten)!).Order(StringComparer.Ordinal));
        }

        var route = Assert.Single(typeof(InventoryTurnoverReportsController).GetMethod(ten)!.GetCustomAttributes<HttpMethodAttribute>());
        Assert.IsType<HttpGetAttribute>(route);
        Assert.Equal(duong, route.Template ?? "");
    }

    [Fact]
    public void TC44_controller_dung_7_route__khong_route_nao_khac()
    {
        Assert.Equal("api/v1/reports/inventory-turnover", typeof(InventoryTurnoverReportsController).GetCustomAttribute<RouteAttribute>()!.Template);
        Assert.Equal(7, typeof(InventoryTurnoverReportsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length);
    }

    private static IEnumerable<string> Quyen(MemberInfo thanhVien)
        => thanhVien.GetCustomAttributes<AuthorizeAttribute>().Select(x => x.Policy!);

    /// <summary>`D-575` (2): method chỉ cần quyền xem trả DTO KHÔNG CÓ thuộc tính giá vốn (vắng mặt, không phải để trống).</summary>
    [Fact]
    public void TC44_DTO_cua_method_chi_can_quyen_xem_khong_co_thuoc_tinh_gia_von()
    {
        var tien = new Regex("^(InventoryValueAmount|CogsAmount|OpeningValueAmount|ClosingValueAmount|GrossMargin.*|Currency)$");
        var daQuet = 0;

        foreach (var m in typeof(IInventoryTurnoverReportAppService).GetMethods())
        {
            if (Quyen(typeof(InventoryTurnoverReportAppService).GetMethod(m.Name)!).Contains(Lai))
            {
                continue;
            }

            var trang = m.ReturnType.GetGenericArguments().Single();
            daQuet++;

            // Tuổi tồn không có danh sách dòng: một dòng tổng (`D-762` (1), (2)).
            if (trang == typeof(InventoryAgingDto))
            {
                Assert.DoesNotContain(
                    trang.GetProperties().Concat(typeof(InventoryAgingTotalDto).GetProperties()), x => tien.IsMatch(x.Name));
                continue;
            }

            // Danh sách kho là mảng trần, không có trang: quét chính DTO dòng (`D-767` (2)).
            if (trang == typeof(IReadOnlyList<InventoryReportWarehouseDto>))
            {
                Assert.DoesNotContain(typeof(InventoryReportWarehouseDto).GetProperties(), x => tien.IsMatch(x.Name));
                continue;
            }

            var hang = trang.GetProperty("Items", BindingFlags.Public | BindingFlags.Instance)!.PropertyType.GetGenericArguments().Single();

            Assert.DoesNotContain(trang.GetProperties().Concat(hang.GetProperties()), x => tien.IsMatch(x.Name));
        }

        Assert.Equal(5, daQuet);
    }

    [Fact]
    public void TC01_TC03_app_service_chi_doc_read_model__khong_ghi()
    {
        string[] choPhep =
        [
            nameof(RptInventoryTurnover), nameof(RptInventoryDailySnapshot), nameof(RptFactSalesLine), nameof(RptAggDailySales),
            nameof(RepConsistencyCheck), nameof(RepRunLog)
        ];
        var thamSo = Assert.Single(typeof(InventoryTurnoverReportAppService).GetConstructors()).GetParameters()
            .Select(x => x.ParameterType).ToList();
        var repo = thamSo.Where(x => x.IsGenericType && x.Name.StartsWith("IReadOnlyRepository", StringComparison.Ordinal)).ToList();

        Assert.Equal(choPhep.Order(StringComparer.Ordinal), repo.Select(x => x.GetGenericArguments()[0].Name).Order(StringComparer.Ordinal));
        Assert.Equal(["ICongKyChot", "IOptions`1", "IWarehouseNameLookup"], thamSo.Except(repo).Select(x => x.Name).Order(StringComparer.Ordinal));

        var goc = new DirectoryInfo(AppContext.BaseDirectory);

        while (!File.Exists(Path.Combine(goc.FullName, "eCommerce.slnx")))
        {
            goc = goc.Parent!;
        }

        var ma = File.ReadAllText(Path.Combine(
            goc.FullName, "modules", "Reporting", "eCommerce.Reporting.Application", "InventoryTurnoverReportAppService.cs"));

        Assert.DoesNotMatch(@"\b(Insert|Update|Delete)(Many)?(Direct)?Async\b|ExecuteSql|IRepository<|GiuDe\w+Async", ma);
    }

    /// <summary>TC-14: một hằng duy nhất cho "thiếu giá vốn", dùng chung với `REP-002`.</summary>
    [Fact]
    public void TC14_ma_loi_thieu_gia_von_dung_chung_Reports_0018()
    {
        Assert.Equal("eCommerce:Reports:0018", ReportingErrorCodes.ThieuGiaVon);
        Assert.Single(
            typeof(ReportingErrorCodes).GetFields(BindingFlags.Public | BindingFlags.Static),
            x => x.Name.Contains("GiaVon", StringComparison.Ordinal));
    }
}
