using eCommerce.Customers;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Messaging.Idempotency;
using eCommerce.Sales;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Linq;
using Volo.Abp.Settings;
using Volo.Abp.Threading;

namespace eCommerce.Loyalty.Tests;

/// <summary>
/// `LOY-001` lát `2c` **lượt ③a** (`N226`, vai `qa`) — hai job nền: <c>LoyaltyExpiryJob</c> (hết hạn điểm, `D10`, `BR-020`) và
/// <c>LoyaltyOrphanRedemptionJob</c> (đối soát lô tiêu mồ côi, `D-164` (3), `D-490` (1)(b), `BR-023`, **`TC-34…TC-37`**), cổng chung
/// <c>LoyaltyJobGate</c>, cờ <c>Loyalty:Workers:Enabled</c> và `TC-28` (UoW) cho phần mới.
/// 📌 Sổ khách là `CustomerLedger`/`CustomerDirectory` THẬT trên repo in-memory; khoá phân tán/UoW/guard giả (đã có integration thật ở `PostgreSqlLoyaltyWorkersTests`).
/// 📌 Lô tiêu cần hoàn được (`void`) tạo bằng `LoyaltyRedemptionWriter.RedeemAsync` THẬT; lô chỉ để chọn ứng viên dựng bằng `LoyaltyRedemption.Begin/MarkApplied`.
/// </summary>
public class LoyaltyWorkersTests
{
    private static readonly DateTime Luc = LoyaltyTestKit.Now; // 2026-12-12 03:00 UTC = 10:00 VN ⇒ kỳ `2026-12-12`
    private static readonly DateOnly Ky = LoyaltyProgramRule.BusinessDateVn(Luc);

    // ═══ Hạ tầng giả ═════════════════════════════════════════════════════════════════════════════════

    private sealed class GuardJob : IIdempotencyGuard
    {
        private readonly Dictionary<IdempotencyKey, (string? Payload, string? Ket)> _daCo = [];
        public List<IdempotencyKey> Khoa { get; } = [];
        public int SoLanXuLy { get; private set; }

        /// <summary>Mô phỏng mất hết vết idempotency (Redis/DB sạch) — lưới 2 (lô về 0) phải chặn nhân đôi.</summary>
        public void QuenHet() => _daCo.Clear();

        public async Task<IdempotencyOutcome> ThucThiAsync(
            IdempotencyKey key, string? payloadJson, Func<CancellationToken, Task<string?>> xuLy, CancellationToken cancellationToken = default)
        {
            Khoa.Add(key);
            if (_daCo.TryGetValue(key, out var cu))
            {
                return new IdempotencyOutcome(IdempotencyOutcomeKind.TraVeKetQuaCu, cu.Ket);
            }

            SoLanXuLy++;
            var ket = await xuLy(cancellationToken); // lỗi lan nguyên instance, không lưu kết quả (guard thật ghi `ThatBai`)
            _daCo[key] = (payloadJson, ket);
            return new IdempotencyOutcome(IdempotencyOutcomeKind.DaThucThi, ket);
        }
    }

    private sealed class KhoaHeaderTuSinh : ILoyaltyIdempotencyKeyAccessor
    {
        private int _n;
        public string? LayIdempotencyKey() => "wk-" + (++_n);
    }

    private sealed class CaiDatJob : ISettingProvider
    {
        public Dictionary<string, string?> GiaTri { get; } = [];

        public Task<string?> GetOrNullAsync(string name) => Task.FromResult(GiaTri.GetValueOrDefault(name));

        public Task<List<SettingValue>> GetAllAsync(string[] names)
            => Task.FromResult(names.Where(GiaTri.ContainsKey).Select(n => new SettingValue(n, GiaTri[n])).ToList());

        public Task<List<SettingValue>> GetAllAsync()
            => Task.FromResult(GiaTri.Select(kv => new SettingValue(kv.Key, kv.Value)).ToList());

        public Task<List<SettingValue>> GetAllAsync(string providerName, string providerKey) => GetAllAsync();
    }

    private sealed class ProbeGia : IOrderExistenceProbe
    {
        public HashSet<Guid> Co { get; } = [];
        public Exception? Nem { get; set; }
        public Func<Task>? KhiGoi { get; set; }
        public List<List<Guid>> LanGoi { get; } = [];
        public IEnumerable<Guid> DaHoi => LanGoi.SelectMany(x => x);

        public async Task<IReadOnlySet<Guid>> LocateExistingAsync(IReadOnlyCollection<Guid> orderIds, CancellationToken cancellationToken = default)
        {
            LanGoi.Add(orderIds.ToList());
            if (KhiGoi is not null)
            {
                await KhiGoi();
            }

            if (Nem is not null)
            {
                throw Nem;
            }

            return orderIds.Where(Co.Contains).ToHashSet();
        }
    }

    /// <summary>Job mồ côi + ghi lại hai điểm móc metric (③b) — chứng minh móc được gọi đúng chỗ.</summary>
    private sealed class JobMoCoiDo : LoyaltyOrphanRedemptionJob
    {
        public List<Guid?> ProbeThatBai { get; } = [];
        public List<(Guid LoId, Guid DonId, bool AutoVoid)> PhatHien { get; } = [];

        public JobMoCoiDo(
            Volo.Abp.Domain.Repositories.IRepository<LoyaltyRedemption, Guid> redemptions, LoyaltyJobGate cong, LoyaltyRedemptionWriter ghi,
            IOrderExistenceProbe probe, ISettingProvider caiDat, Volo.Abp.Uow.IUnitOfWorkManager uow, Volo.Abp.MultiTenancy.ICurrentTenant tenant,
            Volo.Abp.Timing.IClock clock, IAsyncQueryableExecuter thucThi, ILogger<LoyaltyOrphanRedemptionJob> logger)
            : base(redemptions, cong, ghi, probe, caiDat, uow, tenant, clock, thucThi, logger)
        {
        }

