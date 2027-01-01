using System.Reflection;
using System.Text.RegularExpressions;
using eCommerce.HttpApi.Controllers;
using eCommerce.Permissions;
using eCommerce.Reporting;
using eCommerce.Reporting.Channels;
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
/// `REP-003` lát `9b` — hàm gộp ô kênh (`D-760`, `D-761`), quyền khai báo và hình DTO của sáu route (TC-44, `D-575` (2)), ranh
/// giới chỉ-đọc (TC-01, TC-03), biên đầu vào (TC-20). Số đọc trên PostgreSQL: `ReportingCongKyChotHostTests.KenhDoc`.
/// </summary>
public class Rep003KenhDocTests
{
    private const string Xem = eCommerceConsts.Permissions.Reports.ChannelPerformance;
    private const string Lai = eCommerceConsts.Permissions.Reports.GrossMargin;

    private static readonly DateOnly N = new(2026, 11, 10);

    /// <summary>Một ô (ngày, kênh). Mặc định mọi số `0`, số trống là chưa biết.</summary>
    private static RptChannelDailyPerformance O(
        DateOnly? ngay = null, string kenh = "web", decimal rong = 0m, int soDon = 0, decimal? aov = null,
        decimal? lg1 = 0m, decimal? lg2 = 0m, bool thieuGiaVon = false, decimal? phiSan = null, int chuaPhanLoai = 0,
        bool choDoiSoat = false, bool codChua = false)
        => new(
            Guid.NewGuid(), null, ngay ?? N,
            new SoOKenh(
                kenh, null, 0, 0, 0, 0m, soDon, 0m, 0m, 0m, 0m, phiSan, rong, 0m, aov, lg1, lg2, 0, 0, thieuGiaVon, choDoiSoat,
                codChua, chuaPhanLoai),
            DateTime.UtcNow, Guid.NewGuid());

    // ═════════════════════════ Gộp ═════════════════════════

    [Fact]
    public void Khong_co_o__tong_la_null__khong_kenh_khong_diem()
    {
        Assert.Null(GopOKenh.Gop([]));
        Assert.Empty(GopOKenh.TheoKenh([], theoLaiGop2: true));
        Assert.Empty(GopOKenh.TheoKy([], DonViXuHuong.Thang, N, N));
    }

    /// <summary>Mỗi cột một giá trị riêng: đổi chỗ hai cột hay cộng thiếu một cột đều đỏ.</summary>
    [Fact]
    public void Moi_cot_cong_dung_cot_cua_no()
    {
        static RptChannelDailyPerformance Dong(int he) => new(
            Guid.NewGuid(), null, N,
            new SoOKenh(
                "web", null, 1 * he, 2 * he, 3 * he, 4m * he, 5 * he, 600m * he, 70m * he, 80m * he, 90m * he, 100m * he,
                1100m * he, 120m * he, 999m, 130m * he, 140m * he, 15 * he, 16 * he, false, false, false, 0),
            DateTime.UtcNow, Guid.NewGuid());

        var so = GopOKenh.Gop([Dong(1), Dong(10)]);

        Assert.Equal(
            new SoGopKenh(
                11, 22, 33, 44m, 55, 6600m, 770m, 880m, 990m, 1100m, null, 12100m, 1320m, 220m, 1430m, 1540m, 165, 176,
                false, 0, false, false, false),
            so);
    }

    [Fact]
    public void AOV_la_tong_doanh_thu_rong_chia_tong_don__khong_binh_quan_cac_AOV_ngay()
    {
        // Bình quân hai AOV ngày là 200; đúng là 1000 / 4 = 250.
        var so = GopOKenh.Gop([O(rong: 100m, soDon: 1, aov: 100m), O(N.AddDays(1), rong: 900m, soDon: 3, aov: 300m)])!;

        Assert.Equal((1000m, 4, (decimal?)250m), (so.NetRevenueAmount, so.RevenueOrderCount, so.AovAmount));
        Assert.Equal((decimal?)33.3333m, GopOKenh.Gop([O(rong: 100m, soDon: 3)])!.AovAmount);
    }

    [Fact]
    public void AOV_khong_don_nao__trong__khong_phai_0()
        => Assert.Null(GopOKenh.Gop([O(rong: 100m, soDon: 0)])!.AovAmount);

