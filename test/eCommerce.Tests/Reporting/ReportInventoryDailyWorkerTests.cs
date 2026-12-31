using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using System.Reflection;
using eCommerce.Inventory.Reporting;
using eCommerce.Kernel.Observability;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Reporting;
using eCommerce.Tests.Reporting.HaTang;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;

namespace eCommerce.Tests.Reporting;

/// <summary>Đếm số đo của ĐÚNG một thể hiện metric: listener theo tên sẽ nghe cả ca chạy song song.</summary>
internal sealed class DemMetric : IDisposable
{
    private readonly MeterListener _nghe = new();

    public ConcurrentQueue<(Instrument Cai, long GiaTri, string The)> Do { get; } = new();

    public DemMetric(eCommerceMetrics metrics)
    {
        Instrument[] can = [metrics.LockSkipped, metrics.LockTimeout, metrics.ReportingProjectionFailed];

        _nghe.InstrumentPublished = (x, l) =>
        {
            if (can.Any(c => ReferenceEquals(c, x)))
            {
                l.EnableMeasurementEvents(x);
            }
        };
        _nghe.SetMeasurementEventCallback<long>((cai, giaTri, the, _) =>
            Do.Enqueue((cai, giaTri, string.Join(",", the.ToArray().Select(t => $"{t.Key}={t.Value}").Order()))));
        _nghe.Start();
        Metrics = metrics;
    }

    public eCommerceMetrics Metrics { get; }

    public long BoNhip => Tong(Metrics.LockSkipped, "module=reporting");

    public long HetHanKhoa => Tong(Metrics.LockTimeout, "module=reporting");

    public long Loi(string phepChieu) => Tong(Metrics.ReportingProjectionFailed, $"projection={phepChieu},reason=error");

    private long Tong(Instrument cai, string the)
    {
        var cua = Do.Where(x => ReferenceEquals(x.Cai, cai)).ToList();
        Assert.All(cua, x => Assert.Equal(the, x.The));

        return cua.Sum(x => x.GiaTri);
    }

    public void Dispose() => _nghe.Dispose();
}

/// <summary>Làn L1 (`REP-003-arch` §5.3, lát 4b) trên `ReportInventoryDailyWorker.DoWorkAsync` thật, đồng hồ giả. BR-REP-003-014.</summary>
public class ReportInventoryDailyWorkerTests
{
    private const RepProjection PhepChieu = RepProjection.TonKhoNgay;
    private static readonly Guid T1 = Guid.Parse("11111111-0000-0000-0000-000000000001");
    private static readonly Guid Kho = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");

    /// <summary>Giờ Việt Nam của tháng 12/2026, trả về UTC.</summary>
    private static DateTime Vn(int ngay, int gio, int phut, int giay = 0)
        => new DateTime(2026, 12, ngay, gio, phut, giay, DateTimeKind.Utc).AddHours(-7);

    private static DateOnly D(int ngay) => new(2026, 12, ngay);

    private static BusinessException KhoaBan(string khoa = "report:pg:dong-luot")
        => new BusinessException(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa).WithData("khoa", khoa);

    // ═════════════════════════ Đồ giả ═════════════════════════

    private sealed class WorkerGia(AbpAsyncTimer timer, IServiceScopeFactory factory, Func<IReadOnlyList<Guid?>> tenant)
        : ReportInventoryDailyWorker(timer, factory)
    {
        protected override Task<IReadOnlyList<Guid?>> LietKeTenantAsync(IServiceProvider goc) => Task.FromResult(tenant());

        public Task ChayAsync(PeriodicBackgroundWorkerContext context) => DoWorkAsync(context);
    }

    private sealed class BoGhiGia(TenantBaoCaoGia tenant, RepProjection phepChieu = PhepChieu) : IBoGhiO
    {
        public List<(Guid? Tenant, DateOnly Ngay)> DaGoi { get; } = [];

        public Func<DateOnly, long> Ghi { get; set; } = _ => 1;

        public RepProjection Projection => phepChieu;

        public Task<long> GhiNgayAsync(DateOnly ngay, IReadOnlyList<KyDaChot> kyChot, Guid runId, CancellationToken ct)
        {
            DaGoi.Add((tenant.Id, ngay));
            return Task.FromResult(Ghi(ngay));
        }
    }

    private sealed class SoCaiGia(TenantBaoCaoGia tenant) : IStockLedgerReportReader
    {
        public List<(DateTime GhiUtc, DateTime XayRaUtc)> ButToan { get; } = [];

        public List<(Guid? Tenant, DateTime TuUtc)> DaHoi { get; } = [];

        public Action? KhiHoi { get; set; }

        public Task<DateTime?> GetEarliestOccurredAsync(
            DateTime recordedFromUtc, DateTime? occurredBeforeUtc = null, CancellationToken ct = default)
        {
            Assert.Equal(DateTimeKind.Utc, recordedFromUtc.Kind);
            DaHoi.Add((tenant.Id, recordedFromUtc));
            KhiHoi?.Invoke();

            return Task.FromResult(ButToan.Where(x => x.GhiUtc >= recordedFromUtc).Select(x => (DateTime?)x.XayRaUtc).Min());
        }

