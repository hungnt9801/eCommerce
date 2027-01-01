using eCommerce.Inventory;
using eCommerce.Inventory.Reporting;
using eCommerce.Kernel.Observability;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Pricing;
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

/// <summary>
/// `REP-003` lát 5b — đối chiếu đêm L3 (`REP-003-arch` §5.6) trên `ReportInventoryDailyWorker.DoWorkAsync` thật, đồng hồ giả,
/// với lõi đối chiếu và bộ so `TonKhoNgay` thật. BR-REP-003-008, TC-53 (phần L3), TC-58 (v), `D-742`. Khoá, filter tenant và phép
/// dịch EF không đo ở đây (`ReportingCongKyChotHostTests.DoiChieuDem`).
/// </summary>
public class DoiChieuDemTests
{
    private const RepProjection PhepChieu = RepProjection.TonKhoNgay;
    private static readonly Guid Kho = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");

    /// <summary>Giờ Việt Nam của tháng 12/2026, trả về UTC.</summary>
    private static DateTime Vn(int ngay, int gio, int phut)
        => new DateTime(2026, 12, ngay, gio, phut, 0, DateTimeKind.Utc).AddHours(-7);

    private static DateOnly D(int ngay) => new(2026, 12, ngay);

    // ═════════════════════════ Đồ giả ═════════════════════════

    private sealed class WorkerGia(AbpAsyncTimer timer, IServiceScopeFactory factory)
        : ReportInventoryDailyWorker(timer, factory)
    {
        protected override Task<IReadOnlyList<Guid?>> LietKeTenantAsync(IServiceProvider goc)
            => Task.FromResult<IReadOnlyList<Guid?>>([null]);

        public Task ChayAsync(PeriodicBackgroundWorkerContext context) => DoWorkAsync(context);
    }

    private sealed class BoGhiGia : IBoGhiO
    {
        public Action<DateOnly>? Khi { get; set; }

        public RepProjection Projection => PhepChieu;

        public Task<long> GhiNgayAsync(DateOnly ngay, IReadOnlyList<KyDaChot> kyChot, Guid runId, CancellationToken ct)
        {
            Khi?.Invoke(ngay);
            return Task.FromResult(1L);
        }
    }

    /// <summary>Sổ cái giả: một SKU tồn `Ton` ở mọi ngày, không phát sinh.</summary>
    private sealed class SoCaiGia : IStockLedgerReportReader
    {
        public decimal Ton { get; set; } = 10m;

        public List<(DateTime GhiUtc, DateTime XayRaUtc)> ButToan { get; } = [];

        public List<DateTime> CuaSoDaHoi { get; } = [];

        public List<DateTime> LanQuetSoDu { get; } = [];

        /// <summary>Đầu ngày UTC của từng lần đọc phát sinh.</summary>
        public List<DateTime> LanPhatSinh { get; } = [];

        public Action<DateTime>? KhiPhatSinh { get; set; }

        public Action? KhiTimSomNhat { get; set; }

        public Task<DateTime?> GetEarliestOccurredAsync(
            DateTime recordedFromUtc, DateTime? occurredBeforeUtc = null, CancellationToken ct = default)
        {
            Assert.Equal(DateTimeKind.Utc, recordedFromUtc.Kind);
            CuaSoDaHoi.Add(recordedFromUtc);
            KhiTimSomNhat?.Invoke();

            return Task.FromResult(ButToan
                .Where(x => x.GhiUtc >= recordedFromUtc && (occurredBeforeUtc is null || x.XayRaUtc < occurredBeforeUtc))
                .Select(x => (DateTime?)x.XayRaUtc)
                .Min());
        }

        public Task<IReadOnlyList<StockBalanceDto>> GetBalancesAsync(DateTime beforeUtc, CancellationToken ct = default)
        {
            LanQuetSoDu.Add(beforeUtc);

            return Task.FromResult<IReadOnlyList<StockBalanceDto>>(
                [new() { WarehouseId = Kho, Sku = "A", OnHand = Ton, Reserved = 0m, Holding = 0m, Damaged = 0m }]);
        }

        public Task<IReadOnlyList<StockMovementTotalDto>> GetMovementTotalsAsync(
            DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
        {
            LanPhatSinh.Add(fromUtc);
            KhiPhatSinh?.Invoke(fromUtc);

            return Task.FromResult<IReadOnlyList<StockMovementTotalDto>>([]);
        }
    }

    private sealed class KhoaPgGia : IKhoaBaoCao
    {
        public Task GiuOAsync(RepProjection projection, DateOnly ngay, CancellationToken ct = default) => Task.CompletedTask;

