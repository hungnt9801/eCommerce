using System.Reflection;
using eCommerce.Application.Sales;
using eCommerce.Messaging.Idempotency;
using eCommerce.Orders;
using eCommerce.PaymentHub;
using eCommerce.Sales;
using eCommerce.Tests.AddressSync.HaTang;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Data;
using Volo.Abp.Linq;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Threading;
using Volo.Abp.Timing;

namespace eCommerce.Tests.Sales;

/// <summary>
/// `SAL-006` lát `W30-2f` — job đối soát hoàn qua cổng (`D-671`): TC-17, TC-36, TC-50 (vi), TC-51 (iv). Nhiều tenant và DB thật đo ở
/// `eCommerce.IntegrationTests` (repository trong bộ nhớ không lọc tenant).
/// </summary>
public class ReturnRefundReconcileJobTests
{
    private const string Overdue = "sales_refund_unknown_total|channel=web,result=overdue|1";
    private const string UnknownMoi = "sales_refund_unknown_total|channel=web,result=unknown|1";

    private sealed class DongHo(DateTime utc) : IClock
    {
        public DateTime Now { get; set; } = utc;
        public DateTimeKind Kind => DateTimeKind.Utc;
        public bool SupportsMultipleTimezone => false;
        public DateTime Normalize(DateTime dateTime) => dateTime;
        public DateTime ConvertToUserTime(DateTime dateTime) => dateTime;
        public DateTimeOffset ConvertToUserTime(DateTimeOffset dateTime) => dateTime;
        public DateTime ConvertToUtc(DateTime dateTime) => dateTime;
    }

    private sealed class LocGia : IDataFilter
    {
        public IDisposable Enable<TFilter>() where TFilter : class => new DisposeAction(() => { });
        public IDisposable Disable<TFilter>() where TFilter : class => new DisposeAction(() => { });
        public bool IsEnabled<TFilter>() where TFilter : class => true;
    }

    private sealed class NhatKy<T> : ILogger<T>
    {
        public List<(LogLevel Muc, string Tin)> Dong { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Dong.Add((logLevel, formatter(state, exception)));
    }

    private sealed class Bo : IDisposable
    {
        public BoHoanQuaCong H { get; } = new();
        public DongHo Gio { get; } = new(new DateTime(2026, 12, 25, 8, 1, 0, DateTimeKind.Utc));
        public KhoaPhanTanGia KhoaJob { get; } = new();
        public NhatKy<ReturnRefundReconcileJob> Log { get; } = new();
        public InMemoryIdempotencyStore Kho { get; } = new();
        public ReturnRefundReconcileJob Job { get; }

        public Bo()
        {
            Job = new ReturnRefundReconcileJob(
                H.Phieu, H.LanHoan, H.XuLy, H.Cong, KhoaJob, new IdempotencyGuard(Kho, KhoaJob, Gio), H.Correlation, H.Uow,
                new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance), new LocGia(),
                new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()), Gio, Log, H.Metrics);
        }

        /// <summary>Một lần hoàn qua cổng đã gửi từ <paramref name="tuoi"/> trước, đang `Processing` hoặc `Unknown`.</summary>
        public OrderRefund Them(TimeSpan tuoi, bool chuaRo = false, decimal soTien = 200_000m)
        {
            var lan = OrderRefund.QuaCong(
                Guid.NewGuid(), H.P, 1, soTien, new GiaoDichDaHoan(Guid.NewGuid(), Guid.NewGuid(), "vnpay"), "c", Gio.Now - tuoi);
            H.P.BatDauHoanQuaCong();
            if (chuaRo)
            {
                lan.GhiKetQuaCong(new KetQuaHoanQuaCong(OrderRefundStatus.Unknown));
                H.P.GhiKetQuaHoanQuaCong(OrderRefundStatus.Unknown, soTien, 200_000m);
            }

            H.LanHoan.Them(lan);
            return lan;
        }

        public void SangNhipSau() => Gio.Now += ReturnRefundReconcileJob.Nhip + TimeSpan.FromSeconds(1);

