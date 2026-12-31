using eCommerce.Inventory.Reporting;
using eCommerce.Kernel.Money;
using eCommerce.Kernel.Observability;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Reporting;
using eCommerce.Tests.Reporting.HaTang;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// Làn vòng quay (`REP-003-arch` §5.3, §5.4, lát 8) trên `LanVongQuay`, khung ba pha và bộ ghi THẬT; repo, khoá, đồng hồ giả.
/// BR-REP-003-002, BR-REP-003-014; `D-723`, `D-740`.
/// </summary>
public class Rep003VongQuayLanTests
{
    private const RepProjection PhepChieu = RepProjection.VongQuay;
    private static readonly Guid Kho = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");

    /// <summary>Nhịp 01:00 giờ Việt Nam thứ Tư 14/10/2026.</summary>
    private static readonly DateOnly DemNay = new(2026, 10, 14);

    private static DateTime Vn(DateOnly ngay, int gio = 1, int phut = 0)
        => ngay.ToDateTime(new TimeOnly(gio, phut), DateTimeKind.Utc).AddHours(-7);

    private static DateOnly Th9(int ngay) => new(2026, 9, ngay);

    private static DateOnly Th10(int ngay) => new(2026, 10, ngay);

    private sealed class ChenGia(RepoBaoCaoGia<RptInventoryTurnover> bang) : ICongGhiVongQuay
    {
        public Action? KhiChen { get; set; }

        public Task ChenAsync(IReadOnlyList<RptInventoryTurnover> dong, CancellationToken ct = default)
        {
            KhiChen?.Invoke();

            foreach (var x in dong)
            {
                bang.Them(x);
            }

            return Task.CompletedTask;
        }
    }

    private sealed class KhoaOGia : IKhoaBaoCao
    {
        public Task GiuOAsync(RepProjection projection, DateOnly ngay, CancellationToken ct = default) => Task.CompletedTask;