    [Fact]
    public void Phi_san__moi_o_trong_thi_trong__co_o_biet_thi_cong_so_da_biet()
    {
        var trong = GopOKenh.Gop([O(), O(N.AddDays(1))])!;
        Assert.Equal((null, null), (trong.ChannelFeeEstimatedAmount, trong.ChannelFeeActualAmount));

        Assert.Equal((decimal?)7m, GopOKenh.Gop([O(), O(N.AddDays(1), phiSan: 7m)])!.ChannelFeeEstimatedAmount);
        Assert.Equal((decimal?)0m, GopOKenh.Gop([O(), O(N.AddDays(1), phiSan: 0m)])!.ChannelFeeEstimatedAmount);
    }

    /// <summary>TC-39 (v), TC-43 (vi), BR-REP-003-009: một ô thiếu giá vốn thì tổng lãi gộp trống, `SUM` không được bỏ qua nó.</summary>
    [Fact]
    public void TC39_v_mot_o_CostMissing__tong_LG1_LG2_trong__dem_dung_so_o_thieu()
    {
        var du = GopOKenh.Gop([O(lg1: 50m, lg2: 40m), O(N.AddDays(1), lg1: -20m, lg2: -30m)])!;
        Assert.Equal(((decimal?)30m, (decimal?)10m, false, 0), (du.GrossMargin1Amount, du.GrossMargin2Amount, du.CostMissing, du.CostMissingCellCount));

        var thieu = GopOKenh.Gop(
            [O(rong: 10m, lg1: 50m, lg2: 40m), O(N.AddDays(1), rong: 20m, lg1: null, lg2: null, thieuGiaVon: true)])!;
        Assert.Equal((null, null, true, 1), (thieu.GrossMargin1Amount, thieu.GrossMargin2Amount, thieu.CostMissing, thieu.CostMissingCellCount));
        Assert.Equal(30m, thieu.NetRevenueAmount);
    }

    [Fact]
    public void D760_v_co_canh_bao__mot_o_co_la_du__cung_SKU_o_hai_o_khong_thanh_so_dem()
    {
        var sach = GopOKenh.Gop([O(), O(N.AddDays(1))])!;
        Assert.Equal((false, false, false), (sach.SettlementPending, sach.CodUnreconciled, sach.HasUnclassifiedTaxSku));

        var ban = GopOKenh.Gop([O(chuaPhanLoai: 1), O(N.AddDays(1), chuaPhanLoai: 1, choDoiSoat: true, codChua: true)])!;
        Assert.Equal((true, true, true), (ban.SettlementPending, ban.CodUnreconciled, ban.HasUnclassifiedTaxSku));
    }

    [Fact]
    public void D760_iv_xep_kenh__doanh_thu_rong_giam__LG2_giam_thi_kenh_thieu_gia_von_cuoi()
    {
        RptChannelDailyPerformance[] o =
        [
            O(kenh: "a-web", rong: 900m, lg2: 100m),
            O(kenh: "b-shopee", rong: 500m, lg2: 300m),
            O(kenh: "c-thieu", rong: 2000m, lg1: null, lg2: null, thieuGiaVon: true),
            O(kenh: "d-am", rong: 100m, lg2: -5m),
            O(kenh: "f-bang", rong: 400m, lg2: 100m),
            O(kenh: "e-bang", rong: 400m, lg2: 100m),
            O(kenh: "g-thieu", rong: 3000m, lg1: null, lg2: null, thieuGiaVon: true)
        ];

        Assert.Equal(
            ["g-thieu", "c-thieu", "a-web", "b-shopee", "e-bang", "f-bang", "d-am"],
            GopOKenh.TheoKenh(o, theoLaiGop2: false).Select(x => x.ChannelCode));
        // Cùng LG2: doanh thu ròng, rồi mã kênh. Thiếu giá vốn: cuối, giữa chúng theo doanh thu ròng.
        Assert.Equal(
            ["b-shopee", "a-web", "e-bang", "f-bang", "d-am", "g-thieu", "c-thieu"],
            GopOKenh.TheoKenh(o, theoLaiGop2: true).Select(x => x.ChannelCode));
    }

    [Theory]
    [InlineData(DonViXuHuong.Ngay, "04..04=1|08..08=2|09..09=4|16..16=8")]
    [InlineData(DonViXuHuong.Tuan, "04..08=3|09..15=4|16..17=8")]        // thứ Hai tới Chủ nhật, cắt ở hai đầu
    [InlineData(DonViXuHuong.Thang, "04..17=15")]
    public void TheoKy__cat_o_hai_dau_khoang__ky_khong_co_o_thi_khong_co_diem(DonViXuHuong donVi, string mongDoi)
    {
        RptChannelDailyPerformance[] o =
        [
            O(new(2026, 11, 16), rong: 8m), O(new(2026, 11, 8), rong: 2m), O(new(2026, 11, 4), rong: 1m),
            O(new(2026, 11, 9), rong: 4m)
        ];

        var diem = GopOKenh.TheoKy(o, donVi, new(2026, 11, 4), new(2026, 11, 17));

        Assert.Equal(mongDoi, string.Join('|', diem.Select(x => $"{x.Tu.Day:00}..{x.Den.Day:00}={x.So.NetRevenueAmount:0}")));
    }

