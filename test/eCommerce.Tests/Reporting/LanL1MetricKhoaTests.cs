using System.Collections.Concurrent;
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

/// <summary>
/// `D-737`, `REP-003-AQ7`, `REP-003-arch` §3.2 (lát 4b): metric khoá của khung lượt chạy và worker rebuild. BR-REP-003-014.
/// </summary>
public class LanL1MetricKhoaTests
{
    private static readonly DateTime Luc = new(2026, 12, 29, 3, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Ngay = new(2026, 12, 1);

    private static BusinessException KhoaBan() => new(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa);

    private sealed class BoGhiGia(Func<DateOnly, long>? ghi = null) : IBoGhiO
    {
        public RepProjection Projection => RepProjection.TonKhoNgay;

        public Task<long> GhiNgayAsync(DateOnly ngay, IReadOnlyList<KyDaChot> kyChot, Guid runId, CancellationToken ct)
            => Task.FromResult(ghi?.Invoke(ngay) ?? 1L);
    }

    private sealed class KhoaDongGia : IKhoaBaoCao
    {
        public Action<int>? KhiXin { get; set; }

        private int _lan;

        public Task GiuOAsync(RepProjection projection, DateOnly ngay, CancellationToken ct = default) => Task.CompletedTask;

        public Task GiuDongLuotAsync(Guid runId, int hanGiay, CancellationToken ct = default)
        {
            KhiXin?.Invoke(++_lan);
            return Task.CompletedTask;
        }
    }

    private sealed class GomLog : ILogger
    {
        public ConcurrentQueue<Dictionary<string, object?>> Loi { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Error && state is IEnumerable<KeyValuePair<string, object?>> kv)
            {
                Loi.Enqueue(kv.ToDictionary(x => x.Key, x => x.Value));
            }
        }
    }

    private static RepRunLog Luot(string job = RepRunLog.TenJob.Rebuild, int soNgay = 1)
        => new(Guid.NewGuid(), job, RepProjection.TonKhoNgay, Ngay, Ngay.AddDays(soNgay - 1), soNgay,
            "Tính lại để kiểm khoá", null, $"khoa-{Guid.NewGuid()}");

    private sealed class Khung : IDisposable
    {
        public RepoBaoCaoGia<RepRunLog> Repo { get; } = new();
        public UowManagerLoy Uow { get; } = new();
        public KhoaDongGia Khoa { get; } = new();
        public DemMetric Dem { get; } = new(new eCommerceMetrics());
        public GomLog Log { get; } = new();

        public Task<DateTime?> ChayAsync(RepRunLog run, IBoGhiO boGhi, bool luotMoi = false)
        {
            var khung = new KhungLuotChay(
                Repo, Uow, new DongHoBaoCaoGia(Luc), Dem.Metrics, new CongKyChotGia(new RepoBaoCaoGia<RepPeriodClose>()),
                [boGhi], Khoa, Options.Create(new ReportingOptions()));
            var ngay = Enumerable.Range(0, run.WindowsTotal).Select(run.FromDate.AddDays).ToList();

            return khung.ChayAsync(run, ngay, "test", Log, luotMoi);
        }

        public void Dispose() => Dem.Dispose();
    }

    /// <summary>`D-737` ⑥.</summary>
    [Theory]
    [InlineData(false, 1L)]
    [InlineData(true, 0L)]
    public async Task D737_pha_1__khoa_ban_dem_1__dong_khong_con_Queued_dem_0(bool dongKhongConQueued, long mong)
    {
        using var k = new Khung();
        var run = Luot();
        k.Repo.Them(run);

        if (dongKhongConQueued)
        {
            run.BatDau(Luc, "may-khac");
        }
        else
        {
            k.Khoa.KhiXin = _ => throw KhoaBan();
        }

        Assert.Null(await k.ChayAsync(run, new BoGhiGia()));
        Assert.Equal((mong, 0L), (k.Dem.BoNhip, k.Dem.HetHanKhoa));
    }

    /// <summary>Lỗi không phải khoá ở pha 2 không được cộng `lock_timeout_total`.</summary>
    [Fact]
    public async Task Pha_2_loi_thuong__log_so_cua_so_da_commit_tren_tong__khong_lock_timeout()
    {
        using var k = new Khung();
        var run = Luot(soNgay: 3);
        k.Repo.Them(run);

        await k.ChayAsync(run, new BoGhiGia(ngay => ngay == Ngay ? 1 : throw new InvalidOperationException("hỏng")));

        var loi = Assert.Single(k.Log.Loi);
        Assert.Equal(((object?)1, (object?)3), (loi["Done"], loi["Total"]));
        Assert.Equal((0L, 0L), (k.Dem.HetHanKhoa, k.Dem.BoNhip));
    }

