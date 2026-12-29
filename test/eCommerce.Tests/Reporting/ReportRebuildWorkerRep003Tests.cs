using System.Collections.Concurrent;
using System.Reflection;
using eCommerce.Kernel.Observability;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Reporting;
using eCommerce.Tests.Reporting.HaTang;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.Tests.Reporting;

/// <summary>`rep-003` §3 R9 và công tắc `REP-003-arch` §10 trên `ReportRebuildWorker.DoWorkAsync` thật.</summary>
public class ReportRebuildWorkerRep003Tests
{
    private static readonly DateTime Luc = new(2026, 12, 29, 3, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Ngay = new(2026, 12, 1);

    private sealed class WorkerGia(AbpAsyncTimer timer, IServiceScopeFactory factory) : ReportRebuildWorker(timer, factory)
    {
        public Task ChayAsync(PeriodicBackgroundWorkerContext context) => DoWorkAsync(context);
    }

    private sealed class BoGhiGia(RepProjection phepChieu) : IBoGhiO
    {
        public List<DateOnly> CacNgay { get; } = [];

        public int SoLanGhi => CacNgay.Count;

        public RepProjection Projection => phepChieu;

        public Task<long> GhiNgayAsync(DateOnly ngay, IReadOnlyList<KyDaChot> kyChot, Guid runId, CancellationToken ct)
        {
            CacNgay.Add(ngay);
            return Task.FromResult(1L);
        }
    }

    private sealed class KhoaDongGia : IKhoaBaoCao
    {
        public Task GiuOAsync(RepProjection projection, DateOnly ngay, CancellationToken ct = default) => Task.CompletedTask;

        public Task GiuDongLuotAsync(Guid runId, int hanGiay, CancellationToken ct = default) => Task.CompletedTask;
    }

    /// <summary>Khoá dòng lượt đang có người giữ: hết hạn chờ ⇒ `Lock:0001`. Ghi lại hạn chờ được xin.</summary>
    private sealed class KhoaDongBan : IKhoaBaoCao
    {
        public List<int> HanDaXin { get; } = [];

        public Task GiuOAsync(RepProjection projection, DateOnly ngay, CancellationToken ct = default) => Task.CompletedTask;

        public Task GiuDongLuotAsync(Guid runId, int hanGiay, CancellationToken ct = default)
        {
            HanDaXin.Add(hanGiay);
            throw new BusinessException(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa);
        }
    }

    /// <summary>Mức và nội dung mọi dòng log worker ghi.</summary>
    private sealed class GomMucLog : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<(LogLevel Muc, string Noi)> Dong { get; } = new();

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Dong.Enqueue((logLevel, formatter(state, exception)));

        public void Dispose()
        {
        }
    }

    private static RepRunLog Luot(RepProjection phepChieu, int soNgay = 1)
        => new(Guid.NewGuid(), RepRunLog.TenJob.Rebuild, phepChieu, Ngay, Ngay.AddDays(soNgay - 1), soNgay,
            "Tính lại để kiểm worker", null, $"khoa-worker-{phepChieu}");

    private static async Task<(RepRunLog Run, BoGhiGia BoGhi, IReadOnlyDictionary<string, long> Gauge)> ChayAsync(
        RepProjection phepChieu, bool congTac = true, int soNgay = 1)
    {
        var run = Luot(phepChieu, soNgay);
        var boGhi = new BoGhiGia(phepChieu);
        var gauge = await ChayWorkerAsync(congTac, [run], [boGhi]);

        return (run, boGhi, gauge);
    }

