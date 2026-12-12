using eCommerce.Customers;
using eCommerce.Kernel.Money;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Messaging;
using eCommerce.Messaging.Idempotency;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Linq;
using Volo.Abp.Settings;
using Volo.Abp.Users;

namespace eCommerce.Loyalty.Tests;

/// <summary>
/// `LOY-001` lát `2c` **lượt ②** (`N225`, vai `qa`) — **5 method GHI** (`redeem`/`void`/`adjust`/`approve`/`reject`): `LoyaltyRedemptionWriter` +
/// `LoyaltyAdjustmentWriter` (logic) mà `LoyaltyAppService` uỷ quyền (quyền/virtual ở `LoyaltyAppServiceKienTrucTests`). `D-500` (ii), `D-494`, `D-490`,
/// `BR-005/006/009/011/012/013/016/017/024`, `TC-04/05/06/07/24/38/39/40`.
/// 📌 Sổ khách là `CustomerLedger`/`CustomerDirectory` THẬT trên repo in-memory (`Customer.Points` thật, `Customers:0018` thật); khoá phân tán/UoW giả.
/// Idempotency: `GuardGia` mô phỏng đúng 4 kết cục của `IIdempotencyGuard` thật (chạy · phát lại · xung đột payload · đang xử lý) — guard thật
/// trên PostgreSQL ở `PostgreSqlLoyaltyGhiTests` (integration).
/// </summary>
public class LoyaltyAppServiceGhiTests
{
    private static readonly DateTime Luc = LoyaltyTestKit.Now;

    // ═══ Hạ tầng giả ═════════════════════════════════════════════════════════════════════════════════

    private sealed class GuardGia : IIdempotencyGuard
    {
        private readonly Dictionary<IdempotencyKey, (string? Payload, string? Ket)> _daCo = [];
        public List<IdempotencyKey> Khoa { get; } = [];
        public int SoLanXuLy { get; private set; }

        public async Task<IdempotencyOutcome> ThucThiAsync(
            IdempotencyKey key, string? payloadJson, Func<CancellationToken, Task<string?>> xuLy, CancellationToken cancellationToken = default)
        {
            Khoa.Add(key);
            if (_daCo.TryGetValue(key, out var cu))
            {
                return cu.Payload == payloadJson
                    ? new IdempotencyOutcome(IdempotencyOutcomeKind.TraVeKetQuaCu, cu.Ket)
                    : new IdempotencyOutcome(IdempotencyOutcomeKind.XungDotPayload, null, MessagingErrorCodes.PayloadConflict);
            }

            SoLanXuLy++;
            var ket = await xuLy(cancellationToken); // lỗi nghiệp vụ lan nguyên instance (guard thật cũng không nuốt) — không lưu kết quả
            _daCo[key] = (payloadJson, ket);
            return new IdempotencyOutcome(IdempotencyOutcomeKind.DaThucThi, ket);
        }
    }

    private sealed class KhoaHeaderGia : ILoyaltyIdempotencyKeyAccessor
    {
        public string? Gia { get; set; }
        public string? LayIdempotencyKey() => Gia;
    }

    private sealed class NguoiGia : ICurrentUser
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

    private sealed class CaiDatGia : ISettingProvider
    {
        public Dictionary<string, string?> GiaTri { get; } = [];

        public Task<string?> GetOrNullAsync(string name) => Task.FromResult(GiaTri.GetValueOrDefault(name));

        public Task<List<SettingValue>> GetAllAsync(string[] names)
            => Task.FromResult(names.Where(GiaTri.ContainsKey).Select(n => new SettingValue(n, GiaTri[n])).ToList());

        public Task<List<SettingValue>> GetAllAsync()
            => Task.FromResult(GiaTri.Select(kv => new SettingValue(kv.Key, kv.Value)).ToList());

        public Task<List<SettingValue>> GetAllAsync(string providerName, string providerKey) => GetAllAsync();
    }

    private sealed class MoiTruongGhi
    {
        public MoiTruongCong Nen { get; } = new();
        public RepoLoy<LoyaltyAdjustmentRequest> YeuCau { get; } = new();
        public GuardGia Guard { get; } = new();
        public KhoaHeaderGia Header { get; } = new() { Gia = "khoa-1" };
        public NguoiGia Nguoi { get; } = new();
        public CaiDatGia CaiDat { get; } = new();
        public DongHoGia Dong { get; } = new();
        public LogGhi<LoyaltyRedemptionWriter> LogTieu { get; } = new();
        public LogGhi<LoyaltyAdjustmentWriter> LogDieuChinh { get; } = new();
        public LoyaltyRedemptionWriter Tieu { get; }
        public LoyaltyAdjustmentWriter DieuChinh { get; }

        public MoiTruongGhi()
        {
            var thucThi = new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>());
            var guid = new GuidLoy();
            Tieu = new LoyaltyRedemptionWriter(
                Nen.Accounts, Nen.Rules, Nen.Lots, Nen.Redemptions, Nen.Consumptions, Nen.Entries, Nen.GiuKhoa, Nen.SoKhach, Nen.Directory,
                Nen.UowManager, guid, Nen.Tenant, Dong, thucThi, Guard, Header, LogTieu);
            DieuChinh = new LoyaltyAdjustmentWriter(
                YeuCau, Nen.Accounts, Nen.Rules, Nen.Lots, Nen.Entries, Nen.Resolver, Nen.GiuKhoa, Nen.SoKhach, Nen.Directory,
                Nen.UowManager, guid, Nen.Tenant, Nguoi, CaiDat, Dong, thucThi, Guard, LogDieuChinh);
        }

        /// <summary>Khách có `diem` điểm + account + MỘT lô `diem` (hạn tuỳ chọn) + rule hiệu lực.</summary>
        public (Customer Khach, LoyaltyAccount Tk, LoyaltyPointCreditLot Lo) KhachCoDiem(decimal diem, DateTime? han = null, bool rule = true)
        {
            var k = Nen.ThemKhach(diem);
            var tk = Nen.ThemTaiKhoan(k.Id);
            var lo = Nen.ThemLo(tk, diem > 0m ? diem : 1m, han);
            if (diem <= 0m)
            {
                LoyaltyLotAllocator.ReduceForReversal([lo], 1m, null); // lô về 0
            }

            if (rule && !Nen.Rules.TatCa.Any())
            {
                Nen.ThemRule();
            }

            return (k, tk, lo);
        }

        public static RedeemPointsDto TieuDto(Guid khach, decimal amount, Guid? orderId = null, string tien = "VND")
            => new() { CustomerId = khach, OrderId = orderId ?? Guid.NewGuid(), Amount = amount, Currency = tien };