        public Task<IReadOnlyList<StockBalanceDto>> GetBalancesAsync(DateTime beforeUtc, CancellationToken ct = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<StockMovementTotalDto>> GetMovementTotalsAsync(
            DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class KhoaPgGia : IKhoaBaoCao
    {
        public Action<Guid>? KhiXinDong { get; set; }

        public Task GiuOAsync(RepProjection projection, DateOnly ngay, CancellationToken ct = default) => Task.CompletedTask;

        public Task GiuDongLuotAsync(Guid runId, int hanGiay, CancellationToken ct = default)
        {
            KhiXinDong?.Invoke(runId);
            return Task.CompletedTask;
        }
    }

    private sealed class KhoaRedisGia : IAbpDistributedLock
    {
        /// <summary>`true` ⇒ khoá đang có người giữ; ném ⇒ Redis lỗi.</summary>
        public Func<string, bool> Ban { get; set; } = _ => false;

        public Task<IAbpDistributedLockHandle?> TryAcquireAsync(
            string name, TimeSpan timeout, CancellationToken cancellationToken = default)
            => Task.FromResult<IAbpDistributedLockHandle?>(Ban(name) ? null : new Giu());

        private sealed class Giu : IAbpDistributedLockHandle
        {
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }

    private sealed class GomLog : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<(LogLevel Muc, string Noi, Dictionary<string, object?> Truong)> Dong { get; } = new();

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
            => Dong.Enqueue((logLevel, formatter(state, exception),
                state is IEnumerable<KeyValuePair<string, object?>> kv ? kv.ToDictionary(x => x.Key, x => x.Value) : []));

        public void Dispose()
        {
        }
    }

    private sealed class Moi : IDisposable
    {
        private WorkerGia? _worker;
        private ServiceProvider? _sp;

        public Moi(params Guid?[] tenant)
        {
            CacTenant = tenant.Length == 0 ? [null] : tenant;
            BoGhi = new BoGhiGia(Tenant);
            BoGhiVong = new BoGhiGia(Tenant, RepProjection.VongQuay);
            SoCai = new SoCaiGia(Tenant);
            Cong = new CongKyChotGia(KyChot);
            Dem = new DemMetric(new eCommerceMetrics());
        }

        public IReadOnlyList<Guid?> CacTenant { get; }
        public int SoLanLietKe { get; private set; }
        public bool CongTac { get; set; } = true;
        public DongHoBaoCaoGia DongHo { get; } = new(Vn(20, 1, 0));
        public TenantBaoCaoGia Tenant { get; } = new();
        public RepoBaoCaoGia<RptLaneMark> Moc { get; } = new();
        public RepoBaoCaoGia<RptInventoryDailySnapshot> Anh { get; } = new();
        public RepoBaoCaoGia<RepRunLog> Luot { get; } = new();
        public RepoBaoCaoGia<RepPeriodClose> KyChot { get; } = new();
        public CongKyChotGia Cong { get; }
        public BoGhiGia BoGhi { get; }

        /// <summary>Bộ ghi của làn vòng quay, chạy sau ảnh tồn trong cùng nhịp đêm.</summary>
        public BoGhiGia BoGhiVong { get; }
        public RepoBaoCaoGia<RptInventoryTurnover> VongQuay { get; } = new();
        public RepoBaoCaoGia<RptAggDailySales> DoanhThu { get; } = new();
        public SoCaiGia SoCai { get; }
        public KhoaPgGia KhoaPg { get; } = new();
        public KhoaRedisGia Redis { get; } = new();
        public CaiDatBaoCaoGia CaiDat { get; } = new();
        public UowManagerLoy Uow { get; } = new();
        public GomLog Log { get; } = new();
        public DemMetric Dem { get; private set; }

        /// <summary>Bộ gom thứ hai, đặt trước nhịp đầu.</summary>
        public ILoggerProvider? LogThem { get; set; }

        public ICorrelationIdProvider TuongQuan { get; } = new DefaultCorrelationIdProvider();

        /// <summary>Một ảnh tồn đã có ở ngày <paramref name="ngay"/> ⇒ tập ngày bắt đầu từ ngày kế tiếp.</summary>
        public void CoAnh(Guid? tenant, DateOnly ngay)
        {
            var ton = Assert.Single(TinhTonNgay.Tinh(ngay, [new SoDuKho(Kho, "A", 1, 0, 0, 0)], []));
            Anh.Them(new RptInventoryDailySnapshot(Guid.NewGuid(), tenant, ngay, ton, null, Vn(1, 1, 0), Guid.NewGuid()));
        }

        public void CoMoc(Guid? tenant, DateTime batDau, DateTime ketThuc)
        {
            var moc = new RptLaneMark(Guid.NewGuid(), tenant, PhepChieu, batDau);
            moc.GhiNhanThanhCong(batDau, ketThuc);
            Moc.Them(moc);
        }

        /// <summary>Mốc của làn L1; làn vòng quay có mốc riêng (<see cref="MocVongCua"/>).</summary>
        public RptLaneMark? MocCua(Guid? tenant)
            => Moc.TatCa.SingleOrDefault(x => x.TenantId == tenant && x.Projection == PhepChieu);

        public RptLaneMark? MocVongCua(Guid? tenant)
            => Moc.TatCa.SingleOrDefault(x => x.TenantId == tenant && x.Projection == RepProjection.VongQuay);

        public List<(LogLevel Muc, string Noi, Dictionary<string, object?> Truong)> CanhBao(string chua)
            => Log.Dong.Where(x => x.Muc == LogLevel.Warning && x.Noi.Contains(chua, StringComparison.Ordinal)).ToList();

        public const string QuaGio = "xong sau 05:00";
        public const string HetKhung = "tenant chưa chạy";

        /// <summary>Host mới trên cùng dữ liệu: metric và worker mới.</summary>
        public void KhoiDongLai()
        {
            _worker = null;
            _sp?.Dispose();
            Dem.Dispose();
            Dem = new DemMetric(new eCommerceMetrics());
        }

        public IReadOnlyDictionary<string, long> Gauge
            => (ConcurrentDictionary<string, long>)typeof(eCommerceMetrics)
                .GetField("_reportingWatermarkLag", BindingFlags.Instance | BindingFlags.NonPublic)!
                .GetValue(Dem.Metrics)!;

        public Task NhipAsync(DateTime? luc = null)
        {
            if (luc is { } l)
            {
                DongHo.Now = l;
            }

            if (_worker is null)
            {
                var services = new ServiceCollection();
                services.AddLogging(x =>
                {
                    x.AddProvider(Log);

                    if (LogThem is not null)
                    {
                        x.AddProvider(LogThem);
                    }
                });
                services.AddSingleton(TuongQuan);
                services.AddOptions();
                services.Configure<ReportingOptions>(x => x.BaoCaoTonKhoKenh = CongTac);
                services.AddSingleton(typeof(IDataFilter<>), typeof(DataFilter<>));
                services.AddSingleton<IDataFilter, DataFilter>();
                services.AddSingleton<IRepository<RepRunLog, Guid>>(Luot);
                services.AddSingleton<IRepository<RptLaneMark, Guid>>(Moc);
                services.AddSingleton<IRepository<RptInventoryDailySnapshot, Guid>>(Anh);
                services.AddSingleton<IAsyncQueryableExecuter>(
                    new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()));
                services.AddSingleton<ICurrentTenant>(Tenant);
                services.AddSingleton<IClock>(DongHo);
                services.AddSingleton<IGuidGenerator>(new GuidBaoCaoGia());
                services.AddSingleton<ISettingProvider>(CaiDat);
                services.AddSingleton<IAbpDistributedLock>(Redis);
                services.AddSingleton(Dem.Metrics);
                services.AddSingleton<IUnitOfWorkManager>(Uow);
                services.AddSingleton<ICongKyChot>(Cong);
                services.AddSingleton<IKhoaBaoCao>(KhoaPg);
                services.AddSingleton<IStockLedgerReportReader>(SoCai);
                services.AddSingleton<IBoGhiO>(BoGhi);
                services.AddSingleton<IBoGhiO>(BoGhiVong);
                services.AddSingleton<IRepository<RptInventoryTurnover, Guid>>(VongQuay);
                services.AddSingleton<IRepository<RptAggDailySales, Guid>>(DoanhThu);
                services.AddTransient<LanVongQuay>();
                services.AddTransient<KhungLuotChay>();
                services.AddTransient<DonLuotChet>();

                _sp = services.BuildServiceProvider();
                _worker = new WorkerGia(new AbpAsyncTimer(), _sp.GetRequiredService<IServiceScopeFactory>(), () =>
                {
                    SoLanLietKe++;
                    return CacTenant;
                })
                {
                    LazyServiceProvider = new AbpLazyServiceProvider(_sp)
                };
            }

            return _worker.ChayAsync(new PeriodicBackgroundWorkerContext(_sp!));
        }

        public void Dispose()
        {
            _sp?.Dispose();
            Dem.Dispose();
        }
    }

    // ═════════════════════════ Làn vòng quay trong nhịp đêm (`REP-003-arch` §5.3, lát 8) ═════════════════════════

    [Fact]
    public async Task VongQuay_chay_sau_anh_ton_trong_cung_nhip__moc_va_gauge_rieng()
    {
        using var m = new Moi();
        m.CoAnh(null, D(12));                        // tuần 07–13 đã kết thúc, chưa có dòng vòng quay
        var thuTu = new List<string>();
        m.BoGhi.Ghi = _ =>
        {
            thuTu.Add("ton");
            return 1;
        };
        m.BoGhiVong.Ghi = _ =>
        {
            thuTu.Add("vong");
            return 1;
        };

        await m.NhipAsync();

        Assert.Equal([D(13)], m.BoGhiVong.DaGoi.Select(x => x.Ngay));
        Assert.Equal("vong", thuTu[^1]);
        Assert.Equal(1, thuTu.Count(x => x == "vong"));
        Assert.Equal((DateTime?)Vn(20, 1, 0), m.MocVongCua(null)!.ReadThroughUtc);
        Assert.Equal(0L, m.Gauge["vong-quay"]);
    }

    [Fact]
    public async Task VongQuay_cho_khi_anh_ton_cua_dem_nay_chua_xong()
    {
        using var m = new Moi();
        m.CoAnh(null, D(12));
        m.BoGhi.Ghi = ngay => ngay == D(13) ? 1 : throw new InvalidOperationException("hỏng");

        await m.NhipAsync();

        Assert.Empty(m.BoGhiVong.DaGoi);
        Assert.Null(m.MocVongCua(null));
        Assert.DoesNotContain(m.Luot.TatCa, x => x.Projection == RepProjection.VongQuay);
    }

    [Fact]
    public async Task VongQuay_cong_tac_tat__khong_chay()
    {
        using var m = new Moi { CongTac = false };
        m.CoAnh(null, D(12));

        await m.NhipAsync();

        Assert.Empty(m.BoGhiVong.DaGoi);
        Assert.Null(m.MocVongCua(null));
    }

    // ═════════════════════════ Khung giờ và `D-740` (TC-60) ═════════════════════════

    [Theory]
    [InlineData(0, 59, false)]
    [InlineData(1, 0, true)]
    [InlineData(4, 59, true)]
    [InlineData(5, 0, false)]
    public async Task Khung_gio_01_00_den_05_00_gio_Viet_Nam(int gio, int phut, bool chay)
    {
        using var m = new Moi();
        m.CoAnh(null, D(18));

        await m.NhipAsync(Vn(20, gio, phut));

        Assert.Equal(chay ? [D(19)] : [], m.BoGhi.DaGoi.Select(x => x.Ngay));
        Assert.Equal(chay ? 1 : 0, m.Luot.TatCa.Count);
        Assert.Equal(chay ? 1 : 0, m.SoLanLietKe);
    }

    [Fact]
    public async Task Mot_luot_thanh_cong__dong_Aggregate_va_hai_moc()
    {
        using var m = new Moi();
        m.CoAnh(null, D(16));
        m.BoGhi.Ghi = _ =>
        {
            m.DongHo.Now = m.DongHo.Now.AddMinutes(1);
            return 2;
        };

        await m.NhipAsync();

        var run = Assert.Single(m.Luot.TatCa);
        Assert.Equal(
            (RepRunLog.TenJob.Aggregate, PhepChieu, RepRunStatus.Succeeded, D(17), D(19), 3, 3, 6L),
            (run.JobName, run.Projection, run.Status, run.FromDate, run.ToDate, run.WindowsTotal, run.WindowsDone, run.RowsWritten));
        Assert.Equal((RepRunLog.LyDoHeThong.TongHopDinhKy, RepIdempotency.AggregateRun(null, PhepChieu, run.Id)),
            (run.Reason, run.IdempotencyKey));

        var moc = m.MocCua(null)!;
        Assert.Equal(((DateTime?)Vn(20, 1, 0), (DateTime?)Vn(20, 1, 3)), (moc.ReadThroughUtc, moc.LastSuccessAtUtc));
    }

    /// <summary>TC-60 (i): bắt đầu 04:59, ba ngày, mỗi ngày 10 phút.</summary>
    [Fact]
    public async Task D740_i_luot_da_bat_dau_thi_chay_het__mot_Warning_qua_gio()
    {
        using var m = new Moi();
        m.CoAnh(null, D(16));
        m.BoGhi.Ghi = _ =>
        {
            m.DongHo.Now = m.DongHo.Now.AddMinutes(10);
            return 1;
        };

        await m.NhipAsync(Vn(20, 4, 59));

        var run = Assert.Single(m.Luot.TatCa);
        Assert.Equal((RepRunStatus.Succeeded, 3), (run.Status, run.WindowsDone));

        var moc = m.MocCua(null)!;
        Assert.Equal(((DateTime?)Vn(20, 4, 59), (DateTime?)Vn(20, 5, 29)), (moc.ReadThroughUtc, moc.LastSuccessAtUtc));

        var canhBao = Assert.Single(m.CanhBao(Moi.QuaGio));
        Assert.Equal(
            ((object?)run.Id, (object?)null, (object?)Vn(20, 4, 59), (object?)Vn(20, 5, 29), (object?)3),
            (canhBao.Truong["RunId"], canhBao.Truong["TenantId"], canhBao.Truong["BatDau"], canhBao.Truong["Xong"],
                canhBao.Truong["SoNgay"]));
        Assert.Empty(m.CanhBao(Moi.HetKhung));
    }

    /// <summary>TC-60 (ii). Tenant sau không được đọc nguồn hay tạo mốc: chỉ còn lần kiểm khung thứ hai thì vẫn đỏ.</summary>
    [Theory]
    [InlineData(20, 5, 1)]    // cùng ngày, quá 05:00
    [InlineData(21, 1, 30)]   // 01:30 hôm sau: lại "trong [1, 5)" nhưng quá hạn của nhịp
    public async Task D740_ii_tenant_dau_xong_sau_han__tenant_sau_khong_chay__Warning_gop_1(int ngay, int gio, int phut)
    {
        using var m = new Moi(null, T1);
        m.CoAnh(null, D(18));
        m.CoAnh(T1, D(19));   // tập rỗng của T1: chỉ lần kiểm đầu chặn được
        m.BoGhi.Ghi = _ =>
        {
            m.DongHo.Now = Vn(ngay, gio, phut);
            return 1;
        };

        await m.NhipAsync(Vn(20, 1, 0));

        Assert.Single(m.Luot.TatCa);
        Assert.Equal([(Guid?)null], m.SoCai.DaHoi.Select(x => x.Tenant));
        Assert.Null(m.MocCua(T1));
        Assert.Equal((object?)1, Assert.Single(m.CanhBao(Moi.HetKhung)).Truong["SoTenant"]);
    }

    /// <summary>TC-60 (iii).</summary>
    [Fact]
    public async Task D740_iii_xong_04_58__khong_Warning_qua_gio()
    {
        using var m = new Moi();
        m.CoAnh(null, D(18));
        m.BoGhi.Ghi = _ =>
        {
            m.DongHo.Now = Vn(20, 4, 58);
            return 1;
        };

        await m.NhipAsync(Vn(20, 4, 48));

        Assert.Equal(RepRunStatus.Succeeded, Assert.Single(m.Luot.TatCa).Status);
        Assert.Empty(m.CanhBao(Moi.QuaGio));
    }

    /// <summary>TC-60 (iv): xong 00:30 hôm sau vẫn là quá 05:00 của ngày D, và đêm D+1 vẫn chạy.</summary>
    [Fact]
    public async Task D740_iv_xong_00_30_ngay_sau__mot_Warning__va_dem_ke_tiep_van_chay()
    {
        using var m = new Moi();
        m.CoAnh(null, D(18));
        m.BoGhi.Ghi = _ =>
        {
            m.DongHo.Now = Vn(21, 0, 30);
            return 1;
        };

        await m.NhipAsync(Vn(20, 1, 0));
        Assert.Single(m.CanhBao(Moi.QuaGio));

        m.BoGhi.Ghi = _ => 1;
        await m.NhipAsync(Vn(21, 1, 0));

        Assert.Equal(2, m.Luot.TatCa.Count(x => x.Projection == PhepChieu));
        // Đêm 21 làn vòng quay còn tính tuần vừa kết thúc ngày 20.
        Assert.Equal((D(20), D(20)), m.Luot.TatCa.Where(x => x.Projection == RepProjection.VongQuay)
            .Select(x => (x.FromDate, x.ToDate)).Single());
        Assert.Single(m.CanhBao(Moi.QuaGio));
    }

    /// <summary>A chạy tới 05:30 rồi `MotPhan`.</summary>
    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 0)]
    public async Task Warning_gop_chi_dem_tenant_chua_chay_vi_het_khung(bool bDaXong, int canhBaoGop)
    {
        using var m = new Moi(null, T1);
        m.CoAnh(null, D(17));
        if (bDaXong)
        {
            m.CoMoc(T1, Vn(20, 1, 0), Vn(20, 1, 1));
        }

        m.BoGhi.Ghi = ngay =>
        {
            if (ngay == D(18))
            {
                return 1;
            }

            m.DongHo.Now = Vn(20, 5, 30);
            throw new InvalidOperationException("hỏng");
        };

        await m.NhipAsync(Vn(20, 1, 0));

        Assert.Equal(RepRunStatus.PartiallySucceeded, Assert.Single(m.Luot.TatCa).Status);
        Assert.Equal(canhBaoGop, m.CanhBao(Moi.HetKhung).Count);
        Assert.All(m.CanhBao(Moi.HetKhung), x => Assert.Equal((object?)1, x.Truong["SoTenant"]));
    }

