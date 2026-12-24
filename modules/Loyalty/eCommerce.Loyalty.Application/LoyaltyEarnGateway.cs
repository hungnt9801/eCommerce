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
/// **HIỆN THỰC `ILoyaltyEarnGateway` (A1 bán · A2 huỷ · A3 trả · B1/B2 đơn `Sales`)** — `LOY-001-arch` §3.1/§5.1/§5.2, `D-167`, `D-168`. 🔒 KHÔNG phải app service: không kế thừa
/// `ApplicationService`/`IRemoteService` (khuôn `StockReservationGateway`, `CustomerLedger`), `[RemoteService(IsEnabled = false)]`
/// là lưới thứ hai ⇒ **không** sinh route HTTP. Chạy **trong UoW của chứng từ**; **mọi lỗi NÉM** ⇒ rollback chứng từ.
///
/// Thứ tự (một UoW): validate → khách tồn tại (`PointsTruoc`) → tài khoản lười (`0009`) → rule tại `OccurredAtUtc` (`0002`) →
/// `DiemTich = Floor2(TienHang × EarningRate)` → (nếu tiêu) khoá `Redeem` + FIFO lô (`0001`) → **`ICustomerLedger.GhiNhanBanHangAsync`
/// ĐÚNG 1 LẦN, kể cả `DiemTich &lt;= 0`** (tiền tích luỹ/nợ/tiêu vẫn phải vào sổ khách) → đọc lại `Points` (`0014` nếu lệch) →
/// `Redeem` (−) + `Earn` (+) + 1 lô **chỉ khi `DiemTich &gt; 0`** (CHECK `Earn &gt; 0`, `OriginalAmount &gt; 0`; `D-494`).
///
/// **A2/A3** (đường SỬA SAI — không tạo tài khoản, không kiểm `0009`): khoá `Redeem` LẤY NGAY ĐẦU (trước mọi lần đọc khách/bút toán/lô — DEFECT-1;
/// A3 thêm khoá `Reverse`) → đọc khách → đọc `Earn`/lô tiêu → sổ khách **ĐÚNG 1 LẦN** → đọc lại `Points` (`0014` nếu lệch) → ghi
/// `VoidRedeem`/`Reversal` + đổi lô. **Mọi** bút toán sinh từ một lời gọi sổ khách mang **cùng** `BalanceAfter` = `Points` đọc lại (`D-499` (Q2)).
///
/// 📌 Thời điểm nghiệp vụ (hạn lô, rule hiệu lực, "chưa hết hạn" khi tiêu) lấy theo **`OccurredAtUtc` của chứng từ**, không
/// theo đồng hồ máy ⇒ tất định, kiểm thử được. Ngày hiệu lực của rule tính theo **giờ VN (UTC+7)** như các module khác.
/// </summary>
[RemoteService(IsEnabled = false)]
public class LoyaltyEarnGateway : ILoyaltyEarnGateway, ITransientDependency
{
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
    private readonly LoyaltyTelemetry? _telemetry;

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
        ILogger<LoyaltyEarnGateway> logger,
        LoyaltyTelemetry? telemetry = null)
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
        _telemetry = telemetry;
    }

    public async Task<KetQuaDiemBanLe> GhiNhanDiemHoaDonBanLeAsync(GhiNhanDiemBanLeInput input)
    {
        Check.NotNull(input, nameof(input));

        return await BanAsync(input.CustomerId, new LanBan(
            new ChungTu(LoyaltyConsts.ReferenceTypes.RetailBill, input.RetailBillId),
            input.TienHang, input.DiemSuDung, input.NoTang, input.Nguon, input.OccurredAtUtc));
    }

    public async Task<KetQuaDiemDonHang> GhiNhanDiemDonHangAsync(
        Guid? customerId, Guid orderId, decimal tienHang, decimal diemSuDung, decimal noTang, string nguon)
    {
        var kq = await BanAsync(customerId, new LanBan(
            new ChungTu(LoyaltyConsts.ReferenceTypes.Order, orderId), tienHang, diemSuDung, noTang, nguon, DateTime.UtcNow));

        return new KetQuaDiemDonHang(kq.DiemTich, kq.DiemSuDung, kq.RedemptionId, kq.EarnEntryId);
    }

    /// <summary>Chứng từ nguồn của một lời gọi cổng: hoá đơn POS hoặc đơn `Sales`.</summary>
    private readonly record struct ChungTu(string Loai, Guid Id)
    {
        public bool LaDonHang => Loai == LoyaltyConsts.ReferenceTypes.Order;

        public string RefId => LoyaltyConsts.ReferenceTypes.IdOf(Id);

        /// <summary>Tên khoá trong `BusinessException.Data`.</summary>
        public string TenId => LaDonHang ? "orderId" : "retailBillId";

        public string NhanLog => LaDonHang ? "ĐƠN HÀNG" : "BÁN LẺ";
    }

    private sealed record LanBan(
        ChungTu ChungTu, decimal TienHang, decimal DiemSuDung, decimal NoTang, string Nguon, DateTime OccurredAtUtc);

    /// <summary>Đường chung của A1 và B1.</summary>
    private async Task<KetQuaDiemBanLe> BanAsync(Guid? khachId, LanBan input)
    {
        // Khách vãng lai là hạng nhất (`ADR-03`): không khách ⇒ không có điểm, KHÔNG ghi gì (kể cả sổ khách).
        if (khachId is not { } customerId)
        {
            return new KetQuaDiemBanLe(0m, 0m, null, null);
        }

        KiemTraDauVao(customerId, input);

        try
        {
            return await GhiNhanAsync(customerId, input);
        }
        catch (BusinessException ex) when (LoyaltyTelemetry.LaLoiTieuDiem(ex))
        {
            // Thiếu điểm `0001` / `Customers:0018`: metric (+ `Critical` cho lưới an toàn) rồi NÉM TIẾP nguyên mã lỗi ⇒ rollback hoá đơn (không đổi hành vi).
            _telemetry?.TieuDiemBiTuChoi(ex, customerId);
            throw;
        }
        catch (Exception ex) when (ViPhamRangBuocDb.LaXungDotDuLieu(ex))
        {
            throw XungDot(ex, customerId, input.ChungTu);
        }
    }

    /// <summary>
    /// **CHỈ** `AbpDbConcurrencyException` (ConcurrencyStamp/xmin lệch — `D-498`) được bọc thành `0005` để bên gọi thử lại được
    /// (`ViPhamRangBuocDb.LaXungDotDuLieu` không nhận `23505`); giữ `ex` làm `InnerException`.
    /// 📌 Vi phạm unique `23505` (idempotency lưới 2) **không** qua đây: nổi lên **thô** ⇒ rollback toàn UoW chứng từ (fail-closed).
    /// </summary>
    private static BusinessException XungDot(Exception ex, Guid customerId, ChungTu chungTu)
        => new BusinessException(LoyaltyErrorCodes.ConcurrencyConflict, innerException: ex)
            .WithData("customerId", customerId)
            .WithData(chungTu.TenId, chungTu.Id);

    private async Task<KetQuaDiemBanLe> GhiNhanAsync(Guid customerId, LanBan input)
    {
        var luc = input.OccurredAtUtc;
        var chungTu = input.ChungTu;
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
                idempotencyKey: $"{chungTu.Loai}:{chungTu.RefId}",
                orderId: chungTu.LaDonHang ? chungTu.Id : null,
                retailBillId: chungTu.LaDonHang ? null : chungTu.Id,
                nowUtc: luc);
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
        LoyaltyPointLedgerEntry? butToanTieu = null;
        if (redemption is not null)
        {
            redemption.MarkApplied(diemSau, luc);
            redemptionId = redemption.Id;

            await _redemptions.InsertAsync(redemption);
            await _consumptions.InsertManyAsync(tieuLo);
            await _lots.UpdateManyAsync(loBiGiam);
            butToanTieu = LoyaltyPointLedgerEntry.Create(
                _guid.Create(), taiKhoan.TenantId, taiKhoan.Id, customerId,
                LoyaltyLedgerEntryType.Redeem, -diemSuDung, diemSau,
                LoyaltyConsts.ReferenceTypes.Redemption, LoyaltyConsts.ReferenceTypes.IdOf(redemption.Id), rule.Id, luc);
            await _entries.InsertAsync(butToanTieu);
        }

        var earn = LoyaltyEarningFactory.Earn(
            taiKhoan, rule, diemTich, diemSau,
            chungTu.Loai, chungTu.RefId,
            _guid.Create(), _guid.Create(), luc);
        if (earn is not null)
        {
            await _entries.InsertAsync(earn.Entry);
            await _lots.InsertAsync(earn.Lot);
        }

        // Ghi MỘT lần ở đây để `AbpDbConcurrencyException`/ràng buộc nổ **trong** try của cổng (⇒ map `0005`), không chờ commit UoW.
        await LuuNgayAsync();

        // ③b: ETO thông báo (outbox cùng UoW hoá đơn, KHÔNG ném — E1) + metric (sau commit của UoW hoá đơn).
        if (_telemetry is not null)
        {
            if (butToanTieu is not null && redemption is not null)
            {
                await _telemetry.PhatDaTieuAsync(butToanTieu, redemption.Id, chungTu.Id);
                _telemetry.TieuDiemThanhCong();
            }

            if (earn is not null)
            {
                await _telemetry.PhatDaCongAsync(earn.Entry, chungTu.Id, earn.Lot.ExpiresAtUtc);
                _telemetry.DiemCong(chungTu.LaDonHang ? LoyaltyTelemetry.KenhDonHang : LoyaltyTelemetry.KenhPos);
            }
        }

        _logger.LogInformation(
            "ĐIỂM THƯỞNG: {LoaiChungTu} {Nguon} · khách {KhachId} · tích {DiemTich} · tiêu {DiemSuDung} · điểm {DiemTruoc}→{DiemSau} · " +
            "rule {RuleId}. [LOY-A1]",
            chungTu.NhanLog, input.Nguon, customerId, diemTich, diemSuDung, diemTruoc, diemSau, rule.Id);

        return new KetQuaDiemBanLe(diemTich, diemSuDung, redemptionId, earn?.Entry.Id);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════
    // A2 — HUỶ HOÁ ĐƠN BÁN LẺ (`LOY-001-arch` §3.1 A2, §5.2, `D-167` (3), `D-168` (5), `D-495`)
    // ══════════════════════════════════════════════════════════════════════════════════════════════

    public async Task<KetQuaHuyDiemBanLe> HuyDiemHoaDonBanLeAsync(HuyDiemBanLeInput input)
    {
        Check.NotNull(input, nameof(input));

        if (input.CustomerId is not { } customerId)
        {
            return new KetQuaHuyDiemBanLe(0m, 0m);
        }

        KiemTraDauVaoHuy(customerId, input);

        try
        {
            return await HuyAsync(customerId, input);
        }
        catch (Exception ex) when (ViPhamRangBuocDb.LaXungDotDuLieu(ex))
        {
            throw XungDot(ex, customerId, new ChungTu(LoyaltyConsts.ReferenceTypes.RetailBill, input.RetailBillId));
        }
    }

    private async Task<KetQuaHuyDiemBanLe> HuyAsync(Guid customerId, HuyDiemBanLeInput input)
    {
        var luc = input.OccurredAtUtc ?? DateTime.UtcNow;

        // ── 0. Khoá `Redeem` LẤY TRƯỚC mọi lần đọc `Customer`/bút toán/lô (DEFECT-1, cùng thứ tự khoá với A1: `Redeem` → `Account`;
        //      A2 không bao giờ cần `Account` vì không tạo tài khoản). Luôn lấy: huỷ giảm lô (Reversal) và/hoặc hoàn lô (VoidRedeem). ────────
        await GiuKhoaRedeemAsync(customerId);

        // ── 1. Khách phải tồn tại; `PointsTruoc` để kiểm `0014` sau lời gọi sổ khách ───────────────────────────────────────
        var diemTruoc = await DocDiemKhachAsync(customerId, "Khách không tồn tại ⇒ không đảo được điểm.");

        // ── 2. `E` = `Earn` của hoá đơn (snapshot; không có ⇒ 0 — gồm hoá đơn bán TRƯỚC cutover) ──────────────────────────
        var earn = await TimEarnAsync(customerId, LoyaltyConsts.ReferenceTypes.RetailBill, input.RetailBillId);
        var e = earn?.AmountDelta ?? 0m;

        // ── 3. `E_còn = E − Σ|Reversal(RetailReturn, id ∈ RetailReturnIds)|` — huỷ sau trả một phần không đảo lại phần đã thu (`D-495`) ──
        var daThu = await TongDaThuHoiAsync(customerId, input.RetailReturnIds);
        var eCon = e - daThu;
        if (eCon < 0m)
        {
            // Bất khả năng nếu `D-165` (2) đúng (Σ thu hồi ≤ E): sổ đã lệch từ trước. Huỷ là đường sửa sai ⇒ KHÔNG chặn, kẹp 0 + báo.
            _logger.LogCritical(
                "ĐIỂM THƯỞNG: Σ thu hồi các phiếu trả {DaThu} > E {E} của hoá đơn {BillId} (khách {KhachId}) — sổ đã lệch từ trước, kẹp E_còn = 0. [LOY-A2-RECON]",
                daThu, e, input.RetailBillId, customerId);
            eCon = 0m;
        }

        // ── 4. Lô tiêu của hoá đơn (không có ⇒ đã tiêu = 0, bỏ `VoidRedeem`); `Applied → Voided` (≠ `Applied` ⇒ NÉM `0010`, B4) ──────
        var redemption = await _redemptions.FindAsync(r => r.RetailBillId == input.RetailBillId);
        if (redemption is not null && redemption.CustomerId != customerId)
        {
            throw KhachKhongKhop(customerId, input.RetailBillId, "Lô tiêu điểm của hoá đơn thuộc khách khác.");
        }

        var daTieu = 0m;
        List<LoyaltyPointConsumption> tieuLo = [];
        if (redemption is not null)
        {
            redemption.MarkVoided($"POS-HUY:{LoyaltyConsts.ReferenceTypes.IdOf(input.RetailBillId)}", luc);
            daTieu = redemption.Amount;
            tieuLo = await _consumptions.GetListAsync(c => c.RedemptionId == redemption.Id);
        }

        // ── 5. SỔ KHÁCH — ĐÚNG 1 LẦN, kể cả `E_còn = 0` và đã tiêu = 0 (tiền tích luỹ/nợ vẫn phải đảo) ──────────────────────
        var ketQua = await _soKhach.DaoBanHangCoKetQuaAsync(
                         customerId, input.TienHang, eCon, daTieu, input.NoGiam, input.Nguon)
                     ?? throw new InvalidOperationException("Sổ khách trả null cho khách có Id — hợp đồng ICustomerLedger bị vi phạm.");

        // ── 6. Đọc lại `Points`; `DiemDaDao` của sổ khách là số RÒNG (điểm tích đã trừ − điểm tiêu đã hoàn) ⇒ lệch ⇒ 0014 ──────────
        var diemSau = await DocDiemKhachAsync(customerId, "Khách biến mất sau khi ghi sổ khách.");
        LoyaltyPointLedgerEntry.EnsureBalanceMatches(LamTron(diemTruoc - ketQua.DiemDaDao), diemSau);

        // Số điểm TÍCH thực đã đảo = ròng + số tiêu hoàn lại (≥ 0; = E_còn khi không kẹp; < E_còn khi `Points` chạm 0).
        var diemTichDaDao = LamTron(ketQua.DiemDaDao + daTieu);

        // ── 7. Ghi phía điểm (D-168 (5): `VoidRedeem` TRƯỚC, rồi `Reversal`). Cuối cùng Σ lô = trạng thái trước hoá đơn khi không kẹp. ──
        var accountId = earn?.AccountId ?? redemption?.AccountId;
        var lots = accountId is { } acc && (tieuLo.Count > 0 || eCon > 0m)
            ? await _lots.GetListAsync(l => l.AccountId == acc)
            : [];
        HashSet<Guid> loBiDoi = [];
        LoyaltyPointLedgerEntry? butToanVoid = null;
        LoyaltyPointLedgerEntry? butToanDao = null;

        if (redemption is not null)
        {
            LoyaltyLotAllocator.RestoreRedeem(lots, tieuLo);
            loBiDoi.UnionWith(tieuLo.Select(c => c.CreditLotId));

            await _redemptions.UpdateAsync(redemption);
            butToanVoid = LoyaltyPointLedgerEntry.Create(
                _guid.Create(), _tenant.Id, redemption.AccountId, customerId,
                LoyaltyLedgerEntryType.VoidRedeem, daTieu, diemSau,
                LoyaltyConsts.ReferenceTypes.Redemption, LoyaltyConsts.ReferenceTypes.IdOf(redemption.Id), null, luc);
            await _entries.InsertAsync(butToanVoid);
        }

        if (eCon > 0m)
        {
            // `Reversal` = −(số tích thực đã đảo); kẹp ⇒ có thể 0 (CHECK `Reversal <= 0`) + Warning, vẫn ghi MỘT bút toán (`D-167`).
            GiamLoChoReversal(lots, diemTichDaDao, earn?.Id, loBiDoi, input.RetailBillId, customerId);
            if (diemTichDaDao < eCon)
            {
                _logger.LogWarning(
                    "ĐIỂM THƯỞNG: HUỶ {Nguon} · khách {KhachId} chỉ đảo được {DaDao}/{ECon} điểm tích (số dư khách đã chạm 0). [LOY-A2-KEP]",
                    input.Nguon, customerId, diemTichDaDao, eCon);
            }

            butToanDao = LoyaltyPointLedgerEntry.Create(
                _guid.Create(), _tenant.Id, earn!.AccountId, customerId,
                LoyaltyLedgerEntryType.Reversal, -diemTichDaDao, diemSau,
                LoyaltyConsts.ReferenceTypes.RetailBillVoid, LoyaltyConsts.ReferenceTypes.IdOf(input.RetailBillId), earn.RuleId, luc);
            await _entries.InsertAsync(butToanDao);
        }

        if (loBiDoi.Count > 0)
        {
            await _lots.UpdateManyAsync(lots.Where(l => loBiDoi.Contains(l.Id)).ToList());
        }

        await LuuNgayAsync();

        // ③b: `LoyaltyPointsReversedEto` cho `VoidRedeem` (nếu có) và `Reversal` (nếu có) — outbox cùng UoW huỷ, KHÔNG ném (E1).
        if (_telemetry is not null)
        {
            if (butToanVoid is not null)
            {
                await _telemetry.PhatDaDaoAsync(butToanVoid, input.RetailBillId, redemption?.Id);
            }

            if (butToanDao is not null)
            {
                await _telemetry.PhatDaDaoAsync(butToanDao, input.RetailBillId, null);
            }
        }

        _logger.LogInformation(
            "ĐIỂM THƯỞNG: HUỶ BÁN LẺ {Nguon} · khách {KhachId} · E {E} · đã thu ở phiếu trả {DaThu} · đảo tích {DiemTichDaDao} · hoàn tiêu {DaTieu} · " +
            "điểm {DiemTruoc}→{DiemSau}. [LOY-A2]",
            input.Nguon, customerId, e, daThu, diemTichDaDao, daTieu, diemTruoc, diemSau);

        return new KetQuaHuyDiemBanLe(diemTichDaDao, daTieu);
    }

    private static void KiemTraDauVaoHuy(Guid customerId, HuyDiemBanLeInput input)
    {
        if (customerId == Guid.Empty || input.RetailBillId == Guid.Empty || string.IsNullOrWhiteSpace(input.Nguon)
            || input.RetailReturnIds is null || input.RetailReturnIds.Any(id => id == Guid.Empty))
        {
            throw new BusinessException(LoyaltyErrorCodes.MissingReference)
                .WithData("customerId", customerId)
                .WithData("retailBillId", input.RetailBillId);
        }

        if (input.TienHang < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(input), "TienHang không được âm.");
        }

        if (input.NoGiam < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(input), "NoGiam không được âm.");
        }
    }

    /// <summary>Σ |`AmountDelta`| của các `Reversal(RetailReturn, id)` đã ghi cho <paramref name="retailReturnIds"/>; id của khách khác ⇒ NÉM `0008`.</summary>
    private async Task<decimal> TongDaThuHoiAsync(Guid customerId, IReadOnlyCollection<Guid> retailReturnIds)
    {
        if (retailReturnIds.Count == 0)
        {
            return 0m;
        }

        var ids = retailReturnIds.Select(LoyaltyConsts.ReferenceTypes.IdOf).Distinct().ToList();
        var reversals = await _entries.GetListAsync(e =>
            e.EntryType == LoyaltyLedgerEntryType.Reversal
            && e.ReferenceType == LoyaltyConsts.ReferenceTypes.RetailReturn
            && ids.Contains(e.ReferenceId));

        var khac = reversals.FirstOrDefault(r => r.CustomerId != customerId);
        if (khac is not null)
        {
            throw new BusinessException(LoyaltyErrorCodes.MissingReference)
                .WithData("customerId", customerId)
                .WithData("referenceId", khac.ReferenceId)
                .WithData("lyDo", "Phiếu trả đã đảo điểm của khách khác — tham số RetailReturnIds sai.");
        }

        return reversals.Sum(r => -r.AmountDelta);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════
    // A3 — TRẢ HÀNG BÁN LẺ · B2 — ĐÓNG PHIẾU TRẢ CỦA ĐƠN `SALES` (`LOY-001-arch` §3.1 A3/B2, §5.2, `D-165`, `D-167` (1)–(5), `D-491` (2))
    // ══════════════════════════════════════════════════════════════════════════════════════════════

    public async Task<KetQuaDaoDiem> GhiNhanDaoDiemTraHangBanLeAsync(
        Guid? customerId, Guid retailBillId, Guid retailReturnId,
        decimal t, decimal v, decimal vTruoc, decimal tienHangTra, decimal noGiam, string nguon)
    {
        if (customerId is not { } khachId)
        {
            return new KetQuaDaoDiem(0m, 0m);
        }

        var banDau = new ChungTu(LoyaltyConsts.ReferenceTypes.RetailBill, retailBillId);
        var phieuTra = new ChungTu(LoyaltyConsts.ReferenceTypes.RetailReturn, retailReturnId);
        KiemTraDauVaoTra(khachId, banDau, phieuTra, noGiam, nguon);

        if (tienHangTra < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(tienHangTra), "tienHangTra không được âm.");
        }

        return await TraAsync(khachId, banDau, phieuTra, t, v, vTruoc, tienHangTra, noGiam, nguon);
    }

    public async Task<KetQuaDaoDiem> GhiNhanDaoDiemTraHangAsync(
        Guid? customerId, Guid orderId, Guid returnId, decimal t, decimal v, decimal vTruoc, decimal noGiam, string nguon)
    {
        if (customerId is not { } khachId)
        {
            return new KetQuaDaoDiem(0m, 0m);
        }

        var don = new ChungTu(LoyaltyConsts.ReferenceTypes.Order, orderId);
        var phieuTra = new ChungTu(LoyaltyConsts.ReferenceTypes.OrderReturn, returnId);
        KiemTraDauVaoTra(khachId, don, phieuTra, noGiam, nguon);

        // `ComputeReturnPoints` bỏ qua phép kiểm này khi `E <= 0`; ở đây `v − vTruoc` còn là số tiền ghi sổ khách nên phải kiểm trước.
        if (t < 0m || vTruoc < 0m || v < vTruoc || v > t)
        {
            throw new BusinessException(LoyaltyErrorCodes.InvalidReturnParameters)
                .WithData("orderId", orderId).WithData("returnId", returnId)
                .WithData("T", t).WithData("V", v).WithData("V_truoc", vTruoc);
        }

        return await TraAsync(khachId, don, phieuTra, t, v, vTruoc, v - vTruoc, noGiam, nguon);
    }

    /// <summary>Đường chung của A3 và B2.</summary>
    private async Task<KetQuaDaoDiem> TraAsync(
        Guid customerId, ChungTu banDau, ChungTu phieuTra,
        decimal t, decimal v, decimal vTruoc, decimal tienHangTra, decimal noGiam, string nguon)
    {
        try
        {
            return await DaoTraAsync(customerId, banDau, phieuTra, t, v, vTruoc, tienHangTra, noGiam, nguon);
        }
        catch (Exception ex) when (ViPhamRangBuocDb.LaXungDotDuLieu(ex))
        {
            throw XungDot(ex, customerId, banDau).WithData(TenIdPhieuTra(banDau), phieuTra.Id);
        }
    }

    private static string TenIdPhieuTra(ChungTu banDau) => banDau.LaDonHang ? "returnId" : "retailReturnId";

    private static void KiemTraDauVaoTra(Guid customerId, ChungTu banDau, ChungTu phieuTra, decimal noGiam, string nguon)
    {
        if (customerId == Guid.Empty || banDau.Id == Guid.Empty || phieuTra.Id == Guid.Empty || string.IsNullOrWhiteSpace(nguon))
        {
            throw new BusinessException(LoyaltyErrorCodes.MissingReference)
                .WithData("customerId", customerId)
                .WithData(banDau.TenId, banDau.Id)
                .WithData(TenIdPhieuTra(banDau), phieuTra.Id);
        }

        if (noGiam < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(noGiam), "noGiam không được âm.");
        }
    }

    private async Task<KetQuaDaoDiem> DaoTraAsync(
        Guid customerId, ChungTu banDau, ChungTu phieuTra,
        decimal t, decimal v, decimal vTruoc, decimal tienHangTra, decimal noGiam, string nguon)
    {
        var luc = DateTime.UtcNow;

        // ── 0. Khoá `Redeem` (giảm lô) rồi khoá nghiệp vụ `Reverse` — cả hai LẤY TRƯỚC mọi lần đọc `Customer` (DEFECT-1). ──────────────
        await GiuKhoaRedeemAsync(customerId);
        await _locks.GiuDenHetUowAsync(
            LoyaltyConsts.LockKeys.Reverse(_tenant.Id, customerId, banDau.Id, phieuTra.Id),
            LoyaltyConsts.LockKeys.Timings.DefaultWait);

        // ── 1. Khách phải tồn tại; `PointsTruoc` để kiểm `0014` ───────────────────────────────────────────────────────────
        var diemTruoc = await DocDiemKhachAsync(customerId, "Khách không tồn tại ⇒ không thu hồi được điểm.");

        // ── 2. `E` = `Earn` của hoá đơn/đơn (không có ⇒ 0 — gồm hoá đơn bán TRƯỚC cutover) ──────────────────────────
        var earn = await TimEarnAsync(customerId, banDau.Loai, banDau.Id);
        var e = earn?.AmountDelta ?? 0m;

        // ── 3. Phần điểm: `E <= 0` ⇒ 0; `T < 0` ⇒ NÉM `0015`; `T == 0` ⇒ 0; `vTruoc < 0 ∨ V < vTruoc ∨ V > T` ⇒ NÉM `0015` (0 ghi). ───────
        var diemThuHoi = LoyaltyPointsCalculator.ComputeReturnPoints(e, t, v, vTruoc);
        if (e <= 0m || t <= 0m)
        {
            _logger.LogInformation(
                "ĐIỂM THƯỞNG: TRẢ {LoaiChungTu} {Nguon} · khách {KhachId} · không có điểm để thu hồi (E {E}, T {T}) — chỉ đảo tiền tích luỹ/nợ. [LOY-A3-NOOP]",
                banDau.NhanLog, nguon, customerId, e, t);
        }

        // ── 4. SỔ KHÁCH — ĐÚNG 1 LẦN, kể cả no-op điểm (`tienHangTra`: A3 = `GoodsAmount`, B2 = `V − vTruoc`; `noGiam` nguyên) ──────
        var ketQua = await _soKhach.GhiNhanTraHangCoKetQuaAsync(customerId, tienHangTra, diemThuHoi, noGiam, nguon)
                     ?? throw new InvalidOperationException("Sổ khách trả null cho khách có Id — hợp đồng ICustomerLedger bị vi phạm.");

        // ── 5. Đọc lại `Points`; `DiemDaDao` = số THỰC sau kẹp 0 ⇒ lệch ⇒ 0014 ────────────────────────────────────────────────
        var diemSau = await DocDiemKhachAsync(customerId, "Khách biến mất sau khi ghi sổ khách.");
        LoyaltyPointLedgerEntry.EnsureBalanceMatches(LamTron(diemTruoc - ketQua.DiemDaDao), diemSau);

        LoyaltyPointLedgerEntry? butToanDao = null;

        // ── 6. `Reversal` + giảm lô CHỈ khi `diemThuHoi > 0` (⇒ có `Earn`): AmountDelta = −số THỰC đã đảo (kẹp 0 ⇒ vẫn MỘT bút toán `0` + Warning). ──
        if (diemThuHoi > 0m)
        {
            if (ketQua.DiemDaDao < diemThuHoi)
            {
                _logger.LogWarning(
                    "ĐIỂM THƯỞNG: TRẢ {LoaiChungTu} {Nguon} · khách {KhachId} chỉ thu hồi được {DaDao}/{ThuHoi} điểm (số dư khách đã chạm 0). [LOY-A3-KEP]",
                    banDau.NhanLog, nguon, customerId, ketQua.DiemDaDao, diemThuHoi);
            }

            var lots = await _lots.GetListAsync(l => l.AccountId == earn!.AccountId);
            HashSet<Guid> loBiDoi = [];
            GiamLoChoReversal(lots, ketQua.DiemDaDao, earn!.Id, loBiDoi, banDau.Id, customerId);

            butToanDao = LoyaltyPointLedgerEntry.Create(
                _guid.Create(), _tenant.Id, earn.AccountId, customerId,
                LoyaltyLedgerEntryType.Reversal, -ketQua.DiemDaDao, diemSau,
                phieuTra.Loai, phieuTra.RefId, earn.RuleId, luc);
            await _entries.InsertAsync(butToanDao);

            if (loBiDoi.Count > 0)
            {
                await _lots.UpdateManyAsync(lots.Where(l => loBiDoi.Contains(l.Id)).ToList());
            }
        }

        await LuuNgayAsync();

        // ③b: `LoyaltyPointsReversedEto` cho `Reversal` của phiếu trả (nếu có) — outbox cùng UoW đóng phiếu, KHÔNG ném (E1).
        if (_telemetry is not null && butToanDao is not null)
        {
            await _telemetry.PhatDaDaoAsync(butToanDao, banDau.Id, null);
        }

        _logger.LogInformation(
            "ĐIỂM THƯỞNG: TRẢ {LoaiChungTu} {Nguon} · khách {KhachId} · E {E} · T {T} V {V} V_trước {VTruoc} · thu hồi {ThuHoi} (thực {DaDao}) · " +
            "điểm {DiemTruoc}→{DiemSau}. [LOY-A3]",
            banDau.NhanLog, nguon, customerId, e, t, v, vTruoc, diemThuHoi, ketQua.DiemDaDao, diemTruoc, diemSau);

        return new KetQuaDaoDiem(diemThuHoi, ketQua.DiemDaDao);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════
    // Dùng chung A2/A3
    // ══════════════════════════════════════════════════════════════════════════════════════════════

    private Task GiuKhoaRedeemAsync(Guid customerId)
        => _locks.GiuDenHetUowAsync(
            LoyaltyConsts.LockKeys.Redeem(_tenant.Id, customerId),
            LoyaltyConsts.LockKeys.Timings.RedeemWait);

    /// <summary>Đọc `Customer.Points` qua directory; khách không tồn tại ⇒ NÉM `0008` (trước mọi ghi).</summary>
    private async Task<decimal> DocDiemKhachAsync(Guid customerId, string lyDo)
    {
        var khach = await _khachDirectory.TimTheoIdAsync(customerId)
            ?? throw new BusinessException(LoyaltyErrorCodes.MissingReference)
                .WithData("customerId", customerId)
                .WithData("lyDo", lyDo);
        return khach.Points;
    }

    /// <summary>`Earn` của chứng từ (unique `(TenantId, ReferenceType, ReferenceId, Earn)`); không có ⇒ <c>null</c>; của khách khác ⇒ NÉM `0008`.</summary>
    private async Task<LoyaltyPointLedgerEntry?> TimEarnAsync(Guid customerId, string referenceType, Guid documentId)
    {
        var refId = LoyaltyConsts.ReferenceTypes.IdOf(documentId);
        var earn = await _entries.FindAsync(e =>
            e.EntryType == LoyaltyLedgerEntryType.Earn && e.ReferenceType == referenceType && e.ReferenceId == refId);
        if (earn is not null && earn.CustomerId != customerId)
        {
            throw KhachKhongKhop(customerId, documentId, "Bút toán Earn của chứng từ thuộc khách khác.");
        }

        return earn;
    }

    private static BusinessException KhachKhongKhop(Guid customerId, Guid documentId, string lyDo)
        => new BusinessException(LoyaltyErrorCodes.MissingReference)
            .WithData("customerId", customerId)
            .WithData("documentId", documentId)
            .WithData("lyDo", lyDo);

    /// <summary>
    /// Giảm lô cho `Reversal` (`D-167` (3)): lô gốc của `Earn` trước, rồi FIFO. `Σ RemainingAmount &lt; soDiem` (sổ đã lệch từ trước) ⇒ về `0`,
    /// **KHÔNG NÉM** (không chặn huỷ/trả) — log `Critical` (đối soát `NFR-003`; gauge thuộc lát metric).
    /// </summary>
    private void GiamLoChoReversal(
        IReadOnlyCollection<LoyaltyPointCreditLot> lots, decimal soDiem, Guid? earnEntryId,
        ISet<Guid> loBiDoi, Guid chungTuId, Guid customerId)
    {
        var kq = LoyaltyLotAllocator.ReduceForReversal(lots, soDiem, earnEntryId);
        foreach (var item in kq.Items)
        {
            loBiDoi.Add(item.LotId);
        }

        if (kq.Shortfall > 0m)
        {
            _logger.LogCritical(
                "ĐIỂM THƯỞNG: Σ lô còn lại < số điểm đảo — chứng từ {ChungTuId} · khách {KhachId} · cần {Can} · giảm được {Giam} · thiếu {Thieu}; " +
                "lô về 0, KHÔNG ném. Sổ lô lệch từ trước ⇒ cần đối soát. [LOY-RECON]",
                chungTuId, customerId, soDiem, kq.Reduced, kq.Shortfall);
            _telemetry?.ChenhLechDoiSoat(kq.Shortfall);   // `loyalty_reconciliation_difference` (SRS §12 — "log Critical + gauge").
        }
    }

    /// <summary>Ghi MỘT lần để `AbpDbConcurrencyException`/ràng buộc nổ **trong** try của cổng (⇒ map `0005`), không chờ commit UoW.</summary>
    private async Task LuuNgayAsync()
    {
        if (_uowManager.Current is { } uow)
        {
            await uow.SaveChangesAsync();
        }
    }

    /// <summary>Rule hiệu lực theo ngày kinh doanh VN — **một** hàm dùng chung (`D-499` Q1): <see cref="LoyaltyRuleLookup"/>.</summary>
    private Task<LoyaltyProgramRule> TimRuleAsync(DateTime lucUtc)
        => LoyaltyRuleLookup.TimAsync(_rules, lucUtc);

    private static void KiemTraDauVao(Guid customerId, LanBan input)
    {
        if (customerId == Guid.Empty || input.ChungTu.Id == Guid.Empty || string.IsNullOrWhiteSpace(input.Nguon))
        {
            throw new BusinessException(LoyaltyErrorCodes.MissingReference)
                .WithData("customerId", customerId)
                .WithData(input.ChungTu.TenId, input.ChungTu.Id);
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