        public void Dispose() => H.Dispose();
    }

    private static readonly TimeSpan Gia20Phut = TimeSpan.FromMinutes(20);
    private static readonly TimeSpan Gia25Gio = TimeSpan.FromHours(25);

    // ── Tuổi ──────────────────────────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData(1)]
    [InlineData(15)]        // đúng mốc: còn có thể đang chờ cổng
    public async Task Processing_chua_qua_15_phut__khong_hoi__khong_ghi(int phut)
    {
        using var bo = new Bo();
        var lan = bo.Them(TimeSpan.FromMinutes(phut));

        Assert.Equal(0, await bo.Job.ChayAsync());

        Assert.Empty(bo.H.Cong.DaHoi);
        Assert.Equal(OrderRefundStatus.Processing, lan.Status);
        Assert.Empty(bo.H.LichSuTien);
    }

    // ── Có kết luận ───────────────────────────────────────────────────────────────────────────────

    /// <summary>TC-51 (iv), `D-671` (1): `PayRefunds` đã biết kết quả ⇒ đi thẳng tới đó, không ghé `Unknown`.</summary>
    [Fact]
    public async Task TC51_iv_Processing_qua_han_cho__PayRefunds_da_tra__mot_dong_lich_su_Succeeded__unknown_0__0_lenh_hoan()
    {
        using var bo = new Bo();
        var lan = bo.Them(Gia20Phut);

        Assert.Equal(0, await bo.Job.ChayAsync());

        Assert.Equal((OrderRefundStatus.Succeeded, ReturnRefundStatus.Succeeded, 200_000m), (lan.Status, bo.H.P.RefundStatus, bo.H.P.RefundedAmount));
        var ls = Assert.Single(bo.H.LichSuTien);
        Assert.Equal(("Reconciliation", (Guid?)null, "KET_QUA_CONG", ReturnRefundReconcileJob.TenJob), (ls.ActorType, ls.ActorId, ls.ReasonCode, ls.ReasonText));
        Assert.Equal([lan.PaymentRefundId!.Value], bo.H.Cong.DaHoi);
        Assert.Empty(bo.H.Cong.DaGui);
        Assert.Empty(bo.H.Cong.DaChuanBi);
        Assert.Equal(["HoanTien"], bo.H.SuKien.DaPhat.Select(x => x.Ten));
        Assert.Equal(["sales_refunded_minor_units_total|channel=web,result=succeeded|200000"], bo.H.Metric);
    }

    [Fact]
    public async Task TC50_vi_lan_Unknown_da_tra_ma_tong_con_thieu__Pending()
    {
        using var bo = new Bo();
        var lan = bo.Them(Gia20Phut, chuaRo: true, soTien: 50_000m);

        await bo.Job.ChayAsync();

        Assert.Equal((OrderRefundStatus.Succeeded, ReturnRefundStatus.Pending, 50_000m), (lan.Status, bo.H.P.RefundStatus, bo.H.P.RefundedAmount));
        Assert.Single(bo.H.LichSuTien);
    }

    [Fact]
    public async Task PayRefunds_da_tu_choi__job_ghi_Failed_va_KHONG_NEM()
    {
        using var bo = new Bo();
        var lan = bo.Them(Gia20Phut);
        bo.H.Cong.KetQua = PaymentRefundOutcomeStatus.Failed;
        bo.H.Cong.MaLoiCong = "94";

        Assert.Equal(0, await bo.Job.ChayAsync());

        Assert.Equal((OrderRefundStatus.Failed, "94", ReturnRefundStatus.Failed), (lan.Status, lan.FailureCode, bo.H.P.RefundStatus));
        Assert.Equal(["sales_refunded_minor_units_total|channel=web,result=failed|200000"], bo.H.Metric);
    }

    // ── Chưa có kết luận ──────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task TC17_chua_ro__Unknown_mot_lan__moi_nhip_hoi_dung_1_lan__unknown_khong_tang_them()
    {
        using var bo = new Bo();
        var lan = bo.Them(Gia20Phut);
        bo.H.Cong.KetQua = PaymentRefundOutcomeStatus.Unknown;

        await bo.Job.ChayAsync();
        Assert.Equal((OrderRefundStatus.Unknown, ReturnRefundStatus.Unknown), (lan.Status, bo.H.P.RefundStatus));
        Assert.Single(bo.H.Cong.DaHoi);

        bo.SangNhipSau();
        await bo.Job.ChayAsync();

        Assert.Equal(2, bo.H.Cong.DaHoi.Count);
        Assert.Single(bo.H.LichSuTien);
        Assert.Single(bo.H.Metric, UnknownMoi);
        Assert.DoesNotContain(bo.H.Metric, x => x.Contains("overdue", StringComparison.Ordinal));
        Assert.Empty(bo.H.Cong.DaGui);
    }

    [Fact]
    public async Task Khong_hoi_duoc__Unknown__khong_bao_gio_Failed()
    {
        using var bo = new Bo();
        var lan = bo.Them(Gia20Phut);
        bo.H.Cong.NemKhiHoi = new TimeoutException();

        Assert.Equal(0, await bo.Job.ChayAsync());

        Assert.Equal((OrderRefundStatus.Unknown, ReturnRefundStatus.Unknown), (lan.Status, bo.H.P.RefundStatus));
        Assert.Contains(bo.Log.Dong, x => x.Muc == LogLevel.Error && x.Tin.Contains("SAL-006-DOI-SOAT-HOI", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Dong_khong_co_PaymentRefundId__Unknown__khong_hoi()
    {
        using var bo = new Bo();
        var lan = bo.Them(Gia20Phut);
        BoHoanQuaCong.Dat(lan, nameof(OrderRefund.PaymentRefundId), null);

        await bo.Job.ChayAsync();

        Assert.Equal(OrderRefundStatus.Unknown, lan.Status);
        Assert.Empty(bo.H.Cong.DaHoi);
    }

    // ── Quá 24 giờ ────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Unknown_25_gio__moi_nhip_overdue_1__hai_nhip_la_2__unknown_khong_tang__khong_ghi()
    {
        using var bo = new Bo();
        bo.Them(Gia25Gio, chuaRo: true);
        bo.H.Cong.KetQua = PaymentRefundOutcomeStatus.Unknown;

        await bo.Job.ChayAsync();
        bo.SangNhipSau();
        await bo.Job.ChayAsync();

        Assert.Equal([Overdue, Overdue], bo.H.Metric);
        Assert.Empty(bo.H.LichSuTien);
        Assert.Equal(2, bo.Log.Dong.Count(x => x.Muc == LogLevel.Error && x.Tin.Contains("SAL-006-HOAN-QUA-HAN", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData(23)]
    [InlineData(24)]        // đúng mốc: chưa quá hạn
    public async Task Unknown_chua_qua_24_gio__khong_overdue(int gio)
    {
        using var bo = new Bo();
        bo.Them(TimeSpan.FromHours(gio), chuaRo: true);
        bo.H.Cong.KetQua = PaymentRefundOutcomeStatus.Unknown;

        await bo.Job.ChayAsync();

        Assert.Empty(bo.H.Metric);
    }

    [Fact]
    public async Task Qua_24_gio_nhung_co_ket_luan__khong_overdue()
    {
        using var bo = new Bo();
        bo.Them(Gia25Gio, chuaRo: true);

        await bo.Job.ChayAsync();

        Assert.DoesNotContain(bo.H.Metric, x => x.Contains("overdue", StringComparison.Ordinal));
    }

    /// <summary>`D-671` (4): khoản kẹt vì không ghi được cũng là chưa kết luận.</summary>
    [Theory]
    [InlineData(PaymentRefundOutcomeStatus.Succeeded)]
    [InlineData(PaymentRefundOutcomeStatus.Unknown)]
    public async Task Ghi_hong_o_dong_25_gio__van_overdue_1__so_loi_1(PaymentRefundOutcomeStatus traLoi)
    {
        using var bo = new Bo();
        bo.Them(Gia25Gio);
        bo.H.Cong.KetQua = traLoi;
        bo.H.LanHoan.NemKhiSua = new InvalidOperationException("DB hỏng lúc ghi");

        Assert.Equal(1, await bo.Job.ChayAsync());

        Assert.Equal([Overdue], bo.H.Metric);
    }

    [Fact]
    public async Task Ghi_hong_o_dong_20_phut__so_loi_1__khong_overdue()
    {
        using var bo = new Bo();
        bo.Them(Gia20Phut);
        bo.H.LanHoan.NemKhiSua = new InvalidOperationException("DB hỏng lúc ghi");

        Assert.Equal(1, await bo.Job.ChayAsync());

        Assert.Empty(bo.H.Metric);
    }

    // ── Cửa sổ idempotency, khoá job, correlation ─────────────────────────────────────────────────

    [Fact]
    public async Task Cung_cua_so_15_phut__khong_chay_lai__sang_cua_so_sau_thi_chay()
    {
        using var bo = new Bo();
        bo.Them(Gia20Phut, chuaRo: true);
        bo.H.Cong.KetQua = PaymentRefundOutcomeStatus.Unknown;

        await bo.Job.ChayAsync();
        bo.Gio.Now += TimeSpan.FromMinutes(10);      // 08:11, cùng cửa sổ kết thúc 08:15
        await bo.Job.ChayAsync();
        Assert.Single(bo.H.Cong.DaHoi);

        bo.Gio.Now += TimeSpan.FromMinutes(5);       // 08:16
        await bo.Job.ChayAsync();
        Assert.Equal(2, bo.H.Cong.DaHoi.Count);
    }

    [Fact]
    public async Task TC36_khoa_job_ban__khong_NEM__log_va_metric_lock_skipped__khong_hoi()
    {
        using var bo = new Bo();
        var lan = bo.Them(Gia20Phut);
        bo.KhoaJob.LuonBan = true;

        Assert.Equal(0, await bo.Job.ChayAsync());

        Assert.Empty(bo.H.Cong.DaHoi);
        Assert.Equal(OrderRefundStatus.Processing, lan.Status);
        Assert.Equal(["lock_skipped_total|module=sales|1"], bo.H.Metric);
        Assert.Contains(bo.Log.Dong, x => x.Muc == LogLevel.Warning && x.Tin.Contains("SAL-006-DOI-SOAT-BO-NHIP", StringComparison.Ordinal));
        Assert.Equal("messaging:job:return-refund-reconcile:host", Assert.Single(bo.KhoaJob.TenDaXin));
    }

    [Fact]
    public async Task Moi_nhip_dat_ma_tuong_quan_moi__ghi_vao_lich_su__tra_lai_sau_khi_xong()
    {
        using var bo = new Bo();
        bo.Them(Gia20Phut);

        await bo.Job.ChayAsync();

        var ma = Assert.Single(bo.H.LichSuTien).CorrelationId;
        Assert.Matches("^[0-9a-f]{32}$", ma);
        Assert.Equal("corr-2f", bo.H.Correlation.Get());
    }

    // ── Cờ `Sales:Workers:Enabled` ────────────────────────────────────────────────────────────────

    public class QuanLyWorkerGia : DispatchProxy
    {
        internal List<Type> DaThem { get; } = [];

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            Assert.Equal(nameof(IBackgroundWorkerManager.AddAsync), method!.Name);
            DaThem.Add(args![0]!.GetType());
            return Task.CompletedTask;
        }
    }

    private sealed class NhaMayLog(NhatKy<object> kho) : ILoggerFactory
    {
        public ILogger CreateLogger(string categoryName) => kho;
        public void AddProvider(ILoggerProvider provider) { }
        public void Dispose() { }
    }

    private static async Task<(List<Type> Worker, List<(LogLevel Muc, string Tin)> Log)> KhoiDongModuleAsync(SalesWorkersOptions tuyChon)
    {
        var log = new NhatKy<object>();
        var quanLy = DispatchProxy.Create<IBackgroundWorkerManager, QuanLyWorkerGia>();
        var services = new ServiceCollection();
        services.AddSingleton<IOptions<SalesWorkersOptions>>(Options.Create(tuyChon));
        services.AddSingleton<ILoggerFactory>(new NhaMayLog(log));
        services.AddSingleton(quanLy);
        services.AddTransient<AbpAsyncTimer>();
        services.AddTransient<ReturnRefundReconcileWorker>();
        services.AddTransient<ReturnOverdueWorker>();

        await new SalesApplicationModule().OnApplicationInitializationAsync(
            new ApplicationInitializationContext(services.BuildServiceProvider()));

        return (((QuanLyWorkerGia)(object)quanLy).DaThem, log.Dong);
    }

    [Fact]
    public async Task Co_worker_mac_dinh_tat__khong_dang_ky__log_Warning()
    {
        Assert.False(new SalesWorkersOptions().Enabled);

        var (worker, log) = await KhoiDongModuleAsync(new SalesWorkersOptions());

        Assert.Empty(worker);
        var canhBao = Assert.Single(log, x => x.Muc == LogLevel.Warning).Tin;
        Assert.Contains("Sales:Workers:Enabled", canhBao, StringComparison.Ordinal);
        Assert.Contains("quá hạn gửi hàng", canhBao, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Co_worker_bat__dang_ky_dung_hai_worker__khong_canh_bao()
    {
        var (worker, log) = await KhoiDongModuleAsync(new SalesWorkersOptions { Enabled = true });

        Assert.Equal([typeof(ReturnRefundReconcileWorker), typeof(ReturnOverdueWorker)], worker);
        Assert.Empty(log);
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    [InlineData(null, false)]
    public async Task Cau_hinh_Sales_Workers_Enabled__doc_dung_section(string? giaTri, bool bat)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Sales:Workers:Enabled"] = giaTri }).Build());
        var context = new ServiceConfigurationContext(services);
        var module = new SalesApplicationModule();
        typeof(AbpModule).GetProperty("ServiceConfigurationContext", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(module, context);

        module.ConfigureServices(context);

        await using var sp = services.AddOptions().BuildServiceProvider();
        Assert.Equal(bat, sp.GetRequiredService<IOptions<SalesWorkersOptions>>().Value.Enabled);
    }
}