    [Fact]
    public async Task Kiem_khung_lan_hai__qua_05_00_truoc_pha_1__khong_dong_luot__moc_dung_yen()
    {
        using var m = new Moi();
        m.CoAnh(null, D(18));
        m.SoCai.KhiHoi = () => m.DongHo.Now = Vn(20, 5, 0, 10);

        await m.NhipAsync(Vn(20, 4, 59, 50));

        Assert.Empty(m.Luot.TatCa);
        Assert.Empty(m.BoGhi.DaGoi);
        var moc = m.MocCua(null)!;
        Assert.Equal(((DateTime?)null, (DateTime?)null), (moc.ReadThroughUtc, moc.LastSuccessAtUtc));
        Assert.Equal((0L, 0L), (m.Dem.BoNhip, m.Dem.HetHanKhoa));
        Assert.Equal((object?)1, Assert.Single(m.CanhBao(Moi.HetKhung)).Truong["SoTenant"]);
    }

    // ═════════════════════════ Mốc, tập ngày ═════════════════════════

    [Fact]
    public async Task Xong_dem_nay_roi__nhip_sau_khong_them_dong_luot()
    {
        using var m = new Moi();
        m.CoAnh(null, D(18));

        await m.NhipAsync(Vn(20, 1, 0));
        await m.NhipAsync(Vn(20, 1, 5));

        Assert.Single(m.Luot.TatCa);
        Assert.Single(m.SoCai.DaHoi);
        Assert.Equal((DateTime?)Vn(20, 1, 0), m.MocCua(null)!.ReadThroughUtc);
    }