        public Task GiuDongLuotAsync(Guid runId, int hanGiay, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class CaiDatCoLoi : ISettingProvider
    {
        public Action? KhiDoc { get; set; }

        public Task<string?> GetOrNullAsync(string name)
        {
            KhiDoc?.Invoke();
            return Task.FromResult<string?>(null);
        }

        public Task<List<SettingValue>> GetAllAsync(string[] names) => throw new NotSupportedException();

        public Task<List<SettingValue>> GetAllAsync() => throw new NotSupportedException();
    }

    private sealed class Moi : IDisposable
    {
        private ServiceProvider? _sp;

        public Moi()
        {
            Cong = new CongKyChotGia(KyChot);
            Chen = new ChenGia(Bang);
            Dem = new DemMetric(new eCommerceMetrics());
        }

        public DongHoBaoCaoGia DongHo { get; } = new(Vn(DemNay));
        public RepoBaoCaoGia<RptInventoryTurnover> Bang { get; } = new();
        public RepoBaoCaoGia<RptInventoryDailySnapshot> Anh { get; } = new();
        public RepoBaoCaoGia<RptAggDailySales> DoanhThu { get; } = new();
        public RepoBaoCaoGia<RptFactSalesLine> Fact { get; } = new();
        public RepoBaoCaoGia<RptLaneMark> Moc { get; } = new();
        public RepoBaoCaoGia<RepRunLog> Luot { get; } = new();
        public RepoBaoCaoGia<RepPeriodClose> KyChot { get; } = new();
        public CongKyChotGia Cong { get; }
        public ChenGia Chen { get; }
        public KhoaBaoCaoGia Redis { get; } = new();
        public DemMetric Dem { get; }
        public LogGhi<LanVongQuay> Log { get; } = new();
        public CaiDatCoLoi CaiDat { get; } = new();

        public void AnhTonXongDemNay(DateOnly? dem = null)
        {
            var luc = Vn(dem ?? DemNay, 1, 0);
            var moc = new RptLaneMark(Guid.NewGuid(), null, RepProjection.TonKhoNgay, luc);
            moc.GhiNhanThanhCong(luc, luc.AddMinutes(1));
            Moc.Them(moc);
        }

        /// <summary>Mốc vòng quay đã có từ đêm trước ⇒ cửa sổ đọc lại chỉ còn ba ngày.</summary>
        public void MocDemTruoc()
        {
            var luc = Vn(DemNay.AddDays(-1));
            var moc = new RptLaneMark(Guid.NewGuid(), null, PhepChieu, luc);
            moc.GhiNhanThanhCong(luc, luc.AddMinutes(1));
            Moc.Them(moc);
        }

        public RptLaneMark? MocVong() => Moc.TatCa.SingleOrDefault(x => x.Projection == PhepChieu);

        public void CoAnh(params DateOnly[] ngay)
        {
            foreach (var x in ngay)
            {
                Anh.Them(new RptInventoryDailySnapshot(
                    Guid.NewGuid(), null, x, new TonNgay(1, 0, 0, 0, 0, 0, 0, new SoDuKho(Kho, "A", 1, 0, 0, 0)),
                    Money.Vnd(100m), DateTime.UtcNow, Guid.NewGuid()));
            }
        }

        public void DaCoDong(DateOnly tu, DateOnly den)
            => Bang.Them(new RptInventoryTurnover(
                Guid.NewGuid(), null, new KyVongQuay(LoaiKyVongQuay.Tuan, tu, den),
                new DongVongQuay(Kho, "A", 1m, 1m, 1m, null, null, null, null, null, MovementClass.Unclassified, 1),
                Guid.Empty));

        /// <summary>Lượt ghi ảnh tồn khoảng `tu`..`den`, đã commit tới <paramref name="checkpoint"/>.</summary>
        public void LuotAnhTon(
            DateOnly tu, DateOnly den, DateOnly? checkpoint, DateTime luc, string job = RepRunLog.TenJob.Rebuild,
            RepProjection phepChieu = RepProjection.TonKhoNgay)
        {
            var run = new RepRunLog(
                Guid.NewGuid(), job, phepChieu, tu, den, den.DayNumber - tu.DayNumber + 1, "Lượt gieo của ca kiểm thử", null,
                Guid.NewGuid().ToString("N"));
            run.BatDau(luc, "may");

            // Máy trạng thái chỉ nhận cửa sổ liền nhau từ `tu`.
            for (var ngay = tu; checkpoint is { } c && ngay <= c; ngay = ngay.AddDays(1))
            {
                run.GhiCuaSo(ngay, 1);
            }

            if (checkpoint is null)
            {
                run.ThatBai("gieo", luc);
            }
            else if (checkpoint == den)
            {
                run.HoanTat(luc);
            }
            else
            {
                run.MotPhan("gieo");
            }
            Luot.Them(run);
        }

        public void DaChot(DateOnly tu, DateOnly den)
        {
            var ky = new RepPeriodClose(Guid.NewGuid(), tu, den, "Lý do đóng kỳ đủ dài", "vq-" + Guid.NewGuid());
            ky.BatDauChot(Guid.NewGuid(), "Lý do đóng kỳ đủ dài");
            ky.Chot(new string('a', 64), Guid.NewGuid(), Vn(DemNay, 0));
            KyChot.Them(ky);
        }

        public async Task NhipAsync(DateOnly? dem = null, DateTime? hanKhung = null)
        {
            var ngayNhip = dem ?? DemNay;

            if (_sp is null)
            {
                var services = new ServiceCollection();
                services.AddLogging();
                services.AddOptions();
                services.Configure<ReportingOptions>(_ => { });
                services.AddSingleton(typeof(IDataFilter<>), typeof(DataFilter<>));
                services.AddSingleton<IDataFilter, DataFilter>();
                services.AddSingleton<IRepository<RptInventoryTurnover, Guid>>(Bang);
                services.AddSingleton<IRepository<RptInventoryDailySnapshot, Guid>>(Anh);
                services.AddSingleton<IRepository<RptAggDailySales, Guid>>(DoanhThu);
                services.AddSingleton<IRepository<RptFactSalesLine, Guid>>(Fact);
                services.AddSingleton<IRepository<RptLaneMark, Guid>>(Moc);
                services.AddSingleton<IRepository<RepRunLog, Guid>>(Luot);
                services.AddSingleton<IAsyncQueryableExecuter>(
                    new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()));
                services.AddSingleton<ICurrentTenant>(new TenantBaoCaoGia());
                services.AddSingleton<IClock>(DongHo);
                services.AddSingleton<IGuidGenerator>(new GuidBaoCaoGia());
                services.AddSingleton<ISettingProvider>(CaiDat);
                services.AddSingleton<IAbpDistributedLock>(Redis);
                services.AddSingleton(Dem.Metrics);
                services.AddSingleton<IUnitOfWorkManager>(new UowManagerLoy());
                services.AddSingleton<ICongKyChot>(Cong);
                services.AddSingleton<IKhoaBaoCao>(new KhoaOGia());
                services.AddSingleton<ICongGhiVongQuay>(Chen);
                services.AddSingleton<IStockLedgerReportReader>(new SoCaiBaoCaoGia());
                services.AddTransient<DocVongQuay>();
                services.AddTransient<IBoGhiO, BoGhiVongQuay>();
                services.AddTransient<KhungLuotChay>();
                services.AddTransient<DonLuotChet>();
                services.AddTransient<LanVongQuay>();
                _sp = services.BuildServiceProvider();
            }

            await _sp.GetRequiredService<LanVongQuay>()
                .ChayBanDemAsync(null, ngayNhip, hanKhung ?? Vn(ngayNhip, 5), "job-gia", Log);
        }

        public List<RepRunLog> LuotVong() => Luot.TatCa.Where(x => x.Projection == PhepChieu).ToList();

        public List<DateOnly> ODaGhi()
            => Bang.TatCa.Where(x => x.RunId != Guid.Empty).Select(x => x.PeriodEnd).Distinct().Order().ToList();

        public void Dispose()
        {
            _sp?.Dispose();
            Dem.Dispose();
        }
    }

