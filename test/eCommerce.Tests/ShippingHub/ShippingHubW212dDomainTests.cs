using System.Collections.Concurrent;
using System.Reflection;
using eCommerce.ShippingHub.Carriers;
using eCommerce.ShippingHub.Shipments;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Modularity;
using Volo.Abp.Threading;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-002` lát `W21-2d` (phiên `N253`, vai `qa`, lượt 1) — <b>tầng DOMAIN + module</b> của B3/B4: <c>CarrierShipmentStatusResult</c> (D-129, D-546 (1)), <c>ShipmentReconcileOutcome</c> + <c>ReconcileResultDto</c> (số đích danh),
/// <c>ShipmentDeliveryStateMachine.ActiveStatuses/IsReconcileEligible</c> (S25), <c>Shipment.RecordReconcileSuccess/Failure</c>, cờ <c>ShippingHubWorkersOptions</c> + đăng ký 3 worker (D-534, TC-43).
/// Phần có DB/Redis thật (reconciler, job đối soát, job nhặt lại) ở <c>eCommerce.IntegrationTests/ShippingHubW212dHostTests.cs</c>.
/// </summary>
public class ShippingHubW212dDomainTests
{
    private static readonly DateTime T0 = new(2026, 12, 14, 8, 0, 0, DateTimeKind.Utc);

    // ═════════════════════════ CarrierShipmentStatusResult (D-129, D-546 (1)) ═════════════════════════

    [Fact]
    public void CarrierShipmentStatusResult_NotFound__Success_true_Found_false_moi_truong_trang_thai_COD_null()
    {
        var r = CarrierShipmentStatusResult.NotFound();

        Assert.True(r.Success);
        Assert.False(r.Found);
        Assert.Null(r.ProviderStatusCode);
        Assert.Null(r.ProviderOccurredAtUtc);
        Assert.Null(r.CodAmount);
        Assert.Null(r.CodCurrency);
        Assert.Null(r.Reason);
        Assert.Equal(CarrierFailureKind.None, r.FailureKind);
        Assert.Null(r.FailureCode);
    }

    [Fact]
    public void CarrierShipmentStatusResult_Status__Success_Found_giu_dung_truong_va_Reason_chi_la_co()
    {
        var r = CarrierShipmentStatusResult.Status("delivered", T0, 250000m, "VND", reason: "khach vang nha");

        Assert.True(r.Success);
        Assert.True(r.Found);
        Assert.Equal("delivered", r.ProviderStatusCode);
        Assert.Equal(T0, r.ProviderOccurredAtUtc);
        Assert.Equal(250000m, r.CodAmount);
        Assert.Equal("VND", r.CodCurrency);
        Assert.Equal("khach vang nha", r.Reason);
        Assert.Equal(CarrierFailureKind.None, r.FailureKind);

        var khongLyDo = CarrierShipmentStatusResult.Status("picked", null, null, null);
        Assert.Null(khongLyDo.Reason);
        Assert.Null(khongLyDo.CodAmount);
    }

    [Fact]
    public void CarrierShipmentStatusResult_Failure__Success_false_Found_false_co_FailureKind_FailureCode_va_Reason_null()
    {
        var r = CarrierShipmentStatusResult.Failure(CarrierFailureKind.Transient, "eCommerce:Shipping:0113", "timeout");

        Assert.False(r.Success);
        Assert.False(r.Found);
        Assert.Equal(CarrierFailureKind.Transient, r.FailureKind);
        Assert.Equal("eCommerce:Shipping:0113", r.FailureCode);
        Assert.Equal("timeout", r.FailureMessage);
        Assert.Null(r.Reason);
        Assert.Null(r.ProviderStatusCode);
    }

    [Theory]
    [InlineData("success_voi_FailureKind")]
    [InlineData("success_voi_FailureCode")]
    [InlineData("found_thieu_ma")]
    [InlineData("found_ma_trang")]
    [InlineData("found_false_con_ma")]
    [InlineData("found_false_con_cod")]
    [InlineData("failure_found_true")]
    [InlineData("failure_kind_None")]
    [InlineData("failure_thieu_FailureCode")]
    [InlineData("failure_con_ma_trang_thai")]
    [InlineData("cod_khong_tien_te")]
    [InlineData("tien_te_khong_cod")]
    [InlineData("tien_te_sai_dinh_dang")]
    [InlineData("thoi_diem_Local")]
    [InlineData("reason_khi_NotFound")]
    [InlineData("reason_khi_Failure")]
    public void CarrierShipmentStatusResult_dung_sai__ArgumentException_loi_lap_trinh_D129_D546_1(string ca)
    {
        Action dung = ca switch
        {
            "success_voi_FailureKind" => () => _ = new CarrierShipmentStatusResult(true, true, "x", null, null, null, CarrierFailureKind.Transient, null, null),
            "success_voi_FailureCode" => () => _ = new CarrierShipmentStatusResult(true, true, "x", null, null, null, CarrierFailureKind.None, "E", null),
            "found_thieu_ma" => () => _ = new CarrierShipmentStatusResult(true, true, null, null, null, null, CarrierFailureKind.None, null, null),
            "found_ma_trang" => () => _ = new CarrierShipmentStatusResult(true, true, "  ", null, null, null, CarrierFailureKind.None, null, null),
            "found_false_con_ma" => () => _ = new CarrierShipmentStatusResult(true, false, "x", null, null, null, CarrierFailureKind.None, null, null),
            "found_false_con_cod" => () => _ = new CarrierShipmentStatusResult(true, false, null, null, 1m, "VND", CarrierFailureKind.None, null, null),
            "failure_found_true" => () => _ = new CarrierShipmentStatusResult(false, true, null, null, null, null, CarrierFailureKind.Transient, "E", null),
            "failure_kind_None" => () => _ = new CarrierShipmentStatusResult(false, false, null, null, null, null, CarrierFailureKind.None, "E", null),
            "failure_thieu_FailureCode" => () => _ = new CarrierShipmentStatusResult(false, false, null, null, null, null, CarrierFailureKind.Transient, " ", null),
            "failure_con_ma_trang_thai" => () => _ = new CarrierShipmentStatusResult(false, false, "x", null, null, null, CarrierFailureKind.Transient, "E", null),
            "cod_khong_tien_te" => () => _ = CarrierShipmentStatusResult.Status("x", null, 1m, null),
            "tien_te_khong_cod" => () => _ = CarrierShipmentStatusResult.Status("x", null, null, "VND"),
            "tien_te_sai_dinh_dang" => () => _ = CarrierShipmentStatusResult.Status("x", null, 1m, "vnd"),
            "thoi_diem_Local" => () => _ = CarrierShipmentStatusResult.Status("x", DateTime.SpecifyKind(T0, DateTimeKind.Local), null, null),
            "reason_khi_NotFound" => () => _ = new CarrierShipmentStatusResult(true, false, null, null, null, null, CarrierFailureKind.None, null, null, reason: "ly do"),
            "reason_khi_Failure" => () => _ = new CarrierShipmentStatusResult(false, false, null, null, null, null, CarrierFailureKind.Transient, "E", null, reason: "ly do"),
            _ => throw new InvalidOperationException(ca),
        };

        Assert.ThrowsAny<ArgumentException>(dung);
    }

    [Fact]
    public void CarrierShipmentStatusResult_COD_am__ArgumentOutOfRange_FailureKind_ngoai_enum__nem()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CarrierShipmentStatusResult.Status("x", null, -1m, "VND"));
        Assert.ThrowsAny<ArgumentException>(() => new CarrierShipmentStatusResult(false, false, null, null, null, null, (CarrierFailureKind)99, "E", null));
    }

    // ═════════════════════════ ShipmentReconcileOutcome + ReconcileResultDto (số đích danh) ═════════════════════════

    [Fact]
    public void ShipmentReconcileOutcome_dung_7_gia_tri_so_dich_danh_0_den_6__chi_them_o_cuoi()
    {
        var map = Enum.GetValues<ShipmentReconcileOutcome>().ToDictionary(v => v.ToString(), v => Convert.ToInt32(v), StringComparer.Ordinal);

        Assert.Equal(new Dictionary<string, int>
        {
            ["Applied"] = 0, ["Unchanged"] = 1, ["DiscrepancyFound"] = 2, ["CarrierFailed"] = 3, ["NotSupported"] = 4, ["Busy"] = 5, ["NotEligible"] = 6,
        }, map);
    }

    [Fact]
    public void ReconcileResultDto_dung_7_truong_va_mac_dinh()
    {
        var ten = typeof(ReconcileResultDto).GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(p => p.Name).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        Assert.Equal(["FailureCode", "IsReplay", "Outcome", "PendingConfirmStatus", "RunId", "ShipmentId", "Status"], ten);

        var d = new ReconcileResultDto();
        Assert.Equal(Guid.Empty, d.ShipmentId);
        Assert.Equal(ShipmentReconcileOutcome.Applied, d.Outcome);
        Assert.Null(d.PendingConfirmStatus);
        Assert.Null(d.RunId);
        Assert.Null(d.FailureCode);
        Assert.False(d.IsReplay);
    }

    // ═════════════════════════ ShipmentDeliveryStateMachine.ActiveStatuses / IsReconcileEligible (S25) ═════════════════════════

    [Fact]
    public void ActiveStatuses_dung_7_trang_thai_Created_den_Returning__khong_Draft_Submitting_SubmitFailed_va_hap_thu()
    {
        Assert.Equal(
            [ShipmentStatus.Created, ShipmentStatus.PickedUp, ShipmentStatus.InTransit, ShipmentStatus.OutForDelivery, ShipmentStatus.DeliveryFailed, ShipmentStatus.Redelivery, ShipmentStatus.Returning],
            ShipmentDeliveryStateMachine.ActiveStatuses.OrderBy(s => (int)s).ToArray());
        Assert.All(ShipmentDeliveryStateMachine.ActiveStatuses, s => Assert.True(ShipmentDeliveryStateMachine.IsActive(s)));
    }

    [Theory]
    [InlineData(ShipmentStatus.Created, true)]
    [InlineData(ShipmentStatus.PickedUp, true)]
    [InlineData(ShipmentStatus.InTransit, true)]
    [InlineData(ShipmentStatus.OutForDelivery, true)]
    [InlineData(ShipmentStatus.DeliveryFailed, true)]
    [InlineData(ShipmentStatus.Redelivery, true)]
    [InlineData(ShipmentStatus.Returning, true)]
    [InlineData(ShipmentStatus.Draft, false)]
    [InlineData(ShipmentStatus.Submitting, false)]
    [InlineData(ShipmentStatus.SubmitFailed, false)]
    [InlineData(ShipmentStatus.Delivered, false)]
    [InlineData(ShipmentStatus.Returned, false)]
    [InlineData(ShipmentStatus.Cancelled, false)]
    public void IsReconcileEligible_S25__co_ma_hang_chi_Created_den_Returning_la_true(ShipmentStatus status, bool mongDoi)
        => Assert.Equal(mongDoi, ShipmentDeliveryStateMachine.IsReconcileEligible(status, "TRK-1"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void IsReconcileEligible_S25__ma_hang_rong_thi_false_o_moi_trang_thai(string? ma)
        => Assert.All(Enum.GetValues<ShipmentStatus>(), s => Assert.False(ShipmentDeliveryStateMachine.IsReconcileEligible(s, ma)));

    // ═════════════════════════ Shipment.RecordReconcileSuccess / Failure / CoTheDoiSoat ═════════════════════════

    private static Shipment VanDon(ShipmentStatus status, string? maHang = "TRK-1", int daDem = 0)
    {
        var orderId = Guid.NewGuid();
        var s = new Shipment(Guid.NewGuid(), tenantId: null, orderId, "DH-002", 1, "pos", "ghn",
            ShipmentCodes.TaoClientOrderCode(orderId, 1), codAmount: 250000m, codCurrency: "VND", T0);
        void Dat(string ten, object? v) => typeof(Shipment).GetProperty(ten, BindingFlags.Public | BindingFlags.Instance)!.SetValue(s, v);
        Dat(nameof(Shipment.Status), status);
        Dat(nameof(Shipment.ProviderTrackingCode), maHang);
        Dat(nameof(Shipment.ReconcileAttemptCount), daDem);
        return s;
    }

    [Fact]
    public void RecordReconcileSuccess__dem_ve_0_va_dat_LastReconciledAtUtc_khong_doi_Status_FailureReason()
    {
        var s = VanDon(ShipmentStatus.InTransit, daDem: 4);
        s.RecordReconcileFailure("0113: timeout");
        var truocStatus = s.Status;

        s.RecordReconcileSuccess(T0.AddHours(1));

        Assert.Equal(0, s.ReconcileAttemptCount);                       // đếm thất bại LIÊN TIẾP
        Assert.Equal(T0.AddHours(1), s.LastReconciledAtUtc);
        Assert.Equal(truocStatus, s.Status);
        Assert.Equal("0113: timeout", s.FailureReason);                 // không xoá lý do (cột của giai đoạn lỗi)
    }

    [Fact]
    public void RecordReconcileSuccess__thoi_diem_Local_ArgumentException_khong_doi_gi()
    {
        var s = VanDon(ShipmentStatus.InTransit, daDem: 3);

        Assert.Throws<ArgumentException>(() => s.RecordReconcileSuccess(DateTime.SpecifyKind(T0, DateTimeKind.Local)));

        Assert.Equal(3, s.ReconcileAttemptCount);
        Assert.Null(s.LastReconciledAtUtc);
    }

    [Fact]
    public void RecordReconcileFailure__tang_dem_tra_ve_so_sau_khi_tang_ghi_FailureReason_khong_doi_LastReconciledAtUtc_Status()
    {
        var s = VanDon(ShipmentStatus.OutForDelivery);
        s.RecordReconcileSuccess(T0);

        var n1 = s.RecordReconcileFailure("lan 1");
        var n2 = s.RecordReconcileFailure("lan 2");

        Assert.Equal(1, n1);
        Assert.Equal(2, n2);
        Assert.Equal(2, s.ReconcileAttemptCount);
        Assert.Equal("lan 2", s.FailureReason);
        Assert.Equal(T0, s.LastReconciledAtUtc);                        // chỉ dời khi gọi THÀNH CÔNG
        Assert.Equal(ShipmentStatus.OutForDelivery, s.Status);
        Assert.Null(s.FailureCode);
    }

    [Fact]
    public void RecordReconcileFailure__FailureReason_qua_dai_ArgumentException_va_khong_tang_dem()
    {
        var s = VanDon(ShipmentStatus.InTransit);

        Assert.Throws<ArgumentException>(() => s.RecordReconcileFailure(new string('x', ShippingHubConsts.FailureReasonMaxLength + 1)));

        Assert.Equal(0, s.ReconcileAttemptCount);
    }

    [Theory]
    [InlineData(ShipmentStatus.Created, "TRK", true)]
    [InlineData(ShipmentStatus.Returning, "TRK", true)]
    [InlineData(ShipmentStatus.Delivered, "TRK", false)]
    [InlineData(ShipmentStatus.Returned, "TRK", false)]
    [InlineData(ShipmentStatus.Cancelled, "TRK", false)]
    [InlineData(ShipmentStatus.SubmitFailed, "TRK", false)]
    [InlineData(ShipmentStatus.InTransit, null, false)]
    [InlineData(ShipmentStatus.InTransit, "", false)]
    public void CoTheDoiSoat__trung_vi_tu_IsReconcileEligible(ShipmentStatus status, string? ma, bool mongDoi)
    {
        var s = VanDon(status, ma);

        Assert.Equal(mongDoi, s.CoTheDoiSoat());
        Assert.Equal(ShipmentDeliveryStateMachine.IsReconcileEligible(status, ma), s.CoTheDoiSoat());
    }

    // ═════════════════════════ D-534 / TC-43 — cờ worker + đăng ký 3 worker ═════════════════════════

    [Fact]
    public void D534_ShippingHubWorkersOptions__mac_dinh_Enabled_false_va_Section_ShippingHub_Workers()
    {
        Assert.False(new ShippingHubWorkersOptions().Enabled);
        Assert.Equal("ShippingHub:Workers", ShippingHubWorkersOptions.Section);
    }

    private sealed class QuanLyWorkerGia : IBackgroundWorkerManager
    {
        public List<Type> DaThem { get; } = [];
        public bool IsRunning => true;
        public Task StartAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task StopAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task AddAsync(IBackgroundWorker worker, CancellationToken cancellationToken = default)
        {
            DaThem.Add(worker.GetType());
            return Task.CompletedTask;
        }
    }

    private sealed class LogGom : ILoggerProvider
    {
        public ConcurrentQueue<(LogLevel Level, string Category, string Text)> Entries { get; } = new();

        public ILogger CreateLogger(string categoryName) => new Ghi(this, categoryName);

        public void Dispose()
        {
        }

        private sealed class Ghi(LogGom cha, string cat) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
                => cha.Entries.Enqueue((logLevel, cat, formatter(state, exception)));
        }
    }

    private static async Task<(List<Type> Workers, LogGom Log)> KhoiDongModuleAsync(bool? coBat)
    {
        var quanLy = new QuanLyWorkerGia();
        var log = new LogGom();
        var sc = new ServiceCollection();
        sc.AddLogging(b => b.AddProvider(log));
        sc.AddSingleton<ICancellationTokenProvider>(NullCancellationTokenProvider.Instance);
        sc.AddSingleton<IBackgroundWorkerManager>(quanLy);
        sc.AddTransient<AbpAsyncTimer>();
        sc.AddTransient<ShipmentSubmitRetryWorker>();
        sc.AddTransient<ShipmentReconcileWorker>();
        sc.AddTransient<Webhooks.ShipmentEventRetryWorker>();
        sc.AddTransient<CodReconcileWorker>();
        sc.AddTransient<CodStaleRequestWorker>();
        sc.AddOptions();
        if (coBat is { } bat)
            sc.Configure<ShippingHubWorkersOptions>(o => o.Enabled = bat);
        var sp = sc.BuildServiceProvider();

        await new ShippingHubApplicationModule().OnApplicationInitializationAsync(new ApplicationInitializationContext(sp));

        return (quanLy.DaThem, log);
    }

    [Fact]
    public async Task TC43_D534_co_Enabled_true__dang_ky_dung_5_worker_dung_thu_tu_va_0_log_Warning_tat_worker()
    {
        var (workers, log) = await KhoiDongModuleAsync(true);

        Assert.Equal([typeof(ShipmentSubmitRetryWorker), typeof(ShipmentReconcileWorker), typeof(Webhooks.ShipmentEventRetryWorker), typeof(CodReconcileWorker), typeof(CodStaleRequestWorker)], workers);
        Assert.DoesNotContain(log.Entries, e => e.Level == LogLevel.Warning && e.Category.Contains(nameof(ShippingHubApplicationModule), StringComparison.Ordinal));
    }

    [Fact]
    public async Task TC43_D534_co_Enabled_false__0_worker_va_DUNG_1_log_Warning_khong_im_lang()
    {
        var (workers, log) = await KhoiDongModuleAsync(false);

        Assert.Empty(workers);
        var canhBao = log.Entries.Where(e => e.Level == LogLevel.Warning && e.Category.Contains(nameof(ShippingHubApplicationModule), StringComparison.Ordinal)).ToList();
        var mot = Assert.Single(canhBao);
        Assert.Contains("ShippingHub:Workers:Enabled = false", mot.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TC43_D534_khong_cau_hinh_options__mac_dinh_false_fail_closed_0_worker_1_Warning()
    {
        var (workers, log) = await KhoiDongModuleAsync(null);

        Assert.Empty(workers);
        Assert.Single(log.Entries, e => e.Level == LogLevel.Warning && e.Category.Contains(nameof(ShippingHubApplicationModule), StringComparison.Ordinal));
    }

    [Fact]
    public void D534_Job_va_Worker_moi_la_ha_tang_noi_bo__ITransientDependency_khong_AppService_chi_ChayAsync_DocChuKyGiayAsync_public()
    {
        Assert.True(typeof(Volo.Abp.DependencyInjection.ITransientDependency).IsAssignableFrom(typeof(ShipmentReconcileJob)));
        Assert.True(typeof(Volo.Abp.DependencyInjection.ITransientDependency).IsAssignableFrom(typeof(Webhooks.ShipmentEventRetryJob)));
        Assert.False(typeof(Volo.Abp.Application.Services.IApplicationService).IsAssignableFrom(typeof(ShipmentReconcileJob)));
        Assert.False(typeof(Volo.Abp.Application.Services.IApplicationService).IsAssignableFrom(typeof(Webhooks.ShipmentEventRetryJob)));
        Assert.True(typeof(AsyncPeriodicBackgroundWorkerBase).IsAssignableFrom(typeof(ShipmentReconcileWorker)));
        Assert.True(typeof(AsyncPeriodicBackgroundWorkerBase).IsAssignableFrom(typeof(Webhooks.ShipmentEventRetryWorker)));
        foreach (var kieu in new[] { typeof(ShipmentReconcileJob), typeof(Webhooks.ShipmentEventRetryJob) })
        {
            var congKhai = kieu.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(m => m.Name).OrderBy(x => x, StringComparer.Ordinal).ToArray();
            Assert.Equal(["ChayAsync", "DocChuKyGiayAsync"], congKhai);
        }
    }
}
