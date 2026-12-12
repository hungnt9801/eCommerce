using eCommerce.Customers;
using eCommerce.Kernel.Data;
using eCommerce.Kernel.Money;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace eCommerce.Loyalty;

/// <summary>
/// **HIỆN THỰC `ILoyaltyEarnGateway` (A1)** — `LOY-001-arch` §3.1/§5.1, `D-168`. 🔒 KHÔNG phải app service: không kế thừa
/// `ApplicationService`/`IRemoteService` (khuôn `StockReservationGateway`, `CustomerLedger`), `[RemoteService(IsEnabled = false)]`
/// là lưới thứ hai ⇒ **không** sinh route HTTP. Chạy **trong UoW của chứng từ**; **mọi lỗi NÉM** ⇒ rollback chứng từ.
///
/// Thứ tự (một UoW): validate → khách tồn tại (`PointsTruoc`) → tài khoản lười (`0009`) → rule tại `OccurredAtUtc` (`0002`) →
/// `DiemTich = Floor2(TienHang × EarningRate)` → (nếu tiêu) khoá `Redeem` + FIFO lô (`0001`) → **`ICustomerLedger.GhiNhanBanHangAsync`
/// ĐÚNG 1 LẦN, kể cả `DiemTich &lt;= 0`** (tiền tích luỹ/nợ/tiêu vẫn phải vào sổ khách) → đọc lại `Points` (`0014` nếu lệch) →
/// `Redeem` (−) + `Earn` (+) + 1 lô **chỉ khi `DiemTich &gt; 0`** (CHECK `Earn &gt; 0`, `OriginalAmount &gt; 0`; `D-494`).
///
/// 📌 Thời điểm nghiệp vụ (hạn lô, rule hiệu lực, "chưa hết hạn" khi tiêu) lấy theo **`OccurredAtUtc` của chứng từ**, không
/// theo đồng hồ máy ⇒ tất định, kiểm thử được. Ngày hiệu lực của rule tính theo **giờ VN (UTC+7)** như các module khác.
/// </summary>
[RemoteService(IsEnabled = false)]
public class LoyaltyEarnGateway : ILoyaltyEarnGateway, ITransientDependency
{
    private const int LechGioVnSoVoiUtc = 7;

    private readonly IRepository<LoyaltyProgramRule, Guid> _rules;
    private readonly IRepository<LoyaltyPointCreditLot, Guid> _lots;
    private readonly IRepository<LoyaltyRedemption, Guid> _redemptions;
    private readonly IRepository<LoyaltyPointConsumption, Guid> _consumptions;
    private readonly IRepository<LoyaltyPointLedgerEntry, Guid> _entries;
    private readonly LoyaltyAccountResolver _accounts;
    private readonly LoyaltyUowLockHolder _locks;
    private readonly ICustomerLedger _soKhach;
    private readonly ICustomerDirectory _khachDirectory;
    private readonly IUnitOfWorkManager _uowManager;
    private readonly IGuidGenerator _guid;
    private readonly ICurrentTenant _tenant;
    private readonly ILogger<LoyaltyEarnGateway> _logger;

    public LoyaltyEarnGateway(
        IRepository<LoyaltyProgramRule, Guid> rules,
        IRepository<LoyaltyPointCreditLot, Guid> lots,
        IRepository<LoyaltyRedemption, Guid> redemptions,
        IRepository<LoyaltyPointConsumption, Guid> consumptions,
        IRepository<LoyaltyPointLedgerEntry, Guid> entries,
        LoyaltyAccountResolver accounts,
        LoyaltyUowLockHolder locks,
        ICustomerLedger soKhach,
        ICustomerDirectory khachDirectory,
        IUnitOfWorkManager uowManager,
        IGuidGenerator guid,
        ICurrentTenant tenant,
        ILogger<LoyaltyEarnGateway> logger)
    {
        _rules = rules;
        _lots = lots;
        _redemptions = redemptions;
        _consumptions = consumptions;
        _entries = entries;
        _accounts = accounts;
        _locks = locks;
        _soKhach = soKhach;
        _khachDirectory = khachDirectory;
        _uowManager = uowManager;
        _guid = guid;
        _tenant = tenant;
        _logger = logger;
    }

