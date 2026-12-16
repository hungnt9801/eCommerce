using System.Globalization;
using System.Text.Json;
using eCommerce.Sales;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.Loyalty;

/// <summary>
/// **JOB ĐỐI SOÁT LÔ TIÊU ĐIỂM MỒ CÔI** (`D-164` (3), `D-490` (1)(b), `BR-022`; `LOY-001-arch` §5.4) — phần việc của <c>LoyaltyOrphanRedemptionWorker</c>.
///
/// Lô tiêu mồ côi = Sales gọi `POST /redeem` (đã ghi nợ điểm) nhưng UoW của **đơn** thất bại và bù `void` cũng hỏng ⇒ lô `Applied` gắn `OrderId`
/// của một đơn **không bao giờ ra đời**. Job này là lưới an toàn cuối:
///
/// <list type="bullet">
/// <item>**Ứng viên**: `Applied ∧ OrderId IS NOT NULL ∧ AppliedAtUtc &lt;= now − grace ∧ OrphanCheckedAtUtc IS NULL` (grace = Setting `Loyalty:OrphanRedemptionGraceHours`, mặc định 24).</item>
/// <item>**Bằng chứng** chỉ qua <see cref="IOrderExistenceProbe"/> (`Sales.Application.Contracts`). Probe **ném** ⇒ **0 void** (fail-closed) + log `probe_failed` + dừng tenant đó.</item>
/// <item>**Auto-void TẮT mặc định** (Setting `Loyalty:OrphanAutoVoidEnabled` = `false`) ⇒ chỉ **phát hiện + báo** (log `Warning`), **0 ghi** — kể cả `OrphanCheckedAtUtc`, kể cả vết idempotency.</item>
/// <item>Auto-void **BẬT**: đơn **có** ⇒ <c>MarkOrphanChecked</c> (UoW `requiresNew` riêng, không quét lại); đơn **không có** ⇒ **đường `void` hiện có**
/// (<see cref="LoyaltyRedemptionWriter.VoidAsync"/>: UoW `requiresNew` riêng mỗi lô, khoá `Redeem` + `Void`, hoàn đúng lô, lý do `OrphanReconcile`) — không viết lại nghiệp vụ.</item>
/// <item>Khoá job `LockKeys.OrphanReconcile(t, kỳ)` **SkipIfBusy**; idempotency `LoyaltyReconcile:{t}:{kỳ}` (chỉ khi auto-void bật — lúc đó mới có ghi cần chống lặp).</item>
/// </list>
/// 📌 Điểm móc metric cho lượt ③b: <see cref="GhiNhanProbeThatBai"/>, <see cref="GhiNhanPhatHienMoCoi"/> (hiện chỉ log).
/// </summary>
public class LoyaltyOrphanRedemptionJob : ITransientDependency
{
    public const string TenJob = "loyalty-orphan-reconcile";
    public const string ScopeIdempotency = "LoyaltyReconcile";

    /// <summary>Lý do `void` ghi vào lô (SRS §3 hàng 4: `Void`/`OrphanReconcile`).</summary>
    public const string LyDoVoid = "OrphanReconcile";

    /// <summary>Trần số ứng viên một tenant một lượt (phần còn lại để lượt sau — tránh một lượt vô hạn).</summary>
    public const int MaxUngVienMoiLuot = 1000;

    /// <summary>Số `orderId` mỗi lần hỏi probe.</summary>
    public const int KichThuocLoProbe = 100;

    private readonly IRepository<LoyaltyRedemption, Guid> _redemptions;
    private readonly LoyaltyJobGate _cong;
    private readonly LoyaltyRedemptionWriter _ghiLoTieu;
    private readonly IOrderExistenceProbe _probe;
    private readonly ISettingProvider _caiDat;
    private readonly IUnitOfWorkManager _uowManager;
    private readonly ICurrentTenant _tenant;
    private readonly IClock _clock;
    private readonly IAsyncQueryableExecuter _thucThi;
    private readonly ILogger<LoyaltyOrphanRedemptionJob> _logger;
    private readonly LoyaltyTelemetry? _telemetry;