    /// <summary>Host khác xong giữa lần kiểm đầu và lúc giành được khoá làn: phải đọc lại mốc DƯỚI khoá.</summary>
    [Fact]
    public async Task Host_khac_vua_xong_truoc_khi_gianh_khoa__khong_chay_lai()
    {
        using var m = new Moi();
        m.CoAnh(null, D(18));
        m.Redis.Ban = _ =>
        {
            // Làn vòng quay xin khoá sau: chỉ chèn mốc của L1 một lần.
            if (m.MocCua(null) is null)
            {
                m.CoMoc(null, Vn(20, 1, 0), Vn(20, 1, 1));
            }

            return false;
        };

        await m.NhipAsync(Vn(20, 1, 2));

        Assert.Empty(m.Luot.TatCa);
        Assert.Empty(m.SoCai.DaHoi);
        Assert.Equal((DateTime?)Vn(20, 1, 0), m.MocCua(null)!.ReadThroughUtc);
    }

    [Fact]
    public async Task Tap_rong__khong_dong_luot__hai_moc_van_tien()
    {
        using var m = new Moi();
        m.CoAnh(null, D(19));

        await m.NhipAsync();

        Assert.Empty(m.Luot.TatCa);
        var moc = m.MocCua(null)!;
        Assert.Equal(((DateTime?)Vn(20, 1, 0), (DateTime?)Vn(20, 1, 0)), (moc.ReadThroughUtc, moc.LastSuccessAtUtc));
    }

