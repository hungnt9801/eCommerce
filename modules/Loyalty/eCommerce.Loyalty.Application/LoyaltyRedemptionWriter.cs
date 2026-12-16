using System.Text.Json;
using eCommerce.Customers;
using eCommerce.Kernel.Data;
using eCommerce.Kernel.Money;
using eCommerce.Messaging.Idempotency;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.Loyalty;

/// <summary>
/// **GHI LÔ TIÊU ĐIỂM QUA HTTP: `redeem` + `void`** (`LOY-001` §3 hàng 1–4, §6.1; `LOY-001-arch` §3.4/§5.3/§6.1–6.2; `D-164`, `D-500`).
/// 🔒 KHÔNG phải app service (không `IRemoteService` ⇒ không sinh route); `LoyaltyAppService` ủy quyền + giữ `[Authorize]`/`virtual`.
///
/// <list type="bullet">
/// <item>**`redeem`**: header `Idempotency-Key` (thiếu ⇒ `0006`) → <see cref="IIdempotencyGuard"/> scope `loyalty:redeem` bọc **toàn bộ** xử lý; lõi chạy trong
/// UoW **`requiresNew` + transactional** (bản ghi chống trùng ở UoW ngoài **không transaction** commit ngay ⇒ lượt song song thấy "đang xử lý"; khuôn Address `NormalizeAsync`).
/// Lõi: khoá `Redeem` **trước** mọi lần đọc khách (DEFECT-1) → rule (`0002`) → FIFO lô chưa hết hạn (`0001`) → sổ khách **đúng 1 lần** → `0014` nếu lệch → `Redeem` + `Consumption`.</item>
/// <item>**`void`**: khoá `Redeem` rồi `Void(t,c,r)`, UoW `requiresNew` (`D-164`), `Applied → Voided` (≠ ⇒ `0010`), hoàn **đúng các lô** theo `Consumption`,
/// `DaoBanHangCoKetQuaAsync(diemSuDung = amount)`.</item>
/// </list>
/// 📌 `D-500`: kiểm theo **điểm** — `amount &lt;= 0` ⇒ `0003`, `&gt;` khả dụng ⇒ `0001`; **không** `orderAmount`/trần %.
/// 📌 Mã lỗi guard (`Messaging:0001`/`0002`) lấy từ <c>IdempotencyOutcome.ErrorCode</c> — **không** `using eCommerce.Messaging` (ngoại lệ B2 `D-490`).
/// </summary>
[RemoteService(IsEnabled = false)]
public class LoyaltyRedemptionWriter : ITransientDependency
{
    private readonly IRepository<LoyaltyAccount, Guid> _taiKhoan;
    private readonly IRepository<LoyaltyProgramRule, Guid> _rules;
    private readonly IRepository<LoyaltyPointCreditLot, Guid> _lots;
    private readonly IRepository<LoyaltyRedemption, Guid> _redemptions;
    private readonly IRepository<LoyaltyPointConsumption, Guid> _consumptions;
    private readonly IRepository<LoyaltyPointLedgerEntry, Guid> _entries;
    private readonly LoyaltyUowLockHolder _locks;
    private readonly ICustomerLedger _soKhach;
    private readonly ICustomerDirectory _khach;
    private readonly IUnitOfWorkManager _uowManager;
    private readonly IGuidGenerator _guid;
    private readonly ICurrentTenant _tenant;
    private readonly IClock _clock;
    private readonly IAsyncQueryableExecuter _thucThi;
    private readonly IIdempotencyGuard _guard;
    private readonly ILoyaltyIdempotencyKeyAccessor _khoaHttp;
    private readonly ILogger<LoyaltyRedemptionWriter> _logger;
    private readonly LoyaltyTelemetry? _telemetry;

