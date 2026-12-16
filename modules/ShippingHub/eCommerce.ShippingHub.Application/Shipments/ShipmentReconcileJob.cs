using System.Globalization;
using System.Text.Json;
using eCommerce.Kernel.Observability;
using eCommerce.Messaging.Idempotency;
using eCommerce.ShippingHub.Webhooks;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>JOB ĐỐI SOÁT CHỦ ĐỘNG</b> (<c>SHP-002-arch</c> §5.3, lát <c>W21-2d</c>) — phần việc của <see cref="ShipmentReconcileWorker"/>. Mỗi tenant × hãng có vận đơn "đủ điều kiện đối soát"
/// (<see cref="ShipmentDeliveryStateMachine.IsReconcileEligible"/> — cùng tập <see cref="ShipmentDeliveryStateMachine.ActiveStatuses"/> + mã hãng ≠ null):
/// <list type="number">
/// <item>khoá <c>ShippingHubLockKeys.ReconcileRun</c> SkipIfBusy (bận ⇒ log + <c>lock_skipped_total{module="shipping"}</c>);</item>
/// <item>guard <c>IdempotencyKey.Cua("shipping:reconcile:{provider}", "{tenant|host}:{runId}")</c>, <c>runId = yyyyMMddHHmm</c> (UTC) — cùng kỳ chạy lại ⇒ không làm lại;</item>
/// <item>chọn ≤ <c>ReconcileBatchSize</c>: <c>PendingConfirmStatus ≠ null</c> trước, rồi quá <c>SlaDueAtUtc</c>, rồi lâu chưa đối soát; bỏ <c>ReconcileAttemptCount ≥ MaxReconcileAttempts</c>;</item>
/// <item>mỗi vận đơn <c>Created</c>: <c>TryAcquire(ShipmentCreate, 0)</c> TRƯỚC khi gọi <see cref="ShipmentReconciler"/> — bận ⇒ BỎ vận đơn (không đổi đếm, 0 ghi); lỗi một vận đơn không chặn vận đơn khác;
/// <c>xmin</c> lệch (<c>0205</c> <c>ConcurrencyConflict</c>) ⇒ bỏ vận đơn, không tăng đếm, nhịp sau chọn lại.</item>
/// </list>
/// Thứ tự giành khoá cố định (không vòng — <c>D-536</c> AQ1): <c>ReconcileRun</c> → guard → <c>ShipmentCreate</c>.
/// Gauge <c>shipping_shipments_stuck</c> = số vận đơn chưa hấp thụ quá <c>SlaDueAtUtc</c> (không có SLA ⇒ quá <c>StuckInTransitHours</c> kể từ sự kiện hãng cuối / lúc tạo), ghi mỗi nhịp.
/// Hãng báo "không đổi" mà vận đơn đã quá hạn ⇒ <c>Discrepancy(StuckInTransit)</c> (TC-38; một cửa <see cref="ShipmentDiscrepancyWriter"/>).
/// </summary>
public class ShipmentReconcileJob : ITransientDependency
{
    public const string TenJob = "shipping-reconcile";

    private readonly IRepository<Shipment, Guid> _shipments;
    private readonly ShipmentReconciler _reconciler;
    private readonly ShipmentDiscrepancyWriter _discrepancyWriter;
    private readonly IAbpDistributedLock _lock;
    private readonly IIdempotencyGuard _guard;
    private readonly IDistributedEventBus _bus;
    private readonly IUnitOfWorkManager _uow;
    private readonly ICurrentTenant _tenant;
    private readonly IDataFilter _dataFilter;
    private readonly IAsyncQueryableExecuter _exec;
    private readonly ISettingProvider _settings;
    private readonly IClock _clock;
    private readonly IGuidGenerator _guid;
    private readonly ILogger<ShipmentReconcileJob> _logger;
    private readonly eCommerceMetrics? _metrics;

