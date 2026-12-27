using System.Diagnostics.Metrics;
using System.Reflection;
using eCommerce.Inventory;
using eCommerce.Kernel.Observability;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Orders;
using eCommerce.Pos;
using eCommerce.Reporting;
using eCommerce.Tests.Reporting.HaTang;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Uow;
using Volo.Abp.Users;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-002` lát 2g (`D-686`, `D-709`, `REP-002-arch` §5.7) — nhịp job, độ tươi số liệu, khoá theo tenant. Vòng lặp tenant trên
/// PostgreSQL: `ReportingCongKyChotHostTests.NhipTenant`.
/// </summary>
public class NhipDoTuoiTenantTests
{
    private static readonly DateOnly HomNay = new(2026, 9, 15);
    private static readonly DateTime Luc = new(2026, 9, 15, 1, 0, 0, DateTimeKind.Utc);   // 08:00 giờ VN

    private static DateOnly Lui(int soNgay) => HomNay.AddDays(-soNgay);

    // ═════════════════════════ TC-35 — nhịp job và ngưỡng số cũ ═════════════════════════

    [Theory]
    [InlineData(null, 5)]
    [InlineData("", 5)]
    [InlineData("abc", 5)]
    [InlineData("2.5", 5)]
    [InlineData("0", 5)]
    [InlineData("-1", 5)]
    [InlineData("1441", 5)]        // quá trần: 40000 phút làm tràn `Timer.Period`
    [InlineData("99999999999", 5)]
    [InlineData("1", 1)]
    [InlineData("30", 30)]
    [InlineData("1440", 1440)]
    public void TC35_NhipJobPhut_trong_hoac_sai_thi_5(string? giaTri, int mongDoi)
        => Assert.Equal(mongDoi, ReportingSettingNames.DocNhipJobPhut(giaTri));

    [Theory]
    [InlineData(null, 900)]
    [InlineData("", 900)]
    [InlineData("abc", 900)]
    [InlineData("0", 900)]
    [InlineData("-5", 900)]
    [InlineData("1", 1)]
    [InlineData("3600", 3600)]
    public void TC35_StaleSeconds_trong_hoac_sai_thi_900(string? giaTri, int mongDoi)
        => Assert.Equal(mongDoi, ReportingSettingNames.DocStaleSeconds(giaTri));

    [Fact]
    public void TC35_dinh_nghia_Setting__nhip_job_KHONG_co_pham_vi_tenant__nguong_so_cu_co()
    {
        var kho = new Dictionary<string, SettingDefinition>();
        new ReportingSettingDefinitionProvider().Define(new SettingDefinitionContext(kho));

        string[] toanHeThong =
        [
            DefaultValueSettingValueProvider.ProviderName, ConfigurationSettingValueProvider.ProviderName,
            GlobalSettingValueProvider.ProviderName
        ];

        Assert.Equal("5", kho["Reporting.NhipJobPhut"].DefaultValue);
        Assert.Equal(toanHeThong, kho["Reporting.NhipJobPhut"].Providers);
        Assert.Equal("900", kho["Reporting.StaleSeconds"].DefaultValue);
        Assert.Equal([.. toanHeThong, TenantSettingValueProvider.ProviderName], kho["Reporting.StaleSeconds"].Providers);
    }

    [Fact]
    public async Task TC35_nhip_doc_tu_Setting_o_ngu_canh_host_cuoi_moi_nhip__doi_co_hieu_luc_ngay()
    {
        var tenant = new TenantBaoCaoGia { Id = Guid.NewGuid() };
        var caiDat = new CaiDatBaoCaoGia();
        // Không đăng ký `TongHopBaoCaoService`: liệt kê tenant hỏng, nhịp đó bỏ qua nhưng vẫn đọc lại Setting.
        var services = new ServiceCollection()
            .AddSingleton<ICurrentTenant>(tenant)
            .AddSingleton<ISettingProvider>(caiDat)
            .BuildServiceProvider();
        var log = new LogGhi<ReportingAggregationWorker>();
        var worker = Worker(services, log);

        Assert.Equal(5 * 60 * 1000, Nhip(worker));

        caiDat.GiaTri["Reporting.NhipJobPhut"] = "2";
        await MotNhipAsync(worker, services);
        Assert.Equal(2 * 60 * 1000, Nhip(worker));
        Assert.Null(tenant.Id);
        Assert.Contains("KHÔNG liệt kê được tenant", Assert.Single(log.Dong, x => x.Muc == LogLevel.Error).NoiDung, StringComparison.Ordinal);

        caiDat.GiaTri["Reporting.NhipJobPhut"] = "sai";
        await MotNhipAsync(worker, services);
        Assert.Equal(5 * 60 * 1000, Nhip(worker));
    }

    // ═════════════════════════ TC-10, TC-11 — khoá theo tenant ═════════════════════════

    [Fact]
    public void Khoa_tong_hop__host_giu_ten_cu__tenant_co_khoa_rieng()
    {
        var id = Guid.Parse("11111111-1111-1111-1111-111111111111");

        Assert.Equal("report:tong-hop", ReportingLockKeys.TongHopTheoTenant(null));
        Assert.Equal("report:tong-hop:11111111-1111-1111-1111-111111111111", ReportingLockKeys.TongHopTheoTenant(id));
    }

    [Fact]
    public async Task TC11_goi_tay_khi_ban__0001__khoa_cua_dung_tenant()
    {
        var bo = new Bo { Tenant = { Id = Guid.NewGuid() }, Khoa = { ChoGiu = false } };

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.TongHop.ChayAsync(HomNay, HomNay, ghiAnhTonKho: false));

        Assert.Equal(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa, loi.Code);
        Assert.Equal($"report:tong-hop:{bo.Tenant.Id}", bo.Khoa.KhoaCuoi);
        Assert.Equal(bo.Khoa.KhoaCuoi, loi.Data["khoa"]);
    }

    [Fact]
    public async Task TC10_job_ban__bo_luot__khong_nem__Warning_va_lock_skipped_total__khong_dong_Failed()
    {
        var bo = new Bo { Khoa = { ChoGiu = false } };
        var tenantId = Guid.NewGuid();
        var metrics = new eCommerceMetrics();
        var services = new ServiceCollection()
            .AddSingleton<ICurrentTenant>(bo.Tenant)
            .AddSingleton<IUnitOfWorkManager>(new UowManagerLoy())
            .AddSingleton(bo.TongHop)
            .AddSingleton(metrics)
            .BuildServiceProvider();
        var log = new LogGhi<ReportingAggregationWorker>();
        var dem = new List<(long, string?)>();
        using var nghe = new MeterListener
        {
            InstrumentPublished = (x, l) =>
            {
                if (x.Name == eCommerceMetricNames.LockSkippedTotal)
                {
                    l.EnableMeasurementEvents(x);
                }
            }
        };
        nghe.SetMeasurementEventCallback<long>((_, giaTri, the, _) =>
        {
            foreach (var t in the)
            {
                if (t.Key == eCommerceMetricTags.Module && (string?)t.Value == "reporting")
                {
                    dem.Add((giaTri, (string?)t.Value));
                }
            }
        });
        nghe.Start();

        // Không đăng ký `IRepository<RepRunLog>`: đi vào nhánh ghi dòng lỗi thì log `Error` hiện ra.
        await GoiAsync(Worker(services, log), "ChayMotTenantAsync", services, (Guid?)tenantId);

        Assert.Equal([(1L, "reporting")], dem);
        Assert.Contains($"report:tong-hop:{tenantId}", Assert.Single(log.Dong, x => x.Muc == LogLevel.Warning).NoiDung, StringComparison.Ordinal);
        Assert.DoesNotContain(log.Dong, x => x.Muc == LogLevel.Error);
    }

    // ═════════════════════════ `D-709` — mốc trống không nhảy về ngày cũ ═════════════════════════

    [Theory]
    [InlineData(500, 400, false)]   // TC-94 (d): kết thúc 400 ngày trước
    [InlineData(59, 31, false)]     // biên: cũ hơn hôm nay − 30 một ngày
    [InlineData(59, 30, true)]      // ngày kế tiếp vẫn nằm trong 30 ngày của lượt tự động đầu
    [InlineData(29, 0, true)]
    public void D709_chua_co_moc__chi_nhan_moc_khi_khoang_ket_thuc_tu_hom_nay_tru_30(int tu, int den, bool lien)
    {
        var moc = new RptWatermark(Guid.NewGuid(), NguonBaoCao.BanLe);

        Assert.Equal(lien, moc.GhiNhanKhoang(Lui(tu), Lui(den), HomNay, Luc, 22));

        Assert.Equal(lien ? Lui(den) : null, moc.LastAggregatedDate);
        Assert.Equal(lien ? 22 : 0, moc.LastRowCount);
    }

    [Fact]
    public void D709_da_co_moc_thi_luat_khong_doi()
    {
        var moc = new RptWatermark(Guid.NewGuid(), NguonBaoCao.BanLe);
        moc.GhiNhan(Lui(400), Luc.AddDays(-400), 1);

        Assert.True(moc.GhiNhanKhoang(Lui(400), Lui(100), HomNay, Luc, 2));   // liền = gồm ngày của mốc (D-711)
        Assert.Equal(Lui(100), moc.LastAggregatedDate);
    }

    [Fact]
    public async Task TC94_d_goi_tay_khoang_cu_khi_chua_co_moc__luot_tu_dong_sau_chay_30_ngay__khong_0003()
    {
        var bo = new Bo();
        await bo.TongHop.ChayAsync(Lui(430), Lui(400), ghiAnhTonKho: false);

        Assert.All(bo.Moc.TatCa, x => Assert.Null(x.LastAggregatedDate));

        var kq = await bo.TongHop.ChayAsync(null, null, ghiAnhTonKho: false);

        Assert.Equal((Lui(29), HomNay), (kq.TuNgay, kq.DenNgay));
    }

    // ═════════════════════════ TC-43, TC-07 — độ tươi ═════════════════════════

    [Theory]
    [InlineData(899, false)]
    [InlineData(900, false)]
    [InlineData(901, true)]
    public async Task TC43_IsStale_khi_tuoi_LON_HON_900_giay(int tuoi, bool mongDoi)
    {
        var bo = new Bo();
        bo.GieoMoc(NguonBaoCao.BanLe, Luc.AddSeconds(-tuoi));
        bo.GieoMoc(NguonBaoCao.DonHang, Luc.AddSeconds(-tuoi));

        var dto = await bo.DocAsync();

        Assert.Equal((Luc.AddSeconds(-tuoi), (bool?)mongDoi), (dto.AsOfUtc!.Value, dto.IsStale));
        Assert.Equal(DateTimeKind.Utc, dto.AsOfUtc!.Value.Kind);
    }

    [Fact]
    public async Task TC43_AsOfUtc_lay_nguon_cham_hon__bo_qua_moc_TonKho__nguong_doc_tu_Setting()
    {
        var bo = new Bo();
        bo.GieoMoc(NguonBaoCao.BanLe, Luc.AddSeconds(-10));
        bo.GieoMoc(NguonBaoCao.DonHang, Luc.AddSeconds(-100));
        bo.GieoMoc(NguonBaoCao.TonKho, Luc.AddDays(-1));

        var dto = await bo.DocAsync();
        Assert.Equal((Luc.AddSeconds(-100), (bool?)false), (dto.AsOfUtc!.Value, dto.IsStale));

        bo.CaiDat.GiaTri["Reporting.StaleSeconds"] = "60";
        Assert.True((await bo.DocAsync()).IsStale);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TC43_con_nguon_chua_co_luot__ca_hai_null(bool coBanLe)
    {
        var bo = new Bo();

        if (coBanLe)
        {
            bo.GieoMoc(NguonBaoCao.BanLe, Luc);
        }

        var dto = await bo.DocAsync();

        Assert.Equal((null, null), (dto.AsOfUtc, dto.IsStale));
    }

    [Fact]
    public async Task TC43_nguon_co_dong_moc_nhung_chua_co_LastRunAtUtc__ca_hai_null()
    {
        var bo = new Bo();
        bo.GieoMoc(NguonBaoCao.BanLe, Luc);
        bo.Moc.Them(new RptWatermark(Guid.NewGuid(), NguonBaoCao.DonHang));

        var dto = await bo.DocAsync();

        Assert.Equal((null, null), (dto.AsOfUtc, dto.IsStale));
    }

    /// <summary>Đã chạy job nhưng khoảng đang xem không có số: vẫn biết số liệu mới tới lúc nào, và vẫn là "chưa tổng hợp".</summary>
    [Fact]
    public async Task TC07_khoang_khong_co_so__DaTongHop_false_van_mang_do_tuoi()
    {
        var bo = new Bo();
        bo.GieoMoc(NguonBaoCao.BanLe, Luc);
        bo.GieoMoc(NguonBaoCao.DonHang, Luc);

        var dto = await bo.DocAsync();

        Assert.False(dto.DaTongHop);
        Assert.Equal(HomNay, dto.NgayTongHopMoiNhat);
        Assert.False(string.IsNullOrWhiteSpace(dto.DinhNghiaTien));
        Assert.Equal((Luc, (bool?)false), (dto.AsOfUtc!.Value, dto.IsStale));
    }

    // ═════════════════════════ hạ tầng ═════════════════════════

    private static ReportingAggregationWorker Worker(IServiceProvider services, ILogger log)
        => new(new AbpAsyncTimer(), services.GetRequiredService<IServiceProvider>().GetService<IServiceScopeFactory>()!)
        {
            LazyServiceProvider = new AbpLazyServiceProvider(
                new ServiceCollection().AddSingleton<ILoggerFactory>(new NhaMayLog(log)).BuildServiceProvider())
        };

    private static int Nhip(ReportingAggregationWorker worker)
    {
        var timer = typeof(ReportingAggregationWorker)
            .GetProperty("Timer", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(worker)!;

        return ((AbpAsyncTimer)timer).Period;
    }

    private static Task MotNhipAsync(ReportingAggregationWorker worker, IServiceProvider services)
        => GoiAsync(worker, "DoWorkAsync", new PeriodicBackgroundWorkerContext(services));

    private static Task GoiAsync(ReportingAggregationWorker worker, string ten, params object?[] thamSo)
        => (Task)typeof(ReportingAggregationWorker)
            .GetMethod(ten, BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(worker, thamSo)!;

    private sealed class Bo
    {
        public RepoBaoCaoGia<RptWatermark> Moc { get; } = new();
        public RepoBaoCaoGia<RepPeriodClose> KyChot { get; } = new();
        public RepoBaoCaoGia<RptAggDailySales> Agg { get; } = new();
        public CaiDatBaoCaoGia CaiDat { get; } = new();
        public DongHoBaoCaoGia DongHo { get; } = new(Luc);
        public TenantBaoCaoGia Tenant { get; } = new();
        public KhoaBaoCaoGia Khoa { get; } = new();
        public TongHopBaoCaoService TongHop { get; }
        private readonly ReportAppService _doc;

        public Bo()
        {
            var tuyChon = Options.Create(new ReportingOptions());
            TongHop = new TongHopBaoCaoService(
                new RepoBaoCaoGia<RetailBill>(), new RepoBaoCaoGia<RetailBillLine>(), new RepoBaoCaoGia<Order>(),
                new RepoBaoCaoGia<OrderLine>(), new RepoBaoCaoGia<InventoryItem>(), new RepoBaoCaoGia<Warehouse>(),
                new RepoBaoCaoGia<RptFactSalesLine>(), Agg, new RepoBaoCaoGia<RptFactInventorySnapshot>(),
                new RepoBaoCaoGia<RptDimDate>(), new RepoBaoCaoGia<RptDimProduct>(), new RepoBaoCaoGia<RptDimStore>(),
                new RepoBaoCaoGia<RptDimStaff>(), Moc, Khoa, tuyChon, DongHo, new GuidBaoCaoGia(),
                new CongKyChotGia(KyChot), new GiaVonGia(), CaiDat)
            {
                LazyServiceProvider = new AbpLazyServiceProvider(
                    new ServiceCollection()
                        .AddLogging()
                        .AddSingleton<ICurrentTenant>(Tenant)
                        .AddSingleton<eCommerce.ShippingHub.Deliveries.IDeliveredShipmentReader>(new CongVanDonGia())
                        .BuildServiceProvider())
            };

            _doc = new ReportAppService(
                Agg, new RepoBaoCaoGia<RptFactInventorySnapshot>(), Moc, new RepoBaoCaoGia<Order>(),
                new RepoBaoCaoGia<OrderLine>(), tongHop: null!, tuyChon)
            {
                LazyServiceProvider = new AbpLazyServiceProvider(
                    new ServiceCollection()
                        .AddSingleton<IClock>(DongHo)
                        .AddSingleton<ISettingProvider>(CaiDat)
                        .AddSingleton<ICurrentTenant>(Tenant)
                        .AddSingleton<Volo.Abp.Linq.IAsyncQueryableExecuter>(
                            sp => new Volo.Abp.Linq.AsyncQueryableExecuter([]))
                        .BuildServiceProvider())
            };
        }

        public void GieoMoc(NguonBaoCao nguon, DateTime lucChay)
        {
            var moc = new RptWatermark(Guid.NewGuid(), nguon);
            moc.GhiNhan(HomNay, lucChay, 0);
            Moc.Them(moc);
        }

        public Task<BaoCaoDoanhThuDto> DocAsync(DoanhThuInput? input = null)
            => _doc.GetDoanhThuAsync(input ?? new DoanhThuInput());
    }
}