    public async Task<KetQuaDiemBanLe> GhiNhanDiemHoaDonBanLeAsync(GhiNhanDiemBanLeInput input)
    {
        Check.NotNull(input, nameof(input));

        // Khách vãng lai là hạng nhất (`ADR-03`): không khách ⇒ không có điểm, KHÔNG ghi gì (kể cả sổ khách).
        if (input.CustomerId is not { } customerId)
        {
            return new KetQuaDiemBanLe(0m, 0m, null, null);
        }

        KiemTraDauVao(customerId, input);

        try
        {
            return await GhiNhanAsync(customerId, input);
        }
        catch (Exception ex) when (ViPhamRangBuocDb.LaXungDotDuLieu(ex))
        {
            // `AbpDbConcurrencyException` (ConcurrencyStamp/xmin lệch — `D-498`) ⇒ `0005` để bên gọi thử lại được.
            throw new BusinessException(LoyaltyErrorCodes.ConcurrencyConflict, innerException: ex)
                .WithData("customerId", customerId)
                .WithData("retailBillId", input.RetailBillId);
        }
    }

    private async Task<KetQuaDiemBanLe> GhiNhanAsync(Guid customerId, GhiNhanDiemBanLeInput input)
    {
        var luc = input.OccurredAtUtc;
        var diemSuDung = input.DiemSuDung;

        // ── 0. Khoá `Redeem` (khi tiêu) LẤY TRƯỚC mọi lần đọc `Customer` (DEFECT-1): đọc khách làm EF theo dõi thực thể; nếu đọc
        //      trước khi có khoá, lượt chờ khoá sẽ giữ bản `Customer` (ConcurrencyStamp/Points) CŨ của lượt trước ⇒ sổ khách
        //      `UPDATE` hụt ⇒ `AbpDbConcurrencyException` ⇒ 0005 oan. Thứ tự khoá cố định `Redeem` → `Account` (mọi đường
        //      của cổng đều theo thứ tự này; đường khác chỉ lấy `Redeem`) ⇒ không vòng chờ. Giữ tới hết UoW.
        if (diemSuDung > 0m)
        {
            await _locks.GiuDenHetUowAsync(
                LoyaltyConsts.LockKeys.Redeem(_tenant.Id, customerId),
                LoyaltyConsts.LockKeys.Timings.RedeemWait);
        }

        // ── 1. Khách phải tồn tại TRƯỚC khi tạo tài khoản điểm (không sinh tài khoản mồ côi cho id sai) ──────────────
        var khachTruoc = await _khachDirectory.TimTheoIdAsync(customerId)
            ?? throw new BusinessException(LoyaltyErrorCodes.MissingReference)
                .WithData("customerId", customerId)
                .WithData("lyDo", "Khách không tồn tại ⇒ không ghi được điểm.");
        var diemTruoc = khachTruoc.Points;

        // ── 2. Tài khoản lười + guard trạng thái (`Suspended`/`Closed` ⇒ 0009 cho cả cộng và tiêu) ────────────────────
        var taiKhoan = await _accounts.LayHoacTaoAsync(customerId);
        taiKhoan.EnsureCanTransact();

        // ── 3. Rule hiệu lực tại thời điểm chứng từ (không có ⇒ 0002, fail-closed, KHÔNG nhánh "0 điểm") ───────────────
        var rule = await TimRuleAsync(luc);
        var diemTich = LoyaltyPointsCalculator.CalculateEarn(Money.Vnd(input.TienHang), rule);

        // ── 4. Tiêu điểm (khoá `Redeem` đã giữ ở bước 0) → FIFO lô chưa hết hạn (thiếu ⇒ 0001, KHÔNG đổi lô nào) ──────────────────────
        LoyaltyRedemption? redemption = null;
        List<LoyaltyPointConsumption> tieuLo = [];
        List<LoyaltyPointCreditLot> loBiGiam = [];
        if (diemSuDung > 0m)
        {
            var lots = await _lots.GetListAsync(l => l.AccountId == taiKhoan.Id && l.RemainingAmount > 0m);
            var phanBo = LoyaltyLotAllocator.AllocateRedeem(lots, diemSuDung, luc);

            var moi = LoyaltyRedemption.Begin(
                _guid.Create(), taiKhoan, diemSuDung,
                idempotencyKey: $"{LoyaltyConsts.ReferenceTypes.RetailBill}:{LoyaltyConsts.ReferenceTypes.IdOf(input.RetailBillId)}",
                orderId: null, retailBillId: input.RetailBillId, nowUtc: luc);
            redemption = moi;

            tieuLo = phanBo
                .Select(p => new LoyaltyPointConsumption(_guid.Create(), taiKhoan.TenantId, moi.Id, p.LotId, p.Amount))
                .ToList();
            var idLoBiGiam = phanBo.Select(p => p.LotId).ToHashSet();
            loBiGiam = lots.Where(l => idLoBiGiam.Contains(l.Id)).ToList();
        }

        // ── 5. SỔ KHÁCH — ĐÚNG 1 LẦN, kể cả `DiemTich <= 0` (bất biến "một lời gọi sổ khách") ──────────────────────
        await _soKhach.GhiNhanBanHangAsync(
            customerId, input.TienHang, diemTich, diemSuDung, input.NoTang, input.Nguon);

        // ── 6. Đọc lại `Points`; lệch kỳ vọng ⇒ 0014 (lỗi lập trình, không phải lỗi dữ liệu người dùng) ──────────────
        var khachSau = await _khachDirectory.TimTheoIdAsync(customerId)
            ?? throw new BusinessException(LoyaltyErrorCodes.MissingReference)
                .WithData("customerId", customerId)
                .WithData("lyDo", "Khách biến mất sau khi ghi sổ khách.");
        var diemSau = khachSau.Points;
        LoyaltyPointLedgerEntry.EnsureBalanceMatches(LamTron(diemTruoc + diemTich - diemSuDung), diemSau);

        // ── 7. Ghi phía điểm: Redeem (−) + Earn (+) + 1 lô — Earn/lô CHỈ khi DiemTich > 0 (`D-494`) ────────────────
        Guid? redemptionId = null;
        if (redemption is not null)
        {
            redemption.MarkApplied(diemSau, luc);
            redemptionId = redemption.Id;

            await _redemptions.InsertAsync(redemption);
            await _consumptions.InsertManyAsync(tieuLo);
            await _lots.UpdateManyAsync(loBiGiam);
            await _entries.InsertAsync(LoyaltyPointLedgerEntry.Create(
                _guid.Create(), taiKhoan.TenantId, taiKhoan.Id, customerId,
                LoyaltyLedgerEntryType.Redeem, -diemSuDung, diemSau,
                LoyaltyConsts.ReferenceTypes.Redemption, LoyaltyConsts.ReferenceTypes.IdOf(redemption.Id), rule.Id, luc));
        }

        var earn = LoyaltyEarningFactory.Earn(
            taiKhoan, rule, diemTich, diemSau,
            LoyaltyConsts.ReferenceTypes.RetailBill, LoyaltyConsts.ReferenceTypes.IdOf(input.RetailBillId),
            _guid.Create(), _guid.Create(), luc);
        if (earn is not null)
        {
            await _entries.InsertAsync(earn.Entry);
            await _lots.InsertAsync(earn.Lot);
        }

        // Ghi MỘT lần ở đây để `AbpDbConcurrencyException`/ràng buộc nổ **trong** try của cổng (⇒ map `0005`), không chờ commit UoW.
        if (_uowManager.Current is { } uow)
        {
            await uow.SaveChangesAsync();
        }

        _logger.LogInformation(
            "ĐIỂM THƯỞNG: BÁN LẺ {Nguon} · khách {KhachId} · tích {DiemTich} · tiêu {DiemSuDung} · điểm {DiemTruoc}→{DiemSau} · " +
            "rule {RuleId}. [LOY-A1]",
            input.Nguon, customerId, diemTich, diemSuDung, diemTruoc, diemSau, rule.Id);

        return new KetQuaDiemBanLe(diemTich, diemSuDung, redemptionId, earn?.Entry.Id);
    }