        protected override void GhiNhanProbeThatBai(Guid? tenantId, Exception ex)
        {
            ProbeThatBai.Add(tenantId);
            base.GhiNhanProbeThatBai(tenantId, ex);
        }

        protected override void GhiNhanPhatHienMoCoi(Guid? tenantId, Guid redemptionId, Guid orderId, bool autoVoid)
        {
            PhatHien.Add((redemptionId, orderId, autoVoid));
            base.GhiNhanPhatHienMoCoi(tenantId, redemptionId, orderId, autoVoid);
        }
    }

    private sealed class MoiTruongJob
    {
        public MoiTruongCong Nen { get; } = new();
        public GuardJob Guard { get; } = new();
        public CaiDatJob CaiDat { get; } = new();
        public DongHoGia Dong { get; } = new();
        public ProbeGia Probe { get; } = new();
        public LogGhi<LoyaltyJobGate> LogCong { get; } = new();
        public LogGhi<LoyaltyExpiryJob> LogHetHan { get; } = new();
        public LogGhi<LoyaltyOrphanRedemptionJob> LogMoCoi { get; } = new();
        public LogGhi<LoyaltyRedemptionWriter> LogTieu { get; } = new();
        public LoyaltyJobGate Cong { get; }
        public LoyaltyRedemptionWriter Tieu { get; }
        public LoyaltyExpiryJob HetHan { get; }
        public JobMoCoiDo MoCoi { get; }

        public MoiTruongJob()
        {
            var thucThi = new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>());
            var guid = new GuidLoy();
            Cong = new LoyaltyJobGate(Nen.Khoa, Guard, Nen.UowManager, TaoDataFilter(), thucThi, LogCong);
            Tieu = new LoyaltyRedemptionWriter(
                Nen.Accounts, Nen.Rules, Nen.Lots, Nen.Redemptions, Nen.Consumptions, Nen.Entries, Nen.GiuKhoa, Nen.SoKhach, Nen.Directory,
                Nen.UowManager, guid, Nen.Tenant, Dong, thucThi, Guard, new KhoaHeaderTuSinh(), LogTieu);
            HetHan = new LoyaltyExpiryJob(
                Nen.Rules, Nen.Accounts, Nen.Lots, Nen.Entries, Cong, Nen.GiuKhoa, Nen.SoKhach, Nen.Directory, Nen.UowManager, guid, Nen.Tenant,
                Dong, thucThi, LogHetHan);
            MoCoi = new JobMoCoiDo(Nen.Redemptions, Cong, Tieu, Probe, CaiDat, Nen.UowManager, Nen.Tenant, Dong, thucThi, LogMoCoi);
            Dong.Now = Luc;
        }

        private static IDataFilter TaoDataFilter()
        {
            var sc = new ServiceCollection();
            sc.AddOptions<AbpDataFilterOptions>();
            sc.AddSingleton(typeof(IDataFilter<>), typeof(DataFilter<>));
            return new DataFilter(sc.BuildServiceProvider());
        }

        /// <summary>Khách có `diem` điểm + account + MỘT lô `diem` (hạn tuỳ chọn) + rule hiệu lực (expiry tuỳ chọn, chỉ thêm khi chưa có rule nào).</summary>
        public (Customer Khach, LoyaltyAccount Tk, LoyaltyPointCreditLot Lo) KhachCoDiem(decimal diem, DateTime? han = null, int? ruleExpiryDays = null)
        {
            var k = Nen.ThemKhach(diem);
            var tk = Nen.ThemTaiKhoan(k.Id);
            var lo = Nen.ThemLo(tk, diem, han);
            if (!Nen.Rules.TatCa.Any())
            {
                Nen.ThemRule(expiryDays: ruleExpiryDays);
            }

            return (k, tk, lo);
        }

        /// <summary>Lô tiêu THẬT (qua `RedeemAsync`) tại thời điểm `luc`; trả Id lô tiêu + đơn.</summary>
        public async Task<(Customer Khach, LoyaltyPointCreditLot Lo, Guid RedId, Guid DonId)> TieuThatAsync(
            decimal diem, decimal amount, DateTime luc, DateTime? han = null)
        {
            var (k, _, lo) = KhachCoDiem(diem, han);
            var don = Guid.NewGuid();
            Dong.Now = luc;
            var dto = await Tieu.RedeemAsync(new RedeemPointsDto { CustomerId = k.Id, OrderId = don, Amount = amount, Currency = "VND" });
            return (k, lo, dto.Id, don);
        }

        /// <summary>Lô tiêu `Applied` dựng thẳng bằng domain (chỉ để thử chọn ứng viên / probe — KHÔNG hoàn được).</summary>
        public LoyaltyRedemption LoGia(Guid? orderId, DateTime appliedAt, Guid? billId = null)
        {
            var k = Nen.ThemKhach(100m);
            var tk = Nen.ThemTaiKhoan(k.Id);
            var r = LoyaltyRedemption.Begin(Guid.NewGuid(), tk, 10m, "gia-" + Guid.NewGuid().ToString("N"), orderId, billId, appliedAt);
            r.MarkApplied(90m, appliedAt);
            Nen.Redemptions.Them(r);
            return r;
        }

        public void BatAutoVoid(bool bat = true) => CaiDat.GiaTri[LoyaltySettingNames.OrphanAutoVoidEnabled] = bat ? "true" : "false";

