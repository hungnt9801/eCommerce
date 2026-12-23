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
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>Job đóng yêu cầu đổi COD treo</b> (<c>SHP-003-arch</c> §5.5, NFR-011) — phần việc của <see cref="CodStaleRequestWorker"/>. 0 lời gọi hãng.
/// <c>Requested</c> quá <c>Cod.StaleRequestMinutes</c> ⇒ <c>Unknown</c> + dòng lệch; <c>OtpSent</c>/<c>OtpFailed</c> quá hạn OTP ⇒ <c>OtpExpired</c>, không dòng lệch (<c>D-637</c> (1)).
/// <c>PendingApproval</c> chờ người, không đụng. Mỗi tenant dưới khoá <c>shipping:cod-adjust-retry</c>; mỗi vận đơn giành <c>shipping:cod-adjust</c> (chờ 0).
/// </summary>
public class CodStaleRequestJob : ITransientDependency
{
    public const string TenJob = "shipping-cod-stale-request";

    /// <summary>Phạm vi idempotency; khoá đầy đủ <c>CodAdjustRetry:{tenant|host}:{adjustmentId}:{phút chạy}</c>.</summary>
    public const string IdempotencyScope = "CodAdjustRetry";

    /// <summary>Trần số yêu cầu / tenant / nhịp.</summary>
    public const int MaxMoiNhip = 100;

    private readonly IRepository<ShipmentCodAdjustment, Guid> _adjustments;
    private readonly IRepository<Shipment, Guid> _shipments;
    private readonly CodAdjustmentWriter _writer;
    private readonly ShipmentCodProviderStep _providerStep;
    private readonly IAbpDistributedLock _lock;
    private readonly IIdempotencyGuard _guard;
    private readonly IUnitOfWorkManager _uow;
    private readonly ICurrentTenant _tenant;
    private readonly IDataFilter _dataFilter;
    private readonly IAsyncQueryableExecuter _exec;
    private readonly ISettingProvider _settings;
    private readonly IClock _clock;
    private readonly IGuidGenerator _guid;
    private readonly ILogger<CodStaleRequestJob> _logger;
    private readonly ICancellationTokenProvider _cancellation;
    private readonly eCommerceMetrics? _metrics;

    public CodStaleRequestJob(
        IRepository<ShipmentCodAdjustment, Guid> adjustments,
        IRepository<Shipment, Guid> shipments,
        CodAdjustmentWriter writer,
        ShipmentCodProviderStep providerStep,
        IAbpDistributedLock distributedLock,
        IIdempotencyGuard guard,
        IUnitOfWorkManager uow,
        ICurrentTenant tenant,
        IDataFilter dataFilter,
        IAsyncQueryableExecuter exec,
        ISettingProvider settings,
        IClock clock,
        IGuidGenerator guid,
        ILogger<CodStaleRequestJob> logger,
        ICancellationTokenProvider? cancellation = null,
        eCommerceMetrics? metrics = null)
    {
        _adjustments = adjustments;
        _shipments = shipments;
        _writer = writer;
        _providerStep = providerStep;
        _lock = distributedLock;
        _guard = guard;
        _uow = uow;
        _tenant = tenant;
        _dataFilter = dataFilter;
        _exec = exec;
        _settings = settings;
        _clock = clock;
        _guid = guid;
        _logger = logger;
        _cancellation = cancellation ?? NullCancellationTokenProvider.Instance;
        _metrics = metrics;
    }

    /// <summary>Chu kỳ nhịp (giây): cùng Setting với job đối soát COD (<c>D-604</c> đặt hạn treo bằng một nhịp).</summary>
    public Task<int> DocChuKyGiayAsync()
        => DocIntAsync(ShippingHubSettingNames.CodReconcilePeriodSeconds, ShippingHubSettingNames.Defaults.CodReconcilePeriodSeconds);

    /// <summary>Một nhịp cho mọi tenant còn yêu cầu chờ hãng/OTP. Trả số tenant lỗi.</summary>
    [UnitOfWork(isTransactional: false)]
    public virtual async Task<int> ChayAsync()
    {
        var runId = ShipmentEventKeys.JobRunId(NowUtc());
        List<Guid?> tenants;
        try
        {
            tenants = await LietKeTenantAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "JOB {Job}: kỳ {RunId} LỖI khi liệt kê yêu cầu treo. [SHP-COD-STALE-LOI]", TenJob, runId);
            return 1;
        }