    public ShipmentReconcileJob(
        IRepository<Shipment, Guid> shipments,
        ShipmentReconciler reconciler,
        ShipmentDiscrepancyWriter discrepancyWriter,
        IAbpDistributedLock distributedLock,
        IIdempotencyGuard guard,
        IDistributedEventBus bus,
        IUnitOfWorkManager uow,
        ICurrentTenant tenant,
        IDataFilter dataFilter,
        IAsyncQueryableExecuter exec,
        ISettingProvider settings,
        IClock clock,
        IGuidGenerator guid,
        ILogger<ShipmentReconcileJob> logger,
        eCommerceMetrics? metrics = null)
    {
        _shipments = shipments;
        _reconciler = reconciler;
        _discrepancyWriter = discrepancyWriter;
        _lock = distributedLock;
        _guard = guard;
        _bus = bus;
        _uow = uow;
        _tenant = tenant;
        _dataFilter = dataFilter;
        _exec = exec;
        _settings = settings;
        _clock = clock;
        _guid = guid;
        _logger = logger;
        _metrics = metrics;
    }

    private sealed record Nhom(Guid? TenantId, string ProviderCode);

    private sealed record Dong(Guid Id, Guid OrderId, ShipmentStatus Status);

    private sealed class KetQuaNhom
    {
        public int DaXuLy { get; set; }
        public int BoKhoaBan { get; set; }
        public int BoXmin { get; set; }
        public int Loi { get; set; }
    }

    /// <summary>Chu kỳ nhịp (giây) từ Setting <c>ReconcilePeriodSeconds</c>; hỏng/&lt; 1 ⇒ mặc định.</summary>
    public Task<int> DocChuKyGiayAsync()
        => DocIntAsync(ShippingHubSettingNames.ReconcilePeriodSeconds, ShippingHubSettingNames.Defaults.ReconcilePeriodSeconds);

    /// <summary>Một nhịp cho MỌI tenant × hãng có vận đơn đủ điều kiện. Lỗi một nhóm không chặn nhóm khác. Trả số nhóm lỗi.</summary>
    public async Task<int> ChayAsync()
    {
        var now = Now();
        var runId = ShipmentEventKeys.JobRunId(now);
        var max = await DocIntAsync(ShippingHubSettingNames.MaxReconcileAttempts, ShippingHubSettingNames.Defaults.MaxReconcileAttempts);
        var batch = await DocIntAsync(ShippingHubSettingNames.ReconcileBatchSize, ShippingHubSettingNames.Defaults.ReconcileBatchSize);
        var stuckHours = await DocIntAsync(ShippingHubSettingNames.StuckInTransitHours, ShippingHubSettingNames.Defaults.StuckInTransitHours);

        var nhomLoi = 0;
        List<Nhom> nhoms;
        try
        {
            nhoms = await LietKeNhomAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "JOB {Job}: kỳ {RunId} LỖI khi liệt kê vận đơn đủ điều kiện đối soát. [SHP-RECON-LOI]", TenJob, runId);
            return 1;
        }

        foreach (var nhom in nhoms)
        {
            try
            {
                using (_tenant.Change(nhom.TenantId))
                {
                    if (!await XuLyNhomAsync(nhom, runId, now, max, batch, stuckHours))
                        nhomLoi++;
                }
            }
            catch (Exception ex)
            {
                nhomLoi++;
                _logger.LogError(ex, "JOB {Job}: tenant {TenantId} hãng {Provider} kỳ {RunId} LỖI — nhịp sau làm tiếp. [SHP-RECON-LOI]", TenJob, TenTenant(nhom.TenantId), nhom.ProviderCode, runId);
            }
        }

        try
        {
            var stuck = await DemStuckAsync(now, stuckHours);
            _metrics?.SetShippingShipmentsStuck(stuck);
        }
        catch (Exception ex)
        {
            // Không đếm được ⇒ KHÔNG ghi gauge (một số thấp giả còn tệ hơn số cũ).
            _logger.LogError(ex, "JOB {Job}: kỳ {RunId} không đếm được shipping_shipments_stuck. [SHP-RECON-LOI]", TenJob, runId);
        }