        public int SoGhiLoyalty => Nen.TongGhiLoyalty;
    }

    private static decimal Points(MoiTruongJob e, Guid khach) => e.Nen.Khach.TatCa.Single(k => k.Id == khach).Points;

    private static IEnumerable<LoyaltyPointLedgerEntry> BtExpire(MoiTruongJob e)
        => e.Nen.Entries.TatCa.Where(x => x.EntryType == LoyaltyLedgerEntryType.Expire);

    private static bool CoDong(LogGhi<LoyaltyExpiryJob> log, LogLevel muc, string ma) => log.Dong.Any(d => d.Muc == muc && d.NoiDung.Contains(ma, StringComparison.Ordinal));

    // ═══ A. LoyaltyExpiryJob — `D10`, BR-020 ═════════════════════════════════════════════════════════

    [Fact]
    public async Task BR020_Expiry_mac_dinh_rule_PointExpiryDays_NULL_thi_0_viec__lo_het_han_khong_bi_dong_toi()
    {
        var e = new MoiTruongJob();
        var (_, _, lo) = e.KhachCoDiem(100m, han: Luc.AddDays(-1), ruleExpiryDays: null);

        var loi = await e.HetHan.ChayAsync();

        Assert.Equal(0, loi);
        Assert.Equal(100m, lo.RemainingAmount);
        Assert.Empty(e.Nen.Entries.TatCa);
        Assert.Empty(e.Guard.Khoa);
        Assert.Empty(e.Nen.Khoa.DaXin); // không xin cả khoá job — không tenant đủ điều kiện
    }

    [Theory]
    [InlineData("khong_hoat_dong")]
    [InlineData("het_hieu_luc_hom_nay")]
    [InlineData("chua_hieu_luc")]
    public async Task BR020_Expiry_rule_khong_hieu_luc_hom_nay_thi_0_viec(string loai)
    {
        var e = new MoiTruongJob();
        var khach = e.Nen.ThemKhach(100m);
        var tk = e.Nen.ThemTaiKhoan(khach.Id);
        var lo = e.Nen.ThemLo(tk, 100m, Luc.AddDays(-1));
        switch (loai)
        {
            case "khong_hoat_dong": e.Nen.ThemRule(expiryDays: 90, active: false); break;
            case "het_hieu_luc_hom_nay": e.Nen.ThemRule(expiryDays: 90, from: new DateOnly(2026, 1, 1), to: Ky); break; // To là mốc loại trừ (From <= d < To)
            default: e.Nen.ThemRule(expiryDays: 90, from: Ky.AddDays(1)); break;
        }

        await e.HetHan.ChayAsync();

        Assert.Equal(100m, lo.RemainingAmount);
        Assert.Empty(e.Nen.Entries.TatCa);
    }

    [Fact]
    public async Task BR020_D10_Expiry_tenant_co_rule_PointExpiryDays_duong__lo_het_han_ra_but_toan_Expire_AmountDelta_AM_dung_DiemDaDao()
    {
        var e = new MoiTruongJob();
        var (k, tk, lo) = e.KhachCoDiem(100m, han: Luc.AddDays(-1), ruleExpiryDays: 90);

        var loi = await e.HetHan.ChayAsync();

        Assert.Equal(0, loi);
        var bt = Assert.Single(BtExpire(e));
        Assert.Equal(-100m, bt.AmountDelta); // CHECK dấu: Expire < 0
        Assert.Equal(0m, bt.BalanceAfter);
        Assert.Equal(LoyaltyConsts.ReferenceTypes.CreditLot, bt.ReferenceType);
        Assert.Equal(LoyaltyConsts.ReferenceTypes.IdOf(lo.Id), bt.ReferenceId);
        Assert.Equal(tk.Id, bt.AccountId);
        Assert.Equal(0m, lo.RemainingAmount);
        Assert.Equal(0m, Points(e, k.Id)); // sổ khách giảm đúng 1 lần
        Assert.Contains(e.Guard.Khoa, g => g.ToString() == $"LoyaltyExpire:host:{Ky:yyyy-MM-dd}");
        Assert.Contains(LoyaltyConsts.LockKeys.ExpireJob(null, Ky), e.Nen.Khoa.TenDaXin);
        Assert.Contains(LoyaltyConsts.LockKeys.Redeem(null, k.Id), e.Nen.Khoa.TenDaXin); // giữ khoá Redeem của khách
    }

    [Fact]
    public async Task BR020_Expiry_FIFO_nhieu_lo__lo_het_han_som_nhat_ra_but_toan_truoc__lo_con_han_khong_bi_dong_toi()
    {
        var e = new MoiTruongJob();
        var k = e.Nen.ThemKhach(60m);
        var tk = e.Nen.ThemTaiKhoan(k.Id);
        var muon = e.Nen.ThemLo(tk, 20m, Luc.AddDays(-1), earned: Luc.AddDays(-100));
        var som = e.Nen.ThemLo(tk, 30m, Luc.AddDays(-5), earned: Luc.AddDays(-200));
        var conHan = e.Nen.ThemLo(tk, 10m, Luc.AddDays(30), earned: Luc.AddDays(-10));
        e.Nen.ThemRule(expiryDays: 90);

        await e.HetHan.ChayAsync();

        var ra = e.Nen.Entries.ThuTuChen.Where(x => x.EntryType == LoyaltyLedgerEntryType.Expire).ToList();
        Assert.Equal(2, ra.Count);
        Assert.Equal(LoyaltyConsts.ReferenceTypes.IdOf(som.Id), ra[0].ReferenceId); // FIFO theo ExpiresAtUtc
        Assert.Equal(-30m, ra[0].AmountDelta);
        Assert.Equal(30m, ra[0].BalanceAfter);
        Assert.Equal(LoyaltyConsts.ReferenceTypes.IdOf(muon.Id), ra[1].ReferenceId);
        Assert.Equal(-20m, ra[1].AmountDelta);
        Assert.Equal(10m, ra[1].BalanceAfter);
        Assert.Equal(10m, Points(e, k.Id));
        Assert.Equal(10m, conHan.RemainingAmount);
        Assert.Equal(0m, som.RemainingAmount);
        Assert.Equal(0m, muon.RemainingAmount);
    }

    [Fact]
    public async Task D45_Expiry_DiemDaDao_0__khach_het_diem_thi_KHONG_ghi_but_toan_nhung_lo_van_ve_0_va_Warning()
    {
        var e = new MoiTruongJob();
        var k = e.Nen.ThemKhach(0m); // Points = 0 (đã tiêu/đảo hết bằng đường khác)
        var tk = e.Nen.ThemTaiKhoan(k.Id);
        var lo = e.Nen.ThemLo(tk, 50m, Luc.AddDays(-1));
        e.Nen.ThemRule(expiryDays: 90);

        var loi = await e.HetHan.ChayAsync();

        Assert.Equal(0, loi);
        Assert.Empty(BtExpire(e)); // 0 bút toán — giữ CHECK Expire < 0, không ghi AmountDelta = 0
        Assert.Empty(e.Nen.Entries.TatCa);
        Assert.Equal(0m, lo.RemainingAmount); // lô vẫn được đóng
        Assert.Equal(0m, Points(e, k.Id));
        Assert.True(CoDong(e.LogHetHan, LogLevel.Warning, "[LOY-EXPIRE-KEP0]"));
    }

    [Fact]
    public async Task D45_Expiry_so_du_khach_it_hon_lo__chi_thu_phan_con_lai_AmountDelta_am_DiemDaDao_Warning_RECON()
    {
        var e = new MoiTruongJob();
        var k = e.Nen.ThemKhach(20m);
        var tk = e.Nen.ThemTaiKhoan(k.Id);
        var lo = e.Nen.ThemLo(tk, 50m, Luc.AddDays(-1));
        e.Nen.ThemRule(expiryDays: 90);

        await e.HetHan.ChayAsync();

        var bt = Assert.Single(BtExpire(e));
        Assert.Equal(-20m, bt.AmountDelta); // −DiemDaDao (kẹp), KHÔNG −50
        Assert.Equal(0m, bt.BalanceAfter);
        Assert.Equal(0m, lo.RemainingAmount);
        Assert.True(CoDong(e.LogHetHan, LogLevel.Warning, "[LOY-RECON]"));
    }

    [Fact]
    public async Task BR011_Expiry_tai_khoan_bi_khoa_van_het_han_diem__EnsureCanTransact_KHONG_ap_dung_cho_Expire()
    {
        var e = new MoiTruongJob();
        var (k, tk, lo) = e.KhachCoDiem(40m, han: Luc.AddDays(-1), ruleExpiryDays: 90);
        tk.Suspend("qa khoa tai khoan");

        var loi = await e.HetHan.ChayAsync();

        Assert.Equal(0, loi);
        var bt = Assert.Single(BtExpire(e));
        Assert.Equal(-40m, bt.AmountDelta);
        Assert.Equal(0m, lo.RemainingAmount);
        Assert.Equal(0m, Points(e, k.Id));
    }

    [Fact]
    public async Task BR012_Expiry_chay_lai_cung_ky__idempotency_TraVeKetQuaCu__khong_nhan_doi_but_toan()
    {
        var e = new MoiTruongJob();
        var (k, _, _) = e.KhachCoDiem(100m, han: Luc.AddDays(-1), ruleExpiryDays: 90);
        await e.HetHan.ChayAsync();
        var khoa1 = e.Guard.Khoa.Count;

        var loi = await e.HetHan.ChayAsync(); // cùng kỳ (restart worker `RunOnStart`)

        Assert.Equal(0, loi);
        Assert.Single(BtExpire(e));
        Assert.Equal(1, e.Guard.SoLanXuLy); // guard không chạy lại phần việc
        Assert.Equal(khoa1 + 1, e.Guard.Khoa.Count); // nhưng ĐÃ hỏi guard lần 2
        Assert.Equal(0m, Points(e, k.Id));
    }

    [Fact]
    public async Task BR012_Expiry_guard_hong_van_khong_nhan_doi__lo_da_ve_0_thi_khong_con_duoc_chon_lan_sau()
    {
        var e = new MoiTruongJob();
        var (k, _, _) = e.KhachCoDiem(100m, han: Luc.AddDays(-1), ruleExpiryDays: 90);
        await e.HetHan.ChayAsync();
        e.Guard.QuenHet(); // mất vết idempotency
        var bt1 = BtExpire(e).Count();

        await e.HetHan.ChayAsync();

        Assert.Equal(1, bt1);
        Assert.Single(BtExpire(e)); // lô RemainingAmount = 0 ⇒ không được chọn lại
        Assert.Equal(2, e.Guard.SoLanXuLy); // guard CÓ chạy lại phần việc, nhưng không ghi thêm
        Assert.Equal(0m, Points(e, k.Id));
    }

    [Fact]
    public async Task BR020_Expiry_khoa_job_ban_SkipIfBusy__0_viec_0_vet_guard_Warning()
    {
        var e = new MoiTruongJob();
        var (k, _, lo) = e.KhachCoDiem(100m, han: Luc.AddDays(-1), ruleExpiryDays: 90);
        e.Nen.Khoa.BanTheoTen.Add(LoyaltyConsts.LockKeys.ExpireJob(null, Ky));

        var loi = await e.HetHan.ChayAsync();

        Assert.Equal(0, loi); // bận không phải lỗi
        Assert.Equal(100m, lo.RemainingAmount);
        Assert.Empty(e.Nen.Entries.TatCa);
        Assert.Empty(e.Guard.Khoa);
        Assert.Equal(100m, Points(e, k.Id));
        Assert.Contains(e.LogCong.Dong, d => d.Muc == LogLevel.Warning && d.NoiDung.Contains("[LOY-JOB-SKIP]", StringComparison.Ordinal));
    }

    [Fact]
    public async Task BR020_Expiry_khach_khong_con__bo_qua_lo_giu_nguyen_Warning_khong_ghi()
    {
        var e = new MoiTruongJob();
        var tk = e.Nen.ThemTaiKhoan(Guid.NewGuid()); // account còn nhưng khách không còn (xoá mềm)
        var lo = e.Nen.ThemLo(tk, 30m, Luc.AddDays(-1));
        e.Nen.ThemRule(expiryDays: 90);

        var loi = await e.HetHan.ChayAsync();

        Assert.Equal(0, loi);
        Assert.Equal(30m, lo.RemainingAmount);
        Assert.Empty(e.Nen.Entries.TatCa);
        Assert.True(CoDong(e.LogHetHan, LogLevel.Warning, "[LOY-EXPIRE-KHACH-MAT]"));
    }

    [Fact]
    public async Task TC28_Expiry_moi_UoW_cua_job_la_requiresNew__phan_ghi_moi_khach_la_giao_dich()
    {
        var e = new MoiTruongJob();
        e.KhachCoDiem(100m, han: Luc.AddDays(-1), ruleExpiryDays: 90);
        e.KhachCoDiem(50m, han: Luc.AddDays(-2));
        e.Nen.UowManager.LanBegin.Clear();

        await e.HetHan.ChayAsync();

        Assert.NotEmpty(e.Nen.UowManager.LanBegin);
        Assert.All(e.Nen.UowManager.LanBegin, l => Assert.True(l.RequiresNew));
        Assert.Equal(2, e.Nen.UowManager.LanBegin.Count(l => l.RequiresNew && l.IsTransactional)); // đúng 1 UoW ghi / khách (2 khách)
    }

    // ═══ B. LoyaltyOrphanRedemptionJob — TC-34…TC-37, BR-023 ═════════════════════════════════════════

    [Theory]
    [InlineData(null)]
    [InlineData("false")]
    [InlineData("")]
    public async Task TC37_BR023_AutoVoid_MAC_DINH_TAT__0_ghi_ke_ca_OrphanCheckedAtUtc_va_vet_guard__chi_log_va_moc_metric(string? cai)
    {
        var e = new MoiTruongJob();
        if (cai is not null)
        {
            e.CaiDat.GiaTri[LoyaltySettingNames.OrphanAutoVoidEnabled] = cai;
        }

        var coDon = e.LoGia(Guid.NewGuid(), Luc.AddHours(-30));
        var moCoi = e.LoGia(Guid.NewGuid(), Luc.AddHours(-30));
        e.Probe.Co.Add(coDon.OrderId!.Value);
        var truocGhi = e.SoGhiLoyalty;
        var truocPoints = e.Nen.Khach.TatCa.Sum(x => x.Points);
        e.Nen.Khoa.DaXin.Clear();

        var loi = await e.MoCoi.ChayAsync();

        Assert.Equal(0, loi);
        Assert.Equal(truocGhi, e.SoGhiLoyalty); // 0 ghi vào mọi repo Loyalty
        Assert.Equal(truocPoints, e.Nen.Khach.TatCa.Sum(x => x.Points));
        Assert.Null(coDon.OrphanCheckedAtUtc); // TẮT ⇒ kể cả "đơn có" cũng KHÔNG đánh dấu
        Assert.Null(moCoi.OrphanCheckedAtUtc);
        Assert.Equal(LoyaltyRedemptionStatus.Applied, moCoi.Status);
        Assert.Empty(e.Guard.Khoa); // không cả vết idempotency
        Assert.Equal([LoyaltyConsts.LockKeys.OrphanReconcile(null, Ky)], e.Nen.Khoa.TenDaXin.ToArray()); // chỉ khoá job, 0 khoá Redeem/Void
        var ph = Assert.Single(e.MoCoi.PhatHien); // vẫn PHÁT HIỆN + BÁO
        Assert.Equal((moCoi.Id, moCoi.OrderId!.Value, false), ph);
        Assert.Contains(e.LogMoCoi.Dong, d => d.Muc == LogLevel.Warning && d.NoiDung.Contains("[LOY-ORPHAN-PHATHIEN]", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TC34_BR023_AutoVoid_BAT_don_CO__0_void__OrphanCheckedAtUtc_khac_null__khong_quet_lai()
    {
        var e = new MoiTruongJob();
        e.BatAutoVoid();
        var (k, _, redId, don) = await e.TieuThatAsync(100m, 40m, Luc);
        e.Probe.Co.Add(don);
        e.Dong.Now = Luc.AddHours(25);
        var diemTruoc = Points(e, k.Id);

        var loi = await e.MoCoi.ChayAsync();

        Assert.Equal(0, loi);
        var lo = await e.Nen.Redemptions.GetAsync(redId);
        Assert.Equal(LoyaltyRedemptionStatus.Applied, lo.Status); // 0 void
        Assert.Equal(e.Dong.Now, lo.OrphanCheckedAtUtc);
        Assert.Equal(diemTruoc, Points(e, k.Id));
        Assert.DoesNotContain(e.Nen.Entries.TatCa, x => x.EntryType == LoyaltyLedgerEntryType.VoidRedeem);
        Assert.Empty(e.MoCoi.PhatHien);
        Assert.Contains(e.Guard.Khoa, g => g.ToString() == $"LoyaltyReconcile:host:{LoyaltyProgramRule.BusinessDateVn(e.Dong.Now):yyyy-MM-dd}"); // kỳ = ngày VN lúc chạy

        e.Probe.LanGoi.Clear();
        await e.MoCoi.ChayAsync(); // lần sau: lô đã `OrphanCheckedAtUtc` ⇒ không còn là ứng viên
        Assert.Empty(e.Probe.LanGoi);
    }

    [Fact]
    public async Task TC35_BR023_AutoVoid_BAT_don_KHONG_co__void_dung_1_lyDo_OrphanReconcile__hoan_lo__ExpiresAtUtc_khong_doi()
    {
        var e = new MoiTruongJob();
        e.BatAutoVoid();
        var han = Luc.AddDays(60);
        var (k, lo, redId, _) = await e.TieuThatAsync(100m, 40m, Luc, han);
        Assert.Equal(60m, lo.RemainingAmount);
        Assert.Equal(60m, Points(e, k.Id));
        e.Dong.Now = Luc.AddHours(25); // quá grace 24 giờ; probe rỗng ⇒ đơn không tồn tại

        var loi = await e.MoCoi.ChayAsync();

        Assert.Equal(0, loi);
        var tieu = await e.Nen.Redemptions.GetAsync(redId);
        Assert.Equal(LoyaltyRedemptionStatus.Voided, tieu.Status);
        Assert.Equal("OrphanReconcile", tieu.VoidReason);
        Assert.Equal(LoyaltyOrphanRedemptionJob.LyDoVoid, tieu.VoidReason);
        Assert.Equal(100m, lo.RemainingAmount); // hoàn đúng lô
        Assert.Equal(han, lo.ExpiresAtUtc);     // giữ hạn gốc (BR-016)
        Assert.Equal(100m, Points(e, k.Id));
        var hoan = Assert.Single(e.Nen.Entries.TatCa, x => x.EntryType == LoyaltyLedgerEntryType.VoidRedeem);
        Assert.Equal(40m, hoan.AmountDelta);
        var ph = Assert.Single(e.MoCoi.PhatHien);
        Assert.True(ph.AutoVoid);

        await e.MoCoi.ChayAsync(); // chạy lại: không void lần 2
        Assert.Single(e.Nen.Entries.TatCa, x => x.EntryType == LoyaltyLedgerEntryType.VoidRedeem);
        Assert.Equal(100m, Points(e, k.Id));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TC36_BR023_Probe_NEM__fail_closed_0_void__dung_tenant__moc_probe_failed__ung_vien_con_cho_nhip_sau(bool autoVoid)
    {
        var e = new MoiTruongJob();
        e.BatAutoVoid(autoVoid);
        var (k1, lo1, red1, _) = await e.TieuThatAsync(100m, 40m, Luc);
        var (k2, lo2, red2, _) = await e.TieuThatAsync(100m, 30m, Luc);
        e.Dong.Now = Luc.AddHours(25);
        e.Probe.Nem = new TimeoutException("probe timeout (giả)");
        var truocGhi = e.SoGhiLoyalty;

        var loi = await e.MoCoi.ChayAsync();

        Assert.Equal(1, loi); // tenant lỗi (không nuốt)
        Assert.Equal(truocGhi, e.SoGhiLoyalty); // 0 ghi
        Assert.Equal(LoyaltyRedemptionStatus.Applied, (await e.Nen.Redemptions.GetAsync(red1)).Status);
        Assert.Equal(LoyaltyRedemptionStatus.Applied, (await e.Nen.Redemptions.GetAsync(red2)).Status);
        Assert.Equal(60m, Points(e, k1.Id));
        Assert.Equal(70m, Points(e, k2.Id));
        Assert.Equal(60m, lo1.RemainingAmount);
        Assert.Single(e.MoCoi.ProbeThatBai); // `probe_failed` +1
        Assert.Contains(e.LogMoCoi.Dong, d => d.Muc == LogLevel.Error && d.NoiDung.Contains("[LOY-ORPHAN-PROBE-FAILED]", StringComparison.Ordinal));
        Assert.Empty(e.MoCoi.PhatHien); // không "đoán chắc là mồ côi"
        Assert.Null((await e.Nen.Redemptions.GetAsync(red1)).OrphanCheckedAtUtc);

        // Nhịp sau: probe hồi phục ⇒ ứng viên vẫn còn (chưa bị đánh dấu) và được xử lý.
        e.Probe.Nem = null;
        var loi2 = await e.MoCoi.ChayAsync();
        Assert.Equal(0, loi2);
        Assert.Equal(autoVoid ? LoyaltyRedemptionStatus.Voided : LoyaltyRedemptionStatus.Applied, (await e.Nen.Redemptions.GetAsync(red1)).Status);
        Assert.Equal(autoVoid ? LoyaltyRedemptionStatus.Voided : LoyaltyRedemptionStatus.Applied, (await e.Nen.Redemptions.GetAsync(red2)).Status);
        Assert.Equal(autoVoid ? 100m : 60m, Points(e, k1.Id));
        Assert.Equal(autoVoid ? 100m : 70m, Points(e, k2.Id));
    }

    [Fact]
    public async Task TC36_BR023_Probe_NEM_o_lo_dau__khong_hoi_lo_thu_hai_cua_cung_tenant_101_ung_vien_2_lo()
    {
        var e = new MoiTruongJob();
        e.BatAutoVoid();
        var n = LoyaltyOrphanRedemptionJob.KichThuocLoProbe + 1;
        var ds = Enumerable.Range(0, n).Select(_ => e.LoGia(Guid.NewGuid(), Luc.AddHours(-30))).ToList();
        e.Probe.Nem = new InvalidOperationException("db chet (gia)");

        var loi = await e.MoCoi.ChayAsync();

        Assert.Equal(1, loi);
        Assert.Single(e.Probe.LanGoi); // dừng tenant sau lần ném đầu
        Assert.Equal(LoyaltyOrphanRedemptionJob.KichThuocLoProbe, e.Probe.LanGoi[0].Count);
        Assert.All(ds, d => Assert.Equal(LoyaltyRedemptionStatus.Applied, d.Status));
    }

    [Fact]
    public async Task BR023_Ung_vien_chi_gom_Applied_co_OrderId_qua_grace_chua_checked__khong_lay_ca_ngoai_dieu_kien()
    {
        var e = new MoiTruongJob();
        var dung = e.LoGia(Guid.NewGuid(), Luc.AddHours(-30));
        var bien = e.LoGia(Guid.NewGuid(), Luc.AddHours(-24)); // đúng mép grace: AppliedAtUtc <= now − 24h ⇒ lấy
        var chuaQuaGrace = e.LoGia(Guid.NewGuid(), Luc.AddHours(-23));
        var daVoid = e.LoGia(Guid.NewGuid(), Luc.AddHours(-30));
        daVoid.MarkVoided("tay", Luc);
        var khongOrderId = e.LoGia(null, Luc.AddHours(-30), billId: Guid.NewGuid());
        var daKiem = e.LoGia(Guid.NewGuid(), Luc.AddHours(-30));
        daKiem.MarkOrphanChecked(Luc.AddHours(-1));
        e.Probe.Co.UnionWith([dung.OrderId!.Value, bien.OrderId!.Value]);

        await e.MoCoi.ChayAsync(); // auto-void TẮT: chỉ chọn ứng viên + hỏi probe, 0 ghi

        var hoi = e.Probe.DaHoi.ToHashSet();
        Assert.Equal(2, hoi.Count);
        Assert.Contains(dung.OrderId!.Value, hoi);
        Assert.Contains(bien.OrderId!.Value, hoi);
        Assert.DoesNotContain(chuaQuaGrace.OrderId!.Value, hoi);
        Assert.DoesNotContain(daVoid.OrderId!.Value, hoi);
        Assert.DoesNotContain(daKiem.OrderId!.Value, hoi);
    }

    [Fact]
    public async Task BR023_Lo_da_doi_trang_thai_giua_luc_quet_va_void_0010__bo_qua_khong_phai_loi_khong_void_lan_2()
    {
        var e = new MoiTruongJob();
        e.BatAutoVoid();
        var (k, lo, redId, _) = await e.TieuThatAsync(100m, 40m, Luc);
        e.Dong.Now = Luc.AddHours(25);
        // Giữa lúc job quét ứng viên và lúc void: đường khác (người dùng) đã `void` lô này.
        e.Probe.KhiGoi = async () =>
        {
            e.Probe.KhiGoi = null;
            await e.Tieu.VoidAsync(redId, new VoidRedeemDto { Reason = "tay" });
        };

        var loi = await e.MoCoi.ChayAsync();

        Assert.Equal(0, loi); // 0010 không phải lỗi của job
        var tieu = await e.Nen.Redemptions.GetAsync(redId);
        Assert.Equal(LoyaltyRedemptionStatus.Voided, tieu.Status);
        Assert.Equal("tay", tieu.VoidReason); // giữ lý do của đường đã void trước
        Assert.Single(e.Nen.Entries.TatCa, x => x.EntryType == LoyaltyLedgerEntryType.VoidRedeem); // đúng 1 lần hoàn
        Assert.Equal(100m, Points(e, k.Id));
        Assert.Equal(100m, lo.RemainingAmount);
        Assert.DoesNotContain(e.LogMoCoi.Dong, d => d.Muc == LogLevel.Error);
        Assert.Contains(e.LogMoCoi.Dong, d => d.NoiDung.Contains("[LOY-ORPHAN-DADOI]", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(null, true, true)]       // trống ⇒ 24 + cảnh báo (trong thực tế Setting mặc định "24" luôn có giá trị)
    [InlineData("24", true, false)]
    [InlineData("abc", true, true)]
    [InlineData("", true, true)]
    [InlineData("-5", true, true)]
    [InlineData("1.5", true, true)]
    [InlineData("  ", true, true)]
    public async Task BR023_Grace_sai_hoac_trong_hoac_am__dung_24_gio_va_canh_bao__lo_30_gio_la_ung_vien_lo_1_gio_thi_khong(string? grace, bool lo30LaUngVien, bool canhBao)
    {
        var e = new MoiTruongJob();
        if (grace is not null)
        {
            e.CaiDat.GiaTri[LoyaltySettingNames.OrphanRedemptionGraceHours] = grace;
        }

        var cu = e.LoGia(Guid.NewGuid(), Luc.AddHours(-30));
        var moi = e.LoGia(Guid.NewGuid(), Luc.AddHours(-1));

        await e.MoCoi.ChayAsync();

        var hoi = e.Probe.DaHoi.ToHashSet();
        Assert.Equal(lo30LaUngVien, hoi.Contains(cu.OrderId!.Value));
        Assert.DoesNotContain(moi.OrderId!.Value, hoi); // KHÔNG âm thầm coi là 0 (quét cả lô mới tạo)
        Assert.Equal(canhBao, e.LogMoCoi.Dong.Any(d => d.Muc == LogLevel.Warning && d.NoiDung.Contains("[LOY-ORPHAN-GRACE]", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("48", false, false)] // lô 30 giờ chưa quá 48 giờ
    [InlineData("0", true, true)]    // grace 0 hợp lệ ⇒ lô 1 giờ cũng là ứng viên
    [InlineData("12", true, false)]
    public async Task BR023_Grace_hop_le_duoc_ton_trong__khong_canh_bao(string grace, bool lo30, bool lo1)
    {
        var e = new MoiTruongJob();
        e.CaiDat.GiaTri[LoyaltySettingNames.OrphanRedemptionGraceHours] = grace;
        var cu = e.LoGia(Guid.NewGuid(), Luc.AddHours(-30));
        var moi = e.LoGia(Guid.NewGuid(), Luc.AddHours(-1));

        await e.MoCoi.ChayAsync();

        var hoi = e.Probe.DaHoi.ToHashSet();
        Assert.Equal(lo30, hoi.Contains(cu.OrderId!.Value));
        Assert.Equal(lo1, hoi.Contains(moi.OrderId!.Value));
        Assert.DoesNotContain(e.LogMoCoi.Dong, d => d.NoiDung.Contains("[LOY-ORPHAN-GRACE]", StringComparison.Ordinal));
    }

    [Fact]
    public async Task BR023_Khoa_job_ban_SkipIfBusy__khong_hoi_probe_0_ghi()
    {
        var e = new MoiTruongJob();
        e.BatAutoVoid();
        e.LoGia(Guid.NewGuid(), Luc.AddHours(-30));
        e.Nen.Khoa.BanTheoTen.Add(LoyaltyConsts.LockKeys.OrphanReconcile(null, Ky));
        var truocGhi = e.SoGhiLoyalty;

        var loi = await e.MoCoi.ChayAsync();

        Assert.Equal(0, loi);
        Assert.Empty(e.Probe.LanGoi);
        Assert.Equal(truocGhi, e.SoGhiLoyalty);
        Assert.Empty(e.Guard.Khoa);
    }

    [Fact]
    public async Task BR023_Khong_co_lo_nao_can_kiem__0_viec_khong_xin_khoa()
    {
        var e = new MoiTruongJob();
        e.LoGia(null, Luc.AddHours(-30), billId: Guid.NewGuid());

        var loi = await e.MoCoi.ChayAsync();

        Assert.Equal(0, loi);
        Assert.Empty(e.Nen.Khoa.DaXin);
        Assert.Empty(e.Probe.LanGoi);
    }

    [Fact]
    public async Task TC28_Orphan_moi_UoW_cua_job_la_requiresNew__danh_dau_va_void_la_giao_dich()
    {
        var e = new MoiTruongJob();
        e.BatAutoVoid();
        var (_, _, _, donCo) = await e.TieuThatAsync(100m, 40m, Luc);
        var (_, _, _, _) = await e.TieuThatAsync(100m, 30m, Luc);
        e.Probe.Co.Add(donCo);
        e.Dong.Now = Luc.AddHours(25);
        e.Nen.UowManager.LanBegin.Clear();

        await e.MoCoi.ChayAsync();

        Assert.NotEmpty(e.Nen.UowManager.LanBegin);
        Assert.All(e.Nen.UowManager.LanBegin, l => Assert.True(l.RequiresNew));
        Assert.Equal(2, e.Nen.UowManager.LanBegin.Count(l => l.IsTransactional)); // 1 đánh dấu + 1 void
    }

    // ═══ C. Cờ vận hành, kiến trúc TC-28 (reflection), cổng ═══════════════════════════════════════════

    [Fact]
    public void BR023_Workers_Enabled_mac_dinh_FALSE_va_bind_dung_section_Loyalty_Workers()
    {
        Assert.False(new LoyaltyWorkersOptions().Enabled);
        Assert.Equal("Loyalty:Workers", LoyaltyWorkersOptions.Section);

        var tat = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>()).Build();
        Assert.False(tat.GetSection(LoyaltyWorkersOptions.Section).Get<LoyaltyWorkersOptions>() is { Enabled: true });
        var bat = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Loyalty:Workers:Enabled"] = "true" }).Build();
        Assert.True(bat.GetSection(LoyaltyWorkersOptions.Section).Get<LoyaltyWorkersOptions>()!.Enabled);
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

    private static async Task<QuanLyWorkerGia> KhoiTaoModuleAsync(bool? enabled)
    {
        var quanLy = new QuanLyWorkerGia();
        var sc = new ServiceCollection();
        sc.AddLogging();
        sc.AddSingleton<ICancellationTokenProvider>(NullCancellationTokenProvider.Instance);
        sc.AddSingleton<IBackgroundWorkerManager>(quanLy);
        sc.AddTransient<AbpAsyncTimer>();
        sc.AddTransient<LoyaltyExpiryWorker>();
        sc.AddTransient<LoyaltyOrphanRedemptionWorker>();
        sc.AddSingleton<IOptions<LoyaltyWorkersOptions>>(Options.Create(new LoyaltyWorkersOptions { Enabled = enabled ?? false }));
        var sp = sc.BuildServiceProvider();

        await new LoyaltyApplicationModule().OnApplicationInitializationAsync(new ApplicationInitializationContext(sp));
        return quanLy;
    }

    [Theory]
    [InlineData(null)]
    [InlineData(false)]
    public async Task BR023_Workers_TAT__module_KHONG_dang_ky_worker_nao(bool? enabled)
    {
        var quanLy = await KhoiTaoModuleAsync(enabled);

        Assert.Empty(quanLy.DaThem);
    }

    [Fact]
    public async Task BR023_Workers_BAT__module_dang_ky_dung_hai_worker__thieu_dong_dang_ky_thi_job_khong_bao_gio_chay()
    {
        var quanLy = await KhoiTaoModuleAsync(true);

        Assert.Equal(2, quanLy.DaThem.Count);
        Assert.Contains(typeof(LoyaltyExpiryWorker), quanLy.DaThem);
        Assert.Contains(typeof(LoyaltyOrphanRedemptionWorker), quanLy.DaThem);
    }

    [Fact]
    public void TC28_Job_va_Worker_la_ha_tang_noi_bo__khong_la_AppService_khong_sinh_route__chi_ChayAsync_la_diem_vao_public()
    {
        var kieu = new[] { typeof(LoyaltyExpiryJob), typeof(LoyaltyOrphanRedemptionJob), typeof(LoyaltyJobGate), typeof(LoyaltyExpiryWorker), typeof(LoyaltyOrphanRedemptionWorker) };
        foreach (var k in kieu)
        {
            Assert.False(typeof(IApplicationService).IsAssignableFrom(k), $"{k.Name} không được là app service (sinh route công khai).");
            Assert.False(typeof(IRemoteService).IsAssignableFrom(k), $"{k.Name} không được là IRemoteService.");
            Assert.Empty(k.GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), true));
        }

        Assert.True(typeof(ITransientDependency).IsAssignableFrom(typeof(LoyaltyExpiryJob)));
        Assert.True(typeof(ITransientDependency).IsAssignableFrom(typeof(LoyaltyOrphanRedemptionJob)));
        Assert.True(typeof(ITransientDependency).IsAssignableFrom(typeof(LoyaltyJobGate)));
        Assert.True(typeof(AsyncPeriodicBackgroundWorkerBase).IsAssignableFrom(typeof(LoyaltyExpiryWorker)));
        Assert.True(typeof(AsyncPeriodicBackgroundWorkerBase).IsAssignableFrom(typeof(LoyaltyOrphanRedemptionWorker)));

        foreach (var job in new[] { typeof(LoyaltyExpiryJob), typeof(LoyaltyOrphanRedemptionJob) })
        {
            var congKhai = job.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly)
                .Select(m => m.Name).ToArray();
            Assert.Equal(["ChayAsync"], congKhai);
        }
    }

    [Fact]
    public void BR020_Cong_job_Ky_dinh_dang_yyyy_MM_dd_va_ten_tenant_host_khi_null()
    {
        Assert.Equal("2026-12-12", LoyaltyJobGate.Ky(new DateOnly(2026, 12, 12)));
        Assert.Equal("host", LoyaltyJobGate.TenTenant(null));
        var t = Guid.NewGuid();
        Assert.Equal(t.ToString(), LoyaltyJobGate.TenTenant(t));
    }
}
