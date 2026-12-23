using System.Globalization;
using System.Text.Json;
using eCommerce.Kernel.Observability;
using eCommerce.Messaging.Idempotency;
using eCommerce.ShippingHub.Webhooks;
using Microsoft.Extensions.Logging;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>Job đối soát COD</b> (<c>SHP-003-arch</c> §5.5) — phần việc của <see cref="CodReconcileWorker"/>. Mỗi tenant × hãng, dưới khoá <c>shipping:cod-reconcile</c> (bận ⇒ bỏ nhịp):
/// đối soát yêu cầu <c>Unknown</c>; rồi quét bù (a) dòng đã khớp chờ vận đơn xác nhận ⇒ <c>Collected</c>, (b) vận đơn thiếu dòng sổ (<c>D-629</c>), (c) vận đơn huỷ/hoàn còn dòng <c>Pending</c> ⇒ <c>Cancelled</c>.
/// Cuối nhịp ghi gauge tổng COD chưa thu. Mỗi vận đơn một UoW; lỗi một vận đơn/nhóm không chặn phần còn lại.
/// </summary>
public class CodReconcileJob : ITransientDependency
{
    public const string TenJob = "shipping-cod-reconcile";

    /// <summary>Phạm vi idempotency; khoá đầy đủ <c>CodReconcile:{tenant|host}:{provider}:{runId}</c>.</summary>
    public const string IdempotencyScope = "CodReconcile";

    /// <summary>Trần mỗi loại việc / tenant × hãng / nhịp; phần còn lại để nhịp sau.</summary>
    public const int MaxMoiNhip = 100;

    private readonly IRepository<Shipment, Guid> _shipments;
    private readonly IRepository<ShipmentCodAdjustment, Guid> _adjustments;
    private readonly IRepository<ShipmentCodRecord, Guid> _codRecords;
    private readonly IShipmentCodReconciler _reconciler;
    private readonly ShipmentCodRecordProvisioner _provisioner;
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
    private readonly ICorrelationIdProvider _correlation;
    private readonly ILogger<CodReconcileJob> _logger;
    private readonly ICancellationTokenProvider _cancellation;
    private readonly eCommerceMetrics? _metrics;

    public CodReconcileJob(
        IRepository<Shipment, Guid> shipments,
        IRepository<ShipmentCodAdjustment, Guid> adjustments,
        IRepository<ShipmentCodRecord, Guid> codRecords,
        IShipmentCodReconciler reconciler,
        ShipmentCodRecordProvisioner provisioner,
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
        ICorrelationIdProvider correlation,
        ILogger<CodReconcileJob> logger,
        ICancellationTokenProvider? cancellation = null,
        eCommerceMetrics? metrics = null)
    {
        _shipments = shipments;
        _adjustments = adjustments;
        _codRecords = codRecords;
        _reconciler = reconciler;
        _provisioner = provisioner;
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
        _correlation = correlation;
        _logger = logger;
        _cancellation = cancellation ?? NullCancellationTokenProvider.Instance;
        _metrics = metrics;
    }

    private sealed record Nhom(Guid? TenantId, string ProviderCode);

    private sealed class TongNhip
    {
        public int XacNhan { get; set; }
        public int ThatBai { get; set; }
        public int DaThu { get; set; }
        public int DongBu { get; set; }
        public int DaHuy { get; set; }

        public bool CoViec => XacNhan + ThatBai + DaThu + DongBu + DaHuy > 0;
    }

