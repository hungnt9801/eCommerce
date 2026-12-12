using System.Globalization;
using System.Text.Json;
using eCommerce.Customers;
using eCommerce.Kernel.Data;
using eCommerce.Messaging.Idempotency;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Uow;
using Volo.Abp.Users;

namespace eCommerce.Loyalty;

/// <summary>
/// **ĐIỀU CHỈNH ĐIỂM CÓ DUYỆT: `adjust` · `approve` · `reject`** (`LOY-001` §3 bảng guard `LoyaltyAdjustmentRequest`, §6.1; `LOY-001-arch` §3.4/§5.3; `D-114` P1, `D-494`).
/// 🔒 KHÔNG phải app service (không route); `LoyaltyAppService` ủy quyền + giữ `[Authorize]`/`virtual`.
///
/// <list type="bullet">
/// <item>**`adjust`**: `reason` + `ticketId` bắt buộc (`0017`); chống trùng `LoyaltyAdjustment:{t}:{c}:{ticketId}` qua <see cref="IIdempotencyGuard"/> (cùng ticket khác nội dung ⇒ `Messaging:0001`).
/// Setting `Loyalty:AdjustApprovalThreshold` **trống** ⇒ **luôn** `PendingApproval` (fail-closed); `|amount| &lt;= ngưỡng` ⇒ `Applied` ngay + ghi bút toán trong cùng giao dịch.</item>
/// <item>**`approve`**: `PendingApproval → Approved → Applied` trong **một** UoW `requiresNew`, khoá `Redeem` (mọi đường đổi điểm/lô cùng khoá) → ghi **đúng một** `Adjust`.
/// `+`: `GhiNhanBanHangAsync(diemTich = amount)` + 1 lô. `−`: `DaoBanHangCoKetQuaAsync(diemTich = |amount|)` ⇒ `AmountDelta = −DiemDaDao` (số **thực** sau kẹp) + giảm lô;
/// **`DiemDaDao = 0` ⇒ KHÔNG ghi `Adjust`** (giữ `CHECK Adjust &lt;&gt; 0`), vẫn `Applied` + log `Warning`, **không ném** (`D-494`, arch §5.3).</item>
/// <item>**`reject`**: `PendingApproval → Rejected` (cuối). Không đụng điểm ⇒ không khoá.</item>
/// </list>
/// Sai trạng thái ⇒ `0016` (máy trạng thái NÉM — B4). Người duyệt ≠ người tạo khi Setting `AdjustApprovalRequireDifferentUser` bật.
/// </summary>
[RemoteService(IsEnabled = false)]
public class LoyaltyAdjustmentWriter : ITransientDependency
{
    private readonly IRepository<LoyaltyAdjustmentRequest, Guid> _requests;
    private readonly IRepository<LoyaltyAccount, Guid> _taiKhoan;
    private readonly IRepository<LoyaltyProgramRule, Guid> _rules;
    private readonly IRepository<LoyaltyPointCreditLot, Guid> _lots;
    private readonly IRepository<LoyaltyPointLedgerEntry, Guid> _entries;
    private readonly LoyaltyAccountResolver _resolver;
    private readonly LoyaltyUowLockHolder _locks;
    private readonly ICustomerLedger _soKhach;
    private readonly ICustomerDirectory _khach;
    private readonly IUnitOfWorkManager _uowManager;
    private readonly IGuidGenerator _guid;
    private readonly ICurrentTenant _tenant;
    private readonly ICurrentUser _nguoiDung;
    private readonly ISettingProvider _caiDat;
    private readonly IClock _clock;
    private readonly IAsyncQueryableExecuter _thucThi;
    private readonly IIdempotencyGuard _guard;
    private readonly ILogger<LoyaltyAdjustmentWriter> _logger;
    private readonly LoyaltyTelemetry? _telemetry;

