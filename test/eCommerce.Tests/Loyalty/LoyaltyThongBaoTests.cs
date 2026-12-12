using System.Diagnostics.Metrics;
using System.Reflection;
using eCommerce.Customers;
using eCommerce.Kernel.Events;
using eCommerce.Kernel.Observability;
using eCommerce.Loyalty.Events;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Messaging;
using eCommerce.Messaging.Idempotency;
using eCommerce.Sales;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Data;
using Volo.Abp.EventBus;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.EventBus.Local;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Users;

namespace eCommerce.Loyalty.Tests;

/// <summary>
/// `LOY-001` lát `2c` **lượt ③b** (`N226`, vai `qa`) — 7 metric (§13) + 4 ETO thông báo (§7.1) + `D-501`.
///
/// 📌 Dựng bằng `new` + repo/UoW/khoá giả in-memory (khuôn `D-229`); sổ khách là `CustomerLedger`/`CustomerDirectory` THẬT (`Customers:0018` thật).
/// **Metric thật** (`eCommerceMetrics` trên `Meter` riêng + `MeterListener` đo từng phép đo, nhãn, giá trị); **bus giả** ghi lại từng ETO KÈM cờ
/// `onUnitOfWorkComplete`/`useOutbox`. Phần "ETO nằm trong outbox cùng transaction" thật ở integration (xem testplan §16).
/// </summary>
public class LoyaltyThongBaoTests
{
    private static readonly DateTime Luc = LoyaltyTestKit.Now;
    private static readonly DateOnly Ky = LoyaltyProgramRule.BusinessDateVn(Luc);

    // ═══ Hạ tầng giả ═════════════════════════════════════════════════════════════════════════════════

    /// <summary>Ghi MỌI phép đo của <see cref="Meter"/> riêng (tên, giá trị, nhãn); <see cref="NemKhiGhi"/> mô phỏng bộ đo hỏng.</summary>
    private sealed class BoDo : IDisposable
    {
        private readonly MeterListener _l = new();
        public List<(string Ten, double GiaTri, Dictionary<string, object?> Nhan)> Ghi { get; } = [];
        public HashSet<string> TenCongCu { get; } = [];
        public bool NemKhiGhi { get; set; }

        public BoDo(Meter meter)
        {
            _l.InstrumentPublished = (ins, l) =>
            {
                if (ReferenceEquals(ins.Meter, meter))
                {
                    TenCongCu.Add(ins.Name);
                    l.EnableMeasurementEvents(ins);
                }
            };
            _l.SetMeasurementEventCallback<long>((ins, v, tags, _) => Nhan(ins.Name, v, tags));
            _l.SetMeasurementEventCallback<double>((ins, v, tags, _) => Nhan(ins.Name, v, tags));
            _l.Start();
        }

        private void Nhan(string ten, double v, ReadOnlySpan<KeyValuePair<string, object?>> tags)
        {
            if (NemKhiGhi)
            {
                throw new InvalidOperationException("Bộ đo hỏng (giả lập).");
            }

            var d = new Dictionary<string, object?>();
            foreach (var t in tags)
            {
                d[t.Key] = t.Value;
            }

            Ghi.Add((ten, v, d));
        }

        /// <summary>Tổng giá trị các phép đo của <paramref name="ten"/> có ĐỦ nhãn đã nêu.</summary>
        public double Tong(string ten, params (string K, string V)[] nhan)
            => Ghi.Where(g => g.Ten == ten && nhan.All(n => g.Nhan.TryGetValue(n.K, out var v) && Equals(v, n.V))).Sum(g => g.GiaTri);

        public int SoPhepDo(string ten) => Ghi.Count(g => g.Ten == ten);

        public double DocGauge(string ten)
        {
            Ghi.RemoveAll(g => g.Ten == ten);
            _l.RecordObservableInstruments();
            return Ghi.Where(g => g.Ten == ten).Select(g => g.GiaTri).DefaultIfEmpty(double.NaN).Last();
        }

        public void Dispose() => _l.Dispose();
    }

    private sealed class BusLoyGia : IDistributedEventBus
    {
        public List<(object Eto, bool TrongUow, bool Outbox)> DaPhat { get; } = [];
        public Exception? Nem { get; set; }

        public IEnumerable<T> Loai<T>() where T : class => DaPhat.Select(d => d.Eto).OfType<T>();

        public Task PublishAsync<TEvent>(TEvent eventData, bool onUnitOfWorkComplete = true, bool useOutbox = true) where TEvent : class
        {
            if (Nem is not null)
            {
                throw Nem;
            }

            DaPhat.Add((eventData, onUnitOfWorkComplete, useOutbox));
            return Task.CompletedTask;
        }

        public Task PublishAsync(Type eventType, object eventData, bool onUnitOfWorkComplete = true, bool useOutbox = true) => throw new NotSupportedException();
        public Task PublishAsync(Type eventType, object eventData, bool onUnitOfWorkComplete = true) => throw new NotSupportedException();
        public Task PublishAsync(string eventName, object eventData, bool onUnitOfWorkComplete = true) => throw new NotSupportedException();
        public Task PublishAsync(string eventName, object eventData, bool onUnitOfWorkComplete = true, bool useOutbox = true) => throw new NotSupportedException();
        public Task PublishAsync<TEvent>(TEvent eventData, bool onUnitOfWorkComplete = true) where TEvent : class => throw new NotSupportedException();
        public IDisposable Subscribe<TEvent>(Func<TEvent, Task> action) where TEvent : class => throw new NotSupportedException();
        public IDisposable Subscribe<TEvent, THandler>() where TEvent : class where THandler : IEventHandler, new() => throw new NotSupportedException();
        public IDisposable Subscribe(Type eventType, IEventHandler handler) => throw new NotSupportedException();
        public IDisposable Subscribe(string eventName, IEventHandler handler) => throw new NotSupportedException();
        public IDisposable Subscribe<TEvent>(IEventHandlerFactory factory) where TEvent : class => throw new NotSupportedException();
        public IDisposable Subscribe(Type eventType, IEventHandlerFactory factory) => throw new NotSupportedException();
        public IDisposable Subscribe(string eventName, IEventHandlerFactory factory) => throw new NotSupportedException();
        public IDisposable Subscribe<TEvent>(IDistributedEventHandler<TEvent> handler) where TEvent : class => throw new NotSupportedException();
        public IDisposable Subscribe(string eventName, IDistributedEventHandler<DynamicEventData> handler) => throw new NotSupportedException();
        public void Unsubscribe<TEvent>(Func<TEvent, Task> action) where TEvent : class => throw new NotSupportedException();
        public void Unsubscribe<TEvent>(ILocalEventHandler<TEvent> handler) where TEvent : class => throw new NotSupportedException();
        public void Unsubscribe(Type eventType, IEventHandler handler) => throw new NotSupportedException();
        public void Unsubscribe<TEvent>(IEventHandlerFactory factory) where TEvent : class => throw new NotSupportedException();
        public void Unsubscribe(Type eventType, IEventHandlerFactory factory) => throw new NotSupportedException();
        public void Unsubscribe(string eventName, IEventHandler handler) => throw new NotSupportedException();
        public void Unsubscribe(string eventName, IEventHandlerFactory factory) => throw new NotSupportedException();
        public void UnsubscribeAll<TEvent>() where TEvent : class => throw new NotSupportedException();
        public void UnsubscribeAll(Type eventType) => throw new NotSupportedException();
        public void UnsubscribeAll(string eventName) => throw new NotSupportedException();
        public void Dispose() { }
    }

    private sealed class GuardChay : IIdempotencyGuard
    {
        public async Task<IdempotencyOutcome> ThucThiAsync(
            IdempotencyKey key, string? payloadJson, Func<CancellationToken, Task<string?>> xuLy, CancellationToken cancellationToken = default)
            => new(IdempotencyOutcomeKind.DaThucThi, await xuLy(cancellationToken));
    }