    public LoyaltyOrphanRedemptionJob(
        IRepository<LoyaltyRedemption, Guid> redemptions,
        LoyaltyJobGate cong,
        LoyaltyRedemptionWriter ghiLoTieu,
        IOrderExistenceProbe probe,
        ISettingProvider caiDat,
        IUnitOfWorkManager uowManager,
        ICurrentTenant tenant,
        IClock clock,
        IAsyncQueryableExecuter thucThi,
        ILogger<LoyaltyOrphanRedemptionJob> logger,
        LoyaltyTelemetry? telemetry = null)
    {
        _redemptions = redemptions;
        _cong = cong;
        _ghiLoTieu = ghiLoTieu;
        _probe = probe;
        _caiDat = caiDat;
        _uowManager = uowManager;
        _tenant = tenant;
        _clock = clock;
        _thucThi = thucThi;
        _logger = logger;
        _telemetry = telemetry;
    }

    /// <summary>Một lượt cho **mọi** tenant còn lô `Applied` gắn đơn chưa kiểm (lỗi tenant này không chặn tenant khác). Trả số tenant lỗi.</summary>
    public async Task<int> ChayAsync()
    {
        var luc = _clock.Now.ToUniversalTime();
        var ky = LoyaltyProgramRule.BusinessDateVn(luc);

        var tenants = await _cong.LietKeTenantAsync(_redemptions, q => q
            .Where(r => r.Status == LoyaltyRedemptionStatus.Applied && r.OrderId != null && r.OrphanCheckedAtUtc == null)
            .Select(r => r.TenantId));

        if (tenants.Count == 0)
        {
            _logger.LogInformation("JOB {Job}: không có lô tiêu Applied gắn đơn chưa kiểm (kỳ {Ky}) — 0 việc.", TenJob, LoyaltyJobGate.Ky(ky));
            return 0;
        }

        var tenantLoi = 0;
        foreach (var tenantId in tenants)
        {
            try
            {
                using (_tenant.Change(tenantId))
                {
                    var autoVoid = await _caiDat.IsTrueAsync(LoyaltySettingNames.OrphanAutoVoidEnabled);

                    // Chỉ khi auto-void BẬT mới có ghi cần chống lặp ⇒ mới dùng idempotency (TẮT ⇒ 0 ghi, kể cả vết guard).
                    var ketQua = await _cong.ChayAsync(
                        TenJob, tenantId, ky,
                        LoyaltyConsts.LockKeys.OrphanReconcile(tenantId, ky),
                        autoVoid ? ScopeIdempotency : null,
                        () => XuLyTenantAsync(tenantId, ky, luc, autoVoid));
                    _logger.LogInformation("JOB {Job}: tenant {TenantId} kỳ {Ky} (auto-void {AutoVoid}) ⇒ {KetQua}.",
                        TenJob, LoyaltyJobGate.TenTenant(tenantId), LoyaltyJobGate.Ky(ky), autoVoid, ketQua);
                }
            }
            catch (Exception ex)
            {
                tenantLoi++;
                _logger.LogError(ex, "JOB {Job}: tenant {TenantId} kỳ {Ky} LỖI — 0 void thêm; lần chạy sau làm tiếp. [LOY-ORPHAN-LOI]",
                    TenJob, LoyaltyJobGate.TenTenant(tenantId), LoyaltyJobGate.Ky(ky));
            }
        }

        return tenantLoi;
    }