    private async Task<LoyaltyProgramRule> TimRuleAsync(DateTime lucUtc)
    {
        var ngay = DateOnly.FromDateTime(lucUtc.AddHours(LechGioVnSoVoiUtc));
        var rules = await _rules.GetListAsync(r =>
            r.IsActive && r.EffectiveFrom <= ngay && (r.EffectiveTo == null || r.EffectiveTo > ngay));
        return LoyaltyProgramRule.Resolve(rules, ngay);
    }

    private static void KiemTraDauVao(Guid customerId, GhiNhanDiemBanLeInput input)
    {
        if (customerId == Guid.Empty || input.RetailBillId == Guid.Empty || string.IsNullOrWhiteSpace(input.Nguon))
        {
            throw new BusinessException(LoyaltyErrorCodes.MissingReference)
                .WithData("customerId", customerId)
                .WithData("retailBillId", input.RetailBillId);
        }

        // Điểm lưu `numeric(18,2)`: số lượng điểm yêu cầu phải là bội của 0,01 (không làm tròn ngầm), không âm.
        if (input.DiemSuDung < 0m || LoyaltyPointsCalculator.Floor2(input.DiemSuDung) < input.DiemSuDung)
        {
            throw new BusinessException(LoyaltyErrorCodes.InvalidRedeemAmount).WithData("amount", input.DiemSuDung);
        }

        if (input.TienHang < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(input), "TienHang không được âm.");
        }

        if (input.NoTang < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(input), "NoTang không được âm.");
        }
    }

    /// <summary>Cùng quy tắc `NghiepVuKhach.LamTron` của sổ khách (2 chữ số, `AwayFromZero`) để so `Points` đúng chuẩn.</summary>
    private static decimal LamTron(decimal so) => Math.Round(so, 2, MidpointRounding.AwayFromZero);
}
