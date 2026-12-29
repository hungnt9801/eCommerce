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
/// `D-737`, `REP-003-AQ7`, `REP-003-arch` §3.2 (lát 4b): metric khoá của khung lượt chạy và worker rebuild. Mức và trường log khi hết
/// hạn khoá: `rep-003` §13, `D-579` (3), `D-732` (`REP-003-Q26`, `Q27`, TC-47 (ii) phần khoá giả). BR-REP-003-014.
/// </summary>
public class LanL1MetricKhoaTests
{
    private static readonly DateTime Luc = new(2026, 12, 29, 3, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Ngay = new(2026, 12, 1);

    /// <summary>Tên khoá dòng lượt mà khoá PostgreSQL thật gắn vào lỗi (`rep-003` §13: `report:pg:*`).</summary>
    private const string KhoaDong = "report:pg:dong-luot";

    private static BusinessException KhoaBan()
        => new BusinessException(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa).WithData("khoa", KhoaDong);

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

    private sealed class GomLog : ILoggerProvider, ILogger
    {
        private readonly ConcurrentQueue<(LogLevel Muc, Dictionary<string, object?> Truong)> _dong = new();

        public IEnumerable<Dictionary<string, object?>> Loi => _dong.Where(x => x.Muc == LogLevel.Error).Select(x => x.Truong);

        public IEnumerable<Dictionary<string, object?>> CanhBaoCoKhoa
            => _dong.Where(x => x.Muc == LogLevel.Warning && x.Truong.ContainsKey("LockKey")).Select(x => x.Truong);

        public ILogger CreateLogger(string categoryName) => this;

        public void Dispose()
        {
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (state is IEnumerable<KeyValuePair<string, object?>> kv)
            {
                _dong.Enqueue((logLevel, kv.ToDictionary(x => x.Key, x => x.Value)));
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
        // Nhánh `0015` không có khoá nào để nêu.
        Assert.Equal(dongKhongConQueued ? null : KhoaDong, Assert.Single(k.Log.CanhBaoCoKhoa)["LockKey"]);
    }

    /// <summary>
    /// Lỗi không phải khoá ở pha 2 không được cộng `lock_timeout_total`, và vẫn `Error` cho cả lượt của làn (TC-47 (ii), Q26 (iii)).
    /// </summary>
    [Theory]
    [InlineData(RepRunLog.TenJob.Rebuild)]
    [InlineData(RepRunLog.TenJob.Aggregate)]
    public async Task Pha_2_loi_thuong__log_so_cua_so_da_commit_tren_tong__khong_lock_timeout(string job)
    {
        using var k = new Khung();
        var run = Luot(job, soNgay: 3);
        k.Repo.Them(run);

        await k.ChayAsync(run, new BoGhiGia(ngay => ngay == Ngay ? 1 : throw new InvalidOperationException("hỏng")));

        var loi = Assert.Single(k.Log.Loi);
        Assert.Equal(((object?)1, (object?)3), (loi["Done"], loi["Total"]));
        Assert.Equal((object?)nameof(InvalidOperationException), loi["LastErrorCode"]);
        Assert.Equal((0L, 0L), (k.Dem.HetHanKhoa, k.Dem.BoNhip));
    }

    // ═════════════════════════ Hết hạn khoá: mức và trường log (`REP-003-Q26`, `Q27`) ═════════════════════════

    /// <summary>
    /// `D-579` (3): L1/L2 dừng ở pha 2 vì hết hạn khoá là bỏ nhịp ⇒ `Warning`, dù lượt kết thúc `Failed` hay `PartiallySucceeded`.
    /// </summary>
    [Theory]
    [InlineData(1, RepRunStatus.Failed)]
    [InlineData(2, RepRunStatus.PartiallySucceeded)]
    public async Task Q26_Aggregate_pha_2_het_han_khoa__0_Error__mot_Warning_co_LockKey(int ngayHong, RepRunStatus trangThai)
    {
        using var k = new Khung();
        var run = Luot(RepRunLog.TenJob.Aggregate, soNgay: ngayHong);
        k.Repo.Them(run);
        // Lần xin 1 là pha 1, lần `1 + n` là ngày thứ n. Chỉ ném một lần nên pha 3 vẫn giành được khoá.
        k.Khoa.KhiXin = lan =>
        {
            if (lan == 1 + ngayHong)
            {
                throw KhoaBan();
            }
        };

        await k.ChayAsync(run, new BoGhiGia());

        Assert.Equal(trangThai, run.Status);
        Assert.Empty(k.Log.Loi);
        var canhBao = Assert.Single(k.Log.CanhBaoCoKhoa);
        Assert.Equal(
            ((object?)KhoaDong, (object?)run.Id, (object?)Ngay.AddDays(ngayHong - 1)),
            (canhBao["LockKey"], canhBao["RunId"], canhBao["Ngay"]));
    }

    [Fact]
    public async Task Q26_Rebuild_pha_2_het_han_khoa__mot_Error_co_LockKey_va_LastErrorCode()
    {
        using var k = new Khung();
        var run = Luot(RepRunLog.TenJob.Rebuild);
        k.Repo.Them(run);
        k.Khoa.KhiXin = lan =>
        {
            if (lan == 2)
            {
                throw KhoaBan();
            }
        };

        await k.ChayAsync(run, new BoGhiGia());

        var loi = Assert.Single(k.Log.Loi);
        Assert.Equal(
            ((object?)KhoaDong, (object?)eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa, (object?)run.Id),
            (loi["LockKey"], loi["LastErrorCode"], loi["RunId"]));
        Assert.Empty(k.Log.CanhBaoCoKhoa);
    }

    /// <summary>`D-732`: không ghi được trạng thái cuối là `Error` cho mọi loại lượt; dòng để `Running`.</summary>
    [Theory]
    [InlineData(RepRunLog.TenJob.Aggregate)]
    [InlineData(RepRunLog.TenJob.Rebuild)]
    public async Task Q27_pha_3_het_han_khoa__tra_null__dong_Running__mot_Error_co_LockKey(string job)
    {
        using var k = new Khung();
        var run = Luot(job);
        k.Repo.Them(run);
        k.Khoa.KhiXin = lan =>
        {
            if (lan == 3)
            {
                throw KhoaBan();
            }
        };

        Assert.Null(await k.ChayAsync(run, new BoGhiGia()));

        Assert.Equal((RepRunStatus.Running, 1), (run.Status, run.WindowsDone));
        var loi = Assert.Single(k.Log.Loi);
        Assert.Equal(((object?)KhoaDong, (object?)run.Id), (loi["LockKey"], loi["RunId"]));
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
        RepRunLog run, bool congTac, DemMetric dem, IKhoaBaoCao khoaDong, KhoaBaoCaoGia redis, ILoggerProvider nhatKy)
    {
        var repo = new RepoBaoCaoGia<RepRunLog>();
        repo.Them(run);

        var services = new ServiceCollection();
        services.AddLogging(x => x.AddProvider(nhatKy));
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

        var nhatKy = new GomLog();

        await ChayRebuildAsync(run, congTac: false, dem, khoa, new KhoaBaoCaoGia(), nhatKy);

        // `Running` chỉ có khi worker đã đi tới khoá dòng: vế `0` không xanh vì worker dừng sớm.
        Assert.Equal(dongKhongConQueued ? RepRunStatus.Running : RepRunStatus.Queued, run.Status);
        Assert.Equal(mong, dem.BoNhip);
        Assert.Equal(dongKhongConQueued ? [] : [KhoaDong], nhatKy.CanhBaoCoKhoa.Select(x => x["LockKey"]));
    }

    [Fact]
    public async Task Khoa_report_rebuild_ban__dem_1__dong_van_Queued()
    {
        using var dem = new DemMetric(new eCommerceMetrics());
        var run = Luot();

        var nhatKy = new GomLog();

        await ChayRebuildAsync(run, congTac: true, dem, new KhoaDongGia(), new KhoaBaoCaoGia { ChoGiu = false }, nhatKy);

        Assert.Equal((1L, RepRunStatus.Queued), (dem.BoNhip, run.Status));
        Assert.Equal(
            (object?)ReportingLockKeys.Rebuild(run.TenantId, run.Projection), Assert.Single(nhatKy.CanhBaoCoKhoa)["LockKey"]);
    }
}