    [Fact]
    public async Task Luot_MotPhan__hai_moc_dung_yen__nhip_sau_thu_lai()
    {
        using var m = new Moi();
        m.CoAnh(null, D(17));
        m.BoGhi.Ghi = ngay => ngay == D(18) ? 1 : throw new InvalidOperationException("hỏng");

        await m.NhipAsync(Vn(20, 1, 0));
        await m.NhipAsync(Vn(20, 1, 5));

        Assert.Equal(2, m.Luot.TatCa.Count(x => x.Status == RepRunStatus.PartiallySucceeded));
        var moc = m.MocCua(null)!;
        Assert.Equal(((DateTime?)null, (DateTime?)null), (moc.ReadThroughUtc, moc.LastSuccessAtUtc));
    }

    [Fact]
    public async Task Tenant_khong_co_but_toan__30_ngay_mot_lan_moi_dem()
    {
        using var m = new Moi();
        m.BoGhi.Ghi = _ => 0;

        await m.NhipAsync(Vn(20, 1, 0));
        await m.NhipAsync(Vn(20, 1, 5));

        // Mỗi làn đúng một lượt trong đêm: ảnh tồn 30 ngày, rồi vòng quay của các kỳ chạm những ngày đó.
        var run = Assert.Single(m.Luot.TatCa, x => x.Projection == PhepChieu);
        Assert.Equal((RepRunStatus.Succeeded, 30, 0L), (run.Status, run.WindowsTotal, run.RowsWritten));
        Assert.Single(m.Luot.TatCa, x => x.Projection == RepProjection.VongQuay);
        Assert.Equal(2, m.Luot.TatCa.Count);
        var moc = m.MocCua(null)!;
        Assert.Equal(((DateTime?)Vn(20, 1, 0), (DateTime?)Vn(20, 1, 0)), (moc.ReadThroughUtc, moc.LastSuccessAtUtc));
    }