    private async Task<string?> XuLyTenantAsync(Guid? tenantId, DateOnly ky, DateTime luc, bool autoVoid)
    {
        var grace = await DocGraceGioAsync();
        var moc = luc.AddHours(-grace);

        List<(Guid Id, Guid OrderId)> ungVien;
        using (var uow = _uowManager.Begin(requiresNew: true))
        {
            var truyVan = await _redemptions.GetQueryableAsync();
            var ds = await _thucThi.ToListAsync(truyVan
                .Where(r => r.Status == LoyaltyRedemptionStatus.Applied
                            && r.OrderId != null
                            && r.AppliedAtUtc <= moc
                            && r.OrphanCheckedAtUtc == null)
                .OrderBy(r => r.AppliedAtUtc).ThenBy(r => r.Id)
                .Take(MaxUngVienMoiLuot)
                .Select(r => new { r.Id, OrderId = r.OrderId!.Value }));
            ungVien = ds.Select(r => (r.Id, r.OrderId)).ToList();
            await uow.CompleteAsync();
        }

        int daKiem = 0, mocoi = 0, daVoid = 0, loi = 0;
        var probeLoi = false;

        foreach (var lo in ungVien.Chunk(KichThuocLoProbe))
        {
            IReadOnlySet<Guid> conTonTai;
            try
            {
                // Probe đọc LƯỜI qua `GetQueryableAsync()` ⇒ PHẢI chạy trong một UoW còn sống (DEFECT-3a-2): UoW chỉ-đọc `requiresNew` riêng cho mỗi lần hỏi.
                using var uowProbe = _uowManager.Begin(requiresNew: true);
                conTonTai = await _probe.LocateExistingAsync(lo.Select(x => x.OrderId).Distinct().ToList());
                await uowProbe.CompleteAsync();
            }
            catch (Exception ex)
            {
                // FAIL-CLOSED: không có bằng chứng ⇒ 0 void (lô này và các lô sau của tenant); không đoán "chắc là mồ côi".
                GhiNhanProbeThatBai(tenantId, ex);
                probeLoi = true;
                break;
            }

            foreach (var (id, orderId) in lo)
            {
                var dangVoid = false;
                try
                {
                    if (conTonTai.Contains(orderId))
                    {
                        // Đã CHỨNG MINH đơn tồn tại ⇒ đánh dấu để không quét lại (chỉ khi auto-void bật — TẮT ⇒ 0 ghi).
                        if (autoVoid)
                        {
                            await DanhDauDaKiemAsync(id, luc);
                        }

                        daKiem++;
                        continue;
                    }

                    mocoi++;
                    GhiNhanPhatHienMoCoi(tenantId, id, orderId, autoVoid);

                    if (!autoVoid)
                    {
                        continue;
                    }

                    // ĐƯỜNG `void` HIỆN CÓ: UoW requiresNew riêng, khoá `Redeem` + `Void`, hoàn đúng lô, `Applied → Voided`.
                    dangVoid = true;
                    await _ghiLoTieu.VoidAsync(id, new VoidRedeemDto { Reason = LyDoVoid });
                    dangVoid = false;
                    daVoid++;
                    _telemetry?.LoMoCoi("voided");
                }
                catch (BusinessException ex) when (ex.Code == LoyaltyErrorCodes.InvalidRedemptionTransition)
                {
                    // Lô đã bị `void` bởi đường khác giữa lúc quét và lúc void — mong muốn rồi, không phải lỗi.
                    _logger.LogInformation("JOB {Job}: lô {LoId} đã đổi trạng thái (đường khác void trước) — bỏ qua. [LOY-ORPHAN-DADOI]", TenJob, id);
                }
                catch (Exception ex)
                {
                    loi++;
                    _logger.LogError(ex, "JOB {Job}: lô {LoId} (đơn {OrderId}) LỖI khi xử lý mồ côi — rollback riêng lô này. [LOY-ORPHAN-LO]", TenJob, id, orderId);
                    if (dangVoid)
                    {
                        _telemetry?.LoMoCoi("void_failed");
                    }
                }
            }
        }

        _logger.LogInformation(
            "JOB {Job}: tenant {TenantId} kỳ {Ky} — {UngVien} ứng viên (grace {Grace} giờ): {DaKiem} đơn có, {MoCoi} mồ côi, {DaVoid} đã void, {Loi} lỗi, probe lỗi: {ProbeLoi}. [LOY-ORPHAN]",
            TenJob, LoyaltyJobGate.TenTenant(tenantId), LoyaltyJobGate.Ky(ky), ungVien.Count, grace, daKiem, mocoi, daVoid, loi, probeLoi);

        if (probeLoi || loi > 0)
        {
            // Ném ⇒ (auto-void bật) guard ghi `ThatBai`, kỳ chưa đóng; (tắt) bên gọi log. Phần đã void/đã đánh dấu giữ nguyên.
            throw new InvalidOperationException(
                $"Đối soát mồ côi chưa trọn (tenant {LoyaltyJobGate.TenTenant(tenantId)}, kỳ {LoyaltyJobGate.Ky(ky)}): probe lỗi={probeLoi}, lô lỗi={loi}.");
        }

        return JsonSerializer.Serialize(new { ungVien = ungVien.Count, daKiem, moCoi = mocoi, daVoid });
    }

