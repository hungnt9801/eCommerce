using System.Globalization;
using eCommerce.Kernel.Observability;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Uow;
using eCommerce.ShippingHub.Shipments;

namespace eCommerce.ShippingHub.Webhooks;

/// <summary>
/// <b>JOB NHẶT LẠI SỰ KIỆN <c>Received</c></b> (<c>SHP-002-arch</c> §5.4, lát <c>W21-2d</c>) — phần việc của <see cref="ShipmentEventRetryWorker"/>:
/// <list type="number">
/// <item><b>Trước</b> khi giành khoá (chỉ đọc): đếm <c>Received</c> quá <c>UnprocessedEventRetryMinutes</c>; &gt; 0 ⇒ MỘT log <c>Warning</c> mỗi nhịp mỗi instance (TC-40, §8.2 #7);</item>
/// <item>khoá <c>UnprocessedEventRetry</c> SkipIfBusy (bận ⇒ log + <c>lock_skipped_total{module="shipping"}</c>); chọn <c>Received</c> cũ (index <c>IX_…_Status_ReceivedAtUtc</c>) và gọi
/// <see cref="ShipmentEventProcessor.ProcessAsync"/> TỪNG dòng (lỗi một dòng không chặn dòng khác — kể cả E7/<c>23505</c> processor ném lại: dòng giữ <c>Received</c>, nhịp sau nhặt lại);</item>
/// <item>vận đơn không thấy (<c>DeferredNoShipment</c>) và <c>ReceivedAtUtc</c> quá <c>UnmatchedEventWarnMinutes</c> ⇒ <c>DanhDau(Unmatched, 0204)</c> + <c>Warning</c> + <c>result="unmatched"</c>; KHÔNG xoá (A4), 0 dòng <c>ShpDiscrepancies</c> (<c>D-536</c> AQ4).
/// <see cref="ShipmentEventProcessor"/> KHÔNG tự đánh <c>Unmatched</c> (chỉ giữ <c>Received</c>) ⇒ bước này chỉ có ở job.</item>
/// </list>
/// </summary>
public class ShipmentEventRetryJob : ITransientDependency
{
    public const string TenJob = "shipping-event-retry";

    /// <summary>Trần số dòng nhặt / tenant / nhịp (phần còn lại để nhịp sau — tránh một nhịp vô hạn).</summary>
    public const int MaxMoiNhip = 200;

    private readonly IRepository<ShipmentEvent, Guid> _events;
    private readonly ShipmentEventProcessor _processor;
    private readonly IAbpDistributedLock _lock;
    private readonly IUnitOfWorkManager _uow;
    private readonly ICurrentTenant _tenant;
    private readonly IDataFilter _dataFilter;
    private readonly IAsyncQueryableExecuter _exec;
    private readonly ISettingProvider _settings;
    private readonly IClock _clock;
    private readonly ILogger<ShipmentEventRetryJob> _logger;
    private readonly eCommerceMetrics? _metrics;

    public ShipmentEventRetryJob(
        IRepository<ShipmentEvent, Guid> events,
        ShipmentEventProcessor processor,
        IAbpDistributedLock distributedLock,
        IUnitOfWorkManager uow,
        ICurrentTenant tenant,
        IDataFilter dataFilter,
        IAsyncQueryableExecuter exec,
        ISettingProvider settings,
        IClock clock,
        ILogger<ShipmentEventRetryJob> logger,
        eCommerceMetrics? metrics = null)
    {
        _events = events;
        _processor = processor;
        _lock = distributedLock;
        _uow = uow;
        _tenant = tenant;
        _dataFilter = dataFilter;
        _exec = exec;
        _settings = settings;
        _clock = clock;
        _logger = logger;
        _metrics = metrics;
    }

    private sealed record Dong(Guid Id, string ProviderCode, DateTime ReceivedAtUtc);

    /// <summary>Chu kỳ nhịp (giây) = <c>UnprocessedEventRetryMinutes</c> × 60; hỏng/&lt; 1 ⇒ mặc định.</summary>
    public async Task<int> DocChuKyGiayAsync()
        => await DocIntAsync(ShippingHubSettingNames.UnprocessedEventRetryMinutes, ShippingHubSettingNames.Defaults.UnprocessedEventRetryMinutes) * 60;

    /// <summary>Một nhịp cho MỌI tenant còn dòng <c>Received</c> cũ. Trả số tenant lỗi.</summary>
    public async Task<int> ChayAsync()
    {
        var now = Now();
        var retryMinutes = await DocIntAsync(ShippingHubSettingNames.UnprocessedEventRetryMinutes, ShippingHubSettingNames.Defaults.UnprocessedEventRetryMinutes);
        var unmatchedMinutes = await DocIntAsync(ShippingHubSettingNames.UnmatchedEventWarnMinutes, ShippingHubSettingNames.Defaults.UnmatchedEventWarnMinutes);
        var cutoff = now - TimeSpan.FromMinutes(retryMinutes);

        // (1) TRƯỚC khi giành khoá: chỉ đọc PostgreSQL — chạy dù khoá job bận / Redis chết (TC-40).
        List<Guid?> tenants;
        try
        {
            var (dem, ds) = await DocTonAsync(cutoff);
            tenants = ds;
            if (dem > 0)
            {
                _logger.LogWarning(
                    "JOB {Job}: có {SoDong} sự kiện vận đơn ở Received quá {Phut} phút chưa được xử lý — kiểm worker/khoá/hãng. [SHP-EVT-TON]",
                    TenJob, dem, retryMinutes);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "JOB {Job}: LỖI khi đọc sự kiện Received tồn. [SHP-EVT-LOI]", TenJob);
            return 1;
        }

        var tenantLoi = 0;
        foreach (var tenantId in tenants)
        {
            try
            {
                using (_tenant.Change(tenantId))
                {
                    await XuLyTenantAsync(tenantId, cutoff, now, unmatchedMinutes);
                }
            }
            catch (Exception ex)
            {
                tenantLoi++;
                _logger.LogError(ex, "JOB {Job}: tenant {TenantId} LỖI — nhịp sau làm tiếp. [SHP-EVT-LOI]", TenJob, TenTenant(tenantId));
            }
        }

        return tenantLoi;
    }