    private sealed class KhoaTuSinh : ILoyaltyIdempotencyKeyAccessor
    {
        private int _n;
        public string? LayIdempotencyKey() => "tb-" + (++_n);
    }

    private sealed class NguoiTb : ICurrentUser
    {
        public Guid? IdNguoi { get; set; } = Guid.NewGuid();
        public bool IsAuthenticated => IdNguoi is not null;
        public Guid? Id => IdNguoi;
        public string? UserName => "qa";
        public string? Name => null;
        public string? SurName => null;
        public string? PhoneNumber => null;
        public bool PhoneNumberVerified => false;
        public string? Email => null;
        public bool EmailVerified => false;
        public Guid? TenantId => null;
        public string[] Roles => [];
        public System.Security.Claims.Claim? FindClaim(string claimType) => null;
        public System.Security.Claims.Claim[] FindClaims(string claimType) => [];
        public System.Security.Claims.Claim[] GetAllClaims() => [];
        public bool IsInRole(string roleName) => false;
    }

    private sealed class CaiDatTb : ISettingProvider
    {
        public Dictionary<string, string?> GiaTri { get; } = [];
        public Task<string?> GetOrNullAsync(string name) => Task.FromResult(GiaTri.GetValueOrDefault(name));
        public Task<List<SettingValue>> GetAllAsync(string[] names) => Task.FromResult(names.Where(GiaTri.ContainsKey).Select(n => new SettingValue(n, GiaTri[n])).ToList());
        public Task<List<SettingValue>> GetAllAsync() => Task.FromResult(GiaTri.Select(kv => new SettingValue(kv.Key, kv.Value)).ToList());
        public Task<List<SettingValue>> GetAllAsync(string providerName, string providerKey) => GetAllAsync();
    }

    private sealed class ProbeTb : IOrderExistenceProbe
    {
        public HashSet<Guid> Co { get; } = [];
        public Exception? Nem { get; set; }

        public Task<IReadOnlySet<Guid>> LocateExistingAsync(IReadOnlyCollection<Guid> orderIds, CancellationToken cancellationToken = default)
            => Nem is not null ? throw Nem : Task.FromResult<IReadOnlySet<Guid>>(orderIds.Where(Co.Contains).ToHashSet());
    }

    private sealed class NhaMayLogGhi : ILoggerFactory
    {
        public LogGhi<object> Log { get; } = new();
        public ILogger CreateLogger(string categoryName) => Log;
        public void AddProvider(ILoggerProvider provider) { }
        public void Dispose() { }
    }

    /// <summary>Một "thế giới" đầy đủ CÓ telemetry: metric thật + bus giả + cổng/writer/job dựng với <see cref="LoyaltyTelemetry"/>.</summary>
    private sealed class Moi : IDisposable
    {
        public MoiTruongCong Nen { get; } = new();
        public Meter Meter { get; } = new("loy-tb-" + Guid.NewGuid().ToString("N"));
        public eCommerceMetrics Metrics { get; }
        public BoDo Do { get; }
        public BusLoyGia Bus { get; } = new();
        public LogGhi<LoyaltyTelemetry> LogTb { get; } = new();
        public LoyaltyTelemetry Tb { get; }
        public LoyaltyUowLockHolder GiuKhoa { get; }
        public LoyaltyAccountResolver Resolver { get; }
        public LoyaltyEarnGateway Cong { get; }
        public LoyaltyRedemptionWriter Tieu { get; }
        public LoyaltyAdjustmentWriter DieuChinh { get; }
        public LoyaltyJobGate Gate { get; }
        public LoyaltyExpiryJob HetHan { get; }
        public LoyaltyOrphanRedemptionJob MoCoi { get; }
        public RepoLoy<LoyaltyAdjustmentRequest> YeuCau { get; } = new();
        public LogGhi<LoyaltyRedemptionWriter> LogTieu { get; } = new();
        public LogGhi<LoyaltyAdjustmentWriter> LogDieuChinh { get; } = new();
        public LogGhi<LoyaltyJobGate> LogGate { get; } = new();
        public LogGhi<LoyaltyUowLockHolder> LogKhoa { get; } = new();
        public CaiDatTb CaiDat { get; } = new();
        public NguoiTb Nguoi { get; } = new();
        public ProbeTb Probe { get; } = new();
        public DongHoGia Dong { get; } = new();

        public Moi(bool khoaCoMetric = true)
        {
            Metrics = new eCommerceMetrics(Meter);
            Do = new BoDo(Meter);
            Tb = new LoyaltyTelemetry(Metrics, Bus, Nen.Entries, Nen.UowManager, LogTb);
            var guid = new GuidLoy();
            var thucThi = new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>());
            GiuKhoa = new LoyaltyUowLockHolder(Nen.Khoa, Nen.UowManager, LogKhoa, khoaCoMetric ? Metrics : null);
            Resolver = new LoyaltyAccountResolver(Nen.Accounts, GiuKhoa, Nen.UowManager, guid, Nen.Tenant);
            Cong = new LoyaltyEarnGateway(
                Nen.Rules, Nen.Lots, Nen.Redemptions, Nen.Consumptions, Nen.Entries, Resolver, GiuKhoa, Nen.SoKhach, Nen.Directory,
                Nen.UowManager, guid, Nen.Tenant, Nen.LogCong, Tb);
            Tieu = new LoyaltyRedemptionWriter(
                Nen.Accounts, Nen.Rules, Nen.Lots, Nen.Redemptions, Nen.Consumptions, Nen.Entries, GiuKhoa, Nen.SoKhach, Nen.Directory,
                Nen.UowManager, guid, Nen.Tenant, Dong, thucThi, new GuardChay(), new KhoaTuSinh(), LogTieu, Tb);
            DieuChinh = new LoyaltyAdjustmentWriter(
                YeuCau, Nen.Accounts, Nen.Rules, Nen.Lots, Nen.Entries, Resolver, GiuKhoa, Nen.SoKhach, Nen.Directory,
                Nen.UowManager, guid, Nen.Tenant, Nguoi, CaiDat, Dong, thucThi, new GuardChay(), LogDieuChinh, Tb);
            Gate = new LoyaltyJobGate(Nen.Khoa, new GuardChay(), Nen.UowManager, TaoDataFilter(), thucThi, LogGate, Tb);
            HetHan = new LoyaltyExpiryJob(
                Nen.Rules, Nen.Accounts, Nen.Lots, Nen.Entries, Gate, GiuKhoa, Nen.SoKhach, Nen.Directory, Nen.UowManager, guid, Nen.Tenant,
                Dong, thucThi, new LogGhi<LoyaltyExpiryJob>());
            MoCoi = new LoyaltyOrphanRedemptionJob(
                Nen.Redemptions, Gate, Tieu, Probe, CaiDat, Nen.UowManager, Nen.Tenant, Dong, thucThi, new LogGhi<LoyaltyOrphanRedemptionJob>(), Tb);
            Dong.Now = Luc;
            CaiDat.GiaTri[LoyaltySettingNames.AdjustApprovalThreshold] = "1000";
        }

        private static IDataFilter TaoDataFilter()
        {
            var sc = new ServiceCollection();
            sc.AddOptions<AbpDataFilterOptions>();
            sc.AddSingleton(typeof(IDataFilter<>), typeof(DataFilter<>));
            return new DataFilter(sc.BuildServiceProvider());
        }

        public (Customer Khach, LoyaltyAccount Tk, LoyaltyPointCreditLot Lo) KhachCoDiem(decimal diemSo, decimal diemLo, int? hanNgay = null, DateTime? han = null)
        {
            var k = Nen.ThemKhach(diemSo);
            var tk = Nen.ThemTaiKhoan(k.Id);
            var lo = Nen.ThemLo(tk, diemLo, han);
            if (!Nen.Rules.TatCa.Any())
            {
                Nen.ThemRule(expiryDays: hanNgay);
            }

            return (k, tk, lo);
        }