    [Fact]
    public async Task Luot_moi__pha_1_chen_dong_Running_trong_cung_UoW()
    {
        using var k = new Khung();
        var run = Luot(RepRunLog.TenJob.Aggregate);
        var lucCommit = new List<(int SoDong, RepRunStatus TrangThai)>();
        k.Khoa.KhiXin = lan =>
        {
            if (lan == 1)
            {
                k.Uow.Current!.OnCompleted(() =>
                {
                    lucCommit.Add((k.Repo.TatCa.Count, run.Status));
                    return Task.CompletedTask;
                });
            }
        };

        await k.ChayAsync(run, new BoGhiGia(), luotMoi: true);

        Assert.Equal([(1, RepRunStatus.Running)], lucCommit);
        Assert.Equal((1, RepRunStatus.Succeeded, 1), (k.Repo.SoLanChen, run.Status, run.AttemptNo));
    }

    // ═════════════════════════ Worker rebuild ═════════════════════════

    private sealed class WorkerGia(AbpAsyncTimer timer, IServiceScopeFactory factory) : ReportRebuildWorker(timer, factory)
    {
        public Task ChayAsync(PeriodicBackgroundWorkerContext context) => DoWorkAsync(context);
    }

    private static async Task ChayRebuildAsync(
        RepRunLog run, bool congTac, DemMetric dem, IKhoaBaoCao khoaDong, KhoaBaoCaoGia redis)
    {
        var repo = new RepoBaoCaoGia<RepRunLog>();
        repo.Them(run);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOptions();
        services.Configure<ReportingOptions>(x => x.BaoCaoTonKhoKenh = congTac);
        services.AddSingleton(typeof(IDataFilter<>), typeof(DataFilter<>));
        services.AddSingleton<IDataFilter, DataFilter>();
        services.AddSingleton<IRepository<RepRunLog, Guid>>(repo);
        services.AddSingleton<ICurrentTenant>(new TenantBaoCaoGia());
        services.AddSingleton<IClock>(new DongHoBaoCaoGia(Luc));
        services.AddSingleton<IAbpDistributedLock>(redis);
        services.AddSingleton(dem.Metrics);
        services.AddSingleton<IUnitOfWorkManager>(new UowManagerLoy());
        services.AddSingleton(khoaDong);

        var sp = services.BuildServiceProvider();
        var worker = new WorkerGia(new AbpAsyncTimer(), sp.GetRequiredService<IServiceScopeFactory>())
        {
            LazyServiceProvider = new AbpLazyServiceProvider(sp)
        };

        await worker.ChayAsync(new PeriodicBackgroundWorkerContext(sp));
    }

    /// <summary>`REP-003-AQ7`: nhánh công tắc tắt (`D-738`).</summary>
    [Theory]
    [InlineData(false, 1L)]
    [InlineData(true, 0L)]
    public async Task D738__khoa_dong_ban_dem_1__dong_khong_con_Queued_dem_0(bool dongKhongConQueued, long mong)
    {
        using var dem = new DemMetric(new eCommerceMetrics());
        var run = Luot();
        var khoa = new KhoaDongGia
        {
            KhiXin = _ =>
            {
                if (!dongKhongConQueued)
                {
                    throw KhoaBan();
                }

                run.BatDau(Luc, "may-khac");   // bên khác nhận lượt giữa lúc liệt kê và lúc khoá dòng
            }
        };

        await ChayRebuildAsync(run, congTac: false, dem, khoa, new KhoaBaoCaoGia());

        // `Running` chỉ có khi worker đã đi tới khoá dòng: vế `0` không xanh vì worker dừng sớm.
        Assert.Equal(dongKhongConQueued ? RepRunStatus.Running : RepRunStatus.Queued, run.Status);
        Assert.Equal(mong, dem.BoNhip);
    }

    [Fact]
    public async Task Khoa_report_rebuild_ban__dem_1__dong_van_Queued()
    {
        using var dem = new DemMetric(new eCommerceMetrics());
        var run = Luot();

        await ChayRebuildAsync(run, congTac: true, dem, new KhoaDongGia(), new KhoaBaoCaoGia { ChoGiu = false });

        Assert.Equal((1L, RepRunStatus.Queued), (dem.BoNhip, run.Status));
    }
}