    /// <summary>`OrphanCheckedAtUtc = now` cho một lô — UoW `requiresNew` riêng; đọc lại, bỏ qua nếu đã đổi (không còn `Applied` / đã đánh dấu).</summary>
    private async Task DanhDauDaKiemAsync(Guid id, DateTime luc)
    {
        using var uow = _uowManager.Begin(requiresNew: true, isTransactional: true);
        var lo = await _redemptions.FindAsync(id);
        if (lo is null || lo.Status != LoyaltyRedemptionStatus.Applied || lo.OrphanCheckedAtUtc is not null)
        {
            return;
        }

        lo.MarkOrphanChecked(luc);
        await _redemptions.UpdateAsync(lo);
        await uow.SaveChangesAsync();
        await uow.CompleteAsync();
    }

    /// <summary>Setting `Loyalty:OrphanRedemptionGraceHours` (giờ, số nguyên `&gt;= 0`); trống/sai định dạng/âm ⇒ mặc định 24 (không âm thầm đặt 0 = quét cả lô mới tạo).</summary>
    private async Task<int> DocGraceGioAsync()
    {
        var chuoi = await _caiDat.GetOrNullAsync(LoyaltySettingNames.OrphanRedemptionGraceHours);
        if (int.TryParse(chuoi, NumberStyles.None, CultureInfo.InvariantCulture, out var gio))
        {
            return gio;
        }

        _logger.LogWarning("JOB {Job}: Setting {Ten} = {GiaTri} không phải số giờ nguyên không âm — dùng mặc định {MacDinh}. [LOY-ORPHAN-GRACE]",
            TenJob, LoyaltySettingNames.OrphanRedemptionGraceHours, chuoi, LoyaltySettingNames.OrphanRedemptionGraceHoursMacDinh);
        return int.Parse(LoyaltySettingNames.OrphanRedemptionGraceHoursMacDinh, CultureInfo.InvariantCulture);
    }

    // ── ĐIỂM MÓC METRIC (③b) — log + `loyalty_orphan_redemption_total{result}`; `voided`/`void_failed`/`skipped` phát ở nơi khác (xem `LoyaltyTelemetry`). ──────

    /// <summary>Probe ném ⇒ log `Error`, 0 void (fail-closed) + `loyalty_orphan_redemption_total{result=probe_failed}`.</summary>
    protected virtual void GhiNhanProbeThatBai(Guid? tenantId, Exception ex)
    {
        _logger.LogError(ex,
            "JOB {Job}: tenant {TenantId} — IOrderExistenceProbe NÉM ⇒ 0 void (fail-closed), dừng tenant này. [LOY-ORPHAN-PROBE-FAILED] probe_failed",
            TenJob, LoyaltyJobGate.TenTenant(tenantId));
        _telemetry?.LoMoCoi("probe_failed");
    }

    /// <summary>Phát hiện lô mồ côi (đã chứng minh đơn không tồn tại) ⇒ log `Warning` + `loyalty_orphan_redemption_total{result=detected}`.</summary>
    protected virtual void GhiNhanPhatHienMoCoi(Guid? tenantId, Guid redemptionId, Guid orderId, bool autoVoid)
    {
        _telemetry?.LoMoCoi("detected");
        _logger.LogWarning(
            "JOB {Job}: LÔ TIÊU MỒ CÔI — tenant {TenantId} · lô {LoId} · đơn {OrderId} không tồn tại · auto-void {AutoVoid}{GhiChu}. [LOY-ORPHAN-PHATHIEN]",
            TenJob, LoyaltyJobGate.TenTenant(tenantId), redemptionId, orderId, autoVoid,
            autoVoid ? " ⇒ sẽ void (OrphanReconcile)" : " (TẮT ⇒ chỉ báo, 0 ghi; người void thủ công)");
    }
}