    [Fact]
    public void TheoKy__thang_vat_qua_hai_thang__hai_diem__don_vi_la_thi_nem()
    {
        RptChannelDailyPerformance[] o = [O(new(2026, 10, 31), rong: 1m), O(new(2026, 11, 1), rong: 2m), O(new(2026, 12, 2), rong: 4m)];

        var diem = GopOKenh.TheoKy(o, DonViXuHuong.Thang, new(2026, 10, 20), new(2026, 12, 5));

        Assert.Equal(
            [(new DateOnly(2026, 10, 20), new DateOnly(2026, 10, 31), 1m), (new(2026, 11, 1), new(2026, 11, 30), 2m), (new(2026, 12, 1), new(2026, 12, 5), 4m)],
            diem.Select(x => (x.Tu, x.Den, x.So.NetRevenueAmount)));
        Assert.Throws<ArgumentOutOfRangeException>(() => GopOKenh.TheoKy(o, (DonViXuHuong)99, N, N).Count);
    }

    // ═════════════════════════ D-761 ⑥ — luật cờ ═════════════════════════

    private static DateOnly Ba(int ngay) => new(2025, 3, ngay);

    /// <summary>Kỳ tháng 3 đã chốt. Ngày ghi theo số ngày trong tháng 3; ngày trên 31 là tháng 4 (kỳ mở).</summary>
    [Theory]
    [InlineData(6, 6, "5", "", false)]      // (i) ngày nghỉ bán, kỳ đã có ô ở ngày khác
    [InlineData(1, 31, "", "", true)]       // (ii) cả kỳ không ô
    [InlineData(6, 6, "", "", true)]
    [InlineData(7, 7, "5", "7", true)]      // (iii) có doanh thu đơn hàng mà không ô
    [InlineData(7, 7, "5,7", "7", false)]
    [InlineData(32, 36, "", "", false)]     // (v) kỳ mở
    [InlineData(32, 36, "", "33", false)]
    [InlineData(5, 7, "5,6,7", "", false)]  // (vi) không ngày nào thiếu
    [InlineData(25, 36, "32", "", true)]    // (vii) vắt qua kỳ rỗng và kỳ mở có ô
    public void D761_co_ReadModelBeforeChannelReport(int tu, int den, string coO, string coDonHang, bool mongDoi)
    {
        static DateOnly Ngay(int n) => new DateOnly(2025, 3, 1).AddDays(n - 1);
        static HashSet<DateOnly> Tap(string s)
            => s.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(x => Ngay(int.Parse(x))).ToHashSet();

        var kq = GopOKenh.CoNgayChotThieuO(
            new KhoangNgay(Ngay(tu), Ngay(den), false), [new KyDaChot(Guid.NewGuid(), Ba(1), Ba(31), DateTime.UtcNow)], Tap(coO), Tap(coDonHang));

        Assert.Equal(mongDoi, kq);
    }

    /// <summary>Hai kỳ chốt: ô của kỳ này không được che cho kỳ kia không có ô nào.</summary>
    [Fact]
    public void D761_hai_ky_chot__o_cua_ky_nay_khong_che_ky_kia()
    {
        KyDaChot[] ky =
        [
            new(Guid.NewGuid(), Ba(1), Ba(15), DateTime.UtcNow), new(Guid.NewGuid(), Ba(16), Ba(31), DateTime.UtcNow)
        ];

        Assert.True(GopOKenh.CoNgayChotThieuO(new KhoangNgay(Ba(16), Ba(16), false), ky, [Ba(5)], []));
        Assert.False(GopOKenh.CoNgayChotThieuO(new KhoangNgay(Ba(16), Ba(16), false), ky, [Ba(20)], []));
        Assert.False(GopOKenh.CoNgayChotThieuO(new KhoangNgay(Ba(1), Ba(31), false), [], [], [Ba(5)]));
    }

    // ═════════════════════════ TC-44, quyền và hình DTO ═════════════════════════

    public static TheoryData<string, string, bool> SauRoute => new()
    {
        { "GetDailyAsync", "", false },
        { "GetDailyMarginAsync", "margin", true },
        { "GetSummaryAsync", "summary", false },
        { "GetSummaryMarginAsync", "summary/margin", true },
        { "GetTrendAsync", "trend", false },
        { "GetTrendMarginAsync", "trend/margin", true }
    };

