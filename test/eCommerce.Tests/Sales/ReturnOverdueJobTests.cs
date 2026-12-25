using System.Diagnostics.Metrics;
using System.Reflection;
using eCommerce.Application.Sales;
using eCommerce.Kernel.Observability;
using eCommerce.Messaging.Idempotency;
using eCommerce.Orders;
using eCommerce.Settings;
using eCommerce.ShippingHub.Tests;
using eCommerce.Tests.AddressSync.HaTang;
using eCommerce.Tests.Pricing.HaTang;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;

namespace eCommerce.Tests.Sales;

/// <summary>
/// `SAL-006` lát `W30-2h` — job phiếu quá hạn gửi hàng (`SAL-006-arch` §5.8, `D-656`): TC-55 (i, iv, v, vii, viii). Nhiều tenant và DB
/// thật thuộc `eCommerce.IntegrationTests`.
/// Phủ `BR-SAL-006-001` (chuyển trạng thái chỉ qua hàm miền có guard), `BR-SAL-006-015` (phiếu quá hạn không đóng được),
/// `BR-SAL-006-003` (khoá `ReturnExpire`), `BR-SAL-006-014` (mã tương quan).
/// </summary>
public class ReturnOverdueJobTests
{
    private static readonly Guid Ai = Guid.NewGuid();
    private static readonly DateTime LucDuyet = new(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);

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

    private sealed class NhatKy : ILoggerProvider
    {
        public List<(LogLevel Muc, string Tin)> Dong { get; } = [];
        public ILogger CreateLogger(string categoryName) => new Ghi(this);
        public void Dispose() { }