        var tenantLoi = 0;
        foreach (var tenantId in tenants)
        {
            try
            {
                using (_tenant.Change(tenantId))
                {
                    await XuLyTenantAsync(tenantId, runId);
                }
            }
            catch (Exception ex)
            {
                tenantLoi++;
                _logger.LogError(ex, "JOB {Job}: tenant {TenantId} kỳ {RunId} LỖI — nhịp sau làm tiếp. [SHP-COD-STALE-LOI]", TenJob, TenTenant(tenantId), runId);
            }
        }

        return tenantLoi;
    }

    private async Task<List<Guid?>> LietKeTenantAsync()
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        using (_dataFilter.Disable<IMultiTenant>())
        {
            var q = (await _adjustments.GetQueryableAsync())
                .Where(a => a.Status == CodAdjustmentStatus.Requested || a.Status == CodAdjustmentStatus.OtpSent || a.Status == CodAdjustmentStatus.OtpFailed)
                .Select(a => a.TenantId)
                .Distinct();
            var rows = await _exec.ToListAsync(q);
            await uow.CompleteAsync();
            return rows;
        }
    }

    private async Task XuLyTenantAsync(Guid? tenantId, string runId)
    {
        var tenKhoa = ShippingHubLockKeys.CodAdjustRetry(tenantId);
        await using var giu = await _lock.TryAcquireAsync(tenKhoa, TimeSpan.Zero);
        if (giu is null)
        {
            _logger.LogWarning("JOB {Job}: bỏ nhịp tenant {TenantId} kỳ {RunId} — khoá {Khoa} đang bận (SkipIfBusy). [SHP-COD-STALE-SKIP]", TenJob, TenTenant(tenantId), runId, tenKhoa);
            ShippingWebhookTelemetry.LockSkipped(_metrics);
            return;
        }

        var nowUtc = NowUtc();
        var staleAfter = TimeSpan.FromMinutes(await DocIntAsync(ShippingHubSettingNames.CodStaleRequestMinutes, ShippingHubSettingNames.Defaults.CodStaleRequestMinutes));
        var cutoff = nowUtc - staleAfter;

        List<(Guid Id, Guid ShipmentId)> treo;
        using (var uow = _uow.Begin(requiresNew: true, isTransactional: false))
        {
            var q = (await _adjustments.GetQueryableAsync())
                .Where(a => (a.Status == CodAdjustmentStatus.Requested && (a.ApprovedAtUtc ?? a.RequestedAtUtc) < cutoff)
                            || ((a.Status == CodAdjustmentStatus.OtpSent || a.Status == CodAdjustmentStatus.OtpFailed) && a.OtpExpiresAtUtc < nowUtc))
                .OrderBy(a => a.RequestedAtUtc).ThenBy(a => a.Id)
                .Select(a => new { a.Id, a.ShipmentId })
                .Take(MaxMoiNhip);
            treo = (await _exec.ToListAsync(q)).Select(x => (x.Id, x.ShipmentId)).ToList();
            await uow.CompleteAsync();
        }

        foreach (var (adjustmentId, shipmentId) in treo)
            await XuLyMotAsync(tenantId, adjustmentId, shipmentId, nowUtc, staleAfter, runId);
    }

    private async Task XuLyMotAsync(Guid? tenantId, Guid adjustmentId, Guid shipmentId, DateTime nowUtc, TimeSpan staleAfter, string runId)
    {
        try
        {
            var tenKhoa = ShippingHubLockKeys.CodAdjustment(tenantId, shipmentId);
            await using var giu = await _lock.TryAcquireAsync(tenKhoa, TimeSpan.Zero);
            if (giu is null)
            {
                _logger.LogDebug("JOB {Job}: yêu cầu {AdjustmentId} bỏ lượt — khoá {Khoa} đang bận.", TenJob, adjustmentId, tenKhoa);
                return;
            }

            using var uninterrupted = _cancellation.Use(CancellationToken.None);
            var key = IdempotencyKey.Cua(IdempotencyScope, $"{TenTenant(tenantId)}:{adjustmentId}:{runId}");
            var payload = JsonSerializer.Serialize(new { adjustmentId, runId });
            // Guard không gán TenantId cho bản ghi của nó ⇒ chạy ở host (khoá đã mang tenant); phần ghi đổi sang tenant trong UoW riêng.
            using (_tenant.Change(null))
            using (var uowGuard = _uow.Begin(requiresNew: true, isTransactional: false))
            {
                await _guard.ThucThiAsync(key, payload, async _ =>
                {
                    using var tenant = _tenant.Change(tenantId);
                    await DongAsync(adjustmentId, nowUtc, staleAfter);
                    return null;
                });
                await uowGuard.CompleteAsync();
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "JOB {Job}: yêu cầu {AdjustmentId} LỖI khi đóng — nhịp sau xét lại. [SHP-COD-STALE-LOI]", TenJob, adjustmentId);
        }
    }

    /// <summary>MỘT chỗ chọn đích của yêu cầu treo (<c>D-637</c> (1)); <c>null</c> = chưa treo.</summary>
    private static CodAdjustmentStatus? ChonDich(ShipmentCodAdjustment a, DateTime nowUtc, TimeSpan staleAfter)
        => a.Status switch
        {
            // Yêu cầu đã duyệt bắt đầu chờ hãng từ lúc duyệt, không phải lúc tạo.
            CodAdjustmentStatus.Requested when (a.ApprovedAtUtc ?? a.RequestedAtUtc) < nowUtc - staleAfter => CodAdjustmentStatus.Unknown,
            CodAdjustmentStatus.OtpSent or CodAdjustmentStatus.OtpFailed when a.IsOtpOverdue(nowUtc) => CodAdjustmentStatus.OtpExpired,
            _ => null,
        };

    private async Task DongAsync(Guid adjustmentId, DateTime nowUtc, TimeSpan staleAfter)
    {
        CodAdjustmentStatus? dich = null;
        Shipment? shipment = null;
        string? correlationId = null;
        var daGhi = await _writer.TryTransitionAsync(adjustmentId, async a =>
        {
            dich = ChonDich(a, nowUtc, staleAfter); // đọc lại trong khoá: người dùng có thể vừa xử lý xong
            if (dich is null)
                return false;

            shipment = await _shipments.GetAsync(a.ShipmentId);
            correlationId = a.CorrelationId;
            if (dich == CodAdjustmentStatus.Unknown)
            {
                a.MarkUnknown(ShippingHubErrorCodes.CodAdjustStateUnknown, "Yêu cầu treo quá hạn, chưa biết hãng đã nhận lệnh chưa.");
                await _providerStep.WriteDiscrepancyAsync(shipment, a, ShipmentDiscrepancyKind.CodAdjustUnknown, null, null, null);
            }
            else
            {
                a.ExpireOtp(nowUtc, int.MaxValue); // đóng vì quá hạn; trần số lần thử không tham gia
                await _writer.PublishAsync(CodEtoFactory.Failed(a, shipment, _guid.Create(), nowUtc));
            }

            return true;
        });
        if (!daGhi)
            return;

        ShippingCodTelemetry.Failed(
            _metrics, shipment!.ProviderCode, dich == CodAdjustmentStatus.Unknown ? ShippingCodTelemetry.ReasonUnknown : ShippingCodTelemetry.ReasonOtpExpired);
        _logger.LogWarning(
            "JOB {Job}: đóng yêu cầu treo. Provider={Provider} AdjustmentId={AdjustmentId} Status={Status} CorrelationId={CorrelationId}",
            TenJob, shipment.ProviderCode, adjustmentId, dich, correlationId);
    }

    private static string TenTenant(Guid? tenantId) => tenantId?.ToString() ?? ShippingHubConsts.HostTenantKey;

    private DateTime NowUtc() => _clock.Now.ToUniversalTime();

    private async Task<int> DocIntAsync(string ten, int macDinh)
    {
        var raw = await _settings.GetOrNullAsync(ten);
        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) && v >= 1 ? v : macDinh;
    }
}