    [Theory]
    [MemberData(nameof(SauRoute))]
    public void TC44_D760_quyen_o_ca_app_service_lan_controller__route_chi_GET(string ten, string duong, bool coLaiGop)
    {
        string[] mongDoi = coLaiGop ? [Lai, Xem] : [Xem];

        Assert.Equal(mongDoi.Order(StringComparer.Ordinal), Quyen(typeof(ChannelPerformanceReportAppService).GetMethod(ten)!).Order(StringComparer.Ordinal));
        Assert.Equal(mongDoi.Order(StringComparer.Ordinal), Quyen(typeof(ChannelPerformanceReportsController).GetMethod(ten)!).Order(StringComparer.Ordinal));

        var route = Assert.Single(typeof(ChannelPerformanceReportsController).GetMethod(ten)!.GetCustomAttributes<HttpMethodAttribute>());
        Assert.IsType<HttpGetAttribute>(route);
        Assert.Equal(duong, route.Template ?? "");
    }

    [Fact]
    public void TC44_D760_controller_dung_6_route__Authorize_cap_class()
    {
        var controller = typeof(ChannelPerformanceReportsController);

        Assert.Equal("api/v1/reports/channel-performance", controller.GetCustomAttribute<RouteAttribute>()!.Template);
        Assert.Equal(6, controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length);
        Assert.Equal(eCommerceConsts.Permissions.Reports.Default, Assert.Single(Quyen(controller)));
        Assert.Equal(eCommerceConsts.Permissions.Reports.Default, Assert.Single(Quyen(typeof(ChannelPerformanceReportAppService))));
    }

    private static IEnumerable<string> Quyen(MemberInfo thanhVien)
        => thanhVien.GetCustomAttributes<AuthorizeAttribute>().Select(x => x.Policy!);

    /// <summary>Mọi thuộc tính công khai của kiểu trả về, kể cả kiểu lồng trong `items`, `total`, `channels` và phần tử danh sách.</summary>
    private static HashSet<string> ThuocTinh(Type goc)
    {
        var ten = new HashSet<string>(StringComparer.Ordinal);
        var daQua = new HashSet<Type>();

        void Di(Type t)
        {
            if (t.IsGenericType)
            {
                foreach (var doiSo in t.GetGenericArguments())
                {
                    Di(doiSo);
                }
            }

            if (t.Namespace?.StartsWith("eCommerce", StringComparison.Ordinal) != true || t.IsEnum || !daQua.Add(t))
            {
                return;
            }

            foreach (var p in t.GetProperties())
            {
                ten.Add($"{t.Name}.{p.Name}");
                Di(p.PropertyType);
            }
        }

        Di(goc);
        return ten;
    }

    /// <summary>`D-760` ⑥ (ii), `D-575` (2): route chỉ cần quyền xem không có thuộc tính lãi gộp ở bất kỳ tầng nào.</summary>
    [Fact]
    public void TC44_D760_ii_DTO_chi_xem_khong_co_GrossMargin_o_moi_tang__ban_margin_thi_co()
    {
        var soChiXem = 0;

        foreach (var m in typeof(IChannelPerformanceReportAppService).GetMethods())
        {
            var thuocTinh = ThuocTinh(m.ReturnType);
            var lai = thuocTinh.Where(x => x.Contains("GrossMargin", StringComparison.Ordinal) && !x.EndsWith("ReadModelBeforeGrossMargin", StringComparison.Ordinal)).ToList();

            // Quét phải thật sự tới được hàng dữ liệu, không chỉ tới lớp vỏ.
            Assert.Contains(thuocTinh, x => x.EndsWith(".NetRevenueAmount", StringComparison.Ordinal));

            if (Quyen(typeof(ChannelPerformanceReportAppService).GetMethod(m.Name)!).Contains(Lai))
            {
                Assert.Contains(lai, x => x.EndsWith(".GrossMargin1Amount", StringComparison.Ordinal));
                Assert.Contains(lai, x => x.EndsWith(".GrossMargin2Amount", StringComparison.Ordinal));
            }
            else
            {
                Assert.Empty(lai);
                soChiXem++;
            }
        }

        Assert.Equal(3, soChiXem);
    }

    // ═════════════════════════ TC-01/03, TC-39 (i), TC-20 ═════════════════════════