    /// <summary>`D-721` ⑥ (iv): bút toán lùi về ngày 17, ghi ở ngày 20 ⇒ tính lại 17…19.</summary>
    [Fact]
    public async Task D721_iv_but_toan_lui__tinh_lai_moi_ngay_tu_ngay_bi_cham_toi_hom_qua()
    {
        using var m = new Moi();
        m.CoAnh(null, D(10));
        m.CoAnh(null, D(19));
        m.CoMoc(null, Vn(19, 1, 0), Vn(19, 1, 1));
        m.SoCai.ButToan.Add((Vn(20, 0, 30), Vn(17, 10, 0)));

        await m.NhipAsync(Vn(20, 1, 0));

        Assert.Equal([D(17), D(18), D(19)], m.BoGhi.DaGoi.Select(x => x.Ngay));
    }

    /// <summary>TC-58 (i), phần bút toán kho: Host nghỉ 5 ngày, lookback 3, bút toán ghi ở ngày nghỉ đầu và ghi lùi.</summary>
    [Fact]
    public async Task TC58_i_Host_nghi_5_ngay__cua_so_doc_lai_dai_ra_theo_moc()
    {
        using var m = new Moi();
        m.CoAnh(null, D(5));
        m.CoAnh(null, D(14));
        m.CoMoc(null, Vn(15, 1, 0), Vn(15, 1, 1));
        m.SoCai.ButToan.Add((Vn(15, 12, 0), Vn(12, 10, 0)));

        await m.NhipAsync(Vn(20, 1, 0));

        Assert.Equal(Vn(15, 0, 45), Assert.Single(m.SoCai.DaHoi).TuUtc);
        Assert.Equal(Enumerable.Range(12, 8).Select(D), m.BoGhi.DaGoi.Select(x => x.Ngay));
    }

    [Theory]
    [InlineData(null, false, 30 * 24 * 60)]   // chưa có mốc
    [InlineData(null, true, 3 * 24 * 60)]
    [InlineData("7", true, 7 * 24 * 60)]
    public async Task Cua_so_doc_lai_theo_moc_va_Setting_LookbackNgay(string? lookback, bool coMoc, int phutLui)
    {
        using var m = new Moi();
        m.CaiDat.GiaTri["Reporting.LookbackNgay"] = lookback;
        if (coMoc)
        {
            m.CoMoc(null, Vn(19, 1, 0), Vn(19, 1, 1));
        }

        await m.NhipAsync(Vn(20, 1, 0));

        Assert.Equal(Vn(20, 1, 0).AddMinutes(-phutLui), Assert.Single(m.SoCai.DaHoi).TuUtc);
    }

    // ═════════════════════════ Khoá bận (TC-06), hết hạn khoá, lỗi thường ═════════════════════════

    [Fact]
    public async Task TC06_khoa_lan_dang_ban__khong_nem__Warning_va_lock_skipped()
    {
        using var m = new Moi();
        m.Redis.Ban = ten => ten == ReportingLockKeys.Aggregate(null, PhepChieu);

        await m.NhipAsync();

        Assert.Single(m.CanhBao("report:aggregate:host:ton-kho-ngay"));
        Assert.Equal((1L, 0L), (m.Dem.BoNhip, m.Dem.HetHanKhoa));
        Assert.Empty(m.Luot.TatCa);
        Assert.Empty(m.Moc.TatCa);
    }

    [Fact]
    public async Task TC06_khoa_tong_hop_REP002_dang_ban__L1_van_chay()
    {
        using var m = new Moi();
        m.CoAnh(null, D(18));
        m.Redis.Ban = ten => ten.StartsWith(ReportingLockKeys.TongHop, StringComparison.Ordinal);

        await m.NhipAsync();

        Assert.Equal(RepRunStatus.Succeeded, Assert.Single(m.Luot.TatCa).Status);
        Assert.Equal(0L, m.Dem.BoNhip);
    }

    [Fact]
    public async Task Redis_loi_luc_xin_khoa__Error__khong_dong_luot__tenant_sau_van_chay()
    {
        using var m = new Moi(null, T1);
        m.CoAnh(null, D(18));
        m.CoAnh(T1, D(18));
        m.Redis.Ban = ten => ten.Contains(":host:", StringComparison.Ordinal)
            ? throw new InvalidOperationException("Redis hỏng")
            : false;

        await m.NhipAsync();

        Assert.Single(m.Log.Dong, x => x.Muc == LogLevel.Error);
        Assert.Equal([(Guid?)T1], m.BoGhi.DaGoi.Select(x => x.Tenant));
        Assert.Single(m.Luot.TatCa);
    }

    [Fact]
    public async Task Pha_2_het_han_khoa__lock_timeout_1__khong_lock_skipped__moc_dung_yen()
    {
        using var m = new Moi();
        m.CoAnh(null, D(18));
        m.BoGhi.Ghi = _ => throw KhoaBan();

        await m.NhipAsync();

        var run = Assert.Single(m.Luot.TatCa);
        Assert.Equal((RepRunStatus.Failed, (string?)eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa), (run.Status, run.LastErrorCode));
        Assert.Equal((1L, 0L), (m.Dem.HetHanKhoa, m.Dem.BoNhip));
        var moc = m.MocCua(null)!;
        Assert.Equal(((DateTime?)null, (DateTime?)null), (moc.ReadThroughUtc, moc.LastSuccessAtUtc));
    }

    [Fact]
    public async Task Lap_tap_ngay_het_han_khoa__lock_timeout_1__0_dong_luot__moc_dung_yen()
    {
        using var m = new Moi();
        m.CoAnh(null, D(18));
        m.Cong.KhiGhi = () => throw KhoaBan("report:pg:ky-chot");

        await m.NhipAsync();

        Assert.Empty(m.Luot.TatCa);
        Assert.Empty(m.BoGhi.DaGoi);
        Assert.Equal((1L, 0L, 0L), (m.Dem.HetHanKhoa, m.Dem.BoNhip, m.Dem.Loi("ton-kho-ngay")));
        Assert.Equal((object?)"report:pg:ky-chot", Assert.Single(m.CanhBao("lúc lập tập ngày")).Truong["LockKey"]);
        var moc = m.MocCua(null)!;
        Assert.Equal(((DateTime?)null, (DateTime?)null), (moc.ReadThroughUtc, moc.LastSuccessAtUtc));
    }