    private static async Task<IReadOnlyDictionary<string, long>> ChayWorkerAsync(
        bool congTac, IReadOnlyList<RepRunLog> cacLuot, IReadOnlyList<BoGhiGia> cacBoGhi, IKhoaBaoCao? khoaDong = null,
        ILoggerProvider? nhatKy = null)
    {
        var luot = new RepoBaoCaoGia<RepRunLog>();

        foreach (var x in cacLuot)
        {
            luot.Them(x);
        }

        var metrics = new eCommerceMetrics();
        var uow = new UowManagerLoy();

        var services = new ServiceCollection();
        services.AddLogging(x =>
        {
            if (nhatKy is not null)
            {
                x.AddProvider(nhatKy);
            }
        });
        services.AddOptions();
        services.Configure<ReportingOptions>(x => x.BaoCaoTonKhoKenh = congTac);
        services.AddSingleton(typeof(IDataFilter<>), typeof(DataFilter<>));
        services.AddSingleton<IDataFilter, DataFilter>();
        services.AddSingleton<IRepository<RepRunLog, Guid>>(luot);
        services.AddSingleton<IRepository<RptWatermark, Guid>>(new RepoBaoCaoGia<RptWatermark>());
        services.AddSingleton<ICurrentTenant>(new TenantBaoCaoGia());
        services.AddSingleton<IClock>(new DongHoBaoCaoGia(Luc));
        services.AddSingleton<IAbpDistributedLock>(new KhoaBaoCaoGia());
        services.AddSingleton(metrics);
        services.AddSingleton<IUnitOfWorkManager>(uow);
        services.AddSingleton<ICongKyChot>(new CongKyChotGia(new RepoBaoCaoGia<RepPeriodClose>()));
        services.AddSingleton(khoaDong ?? new KhoaDongGia());
        foreach (var boGhi in cacBoGhi)
        {
            services.AddSingleton<IBoGhiO>(boGhi);
        }

        services.AddTransient<KhungLuotChay>();

        var sp = services.BuildServiceProvider();
        var worker = new WorkerGia(new AbpAsyncTimer(), sp.GetRequiredService<IServiceScopeFactory>())
        {
            LazyServiceProvider = new AbpLazyServiceProvider(sp)
        };

        await worker.ChayAsync(new PeriodicBackgroundWorkerContext(sp));

        return (ConcurrentDictionary<string, long>)typeof(eCommerceMetrics)
            .GetField("_reportingWatermarkLag", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(metrics)!;
    }

    [Theory]
    [InlineData(RepProjection.TonKhoNgay)]
    [InlineData(RepProjection.VongQuay)]
    [InlineData(RepProjection.HieuSuatKenh)]
    public async Task R9_rebuild_REP003_chay_xong_va_khong_dat_gauge_tu_moc_cua_REP002(RepProjection p)
    {
        var (run, boGhi, gauge) = await ChayAsync(p);

        Assert.Equal((RepRunStatus.Succeeded, 1), (run.Status, boGhi.SoLanGhi));
        Assert.Empty(gauge);
    }

    /// <summary>`rep-003` §13, BR-REP-003-014: log của khung lượt chạy cũng nằm trong scope của nhịp.</summary>
    [Fact]
    public async Task Log_cua_nhip_nam_trong_scope_CorrelationId_va_JobName__moi_nhip_mot_ma()
    {
        var cacMa = new List<string>();

        for (var nhip = 0; nhip < 2; nhip++)
        {
            var run = Luot(RepProjection.TonKhoNgay);
            var nhatKy = new GomLogPhamVi();

            await ChayWorkerAsync(congTac: true, [run], [new BoGhiGia(RepProjection.TonKhoNgay)], nhatKy: nhatKy);

            var dong = nhatKy.Dong.ToList();
            cacMa.Add(GomLogPhamVi.KiemMotNhip(dong, nameof(ReportRebuildWorker)));
            Assert.Contains(dong, x => x.Noi.Contains($"lượt {run.Id} XONG", StringComparison.Ordinal));
        }

        Assert.NotEqual(cacMa[0], cacMa[1]);
    }

    [Fact]
    public async Task R9_rebuild_BanHang_van_dat_gauge()
    {
        var (run, _, gauge) = await ChayAsync(RepProjection.BanHang);

        Assert.Equal(RepRunStatus.Succeeded, run.Status);
        Assert.Equal(["ban-hang"], gauge.Keys);
    }

    [Fact]
    public async Task Cong_tac_tat__luot_REP003_da_xep_hang_khong_chay__Failed_0013()
    {
        var (run, boGhi, _) = await ChayAsync(RepProjection.TonKhoNgay, congTac: false);

        Assert.Equal(
            (RepRunStatus.Failed, (string?)ReportingErrorCodes.KhongHoTroRebuild, 0),
            (run.Status, run.LastErrorCode, boGhi.SoLanGhi));
    }

    [Fact]
    public async Task Cong_tac_tat__luot_da_co_checkpoint__PartiallySucceeded_0013__giu_checkpoint()
    {
        var run = Luot(RepProjection.TonKhoNgay, soNgay: 3);
        run.BatDau(Luc, "may-cu");
        run.GhiCuaSo(Ngay, 5);
        run.MotPhan("loi-gia");
        run.YeuCauChayLai();
        var boGhi = new BoGhiGia(RepProjection.TonKhoNgay);

        await ChayWorkerAsync(congTac: false, [run], [boGhi]);

        Assert.Equal(
            (RepRunStatus.PartiallySucceeded, (string?)ReportingErrorCodes.KhongHoTroRebuild, 1, (DateOnly?)Ngay, 0),
            (run.Status, run.LastErrorCode, run.WindowsDone, run.CheckpointDate, boGhi.SoLanGhi));
    }

    /// <summary>`REP-003-arch` §10: hết hạn `ChoKhoaGhiGiay` thì không ghi gì, chỉ log `Warning`, nhịp sau thử lại.</summary>
    [Fact]
    public async Task Cong_tac_tat__khoa_dong_dang_ban__giu_Queued_va_chi_Warning()
    {
        var run = Luot(RepProjection.TonKhoNgay);
        var khoa = new KhoaDongBan();
        var nhatKy = new GomMucLog();

        await ChayWorkerAsync(congTac: false, [run], [new BoGhiGia(RepProjection.TonKhoNgay)], khoa, nhatKy);

        Assert.Equal((RepRunStatus.Queued, 0, (string?)null), (run.Status, run.AttemptNo, run.LastErrorCode));
        Assert.Equal([new ReportingOptions().ChoKhoaGhiGiay], khoa.HanDaXin);
        // Lọc theo `runId`: worker giả này không đăng ký bước dọn lượt chết nên có sẵn một dòng `Error` của bước đó.
        Assert.Equal([LogLevel.Warning], nhatKy.Dong.Where(x => x.Noi.Contains(run.Id.ToString())).Select(x => x.Muc));
    }

    [Fact]
    public async Task Cong_tac_tat__luot_BanHang_van_chay()
    {
        var (run, _, _) = await ChayAsync(RepProjection.BanHang, congTac: false);

        Assert.Equal(RepRunStatus.Succeeded, run.Status);
    }

    /// <summary>TC-46 (i)(vi): ba ngày ⇒ ba cửa sổ, đúng ngày, đúng bộ ghi của phép chiếu; bộ ghi doanh thu không bị gọi.</summary>
    [Theory]
    [InlineData(RepProjection.TonKhoNgay)]
    [InlineData(RepProjection.VongQuay)]
    [InlineData(RepProjection.HieuSuatKenh)]
    public async Task TC46_vi_rebuild_ba_ngay__ba_cua_so_dung_bo_ghi_va_Succeeded(RepProjection p)
    {
        var run = Luot(p, soNgay: 3);
        var banHang = new BoGhiGia(RepProjection.BanHang);
        var dung = new BoGhiGia(p);

        await ChayWorkerAsync(congTac: true, [run], [banHang, dung]);

        Assert.Equal((RepRunStatus.Succeeded, 3), (run.Status, run.WindowsDone));
        Assert.Equal([Ngay, Ngay.AddDays(1), Ngay.AddDays(2)], dung.CacNgay);
        Assert.Empty(banHang.CacNgay);
    }

    /// <summary>Lượt `REP-003` bị công tắc kết thúc không được chặn lượt khác xếp sau nó trong cùng nhịp.</summary>
    [Fact]
    public async Task Cong_tac_tat__luot_REP003_dung_truoc_khong_chan_luot_BanHang()
    {
        var rep003 = Luot(RepProjection.TonKhoNgay);
        var rep002 = Luot(RepProjection.BanHang);

        await ChayWorkerAsync(
            congTac: false, [rep003, rep002], [new BoGhiGia(RepProjection.TonKhoNgay), new BoGhiGia(RepProjection.BanHang)]);

        Assert.Equal(
            (RepRunStatus.Failed, (string?)ReportingErrorCodes.KhongHoTroRebuild, RepRunStatus.Succeeded),
            (rep003.Status, rep003.LastErrorCode, rep002.Status));
    }
}