    private static string Ma(params string[] duong)
    {
        var goc = new DirectoryInfo(AppContext.BaseDirectory);

        while (!File.Exists(Path.Combine(goc.FullName, "eCommerce.slnx")))
        {
            goc = goc.Parent!;
        }

        return File.ReadAllText(Path.Combine([goc.FullName, "modules", "Reporting", .. duong]));
    }

    [Fact]
    public void TC01_TC03_app_service_kenh_chi_doc_read_model__khong_ghi()
    {
        string[] choPhep =
        [
            nameof(RptChannelDailyPerformance), nameof(RptLaneMark), nameof(RptAggDailySales), nameof(RepConsistencyCheck), nameof(RepRunLog)
        ];
        var thamSo = Assert.Single(typeof(ChannelPerformanceReportAppService).GetConstructors()).GetParameters()
            .Select(x => x.ParameterType).ToList();
        var repo = thamSo.Where(x => x.IsGenericType && x.Name.StartsWith("IReadOnlyRepository", StringComparison.Ordinal)).ToList();

        Assert.Equal(choPhep.Order(StringComparer.Ordinal), repo.Select(x => x.GetGenericArguments()[0].Name).Order(StringComparer.Ordinal));
        Assert.Equal(["IChannelDirectory", "ICongKyChot", "IOptions`1"], thamSo.Except(repo).Select(x => x.Name).Order(StringComparer.Ordinal));
        Assert.DoesNotMatch(
            @"\b(Insert|Update|Delete)(Many)?(Direct)?Async\b|ExecuteSql|IRepository<|GiuDe\w+Async",
            Ma("eCommerce.Reporting.Application", "ChannelPerformanceReportAppService.cs"));
    }

    /// <summary>TC-39 (i): đường đọc và đường gộp không đổi số trống thành `0`.</summary>
    [Fact]
    public void TC39_i_khong_cho_nao_doi_so_trong_thanh_0()
    {
        var mau = new Regex(@"(GrossMargin[12]Amount|ChannelFee\w*Amount|AovAmount)\s*(\?\?|\.GetValueOrDefault)");

        Assert.DoesNotMatch(mau, Ma("eCommerce.Reporting.Application", "ChannelPerformanceReportAppService.cs"));
        Assert.DoesNotMatch(mau, Ma("eCommerce.Reporting.Domain", "BaoCao", "GopOKenh.cs"));
    }

    /// <summary>10:00 ngày 10/12/2026 giờ VN. Không repo nào: mọi ca ở đây phải dừng trước khi đọc.</summary>
    private static ChannelPerformanceReportAppService DichVu()
        => new(null!, null!, null!, null!, null!, null!, null!, Options.Create(new ReportingOptions()))
        {
            LazyServiceProvider = new AbpLazyServiceProvider(
                new ServiceCollection()
                    .AddSingleton<IClock>(new DongHoBaoCaoGia(new DateTime(2026, 12, 10, 3, 0, 0, DateTimeKind.Utc)))
                    .BuildServiceProvider())
        };

    [Theory]
    [InlineData(null, "2026-12-11", "eCommerce:Reports:0002")]          // ngày tương lai
    [InlineData("2026-12-11", null, "eCommerce:Reports:0002")]
    [InlineData("2026-12-05", "2026-12-01", "eCommerce:Reports:0002")]  // From > To
    [InlineData("2025-10-01", "2026-11-05", "eCommerce:Reports:0003")]  // 401 ngày
    public async Task TC20_khoang_sai__ca_sau_method__ma_loi(string? tu, string? den, string ma)
    {
        T Dau<T>() where T : GetChannelPerformanceInput, new() => new()
        {
            TuNgay = tu is null ? null : DateOnly.ParseExact(tu, "yyyy-MM-dd"),
            DenNgay = den is null ? null : DateOnly.ParseExact(den, "yyyy-MM-dd")
        };

        Func<Task>[] goi =
        [
            () => DichVu().GetDailyAsync(Dau<GetChannelPerformanceInput>()),
            () => DichVu().GetDailyMarginAsync(Dau<GetChannelPerformanceInput>()),
            () => DichVu().GetSummaryAsync(Dau<GetChannelPerformanceInput>()),
            () => DichVu().GetSummaryMarginAsync(Dau<GetChannelPerformanceInput>()),
            () => DichVu().GetTrendAsync(Dau<GetChannelTrendInput>()),
            () => DichVu().GetTrendMarginAsync(Dau<GetChannelTrendInput>())
        ];

        foreach (var viec in goi)
        {
            Assert.Equal(ma, (await Assert.ThrowsAsync<BusinessException>(viec)).Code);
        }
    }
}