    /// <summary>Lỗi thường (i) lúc lập tập ngày; (ii) ở pha 1 sau khi chèn.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Loi_truoc_khi_co_dong_luot__dung_mot_dong_Failed__tenant_sau_van_chay(bool oPha1)
    {
        using var m = new Moi(null, T1);
        m.CoAnh(null, D(18));
        m.CoAnh(T1, D(18));
        var daNem = false;

        if (oPha1)
        {
            // Lời xin khoá dòng đầu tiên là pha 1: nổ lúc commit, sau `InsertAsync`, và bỏ dòng như giao dịch lùi.
            m.KhoaPg.KhiXinDong = runId =>
            {
                if (daNem)
                {
                    return;
                }

                daNem = true;
                m.Uow.Current!.OnCompleted(async () =>
                {
                    await m.Luot.DeleteDirectAsync(x => x.Id == runId);
                    throw new InvalidOperationException("hỏng");
                });
            };
        }
        else
        {
            m.SoCai.KhiHoi = () =>
            {
                if (m.Tenant.Id is null)
                {
                    throw new InvalidOperationException("hỏng");
                }
            };
        }

        await m.NhipAsync();

        var hong = Assert.Single(m.Luot.TatCa, x => x.Status != RepRunStatus.Succeeded);
        Assert.Equal(
            (RepRunLog.TenJob.Aggregate, RepRunStatus.Failed, (string?)nameof(InvalidOperationException), D(20), D(20), 1),
            (hong.JobName, hong.Status, hong.LastErrorCode, hong.FromDate, hong.ToDate, hong.WindowsTotal));
        Assert.DoesNotContain(m.Luot.TatCa, x => x.Status is RepRunStatus.Queued or RepRunStatus.Running);
        Assert.Equal(1L, m.Dem.Loi("ton-kho-ngay"));
        Assert.Null(m.MocCua(null)!.ReadThroughUtc);
        Assert.Equal([(Guid?)T1], m.BoGhi.DaGoi.Select(x => x.Tenant));
        Assert.Single(m.Log.Dong, x => x.Muc == LogLevel.Error);
    }

    // ═════════════════════════ TC-48 (v)(vi) trên làn thật ═════════════════════════

    private static RepRunLog LuotKet(Moi m)
    {
        var run = new RepRunLog(Guid.NewGuid(), RepRunLog.TenJob.Aggregate, PhepChieu, D(18), D(18), 1,
            RepRunLog.LyDoHeThong.TongHopDinhKy, null, "khoa-ket");
        run.BatDau(Vn(19, 1, 0), "may-cu");
        m.Luot.Them(run);

        return run;
    }

    [Fact]
    public async Task TC48_v_dong_Running_ket_cua_lan_duoc_don_roi_chay_luot_moi()
    {
        using var m = new Moi();
        m.CoAnh(null, D(18));
        var ket = LuotKet(m);

        await m.NhipAsync();

        Assert.Equal((RepRunStatus.Failed, (string?)"LuotMatChu"), (ket.Status, ket.LastErrorCode));
        Assert.Equal(RepRunStatus.Succeeded, Assert.Single(m.Luot.TatCa, x => x.Id != ket.Id).Status);
    }

    /// <summary>
    /// TC-48 (vi): pha 3 ném lỗi một lần ⇒ dòng để `Running`, không thêm dòng `Failed`; nhịp kế kết thúc dòng đó và chạy lại.
    /// </summary>
    [Fact]
    public async Task TC48_vi_pha_3_loi_mot_lan__khong_them_dong_Failed__nhip_ke_don_va_chay_lai()
    {
        using var m = new Moi();
        m.CoAnh(null, D(18));
        var lan = 0;
        m.KhoaPg.KhiXinDong = _ =>
        {
            if (++lan == 3)   // pha 1, một ngày, pha 3
            {
                throw new InvalidOperationException("hỏng");
            }
        };

        await m.NhipAsync(Vn(20, 1, 0));

        var ket = Assert.Single(m.Luot.TatCa);
        Assert.Equal(RepRunStatus.Running, ket.Status);
        Assert.Equal((1, 0L), (m.Luot.SoLanChen, m.Dem.Loi("ton-kho-ngay")));
        Assert.Null(m.MocCua(null)!.ReadThroughUtc);
        Assert.Single(m.Log.Dong, x => x.Muc == LogLevel.Error);

        await m.NhipAsync(Vn(20, 1, 5));

        // Đã commit đủ cửa sổ nên bước dọn kết thúc dòng cũ là `Succeeded`.
        Assert.Equal([RepRunStatus.Succeeded, RepRunStatus.Succeeded], m.Luot.TatCa.Select(x => x.Status));
        Assert.Equal((DateTime?)Vn(20, 1, 5), m.MocCua(null)!.ReadThroughUtc);
    }

    [Fact]
    public async Task Khoa_dong_cua_luot_ket_dang_ban__bo_nhip__khong_vao_pha_1()
    {
        using var m = new Moi();
        m.CoAnh(null, D(18));
        var ket = LuotKet(m);
        m.KhoaPg.KhiXinDong = id =>
        {
            if (id == ket.Id)
            {
                throw KhoaBan();
            }
        };

        await m.NhipAsync();

        Assert.Equal(RepRunStatus.Running, Assert.Single(m.Luot.TatCa).Status);
        Assert.Empty(m.BoGhi.DaGoi);
        Assert.Empty(m.Moc.TatCa);
        Assert.Equal(1L, m.Dem.BoNhip);
        var canhBao = Assert.Single(m.CanhBao("Bỏ nhịp"));
        Assert.Equal(((object?)ket.Id, (object?)"report:pg:dong-luot"), (canhBao.Truong["RunId"], canhBao.Truong["LockKey"]));
    }