    public LoyaltyRedemptionWriter(
        IRepository<LoyaltyAccount, Guid> taiKhoan,
        IRepository<LoyaltyProgramRule, Guid> rules,
        IRepository<LoyaltyPointCreditLot, Guid> lots,
        IRepository<LoyaltyRedemption, Guid> redemptions,
        IRepository<LoyaltyPointConsumption, Guid> consumptions,
        IRepository<LoyaltyPointLedgerEntry, Guid> entries,
        LoyaltyUowLockHolder locks,
        ICustomerLedger soKhach,
        ICustomerDirectory khach,
        IUnitOfWorkManager uowManager,
        IGuidGenerator guid,
        ICurrentTenant tenant,
        IClock clock,
        IAsyncQueryableExecuter thucThi,
        IIdempotencyGuard guard,
        ILoyaltyIdempotencyKeyAccessor khoaHttp,
        ILogger<LoyaltyRedemptionWriter> logger,
        LoyaltyTelemetry? telemetry = null)
    {
        _taiKhoan = taiKhoan;
        _rules = rules;
        _lots = lots;
        _redemptions = redemptions;
        _consumptions = consumptions;
        _entries = entries;
        _locks = locks;
        _soKhach = soKhach;
        _khach = khach;
        _uowManager = uowManager;
        _guid = guid;
        _tenant = tenant;
        _clock = clock;
        _thucThi = thucThi;
        _guard = guard;
        _khoaHttp = khoaHttp;
        _logger = logger;
        _telemetry = telemetry;
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════
    // POST redeem
    // ══════════════════════════════════════════════════════════════════════════════════════════════

    public async Task<LoyaltyRedemptionDto> RedeemAsync(RedeemPointsDto input)
    {
        Check.NotNull(input, nameof(input));

        // Thiếu header ⇒ `0006` (BR-013) — KHÔNG tự sinh khoá thay bên gọi (sinh mới mỗi lần gọi = mất idempotency, BR-012).
        var khoaHeader = _khoaHttp.LayIdempotencyKey()?.Trim();
        if (string.IsNullOrWhiteSpace(khoaHeader))
        {
            throw new BusinessException(LoyaltyErrorCodes.MissingIdempotencyKey);
        }

        KiemTraDauVaoRedeem(input);

        var ketQua = await _guard.ThucThiAsync(
            IdempotencyKey.Cua("loyalty:redeem", khoaHeader),
            JsonSerializer.Serialize(input),
            async _ => JsonSerializer.Serialize(await RedeemTrongGiaoDichAsync(input, khoaHeader)));

        if (ketQua.LaLoi)
        {
            // `XungDotPayload` ⇒ `Messaging:0001` (409); `DangXuLy` ⇒ `Messaging:0002` (409) — mã do guard trả (arch §3.6).
            throw string.IsNullOrEmpty(ketQua.ErrorCode)
                ? new InvalidOperationException($"IIdempotencyGuard trả {ketQua.Kind} mà không có mã lỗi.")
                : new BusinessException(ketQua.ErrorCode).WithData("idempotencyKey", khoaHeader);
        }

        var dto = JsonSerializer.Deserialize<LoyaltyRedemptionDto>(
                      ketQua.Result ?? throw new InvalidOperationException($"IIdempotencyGuard trả {ketQua.Kind} mà không có kết quả."))
                  ?? throw new InvalidOperationException("Kết quả `redeem` đã lưu không đọc được.");

        if (ketQua.LaPhatLai)
        {
            // Phát lại: trả TRẠNG THÁI HIỆN TẠI của lô (đã có thể `Voided` sau lần đầu), không phải ảnh chụp cũ.
            var hienTai = await _redemptions.FindAsync(dto.Id);
            return hienTai?.ToDto() ?? dto;
        }

        return dto;
    }

    private static void KiemTraDauVaoRedeem(RedeemPointsDto input)
    {
        if (input.CustomerId == Guid.Empty || input.OrderId == Guid.Empty)
        {
            throw new BusinessException(LoyaltyErrorCodes.MissingReference)
                .WithData("customerId", input.CustomerId)
                .WithData("orderId", input.OrderId);
        }

        // Tiền tệ: chỉ VND, khác ⇒ NÉM (T2 — không tự quy đổi). `amount` là ĐIỂM (`D-500`), không phải tiền.
        if (!string.Equals(input.Currency, Currency.Vnd.Code, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessException(MoneyErrorCodes.CurrencyMismatch)
                .WithData("expected", Currency.Vnd.Code)
                .WithData("actual", input.Currency);
        }

        // Điểm lưu `numeric(18,2)`: phải là bội của 0,01 (không làm tròn ngầm), `> 0`.
        if (input.Amount <= 0m || LoyaltyPointsCalculator.Floor2(input.Amount) < input.Amount)
        {
            throw new BusinessException(LoyaltyErrorCodes.InvalidRedeemAmount).WithData("amount", input.Amount);
        }
    }

    private async Task<LoyaltyRedemptionDto> RedeemTrongGiaoDichAsync(RedeemPointsDto input, string khoaIdempotency)
    {
        var customerId = input.CustomerId;
        var amount = input.Amount;
        var luc = _clock.Now.ToUniversalTime();

        try
        {
            using var uow = _uowManager.Begin(requiresNew: true, isTransactional: true);

            // ── 0. Khoá `Redeem` LẤY TRƯỚC mọi lần đọc `Customer` (DEFECT-1), giữ tới hết UoW (nhả sau commit/rollback). ──────────
            await _locks.GiuDenHetUowAsync(
                LoyaltyConsts.LockKeys.Redeem(_tenant.Id, customerId),
                LoyaltyConsts.LockKeys.Timings.RedeemWait);

            // ── 0b. LƯỚI 1 (`D-503` Q1): `orderId` ĐÃ có lô tiêu — MỌI trạng thái, kể cả `Voided` — ⇒ `0010`, TRƯỚC mọi đọc/ghi khác. ─────
            //        Không lọc theo khách (đơn thuộc một khách; unique `(TenantId, OrderId)` cũng không theo khách). Muốn tiêu lại sau khi
            //        `void` ⇒ bên gọi dùng `OrderId` MỚI (`D-164` (2)). Phát lại cùng `Idempotency-Key` trong TTL không tới đây (guard trả kết quả cũ).
            var loCuCungDon = await _redemptions.FindAsync(r => r.OrderId == input.OrderId);
            if (loCuCungDon is not null)
            {
                throw new BusinessException(LoyaltyErrorCodes.InvalidRedemptionTransition)
                    .WithData("from", loCuCungDon.Status.ToString())
                    .WithData("to", nameof(LoyaltyRedemptionStatus.Applied))
                    .WithData("orderId", input.OrderId);
            }

            // ── 1. Khách + tài khoản phải tồn tại (không tạo tài khoản mồ côi ở đường tiêu); `Suspended`/`Closed` ⇒ `0009`. ────────
            var khach = await _khach.TimTheoIdAsync(customerId)
                ?? throw new BusinessException(LoyaltyErrorCodes.AccountNotFound).WithData("customerId", customerId);
            var diemTruoc = khach.Points;

            var taiKhoan = await _taiKhoan.FindAsync(a => a.CustomerId == customerId)
                ?? throw new BusinessException(LoyaltyErrorCodes.AccountNotFound).WithData("customerId", customerId);
            taiKhoan.EnsureCanTransact();

            // ── 2. Rule hiệu lực (không có ⇒ `0002`, fail-closed) rồi FIFO lô CHƯA hết hạn (vượt khả dụng ⇒ `0001`, 0 đổi lô). ───────
            var rule = await LoyaltyRuleLookup.TimAsync(_rules, luc);
            var lots = await _lots.GetListAsync(l => l.AccountId == taiKhoan.Id && l.RemainingAmount > 0m);
            var phanBo = LoyaltyLotAllocator.AllocateRedeem(lots, amount, luc);

            var redemption = LoyaltyRedemption.Begin(
                _guid.Create(), taiKhoan, amount, khoaIdempotency, input.OrderId, retailBillId: null, nowUtc: luc);
            var tieuLo = phanBo
                .Select(p => new LoyaltyPointConsumption(_guid.Create(), taiKhoan.TenantId, redemption.Id, p.LotId, p.Amount))
                .ToList();
            var idLoBiGiam = phanBo.Select(p => p.LotId).ToHashSet();
            var loBiGiam = lots.Where(l => idLoBiGiam.Contains(l.Id)).ToList();

            // ── 3. SỔ KHÁCH — ĐÚNG 1 LẦN (`Customers:0018` nếu `Points` < amount: sổ lệch từ trước ⇒ rollback). ─────────────────────
            await _soKhach.GhiNhanBanHangAsync(
                customerId, tienHang: 0m, diemTich: 0m, diemSuDung: amount, noTang: 0m,
                nguon: $"LOY-REDEEM:{LoyaltyConsts.ReferenceTypes.IdOf(redemption.Id)}");

            // ── 4. Đọc lại `Points`; lệch kỳ vọng ⇒ `0014`. ────────────────────────────────────────────────────────────────────────
            var diemSau = await LoyaltyWriteSupport.DocDiemSauGhiAsync(_khach, customerId);
            LoyaltyPointLedgerEntry.EnsureBalanceMatches(LoyaltyWriteSupport.LamTron(diemTruoc - amount), diemSau);

            // ── 5. Ghi phía điểm: lô tiêu `Pending → Applied` + Consumption + giảm lô + bút toán `Redeem` (−amount). ──────────────────
            redemption.MarkApplied(diemSau, luc);
            await _redemptions.InsertAsync(redemption);
            await _consumptions.InsertManyAsync(tieuLo);
            await _lots.UpdateManyAsync(loBiGiam);
            var butToan = LoyaltyPointLedgerEntry.Create(
                _guid.Create(), taiKhoan.TenantId, taiKhoan.Id, customerId,
                LoyaltyLedgerEntryType.Redeem, -amount, diemSau,
                LoyaltyConsts.ReferenceTypes.Redemption, LoyaltyConsts.ReferenceTypes.IdOf(redemption.Id), rule.Id, luc);
            await _entries.InsertAsync(butToan);

            // Ghi MỘT lần ngay đây để `AbpDbConcurrencyException`/ràng buộc nổ **trong** try (⇒ `0005`), không chờ commit.
            await uow.SaveChangesAsync();

            // ③b: ETO thông báo (outbox cùng transaction, KHÔNG ném — E1) + metric `loyalty_points_redeemed_total{applied}` (sau commit).
            if (_telemetry is not null)
            {
                await _telemetry.PhatDaTieuAsync(butToan, redemption.Id, input.OrderId);
                _telemetry.TieuDiemThanhCong();
            }

            await uow.CompleteAsync();

            _logger.LogInformation(
                "ĐIỂM THƯỞNG: REDEEM HTTP · khách {KhachId} · đơn {OrderId} · tiêu {Amount} · điểm {DiemTruoc}→{DiemSau} · {Lo} lô. [LOY-REDEEM]",
                customerId, input.OrderId, amount, diemTruoc, diemSau, tieuLo.Count);

            return redemption.ToDto();
        }
        catch (BusinessException ex) when (LoyaltyTelemetry.LaLoiTieuDiem(ex))
        {
            // Thiếu điểm `0001` / `Customers:0018` (lưới an toàn): đếm metric + `Critical` rồi NÉM TIẾP nguyên mã lỗi (không đổi hành vi).
            _telemetry?.TieuDiemBiTuChoi(ex, customerId);
            throw;
        }
        catch (Exception ex) when (LoyaltyViPhamRangBuoc.LaTrungTheoTen(ex, LoyaltyConsts.IndexNames.UxRedemptionOrder))
        {
            // LƯỚI 2 (`D-503` Q1): hai KHÁCH khác nhau cùng `orderId` đua (khoá `Redeem` theo khách không chặn) ⇒ `23505` của
            // `UX_LoyRedemptions_TenantId_OrderId` nổ ở `SaveChanges` ⇒ UoW đã hỏng, KHÔNG đọc lại để lấy `from` ⇒ cùng mã `0010`, 0 ghi.
            throw new BusinessException(LoyaltyErrorCodes.InvalidRedemptionTransition, innerException: ex)
                .WithData("to", nameof(LoyaltyRedemptionStatus.Applied))
                .WithData("orderId", input.OrderId);
        }
        catch (Exception ex) when (ViPhamRangBuocDb.LaXungDotDuLieu(ex))
        {
            throw LoyaltyWriteSupport.XungDot(ex, customerId);
        }
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════
    // POST …/{id}/void (route ABP `POST /api/app/loyalty/{id}/void`; KHÔNG có ở v1)
    // ══════════════════════════════════════════════════════════════════════════════════════════════

    public async Task<LoyaltyRedemptionDto> VoidAsync(Guid id, VoidRedeemDto input)
    {
        Check.NotNull(input, nameof(input));

        // Lý do bắt buộc (`Void`/`OrphanReconcile`, SRS §3 hàng 4) — thiếu ⇒ `0008`; kiểm TRƯỚC khi lấy khoá.
        var lyDo = input.Reason?.Trim();
        if (id == Guid.Empty || string.IsNullOrWhiteSpace(lyDo))
        {
            throw new BusinessException(LoyaltyErrorCodes.MissingReference)
                .WithData("redemptionId", id)
                .WithData("field", nameof(input.Reason));
        }

        var luc = _clock.Now.ToUniversalTime();
        var customerId = Guid.Empty;

        try
        {
            using var uow = _uowManager.Begin(requiresNew: true, isTransactional: true);

            // Khách của lô — đọc **chiếu một cột** (không theo dõi thực thể) để có tên khoá; thực thể thật đọc LẠI sau khi có khoá.
            var truyVan = await _redemptions.GetQueryableAsync();
            customerId = await _thucThi.FirstOrDefaultAsync(truyVan.Where(r => r.Id == id).Select(r => (Guid?)r.CustomerId))
                ?? throw new BusinessException(LoyaltyErrorCodes.MissingReference)
                    .WithData("redemptionId", id)
                    .WithData("lyDo", "Không có lô tiêu điểm này.");

            // Khoá `Redeem` (cùng thứ tự với A2/A3) rồi khoá nghiệp vụ `Void` — TRƯỚC mọi lần đọc khách/lô/bút toán (DEFECT-1).
            await _locks.GiuDenHetUowAsync(
                LoyaltyConsts.LockKeys.Redeem(_tenant.Id, customerId),
                LoyaltyConsts.LockKeys.Timings.RedeemWait);
            await _locks.GiuDenHetUowAsync(
                LoyaltyConsts.LockKeys.Void(_tenant.Id, customerId, id),
                LoyaltyConsts.LockKeys.Timings.DefaultWait);

            var redemption = await _redemptions.FindAsync(id)
                ?? throw new BusinessException(LoyaltyErrorCodes.MissingReference).WithData("redemptionId", id);

            var khach = await _khach.TimTheoIdAsync(customerId)
                ?? throw new BusinessException(LoyaltyErrorCodes.MissingReference)
                    .WithData("customerId", customerId)
                    .WithData("lyDo", "Khách không tồn tại ⇒ không hoàn được điểm.");
            var diemTruoc = khach.Points;

            // `Applied → Voided`; `Voided`/`Rejected`/`Pending` ⇒ NÉM `0010` (B4) — TRƯỚC mọi ghi.
            redemption.MarkVoided(lyDo, luc);
            var daTieu = redemption.Amount;
            var tieuLo = await _consumptions.GetListAsync(c => c.RedemptionId == redemption.Id);

            // SỔ KHÁCH — ĐÚNG 1 LẦN: hoàn điểm đã tiêu (`diemSuDung = amount`); `DiemDaDao` là số RÒNG (= −amount).
            var ketQua = await _soKhach.DaoBanHangCoKetQuaAsync(
                             customerId, tienHang: 0m, diemTich: 0m, diemSuDung: daTieu, noGiam: 0m,
                             nguon: $"LOY-VOID:{LoyaltyConsts.ReferenceTypes.IdOf(redemption.Id)}")
                         ?? throw new InvalidOperationException("Sổ khách trả null cho khách có Id — hợp đồng ICustomerLedger bị vi phạm.");

            var diemSau = await LoyaltyWriteSupport.DocDiemSauGhiAsync(_khach, customerId);
            LoyaltyPointLedgerEntry.EnsureBalanceMatches(LoyaltyWriteSupport.LamTron(diemTruoc - ketQua.DiemDaDao), diemSau);

            // Hoàn lô về **đúng lô đã tiêu** (giữ `ExpiresAtUtc` gốc, `BR-016`) + bút toán `VoidRedeem` (+amount).
            var lots = await _lots.GetListAsync(l => l.AccountId == redemption.AccountId);
            LoyaltyLotAllocator.RestoreRedeem(lots, tieuLo);
            var idLoBiDoi = tieuLo.Select(c => c.CreditLotId).ToHashSet();

            await _redemptions.UpdateAsync(redemption);
            await _lots.UpdateManyAsync(lots.Where(l => idLoBiDoi.Contains(l.Id)).ToList());
            var butToanVoid = LoyaltyPointLedgerEntry.Create(
                _guid.Create(), redemption.TenantId, redemption.AccountId, customerId,
                LoyaltyLedgerEntryType.VoidRedeem, daTieu, diemSau,
                LoyaltyConsts.ReferenceTypes.Redemption, LoyaltyConsts.ReferenceTypes.IdOf(redemption.Id), null, luc, note: lyDo);
            await _entries.InsertAsync(butToanVoid);

            await uow.SaveChangesAsync();

            // ③b: `LoyaltyPointsReversedEto` (VoidRedeem) — outbox cùng transaction, KHÔNG ném (E1).
            if (_telemetry is not null)
            {
                await _telemetry.PhatDaDaoAsync(butToanVoid, redemption.OrderId, redemption.Id);
            }

            await uow.CompleteAsync();

            _logger.LogInformation(
                "ĐIỂM THƯỞNG: VOID HTTP · lô {RedemptionId} · khách {KhachId} · hoàn {DaTieu} · điểm {DiemTruoc}→{DiemSau} · lý do {LyDo}. [LOY-VOID]",
                redemption.Id, customerId, daTieu, diemTruoc, diemSau, lyDo);

            return redemption.ToDto();
        }
        catch (Exception ex) when (ViPhamRangBuocDb.LaXungDotDuLieu(ex))
        {
            throw LoyaltyWriteSupport.XungDot(ex, customerId).WithData("redemptionId", id);
        }
    }
}