        if (nhoms.Count == 0)
            _logger.LogDebug("JOB {Job}: kỳ {RunId} — không có vận đơn đủ điều kiện đối soát.", TenJob, runId);

        return nhomLoi;
    }

    // ═════════════════════════════════════ Truy vấn ═════════════════════════════════════

    private async Task<List<Nhom>> LietKeNhomAsync()
    {
        var active = ShipmentDeliveryStateMachine.ActiveStatuses.ToArray();
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        using (_dataFilter.Disable<IMultiTenant>())
        {
            var q = (await _shipments.GetQueryableAsync())
                .Where(s => active.Contains(s.Status) && s.ProviderTrackingCode != null && s.ProviderTrackingCode != "")
                .Select(s => new { s.TenantId, s.ProviderCode })
                .Distinct();
            var rows = await _exec.ToListAsync(q);
            await uow.CompleteAsync();
            return rows.Select(r => new Nhom(r.TenantId, r.ProviderCode)).ToList();
        }
    }

    private async Task<List<Dong>> ChonAsync(string providerCode, DateTime now, int max, int batch)
    {
        var active = ShipmentDeliveryStateMachine.ActiveStatuses.ToArray();
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        var q = (await _shipments.GetQueryableAsync())
            .Where(s => s.ProviderCode == providerCode
                        && active.Contains(s.Status)
                        && s.ProviderTrackingCode != null && s.ProviderTrackingCode != ""
                        && s.ReconcileAttemptCount < max)
            .OrderByDescending(s => s.PendingConfirmStatus != null)
            .ThenByDescending(s => s.SlaDueAtUtc != null && s.SlaDueAtUtc < now)
            .ThenBy(s => s.LastReconciledAtUtc != null)   // chưa từng đối soát (NULL) trước — PostgreSQL xếp NULL cuối khi ASC
            .ThenBy(s => s.LastReconciledAtUtc)
            .ThenBy(s => s.Id)
            .Take(batch)
            .Select(s => new Dong(s.Id, s.OrderId, s.Status));
        var rows = await _exec.ToListAsync(q);
        await uow.CompleteAsync();
        return rows;
    }

    private async Task<long> DemStuckAsync(DateTime now, int stuckHours)
    {
        var active = ShipmentDeliveryStateMachine.ActiveStatuses.ToArray();
        var cutoff = now - TimeSpan.FromHours(stuckHours);
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        using (_dataFilter.Disable<IMultiTenant>())
        {
            var q = (await _shipments.GetQueryableAsync())
                .Where(s => active.Contains(s.Status)
                            && (s.SlaDueAtUtc != null ? s.SlaDueAtUtc < now : (s.LastProviderEventAtUtc ?? s.CreatedAtUtc) < cutoff));
            var n = await _exec.CountAsync(q);
            await uow.CompleteAsync();
            return n;
        }
    }

    // ═════════════════════════════════════ Một nhóm tenant × hãng ═════════════════════════════════════

    /// <returns><c>false</c> khi có lỗi không lường trước ở cấp nhóm.</returns>
    private async Task<bool> XuLyNhomAsync(Nhom nhom, string runId, DateTime now, int max, int batch, int stuckHours)
    {
        var provider = nhom.ProviderCode.ToLowerInvariant();
        var tenKhoa = ShippingHubLockKeys.ReconcileRun(nhom.ProviderCode, nhom.TenantId);
        await using var giu = await _lock.TryAcquireAsync(tenKhoa, TimeSpan.Zero);
        if (giu is null)
        {
            _logger.LogWarning("JOB {Job}: bỏ nhịp tenant {TenantId} hãng {Provider} kỳ {RunId} — khoá {Khoa} đang bận (SkipIfBusy). [SHP-RECON-SKIP]", TenJob, TenTenant(nhom.TenantId), provider, runId, tenKhoa);
            GhiLockSkipped();
            return true;
        }

        var key = IdempotencyKey.Cua($"shipping:reconcile:{provider}", $"{TenTenant(nhom.TenantId)}:{runId}");
        var ketQua = new KetQuaNhom();
        IdempotencyOutcome kq;
        // Guard đọc lười ⇒ cần UoW còn sống; KHÔNG transaction (bản ghi guard commit sớm — như job SHP-001).
        using (var uowGuard = _uow.Begin(requiresNew: true, isTransactional: false))
        {
            kq = await _guard.ThucThiAsync(
                key,
                JsonSerializer.Serialize(new { tenant = TenTenant(nhom.TenantId), provider, runId }),
                async _ =>
                {
                    await XuLyLoAsync(nhom, runId, now, max, batch, stuckHours, ketQua);
                    return null;
                });
            await uowGuard.CompleteAsync();
        }

        if (kq.LaPhatLai || kq.LaLoi)
        {
            _logger.LogInformation("JOB {Job}: tenant {TenantId} hãng {Provider} kỳ {RunId} — idempotency {Loai} ({Ma}) — không chạy lại. [SHP-RECON-DAXONG]", TenJob, TenTenant(nhom.TenantId), provider, runId, kq.Kind, kq.ErrorCode);
            return true;
        }

        _logger.LogInformation(
            "JOB {Job}: tenant {TenantId} hãng {Provider} kỳ {RunId} — đã xử lý {DaXuLy}, bỏ vì khoá bận {KhoaBan}, bỏ vì xmin {Xmin}, lỗi {Loi}.",
            TenJob, TenTenant(nhom.TenantId), provider, runId, ketQua.DaXuLy, ketQua.BoKhoaBan, ketQua.BoXmin, ketQua.Loi);
        return true;
    }

    private async Task XuLyLoAsync(Nhom nhom, string runId, DateTime now, int max, int batch, int stuckHours, KetQuaNhom kq)
    {
        var dong = await ChonAsync(nhom.ProviderCode, now, max, batch);
        foreach (var d in dong)
        {
            try
            {
                // `Created` ⇒ khoá shipment-create (chờ 0) do JOB giữ, TRƯỚC khi vào UoW vận đơn; ReconcileAsync KHÔNG tự xin.
                IAbpDistributedLockHandle? giu = null;
                try
                {
                    if (d.Status == ShipmentStatus.Created)
                    {
                        var tenKhoa = ShippingHubLockKeys.ShipmentCreate(nhom.TenantId, d.OrderId);
                        giu = await _lock.TryAcquireAsync(tenKhoa, TimeSpan.Zero);
                        if (giu is null)
                        {
                            kq.BoKhoaBan++;
                            _logger.LogInformation("JOB {Job}: shipment={ShipmentId} bỏ lượt — khoá {Khoa} đang bận (SkipIfBusy), không đổi đếm. [SHP-RECON-SKIP]", TenJob, d.Id, tenKhoa);
                            GhiLockSkipped();
                            continue;
                        }
                    }

                    var kqVd = await _reconciler.ReconcileAsync(d.Id, runId);
                    kq.DaXuLy++;

                    // Hãng báo "không đổi" mà vận đơn đã quá hạn ⇒ lệch StuckInTransit (một cửa writer; thấy lại ⇒ chỉ LastSeenAtUtc).
                    if (kqVd.Outcome == ShipmentReconcileOutcome.Unchanged && !kqVd.IsReplay)
                        await GhiStuckNeuQuaHanAsync(d.Id, runId, now, stuckHours);
                }
                finally
                {
                    if (giu is not null)
                        await giu.DisposeAsync();
                }
            }
            catch (BusinessException be) when (be.Code == ShippingHubErrorCodes.DeliveryStatusTransitionInvalid
                                               && string.Equals(be.Data["reason"] as string, "ConcurrencyConflict", StringComparison.Ordinal))
            {
                kq.BoXmin++;
                _logger.LogInformation("JOB {Job}: shipment={ShipmentId} bỏ lượt — xmin lệch (webhook ghi cùng lúc), không tăng đếm, nhịp sau chọn lại. [SHP-RECON-XMIN]", TenJob, d.Id);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                kq.Loi++;
                _logger.LogError(ex, "JOB {Job}: shipment={ShipmentId} LỖI không lường trước — nhịp sau xét lại. [SHP-RECON-LOI]", TenJob, d.Id);
            }
        }
    }

    /// <summary>Đọc lại vận đơn; còn đủ điều kiện và quá hạn (<see cref="LaQuaHan"/>) ⇒ <c>Discrepancy(StuckInTransit)</c> trong UoW riêng (ETO chỉ khi dòng MỚI). <c>23505</c> của <c>ShpDiscrepancies</c> ⇒ writer đã đánh dấu "thấy lại", nuốt.</summary>
    private async Task GhiStuckNeuQuaHanAsync(Guid shipmentId, string runId, DateTime now, int stuckHours)
    {
        try
        {
            using var uow = _uow.Begin(requiresNew: true, isTransactional: true);
            var s = await _shipments.FindAsync(shipmentId);
            if (s is null || !s.CoTheDoiSoat() || !LaQuaHan(s.SlaDueAtUtc, s.LastProviderEventAtUtc, s.CreatedAtUtc, now, stuckHours))
            {
                await uow.CompleteAsync();
                return;
            }

            var candidate = new ShipmentDiscrepancy(
                _guid.Create(), s.TenantId, s.Id, runId, ShipmentDiscrepancyKind.StuckInTransit,
                s.Status, actualStatus: null, expectedAmount: null, actualAmount: null, currency: null, actualCurrency: null, now);
            var written = await _discrepancyWriter.WriteAsync(candidate, s.ProviderCode);
            if (written.IsNew)
                await _bus.PublishAsync(ShipmentEtoFactory.DiscrepancyFound(written.Row), onUnitOfWorkComplete: true, useOutbox: true);
            await uow.CompleteAsync();
        }
        catch (Exception ex) when (ShippingHubViPhamRangBuoc.LaTrungTheoTen(ex, ShippingHubConsts.IndexNames.UxDiscrepancyOpen)
                                   || ShippingHubViPhamRangBuoc.LaTrungTheoTen(ex, ShippingHubConsts.IndexNames.UxDiscrepancyRun))
        {
            _logger.LogInformation("JOB {Job}: shipment={ShipmentId} lệch StuckInTransit trùng khoá (23505) — đã đánh dấu thấy lại/bỏ qua. [SHP-RECON-STUCK]", TenJob, shipmentId);
        }
    }

    /// <summary>Quá hạn: có <c>SlaDueAtUtc</c> ⇒ <c>&lt; now</c>; không ⇒ (sự kiện hãng cuối ?? lúc tạo) cũ hơn <c>StuckInTransitHours</c> — cùng định nghĩa với gauge <c>shipping_shipments_stuck</c>.</summary>
    internal static bool LaQuaHan(DateTime? slaDueAtUtc, DateTime? lastProviderEventAtUtc, DateTime createdAtUtc, DateTime now, int stuckHours)
        => slaDueAtUtc is { } sla ? sla < now : (lastProviderEventAtUtc ?? createdAtUtc) < now - TimeSpan.FromHours(stuckHours);

    // ═════════════════════════════════════ Tiện ích ═════════════════════════════════════

    private void GhiLockSkipped()
        => ShippingWebhookTelemetry.LockSkipped(_metrics); // BR-014: lỗi metric không lan ra nghiệp vụ

    private static string TenTenant(Guid? tenantId) => tenantId?.ToString() ?? ShippingHubConsts.HostTenantKey;

    private DateTime Now() => _clock.Now.ToUniversalTime();

    private async Task<int> DocIntAsync(string ten, int macDinh)
    {
        var raw = await _settings.GetOrNullAsync(ten);
        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) && v >= 1 ? v : macDinh;
    }
}