        public bool CoGhi => Nen.TongGhiLoyalty > 0 || Nen.Khach.TongSoLanGhi > 0 || YeuCau.TongSoLanGhi > 0;
    }

    private static async Task<BusinessException> NemAsync(Func<Task> viec) => await Assert.ThrowsAsync<BusinessException>(viec);

    private static void KhongGhiGi(MoiTruongGhi m, Customer khach, LoyaltyPointCreditLot lo, decimal diemTruoc, decimal conLai)
    {
        Assert.Equal(diemTruoc, khach.Points);
        Assert.Equal(conLai, lo.RemainingAmount);
        Assert.Empty(m.Nen.Redemptions.TatCa);
        Assert.Empty(m.Nen.Entries.TatCa);
        Assert.Empty(m.Nen.Consumptions.TatCa);
    }

    // ═══ 1. REDEEM ═══════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task BR013_TC24_Redeem_thieu_Idempotency_Key_NEM_0006_0_lo_tieu_0_guard()
    {
        var m = new MoiTruongGhi { Header = { Gia = null } };
        var (k, _, lo) = m.KhachCoDiem(100m);

        var loi = await NemAsync(() => m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 10m)));

        Assert.Equal(LoyaltyErrorCodes.MissingIdempotencyKey, loi.Code);
        KhongGhiGi(m, k, lo, 100m, 100m);
        Assert.Empty(m.Guard.Khoa);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task BR013_Redeem_header_trang_cung_NEM_0006(string khoa)
    {
        var m = new MoiTruongGhi { Header = { Gia = khoa } };
        var (k, _, _) = m.KhachCoDiem(100m);

        var loi = await NemAsync(() => m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 10m)));

        Assert.Equal(LoyaltyErrorCodes.MissingIdempotencyKey, loi.Code);
    }

    [Fact]
    public async Task BR005_BR006_TC04_Redeem_200_tru_diem_giam_lo_ghi_Redeem_am_lo_tieu_Applied_va_guard_dung_scope()
    {
        var m = new MoiTruongGhi { Header = { Gia = "  khoa-xyz " } };
        var (k, tk, lo) = m.KhachCoDiem(100m);
        var order = Guid.NewGuid();

        var kq = await m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 70m, order));

        Assert.Equal(("Applied", 70m, 30m, k.Id, tk.Id, order), (kq.Status, kq.Amount, kq.BalanceAfter, kq.CustomerId, kq.AccountId, kq.OrderId));
        Assert.Equal("khoa-xyz", kq.IdempotencyKey); // header được cắt khoảng trắng
        Assert.Equal(30m, k.Points);
        Assert.Equal(30m, lo.RemainingAmount);
        var but = Assert.Single(m.Nen.Entries.TatCa);
        Assert.Equal((LoyaltyLedgerEntryType.Redeem, -70m, 30m, "Redemption"), (but.EntryType, but.AmountDelta, but.BalanceAfter, but.ReferenceType));
        Assert.Equal(kq.Id.ToString("D"), but.ReferenceId);
        Assert.Equal(70m, m.Nen.Consumptions.TatCa.Sum(c => c.Amount));
        var guard = Assert.Single(m.Guard.Khoa);
        Assert.Equal(("loyalty:redeem", "khoa-xyz"), (guard.Scope, guard.Value));
    }

    [Fact]
    public async Task BR006_TC04_Redeem_FIFO_theo_han_gan_nhat_truoc__lo_50_het_som_lo_100_muon_tieu_70_ra_0_va_80()
    {
        var m = new MoiTruongGhi();
        var k = m.Nen.ThemKhach(150m);
        var tk = m.Nen.ThemTaiKhoan(k.Id);
        var som = m.Nen.ThemLo(tk, 50m, Luc.AddDays(10));
        var muon = m.Nen.ThemLo(tk, 100m, Luc.AddDays(60));
        m.Nen.ThemRule();

        await m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 70m));

        Assert.Equal((0m, 80m), (som.RemainingAmount, muon.RemainingAmount));
        Assert.Equal(2, m.Nen.Consumptions.TatCa.Count);
    }

    [Fact]
    public async Task D500_ii_Redeem_amount_0_va_am_NEM_0003_khong_ghi_gi_khong_goi_guard()
    {
        foreach (var amount in new[] { 0m, -1m, -0.01m })
        {
            var m = new MoiTruongGhi();
            var (k, _, lo) = m.KhachCoDiem(100m);

            var loi = await NemAsync(() => m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, amount)));

            Assert.Equal(LoyaltyErrorCodes.InvalidRedeemAmount, loi.Code);
            KhongGhiGi(m, k, lo, 100m, 100m);
            Assert.Empty(m.Guard.Khoa);
        }
    }

    [Theory]
    [InlineData("0.001")]
    [InlineData("1.234")]
    [InlineData("10.005")]
    public async Task BR001_Redeem_amount_qua_2_chu_so_thap_phan_NEM_0003_khong_lam_tron_ngam(string amount)
    {
        var m = new MoiTruongGhi();
        var (k, _, lo) = m.KhachCoDiem(100m);

        var loi = await NemAsync(() => m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture))));

        Assert.Equal(LoyaltyErrorCodes.InvalidRedeemAmount, loi.Code);
        KhongGhiGi(m, k, lo, 100m, 100m);
    }

    [Fact]
    public async Task D500_ii_BR005_TC06_Redeem_vuot_kha_dung_dung_0_01_NEM_0001_0_doi_lo_0_ghi__bang_kha_dung_thi_THANH_CONG()
    {
        var m = new MoiTruongGhi();
        var (k, _, lo) = m.KhachCoDiem(100m);

        var loi = await NemAsync(() => m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 100.01m)));

        Assert.Equal(LoyaltyErrorCodes.InsufficientPoints, loi.Code);
        KhongGhiGi(m, k, lo, 100m, 100m);

        // Biên: đúng bằng khả dụng ⇒ được, về 0 (không âm — TC-07).
        var kq = await m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 100m));
        Assert.Equal(0m, kq.BalanceAfter);
        Assert.Equal(0m, k.Points);
        Assert.Equal(0m, lo.RemainingAmount);

        // Lượt 2 vượt (khả dụng giờ là 0) ⇒ 0001, số dư không âm.
        m.Header.Gia = "khoa-2";
        var loi2 = await NemAsync(() => m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 0.01m)));
        Assert.Equal(LoyaltyErrorCodes.InsufficientPoints, loi2.Code);
        Assert.Equal(0m, k.Points);
    }

    [Fact]
    public async Task BR006_TC05_Redeem_lo_het_han_chua_quet_KHONG_duoc_tieu__Points_50_lo_30_het_han_cong_20_con_han_yeu_cau_40_la_0001_yeu_cau_20_duoc()
    {
        var m = new MoiTruongGhi();
        var k = m.Nen.ThemKhach(50m);
        var tk = m.Nen.ThemTaiKhoan(k.Id);
        var heHan = m.Nen.ThemLo(tk, 30m, Luc.AddDays(-1));
        var conHan = m.Nen.ThemLo(tk, 20m, Luc.AddDays(30));
        m.Nen.ThemRule();

        var loi = await NemAsync(() => m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 40m)));
        Assert.Equal(LoyaltyErrorCodes.InsufficientPoints, loi.Code);
        Assert.Equal((30m, 20m, 50m), (heHan.RemainingAmount, conHan.RemainingAmount, k.Points));

        m.Header.Gia = "khoa-2";
        await m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 20m));
        Assert.Equal((30m, 0m), (heHan.RemainingAmount, conHan.RemainingAmount));
    }

    [Fact]
    public async Task BR015_Redeem_khong_co_rule_hieu_luc_NEM_0002_fail_closed()
    {
        var m = new MoiTruongGhi();
        var (k, _, lo) = m.KhachCoDiem(100m, rule: false);

        var loi = await NemAsync(() => m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 10m)));

        Assert.Equal(LoyaltyErrorCodes.NoEffectiveRule, loi.Code);
        Assert.Equal(100m, lo.RemainingAmount);
    }

    [Fact]
    public async Task BR003_Redeem_orderId_hoac_customerId_rong_NEM_0008()
    {
        var m = new MoiTruongGhi();
        var (k, _, _) = m.KhachCoDiem(100m);

        var a = await NemAsync(() => m.Tieu.RedeemAsync(new RedeemPointsDto { CustomerId = k.Id, OrderId = Guid.Empty, Amount = 10m, Currency = "VND" }));
        var b = await NemAsync(() => m.Tieu.RedeemAsync(new RedeemPointsDto { CustomerId = Guid.Empty, OrderId = Guid.NewGuid(), Amount = 10m, Currency = "VND" }));

        Assert.Equal(LoyaltyErrorCodes.MissingReference, a.Code);
        Assert.Equal(LoyaltyErrorCodes.MissingReference, b.Code);
        Assert.Empty(m.Nen.Entries.TatCa);
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("")]
    public async Task T2_Redeem_tien_te_khac_VND_NEM_Money_0001(string tien)
    {
        var m = new MoiTruongGhi();
        var (k, _, lo) = m.KhachCoDiem(100m);

        var loi = await NemAsync(() => m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 10m, tien: tien)));

        Assert.Equal(MoneyErrorCodes.CurrencyMismatch, loi.Code);
        KhongGhiGi(m, k, lo, 100m, 100m);
    }

    [Fact]
    public async Task TC_Redeem_khach_khong_ton_tai_hoac_chua_co_account_NEM_0004_va_KHONG_tao_account()
    {
        var m = new MoiTruongGhi();
        m.Nen.ThemRule();
        var khachKhongAccount = m.Nen.ThemKhach(100m);

        var a = await NemAsync(() => m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(Guid.NewGuid(), 10m)));
        var b = await NemAsync(() => m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(khachKhongAccount.Id, 10m)));

        Assert.Equal(LoyaltyErrorCodes.AccountNotFound, a.Code);
        Assert.Equal(LoyaltyErrorCodes.AccountNotFound, b.Code);
        Assert.Empty(m.Nen.Accounts.TatCa);
        Assert.Equal(100m, khachKhongAccount.Points);
    }

    [Fact]
    public async Task BR011_Redeem_tai_khoan_Suspended_NEM_0009_0_doi_lo()
    {
        var m = new MoiTruongGhi();
        var (k, tk, lo) = m.KhachCoDiem(100m);
        tk.Suspend("kiem tra");

        var loi = await NemAsync(() => m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 10m)));

        Assert.Equal(LoyaltyErrorCodes.AccountNotActive, loi.Code);
        KhongGhiGi(m, k, lo, 100m, 100m);
    }

    [Fact]
    public async Task BR014_DEFECT1_Redeem_xin_khoa_Redeem_TRUOC_khi_doc_khach_qua_directory()
    {
        var m = new MoiTruongGhi();
        var (k, _, _) = m.KhachCoDiem(100m);
        m.Nen.NhatKy.Clear();

        await m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 10m));

        var khoa = $"khoa:{LoyaltyConsts.LockKeys.Redeem(null, k.Id)}";
        Assert.Equal(khoa, m.Nen.NhatKy[0]);
        Assert.True(m.Nen.NhatKy.IndexOf("khach") > 0, string.Join(" | ", m.Nen.NhatKy));
        Assert.Contains(LoyaltyConsts.LockKeys.Redeem(null, k.Id), m.Nen.Khoa.TenDaXin);
    }

    // ── idempotency (BR-012) ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task BR012_Redeem_cung_khoa_cung_payload_PHAT_LAI__cung_Id_1_Redeem_1_lan_tru_diem()
    {
        var m = new MoiTruongGhi();
        var (k, _, lo) = m.KhachCoDiem(100m);
        var input = MoiTruongGhi.TieuDto(k.Id, 40m);

        var lan1 = await m.Tieu.RedeemAsync(input);
        var lan2 = await m.Tieu.RedeemAsync(input);

        Assert.Equal(lan1.Id, lan2.Id);
        Assert.Equal(1, m.Guard.SoLanXuLy);
        Assert.Equal(2, m.Guard.Khoa.Count);
        Assert.Single(m.Nen.Redemptions.TatCa);
        Assert.Single(m.Nen.Entries.TatCa);
        Assert.Equal(60m, k.Points);
        Assert.Equal(60m, lo.RemainingAmount);
    }

    [Fact]
    public async Task BR012_Redeem_cung_khoa_KHAC_payload_NEM_Messaging_0001_khong_ghi_them()
    {
        var m = new MoiTruongGhi();
        var (k, _, _) = m.KhachCoDiem(100m);
        var order = Guid.NewGuid();
        await m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 40m, order));

        var loi = await NemAsync(() => m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 41m, order)));

        Assert.Equal(MessagingErrorCodes.PayloadConflict, loi.Code);
        Assert.Single(m.Nen.Redemptions.TatCa);
        Assert.Equal(60m, k.Points);
    }

    [Fact]
    public async Task BR012_Redeem_khoa_khac_nhau_la_hai_lan_tieu_doc_lap()
    {
        var m = new MoiTruongGhi();
        var (k, _, _) = m.KhachCoDiem(100m);
        await m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 30m));
        m.Header.Gia = "khoa-2";

        await m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 30m));

        Assert.Equal(2, m.Nen.Redemptions.TatCa.Count);
        Assert.Equal(40m, k.Points);
    }

    [Fact]
    public async Task BR016_BR012_Redeem_phat_lai_sau_khi_da_Void_tra_trang_thai_HIEN_TAI_Voided_va_khong_tieu_lai()
    {
        var m = new MoiTruongGhi();
        var (k, _, _) = m.KhachCoDiem(100m);
        var input = MoiTruongGhi.TieuDto(k.Id, 40m);
        var lan1 = await m.Tieu.RedeemAsync(input);
        await m.Tieu.VoidAsync(lan1.Id, new VoidRedeemDto { Reason = "huy don" });

        var phatLai = await m.Tieu.RedeemAsync(input);

        Assert.Equal("Voided", phatLai.Status);
        Assert.Equal(100m, k.Points);
        Assert.Single(m.Nen.Redemptions.TatCa);
    }

    // ═══ 1b. REDEEM trùng `orderId` (`D-503` Q1; `TC-54`, `TC-55`) ═════════════════════════════════════

    /// <summary>Giả `PostgresException`: chỉ có hai thuộc tính mà `LoyaltyViPhamRangBuoc` đọc bằng reflection (Npgsql không được tham chiếu từ module).</summary>
    private sealed class LoiPgGia(string sqlState, string? tenRangBuoc) : Exception("pg gia")
    {
        public string SqlState { get; } = sqlState;
        public string? ConstraintName { get; } = tenRangBuoc;
    }

    [Fact]
    public async Task BR011_TC54a_Redeem_cung_orderId_lo_cu_Applied_khoa_Idempotency_MOI_NEM_0010_from_Applied_0_ghi()
    {
        var m = new MoiTruongGhi();
        var (k, _, lo) = m.KhachCoDiem(100m);
        var order = Guid.NewGuid();
        await m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 40m, order));
        var truoc = (m.Nen.Redemptions.TongSoLanGhi, m.Nen.Entries.TongSoLanGhi, m.Nen.Consumptions.TongSoLanGhi, m.Nen.Khach.TongSoLanGhi);
        m.Header.Gia = "khoa-moi";

        var loi = await NemAsync(() => m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 40m, order)));

        Assert.Equal(LoyaltyErrorCodes.InvalidRedemptionTransition, loi.Code);
        Assert.Equal("Applied", loi.Data["from"]);
        Assert.Equal("Applied", loi.Data["to"]);
        Assert.Equal(order, loi.Data["orderId"]);
        Assert.Equal(truoc, (m.Nen.Redemptions.TongSoLanGhi, m.Nen.Entries.TongSoLanGhi, m.Nen.Consumptions.TongSoLanGhi, m.Nen.Khach.TongSoLanGhi));
        Assert.Single(m.Nen.Redemptions.TatCa);
        Assert.Equal(60m, k.Points);
        Assert.Equal(60m, lo.RemainingAmount);
    }

    [Fact]
    public async Task BR011_TC54b_Redeem_lai_don_da_Voided_NEM_0010_from_Voided_con_orderId_MOI_thi_tieu_duoc()
    {
        var m = new MoiTruongGhi();
        var (k, _, _) = m.KhachCoDiem(100m);
        var order = Guid.NewGuid();
        var lan1 = await m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 40m, order));
        await m.Tieu.VoidAsync(lan1.Id, new VoidRedeemDto { Reason = "huy don" });
        m.Header.Gia = "khoa-2";

        var loi = await NemAsync(() => m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 40m, order)));

        Assert.Equal(LoyaltyErrorCodes.InvalidRedemptionTransition, loi.Code);
        Assert.Equal("Voided", loi.Data["from"]);
        Assert.Equal(100m, k.Points); // 0 ghi mới

        // (c) cùng khách, `orderId` MỚI ⇒ tiêu bình thường.
        m.Header.Gia = "khoa-3";
        var lan2 = await m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 40m, Guid.NewGuid()));
        Assert.Equal("Applied", lan2.Status);
        Assert.Equal(60m, k.Points);
        Assert.Equal(2, m.Nen.Redemptions.TatCa.Count);
    }

    [Fact]
    public async Task BR011_TC54_Redeem_KHACH_KHAC_cung_orderId_cung_NEM_0010_kiem_khong_loc_theo_khach()
    {
        var m = new MoiTruongGhi();
        var (a, _, _) = m.KhachCoDiem(100m);
        var (b, _, _) = m.KhachCoDiem(100m);
        var order = Guid.NewGuid();
        await m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(a.Id, 10m, order));
        m.Header.Gia = "khoa-b";

        var loi = await NemAsync(() => m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(b.Id, 10m, order)));

        Assert.Equal(LoyaltyErrorCodes.InvalidRedemptionTransition, loi.Code);
        Assert.Equal(100m, b.Points);
    }

    [Fact]
    public async Task BR011_TC55_Redeem_23505_dung_ten_UX_OrderId_luc_SaveChanges_NEM_0010_ten_khac_thi_KHONG_bi_nuot_thanh_0010()
    {
        var m = new MoiTruongGhi();
        var (k, _, _) = m.KhachCoDiem(100m);
        m.Nen.Redemptions.TruocKhiChen = _ => throw new InvalidOperationException(
            "save", new LoiPgGia("23505", LoyaltyConsts.IndexNames.UxRedemptionOrder));

        var loi = await NemAsync(() => m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 10m)));

        Assert.Equal(LoyaltyErrorCodes.InvalidRedemptionTransition, loi.Code);

        // Tên index KHÁC (hoặc `SqlState` khác) ⇒ không phải lưới này ⇒ lỗi lạ lan nguyên instance, KHÔNG thành 0010.
        m.Header.Gia = "khoa-khac";
        m.Nen.Redemptions.TruocKhiChen = _ => throw new LoiPgGia("23505", "UX_LoyRedemptions_TenantId_IdempotencyKey");
        await Assert.ThrowsAsync<LoiPgGia>(() => m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 10m)));
    }

    // ═══ 2. VOID ═════════════════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task BR016_TC26_Void_hoan_diem_va_DUNG_lo_da_tieu__giu_ExpiresAtUtc_ghi_VoidRedeem_duong()
    {
        var m = new MoiTruongGhi();
        var han = Luc.AddDays(45);
        var (k, _, lo) = m.KhachCoDiem(100m, han);
        var tieu = await m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 70m));

        var kq = await m.Tieu.VoidAsync(tieu.Id, new VoidRedeemDto { Reason = " huy don " });

        Assert.Equal(("Voided", "huy don"), (kq.Status, kq.VoidReason));
        Assert.NotNull(kq.VoidedAtUtc);
        Assert.Equal(100m, k.Points);
        Assert.Equal((100m, han), (lo.RemainingAmount, lo.ExpiresAtUtc)); // hạn gốc KHÔNG đổi
        var cacBut = m.Nen.Entries.TatCa.OrderBy(e => e.EntryType).ToArray();
        Assert.Equal([LoyaltyLedgerEntryType.Redeem, LoyaltyLedgerEntryType.VoidRedeem], cacBut.Select(e => e.EntryType));
        var hoan = cacBut.Single(e => e.EntryType == LoyaltyLedgerEntryType.VoidRedeem);
        Assert.Equal((70m, 100m, tieu.Id.ToString("D"), "huy don"), (hoan.AmountDelta, hoan.BalanceAfter, hoan.ReferenceId, hoan.Note));
        Assert.Equal(2, m.Nen.Entries.TatCa.Count); // 0 DELETE: Redeem gốc còn nguyên (TC-26)
    }

    [Fact]
    public async Task BR011_TC09_Void_lan_2_NEM_0010_khong_hoan_kep_khong_them_but_toan()
    {
        var m = new MoiTruongGhi();
        var (k, _, lo) = m.KhachCoDiem(100m);
        var tieu = await m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 70m));
        await m.Tieu.VoidAsync(tieu.Id, new VoidRedeemDto { Reason = "lan 1" });
        var so = m.Nen.Entries.TatCa.Count;

        var loi = await NemAsync(() => m.Tieu.VoidAsync(tieu.Id, new VoidRedeemDto { Reason = "lan 2" }));

        Assert.Equal(LoyaltyErrorCodes.InvalidRedemptionTransition, loi.Code);
        Assert.Equal(so, m.Nen.Entries.TatCa.Count);
        Assert.Equal((100m, 100m), (k.Points, lo.RemainingAmount));
    }

    [Fact]
    public async Task BR003_Void_thieu_ly_do_hoac_id_la_NEM_0008_va_khong_ghi()
    {
        var m = new MoiTruongGhi();
        var (k, _, _) = m.KhachCoDiem(100m);
        var tieu = await m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 10m));

        var a = await NemAsync(() => m.Tieu.VoidAsync(tieu.Id, new VoidRedeemDto { Reason = "  " }));
        var b = await NemAsync(() => m.Tieu.VoidAsync(tieu.Id, new VoidRedeemDto { Reason = null }));
        var c = await NemAsync(() => m.Tieu.VoidAsync(Guid.NewGuid(), new VoidRedeemDto { Reason = "x" }));
        var d = await NemAsync(() => m.Tieu.VoidAsync(Guid.Empty, new VoidRedeemDto { Reason = "x" }));

        Assert.All(new[] { a, b, c, d }, e => Assert.Equal(LoyaltyErrorCodes.MissingReference, e.Code));
        Assert.Equal(90m, k.Points);
        Assert.Single(m.Nen.Entries.TatCa);
    }

    [Fact]
    public async Task BR014_DEFECT1_Void_xin_khoa_Redeem_roi_khoa_Void_TRUOC_khi_doc_khach()
    {
        var m = new MoiTruongGhi();
        var (k, _, _) = m.KhachCoDiem(100m);
        var tieu = await m.Tieu.RedeemAsync(MoiTruongGhi.TieuDto(k.Id, 10m));
        m.Nen.NhatKy.Clear();

        await m.Tieu.VoidAsync(tieu.Id, new VoidRedeemDto { Reason = "x" });

        Assert.Equal($"khoa:{LoyaltyConsts.LockKeys.Redeem(null, k.Id)}", m.Nen.NhatKy[0]);
        Assert.Equal($"khoa:{LoyaltyConsts.LockKeys.Void(null, k.Id, tieu.Id)}", m.Nen.NhatKy[1]);
        Assert.True(m.Nen.NhatKy.IndexOf("khach") > 1, string.Join(" | ", m.Nen.NhatKy));
    }

    // ═══ 3. ADJUST ═══════════════════════════════════════════════════════════════════════════════════

    private static AdjustPointsDto Dc(Guid khach, decimal amount, string? ly = "ly do", string? phieu = "TK-1")
        => new() { CustomerId = khach, Amount = amount, Reason = ly, TicketId = phieu };

    [Theory]
    [InlineData(null, "TK-1")]
    [InlineData("", "TK-1")]
    [InlineData("  ", "TK-1")]
    [InlineData("ly do", null)]
    [InlineData("ly do", "  ")]
    [InlineData(null, null)]
    public async Task BR024_Adjust_thieu_reason_hoac_ticketId_NEM_0017_fail_closed_khong_goi_guard(string? lyDo, string? phieu)
    {
        var m = new MoiTruongGhi();
        var k = m.Nen.ThemKhach(10m);

        var loi = await NemAsync(() => m.DieuChinh.AdjustAsync(Dc(k.Id, 5m, lyDo, phieu)));

        Assert.Equal(LoyaltyErrorCodes.AdjustmentMissingReason, loi.Code);
        Assert.Empty(m.YeuCau.TatCa);
        Assert.Empty(m.Guard.Khoa);
    }

    [Fact]
    public async Task BR024_Adjust_so_tien_0_hoac_qua_2_chu_so_thap_phan_NEM_0003_customerId_rong_NEM_0008()
    {
        var m = new MoiTruongGhi();
        var k = m.Nen.ThemKhach(10m);

        Assert.Equal(LoyaltyErrorCodes.InvalidRedeemAmount, (await NemAsync(() => m.DieuChinh.AdjustAsync(Dc(k.Id, 0m)))).Code);
        Assert.Equal(LoyaltyErrorCodes.InvalidRedeemAmount, (await NemAsync(() => m.DieuChinh.AdjustAsync(Dc(k.Id, 1.005m)))).Code);
        Assert.Equal(LoyaltyErrorCodes.InvalidRedeemAmount, (await NemAsync(() => m.DieuChinh.AdjustAsync(Dc(k.Id, -0.001m)))).Code);
        Assert.Equal(LoyaltyErrorCodes.MissingReference, (await NemAsync(() => m.DieuChinh.AdjustAsync(Dc(Guid.Empty, 5m)))).Code);
        Assert.Empty(m.YeuCau.TatCa);
    }

    [Fact]
    public async Task BR024_TC40_Adjust_nguong_TRONG_thi_MOI_yeu_cau_PendingApproval_0_but_toan_Points_khong_doi()
    {
        var m = new MoiTruongGhi();
        var k = m.Nen.ThemKhach(10m);

        var nho = await m.DieuChinh.AdjustAsync(Dc(k.Id, 0.01m, phieu: "A"));
        var am = await m.DieuChinh.AdjustAsync(Dc(k.Id, -1m, phieu: "B"));

        Assert.Equal(["PendingApproval", "PendingApproval"], [nho.Status, am.Status]);
        Assert.Null(nho.AppliedAtUtc);
        Assert.Empty(m.Nen.Entries.TatCa);
        Assert.Empty(m.Nen.Lots.TatCa);
        Assert.Equal(10m, k.Points);
        Assert.Equal(2, m.YeuCau.TatCa.Count);
    }

    [Theory]
    [InlineData("1000", "1000", "Applied")]    // |amount| <= ngưỡng ⇒ tự duyệt (biên bằng)
    [InlineData("1000", "1000.01", "PendingApproval")] // TC-38: vượt ngưỡng
    [InlineData("1000", "-999", "Applied")]    // so theo giá trị TUYỆT ĐỐI
    [InlineData("1000", "-1000.01", "PendingApproval")]
    [InlineData("0", "0.01", "PendingApproval")] // ngưỡng 0 ⇒ chỉ |amount| <= 0 (không tồn tại) ⇒ luôn duyệt tay
    public async Task BR024_TC38_Adjust_voi_nguong_so_sanh_theo_gia_tri_tuyet_doi(string nguong, string soTien, string kyVong)
    {
        var m = new MoiTruongGhi();
        m.CaiDat.GiaTri[LoyaltySettingNames.AdjustApprovalThreshold] = nguong;
        var (k, _, _) = m.KhachCoDiem(5000m);

        var kq = await m.DieuChinh.AdjustAsync(Dc(k.Id, decimal.Parse(soTien, System.Globalization.CultureInfo.InvariantCulture)));

        Assert.Equal(kyVong, kq.Status);
        Assert.Equal(kyVong == "Applied" ? 1 : 0, m.Nen.Entries.TatCa.Count(e => e.EntryType == LoyaltyLedgerEntryType.Adjust));
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("-5")]
    [InlineData(" ")]
    public async Task BR024_Adjust_Setting_nguong_sai_hoac_am_coi_nhu_TRONG_mac_dinh_PendingApproval_fail_closed(string nguong)
    {
        var m = new MoiTruongGhi();
        m.CaiDat.GiaTri[LoyaltySettingNames.AdjustApprovalThreshold] = nguong;
        var k = m.Nen.ThemKhach(10m);

        var kq = await m.DieuChinh.AdjustAsync(Dc(k.Id, 1m));

        Assert.Equal("PendingApproval", kq.Status);
        Assert.Empty(m.Nen.Entries.TatCa);
    }

    [Theory]
    [InlineData("0,5")]     // DEFECT-2c-4: dấu phẩy KHÔNG được hiểu là phân nhóm nghìn (cũ: = 5 ⇒ tự duyệt oan)
    [InlineData("1,5")]
    [InlineData("1,000")]
    [InlineData("-1")]
    [InlineData("abc")]
    public async Task DEFECT_2c_4_BR024_Adjust_nguong_co_dau_phay_am_hoac_chu_coi_nhu_TRONG_ra_PendingApproval_kem_Warning_LOY_NGUONG(string nguong)
    {
        var m = new MoiTruongGhi();
        m.CaiDat.GiaTri[LoyaltySettingNames.AdjustApprovalThreshold] = nguong;
        var k = m.Nen.ThemKhach(10m);

        var kq = await m.DieuChinh.AdjustAsync(Dc(k.Id, 3m));

        Assert.Equal("PendingApproval", kq.Status);
        Assert.Empty(m.Nen.Entries.TatCa);
        Assert.Equal(10m, k.Points);
        Assert.Contains(m.LogDieuChinh.Dong, d => d.Muc == LogLevel.Warning && d.NoiDung.Contains("[LOY-NGUONG]", StringComparison.Ordinal));
    }

    [Fact]
    public async Task DEFECT_2c_4_BR024_Adjust_nguong_1_cham_5_la_1_5_khong_phai_15__3_thi_cho_duyet_1_5_thi_tu_duyet_va_khong_Warning()
    {
        var m = new MoiTruongGhi();
        m.CaiDat.GiaTri[LoyaltySettingNames.AdjustApprovalThreshold] = "1.5";
        var (k, _, _) = m.KhachCoDiem(100m);

        var lon = await m.DieuChinh.AdjustAsync(Dc(k.Id, 3m, phieu: "A"));
        var bang = await m.DieuChinh.AdjustAsync(Dc(k.Id, 1.5m, phieu: "B"));

        Assert.Equal(["PendingApproval", "Applied"], [lon.Status, bang.Status]);
        Assert.DoesNotContain(m.LogDieuChinh.Dong, d => d.NoiDung.Contains("[LOY-NGUONG]", StringComparison.Ordinal));
    }

    [Fact]
    public async Task BR024_Adjust_tu_duyet_duong_ghi_DUNG_1_Adjust_cong_diem_tao_lo_va_AppliedAtUtc()
    {
        var m = new MoiTruongGhi();
        m.CaiDat.GiaTri[LoyaltySettingNames.AdjustApprovalThreshold] = "100";
        var k = m.Nen.ThemKhach(10m);
        m.Nen.ThemRule();

        var kq = await m.DieuChinh.AdjustAsync(Dc(k.Id, 50m));

        Assert.Equal("Applied", kq.Status);
        Assert.NotNull(kq.AppliedAtUtc);
        Assert.Equal(60m, k.Points);
        var but = Assert.Single(m.Nen.Entries.TatCa);
        Assert.Equal((LoyaltyLedgerEntryType.Adjust, 50m, 60m, "Adjustment"), (but.EntryType, but.AmountDelta, but.BalanceAfter, but.ReferenceType));
        Assert.Equal(kq.Id.ToString("D"), but.ReferenceId);
        Assert.Equal(50m, Assert.Single(m.Nen.Lots.TatCa).RemainingAmount);
    }

    [Theory]
    [InlineData("100", "100")]    // đúng bằng ngưỡng ⇒ tự duyệt ⇒ ghi sổ ngay ⇒ PHẢI có khoá Redeem TRƯỚC khi đọc khách
    [InlineData("100", "-100")]
    [InlineData("100", "40")]
    public async Task BR014_DEFECT1_Adjust_tu_duyet_xin_khoa_Redeem_TRUOC_khi_doc_khach_ke_ca_dung_bang_nguong(string nguong, string soTien)
    {
        var m = new MoiTruongGhi();
        m.CaiDat.GiaTri[LoyaltySettingNames.AdjustApprovalThreshold] = nguong;
        var (k, _, _) = m.KhachCoDiem(500m);
        m.Nen.NhatKy.Clear();

        var kq = await m.DieuChinh.AdjustAsync(Dc(k.Id, decimal.Parse(soTien, System.Globalization.CultureInfo.InvariantCulture)));

        Assert.Equal("Applied", kq.Status);
        Assert.Equal($"khoa:{LoyaltyConsts.LockKeys.Redeem(null, k.Id)}", m.Nen.NhatKy[0]);
        Assert.True(m.Nen.NhatKy.IndexOf("khach") > 0, string.Join(" | ", m.Nen.NhatKy));
    }

    [Fact]
    public async Task BR024_Adjust_PendingApproval_KHONG_xin_khoa_Redeem_va_khong_ghi_so_khach()
    {
        var m = new MoiTruongGhi();
        var (k, _, _) = m.KhachCoDiem(500m);

        var kq = await m.DieuChinh.AdjustAsync(Dc(k.Id, 40m));

        Assert.Equal("PendingApproval", kq.Status);
        Assert.DoesNotContain(m.Nen.Khoa.TenDaXin, t => t == LoyaltyConsts.LockKeys.Redeem(null, k.Id));
        Assert.Equal(0, m.Nen.SoKhach.SoLanGoi);
    }

    [Fact]
    public async Task BR024_Adjust_nguoi_tao_la_ICurrentUser__khong_dang_nhap_NEM_0008()
    {
        var m = new MoiTruongGhi();
        var k = m.Nen.ThemKhach(10m);
        var nguoi = m.Nguoi.IdNguoi!.Value;

        var kq = await m.DieuChinh.AdjustAsync(Dc(k.Id, 5m));
        Assert.Equal(nguoi, kq.RequestedBy);

        m.Nguoi.IdNguoi = null;
        var loi = await NemAsync(() => m.DieuChinh.AdjustAsync(Dc(k.Id, 5m, phieu: "KHAC")));
        Assert.Equal(LoyaltyErrorCodes.MissingReference, loi.Code);
    }

    [Fact]
    public async Task BR012_Adjust_idempotent_theo_khach_va_ticketId__cung_phieu_cung_payload_phat_lai_khac_payload_Messaging_0001_phieu_moi_la_yeu_cau_moi()
    {
        var m = new MoiTruongGhi();
        var k = m.Nen.ThemKhach(10m);

        var a = await m.DieuChinh.AdjustAsync(Dc(k.Id, 5m, phieu: "TK-9"));
        var lai = await m.DieuChinh.AdjustAsync(Dc(k.Id, 5m, phieu: "TK-9"));
        var xungDot = await NemAsync(() => m.DieuChinh.AdjustAsync(Dc(k.Id, 6m, phieu: "TK-9")));
        var moi = await m.DieuChinh.AdjustAsync(Dc(k.Id, 5m, phieu: "TK-10"));

        Assert.Equal(a.Id, lai.Id);
        Assert.Equal(MessagingErrorCodes.PayloadConflict, xungDot.Code);
        Assert.NotEqual(a.Id, moi.Id);
        Assert.Equal(2, m.YeuCau.TatCa.Count);
        Assert.All(m.Guard.Khoa, g => Assert.Equal("LoyaltyAdjustment", g.Scope));
        Assert.Contains($":{k.Id}:TK-9", m.Guard.Khoa[0].Value);
    }

    [Fact]
    public async Task TC_Adjust_khach_khong_ton_tai_NEM_0004_account_Suspended_NEM_0009()
    {
        var m = new MoiTruongGhi();
        Assert.Equal(LoyaltyErrorCodes.AccountNotFound, (await NemAsync(() => m.DieuChinh.AdjustAsync(Dc(Guid.NewGuid(), 5m)))).Code);

        var k = m.Nen.ThemKhach(10m);
        m.Nen.ThemTaiKhoan(k.Id).Suspend("kiem tra");
        Assert.Equal(LoyaltyErrorCodes.AccountNotActive, (await NemAsync(() => m.DieuChinh.AdjustAsync(Dc(k.Id, 5m, phieu: "TK-2")))).Code);
        Assert.Empty(m.YeuCau.TatCa);
    }

    // ═══ 4. APPROVE / REJECT ═════════════════════════════════════════════════════════════════════════

    private static async Task<LoyaltyAdjustmentRequestDto> TaoChoDuyetAsync(MoiTruongGhi m, Guid khach, decimal amount, string phieu = "TK-1")
        => await m.DieuChinh.AdjustAsync(Dc(khach, amount, phieu: phieu));

    [Fact]
    public async Task BR024_TC39_Approve_Pending_thanh_Applied_ghi_DUNG_1_Adjust__duyet_lai_NEM_0016_khong_them_but_toan()
    {
        var m = new MoiTruongGhi();
        var k = m.Nen.ThemKhach(10m);
        m.Nen.ThemRule();
        var yc = await TaoChoDuyetAsync(m, k.Id, 25m);
        var nguoiDuyet = Guid.NewGuid();
        m.Nguoi.IdNguoi = nguoiDuyet;

        var kq = await m.DieuChinh.ApproveAsync(yc.Id);

        Assert.Equal(("Applied", nguoiDuyet), (kq.Status, kq.DecidedBy));
        Assert.NotNull(kq.DecidedAtUtc);
        Assert.NotNull(kq.AppliedAtUtc);
        Assert.Equal(35m, k.Points);
        var but = Assert.Single(m.Nen.Entries.TatCa);
        Assert.Equal((LoyaltyLedgerEntryType.Adjust, 25m, 35m), (but.EntryType, but.AmountDelta, but.BalanceAfter));
        Assert.Single(m.Nen.Lots.TatCa);

        var loi = await NemAsync(() => m.DieuChinh.ApproveAsync(yc.Id));
        Assert.Equal(LoyaltyErrorCodes.InvalidAdjustmentTransition, loi.Code);
        Assert.Single(m.Nen.Entries.TatCa);
        Assert.Equal(35m, k.Points);
    }

    [Fact]
    public async Task BR024_Approve_khong_ton_tai_hoac_id_rong_NEM_0008()
    {
        var m = new MoiTruongGhi();

        Assert.Equal(LoyaltyErrorCodes.MissingReference, (await NemAsync(() => m.DieuChinh.ApproveAsync(Guid.NewGuid()))).Code);
        Assert.Equal(LoyaltyErrorCodes.MissingReference, (await NemAsync(() => m.DieuChinh.ApproveAsync(Guid.Empty))).Code);
        Assert.Equal(LoyaltyErrorCodes.MissingReference, (await NemAsync(() => m.DieuChinh.RejectAsync(Guid.NewGuid(), new RejectAdjustmentDto { Reason = "x" }))).Code);
    }

    [Fact]
    public async Task BR014_DEFECT1_Approve_xin_khoa_Redeem_TRUOC_khi_doc_khach()
    {
        var m = new MoiTruongGhi();
        var k = m.Nen.ThemKhach(10m);
        m.Nen.ThemRule();
        var yc = await TaoChoDuyetAsync(m, k.Id, 5m);
        m.Nen.NhatKy.Clear();

        await m.DieuChinh.ApproveAsync(yc.Id);

        Assert.Equal($"khoa:{LoyaltyConsts.LockKeys.Redeem(null, k.Id)}", m.Nen.NhatKy[0]);
        Assert.True(m.Nen.NhatKy.IndexOf("khach") > 0, string.Join(" | ", m.Nen.NhatKy));
    }

    [Fact]
    public async Task BR024_Reject_Pending_thanh_Rejected_0_but_toan__sau_do_approve_hoac_reject_lai_NEM_0016()
    {
        var m = new MoiTruongGhi();
        var k = m.Nen.ThemKhach(10m);
        var yc = await TaoChoDuyetAsync(m, k.Id, 25m);

        var kq = await m.DieuChinh.RejectAsync(yc.Id, new RejectAdjustmentDto { Reason = "sai phieu" });

        Assert.Equal("Rejected", kq.Status);
        Assert.NotNull(kq.DecidedBy);
        Assert.Empty(m.Nen.Entries.TatCa);
        Assert.Equal(10m, k.Points);
        Assert.Equal(LoyaltyErrorCodes.InvalidAdjustmentTransition, (await NemAsync(() => m.DieuChinh.ApproveAsync(yc.Id))).Code);
        Assert.Equal(LoyaltyErrorCodes.InvalidAdjustmentTransition, (await NemAsync(() => m.DieuChinh.RejectAsync(yc.Id, new RejectAdjustmentDto { Reason = "lai" }))).Code);
        Assert.Empty(m.Nen.Entries.TatCa);
    }

    [Fact]
    public async Task BR024_Reject_khi_da_Applied_NEM_0016_va_thieu_ly_do_NEM_0017()
    {
        var m = new MoiTruongGhi();
        var k = m.Nen.ThemKhach(10m);
        m.Nen.ThemRule();
        var yc = await TaoChoDuyetAsync(m, k.Id, 5m);

        Assert.Equal(LoyaltyErrorCodes.AdjustmentMissingReason, (await NemAsync(() => m.DieuChinh.RejectAsync(yc.Id, new RejectAdjustmentDto { Reason = "  " }))).Code);
        await m.DieuChinh.ApproveAsync(yc.Id);

        Assert.Equal(LoyaltyErrorCodes.InvalidAdjustmentTransition, (await NemAsync(() => m.DieuChinh.RejectAsync(yc.Id, new RejectAdjustmentDto { Reason = "muon" }))).Code);
    }

    [Fact]
    public async Task D114_P1_RequireDifferentUser_BAT_thi_nguoi_duyet_trung_nguoi_tao_NEM_0016_va_yeu_cau_van_Pending__khac_nguoi_thi_duoc()
    {
        var m = new MoiTruongGhi();
        m.CaiDat.GiaTri[LoyaltySettingNames.AdjustApprovalRequireDifferentUser] = "true";
        var k = m.Nen.ThemKhach(10m);
        m.Nen.ThemRule();
        var yc = await TaoChoDuyetAsync(m, k.Id, 5m);

        // Cùng người (nguoi tạo = người duyệt) ⇒ NÉM, 0 ghi.
        Assert.Equal(LoyaltyErrorCodes.InvalidAdjustmentTransition, (await NemAsync(() => m.DieuChinh.ApproveAsync(yc.Id))).Code);
        Assert.Equal(LoyaltyErrorCodes.InvalidAdjustmentTransition, (await NemAsync(() => m.DieuChinh.RejectAsync(yc.Id, new RejectAdjustmentDto { Reason = "x" }))).Code);
        Assert.Equal(LoyaltyAdjustmentStatus.PendingApproval, m.YeuCau.TatCa.Single().Status);
        Assert.Empty(m.Nen.Entries.TatCa);

        m.Nguoi.IdNguoi = Guid.NewGuid();
        var kq = await m.DieuChinh.ApproveAsync(yc.Id);
        Assert.Equal("Applied", kq.Status);
    }

    [Fact]
    public async Task D114_P1_RequireDifferentUser_TAT_mac_dinh_thi_cung_nguoi_duoc_duyet()
    {
        var m = new MoiTruongGhi();
        var k = m.Nen.ThemKhach(10m);
        m.Nen.ThemRule();
        var yc = await TaoChoDuyetAsync(m, k.Id, 5m);

        var kq = await m.DieuChinh.ApproveAsync(yc.Id);

        Assert.Equal("Applied", kq.Status);
    }

    // ═══ 5. ADJUST ÂM — D-494 ═══════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task D494_TC39c_Adjust_am_khi_Points_bang_0_thi_Applied_0_but_toan_0_lo_doi_Warning_KEP0()
    {
        var m = new MoiTruongGhi();
        var k = m.Nen.ThemKhach(0m);
        var tk = m.Nen.ThemTaiKhoan(k.Id);
        var lo = m.Nen.ThemLo(tk, 5m);
        LoyaltyLotAllocator.ReduceForReversal([lo], 5m, null); // đã tiêu hết
        m.Nen.ThemRule();
        var yc = await TaoChoDuyetAsync(m, k.Id, -30m);

        var kq = await m.DieuChinh.ApproveAsync(yc.Id);

        Assert.Equal("Applied", kq.Status); // vẫn Applied (D-494)
        Assert.Empty(m.Nen.Entries.TatCa); // 0 bút toán Adjust
        Assert.Equal(0m, lo.RemainingAmount);
        Assert.Equal(0m, k.Points);
        Assert.Contains(m.LogDieuChinh.Dong, d => d.Muc == LogLevel.Warning && d.NoiDung.Contains("[LOY-ADJUST-KEP0]", StringComparison.Ordinal));
    }

    [Fact]
    public async Task D494_BR017_Adjust_am_30_khi_Points_10_thi_AmountDelta_la_am_10_THUC_tong_lo_giam_10_Warning_KEP()
    {
        var m = new MoiTruongGhi();
        var (k, _, lo) = m.KhachCoDiem(10m);
        var yc = await TaoChoDuyetAsync(m, k.Id, -30m);

        var kq = await m.DieuChinh.ApproveAsync(yc.Id);

        Assert.Equal("Applied", kq.Status);
        Assert.Equal(0m, k.Points);
        var but = Assert.Single(m.Nen.Entries.TatCa);
        Assert.Equal((LoyaltyLedgerEntryType.Adjust, -10m, 0m), (but.EntryType, but.AmountDelta, but.BalanceAfter)); // số THỰC, không phải −30
        Assert.Equal(0m, lo.RemainingAmount);
        Assert.Contains(m.LogDieuChinh.Dong, d => d.Muc == LogLevel.Warning && d.NoiDung.Contains("[LOY-ADJUST-KEP]", StringComparison.Ordinal));
    }

    [Fact]
    public async Task BR010_Adjust_am_du_diem_thi_tru_dung_amount_giam_lo_FIFO_Points_con_lai()
    {
        var m = new MoiTruongGhi();
        var k = m.Nen.ThemKhach(50m);
        var tk = m.Nen.ThemTaiKhoan(k.Id);
        var som = m.Nen.ThemLo(tk, 20m, Luc.AddDays(5));
        var muon = m.Nen.ThemLo(tk, 30m, Luc.AddDays(50));
        m.Nen.ThemRule();
        var yc = await TaoChoDuyetAsync(m, k.Id, -30m);

        await m.DieuChinh.ApproveAsync(yc.Id);

        Assert.Equal(20m, k.Points);
        Assert.Equal(-30m, Assert.Single(m.Nen.Entries.TatCa).AmountDelta);
        Assert.Equal(20m, som.RemainingAmount + muon.RemainingAmount); // Σ lô = Points (không lệch)
    }

    [Fact]
    public async Task D494_Adjust_am_tu_duyet_duoi_nguong_cung_di_nhanh_clamp()
    {
        var m = new MoiTruongGhi();
        m.CaiDat.GiaTri[LoyaltySettingNames.AdjustApprovalThreshold] = "100";
        var (k, _, lo) = m.KhachCoDiem(10m);

        var kq = await m.DieuChinh.AdjustAsync(Dc(k.Id, -30m));

        Assert.Equal("Applied", kq.Status);
        Assert.Equal(-10m, Assert.Single(m.Nen.Entries.TatCa).AmountDelta);
        Assert.Equal((0m, 0m), (k.Points, lo.RemainingAmount));
    }

    // ═══ 6. Ranh giới của lớp ghi ═══════════════════════════════════════════════════════════════════

    [Fact]
    public void BR018_Writer_khong_phai_IRemoteService_va_ILoyaltyIdempotencyKeyAccessor_mac_dinh_tra_null()
    {
        Assert.False(typeof(IRemoteService).IsAssignableFrom(typeof(LoyaltyRedemptionWriter)));
        Assert.False(typeof(IRemoteService).IsAssignableFrom(typeof(LoyaltyAdjustmentWriter)));
        Assert.True(typeof(Volo.Abp.DependencyInjection.ITransientDependency).IsAssignableFrom(typeof(LoyaltyRedemptionWriter)));

        var macDinh = typeof(LoyaltyAppService).Assembly.GetType("eCommerce.Loyalty.KhongCoIdempotencyKey")!;
        var inst = (ILoyaltyIdempotencyKeyAccessor)Activator.CreateInstance(macDinh)!;
        Assert.Null(inst.LayIdempotencyKey()); // không có header ⇒ redeem NÉM 0006 (fail-closed)
    }

    // ═══ 3b. ADJUST trùng ticket — lưới DB không hạn (`D-503` Q2; `D-504`; `TC-55`, `TC-57`) ═══════════════

    private (MoiTruongGhi M, Customer Khach, LoyaltyAdjustmentRequest Cu) AdjustDaCoYeuCauCu()
    {
        var m = new MoiTruongGhi();
        var k = m.Nen.ThemKhach(10m);
        var tk = m.Nen.ThemTaiKhoan(k.Id);
        var cu = LoyaltyAdjustmentRequest.Create(Guid.NewGuid(), tk, 5m, "ly do", "TK-1", Guid.NewGuid(), null, Luc);
        m.YeuCau.Them(cu);
        // Guard "mất bản ghi" (hết hạn/xoá) ⇒ lõi chạy lại và `INSERT` đụng unique ticket không hạn.
        m.YeuCau.TruocKhiChen = _ => throw new InvalidOperationException(
            "save", new LoiPgGia("23505", LoyaltyConsts.IndexNames.UxAdjustmentTicket));
        return (m, k, cu);
    }

    [Fact]
    public async Task BR012_TC57a_Adjust_23505_unique_ticket_CUNG_noi_dung_tra_yeu_cau_CU_0_but_toan_moi()
    {
        var (m, k, cu) = AdjustDaCoYeuCauCu();

        var kq = await m.DieuChinh.AdjustAsync(Dc(k.Id, 5m, "  ly do  ", "TK-1")); // Reason so sau Trim

        Assert.Equal(cu.Id, kq.Id);
        Assert.Single(m.YeuCau.TatCa);
        Assert.Equal(0, m.YeuCau.SoLanChen);
        Assert.Empty(m.Nen.Entries.TatCa);
        Assert.Equal(10m, k.Points);
    }

    [Theory]
    [InlineData("6", "ly do")]       // khác amount
    [InlineData("5", "ly do khac")]  // khác reason
    [InlineData("5", "Ly do")]       // Ordinal: khác hoa/thường
    public async Task BR012_TC57b_Adjust_23505_unique_ticket_KHAC_noi_dung_NEM_Messaging_0001_tu_hang_Loyalty_0_ghi(string soTien, string lyDo)
    {
        var (m, k, _) = AdjustDaCoYeuCauCu();

        var loi = await NemAsync(() => m.DieuChinh.AdjustAsync(
            Dc(k.Id, decimal.Parse(soTien, System.Globalization.CultureInfo.InvariantCulture), lyDo, "TK-1")));

        Assert.Equal(MessagingErrorCodes.PayloadConflict, loi.Code);
        Assert.Equal(LoyaltyConsts.MaXungDotPayloadMessaging, loi.Code);
        Assert.Single(m.YeuCau.TatCa);
        Assert.Empty(m.Nen.Entries.TatCa);
    }

    [Fact]
    public async Task BR012_TC55_Adjust_23505_TEN_KHAC_khong_bi_nuot_thanh_yeu_cau_cu()
    {
        var (m, k, _) = AdjustDaCoYeuCauCu();
        m.YeuCau.TruocKhiChen = _ => throw new LoiPgGia("23505", "UX_LoyAccounts_TenantId_CustomerId");

        await Assert.ThrowsAsync<LoiPgGia>(() => m.DieuChinh.AdjustAsync(Dc(k.Id, 5m, "ly do", "TK-1")));
    }
}