        public Task GiuDongLuotAsync(Guid runId, int hanGiay, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class KhoaRedisGia : IAbpDistributedLock
    {
        public Func<string, bool> Ban { get; set; } = _ => false;

        public Task<IAbpDistributedLockHandle?> TryAcquireAsync(
            string name, TimeSpan timeout, CancellationToken cancellationToken = default)
            => Task.FromResult<IAbpDistributedLockHandle?>(Ban(name) ? null : new Giu());

        private sealed class Giu : IAbpDistributedLockHandle
        {
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }

    private sealed class Moi : IDisposable
    {
        private WorkerGia? _worker;
        private ServiceProvider? _sp;

        public Moi()
        {
            Cong = new CongKyChotGia(KyChot);
            Dem = new DemMetric(new eCommerceMetrics());
        }

        public bool CongTac { get; set; } = true;
        public DongHoBaoCaoGia DongHo { get; } = new(Vn(20, 1, 10));
        public RepoBaoCaoGia<RptLaneMark> Moc { get; } = new();
        public RepoBaoCaoGia<RptInventoryDailySnapshot> Anh { get; } = new();
        public RepoBaoCaoGia<RepRunLog> Luot { get; } = new();
        public RepoBaoCaoGia<RepPeriodClose> KyChot { get; } = new();
        public RepoBaoCaoGia<RepConsistencyCheck> Lech { get; } = new();
        public CongKyChotGia Cong { get; }
        public BoGhiGia BoGhi { get; } = new();
        public SoCaiGia SoCai { get; } = new();
        public GiaVonGia GiaVon { get; } = new();
        public KhoaRedisGia Redis { get; } = new();
        public CaiDatBaoCaoGia CaiDat { get; } = new();
        public UowManagerLoy Uow { get; } = new();
        public GomLogPhamVi Log { get; } = new();
        public DemMetric Dem { get; }

        /// <summary>Làn L1 đã xong: nhịp làn bắt đầu lúc <paramref name="batDau"/>.</summary>
        public void CoMoc(DateTime batDau, DateTime? ketThuc = null)
        {
            var moc = new RptLaneMark(Guid.NewGuid(), null, PhepChieu, batDau);
            moc.GhiNhanThanhCong(batDau, ketThuc ?? batDau.AddMinutes(1));
            Moc.Them(moc);
        }

        public void CoAnh(DateOnly ngay, decimal ton = 10m)
        {
            var dong = new TonNgay(ton, 0, 0, 0, 0, 0, 0, new SoDuKho(Kho, "A", ton, 0m, 0m, 0m));
            Anh.Them(new RptInventoryDailySnapshot(Guid.NewGuid(), null, ngay, dong, null, Vn(1, 1, 0), Guid.NewGuid()));
        }

        /// <summary>Ảnh khớp sổ cái cho mọi ngày 1…19.</summary>
        public void CoAnhKhop()
        {
            for (var i = 1; i <= 19; i++)
            {
                CoAnh(D(i));
            }
        }

        public void CoKyChot(DateOnly tu, DateOnly den, DateTime? chotLuc = null)
        {
            var ky = new RepPeriodClose(Guid.NewGuid(), tu, den, "chốt kỳ thử nghiệm", $"k:{tu}:{den}");
            ky.BatDauChot(Guid.NewGuid(), "chốt kỳ thử nghiệm");
            ky.Chot(new string('a', 64), Guid.NewGuid(), chotLuc ?? Vn(12, 9, 0));
            KyChot.Them(ky);
        }

        /// <summary>
        /// Một lượt đã có sẵn, bắt đầu lúc <paramref name="batDau"/>, khoảng <paramref name="tu"/>…<paramref name="den"/>;
        /// <paramref name="ghiToi"/> nhỏ hơn <paramref name="den"/> ⇒ lượt `PartiallySucceeded` dừng ở ngày đó.
        /// </summary>
        public void CoLuot(
            string job, DateTime batDau, DateOnly tu, DateOnly den, Guid? nguoiGoi = null, bool thanhCong = true,
            DateOnly? ghiToi = null, DateTime? ketThuc = null)
        {
            var id = Guid.NewGuid();
            var soNgay = den.DayNumber - tu.DayNumber + 1;
            var run = new RepRunLog(id, job, PhepChieu, tu, den, soNgay, RepRunLog.LyDoHeThong.DoiChieu, nguoiGoi, $"k:{id}");
            run.BatDau(batDau, "host");

            for (var ngay = tu; ngay <= (ghiToi ?? den); ngay = ngay.AddDays(1))
            {
                run.GhiCuaSo(ngay, 0);
            }

            var xong = ketThuc ?? batDau.AddMinutes(1);

            if (ghiToi < den)
            {
                run.MotPhan("loi-thu");
            }
            else if (thanhCong)
            {
                run.HoanTat(xong);
            }
            else
            {
                run.ThatBai("loi-thu", xong);
            }

            Luot.Them(run);
        }

        public List<RepRunLog> LuotDoiChieu => Luot.TatCa.Where(x => x.JobName == RepRunLog.TenJob.Reconcile).ToList();

        /// <summary>Các dòng `Error` lệch mới (`D-742`); `Warning` vượt trần cũng có `TongThat` nên lọc theo mức.</summary>
        public List<GomLogPhamVi.DongLog> LogLechMoi()
            => Log.Dong.Where(x => x.Muc == LogLevel.Error && x.Truong.ContainsKey("TongThat")).ToList();

        /// <summary>Các ngày bộ so đã đọc phát sinh, tăng dần.</summary>
        public List<DateOnly> NgayDaSo => SoCai.LanPhatSinh.Select(x => NgayKinhDoanh.TuUtc(x, 7)).Order().ToList();

        public Task NhipAsync(DateTime? luc = null)
        {
            if (luc is { } l)
            {
                DongHo.Now = l;
            }

            if (_worker is null)
            {
                var services = new ServiceCollection();
                services.AddLogging(x => x.AddProvider(Log));
                services.AddSingleton<ICorrelationIdProvider>(new DefaultCorrelationIdProvider());
                services.AddOptions();
                services.Configure<ReportingOptions>(x => x.BaoCaoTonKhoKenh = CongTac);
                services.AddSingleton(typeof(IDataFilter<>), typeof(DataFilter<>));
                services.AddSingleton<IDataFilter, DataFilter>();
                services.AddSingleton<IRepository<RepRunLog, Guid>>(Luot);
                services.AddSingleton<IRepository<RptLaneMark, Guid>>(Moc);
                services.AddSingleton<IRepository<RptInventoryDailySnapshot, Guid>>(Anh);
                services.AddSingleton<ICongDocAnhTon>(new CongDocAnhGia(Anh));
                services.AddSingleton<IRepository<RepConsistencyCheck, Guid>>(Lech);
                services.AddSingleton<IAsyncQueryableExecuter>(
                    new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()));
                services.AddSingleton<ICurrentTenant>(new TenantBaoCaoGia());
                services.AddSingleton<IClock>(DongHo);
                services.AddSingleton<IGuidGenerator>(new GuidBaoCaoGia());
                services.AddSingleton<ISettingProvider>(CaiDat);
                services.AddSingleton<IAbpDistributedLock>(Redis);
                services.AddSingleton(Dem.Metrics);
                services.AddSingleton<IUnitOfWorkManager>(Uow);
                services.AddSingleton<ICongKyChot>(Cong);
                services.AddSingleton<ICongDauVan>(new CongDauVanGia());
                services.AddSingleton<IKhoaBaoCao>(new KhoaPgGia());
                services.AddSingleton<IStockLedgerReportReader>(SoCai);
                services.AddSingleton<ICostPriceLookup>(GiaVon);
                services.AddSingleton<IBoGhiO>(BoGhi);
                services.AddTransient<IBoSoO, BoSoTonKhoNgay>();
                services.AddTransient<IPhanDoiChieuDem, PhanDoiChieuDemTonKhoNgay>();
                services.AddTransient<DoiChieuBaoCaoService>();
                services.AddTransient<DoiChieuDem>();
                services.AddTransient<KhungLuotChay>();
                services.AddTransient<DonLuotChet>();

                _sp = services.BuildServiceProvider();
                _worker = new WorkerGia(new AbpAsyncTimer(), _sp.GetRequiredService<IServiceScopeFactory>())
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

    // ═════════════════════════ Lượt, ngày được so ═════════════════════════

    [Fact]
    public async Task Lan_da_xong__mot_luot_Reconcile_cua_he_thong__khong_chay_lai_trong_dem()
    {
        using var m = new Moi();
        m.CoMoc(Vn(20, 1, 0));
        m.CoAnhKhop();

        await m.NhipAsync(Vn(20, 1, 10));
        await m.NhipAsync(Vn(20, 1, 15));

        var run = Assert.Single(m.Luot.TatCa);
        Assert.Equal(
            (RepRunLog.TenJob.Reconcile, PhepChieu, RepRunStatus.Succeeded, D(17), D(19), 3, 3, (Guid?)null),
            (run.JobName, run.Projection, run.Status, run.FromDate, run.ToDate, run.WindowsTotal, run.WindowsDone, run.RequestedBy));
        Assert.Equal((DateTime?)Vn(20, 1, 10), run.StartedAtUtc);
        Assert.Equal(RepRunLog.LyDoHeThong.DoiChieuDem, run.Reason);
        Assert.Equal([D(17), D(18), D(19)], m.NgayDaSo);
        Assert.Single(m.SoCai.LanQuetSoDu);
        Assert.Empty(m.Lech.TatCa);

        var log = Assert.Single(m.Log.Dong, x => x.Truong.ContainsKey("CostMs"));
        Assert.All(
            new[]
            {
                "RunId", "JobName", "Projection", "TenantId", "FromDate", "ToDate", "DurationMs", "BalanceMs", "MovementMs",
                "ReadModelMs"
            },
            ten => Assert.True(log.Truong.ContainsKey(ten), ten));
    }

    /// <summary>
    /// `D-742` ở đường worker đêm: `Error` lệch mới mang `RunId` của lượt và scope `CorrelationId`, `JobName` của nhịp; đêm
    /// sau lệch đã có dòng mở không báo lại, chỉ ngày lệch mới.
    /// </summary>
    [Fact]
    public async Task Lech__dong_mang_runId__Error_co_CorrelationId__dem_sau_khong_bao_lai_lech_cu()
    {
        using var m = new Moi();
        m.CoMoc(Vn(20, 1, 0));
        m.CoAnhKhop();
        m.SoCai.Ton = 12m;

        await m.NhipAsync();

        var run = Assert.Single(m.LuotDoiChieu);
        Assert.NotEmpty(m.Lech.TatCa);
        Assert.All(m.Lech.TatCa, x => Assert.Equal((Guid?)run.Id, x.DetectedByRunId));

        var loi = m.LogLechMoi();
        Assert.Equal([D(17), D(18), D(19)], loi.Select(x => (DateOnly)x.Truong["FactDate"]!).Distinct().Order());
        Assert.Equal(loi.Count, loi.Select(x => (x.Truong["FactDate"], x.Truong["MismatchKind"])).Distinct().Count());

        var dauNhip = Assert.Single(m.Log.Dong, x => x.Noi.Contains("bắt đầu một nhịp", StringComparison.Ordinal));
        var ma = Assert.IsType<string>(dauNhip.Truong["CorrelationId"]);
        Assert.NotEmpty(ma);
        Assert.All(loi, x =>
        {
            Assert.Equal((Guid?)run.Id, (Guid?)x.Truong["RunId"]);
            Assert.Equal(ma, x.PhamVi["CorrelationId"]);
            Assert.Equal(nameof(ReportInventoryDailyWorker), x.PhamVi["JobName"]);
        });

        // Đêm sau: ngày 18, 19 đã có dòng mở; chỉ ngày 20 (chưa có ảnh tồn) là lệch mới.
        m.Log.Dong.Clear();
        await m.NhipAsync(Vn(21, 4, 30));

        Assert.Equal(2, m.LuotDoiChieu.Count);
        Assert.Equal([D(20)], m.LogLechMoi().Select(x => (DateOnly)x.Truong["FactDate"]!).Distinct());
    }

    /// <summary>Lượt của làn trong 24 giờ kéo ngày của nó vào tập, bỏ ngày `DaChot`; lượt cũ hơn thì không.</summary>
    [Fact]
    public async Task Ngay_lan_vua_ghi_trong_24_gio()
    {
        using var m = new Moi();
        m.CoMoc(Vn(20, 1, 0));
        m.CoKyChot(D(12), D(12));
        m.CoLuot(RepRunLog.TenJob.Aggregate, Vn(20, 1, 0), D(11), D(13));
        m.CoLuot(RepRunLog.TenJob.Aggregate, Vn(19, 1, 0), D(5), D(6));
        m.CoAnhKhop();

        await m.NhipAsync();

        Assert.Equal([D(11), D(13), D(17), D(18), D(19)], m.NgayDaSo);
        // Ba đoạn liền (11, 13, 17–19) ⇒ ba bộ so ⇒ ba lần quét số dư đầu.
        Assert.Equal(3, m.SoCai.LanQuetSoDu.Count);
    }

    /// <summary>
    /// "Ngày làn vừa ghi": chỉ lượt `Aggregate` (không gồm rebuild), chỉ tới `CheckpointDate`; lượt bắt đầu trước mốc 24 giờ
    /// mà kết thúc trong 24 giờ vẫn tính.
    /// </summary>
    [Fact]
    public async Task Ngay_lan_vua_ghi__khong_gom_rebuild__chi_toi_checkpoint__ket_thuc_trong_24_gio()
    {
        using var m = new Moi();
        m.CoMoc(Vn(20, 1, 0));
        m.CoAnhKhop();
        m.CoLuot(RepRunLog.TenJob.Rebuild, Vn(20, 0, 30), D(2), D(3), Guid.NewGuid());
        m.CoLuot(RepRunLog.TenJob.Aggregate, Vn(20, 1, 0), D(5), D(8), ghiToi: D(6));
        m.CoLuot(RepRunLog.TenJob.Aggregate, Vn(19, 0, 30), D(10), D(10), ketThuc: Vn(19, 1, 30));
        m.CoLuot(RepRunLog.TenJob.Aggregate, Vn(19, 0, 30), D(13), D(13), ketThuc: Vn(19, 1, 0));

        await m.NhipAsync(Vn(20, 1, 10));

        Assert.Equal([D(5), D(6), D(10), D(17), D(18), D(19)], m.NgayDaSo);
    }

    [Fact]
    public async Task Lookback_theo_Setting__ngay_DaChot_van_so()
    {
        using var m = new Moi();
        m.CoMoc(Vn(20, 1, 0));
        m.CaiDat.GiaTri["Reporting.LookbackNgay"] = "5";
        m.CoKyChot(D(1), D(19));
        m.CoAnhKhop();

        await m.NhipAsync();

        Assert.Equal([D(15), D(16), D(17), D(18), D(19)], m.NgayDaSo);
    }

    /// <summary>TC-53, phần L3: bút toán lùi vào kỳ chốt ⇒ so ngày sớm nhất bị chạm và ngày cuối kỳ.</summary>
    [Fact]
    public async Task TC53_but_toan_lui_vao_ky_chot__L3_so_ngay_cuoi_ky()
    {
        using var m = new Moi();
        m.CoMoc(Vn(20, 1, 0));
        m.CoKyChot(D(1), D(10));
        m.CoAnhKhop();
        m.SoCai.ButToan.Add((Vn(19, 15, 0), Vn(5, 10, 0)));
        m.SoCai.Ton = 20m;

        await m.NhipAsync();

        Assert.Equal([D(5), D(10), D(17), D(18), D(19)], m.NgayDaSo);
        Assert.Contains(m.Lech.TatCa, x => x.FactDate == D(10) && x.ResolvedAtUtc is null);
        Assert.DoesNotContain(m.Lech.TatCa, x => x.FactDate == D(9));
    }

    /// <summary>
    /// Ghi lùi là ghi sau `ChotLucUtc − 15 phút` (`D-722` (2), biên commit trễ): ghi trước đó đã qua đối chiếu của lượt chốt,
    /// so lại ngày của kỳ sẽ ra lệch giả.
    /// </summary>
    [Theory]
    [InlineData(-16, false)]
    [InlineData(-14, true)]
    public async Task But_toan_chi_tinh_khi_ghi_sau_luc_chot_tru_15_phut(int phutSoVoiChot, bool so)
    {
        using var m = new Moi();
        m.CoMoc(Vn(20, 1, 0));
        m.CoKyChot(D(1), D(10), Vn(12, 9, 0));
        m.SoCai.ButToan.Add((Vn(12, 9, 0).AddMinutes(phutSoVoiChot), Vn(5, 10, 0)));

        await m.NhipAsync();

        Assert.Equal(so ? [D(5), D(10), D(17), D(18), D(19)] : [D(17), D(18), D(19)], m.NgayDaSo);
    }

    /// <summary>
    /// Cửa sổ đọc neo vào lượt đối chiếu đêm `Succeeded` gần nhất của hệ thống: Host nghỉ thì dài ra; lượt lỗi và lượt do người
    /// gọi không làm mốc; lượt mới hơn lookback thì vẫn đọc đủ lookback.
    /// </summary>
    [Theory]
    [InlineData("chua-co-luot", 30 * 24 * 60)]
    [InlineData("he-thong-6-ngay-truoc", 6 * 24 * 60 + 25)]
    [InlineData("he-thong-hom-qua", 3 * 24 * 60)]
    [InlineData("he-thong-loi", 30 * 24 * 60)]
    [InlineData("nguoi-goi", 30 * 24 * 60)]
    public async Task Cua_so_doc_lai_theo_luot_doi_chieu_truoc(string truoc, int phutLui)
    {
        using var m = new Moi();
        m.CoMoc(Vn(20, 1, 0));

        // Kỳ chốt từ trước cửa sổ để lần đọc sổ cái dùng đúng đầu cửa sổ.
        m.CoKyChot(D(1), D(2), new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc));

        if (truoc != "chua-co-luot")
        {
            var batDau = truoc == "he-thong-hom-qua" ? Vn(19, 1, 0) : Vn(14, 1, 0);
            m.CoLuot(
                RepRunLog.TenJob.Reconcile, batDau, D(11), D(13),
                truoc == "nguoi-goi" ? Guid.NewGuid() : null, truoc != "he-thong-loi");
        }

        await m.NhipAsync(Vn(20, 1, 10));

        Assert.Equal(Vn(20, 1, 10).AddMinutes(-phutLui), Assert.Single(m.SoCai.CuaSoDaHoi));
    }

    // ═════════════════════════ Khi nào chạy ═════════════════════════

    /// <summary>
    /// Làn bắt đầu ngày 20, xong 00:30 ngày 21, rồi L1 đêm 21 lỗi: trước 04:30 L3 không so, từ 04:30 có so. Xét bằng
    /// `LastSuccessAtUtc` thì lượt 01:05 đã so.
    /// </summary>
    [Fact]
    public async Task Moc_lan_xong_00_30_hom_sau_roi_L1_loi__cho_toi_04_30()
    {
        using var m = new Moi();
        m.CoMoc(Vn(20, 1, 0), Vn(21, 0, 30));
        m.CoAnhKhop();
        m.BoGhi.Khi = _ => throw new InvalidOperationException("L1 hỏng");

        await m.NhipAsync(Vn(21, 1, 5));
        await m.NhipAsync(Vn(21, 4, 29));

        Assert.Empty(m.LuotDoiChieu);
        Assert.Contains(m.Luot.TatCa, x => x.JobName == RepRunLog.TenJob.Aggregate && x.Status == RepRunStatus.Failed);

        await m.NhipAsync(Vn(21, 4, 30));

        Assert.Equal((DateTime?)Vn(21, 4, 30), Assert.Single(m.LuotDoiChieu).StartedAtUtc);
    }

    /// <summary>Làn bỏ nhịp ở bước lập tập ngày (khoá kỳ chốt bận) nên không bao giờ xong.</summary>
    [Theory]
    [InlineData(4, 29, false)]
    [InlineData(4, 30, true)]
    [InlineData(4, 59, true)]
    [InlineData(5, 0, false)]
    public async Task Lan_chua_xong__chi_tu_04_30_toi_truoc_05_00(int gio, int phut, bool chay)
    {
        using var m = new Moi();
        m.CoAnh(D(19));
        m.Cong.KhiGhi = () => throw new BusinessException(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa)
            .WithData("khoa", "report:pg:ky-chot");

        await m.NhipAsync(Vn(20, gio, phut));

        Assert.Equal(chay ? 1 : 0, m.LuotDoiChieu.Count);
    }

    /// <summary>L1 xong đúng 05:00 ⇒ đêm đó không có L3; xong 04:59 ⇒ có.</summary>
    [Theory]
    [InlineData(4, 59, 1)]
    [InlineData(5, 0, 0)]
    public async Task L3_chi_bat_dau_truoc_han_khung(int gio, int phut, int soLuot)
    {
        using var m = new Moi();
        m.CoAnh(D(18));
        m.BoGhi.Khi = _ => m.DongHo.Now = Vn(20, gio, phut);

        await m.NhipAsync(Vn(20, 4, 40));

        Assert.Equal(soLuot, m.LuotDoiChieu.Count);
    }

    /// <summary>L3 chỉ BẮT ĐẦU trước 05:00: chờ khoá làn mà quá hạn thì thôi.</summary>
    [Fact]
    public async Task Cho_khoa_lan_qua_05_00__khong_bat_dau()
    {
        using var m = new Moi();
        m.CoMoc(Vn(20, 1, 0));
        m.Redis.Ban = _ =>
        {
            m.DongHo.Now = Vn(20, 5, 0);
            return false;
        };

        await m.NhipAsync(Vn(20, 4, 59));

        Assert.Empty(m.Luot.TatCa);
        Assert.Empty(m.SoCai.LanPhatSinh);
    }

    /// <summary>Kiểm lại dưới khoá: Host khác vừa so xong trong lúc chờ thì không so lần hai.</summary>
    [Fact]
    public async Task Host_khac_so_xong_trong_luc_cho_khoa__khong_so_lan_hai()
    {
        using var m = new Moi();
        m.CoMoc(Vn(20, 1, 0));
        m.Redis.Ban = _ =>
        {
            m.CoLuot(RepRunLog.TenJob.Reconcile, Vn(20, 1, 9), D(19), D(19));
            return false;
        };

        await m.NhipAsync(Vn(20, 1, 10));

        Assert.Equal((DateTime?)Vn(20, 1, 9), Assert.Single(m.LuotDoiChieu).StartedAtUtc);
        Assert.Empty(m.SoCai.LanPhatSinh);
    }

    [Fact]
    public async Task Cong_tac_tat__khong_doi_chieu()
    {
        using var m = new Moi { CongTac = false };
        m.CoMoc(Vn(20, 1, 0));

        await m.NhipAsync(Vn(20, 4, 40));

        Assert.Empty(m.Luot.TatCa);
        Assert.Empty(m.SoCai.LanPhatSinh);
    }

    // ═════════════════════════ Thử lại, lượt tay (TC-58 (v)), khoá ═════════════════════════

    [Fact]
    public async Task TC58_v_L3_loi_ca_dem__dung_3_luot_roi_thoi__log_Error__dem_sau_chay_lai()
    {
        using var m = new Moi();
        m.CoMoc(Vn(20, 1, 0));
        m.SoCai.KhiPhatSinh = _ => throw new InvalidOperationException("hỏng");

        for (var i = 0; i < 6; i++)
        {
            await m.NhipAsync(Vn(20, 1, 10 + 5 * i));
        }

        Assert.Equal(3, m.LuotDoiChieu.Count);
        Assert.All(m.LuotDoiChieu, x => Assert.Equal((RepRunStatus.Failed, true), (x.Status, x.LastErrorCode is not null)));
        Assert.Equal(3, m.Dem.Loi("ton-kho-ngay"));

        var du = Assert.Single(m.Log.Dong, x => x.Muc == LogLevel.Error && x.Noi.Contains("đủ 3 lượt", StringComparison.Ordinal));
        Assert.True(du.Truong.ContainsKey("LastErrorCode"));

        m.SoCai.KhiPhatSinh = null;
        await m.NhipAsync(Vn(21, 4, 30));

        Assert.Equal(RepRunStatus.Succeeded, m.LuotDoiChieu.Single(x => x.StartedAtUtc == Vn(21, 4, 30)).Status);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TC58_v_luot_do_nguoi_goi_khong_lam_L3_bo_dem(bool thanhCong)
    {
        using var m = new Moi();
        m.CoMoc(Vn(20, 1, 0));

        for (var i = 0; i < 3; i++)
        {
            m.CoLuot(RepRunLog.TenJob.Reconcile, Vn(20, 0, 30), D(19), D(19), Guid.NewGuid(), thanhCong);
        }

        await m.NhipAsync(Vn(20, 1, 10));

        Assert.Single(m.LuotDoiChieu, x => x.RequestedBy is null);
    }

    [Fact]
    public async Task Loi_o_ngay_thu_hai__PartiallySucceeded__giu_ngay_da_commit()
    {
        using var m = new Moi();
        m.CoMoc(Vn(20, 1, 0));
        m.SoCai.KhiPhatSinh = tu =>
        {
            if (NgayKinhDoanh.TuUtc(tu, 7) == D(18))
            {
                throw new InvalidOperationException("hỏng");
            }
        };

        await m.NhipAsync();

        var run = Assert.Single(m.LuotDoiChieu);
        Assert.Equal((RepRunStatus.PartiallySucceeded, 3, 1, (DateOnly?)D(17)),
            (run.Status, run.WindowsTotal, run.WindowsDone, run.CheckpointDate));
    }

    [Fact]
    public async Task Khoa_lan_dang_ban__khong_dong_luot__lock_skipped__nhip_sau_so()
    {
        using var m = new Moi();
        m.CoMoc(Vn(20, 1, 0));
        m.Redis.Ban = ten => ten == ReportingLockKeys.Aggregate(null, PhepChieu);

        await m.NhipAsync(Vn(20, 1, 10));

        Assert.Empty(m.LuotDoiChieu);
        Assert.Equal(1L, m.Dem.BoNhip);

        m.Redis.Ban = _ => false;
        await m.NhipAsync(Vn(20, 1, 15));

        Assert.Single(m.LuotDoiChieu);
    }

    [Fact]
    public async Task Het_han_khoa_doi_chieu_o_ngay_dau__khong_dong_luot__khong_tinh_vao_3_luot()
    {
        using var m = new Moi();
        m.CoMoc(Vn(20, 1, 0));
        m.Cong.KhiDoiChieu = () => throw new BusinessException(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa)
            .WithData("khoa", "report:pg:doi-chieu");

        for (var i = 0; i < 4; i++)
        {
            await m.NhipAsync(Vn(20, 1, 10 + 5 * i));
        }

        Assert.Empty(m.LuotDoiChieu);
        Assert.Equal(4L, m.Dem.HetHanKhoa);

        m.Cong.KhiDoiChieu = null;
        await m.NhipAsync(Vn(20, 1, 40));

        Assert.Single(m.LuotDoiChieu);
    }

    /// <summary>Hết hạn khoá 3203 sau khi đã so một ngày: lượt `PartiallySucceeded`, CÓ tính vào trần 3 lượt.</summary>
    [Fact]
    public async Task Het_han_khoa_sau_mot_ngay__PartiallySucceeded__tinh_vao_3_luot()
    {
        using var m = new Moi();
        m.CoMoc(Vn(20, 1, 0));
        var lan = 0;
        m.Cong.KhiDoiChieu = () =>
        {
            if (++lan % 2 == 0)
            {
                throw new BusinessException(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa).WithData("khoa", "report:pg:doi-chieu");
            }
        };

        for (var i = 0; i < 5; i++)
        {
            await m.NhipAsync(Vn(20, 1, 10 + 5 * i));
        }

        Assert.Equal(3, m.LuotDoiChieu.Count);
        Assert.All(m.LuotDoiChieu, x => Assert.Equal(
            (RepRunStatus.PartiallySucceeded, 1, eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa),
            (x.Status, x.WindowsDone, x.LastErrorCode)));
        Assert.Equal(3L, m.Dem.HetHanKhoa);
        Assert.Equal(3, m.Log.Dong.Count(x => x.Muc == LogLevel.Warning && (x.Truong.GetValueOrDefault("LockKey") as string) == "report:pg:doi-chieu"));
        Assert.Single(m.Log.Dong, x => x.Muc == LogLevel.Error && x.Noi.Contains("đủ 3 lượt", StringComparison.Ordinal));
    }

    /// <summary>Hỏng ngay lúc lập tập ngày: vẫn một dòng `Failed` (ngày hôm qua) để đếm được trần 3 lượt.</summary>
    [Fact]
    public async Task Loi_luc_lap_tap_ngay__dong_Failed_cua_hom_qua()
    {
        using var m = new Moi();
        m.CoMoc(Vn(20, 1, 0));
        m.CoKyChot(D(1), D(10));
        m.SoCai.KhiTimSomNhat = () => throw new InvalidOperationException("hỏng");

        await m.NhipAsync();

        var run = Assert.Single(m.LuotDoiChieu);
        Assert.Equal(
            (RepRunStatus.Failed, D(19), D(19), 1, 0),
            (run.Status, run.FromDate, run.ToDate, run.WindowsTotal, run.WindowsDone));
        Assert.Equal(1, m.Dem.Loi("ton-kho-ngay"));
        Assert.Single(m.Log.Dong, x => x.Muc == LogLevel.Error && (x.Truong.GetValueOrDefault("RunId") as Guid?) == run.Id);
    }

    // ═════════════════════════ Hàm thuần, trần lời gọi giá vốn, đăng ký ═════════════════════════

    [Fact]
    public void KyChotBiCham_ngay_som_nhat_va_ngay_cuoi_moi_ky()
    {
        var kyChot = new List<KyDaChot>
        {
            new(Guid.NewGuid(), D(1), D(5), Vn(6, 9, 0)),
            new(Guid.NewGuid(), D(8), D(10), Vn(11, 9, 0))
        };

        Assert.Equal([D(3), D(5), D(10)], TapNgayDoiChieu.KyChotBiCham(D(20), D(3), kyChot));
        Assert.Equal([D(8), D(10)], TapNgayDoiChieu.KyChotBiCham(D(20), D(6), kyChot));
        Assert.Empty(TapNgayDoiChieu.KyChotBiCham(D(20), D(11), kyChot));
        Assert.Empty(TapNgayDoiChieu.KyChotBiCham(D(20), null, kyChot));
        // Không bao giờ quá hôm qua.
        Assert.Equal([D(8)], TapNgayDoiChieu.KyChotBiCham(D(10), D(6), kyChot));
    }

    [Fact]
    public void Tap_ngay_khong_bao_gio_qua_hom_qua()
        => Assert.Equal(
            [D(8), D(9)],
            TapNgayDoiChieu.Tinh(D(10), 1, [(D(8), D(12))], [D(10), D(11)], []));

    /// <summary>Nợ #2 của `N328`: khoảng dài không được dồn hơn 62.000 mục vào một lời gọi; mỗi SKU vẫn một lời gọi.</summary>
    [Theory]
    [InlineData(31, 2_000)]
    [InlineData(366, 169)]
    public async Task Gia_von_chia_loi_goi_theo_tran_muc(int soNgay, int soSkuMoiLoiGoi)
    {
        var giaVon = new GiaVonGia();
        var soSku = soSkuMoiLoiGoi + 1;
        var ngay = new DateOnly(2025, 1, 1);
        var boSo = new BoSoTonKhoNgay(
            new SoCaiNhieuSku(soSku), giaVon, new CongDocAnhGia(new RepoBaoCaoGia<RptInventoryDailySnapshot>()),
            new DongHoBaoCaoGia(Vn(20, 1, 0)), Microsoft.Extensions.Options.Options.Create(new ReportingOptions()));

        await boSo.SoNgayAsync(ngay, ngay.AddDays(soNgay - 1), []);

        Assert.Equal([soSkuMoiLoiGoi * soNgay, soNgay], giaVon.LoiGoi.Select(x => x.Count));
        Assert.All(giaVon.LoiGoi, x => Assert.InRange(x.Count, 1, 62_000));
        var moiLoiGoi = giaVon.LoiGoi.Select(x => x.Select(y => y.Sku).Distinct().ToList()).ToList();
        Assert.Equal(soSku, moiLoiGoi.Sum(x => x.Count));
        Assert.Equal(soSku, moiLoiGoi.SelectMany(x => x).Distinct().Count());
    }

    private sealed class SoCaiNhieuSku(int soSku) : IStockLedgerReportReader
    {
        public Task<DateTime?> GetEarliestOccurredAsync(
            DateTime recordedFromUtc, DateTime? occurredBeforeUtc = null, CancellationToken ct = default)
            => Task.FromResult<DateTime?>(null);

        public Task<IReadOnlyList<StockBalanceDto>> GetBalancesAsync(DateTime beforeUtc, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<StockBalanceDto>>(Enumerable.Range(0, soSku)
                .Select(i => new StockBalanceDto
                {
                    WarehouseId = Kho, Sku = $"S{i:0000}", OnHand = 1m, Reserved = 0m, Holding = 0m, Damaged = 0m
                })
                .ToList());

        public Task<IReadOnlyList<StockMovementTotalDto>> GetMovementTotalsAsync(
            DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<StockMovementTotalDto>>([]);
    }

    /// <summary>Thiếu đăng ký thì L3 im lặng không chạy.</summary>
    [Fact]
    public void Phan_TonKhoNgay_dang_ky_theo_quy_uoc_ABP()
    {
        Assert.True(typeof(ITransientDependency).IsAssignableFrom(typeof(PhanDoiChieuDemTonKhoNgay)));
        Assert.True(typeof(ITransientDependency).IsAssignableFrom(typeof(DoiChieuDem)));
        var expose = Assert.Single(typeof(PhanDoiChieuDemTonKhoNgay)
            .GetCustomAttributes(typeof(ExposeServicesAttribute), false).Cast<ExposeServicesAttribute>());
        Assert.Contains(typeof(IPhanDoiChieuDem), expose.ServiceTypes);
    }
}