    private async Task<(long Dem, List<Guid?> Tenants)> DocTonAsync(DateTime cutoff)
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        using (_dataFilter.Disable<IMultiTenant>())
        {
            var q = (await _events.GetQueryableAsync()).Where(e => e.Status == ShipmentEventStatus.Received && e.ReceivedAtUtc <= cutoff);
            var dem = await _exec.CountAsync(q);
            var tenants = dem == 0 ? [] : await _exec.ToListAsync(q.Select(e => e.TenantId).Distinct());
            await uow.CompleteAsync();
            return (dem, tenants);
        }
    }

    private async Task XuLyTenantAsync(Guid? tenantId, DateTime cutoff, DateTime now, int unmatchedMinutes)
    {
        var tenKhoa = ShippingHubLockKeys.UnprocessedEventRetry(tenantId);
        await using var giu = await _lock.TryAcquireAsync(tenKhoa, TimeSpan.Zero);
        if (giu is null)
        {
            _logger.LogWarning("JOB {Job}: bỏ nhịp tenant {TenantId} — khoá {Khoa} đang bận (SkipIfBusy). [SHP-EVT-SKIP]", TenJob, TenTenant(tenantId), tenKhoa);
            _metrics?.LockSkipped.Add(1, new KeyValuePair<string, object?>(eCommerceMetricTags.Module, ShippingWebhookTelemetry.LockModule));
            return;
        }

        var dong = await ChonAsync(cutoff);
        foreach (var d in dong)
        {
            try
            {
                var kq = await _processor.ProcessAsync(d.Id);
                if (kq == ShipmentEventProcessOutcome.DeferredNoShipment && now - d.ReceivedAtUtc >= TimeSpan.FromMinutes(unmatchedMinutes))
                    await DanhDauUnmatchedAsync(d, now);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Lỗi một dòng không chặn dòng khác (E7/23505 processor ném lại: dòng giữ Received, AttemptCount đã tăng ở UoW riêng).
                _logger.LogError(ex, "JOB {Job}: sự kiện {ShipmentEventId} LỖI khi xử lý — giữ Received, nhịp sau nhặt lại. [SHP-EVT-LOI]", TenJob, d.Id);
            }
        }
    }

    private async Task<List<Dong>> ChonAsync(DateTime cutoff)
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        var q = (await _events.GetQueryableAsync())
            .Where(e => e.Status == ShipmentEventStatus.Received && e.ReceivedAtUtc <= cutoff)
            .OrderBy(e => e.ReceivedAtUtc).ThenBy(e => e.Id)
            .Take(MaxMoiNhip)
            .Select(e => new Dong(e.Id, e.ProviderCode, e.ReceivedAtUtc));
        var rows = await _exec.ToListAsync(q);
        await uow.CompleteAsync();
        return rows;
    }

    /// <summary><c>Received → Unmatched</c> (<c>0204</c>) — dòng KHÔNG bị xoá (dấu vết duy nhất, A4); KHÔNG ghi <c>ShpDiscrepancies</c>.</summary>
    private async Task DanhDauUnmatchedAsync(Dong d, DateTime now)
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: true);
        var ev = await _events.FindAsync(d.Id);
        if (ev is null || ev.Status != ShipmentEventStatus.Received)
        {
            await uow.CompleteAsync();
            return;
        }

        ev.DanhDau(ShipmentEventStatus.Unmatched, ShippingHubErrorCodes.ShipmentNotMatched, null, now);
        await _events.UpdateAsync(ev);
        await uow.CompleteAsync();

        var provider = ev.ProviderCode.ToLowerInvariant();
        _logger.LogWarning(
            "JOB {Job}: sự kiện vận đơn không khớp vận đơn nào quá ngưỡng — Unmatched (không xoá). ShipmentEventId={ShipmentEventId} Provider={Provider} CorrelationId={CorrelationId} ErrorCode={ErrorCode}",
            TenJob, ev.Id, provider, ev.CorrelationId, ShippingHubErrorCodes.ShipmentNotMatched);
        ShippingWebhookTelemetry.Received(_metrics, provider, ShippingWebhookTelemetry.ResultUnmatched);
    }

    private static string TenTenant(Guid? tenantId) => tenantId?.ToString() ?? ShippingHubConsts.HostTenantKey;

    private DateTime Now() => _clock.Now.ToUniversalTime();

    private async Task<int> DocIntAsync(string ten, int macDinh)
    {
        var raw = await _settings.GetOrNullAsync(ten);
        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) && v >= 1 ? v : macDinh;
    }
}