        public static RedeemPointsDto TieuDto(Guid khach, decimal amount, Guid? don = null)
            => new() { CustomerId = khach, OrderId = don ?? Guid.NewGuid(), Amount = amount, Currency = "VND" };

        public static AdjustPointsDto Dc(Guid khach, decimal amount) => new() { CustomerId = khach, Amount = amount, Reason = "ly do", TicketId = "TK-1" };

        public void Dispose()
        {
            Do.Dispose();
            Meter.Dispose();
        }
    }

    private static string M(string ten) => ten;
    private static (string, string) Nh(string k, string v) => (k, v);
    private static readonly (string, string) Mod = ("module", "loyalty");

    // ═══ A. METRIC — `D-501` (1): Customers:0018 ═════════════════════════════════════════════════════

    [Fact]
    public async Task D501_1_BR005_HTTP_redeem_gap_Customers_0018__loi_ngoai_van_la_0018__negative_balance_blocked_cong_1__redeemed_rejected_cong_1()
    {
        using var m = new Moi();
        var (k, _, lo) = m.KhachCoDiem(diemSo: 5m, diemLo: 30m); // lô báo 30 nhưng sổ khách chỉ 5 ⇒ sổ khách THẬT ném 0018

        var loi = await Assert.ThrowsAsync<BusinessException>(() => m.Tieu.RedeemAsync(Moi.TieuDto(k.Id, 30m)));

        Assert.Equal(CustomerErrorCodes.DiemKhongDu, loi.Code); // KHÔNG remap (D-501)
        Assert.Equal(1d, m.Do.Tong(eCommerceMetricNames.LoyaltyNegativeBalanceBlockedTotal, Mod));
        Assert.Equal(1d, m.Do.Tong(eCommerceMetricNames.LoyaltyPointsRedeemedTotal, Mod, Nh("result", "rejected")));
        Assert.Equal(0d, m.Do.Tong(eCommerceMetricNames.LoyaltyPointsRedeemedTotal, Nh("result", "applied")));
        Assert.Empty(m.Nen.Entries.TatCa);
        Assert.Empty(m.Bus.DaPhat);   // bị chặn ⇒ UoW rollback ⇒ KHÔNG ETO
        Assert.Equal(5m, k.Points);
        Assert.NotNull(lo);

        // Log Critical của lưới an toàn (SRS §12) — ĐƯỢC chứa customerId (log truy vết, không phải nhãn metric).
        var crit = Assert.Single(m.LogTb.Dong, d => d.Muc == LogLevel.Critical);
        Assert.Contains("[LOY-NEG-BLOCKED]", crit.NoiDung, StringComparison.Ordinal);
        Assert.Contains(k.Id.ToString(), crit.NoiDung, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task D501_1_BR005_Cong_A1_gap_Customers_0018__nem_nguyen_ma__0018_cong_1__rejected_cong_1__0_ETO__0_but_toan()
    {
        using var m = new Moi();
        var (k, _, _) = m.KhachCoDiem(diemSo: 5m, diemLo: 30m);

        var loi = await Assert.ThrowsAsync<BusinessException>(
            () => m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(k.Id, tienHang: 0m, diemSuDung: 30m)));

        Assert.Equal(CustomerErrorCodes.DiemKhongDu, loi.Code);
        Assert.Equal(1d, m.Do.Tong(eCommerceMetricNames.LoyaltyNegativeBalanceBlockedTotal, Mod));
        Assert.Equal(1d, m.Do.Tong(eCommerceMetricNames.LoyaltyPointsRedeemedTotal, Mod, Nh("result", "rejected")));
        Assert.Empty(m.Bus.DaPhat);
        Assert.Empty(m.Nen.Entries.TatCa);
    }

    [Fact]
    public async Task D501_1_BR006_Thieu_diem_lo_0001__rejected_cong_1__KHONG_dem_negative_balance_blocked()
    {
        using var m = new Moi();
        var (k, _, _) = m.KhachCoDiem(diemSo: 50m, diemLo: 50m);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => m.Tieu.RedeemAsync(Moi.TieuDto(k.Id, 80m)));

        Assert.Equal(LoyaltyErrorCodes.InsufficientPoints, loi.Code);
        Assert.Equal(1d, m.Do.Tong(eCommerceMetricNames.LoyaltyPointsRedeemedTotal, Mod, Nh("result", "rejected")));
        Assert.Equal(0d, m.Do.Tong(eCommerceMetricNames.LoyaltyNegativeBalanceBlockedTotal));
        Assert.DoesNotContain(m.LogTb.Dong, d => d.Muc == LogLevel.Critical);
    }

    [Fact]
    public async Task BR004_Redeem_thanh_cong__redeemed_applied_cong_1__KHONG_co_rejected_va_KHONG_negative_blocked()
    {
        using var m = new Moi();
        var (k, _, _) = m.KhachCoDiem(100m, 100m);

        await m.Tieu.RedeemAsync(Moi.TieuDto(k.Id, 40m));

        Assert.Equal(1d, m.Do.Tong(eCommerceMetricNames.LoyaltyPointsRedeemedTotal, Mod, Nh("result", "applied")));
        Assert.Equal(1, m.Do.SoPhepDo(eCommerceMetricNames.LoyaltyPointsRedeemedTotal));
        Assert.Equal(0d, m.Do.Tong(eCommerceMetricNames.LoyaltyNegativeBalanceBlockedTotal));
    }

    // ═══ B. METRIC — `D-501` (2): earned = Counter<long> đếm BÚT TOÁN ═══════════════════════════════

    [Fact]
    public async Task D501_2_BR003_Adjust_cong_150_5_diem__earned_total_tang_DUNG_1_khong_phai_150_5_kenh_adjust()
    {
        using var m = new Moi();
        var k = m.Nen.ThemKhach(0m);
        m.Nen.ThemRule();

        var kq = await m.DieuChinh.AdjustAsync(Moi.Dc(k.Id, 150.5m));

        Assert.Equal("Applied", kq.Status);
        Assert.Equal(150.5m, k.Points);
        Assert.Equal(1, m.Do.SoPhepDo(eCommerceMetricNames.LoyaltyPointsEarnedTotal));
        Assert.Equal(1d, m.Do.Tong(eCommerceMetricNames.LoyaltyPointsEarnedTotal, Mod, Nh("channel", "adjust")));
    }

    [Fact]
    public async Task D501_2_BR003_POS_Earn_150_5_diem__counter_dung_1_kenh_pos__chi_dem_SAU_commit_va_khong_dem_khi_UoW_that_bai()
    {
        using var m = new Moi();
        var k = m.Nen.ThemKhach(0m);
        m.Nen.ThemTaiKhoan(k.Id);
        m.Nen.ThemRule(rate: 0.0001m);

        var kq = await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(k.Id, tienHang: 1_505_000m));

        Assert.Equal(150.5m, kq.DiemTich);
        Assert.Equal(0, m.Do.SoPhepDo(eCommerceMetricNames.LoyaltyPointsEarnedTotal)); // chưa commit UoW chứng từ ⇒ chưa đếm
        await m.Nen.Uow.CompleteAsync();
        Assert.Equal(1, m.Do.SoPhepDo(eCommerceMetricNames.LoyaltyPointsEarnedTotal));
        Assert.Equal(1d, m.Do.Tong(eCommerceMetricNames.LoyaltyPointsEarnedTotal, Mod, Nh("channel", "pos")));
    }

    [Fact]
    public async Task D501_2_Earn_POS_roi_UoW_that_bai_khong_Complete__counter_van_0()
    {
        using var m = new Moi();
        var k = m.Nen.ThemKhach(0m);
        m.Nen.ThemTaiKhoan(k.Id);
        m.Nen.ThemRule();

        await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(k.Id, tienHang: 500_000m));
        m.Nen.Uow.GiaLapThatBai();

        Assert.Equal(0, m.Do.SoPhepDo(eCommerceMetricNames.LoyaltyPointsEarnedTotal));
    }

    [Fact]
    public async Task D501_2_Adjust_tru_diem_KHONG_tang_earned_total()
    {
        using var m = new Moi();
        var (k, _, _) = m.KhachCoDiem(100m, 100m);

        await m.DieuChinh.AdjustAsync(Moi.Dc(k.Id, -30m));

        Assert.Equal(0, m.Do.SoPhepDo(eCommerceMetricNames.LoyaltyPointsEarnedTotal));
    }

    // ═══ C. METRIC — `D-501` (3): skipped = nhịp bỏ vì khoá job bận ════════════════════════════════

    [Fact]
    public async Task D501_3_BR023_Job_mo_coi_gap_khoa_ban__orphan_result_skipped_cong_1_va_lock_skipped_module_loyalty_cong_1__expiry_skipped_0()
    {
        using var m = new Moi();
        var (k, _, _) = m.KhachCoDiem(100m, 100m);
        m.Dong.Now = Luc.AddHours(-30);
        await m.Tieu.RedeemAsync(Moi.TieuDto(k.Id, 40m));   // lô tiêu Applied quá grace ⇒ có ứng viên ⇒ job mới xin khoá
        m.Dong.Now = Luc;
        m.Bus.DaPhat.Clear();
        m.CaiDat.GiaTri[LoyaltySettingNames.OrphanAutoVoidEnabled] = "true";
        m.Nen.Khoa.BanTheoTen.Add(LoyaltyConsts.LockKeys.OrphanReconcile(null, Ky));

        var loi = await m.MoCoi.ChayAsync();

        Assert.Equal(0, loi);
        Assert.Equal(1d, m.Do.Tong(eCommerceMetricNames.LoyaltyOrphanRedemptionTotal, Nh("result", "skipped")));
        Assert.Equal(1d, m.Do.Tong(eCommerceMetricNames.LockSkippedTotal, Mod));
        Assert.Equal(0d, m.Do.Tong(eCommerceMetricNames.LoyaltyExpiryJobSkippedTotal));
    }

    [Fact]
    public async Task D501_3_BR020_Job_het_han_gap_khoa_ban__expiry_skipped_reason_lock_busy_cong_1_va_lock_skipped_cong_1__orphan_skipped_0()
    {
        using var m = new Moi();
        m.KhachCoDiem(100m, 100m, hanNgay: 90, han: Luc.AddDays(-1));
        m.Nen.Khoa.BanTheoTen.Add(LoyaltyConsts.LockKeys.ExpireJob(null, Ky));

        var loi = await m.HetHan.ChayAsync();

        Assert.Equal(0, loi);
        Assert.Equal(1d, m.Do.Tong(eCommerceMetricNames.LoyaltyExpiryJobSkippedTotal, Nh("reason", "lock_busy")));
        Assert.Equal(1d, m.Do.Tong(eCommerceMetricNames.LockSkippedTotal, Mod));
        Assert.Equal(0d, m.Do.Tong(eCommerceMetricNames.LoyaltyOrphanRedemptionTotal, Nh("result", "skipped")));
    }

    [Fact]
    public async Task D501_3_Khoa_job_KHONG_ban__skipped_0_va_lock_skipped_0()
    {
        using var m = new Moi();
        m.KhachCoDiem(100m, 100m, hanNgay: 90, han: Luc.AddDays(1));

        await m.HetHan.ChayAsync();
        await m.MoCoi.ChayAsync();

        Assert.Equal(0d, m.Do.Tong(eCommerceMetricNames.LoyaltyExpiryJobSkippedTotal));
        Assert.Equal(0d, m.Do.Tong(eCommerceMetricNames.LockSkippedTotal));
        Assert.Equal(0d, m.Do.Tong(eCommerceMetricNames.LoyaltyOrphanRedemptionTotal, Nh("result", "skipped")));
    }

    [Fact]
    public void D501_3_Ten_job_la_tu_khac_chi_dem_lock_skipped__khong_dem_metric_rieng_cua_job()
    {
        using var m = new Moi();

        m.Tb.JobBoQuaKhoaBan("job-la");

        Assert.Equal(1d, m.Do.Tong(eCommerceMetricNames.LockSkippedTotal, Mod));
        Assert.Equal(0d, m.Do.Tong(eCommerceMetricNames.LoyaltyExpiryJobSkippedTotal));
        Assert.Equal(0d, m.Do.Tong(eCommerceMetricNames.LoyaltyOrphanRedemptionTotal));
    }

    // ═══ D. METRIC — mồ côi (`D-164`), khoá quá hạn `0005` ═══════════════════════════════════════════

    [Fact]
    public async Task BR023_Mo_coi_auto_void_BAT_don_khong_co__orphan_detected_1_voided_1__ETO_Reversed_VoidRedeem()
    {
        using var m = new Moi();
        var (k, _, _) = m.KhachCoDiem(100m, 100m);
        m.Dong.Now = Luc.AddHours(-30);
        var don = Guid.NewGuid();
        var dto = await m.Tieu.RedeemAsync(Moi.TieuDto(k.Id, 40m, don));
        m.Dong.Now = Luc;
        m.Bus.DaPhat.Clear();
        m.CaiDat.GiaTri[LoyaltySettingNames.OrphanAutoVoidEnabled] = "true";

        await m.MoCoi.ChayAsync();

        Assert.Equal(1d, m.Do.Tong(eCommerceMetricNames.LoyaltyOrphanRedemptionTotal, Nh("result", "detected")));
        Assert.Equal(1d, m.Do.Tong(eCommerceMetricNames.LoyaltyOrphanRedemptionTotal, Nh("result", "voided")));
        var rev = Assert.Single(m.Bus.Loai<LoyaltyPointsReversedEto>());
        Assert.Equal("VoidRedeem", rev.Reason);
        Assert.Equal(dto.Id, rev.OriginRedemptionId);
    }

    [Fact]
    public async Task BR023_TC37_Mo_coi_auto_void_TAT__chi_detected_1__voided_0__0_ETO()
    {
        using var m = new Moi();
        var (k, _, _) = m.KhachCoDiem(100m, 100m);
        m.Dong.Now = Luc.AddHours(-30);
        await m.Tieu.RedeemAsync(Moi.TieuDto(k.Id, 40m));
        m.Dong.Now = Luc;
        m.Bus.DaPhat.Clear();

        await m.MoCoi.ChayAsync();

        Assert.Equal(1d, m.Do.Tong(eCommerceMetricNames.LoyaltyOrphanRedemptionTotal, Nh("result", "detected")));
        Assert.Equal(0d, m.Do.Tong(eCommerceMetricNames.LoyaltyOrphanRedemptionTotal, Nh("result", "voided")));
        Assert.Empty(m.Bus.DaPhat);
    }

    [Fact]
    public async Task TC36_BR023_Probe_NEM__orphan_probe_failed_cong_1__0_voided__0_detected()
    {
        using var m = new Moi();
        var (k, _, _) = m.KhachCoDiem(100m, 100m);
        m.Dong.Now = Luc.AddHours(-30);
        await m.Tieu.RedeemAsync(Moi.TieuDto(k.Id, 40m));
        m.Dong.Now = Luc;
        m.CaiDat.GiaTri[LoyaltySettingNames.OrphanAutoVoidEnabled] = "true";
        m.Probe.Nem = new InvalidOperationException("probe hong");

        await m.MoCoi.ChayAsync();

        Assert.Equal(1d, m.Do.Tong(eCommerceMetricNames.LoyaltyOrphanRedemptionTotal, Nh("result", "probe_failed")));
        Assert.Equal(0d, m.Do.Tong(eCommerceMetricNames.LoyaltyOrphanRedemptionTotal, Nh("result", "voided")));
        Assert.Equal(0d, m.Do.Tong(eCommerceMetricNames.LoyaltyOrphanRedemptionTotal, Nh("result", "detected")));
    }

    [Fact]
    public async Task BR005_Khoa_Redeem_qua_han__NEM_0005_va_lock_timeout_total_module_loyalty_cong_1__khong_nhan_ten_khoa()
    {
        using var m = new Moi();
        var (k, _, _) = m.KhachCoDiem(100m, 100m);
        m.Nen.Khoa.LuonBan = true;

        var loi = await Assert.ThrowsAsync<BusinessException>(() => m.Tieu.RedeemAsync(Moi.TieuDto(k.Id, 10m)));

        Assert.Equal(LoyaltyErrorCodes.ConcurrencyConflict, loi.Code);
        Assert.Equal(1d, m.Do.Tong(eCommerceMetricNames.LockTimeoutTotal, Mod));
        Assert.All(m.Do.Ghi.Where(g => g.Ten == eCommerceMetricNames.LockTimeoutTotal), g => Assert.Equal(["module"], g.Nhan.Keys));
        Assert.Empty(m.Nen.Entries.TatCa);
    }

    [Fact]
    public async Task BR005_Khoa_qua_han_khi_holder_KHONG_co_metric__van_NEM_0005_khong_ban_ngoai_le_la()
    {
        using var m = new Moi(khoaCoMetric: false);
        var (k, _, _) = m.KhachCoDiem(100m, 100m);
        m.Nen.Khoa.LuonBan = true;

        var loi = await Assert.ThrowsAsync<BusinessException>(() => m.Tieu.RedeemAsync(Moi.TieuDto(k.Id, 10m)));

        Assert.Equal(LoyaltyErrorCodes.ConcurrencyConflict, loi.Code);
        Assert.Equal(0d, m.Do.Tong(eCommerceMetricNames.LockTimeoutTotal));
    }

    // ═══ E. ĐỐI SOÁT — `D-501` (4) ═══════════════════════════════════════════════════════════════════

    private sealed class MoiDoiSoat : IDisposable
    {
        public Moi M { get; } = new();
        public LoyaltyAppService Dv { get; }
        public NhaMayLogGhi Nha { get; } = new();
        public Guid TenantId { get; } = Guid.NewGuid();
        public Customer Lech1 { get; }
        public Customer Lech2 { get; }
        public Customer Khop { get; }

        public MoiDoiSoat(bool coLech = true)
        {
            Dv = new LoyaltyAppService(
                M.Nen.Accounts, M.Nen.Entries, M.Nen.Lots, M.YeuCau, M.Nen.Rules, M.Nen.Directory,
                new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()), M.Dong);
            var sc = new ServiceCollection();
            sc.AddSingleton<ILoggerFactory>(Nha);
            sc.AddSingleton(M.Nen.Tenant);
            sc.AddSingleton(M.Tb);
            Dv.LazyServiceProvider = new AbpLazyServiceProvider(sc.BuildServiceProvider());

            Khop = M.Nen.ThemKhach(10m);
            M.Nen.ThemLo(M.Nen.ThemTaiKhoan(Khop.Id), 10m);
            Lech1 = M.Nen.ThemKhach(20m);
            M.Nen.ThemLo(M.Nen.ThemTaiKhoan(Lech1.Id), coLech ? 25m : 20m);   // -5
            Lech2 = M.Nen.ThemKhach(5m);
            M.Nen.ThemTaiKhoan(Lech2.Id);                                       // +5 (0 lô) khi coLech
            if (!coLech)
            {
                M.Nen.ThemLo(M.Nen.Accounts.TatCa.Single(a => a.CustomerId == Lech2.Id), 5m);
            }
        }

        public void Dispose() => M.Dispose();
    }

    [Fact]
    public async Task D501_4_NFR003_Doi_soat_toan_tenant_lech__log_Warning_LOY_RECON_co_TenantId__KHONG_chua_customerId_nao()
    {
        using var m = new MoiDoiSoat();

        LoyaltyReconciliationDto kq;
        using (m.M.Nen.Tenant.Change(m.TenantId))
        {
            kq = await m.Dv.GetReconciliationAsync(null);
        }

        Assert.Equal(2, kq.Items.Count);
        var dong = Assert.Single(m.Nha.Log.Dong, d => d.NoiDung.Contains("[LOY-RECON]", StringComparison.Ordinal));
        Assert.Equal(LogLevel.Warning, dong.Muc);
        Assert.Contains(m.TenantId.ToString(), dong.NoiDung, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(m.TenantId, dong.Truong["TenantId"]);
        Assert.Equal(10m, dong.Truong["TongLech"]);   // |−5| + |+5|
        foreach (var khach in new[] { m.Khop, m.Lech1, m.Lech2 })
        {
            Assert.DoesNotContain(khach.Id.ToString(), dong.NoiDung, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(dong.Truong.Values, v => v is Guid g && g == khach.Id);
        }
    }

    [Fact]
    public async Task D501_4_NFR003_Doi_soat_toan_tenant_gauge_la_Sigma_tuyet_doi_10__khong_phai_tong_ham_0()
    {
        using var m = new MoiDoiSoat();

        var kq = await m.Dv.GetReconciliationAsync(null);

        Assert.Equal(0m, kq.Difference);                                                     // net triệt tiêu
        Assert.Equal(10d, m.M.Do.DocGauge(eCommerceMetricNames.LoyaltyReconciliationDifference));
        Assert.Equal("loyalty", m.M.Do.Ghi.Last(g => g.Ten == eCommerceMetricNames.LoyaltyReconciliationDifference).Nhan["module"]);
    }

    [Fact]
    public async Task D501_4_NFR003_Doi_soat_toan_tenant_KHOP__0_log_va_gauge_0()
    {
        using var m = new MoiDoiSoat(coLech: false);

        await m.Dv.GetReconciliationAsync(null);

        Assert.DoesNotContain(m.Nha.Log.Dong, d => d.NoiDung.Contains("[LOY-RECON]", StringComparison.Ordinal));
        Assert.Equal(0d, m.M.Do.DocGauge(eCommerceMetricNames.LoyaltyReconciliationDifference));
    }

    [Fact]
    public async Task D501_4_NFR003_Tra_mot_khach_lech__KHONG_log_toan_tenant_va_KHONG_ghi_de_gauge()
    {
        using var m = new MoiDoiSoat();

        var kq = await m.Dv.GetReconciliationAsync(m.Lech1.Id);

        Assert.Equal(-5m, kq.Difference);
        Assert.DoesNotContain(m.Nha.Log.Dong, d => d.NoiDung.Contains("[LOY-RECON]", StringComparison.Ordinal));
        Assert.Equal(0d, m.M.Do.DocGauge(eCommerceMetricNames.LoyaltyReconciliationDifference)); // chưa có lượt quét tenant ⇒ gauge 0

        await m.Dv.GetReconciliationAsync(null);
        await m.Dv.GetReconciliationAsync(m.Khop.Id);
        Assert.Equal(10d, m.M.Do.DocGauge(eCommerceMetricNames.LoyaltyReconciliationDifference)); // tra một khách KHÔNG ghi đè
    }

    // ═══ F. 7 METRIC ĐĂNG KÝ ĐÚNG — tên / loại / điểm phát ══════════════════════════════════════════

    [Fact]
    public void BR_METRIC_7_ten_dang_ky_dung_SRS_13__5_counter_long_2_gauge__chi_ExpiringSoon_o_ChuaCoNoiPhat()
    {
        using var m = new Moi();
        var ten = new[]
        {
            "loyalty_points_earned_total", "loyalty_points_redeemed_total", "loyalty_expiry_job_skipped_total",
            "loyalty_negative_balance_blocked_total", "loyalty_reconciliation_difference", "loyalty_points_expiring_soon",
            "loyalty_orphan_redemption_total"
        };

        foreach (var t in ten)
        {
            Assert.Contains(t, eCommerceMetricNames.All);
            Assert.Contains(t, m.Do.TenCongCu);
        }

        Assert.Equal(7, eCommerceMetricNames.All.Count(t => t.StartsWith("loyalty_", StringComparison.Ordinal)));
        Assert.Equal(["loyalty_points_expiring_soon"], eCommerceMetricNames.ChuaCoNoiPhat.Keys.Where(t => t.StartsWith("loyalty_", StringComparison.Ordinal)));
        Assert.IsType<Counter<long>>(m.Metrics.LoyaltyPointsEarned);
        Assert.IsType<Counter<long>>(m.Metrics.LoyaltyPointsRedeemed);
        Assert.IsType<Counter<long>>(m.Metrics.LoyaltyExpiryJobSkipped);
        Assert.IsType<Counter<long>>(m.Metrics.LoyaltyNegativeBalanceBlocked);
        Assert.IsType<Counter<long>>(m.Metrics.LoyaltyOrphanRedemption);
    }

    [Fact]
    public async Task TC07_Moi_phep_do_cua_luong_diem_thuong_chi_dung_nhan_trong_Allowed__khong_customerId_orderId_lockKey_va_khong_chua_Id_khach()
    {
        using var m = new Moi();
        var (k, _, _) = m.KhachCoDiem(100m, 100m);
        var don = Guid.NewGuid();
        var tieu = await m.Tieu.RedeemAsync(Moi.TieuDto(k.Id, 20m, don));
        await m.Tieu.VoidAsync(tieu.Id, new VoidRedeemDto { Reason = "huy" });
        await m.DieuChinh.AdjustAsync(Moi.Dc(k.Id, 10m));
        await Assert.ThrowsAsync<BusinessException>(() => m.Tieu.RedeemAsync(Moi.TieuDto(k.Id, 5000m)));
        m.Nen.Khoa.LuonBan = true;
        await Assert.ThrowsAsync<BusinessException>(() => m.Tieu.RedeemAsync(Moi.TieuDto(k.Id, 1m)));
        m.Nen.Khoa.LuonBan = false;
        m.Tb.JobBoQuaKhoaBan(LoyaltyExpiryJob.TenJob);
        m.Tb.JobBoQuaKhoaBan(LoyaltyOrphanRedemptionJob.TenJob);
        m.Tb.LoMoCoi("detected");

        Assert.NotEmpty(m.Do.Ghi);
        foreach (var g in m.Do.Ghi)
        {
            Assert.All(g.Nhan.Keys, key => Assert.Contains(key, eCommerceMetricTags.Allowed));
            Assert.DoesNotContain(g.Nhan.Keys, key => eCommerceMetricTags.Forbidden.Contains(key, StringComparer.OrdinalIgnoreCase));
            Assert.DoesNotContain(g.Nhan.Values, v => v is string s && (s.Contains(k.Id.ToString(), StringComparison.OrdinalIgnoreCase)
                                                                      || s.Contains(don.ToString(), StringComparison.OrdinalIgnoreCase)));
        }
    }

    // ═══ G. E1 — telemetry KHÔNG BAO GIỜ làm hỏng bút toán ════════════════════════════════════════════

    [Fact]
    public async Task E1_Bo_do_hong_NEM_trong_Add__but_toan_van_ghi_so_du_dung__log_Warning_LOY_METRIC_LOI()
    {
        using var m = new Moi();
        var (k, _, _) = m.KhachCoDiem(100m, 100m);
        m.Do.NemKhiGhi = true;

        var dto = await m.Tieu.RedeemAsync(Moi.TieuDto(k.Id, 40m));            // đường thành công (counter applied nổ)
        await Assert.ThrowsAsync<BusinessException>(() => m.Tieu.RedeemAsync(Moi.TieuDto(k.Id, 5000m))); // đường từ chối: vẫn lỗi NGHIỆP VỤ, không phải lỗi bộ đo
        m.Tb.JobBoQuaKhoaBan(LoyaltyExpiryJob.TenJob);
        m.Tb.ChenhLechDoiSoat(3m);
        m.Tb.LoMoCoi("detected");

        Assert.Equal("Applied", dto.Status);
        Assert.Equal(60m, k.Points);
        Assert.Single(m.Nen.Entries.TatCa);
        Assert.Contains(m.LogTb.Dong, d => d.Muc == LogLevel.Warning && d.NoiDung.Contains("[LOY-METRIC-LOI]", StringComparison.Ordinal));
    }

    [Fact]
    public async Task E1_Bus_ETO_NEM__bat_toan_A1_va_redeem_va_adjust_van_thanh_cong__log_Warning_LOY_ETO_LOI__so_du_dung()
    {
        using var m = new Moi();
        var k = m.Nen.ThemKhach(0m);
        m.Nen.ThemTaiKhoan(k.Id);
        m.Nen.ThemRule(rate: 0.0001m);
        m.Bus.Nem = new InvalidOperationException("outbox hong");

        var a1 = await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(k.Id, tienHang: 1_000_000m));   // +100
        m.Nen.ThemLo(m.Nen.Accounts.TatCa.Single(), 0.01m);
        var tieu = await m.Tieu.RedeemAsync(Moi.TieuDto(k.Id, 30m));
        var dc = await m.DieuChinh.AdjustAsync(Moi.Dc(k.Id, 5m));

        Assert.Equal(100m, a1.DiemTich);
        Assert.Equal("Applied", tieu.Status);
        Assert.Equal("Applied", dc.Status);
        Assert.Equal(75m, k.Points);
        Assert.Equal(3, m.Nen.Entries.TatCa.Count);
        Assert.Empty(m.Bus.DaPhat);
        Assert.Equal(3, m.LogTb.Dong.Count(d => d.Muc == LogLevel.Warning && d.NoiDung.Contains("[LOY-ETO-LOI]", StringComparison.Ordinal)));
        Assert.All(m.LogTb.Dong.Where(d => d.Muc == LogLevel.Warning), d => Assert.NotNull(d.Loi));
    }

    // ═══ H. ETO — điểm phát ═══════════════════════════════════════════════════════════════════════════

    private static void MoiETOTrongOutbox(Moi m)
        => Assert.All(m.Bus.DaPhat, d => Assert.True(d.TrongUow && d.Outbox, $"{d.Eto.GetType().Name} phải phát với onUnitOfWorkComplete:true, useOutbox:true"));

    [Fact]
    public async Task BR003_ETO_A1_chi_Earn__1_LoyaltyPointsEarnedEto_OrderId_bang_RetailBillId__Points_bang_but_toan__AggregateVersion_1__outbox_cung_UoW()
    {
        using var m = new Moi();
        var k = m.Nen.ThemKhach(0m);
        var tk = m.Nen.ThemTaiKhoan(k.Id);
        var rule = m.Nen.ThemRule(rate: 0.0001m, expiryDays: 90);
        var bill = Guid.NewGuid();

        await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(k.Id, tienHang: 250_000m, billId: bill));

        var but = Assert.Single(m.Nen.Entries.TatCa);
        var eto = Assert.IsType<LoyaltyPointsEarnedEto>(Assert.Single(m.Bus.DaPhat).Eto);
        Assert.Equal(bill, eto.OrderId);
        Assert.Equal(25m, eto.Points);
        Assert.Equal(but.AmountDelta, eto.Points);
        Assert.Equal(tk.Id, eto.AggregateId);
        Assert.Equal(1L, eto.AggregateVersion);
        Assert.Equal(k.Id, eto.CustomerId);
        Assert.Equal(rule.Id, eto.RuleId);
        Assert.Equal(Luc.AddDays(90), eto.ExpiresAtUtc);
        Assert.Equal(Luc, eto.OccurredOn);
        MoiETOTrongOutbox(m);
    }

    [Fact]
    public async Task BR003_ETO_A1_Redeem_cong_Earn__1_Redeemed_Points_duong_OrderId_bang_RetailBillId_va_1_Earned__AggregateVersion_bang_so_but_toan()
    {
        using var m = new Moi();
        var (k, tk, _) = m.KhachCoDiem(100m, 100m);
        var bill = Guid.NewGuid();

        var kq = await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(k.Id, tienHang: 600_000m, diemSuDung: 30m, billId: bill));

        var tieu = Assert.Single(m.Bus.Loai<LoyaltyPointsRedeemedEto>());
        var cong = Assert.Single(m.Bus.Loai<LoyaltyPointsEarnedEto>());
        Assert.Equal(2, m.Bus.DaPhat.Count);
        Assert.Equal(30m, tieu.Points);                       // độ lớn DƯƠNG (bút toán mang dấu âm)
        Assert.Equal(bill, tieu.OrderId);
        Assert.Equal(kq.RedemptionId, tieu.RedemptionId);
        Assert.Equal(m.Nen.Entries.TatCa.Single(e => e.EntryType == LoyaltyLedgerEntryType.Redeem).BalanceAfter, tieu.BalanceAfter);
        Assert.Equal(bill, cong.OrderId);
        Assert.Equal(60m, cong.Points);
        Assert.Equal(tk.Id, tieu.AggregateId);
        Assert.Equal(m.Nen.Entries.TatCa.Count, (int)tieu.AggregateVersion);
        Assert.Equal(m.Nen.Entries.TatCa.Count, (int)cong.AggregateVersion);
        MoiETOTrongOutbox(m);
    }

    [Fact]
    public async Task BR003_ETO_A1_khong_Earn_khong_Redeem_hoac_vang_lai__0_ETO()
    {
        using var m = new Moi();
        var k = m.Nen.ThemKhach(10m);
        m.Nen.ThemTaiKhoan(k.Id);
        m.Nen.ThemRule(rate: 0m);

        await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(k.Id, tienHang: 500_000m));   // rate 0 ⇒ không Earn
        await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(null, tienHang: 500_000m));   // vãng lai

        Assert.Empty(m.Bus.DaPhat);
        Assert.Equal(0, m.Do.SoPhepDo(eCommerceMetricNames.LoyaltyPointsEarnedTotal));
    }

    [Fact]
    public async Task BR010_ETO_A2_huy_hoa_don_co_tieu_va_tich__2_Reversed__VoidRedeem_Points_duong_va_Reversal_Points_am__OrderId_bang_RetailBillId()
    {
        using var m = new Moi();
        var (k, _, _) = m.KhachCoDiem(100m, 100m);
        var bill = Guid.NewGuid();
        var ban = await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(k.Id, tienHang: 600_000m, diemSuDung: 30m, billId: bill));
        await m.Nen.Uow.CompleteAsync();
        m.Bus.DaPhat.Clear();

        await m.Cong.HuyDiemHoaDonBanLeAsync(new HuyDiemBanLeInput(k.Id, bill, 600_000m, 0m, "POS-HUY:HD-001", [], Luc));

        var dsDao = m.Bus.Loai<LoyaltyPointsReversedEto>().ToList();
        Assert.Equal(2, dsDao.Count);
        Assert.Equal(2, m.Bus.DaPhat.Count);
        var voidRedeem = Assert.Single(dsDao, e => e.Reason == "VoidRedeem");
        var reversal = Assert.Single(dsDao, e => e.Reason == "Reversal");
        Assert.Equal(30m, voidRedeem.Points);
        Assert.Equal(ban.RedemptionId, voidRedeem.OriginRedemptionId);
        Assert.Equal(-60m, reversal.Points);
        Assert.Null(reversal.OriginRedemptionId);
        Assert.All(dsDao, e => Assert.Equal(bill, e.OrderId));
        MoiETOTrongOutbox(m);
    }

    [Fact]
    public async Task BR011_ETO_A3_tra_hang_ban_le__1_Reversed_Reversal_Points_am__OrderId_bang_RetailBillId()
    {
        using var m = new Moi();
        var k = m.Nen.ThemKhach(0m);
        m.Nen.ThemTaiKhoan(k.Id);
        m.Nen.ThemRule(rate: 0.0001m);
        var bill = Guid.NewGuid();
        await m.Cong.GhiNhanDiemHoaDonBanLeAsync(MoiTruongCong.Input(k.Id, tienHang: 600_000m, billId: bill));
        m.Bus.DaPhat.Clear();

        var tra = await m.Cong.GhiNhanDaoDiemTraHangBanLeAsync(k.Id, bill, Guid.NewGuid(), 600_000m, 100_000m, 0m, 100_000m, 0m, "POS-TRA:HD-001");

        Assert.Equal(10m, tra.DiemThuHoi);
        var eto = Assert.IsType<LoyaltyPointsReversedEto>(Assert.Single(m.Bus.DaPhat).Eto);
        Assert.Equal("Reversal", eto.Reason);
        Assert.Equal(-10m, eto.Points);
        Assert.Equal(bill, eto.OrderId);
        MoiETOTrongOutbox(m);
    }

    [Fact]
    public async Task BR004_ETO_HTTP_redeem__1_Redeemed_OrderId_bang_OrderId_cua_DTO__Points_duong__BalanceAfter_dung__outbox()
    {
        using var m = new Moi();
        var (k, tk, _) = m.KhachCoDiem(100m, 100m);
        var don = Guid.NewGuid();

        var dto = await m.Tieu.RedeemAsync(Moi.TieuDto(k.Id, 40m, don));

        var eto = Assert.IsType<LoyaltyPointsRedeemedEto>(Assert.Single(m.Bus.DaPhat).Eto);
        Assert.Equal(don, eto.OrderId);
        Assert.Equal(dto.Id, eto.RedemptionId);
        Assert.Equal(40m, eto.Points);
        Assert.Equal(60m, eto.BalanceAfter);
        Assert.Equal(tk.Id, eto.AggregateId);
        Assert.Equal(1L, eto.AggregateVersion);
        MoiETOTrongOutbox(m);
    }

    [Fact]
    public async Task BR009_ETO_HTTP_void__1_Reversed_VoidRedeem_Points_duong__OrderId_cua_lo_tieu__OriginRedemptionId__AggregateVersion_2()
    {
        using var m = new Moi();
        var (k, _, _) = m.KhachCoDiem(100m, 100m);
        var don = Guid.NewGuid();
        var dto = await m.Tieu.RedeemAsync(Moi.TieuDto(k.Id, 40m, don));
        m.Bus.DaPhat.Clear();

        await m.Tieu.VoidAsync(dto.Id, new VoidRedeemDto { Reason = "huy don" });

        var eto = Assert.IsType<LoyaltyPointsReversedEto>(Assert.Single(m.Bus.DaPhat).Eto);
        Assert.Equal("VoidRedeem", eto.Reason);
        Assert.Equal(40m, eto.Points);
        Assert.Equal(don, eto.OrderId);
        Assert.Equal(dto.Id, eto.OriginRedemptionId);
        Assert.Equal(100m, eto.BalanceAfter);
        Assert.Equal(2L, eto.AggregateVersion);
        MoiETOTrongOutbox(m);
    }

    [Fact]
    public async Task BR024_ETO_Adjust_cong_Applied__Earned_OrderId_null__Adjust_tru__Reversed_Reason_Adjust_Points_am_OrderId_null()
    {
        using var m = new Moi();
        var (k, _, _) = m.KhachCoDiem(100m, 100m);

        await m.DieuChinh.AdjustAsync(Moi.Dc(k.Id, 25m));
        await m.DieuChinh.AdjustAsync(Moi.Dc(k.Id, -10m));

        var cong = Assert.Single(m.Bus.Loai<LoyaltyPointsEarnedEto>());
        var tru = Assert.Single(m.Bus.Loai<LoyaltyPointsReversedEto>());
        Assert.Equal(2, m.Bus.DaPhat.Count);
        Assert.Null(cong.OrderId);
        Assert.Equal(25m, cong.Points);
        Assert.Equal("Adjust", tru.Reason);
        Assert.Equal(-10m, tru.Points);
        Assert.Null(tru.OrderId);
        Assert.Null(tru.OriginRedemptionId);
        Assert.Equal(1L, cong.AggregateVersion);
        Assert.Equal(2L, tru.AggregateVersion);
        MoiETOTrongOutbox(m);
    }

    [Fact]
    public async Task BR024_ETO_Adjust_cho_duyet__0_ETO_0_counter__duyet_xong_moi_1_ETO__tu_choi_0_ETO()
    {
        using var m = new Moi();
        m.CaiDat.GiaTri[LoyaltySettingNames.AdjustApprovalThreshold] = "1";
        var k = m.Nen.ThemKhach(10m);
        m.Nen.ThemRule();

        var cho = await m.DieuChinh.AdjustAsync(Moi.Dc(k.Id, 20m));
        var choTuChoi = await m.DieuChinh.AdjustAsync(Moi.Dc(k.Id, 30m));
        Assert.Equal("PendingApproval", cho.Status);
        Assert.Empty(m.Bus.DaPhat);
        Assert.Equal(0, m.Do.SoPhepDo(eCommerceMetricNames.LoyaltyPointsEarnedTotal));

        m.Nguoi.IdNguoi = Guid.NewGuid();
        await m.DieuChinh.RejectAsync(choTuChoi.Id, new RejectAdjustmentDto { Reason = "sai phieu" });
        Assert.Empty(m.Bus.DaPhat);

        await m.DieuChinh.ApproveAsync(cho.Id);

        var eto = Assert.IsType<LoyaltyPointsEarnedEto>(Assert.Single(m.Bus.DaPhat).Eto);
        Assert.Equal(20m, eto.Points);
        Assert.Null(eto.OrderId);
        Assert.Equal(1d, m.Do.Tong(eCommerceMetricNames.LoyaltyPointsEarnedTotal, Mod, Nh("channel", "adjust")));
        MoiETOTrongOutbox(m);
    }

    [Fact]
    public async Task BR_ETO_AggregateVersion_la_so_but_toan_cua_tai_khoan__tang_dan_1_2_3_qua_3_thao_tac()
    {
        using var m = new Moi();
        var (k, _, _) = m.KhachCoDiem(100m, 100m);

        await m.Tieu.RedeemAsync(Moi.TieuDto(k.Id, 10m));
        await m.DieuChinh.AdjustAsync(Moi.Dc(k.Id, 5m));
        await m.DieuChinh.AdjustAsync(Moi.Dc(k.Id, -3m));

        Assert.Equal([1L, 2L, 3L], m.Bus.DaPhat.Select(d => d.Eto switch
        {
            LoyaltyPointsRedeemedEto r => r.AggregateVersion,
            LoyaltyPointsEarnedEto e => e.AggregateVersion,
            LoyaltyPointsReversedEto v => v.AggregateVersion,
            _ => -1L
        }).ToArray());
    }

    [Fact]
    public async Task BR_ETO_Khong_cho_ETO_ExpiringSoon_nao_duoc_phat__chua_co_noi_phat_theo_SRS()
    {
        using var m = new Moi();
        var (k, _, _) = m.KhachCoDiem(100m, 100m, hanNgay: 30, han: Luc.AddDays(10));
        await m.Tieu.RedeemAsync(Moi.TieuDto(k.Id, 1m));
        await m.HetHan.ChayAsync();
        await m.MoCoi.ChayAsync();

        Assert.Empty(m.Bus.Loai<LoyaltyPointsExpiringSoonEto>());
        Assert.Equal(0d, m.Do.DocGauge(eCommerceMetricNames.LoyaltyPointsExpiringSoon));
    }

    // ═══ I. ETO — hợp đồng kiểu (TC-19, E1, không PII) ═══════════════════════════════════════════════

    private static readonly Type[] CacEto =
    [typeof(LoyaltyPointsEarnedEto), typeof(LoyaltyPointsRedeemedEto), typeof(LoyaltyPointsReversedEto), typeof(LoyaltyPointsExpiringSoonEto)];

    [Fact]
    public void TC19_E1_4_ETO_la_INotificationEvent__khong_co_truong_double_float__diem_la_decimal__khong_PII()
    {
        Assert.Equal(4, CacEto.Length);
        foreach (var t in CacEto)
        {
            Assert.True(typeof(INotificationEvent).IsAssignableFrom(t), $"{t.Name} phải là INotificationEvent (E1: sự kiện THÔNG BÁO)");
            var props = t.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            Assert.DoesNotContain(props, p => p.PropertyType == typeof(double) || p.PropertyType == typeof(float)
                                             || p.PropertyType == typeof(double?) || p.PropertyType == typeof(float?));
            Assert.DoesNotContain(props, p => p.Name is "Name" or "FullName" or "Phone" or "PhoneNumber" or "Email" or "CustomerName");
            Assert.Contains(props, p => p.Name == "Points" && p.PropertyType == typeof(decimal));
            Assert.Contains(props, p => p.Name == "CustomerId" && p.PropertyType == typeof(Guid));
            Assert.NotNull(t.GetCustomAttribute<SerializableAttribute>());
        }
    }

    [Fact]
    public void E1_Loyalty_KHONG_co_handler_nao_tieu_thu_4_ETO__khong_dung_ETO_de_doi_so_du()
    {
        var cacKieu = typeof(LoyaltyTelemetry).Assembly.GetTypes().Concat(typeof(LoyaltyPointsEarnedEto).Assembly.GetTypes());
        var handler = cacKieu.Where(t => t.GetInterfaces().Any(i => i.IsGenericType
                                                                    && (i.GetGenericTypeDefinition() == typeof(IDistributedEventHandler<>) || i.GetGenericTypeDefinition() == typeof(ILocalEventHandler<>))
                                                                    && CacEto.Contains(i.GetGenericArguments()[0]))).ToList();

        Assert.Empty(handler);
    }

    [Fact]
    public async Task E1_So_du_va_but_toan_KHONG_phu_thuoc_bus__bus_nem_hay_khong_ket_qua_ledger_giong_het()
    {
        decimal Chay(bool nemBus)
        {
            using var m = new Moi();
            m.Bus.Nem = nemBus ? new InvalidOperationException("x") : null;
            var (k, _, _) = m.KhachCoDiem(100m, 100m);
            m.Tieu.RedeemAsync(Moi.TieuDto(k.Id, 40m)).GetAwaiter().GetResult();
            m.DieuChinh.AdjustAsync(Moi.Dc(k.Id, 7m)).GetAwaiter().GetResult();
            return k.Points * 1000m + m.Nen.Entries.TatCa.Count;
        }

        Assert.Equal(Chay(false), Chay(true));
        await Task.CompletedTask;
    }

    [Fact]
    public void D501_Ma_Customers_0018_cua_telemetry_khop_CustomerErrorCodes_DiemKhongDu__chong_lech_hang_chuoi()
    {
        Assert.Equal(CustomerErrorCodes.DiemKhongDu, LoyaltyTelemetry.MaKhachKhongDuDiem);
        Assert.True(LoyaltyTelemetry.LaLoiTieuDiem(new BusinessException(CustomerErrorCodes.DiemKhongDu)));
        Assert.True(LoyaltyTelemetry.LaLoiTieuDiem(new BusinessException(LoyaltyErrorCodes.InsufficientPoints)));
        Assert.False(LoyaltyTelemetry.LaLoiTieuDiem(new BusinessException(LoyaltyErrorCodes.ConcurrencyConflict)));
    }

    [Fact]
    public void E1_LoyaltyTelemetry_la_ha_tang_noi_bo__ITransientDependency_khong_phai_app_service_khong_route()
    {
        var t = typeof(LoyaltyTelemetry);

        Assert.True(typeof(ITransientDependency).IsAssignableFrom(t));
        Assert.False(typeof(Volo.Abp.Application.Services.IApplicationService).IsAssignableFrom(t));
        Assert.Null(t.GetCustomAttribute<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>());
    }
}