    /// <summary>Ba lớp của phép chiếu phải lộ đúng cổng cho DI: thiếu một là phép chiếu rơi khỏi ghi, đối chiếu hoặc L3.</summary>
    [Theory]
    [InlineData(typeof(BoGhiVongQuay), typeof(IBoGhiO))]
    [InlineData(typeof(BoSoVongQuay), typeof(IBoSoO))]
    [InlineData(typeof(PhanDoiChieuDemVongQuay), typeof(IPhanDoiChieuDem))]
    public void REP003_lop_vong_quay_dang_ky_dung_cong(Type lop, Type cong)
    {
        Assert.True(typeof(ITransientDependency).IsAssignableFrom(lop));
        var expose = Assert.Single(lop.GetCustomAttributes(typeof(ExposeServicesAttribute), false).Cast<ExposeServicesAttribute>());
        Assert.Contains(cong, expose.ServiceTypes);
    }

    [Fact]
    public async Task D740_anh_ton_chua_xong_dem_nay__lan_vong_quay_cho__khong_luot_khong_moc()
    {
        using var m = new Moi();
        m.CoAnh(Th10(5));
        m.AnhTonXongDemNay(DemNay.AddDays(-1));      // mốc L1 của đêm trước

        await m.NhipAsync();

        Assert.Empty(m.LuotVong());
        Assert.Null(m.MocVong());
        Assert.Empty(m.Bang.TatCa);
    }

    /// <summary>TC-54 (iv): chỉ kỳ đã kết thúc; lần đầu đọc 30 ngày; mỗi đêm một lần.</summary>
    [Fact]
    public async Task D723_lan_dau__ghi_o_thieu_dong_cua_ky_da_ket_thuc__mot_lan_moi_dem()
    {
        using var m = new Moi();
        m.CoAnh(Th10(5), Th10(13));                  // 13/10 thuộc tuần đang chạy và tháng 10
        m.AnhTonXongDemNay();

        await m.NhipAsync();
        await m.NhipAsync();

        var run = Assert.Single(m.LuotVong());
        Assert.Equal(
            (RepRunLog.TenJob.Aggregate, RepRunStatus.Succeeded, Th10(11), Th10(11), 1),
            (run.JobName, run.Status, run.FromDate, run.ToDate, run.WindowsTotal));
        Assert.Equal([Th10(11)], m.ODaGhi());
        Assert.Equal((DateTime?)Vn(DemNay), m.MocVong()!.ReadThroughUtc);
    }

    [Fact]
    public async Task Khong_o_nao_phai_tinh__khong_tao_luot__moc_van_tien()
    {
        using var m = new Moi();
        m.CoAnh(Th10(5));
        m.DaCoDong(Th10(5), Th10(11));
        m.AnhTonXongDemNay();
        m.MocDemTruoc();

        await m.NhipAsync();

        Assert.Empty(m.LuotVong());
        Assert.Equal((DateTime?)Vn(DemNay), m.MocVong()!.ReadThroughUtc);
    }