    // ═════════════════════════ Scope log của nhịp (`rep-003` §13) ═════════════════════════

    /// <summary>BR-REP-003-014: mỗi nhịp một `CorrelationId` mới, `JobName` là tên worker, cho cả log của lớp khác.</summary>
    [Fact]
    public async Task Log_cua_nhip_nam_trong_scope_CorrelationId_va_JobName__moi_nhip_mot_ma()
    {
        using var m = new Moi();
        var nhatKy = new GomLogPhamVi();
        m.LogThem = nhatKy;
        m.CoAnh(null, D(18));
        var ket = LuotKet(m);   // bước dọn ghi log qua `ILogger<DonLuotChet>`, không phải logger của worker
        var trongNhip = new List<string?>();
        m.BoGhi.Ghi = _ =>
        {
            trongNhip.Add(m.TuongQuan.Get());
            return 1;
        };

        await m.NhipAsync();
        var nhip1 = nhatKy.Dong.ToList();
        var ma1 = GomLogPhamVi.KiemMotNhip(nhip1, nameof(ReportInventoryDailyWorker));
        Assert.Contains(nhip1, x => x.Noi.Contains(ket.Id.ToString(), StringComparison.Ordinal));
        Assert.Equal([ma1], trongNhip.Distinct());

        await m.NhipAsync(Vn(21, 1, 0));
        var ma2 = GomLogPhamVi.KiemMotNhip(nhatKy.Dong.Skip(nhip1.Count).ToList(), nameof(ReportInventoryDailyWorker));

        Assert.NotEqual(ma1, ma2);
    }

    // ═════════════════════════ Công tắc và gauge (TC-22 (ii) phần L1) ═════════════════════════

    [Fact]
    public async Task Cong_tac_tat__khong_liet_ke_tenant__khong_gauge()
    {
        using var m = new Moi { CongTac = false };
        m.CoMoc(null, Vn(19, 1, 0), Vn(19, 1, 1));

        await m.NhipAsync();

        Assert.Equal(0, m.SoLanLietKe);
        Assert.Empty(m.SoCai.DaHoi);
        Assert.Empty(m.Gauge);
    }

    /// <summary>Làn kênh chạy trong ngày hay ban đêm, worker đêm đều đặt gauge của nó từ mốc đã lưu (`REP-003-arch` §9.1 lát 7b).</summary>
    [Fact]
    public async Task Gauge__worker_dem_dat_ca_do_tre_cua_lan_kenh()
    {
        using var m = new Moi();
        var moc = new RptLaneMark(Guid.NewGuid(), null, RepProjection.HieuSuatKenh, Vn(19, 1, 0));
        moc.GhiNhanThanhCong(Vn(20, 0, 40), Vn(20, 0, 45));
        m.Moc.Them(moc);

        await m.NhipAsync(Vn(20, 6, 0));   // ngoài khung: chỉ đặt gauge

        Assert.Equal((long)(Vn(20, 6, 0) - Vn(20, 0, 45)).TotalSeconds, m.Gauge["hieu-suat-kenh"]);
    }

    [Fact]
    public async Task Gauge__nhip_loi_van_tang_theo_moc__song_qua_khoi_dong_lai()
    {
        using var m = new Moi();
        m.CoAnh(null, D(18));
        m.CoMoc(null, Vn(19, 1, 0), Vn(20, 0, 45));
        m.BoGhi.Ghi = _ => throw new InvalidOperationException("hỏng");

        foreach (var phut in new[] { 0, 2, 3, 5 })
        {
            await m.NhipAsync(Vn(20, 1, phut));
        }

        Assert.Equal(4, m.BoGhi.DaGoi.Count);
        Assert.Equal(1200L, m.Gauge["ton-kho-ngay"]);

        m.KhoiDongLai();
        await m.NhipAsync(Vn(20, 6, 0));   // ngoài khung: chỉ đặt gauge

        Assert.Equal((long)(Vn(20, 6, 0) - Vn(20, 0, 45)).TotalSeconds, m.Gauge["ton-kho-ngay"]);
    }

    [Fact]
    public async Task Gauge__chua_tung_thanh_cong_thi_tinh_tu_luc_tao_moc__chua_co_moc_thi_khong_dat()
    {
        using var m = new Moi();
        m.CoAnh(null, D(18));

        await m.NhipAsync(Vn(20, 6, 0));
        Assert.Empty(m.Gauge);

        m.BoGhi.Ghi = _ => throw new InvalidOperationException("hỏng");
        await m.NhipAsync(Vn(21, 1, 0));
        await m.NhipAsync(Vn(21, 1, 20));

        Assert.Equal(1200L, m.Gauge["ton-kho-ngay"]);
    }

    [Fact]
    public async Task Gauge__nhip_thanh_cong_ra_0__hai_tenant_lay_tenant_tre_nhat()
    {
        using var m = new Moi(null, T1);
        m.CoAnh(null, D(19));
        m.CoAnh(T1, D(19));

        await m.NhipAsync(Vn(20, 1, 0));
        Assert.Equal(0L, m.Gauge["ton-kho-ngay"]);

        m.SoCai.KhiHoi = () =>
        {
            if (m.Tenant.Id is null)
            {
                throw new InvalidOperationException("hỏng");
            }
        };
        await m.NhipAsync(Vn(21, 1, 0));

        Assert.Equal(24 * 3600L, m.Gauge["ton-kho-ngay"]);
    }
}