    public LoyaltyAdjustmentWriter(
        IRepository<LoyaltyAdjustmentRequest, Guid> requests,
        IRepository<LoyaltyAccount, Guid> taiKhoan,
        IRepository<LoyaltyProgramRule, Guid> rules,
        IRepository<LoyaltyPointCreditLot, Guid> lots,
        IRepository<LoyaltyPointLedgerEntry, Guid> entries,
        LoyaltyAccountResolver resolver,
        LoyaltyUowLockHolder locks,
        ICustomerLedger soKhach,
        ICustomerDirectory khach,
        IUnitOfWorkManager uowManager,
        IGuidGenerator guid,
        ICurrentTenant tenant,
        ICurrentUser nguoiDung,
        ISettingProvider caiDat,
        IClock clock,
        IAsyncQueryableExecuter thucThi,
        IIdempotencyGuard guard,
        ILogger<LoyaltyAdjustmentWriter> logger,
        LoyaltyTelemetry? telemetry = null)
    {
        _requests = requests;
        _taiKhoan = taiKhoan;
        _rules = rules;
        _lots = lots;
        _entries = entries;
        _resolver = resolver;
        _locks = locks;
        _soKhach = soKhach;
        _khach = khach;
        _uowManager = uowManager;
        _guid = guid;
        _tenant = tenant;
        _nguoiDung = nguoiDung;
        _caiDat = caiDat;
        _clock = clock;
        _thucThi = thucThi;
        _guard = guard;
        _logger = logger;
        _telemetry = telemetry;
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════
    // POST adjust
    // ══════════════════════════════════════════════════════════════════════════════════════════════

    public async Task<LoyaltyAdjustmentRequestDto> AdjustAsync(AdjustPointsDto input)
    {
        Check.NotNull(input, nameof(input));

        // Fail-closed: thiếu lý do/mã phiếu ⇒ `0017` TRƯỚC mọi thứ (không có ticket thì không idempotent được — SRS §7.3).
        var lyDo = input.Reason?.Trim();
        var ticketId = input.TicketId?.Trim();
        if (string.IsNullOrWhiteSpace(lyDo) || string.IsNullOrWhiteSpace(ticketId))
        {
            throw new BusinessException(LoyaltyErrorCodes.AdjustmentMissingReason).WithData("customerId", input.CustomerId);
        }

        if (input.CustomerId == Guid.Empty)
        {
            throw new BusinessException(LoyaltyErrorCodes.MissingReference).WithData("field", nameof(input.CustomerId));
        }

        // `amount <> 0` (CHECK `Adjust <> 0`) và bội của 0,01 (`numeric(18,2)`); sai ⇒ `0003` (400), không để domain ném `0013` (500).
        var doLon = Math.Abs(input.Amount);
        if (doLon <= 0m || LoyaltyPointsCalculator.Floor2(doLon) < doLon)
        {
            throw new BusinessException(LoyaltyErrorCodes.InvalidRedeemAmount).WithData("amount", input.Amount);
        }

        var nguoiTao = NguoiDungHienTai();

        // Khoá `LoyaltyAdjustment:{tenantId}:{customerId}:{ticketId}` (SRS §7.3): scope `LoyaltyAdjustment` + giá trị `{t}:{c}:{ticketId}`.
        var khoaIdem = IdempotencyKey.Cua(
            "LoyaltyAdjustment", $"{_tenant.Id?.ToString() ?? "host"}:{input.CustomerId}:{ticketId}");

        var ketQua = await _guard.ThucThiAsync(
            khoaIdem,
            JsonSerializer.Serialize(input),
            async _ => JsonSerializer.Serialize(await TaoYeuCauTrongGiaoDichAsync(input, lyDo, ticketId, nguoiTao)));

        if (ketQua.LaLoi)
        {
            throw string.IsNullOrEmpty(ketQua.ErrorCode)
                ? new InvalidOperationException($"IIdempotencyGuard trả {ketQua.Kind} mà không có mã lỗi.")
                : new BusinessException(ketQua.ErrorCode).WithData("idempotencyKey", khoaIdem.ToString());
        }

        var dto = JsonSerializer.Deserialize<LoyaltyAdjustmentRequestDto>(
                      ketQua.Result ?? throw new InvalidOperationException($"IIdempotencyGuard trả {ketQua.Kind} mà không có kết quả."))
                  ?? throw new InvalidOperationException("Kết quả `adjust` đã lưu không đọc được.");

        if (ketQua.LaPhatLai)
        {
            // Phát lại cùng ticket + cùng nội dung: trả TRẠNG THÁI HIỆN TẠI của yêu cầu (có thể đã `Applied`/`Rejected`).
            var hienTai = await _requests.FindAsync(dto.Id);
            return hienTai?.ToDto() ?? dto;
        }

        return dto;
    }

    private async Task<LoyaltyAdjustmentRequestDto> TaoYeuCauTrongGiaoDichAsync(
        AdjustPointsDto input, string lyDo, string ticketId, Guid nguoiTao)
    {
        var customerId = input.CustomerId;
        var luc = _clock.Now.ToUniversalTime();

        try
        {
            using var uow = _uowManager.Begin(requiresNew: true, isTransactional: true);

            // Ngưỡng TRỐNG ⇒ luôn chờ duyệt. Biết trước có tự áp hay không để lấy khoá `Redeem` TRƯỚC mọi lần đọc khách (DEFECT-1).
            var nguong = await DocNguongAsync();
            var tuDong = nguong is { } n && Math.Abs(input.Amount) <= n;
            if (tuDong)
            {
                await GiuKhoaRedeemAsync(customerId);
            }

            var khach = await _khach.TimTheoIdAsync(customerId)
                ?? throw new BusinessException(LoyaltyErrorCodes.AccountNotFound).WithData("customerId", customerId);

            var taiKhoan = await _resolver.LayHoacTaoAsync(customerId);
            taiKhoan.EnsureCanTransact();

            var yeuCau = LoyaltyAdjustmentRequest.Create(
                _guid.Create(), taiKhoan, input.Amount, lyDo, ticketId, nguoiTao, nguong, luc);
            await _requests.InsertAsync(yeuCau);

            ButToanDaGhi ghi = default;
            if (yeuCau.Status == LoyaltyAdjustmentStatus.Applied)
            {
                // `|amount| <= ngưỡng` (ngưỡng có cấu hình) ⇒ `Applied` ngay: ghi bút toán trong CÙNG giao dịch.
                ghi = await GhiButToanAsync(yeuCau, taiKhoan, khach.Points, luc);
            }

            await uow.SaveChangesAsync();
            await PhatThongBaoAsync(ghi);
            await uow.CompleteAsync();

            _logger.LogInformation(
                "ĐIỂM THƯỞNG: ĐIỀU CHỈNH · yêu cầu {Id} · khách {KhachId} · {Amount} · phiếu {TicketId} · {TrangThai}. [LOY-ADJUST-TAO]",
                yeuCau.Id, customerId, input.Amount, ticketId, yeuCau.Status);

            return yeuCau.ToDto();
        }
        catch (Exception ex) when (LoyaltyViPhamRangBuoc.LaTrungTheoTen(ex, LoyaltyConsts.IndexNames.UxAdjustmentTicket))
        {
            // LƯỚI DB KHÔNG HẠN (`D-503` Q2): ticket đã có yêu cầu (bản ghi guard hết hạn/mất, hoặc 2 request song song). UoW trên đã hỏng/dispose ⇒
            // mở UoW MỚI chỉ đọc yêu cầu theo `(CustomerId, TicketId)` rồi so nội dung.
            return await TraYeuCauCuHoacXungDotAsync(input, lyDo, ticketId, ex);
        }
        catch (Exception ex) when (ViPhamRangBuocDb.LaXungDotDuLieu(ex))
        {
            throw LoyaltyWriteSupport.XungDot(ex, customerId);
        }
    }

    /// <summary>
    /// Nhánh `23505` của unique ticket: **cùng nội dung** (`Amount` bằng `decimal.Compare`, `Reason` sau `Trim` bằng `Ordinal`) ⇒ trả yêu cầu cũ (0 bút toán mới);
    /// **khác** ⇒ <see cref="LoyaltyConsts.MaXungDotPayloadMessaging"/> (`Messaging:0001`, 409 — mã ngoài guard, `D-504`). Không đọc thấy yêu cầu (đã bị xoá mềm
    /// giữa chừng) ⇒ `0005` để bên gọi thử lại — **không** nuốt lỗi.
    /// </summary>
    private async Task<LoyaltyAdjustmentRequestDto> TraYeuCauCuHoacXungDotAsync(
        AdjustPointsDto input, string lyDo, string ticketId, Exception goc)
    {
        LoyaltyAdjustmentRequest? cu;
        using (var uow = _uowManager.Begin(requiresNew: true, isTransactional: false))
        {
            cu = await _requests.FirstOrDefaultAsync(r => r.CustomerId == input.CustomerId && r.TicketId == ticketId);
            await uow.CompleteAsync();
        }

        if (cu is null)
        {
            throw LoyaltyWriteSupport.XungDot(goc, input.CustomerId);
        }

        var cungNoiDung = decimal.Compare(cu.Amount, input.Amount) == 0
                          && string.Equals(cu.Reason.Trim(), lyDo, StringComparison.Ordinal);
        if (!cungNoiDung)
        {
            throw new BusinessException(LoyaltyConsts.MaXungDotPayloadMessaging)
                .WithData("ticketId", ticketId)
                .WithData("customerId", input.CustomerId);
        }

        return cu.ToDto();
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════
    // POST adjustments/{id}/approve
    // ══════════════════════════════════════════════════════════════════════════════════════════════

    public async Task<LoyaltyAdjustmentRequestDto> ApproveAsync(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new BusinessException(LoyaltyErrorCodes.MissingReference).WithData("adjustmentId", id);
        }

        var nguoiDuyet = NguoiDungHienTai();
        var luc = _clock.Now.ToUniversalTime();
        var customerId = Guid.Empty;

        try
        {
            using var uow = _uowManager.Begin(requiresNew: true, isTransactional: true);

            // Khách của yêu cầu — chiếu một cột (không theo dõi thực thể) để có tên khoá; thực thể đọc LẠI sau khi có khoá.
            var truyVan = await _requests.GetQueryableAsync();
            customerId = await _thucThi.FirstOrDefaultAsync(truyVan.Where(a => a.Id == id).Select(a => (Guid?)a.CustomerId))
                ?? throw new BusinessException(LoyaltyErrorCodes.MissingReference)
                    .WithData("adjustmentId", id)
                    .WithData("lyDo", "Không có yêu cầu điều chỉnh này.");

            await GiuKhoaRedeemAsync(customerId);

            var yeuCau = await _requests.FindAsync(id)
                ?? throw new BusinessException(LoyaltyErrorCodes.MissingReference).WithData("adjustmentId", id);

            var khach = await _khach.TimTheoIdAsync(customerId)
                ?? throw new BusinessException(LoyaltyErrorCodes.AccountNotFound).WithData("customerId", customerId);

            // `PendingApproval → Approved` (≠ ⇒ `0016`; người duyệt = người tạo khi Setting bật ⇒ `0016`) rồi `Approved → Applied` SAU khi ghi bút toán.
            var canNguoiKhac = await _caiDat.IsTrueAsync(LoyaltySettingNames.AdjustApprovalRequireDifferentUser);
            yeuCau.Approve(nguoiDuyet, canNguoiKhac, luc);

            var taiKhoan = await _taiKhoan.FindAsync(yeuCau.AccountId)
                ?? throw new BusinessException(LoyaltyErrorCodes.AccountNotFound).WithData("customerId", customerId);
            taiKhoan.EnsureCanTransact();

            var ghi = await GhiButToanAsync(yeuCau, taiKhoan, khach.Points, luc);

            yeuCau.MarkApplied(luc);
            await _requests.UpdateAsync(yeuCau);

            await uow.SaveChangesAsync();
            await PhatThongBaoAsync(ghi);
            await uow.CompleteAsync();

            _logger.LogInformation(
                "ĐIỂM THƯỞNG: DUYỆT ĐIỀU CHỈNH · yêu cầu {Id} · khách {KhachId} · {Amount} · người duyệt {NguoiDuyet}. [LOY-ADJUST-DUYET]",
                yeuCau.Id, customerId, yeuCau.Amount, nguoiDuyet);

            return yeuCau.ToDto();
        }
        catch (Exception ex) when (ViPhamRangBuocDb.LaXungDotDuLieu(ex))
        {
            throw LoyaltyWriteSupport.XungDot(ex, customerId).WithData("adjustmentId", id);
        }
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════
    // POST adjustments/{id}/reject
    // ══════════════════════════════════════════════════════════════════════════════════════════════

    public async Task<LoyaltyAdjustmentRequestDto> RejectAsync(Guid id, RejectAdjustmentDto input)
    {
        Check.NotNull(input, nameof(input));

        var lyDo = input.Reason?.Trim();
        if (string.IsNullOrWhiteSpace(lyDo))
        {
            throw new BusinessException(LoyaltyErrorCodes.AdjustmentMissingReason).WithData("adjustmentId", id);
        }

        if (id == Guid.Empty)
        {
            throw new BusinessException(LoyaltyErrorCodes.MissingReference).WithData("adjustmentId", id);
        }

        var nguoiDuyet = NguoiDungHienTai();
        var yeuCau = await _requests.FindAsync(id)
            ?? throw new BusinessException(LoyaltyErrorCodes.MissingReference)
                .WithData("adjustmentId", id)
                .WithData("lyDo", "Không có yêu cầu điều chỉnh này.");

        var canNguoiKhac = await _caiDat.IsTrueAsync(LoyaltySettingNames.AdjustApprovalRequireDifferentUser);
        yeuCau.Reject(nguoiDuyet, canNguoiKhac, _clock.Now.ToUniversalTime());
        await _requests.UpdateAsync(yeuCau);

        try
        {
            // Ghi ngay để xung đột đồng thời (ConcurrencyStamp — hai người cùng duyệt/từ chối) nổ **trong** try ⇒ `0005`.
            if (_uowManager.Current is { } uow)
            {
                await uow.SaveChangesAsync();
            }
        }
        catch (Exception ex) when (ViPhamRangBuocDb.LaXungDotDuLieu(ex))
        {
            throw LoyaltyWriteSupport.XungDot(ex, yeuCau.CustomerId).WithData("adjustmentId", id);
        }

        // `LoyAdjustmentRequests` chưa có cột lý do từ chối (không đổi schema ở lượt này) ⇒ lý do vào log + audit log của Host.
        _logger.LogInformation(
            "ĐIỂM THƯỞNG: TỪ CHỐI ĐIỀU CHỈNH · yêu cầu {Id} · khách {KhachId} · người duyệt {NguoiDuyet} · lý do {LyDo}. [LOY-ADJUST-TUCHOI]",
            yeuCau.Id, yeuCau.CustomerId, nguoiDuyet, lyDo);

        return yeuCau.ToDto();
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════
    // Ghi bút toán `Adjust` (dùng chung `adjust` tự áp + `approve`) — khoá `Redeem` ĐÃ giữ bởi người gọi
    // ══════════════════════════════════════════════════════════════════════════════════════════════

    /// <summary>Bút toán `Adjust` vừa dựng (null = không ghi) + hạn lô vừa tạo (chỉ `+`) — để phát ETO **sau** `SaveChanges` (`AggregateVersion` đúng).</summary>
    private readonly record struct ButToanDaGhi(LoyaltyPointLedgerEntry? Entry, DateTime? HanLoUtc);

    private async Task<ButToanDaGhi> GhiButToanAsync(LoyaltyAdjustmentRequest yeuCau, LoyaltyAccount taiKhoan, decimal diemTruoc, DateTime luc)
    {
        var customerId = yeuCau.CustomerId;
        var amount = yeuCau.Amount;
        var nguon = $"LOY-ADJUST:{LoyaltyConsts.ReferenceTypes.IdOf(yeuCau.Id)}";

        if (amount > 0m)
        {
            // `+`: rule hiệu lực quyết hạn lô (`ComputeExpiry`) và `RuleId` của bút toán — không có ⇒ `0002` (fail-closed).
            var rule = await LoyaltyRuleLookup.TimAsync(_rules, luc);

            await _soKhach.GhiNhanBanHangAsync(customerId, tienHang: 0m, diemTich: amount, diemSuDung: 0m, noTang: 0m, nguon: nguon);

            var diemSau = await LoyaltyWriteSupport.DocDiemSauGhiAsync(_khach, customerId);
            LoyaltyPointLedgerEntry.EnsureBalanceMatches(LoyaltyWriteSupport.LamTron(diemTruoc + amount), diemSau);

            // `Adjust (+)` = đúng 1 bút toán + đúng 1 lô (§8.1 #4); `amount > 0` nên factory không trả null.
            var cong = LoyaltyEarningFactory.Earn(
                taiKhoan, rule, amount, diemSau,
                LoyaltyConsts.ReferenceTypes.Adjustment, LoyaltyConsts.ReferenceTypes.IdOf(yeuCau.Id),
                _guid.Create(), _guid.Create(), luc, LoyaltyLedgerEntryType.Adjust)
                ?? throw new InvalidOperationException("Cộng điểm điều chỉnh > 0 mà factory không dựng bút toán.");
            await _entries.InsertAsync(cong.Entry);
            await _lots.InsertAsync(cong.Lot);
            return new ButToanDaGhi(cong.Entry, cong.Lot.ExpiresAtUtc);
        }

        // `−`: đảo qua sổ khách (kẹp ở 0, không ném); `AmountDelta = −DiemDaDao` (số THỰC sau kẹp, không phải số danh nghĩa).
        var canTru = -amount;
        var ketQua = await _soKhach.DaoBanHangCoKetQuaAsync(
                         customerId, tienHang: 0m, diemTich: canTru, diemSuDung: 0m, noGiam: 0m, nguon: nguon)
                     ?? throw new InvalidOperationException("Sổ khách trả null cho khách có Id — hợp đồng ICustomerLedger bị vi phạm.");

        var diemSauTru = await LoyaltyWriteSupport.DocDiemSauGhiAsync(_khach, customerId);
        LoyaltyPointLedgerEntry.EnsureBalanceMatches(LoyaltyWriteSupport.LamTron(diemTruoc - ketQua.DiemDaDao), diemSauTru);

        if (ketQua.DiemDaDao <= 0m)
        {
            // `D-494`: khách đã hết điểm ⇒ KHÔNG ghi `Adjust` (giữ `CHECK Adjust <> 0`), yêu cầu vẫn `Applied`; KHÔNG ném (tránh 500 lỗi DB không mã).
            _logger.LogWarning(
                "ĐIỂM THƯỞNG: điều chỉnh âm không trừ được điểm nào — yêu cầu {Id} · khách {KhachId} · cần trừ {CanTru} (số dư khách đã 0); " +
                "0 bút toán Adjust, yêu cầu vẫn Applied. [LOY-ADJUST-KEP0]",
                yeuCau.Id, customerId, canTru);
            return default;
        }

        if (ketQua.DiemDaDao < canTru)
        {
            _logger.LogWarning(
                "ĐIỂM THƯỞNG: điều chỉnh âm chỉ trừ được {DaDao}/{CanTru} điểm (số dư khách chạm 0) — yêu cầu {Id} · khách {KhachId}. [LOY-ADJUST-KEP]",
                ketQua.DiemDaDao, canTru, yeuCau.Id, customerId);
        }

        // Giảm lô đúng `DiemDaDao`: lô không hạn xếp cuối, lô đã hết hạn chưa quét vẫn bị lấy (đảo ≠ tiêu, BR-006); thiếu ⇒ về 0, KHÔNG ném.
        var lots = await _lots.GetListAsync(l => l.AccountId == taiKhoan.Id);
        var giam = LoyaltyLotAllocator.ReduceForReversal(lots, ketQua.DiemDaDao, originEarnEntryId: null);
        if (giam.Shortfall > 0m)
        {
            _logger.LogCritical(
                "ĐIỂM THƯỞNG: Σ lô còn lại < số điểm điều chỉnh âm — yêu cầu {Id} · khách {KhachId} · cần {Can} · giảm được {Giam} · thiếu {Thieu}; " +
                "lô về 0, KHÔNG ném. Sổ lô lệch từ trước ⇒ cần đối soát. [LOY-RECON]",
                yeuCau.Id, customerId, ketQua.DiemDaDao, giam.Reduced, giam.Shortfall);
            _telemetry?.ChenhLechDoiSoat(giam.Shortfall);   // `loyalty_reconciliation_difference` (SRS §12 — "log Critical + gauge").
        }

        var idLoBiDoi = giam.Items.Select(i => i.LotId).ToHashSet();
        if (idLoBiDoi.Count > 0)
        {
            await _lots.UpdateManyAsync(lots.Where(l => idLoBiDoi.Contains(l.Id)).ToList());
        }

        var butToanTru = LoyaltyPointLedgerEntry.Create(
            _guid.Create(), taiKhoan.TenantId, taiKhoan.Id, customerId,
            LoyaltyLedgerEntryType.Adjust, -ketQua.DiemDaDao, diemSauTru,
            LoyaltyConsts.ReferenceTypes.Adjustment, LoyaltyConsts.ReferenceTypes.IdOf(yeuCau.Id), null, luc);
        await _entries.InsertAsync(butToanTru);
        return new ButToanDaGhi(butToanTru, null);
    }

    /// <summary>
    /// ③b: sau `SaveChanges` — `Adjust (+)` ⇒ `LoyaltyPointsEarnedEto` + `loyalty_points_earned_total{channel=adjust}`; `Adjust (−)` ⇒ `LoyaltyPointsReversedEto`.
    /// Không bút toán (điều chỉnh âm khi khách hết điểm — `D-494`) ⇒ không phát gì. KHÔNG ném (E1).
    /// </summary>
    private async Task PhatThongBaoAsync(ButToanDaGhi ghi)
    {
        if (_telemetry is null || ghi.Entry is not { } entry)
        {
            return;
        }

        if (entry.AmountDelta > 0m)
        {
            await _telemetry.PhatDaCongAsync(entry, null, ghi.HanLoUtc);
            _telemetry.DiemCong(LoyaltyTelemetry.KenhDieuChinh);
        }
        else
        {
            await _telemetry.PhatDaDaoAsync(entry, null, null);
        }
    }

    // ── Helpers ─────────────────────────────────────────────────────────────────────────────────────

    private Task GiuKhoaRedeemAsync(Guid customerId)
        => _locks.GiuDenHetUowAsync(
            LoyaltyConsts.LockKeys.Redeem(_tenant.Id, customerId),
            LoyaltyConsts.LockKeys.Timings.RedeemWait);

    /// <summary>Người dùng hiện tại (người tạo/người duyệt). Không có (token `client_credentials`) ⇒ NÉM `0008` — điều chỉnh/duyệt luôn gắn một **người**.</summary>
    private Guid NguoiDungHienTai()
        => _nguoiDung.Id
           ?? throw new BusinessException(LoyaltyErrorCodes.MissingReference).WithData("field", "currentUser");

    /// <summary>
    /// Ngưỡng tự duyệt (Setting, theo tenant). **Trống / không phải số / âm ⇒ `null`** (luôn chờ duyệt — fail-closed, `TC-40`);
    /// giá trị sai định dạng còn log `Warning` để vận hành sửa Setting.
    /// 🔒 Chỉ `AllowLeadingSign | AllowDecimalPoint` + `InvariantCulture`: `NumberStyles.Number` coi `,` là phân nhóm nghìn ⇒ "0,5" thành 5 (ngưỡng rộng gấp 10 lần, không báo lỗi — DEFECT-2c-4).
    /// </summary>
    private async Task<decimal?> DocNguongAsync()
    {
        var chuoi = await _caiDat.GetOrNullAsync(LoyaltySettingNames.AdjustApprovalThreshold);
        if (string.IsNullOrWhiteSpace(chuoi))
        {
            return null;
        }

        if (!decimal.TryParse(chuoi, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var so) || so < 0m)
        {
            _logger.LogWarning(
                "ĐIỂM THƯỞNG: Setting {Ten} = '{GiaTri}' không hợp lệ ⇒ coi như TRỐNG (mọi điều chỉnh phải duyệt). [LOY-NGUONG]",
                LoyaltySettingNames.AdjustApprovalThreshold, chuoi);
            return null;
        }

        return so;
    }
}