    /// <summary>`REP-003-arch` §5.4: ngày ảnh tồn vừa ghi chạm kỳ đã có dòng ⇒ tính lại, kể cả lượt rebuild dở.</summary>
    [Theory]
    [InlineData(RepRunLog.TenJob.Aggregate)]
    [InlineData(RepRunLog.TenJob.Rebuild)]
    public async Task D723_anh_ton_vua_ghi_cham_ky_da_co_dong__tinh_lai(string job)
    {
        using var m = new Moi();
        m.CoAnh(Th10(5));
        m.DaCoDong(Th10(5), Th10(11));
        m.AnhTonXongDemNay();
        m.MocDemTruoc();
        m.LuotAnhTon(Th10(8), Th10(13), checkpoint: Th10(8), Vn(DemNay, 0), job);

        await m.NhipAsync();

        Assert.Equal([Th10(11)], m.ODaGhi());
    }

    /// <summary>Lượt ngoài cửa sổ đọc lại, lượt chưa commit ngày nào, lượt của phép chiếu khác: không chạm ô nào.</summary>
    [Fact]
    public async Task D723_luot_ngoai_cua_so_hoac_chua_ghi_hoac_phep_chieu_khac__khong_tinh_lai()
    {
        using var m = new Moi();
        m.CoAnh(Th10(5));
        m.DaCoDong(Th10(5), Th10(11));
        m.AnhTonXongDemNay();
        m.MocDemTruoc();
        m.LuotAnhTon(Th10(5), Th10(10), checkpoint: Th10(10), Vn(DemNay.AddDays(-5)));
        m.LuotAnhTon(Th10(5), Th10(10), checkpoint: null, Vn(DemNay, 0));
        m.LuotAnhTon(Th10(5), Th10(10), checkpoint: Th10(10), Vn(DemNay, 0), phepChieu: RepProjection.BanHang);

        await m.NhipAsync();

        Assert.Empty(m.LuotVong());
    }

    /// <summary>Chỉ tới `CheckpointDate`: phần chưa commit của lượt lỗi không tính.</summary>
    [Fact]
    public async Task D723_chi_tinh_toi_checkpoint_cua_luot_anh_ton()
    {
        using var m = new Moi();
        m.CoAnh(Th9(29), Th10(5));
        m.DaCoDong(Th9(28), Th10(4));
        m.DaCoDong(Th10(5), Th10(11));
        m.Bang.Them(new RptInventoryTurnover(
            Guid.NewGuid(), null, new KyVongQuay(LoaiKyVongQuay.Thang, Th9(1), Th9(30)),
            new DongVongQuay(Kho, "A", 1m, 1m, 1m, null, null, null, null, null, MovementClass.Unclassified, 1), Guid.Empty));
        m.AnhTonXongDemNay();
        m.MocDemTruoc();
        m.LuotAnhTon(Th10(1), Th10(13), checkpoint: Th10(2), Vn(DemNay, 0));

        await m.NhipAsync();

        // Ngày 01–02/10 chỉ chạm tuần 28/09–04/10; tuần 05–11 nằm sau checkpoint.
        Assert.Equal([Th10(4)], m.ODaGhi());
    }

    /// <summary>
    /// `REP-003-arch` §5.4: rebuild `TonKhoNgay` tháng 9 rồi chốt tháng 9 trong cùng ngày. Đêm sau tuần 28/09–04/10 còn mở nên
    /// phải tính lại từ những ngày ảnh tồn NAY đã chốt; ô 30/09 đã chốt thì bỏ, không `0011`.
    /// </summary>
    [Fact]
    public async Task D723_1_anh_ton_cua_ngay_nay_da_chot_van_lam_tuan_lan_sang_thang_mo_duoc_tinh_lai()
    {
        using var m = new Moi();
        m.CoAnh(Th9(29), Th9(30));
        m.DaCoDong(Th9(28), Th10(4));
        m.AnhTonXongDemNay();
        m.MocDemTruoc();
        // Lượt rebuild chỉ gồm ngày của tháng 9, tất cả đều thuộc kỳ đã chốt lúc làn chạy.
        m.LuotAnhTon(Th9(28), Th9(30), checkpoint: Th9(30), Vn(DemNay, 0));
        m.DaChot(Th9(1), Th9(30));

        await m.NhipAsync();

        Assert.Equal([Th10(4)], m.ODaGhi());
        var run = Assert.Single(m.LuotVong());
        Assert.Equal((RepRunStatus.Succeeded, Th10(4), Th10(4)), (run.Status, run.FromDate, run.ToDate));
        var boO = Assert.Single(m.Log.Dong, x => x.Muc == LogLevel.Information && x.Truong.ContainsKey("SoNgay"));
        Assert.Equal((object?)1, boO.Truong["SoNgay"]);
    }