        private sealed class Ghi(NhatKy cha) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
                => cha.Dong.Add((logLevel, formatter(state, exception)));
        }
    }

    private sealed class Bo : IDisposable
    {
        private readonly RepoGia<Order> _don = new();
        private readonly RepoGia<OrderLine> _dongDon = new();
        private readonly RepoGia<OrderStatusHistory> _lichSuDon = new();
        private readonly MeterListener _listener = new();
        private readonly ServiceProvider _sp;

        public RepoGia<OrderReturn> Phieu { get; } = new();
        public RepoGia<OrderReturnLine> DongTra { get; } = new();
        public RepoGia<OrderReturnHistory> LichSu { get; } = new();
        public CodRepoProxy<OrderReturnHistory> LichSuProxy { get; }
        public KhoaPhanTanGia Khoa { get; } = new();
        public UowManagerTra Uow { get; } = new();
        public CorrelationGia Correlation { get; } = new("corr-nen");
        public InMemoryIdempotencyStore KhoGuard { get; } = new();
        public NhatKy Log { get; } = new();
        public List<string> Metric { get; } = [];
        public DongHo Gio { get; } = new(LucDuyet);
        public OrderReturnService XuLy { get; }
        public ReturnOverdueJob Job { get; }

        public Bo(string? hanNgay = "14")
        {
            var meter = new Meter("w302h-job-" + Guid.NewGuid());
            _listener.InstrumentPublished = (ins, l) =>
            {
                if (ReferenceEquals(ins.Meter, meter))
                {
                    l.EnableMeasurementEvents(ins);
                }
            };
            _listener.SetMeasurementEventCallback<long>((ins, so, nhan, _) =>
                Metric.Add($"{ins.Name}|{string.Join(',', nhan.ToArray().Select(x => $"{x.Key}={x.Value}"))}|{so}"));
            _listener.Start();
            var metrics = new eCommerceMetrics(meter);

            var services = new ServiceCollection();
            services.AddLogging(b => b.AddProvider(Log).SetMinimumLevel(LogLevel.Trace));
            services.AddSingleton(metrics);
            services.AddSingleton<IUnitOfWorkManager>(Uow);
            services.AddSingleton<ISettingProvider>(new SettingGia(new()
            {
                [TenChinhSach.DonHang_CuaSoDoiTra_Ngay] = "7",
                [TenChinhSach.TraHang_HanGuiHang_Ngay] = hanNgay
            }));
            services.AddSingleton<IRepository<OrderStatusHistory, Guid>>(_lichSuDon);
            services.AddSingleton<IOrderReturnEventPublisher>(new SuKienPhieuTraGia());
            services.AddSingleton<ICorrelationIdProvider>(Correlation);
            _sp = services.BuildServiceProvider();

            var tenant = new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance);
            var (lichSu, proxy) = CodRepoProxy<OrderReturnHistory>.Tao(LichSu);
            LichSuProxy = proxy;
            XuLy = new OrderReturnService(Phieu, DongTra, lichSu, _don, _dongDon, Khoa, tenant)
            {
                LazyServiceProvider = new AbpLazyServiceProvider(_sp)
            };
            Job = new ReturnOverdueJob(
                Phieu, XuLy, Khoa, new IdempotencyGuard(KhoGuard, Khoa, Gio), Correlation, Uow, tenant, new LocGia(),
                new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()), Gio,
                _sp.GetRequiredService<ILoggerFactory>().CreateLogger<ReturnOverdueJob>(), metrics);
        }

        public Order Don(OrderReturn phieu) => _don.TatCa.Single(x => x.Id == phieu.OrderId);

        public int DaTra(OrderReturn phieu) => _dongDon.TatCa.Where(x => x.OrderId == phieu.OrderId).Sum(x => x.ReturnedQuantity);

        /// <summary>Đơn đã giao + phiếu 1 × 100.000 đi qua đúng đường tạo → duyệt.</summary>
        public async Task<OrderReturn> PhieuAsync(DateTime? duyetLuc = null, bool duyet = true)
        {
            var luc = duyetLuc ?? LucDuyet;
            var don = new Order(Guid.NewGuid(), "WEB-" + Guid.NewGuid().ToString("N")[..8], "web");

            foreach (var buoc in new[]
                     {
                         FulfillmentStatus.Confirmed, FulfillmentStatus.Packing, FulfillmentStatus.AwaitingPickup,
                         FulfillmentStatus.OutForDelivery, FulfillmentStatus.Delivered
                     })
            {
                don.ChuyenThucHien(buoc, StatusActorType.Staff, Ai, "X", occurredAtUtc: luc.AddHours(-2));
            }

            var dong = don.AddLine(Guid.NewGuid(), "SKU-1", 1, 100_000m);
            typeof(OrderLine).GetProperty(nameof(OrderLine.OrderId))!.SetValue(dong, don.Id);
            _dongDon.Them(dong);
            _don.Them(don);
            foreach (var ls in don.StatusHistory)
            {
                _lichSuDon.Them(ls);
            }

            using var uow = Uow.MoUowNgoai();
            var phieu = await XuLy.TaoPhieuAsync(
                don.Id, Guid.NewGuid(), "HANG_LOI", null, [(dong.Id, 1)], "K-" + don.Id, StatusActorType.Staff, Ai,
                _ => Task.CompletedTask, luc.AddHours(-1));

            if (duyet)
            {
                await XuLy.DuyetAsync(phieu.Id, StatusActorType.Staff, Ai, _ => Task.CompletedTask, luc);
            }

            await uow.CompleteAsync();
            return phieu;
        }

        public List<OrderReturnHistory> LichSuCua(OrderReturn phieu, string axis)
            => [.. LichSu.TatCa.Where(x => x.ReturnId == phieu.Id && x.Axis == axis)];

        public void Dispose()
        {
            _listener.Dispose();
            _sp.Dispose();
        }
    }

    private static void Dat(object entity, string ten, object? giaTri) => entity.GetType().GetProperty(ten)!.SetValue(entity, giaTri);

    private static DateTime QuaHan(int ngay = 14) => LucDuyet.AddDays(ngay).AddSeconds(1);

    private static List<(LogLevel Muc, string Tin)> CanhBao(Bo bo) => [.. bo.Log.Dong.Where(x => x.Muc >= LogLevel.Warning)];

    // ───────────────────────────── TC-55 (i), (iv) ─────────────────────────────

    [Fact]
    public async Task TC55_i_qua_han__chi_GoodsStatus_NotReturned__mot_lich_su_Goods__tien_va_don_khong_doi()
    {
        using var bo = new Bo();
        var phieu = await bo.PhieuAsync();
        var don = bo.Don(phieu);
        var truocDon = (don.ReturnStatus, don.ClosureVersion, don.StatusHistory.Count);
        var (truocVersion, truocTien, truocLichSu) = (phieu.Version, bo.LichSuCua(phieu, "Refund").Count, bo.LichSu.TatCa.Count);
        bo.Gio.Now = QuaHan();

        Assert.Equal(0, await bo.Job.ChayAsync());

        Assert.Equal((ReturnGoodsStatus.NotReturned, ReturnLifecycleStatus.Approved, ReturnRefundStatus.Pending, 0m, truocVersion + 1),
            (phieu.GoodsStatus, phieu.Status, phieu.RefundStatus, phieu.RefundedAmount, phieu.Version));
        var ls = Assert.Single(bo.LichSuCua(phieu, "Goods"));
        Assert.Equal(((int)ReturnGoodsStatus.Awaiting, (int)ReturnGoodsStatus.NotReturned, "SystemJob", (Guid?)null, "QUA_HAN_GUI_HANG", QuaHan()),
            (ls.FromStatus, ls.ToStatus, ls.ActorType, ls.ActorId, ls.ReasonCode, ls.OccurredAtUtc));
        Assert.Equal(32, ls.CorrelationId.Length);              // job tự đặt mã mỗi lượt, mỗi tenant (`D-666`)
        Assert.Equal("corr-nen", bo.Correlation.Get());
        Assert.Equal(truocTien, bo.LichSuCua(phieu, "Refund").Count);
        Assert.Equal(truocLichSu + 1, bo.LichSu.TatCa.Count);     // chỉ một dòng trục `Goods`, không dòng trục nào khác
        Assert.Equal(truocDon, (don.ReturnStatus, don.ClosureVersion, don.StatusHistory.Count));
        Assert.Empty(CanhBao(bo));
    }

    [Fact]
    public async Task TC55_iv_sau_khi_job_danh_dau__huy_duoc__don_ve_Open__nha_so_luong()
    {
        using var bo = new Bo();
        var phieu = await bo.PhieuAsync();
        bo.Gio.Now = QuaHan();
        await bo.Job.ChayAsync();
        Assert.Equal((ReturnGoodsStatus.NotReturned, 1), (phieu.GoodsStatus, bo.DaTra(phieu)));

        using (var uow = bo.Uow.MoUowNgoai())
        {
            await bo.XuLy.HuyAsync(phieu.Id, "Khách không gửi", StatusActorType.Staff, Ai);
            await uow.CompleteAsync();
        }

        Assert.Equal((ReturnLifecycleStatus.Cancelled, ReturnRefundStatus.NotRequired, ReturnStatus.Open, 0),
            (phieu.Status, phieu.RefundStatus, bo.Don(phieu).ReturnStatus, bo.DaTra(phieu)));
    }

    // ───────────────────────────── TC-55 (v): đã chi tiền ─────────────────────────────

    [Theory]
    [InlineData(ReturnRefundStatus.Pending, 40_000)]        // hoàn tay một phần
    [InlineData(ReturnRefundStatus.Processing, 0)]
    [InlineData(ReturnRefundStatus.Unknown, 0)]
    [InlineData(ReturnRefundStatus.Failed, 0)]
    [InlineData(ReturnRefundStatus.Succeeded, 100_000)]
    public async Task TC55_v_da_chi_tien_hoac_dang_hoan__bo_qua__0_ghi__co_Warning(ReturnRefundStatus truc, int daHoan)
    {
        using var bo = new Bo();
        var phieu = await bo.PhieuAsync();
        Dat(phieu, nameof(OrderReturn.RefundStatus), truc);
        Dat(phieu, nameof(OrderReturn.RefundedAmount), (decimal)daHoan);
        var version = phieu.Version;
        bo.Gio.Now = QuaHan();

        Assert.Equal(0, await bo.Job.ChayAsync());

        Assert.Equal((ReturnGoodsStatus.Awaiting, version), (phieu.GoodsStatus, phieu.Version));
        Assert.Empty(bo.LichSuCua(phieu, "Goods"));
        Assert.Contains("[SAL-006-QUA-HAN-CO-TIEN]", Assert.Single(CanhBao(bo)).Tin);
    }

    [Fact]
    public async Task Khong_phai_hoan_tien_va_chua_chi__van_danh_dau()
    {
        using var bo = new Bo();
        var phieu = await bo.PhieuAsync();
        Dat(phieu, nameof(OrderReturn.RefundStatus), ReturnRefundStatus.NotRequired);
        bo.Gio.Now = QuaHan();

        await bo.Job.ChayAsync();

        Assert.Equal((ReturnGoodsStatus.NotReturned, ReturnRefundStatus.NotRequired), (phieu.GoodsStatus, phieu.RefundStatus));
    }

    // ───────────────────────────── TC-55 (vii), (viii): mốc hạn ─────────────────────────────

    [Fact]
    public async Task TC55_vii_tao_20_ngay_truoc__duyet_1_ngay_truoc__chua_qua_han()
    {
        using var bo = new Bo();
        var phieu = await bo.PhieuAsync();
        Dat(phieu, "CreationTime", LucDuyet.AddDays(-19));
        bo.Gio.Now = LucDuyet.AddDays(1);

        Assert.Equal(0, await bo.Job.ChayAsync());

        Assert.Equal(ReturnGoodsStatus.Awaiting, phieu.GoodsStatus);
        Assert.Empty(bo.LichSuCua(phieu, "Goods"));
        Assert.Empty(CanhBao(bo));
    }

    [Fact]
    public async Task TC55_viii_Approved_khong_co_dong_lich_su_duyet__bo_qua__co_Warning()
    {
        using var bo = new Bo();
        var phieu = await bo.PhieuAsync(duyet: false);
        Dat(phieu, nameof(OrderReturn.Status), ReturnLifecycleStatus.Approved);
        bo.Gio.Now = LucDuyet.AddDays(60);

        Assert.Equal(0, await bo.Job.ChayAsync());

        Assert.Equal((ReturnGoodsStatus.Awaiting, 0), (phieu.GoodsStatus, phieu.Version));
        Assert.Empty(bo.LichSuCua(phieu, "Goods"));
        Assert.Contains("[SAL-006-QUA-HAN-THIEU-MOC]", Assert.Single(CanhBao(bo)).Tin);
    }

    [Theory]
    [InlineData("14", 14, 0, false)]        // đúng mốc: chưa quá
    [InlineData("14", 14, 1, true)]
    [InlineData(null, 14, 0, false)]       // không có giá trị ⇒ 14 ngày
    [InlineData(null, 14, 1, true)]
    [InlineData("14", 13, 86_399, false)]
    [InlineData("7", 7, 1, true)]
    [InlineData("30", 14, 1, false)]
    [InlineData("abc", 14, 1, true)]        // không đọc được ⇒ 14 ngày
    [InlineData("abc", 13, 0, false)]
    public async Task Han_la_so_ngay_nhan_24_gio_tu_luc_duyet(string? han, int ngay, int giay, bool danhDau)
    {
        using var bo = new Bo(han);
        var phieu = await bo.PhieuAsync();
        bo.Gio.Now = LucDuyet.AddDays(ngay).AddSeconds(giay);

        await bo.Job.ChayAsync();

        Assert.Equal(danhDau ? ReturnGoodsStatus.NotReturned : ReturnGoodsStatus.Awaiting, phieu.GoodsStatus);
        Assert.Equal(han is null or "abc", bo.Log.Dong.Any(x => x.Muc == LogLevel.Warning && x.Tin.Contains("Orders.ReturnDeadlineDays")));
    }

    [Theory]
    [InlineData(ReturnLifecycleStatus.Requested, ReturnGoodsStatus.Awaiting)]
    [InlineData(ReturnLifecycleStatus.Cancelled, ReturnGoodsStatus.Awaiting)]
    [InlineData(ReturnLifecycleStatus.Approved, ReturnGoodsStatus.PartiallyReceived)]
    public async Task Khong_phai_Approved_dang_cho_hang__khong_dong_toi(ReturnLifecycleStatus trangThai, ReturnGoodsStatus hang)
    {
        using var bo = new Bo();
        var phieu = await bo.PhieuAsync();
        Dat(phieu, nameof(OrderReturn.Status), trangThai);
        Dat(phieu, nameof(OrderReturn.GoodsStatus), hang);
        bo.Gio.Now = QuaHan();

        Assert.Equal(0, await bo.Job.ChayAsync());

        Assert.Equal(hang, phieu.GoodsStatus);
        Assert.Empty(bo.LichSuCua(phieu, "Goods"));
    }

    // ───────────────────────────── Khoá, kỳ, lỗi ─────────────────────────────

    [Fact]
    public async Task Moi_tenant_mot_luot_moi_ngay__khoa_ReturnExpire_theo_ngay_UTC()
    {
        using var bo = new Bo();
        var a = await bo.PhieuAsync();
        bo.Gio.Now = QuaHan();
        await bo.Job.ChayAsync();
        Assert.NotNull(await bo.KhoGuard.TimAsync(IdempotencyKey.Cua("ReturnExpire", "host:2026-12-15")));

        var b = await bo.PhieuAsync();
        bo.Gio.Now += ReturnOverdueJob.Nhip;
        await bo.Job.ChayAsync();
        Assert.Equal((ReturnGoodsStatus.NotReturned, ReturnGoodsStatus.Awaiting), (a.GoodsStatus, b.GoodsStatus));

        bo.Gio.Now = bo.Gio.Now.AddDays(1);
        await bo.Job.ChayAsync();
        Assert.Equal(ReturnGoodsStatus.NotReturned, b.GoodsStatus);
        // Mỗi lượt job một mã tương quan mới (`D-666` (3)).
        Assert.NotEqual(Assert.Single(bo.LichSuCua(a, "Goods")).CorrelationId, Assert.Single(bo.LichSuCua(b, "Goods")).CorrelationId);
    }

    [Fact]
    public async Task Khoa_job_dang_ban__bo_nhip__dem_lock_skipped__0_ghi()
    {
        using var bo = new Bo();
        var phieu = await bo.PhieuAsync();
        bo.Gio.Now = QuaHan();
        await using var giu = await bo.Khoa.TryAcquireAsync(SalesConsts.LockKeys.Job(ReturnOverdueJob.TenJob, null), TimeSpan.Zero);
        bo.Metric.Clear();

        Assert.Equal(0, await bo.Job.ChayAsync());

        Assert.Equal(ReturnGoodsStatus.Awaiting, phieu.GoodsStatus);
        Assert.Equal(["lock_skipped_total|module=sales|1"], bo.Metric);
    }

    /// <summary>Job dùng đúng khoá của thao tác hoàn (`D-656` (2)): phiếu đang bị giữ thì không đụng, phiếu khác vẫn chạy.</summary>
    [Fact]
    public async Task Phieu_dang_bi_giu_khoa__khong_dung_toi__phieu_khac_van_danh_dau()
    {
        using var bo = new Bo();
        var ban = await bo.PhieuAsync();
        var ranh = await bo.PhieuAsync();
        bo.Gio.Now = QuaHan();
        await using var giu = await bo.Khoa.TryAcquireAsync(SalesConsts.LockKeys.Return(null, ban.Id), TimeSpan.Zero);

        Assert.Equal(1, await bo.Job.ChayAsync());

        Assert.Equal((ReturnGoodsStatus.Awaiting, ReturnGoodsStatus.NotReturned), (ban.GoodsStatus, ranh.GoodsStatus));
    }

    /// <summary>Bộ lọc liệt kê đã loại các phiếu này, nên phép "đọc lại dưới khoá" chỉ đo được khi gọi thẳng dịch vụ.</summary>
    [Theory]
    [InlineData(ReturnLifecycleStatus.Requested, ReturnGoodsStatus.Awaiting)]
    [InlineData(ReturnLifecycleStatus.Cancelled, ReturnGoodsStatus.Awaiting)]
    [InlineData(ReturnLifecycleStatus.Approved, ReturnGoodsStatus.PartiallyReceived)]
    [InlineData(ReturnLifecycleStatus.Approved, ReturnGoodsStatus.NotReturned)]
    public async Task Doc_lai_duoi_khoa__phieu_da_doi_sau_khi_liet_ke__false__0_ghi(
        ReturnLifecycleStatus trangThai, ReturnGoodsStatus hang)
    {
        using var bo = new Bo();
        var phieu = await bo.PhieuAsync();
        Dat(phieu, nameof(OrderReturn.Status), trangThai);
        Dat(phieu, nameof(OrderReturn.GoodsStatus), hang);
        var (version, soLichSu) = (phieu.Version, bo.LichSu.TatCa.Count);

        using (var uow = bo.Uow.MoUowNgoai())
        {
            Assert.False(await bo.XuLy.DanhDauQuaHanGuiHangAsync(phieu.Id, QuaHan()));
            await uow.CompleteAsync();
        }

        Assert.Equal((hang, version, soLichSu), (phieu.GoodsStatus, phieu.Version, bo.LichSu.TatCa.Count));
        Assert.Empty(CanhBao(bo));
    }

    [Fact]
    public async Task Mot_phieu_ghi_hong__phieu_khac_van_danh_dau__tra_1_loi__log_Error()
    {
        using var bo = new Bo();
        var hong = await bo.PhieuAsync();
        var lanh = await bo.PhieuAsync();
        bo.Gio.Now = QuaHan();
        bo.LichSuProxy.TruocChen = x =>
        {
            if (x.ReturnId == hong.Id)
            {
                throw new InvalidOperationException("DB hỏng (giả)");
            }
        };

        Assert.Equal(1, await bo.Job.ChayAsync());

        Assert.Equal(ReturnGoodsStatus.NotReturned, lanh.GoodsStatus);
        Assert.Single(bo.LichSuCua(lanh, "Goods"));
        Assert.Empty(bo.LichSuCua(hong, "Goods"));
        Assert.Contains("[SAL-006-QUA-HAN-LOI]", Assert.Single(bo.Log.Dong, x => x.Muc == LogLevel.Error).Tin);
    }

    [Theory]
    [InlineData(ReturnLifecycleStatus.Requested, ReturnGoodsStatus.Awaiting, ReturnRefundStatus.Pending, 0)]
    [InlineData(ReturnLifecycleStatus.Approved, ReturnGoodsStatus.NotReturned, ReturnRefundStatus.Pending, 0)]
    [InlineData(ReturnLifecycleStatus.Approved, ReturnGoodsStatus.Received, ReturnRefundStatus.Pending, 0)]
    [InlineData(ReturnLifecycleStatus.Approved, ReturnGoodsStatus.Awaiting, ReturnRefundStatus.Processing, 0)]
    [InlineData(ReturnLifecycleStatus.Approved, ReturnGoodsStatus.Awaiting, ReturnRefundStatus.Pending, 1)]
    public async Task Ham_mien_NEM_Sales_0010_khi_khong_duoc_danh_dau(
        ReturnLifecycleStatus trangThai, ReturnGoodsStatus hang, ReturnRefundStatus tien, int daHoan)
    {
        using var bo = new Bo();
        var phieu = await bo.PhieuAsync();
        Dat(phieu, nameof(OrderReturn.Status), trangThai);
        Dat(phieu, nameof(OrderReturn.GoodsStatus), hang);
        Dat(phieu, nameof(OrderReturn.RefundStatus), tien);
        Dat(phieu, nameof(OrderReturn.RefundedAmount), (decimal)daHoan);
        var version = phieu.Version;

        var loi = Assert.Throws<BusinessException>(phieu.DanhDauKhongGuiHang);

        Assert.Equal((SalesErrorCodes.PhieuTraKhongHopLe, hang, version), (loi.Code, phieu.GoodsStatus, phieu.Version));
    }
}