    /// <summary>Chu kỳ nhịp (giây) từ Setting <c>Cod.ReconcilePeriodSeconds</c>; hỏng/&lt; 1 ⇒ mặc định.</summary>
    public async Task<int> DocChuKyGiayAsync()
    {
        var raw = await _settings.GetOrNullAsync(ShippingHubSettingNames.CodReconcilePeriodSeconds);
        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) && v >= 1 ? v : ShippingHubSettingNames.Defaults.CodReconcilePeriodSeconds;
    }

    /// <summary>Một nhịp cho mọi tenant × hãng còn việc. Trả số nhóm lỗi.</summary>
    [UnitOfWork(isTransactional: false)]
    public virtual async Task<int> ChayAsync()
    {
        var runId = ShipmentEventKeys.JobRunId(NowUtc());
        List<Nhom> nhoms;
        try
        {
            nhoms = await LietKeNhomAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "JOB {Job}: kỳ {RunId} LỖI khi liệt kê việc đối soát COD. [SHP-COD-RECON-LOI]", TenJob, runId);
            return 1;
        }

        var tong = new TongNhip();
        var nhomLoi = 0;
        foreach (var nhom in nhoms)
        {
            try
            {
                await XuLyNhomAsync(nhom, runId, tong);
            }
            catch (Exception ex)
            {
                nhomLoi++;
                _logger.LogError(ex, "JOB {Job}: tenant {TenantId} hãng {Provider} kỳ {RunId} LỖI — nhịp sau làm tiếp. [SHP-COD-RECON-LOI]", TenJob, TenTenant(nhom.TenantId), nhom.ProviderCode, runId);
            }
        }

        if (tong.CoViec)
        {
            _logger.LogInformation(
                "JOB {Job}: kỳ {RunId} — xác nhận {XacNhan}, thất bại {ThatBai}, đã thu {DaThu}, dòng bù {DongBu}, huỷ dòng {DaHuy}.",
                TenJob, runId, tong.XacNhan, tong.ThatBai, tong.DaThu, tong.DongBu, tong.DaHuy);
        }

        try
        {
            _metrics?.SetShippingCodPendingAmount(await TinhChuaThuAsync());
        }
        catch (Exception ex)
        {
            // Không tính được ⇒ KHÔNG ghi gauge (một số thấp giả còn tệ hơn số cũ).
            _logger.LogError(ex, "JOB {Job}: kỳ {RunId} không tính được shipping_cod_pending_amount. [SHP-COD-RECON-LOI]", TenJob, runId);
        }

        if (nhoms.Count == 0)
            _logger.LogDebug("JOB {Job}: kỳ {RunId} — không có việc đối soát COD.", TenJob, runId);

        return nhomLoi;
    }

    /// <summary>
    /// Quét bù (b) (<c>D-629</c>) cho tenant hiện hành: vận đơn đã có mã hãng mà chưa có dòng sổ ⇒ tạo qua cửa <see cref="ShipmentCodRecordProvisioner"/>. Trả số vận đơn đã bù.
    /// </summary>
    public async Task<int> QuetBuAsync(string providerCode)
    {
        List<Guid> thieu;
        using (var uow = _uow.Begin(requiresNew: true, isTransactional: false))
        {
            var records = await _codRecords.GetQueryableAsync();
            var q = (await _shipments.GetQueryableAsync())
                .Where(s => s.ProviderCode == providerCode && s.ProviderTrackingCode != null && !records.Any(r => r.ShipmentId == s.Id))
                .OrderBy(s => s.CreatedAtUtc).ThenBy(s => s.Id)
                .Select(s => s.Id)
                .Take(MaxMoiNhip);
            thieu = await _exec.ToListAsync(q);
            await uow.CompleteAsync();
        }

        var daBu = 0;
        foreach (var shipmentId in thieu)
        {
            try
            {
                await _provisioner.RetryOnInsertRaceAsync(async () =>
                {
                    using var uow = _uow.Begin(requiresNew: true, isTransactional: true);
                    var record = await _provisioner.DamBaoDongAsync(shipmentId);
                    await uow.CompleteAsync();
                    return record.Id;
                });
                daBu++;
                _logger.LogDebug("JOB {Job}: shipment={ShipmentId} đã bù dòng sổ COD.", TenJob, shipmentId);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "JOB {Job}: shipment={ShipmentId} LỖI khi bù dòng sổ COD — nhịp sau xét lại. [SHP-COD-RECON-LOI]", TenJob, shipmentId);
            }
        }

        return daBu;
    }

    private async Task XuLyNhomAsync(Nhom nhom, string runId, TongNhip tong)
    {
        var provider = nhom.ProviderCode.ToLowerInvariant();
        var tenKhoa = ShippingHubLockKeys.CodReconcileRun(nhom.ProviderCode, nhom.TenantId);
        await using var giu = await _lock.TryAcquireAsync(tenKhoa, TimeSpan.Zero);
        if (giu is null)
        {
            _logger.LogWarning("JOB {Job}: bỏ nhịp tenant {TenantId} hãng {Provider} kỳ {RunId} — khoá {Khoa} đang bận (SkipIfBusy). [SHP-COD-RECON-SKIP]", TenJob, TenTenant(nhom.TenantId), provider, runId, tenKhoa);
            ShippingWebhookTelemetry.LockSkipped(_metrics);
            return;
        }

        var key = IdempotencyKey.Cua(IdempotencyScope, $"{TenTenant(nhom.TenantId)}:{provider}:{runId}");
        var payload = JsonSerializer.Serialize(new { tenant = TenTenant(nhom.TenantId), provider, runId });
        IdempotencyOutcome kq;
        // Guard không gán TenantId cho bản ghi của nó ⇒ chạy ở host (khoá đã mang tenant); phần việc đổi sang tenant trong UoW riêng.
        using (_tenant.Change(null))
        using (var uowGuard = _uow.Begin(requiresNew: true, isTransactional: false))
        {
            kq = await _guard.ThucThiAsync(key, payload, async _ =>
            {
                using var tenant = _tenant.Change(nhom.TenantId);
                await XuLyViecAsync(nhom, runId, tong);
                return null;
            });
            await uowGuard.CompleteAsync();
        }

        if (kq.LaPhatLai || kq.LaLoi)
            _logger.LogDebug("JOB {Job}: tenant {TenantId} hãng {Provider} kỳ {RunId} — idempotency {Loai} ({Ma}) — không chạy lại.", TenJob, TenTenant(nhom.TenantId), provider, runId, kq.Kind, kq.ErrorCode);
    }

    private async Task XuLyViecAsync(Nhom nhom, string runId, TongNhip tong)
    {
        foreach (var shipmentId in await ChonChoDoiSoatAsync(nhom.ProviderCode))
            await DoiSoatMotAsync(nhom.TenantId, shipmentId, runId, tong);

        tong.DaThu += await QuetDaKhopAsync(nhom.ProviderCode);
        tong.DongBu += await QuetBuAsync(nhom.ProviderCode);
        tong.DaHuy += await QuetHuyAsync(nhom.ProviderCode);
    }

    /// <summary>Vận đơn có yêu cầu <c>Unknown</c>, yêu cầu mới trước để yêu cầu kẹt lâu (chờ kế toán) không chiếm hết trần.</summary>
    private async Task<List<Guid>> ChonChoDoiSoatAsync(string providerCode)
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        var shipments = await _shipments.GetQueryableAsync();
        var q = (await _adjustments.GetQueryableAsync())
            .Where(a => a.Status == CodAdjustmentStatus.Unknown && shipments.Any(s => s.Id == a.ShipmentId && s.ProviderCode == providerCode))
            .OrderByDescending(a => a.RequestedAtUtc).ThenBy(a => a.Id)
            .Select(a => a.ShipmentId)
            .Take(MaxMoiNhip);
        var rows = await _exec.ToListAsync(q);
        await uow.CompleteAsync();
        return rows;
    }

    private async Task DoiSoatMotAsync(Guid? tenantId, Guid shipmentId, string runId, TongNhip tong)
    {
        try
        {
            var tenKhoa = ShippingHubLockKeys.CodAdjustment(tenantId, shipmentId);
            await using var giu = await _lock.TryAcquireAsync(tenKhoa, TimeSpan.Zero);
            if (giu is null)
            {
                _logger.LogDebug("JOB {Job}: shipment={ShipmentId} bỏ lượt — khoá {Khoa} đang bận.", TenJob, shipmentId, tenKhoa);
                return;
            }

            using var uninterrupted = _cancellation.Use(CancellationToken.None);
            var result = await _reconciler.ReconcileCoreAsync(shipmentId, runId);
            if (result.Outcome == CodReconcileOutcome.Confirmed)
                tong.XacNhan++;
            else if (result.Outcome == CodReconcileOutcome.Failed)
                tong.ThatBai++;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "JOB {Job}: shipment={ShipmentId} LỖI khi đối soát COD — nhịp sau xét lại. [SHP-COD-RECON-LOI]", TenJob, shipmentId);
        }
    }

    /// <summary>Quét bù (a): dòng đã khớp đối soát mà sự kiện "đã giao" bị mất — cùng hàm miền với handler, mỗi dòng một UoW.</summary>
    private async Task<int> QuetDaKhopAsync(string providerCode)
    {
        List<Guid> ids;
        using (var uow = _uow.Begin(requiresNew: true, isTransactional: false))
        {
            var shipments = await _shipments.GetQueryableAsync();
            var q = (await _codRecords.GetQueryableAsync())
                .Where(r => r.Status == ShipmentCodRecordStatus.Pending && r.ReconLineId != null)
                .Join(shipments.Where(s => s.ProviderCode == providerCode && s.Status == ShipmentStatus.Delivered && s.ConfirmedAtUtc != null),
                    r => r.ShipmentId, s => s.Id, (r, s) => new { RecordId = r.Id, ShipmentId = s.Id, s.CreatedAtUtc })
                .OrderBy(x => x.CreatedAtUtc).ThenBy(x => x.ShipmentId)
                .Select(x => x.RecordId)
                .Take(MaxMoiNhip);
            ids = await _exec.ToListAsync(q);
            await uow.CompleteAsync();
        }

        var daThu = 0;
        foreach (var id in ids)
        {
            try
            {
                using var uow = _uow.Begin(requiresNew: true, isTransactional: true);
                var record = await _codRecords.GetAsync(id);
                var shipment = await _shipments.GetAsync(record.ShipmentId);
                if (!record.DanhGiaLaiKhiVanDonXacNhan(shipment))
                    continue;

                await _codRecords.UpdateAsync(record, autoSave: true);
                await _bus.PublishAsync(
                    CodEtoFactory.Collected(record, shipment, _guid.Create(), NowUtc(), _correlation.Get()), onUnitOfWorkComplete: true, useOutbox: true);
                await uow.CompleteAsync();

                daThu++;
                ShippingCodTelemetry.Collected(_metrics, shipment.ProviderCode, record.Amount);
                _logger.LogDebug("JOB {Job}: shipment={ShipmentId} đã thu theo đối soát (quét bù).", TenJob, record.ShipmentId);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LogLoiDong(ex, id);
            }
        }

        return daThu;
    }

    /// <summary>Quét bù (c): vận đơn huỷ/hoàn còn dòng <c>Pending</c> ⇒ <c>Cancelled</c>.</summary>
    private async Task<int> QuetHuyAsync(string providerCode)
    {
        List<Guid> ids;
        using (var uow = _uow.Begin(requiresNew: true, isTransactional: false))
        {
            var shipments = await _shipments.GetQueryableAsync();
            var q = (await _codRecords.GetQueryableAsync())
                .Where(r => r.Status == ShipmentCodRecordStatus.Pending)
                .Join(shipments.Where(s => s.ProviderCode == providerCode && (s.Status == ShipmentStatus.Cancelled || s.Status == ShipmentStatus.Returned)),
                    r => r.ShipmentId, s => s.Id, (r, s) => new { RecordId = r.Id, ShipmentId = s.Id, s.CreatedAtUtc })
                .OrderBy(x => x.CreatedAtUtc).ThenBy(x => x.ShipmentId)
                .Select(x => x.RecordId)
                .Take(MaxMoiNhip);
            ids = await _exec.ToListAsync(q);
            await uow.CompleteAsync();
        }

        var daHuy = 0;
        foreach (var id in ids)
        {
            try
            {
                using var uow = _uow.Begin(requiresNew: true, isTransactional: true);
                var record = await _codRecords.GetAsync(id);
                var shipment = await _shipments.GetAsync(record.ShipmentId);
                if (record.Status != ShipmentCodRecordStatus.Pending)
                    continue;

                record.HuyTheoVanDon(shipment);
                await _codRecords.UpdateAsync(record, autoSave: true);
                await uow.CompleteAsync();
                daHuy++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LogLoiDong(ex, id);
            }
        }

        return daHuy;
    }

    /// <summary>Luồng khác vừa ghi dòng này (<c>xmin</c>) là bình thường ⇒ bỏ nhịp; lỗi khác ⇒ <c>Error</c>.</summary>
    private void LogLoiDong(Exception ex, Guid recordId)
    {
        if (eCommerce.Kernel.Data.ViPhamRangBuocDb.LaXungDotDuLieu(ex))
            _logger.LogDebug("JOB {Job}: dòng COD {RecordId} bỏ lượt — luồng khác vừa ghi.", TenJob, recordId);
        else
            _logger.LogError(ex, "JOB {Job}: dòng COD {RecordId} LỖI khi quét bù — nhịp sau xét lại. [SHP-COD-RECON-LOI]", TenJob, recordId);
    }

    /// <summary>Tenant × hãng còn việc: yêu cầu <c>Unknown</c> hoặc một trong ba loại quét bù.</summary>
    private async Task<List<Nhom>> LietKeNhomAsync()
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        using (_dataFilter.Disable<IMultiTenant>())
        {
            var adjustments = await _adjustments.GetQueryableAsync();
            var records = await _codRecords.GetQueryableAsync();
            var q = (await _shipments.GetQueryableAsync())
                .Where(s => (s.ProviderTrackingCode != null && !records.Any(r => r.ShipmentId == s.Id))
                            || adjustments.Any(a => a.ShipmentId == s.Id && a.Status == CodAdjustmentStatus.Unknown)
                            || records.Any(r => r.ShipmentId == s.Id && r.Status == ShipmentCodRecordStatus.Pending
                                                && (s.Status == ShipmentStatus.Cancelled || s.Status == ShipmentStatus.Returned
                                                    || (r.ReconLineId != null && s.Status == ShipmentStatus.Delivered && s.ConfirmedAtUtc != null))))
                .Select(s => new { s.TenantId, s.ProviderCode })
                .Distinct();
            var rows = await _exec.ToListAsync(q);
            await uow.CompleteAsync();
            return rows.Select(r => new Nhom(r.TenantId, r.ProviderCode)).ToList();
        }
    }

    private async Task<long> TinhChuaThuAsync()
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        using (_dataFilter.Disable<IMultiTenant>())
        {
            var q = (await _codRecords.GetQueryableAsync()).Where(r => r.Status == ShipmentCodRecordStatus.Pending).Select(r => r.Amount);
            var tong = await _exec.SumAsync(q);
            await uow.CompleteAsync();
            return ShippingMoney.ToVndMinorUnits(tong);
        }
    }

    private static string TenTenant(Guid? tenantId) => tenantId?.ToString() ?? ShippingHubConsts.HostTenantKey;

    private DateTime NowUtc() => _clock.Now.ToUniversalTime();
}