    /// <summary>Giá vốn bán đổi (ô doanh thu vừa tổng hợp) ⇒ kỳ chứa ngày đó tính lại.</summary>
    [Theory]
    [InlineData(0, true)]
    [InlineData(-5, false)]
    public async Task D723_o_doanh_thu_vua_tong_hop_cham_ky(int tongHopCachDemNay, bool tinhLai)
    {
        using var m = new Moi();
        m.CoAnh(Th10(5));
        m.DaCoDong(Th10(5), Th10(11));
        m.AnhTonXongDemNay();
        m.MocDemTruoc();
        m.DoanhThu.Them(RptAggDailySales.TuTongHop(
            Guid.NewGuid(), new DongTongHopNgay(Th10(6), NguonBaoCao.DonHang, 1, 1, 1m, 1m, 0m, 1m, 0m, 0m, 0m, 0, 0, 0),
            Vn(DemNay.AddDays(tongHopCachDemNay), 0)));

        await m.NhipAsync();

        Assert.Equal(tinhLai ? [Th10(11)] : [], m.ODaGhi());
    }

    [Fact]
    public async Task D740_het_khung__khong_chay__Warning()
    {
        using var m = new Moi();
        m.CoAnh(Th10(5));
        m.AnhTonXongDemNay();

        await m.NhipAsync(hanKhung: Vn(DemNay));

        Assert.Empty(m.LuotVong());
        Assert.Null(m.MocVong());
        Assert.Single(m.Log.Dong, x => x.Muc == LogLevel.Warning);
    }

    [Fact]
    public async Task Khoa_lan_ban__bo_nhip__metric_lock_skipped__khong_luot()
    {
        using var m = new Moi();
        m.CoAnh(Th10(5));
        m.AnhTonXongDemNay();
        m.Redis.ChoGiu = false;

        await m.NhipAsync();

        Assert.Equal((1L, 0L), (m.Dem.BoNhip, m.Dem.HetHanKhoa));
        Assert.Equal(ReportingLockKeys.Aggregate(null, PhepChieu), m.Redis.KhoaCuoi);
        Assert.Empty(m.LuotVong());
        Assert.Null(m.MocVong());
    }

    /// <summary>Lượt không `Succeeded` ⇒ mốc đứng yên, đêm sau đọc lại đủ cửa sổ và ghi được.</summary>
    [Fact]
    public async Task Ghi_loi__luot_That_bai__moc_dung_yen__nhip_sau_thu_lai()
    {
        using var m = new Moi();
        m.CoAnh(Th10(5));
        m.AnhTonXongDemNay();
        m.Chen.KhiChen = () => throw new InvalidOperationException("chèn hỏng");

        await m.NhipAsync();

        Assert.Equal(RepRunStatus.Failed, Assert.Single(m.LuotVong()).Status);
        Assert.Null(m.MocVong()!.ReadThroughUtc);
        Assert.Equal(1L, m.Dem.Loi("vong-quay"));

        m.Chen.KhiChen = null;
        await m.NhipAsync();

        Assert.Equal([Th10(11)], m.ODaGhi());
        Assert.NotNull(m.MocVong()!.ReadThroughUtc);
    }

    /// <summary>Lỗi trước pha 1 ⇒ đúng một dòng `Failed` của ngày nhịp (`D-271`).</summary>
    [Fact]
    public async Task Loi_luc_lap_tap__dung_mot_dong_Failed__moc_dung_yen()
    {
        using var m = new Moi();
        m.CoAnh(Th10(5));
        m.AnhTonXongDemNay();
        m.CaiDat.KhiDoc = () => throw new InvalidOperationException("đọc setting hỏng");

        await m.NhipAsync();

        var run = Assert.Single(m.LuotVong());
        Assert.Equal((RepRunStatus.Failed, DemNay, DemNay), (run.Status, run.FromDate, run.ToDate));
        Assert.Null(m.MocVong()!.ReadThroughUtc);
        Assert.Equal(1L, m.Dem.Loi("vong-quay"));
    }
}
