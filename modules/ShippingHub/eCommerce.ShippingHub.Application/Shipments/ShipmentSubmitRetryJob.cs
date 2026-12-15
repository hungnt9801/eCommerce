using System.Globalization;
using System.Text.Json;
using eCommerce.Kernel.Observability;
using eCommerce.Messaging.Idempotency;
using eCommerce.Sales;
using eCommerce.ShippingHub.Carriers;
using eCommerce.ShippingHub.Webhooks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>JOB THỬ LẠI TẠO VẬN ĐƠN</b> (<c>SHP-001-arch</c> §5.4, lát <c>W20-2h</c>) — phần việc của <see cref="ShipmentSubmitRetryWorker"/>. Mỗi tenant có vận đơn ở <c>SubmitFailed</c>/<c>Submitting</c>:
/// <list type="number">
/// <item>khoá <c>ShippingHubLockKeys.SubmitRetry(tenant)</c> SkipIfBusy (bận ⇒ log + <c>lock_skipped_total{module="shipping"}</c>), idempotency <c>RetrySubmit:{tenant}:{kỳ}</c>;</item>
/// <item>SQL chỉ lọc thô <c>Status ∈ {SubmitFailed, Submitting}</c>; <b>mọi</b> quyết định nhặt đi qua <see cref="ShipmentAttempts.JobDuocNhat"/> (D-511 — KHÔNG viết lại điều kiện <c>Rejected</c> ở đây);</item>
/// <item>mỗi vận đơn được nhặt: khoá <c>shipment-create</c> SkipIfBusy → đọc đơn (<c>IOrderShippingDirectory</c>; <c>null</c>/lỗi ⇒ giữ <c>SubmitFailed</c>, KHÔNG gọi hãng, 0 attempt, <c>SubmitAttemptCount</c> không đổi) →
/// dựng request (<c>note = null</c>, D-521 (1)) → Pha 2 (<c>@expected = SubmitFailed</c>) → gọi hãng → Pha 3 — dùng CHUNG <see cref="ShipmentSubmitPipeline"/> với đường HTTP;</item>
/// <item><c>Submitting</c> mồ côi quá <c>StuckSubmittingMinutes</c>: hãng có <see cref="IShippingCarrierLookup"/> ⇒ tra theo <c>ClientOrderCode</c> rồi Pha 3; KHÔNG có (GHN hôm nay) ⇒ cảnh báo + metric,
/// KHÔNG tự gọi lại hãng (SRS §12).</item>
/// </list>
/// 📌 Dưới khoá <c>shipment-create</c> (đường HTTP giữ khoá suốt Pha 2→3) một dòng <c>Submitting</c> chắc chắn là mồ côi — tuổi chỉ là biên an toàn thêm.
/// 📌 Gauge <c>shipping_shipments_pending_submit</c> = tổng mọi tenant ở nhịp này (đếm TRƯỚC khoá, nên nhịp bị bỏ vì khoá bận vẫn có số).
/// </summary>
public class ShipmentSubmitRetryJob : ITransientDependency
{
    public const string TenJob = "shipping-submit-retry";

    /// <summary>Phạm vi idempotency của job: khoá = <c>RetrySubmit</c> + <c>{tenant|host}:{kỳ}</c>.</summary>
    public const string ScopeIdempotency = "RetrySubmit";

    /// <summary>Trần số vận đơn nhặt thử lại / tenant / nhịp (phần còn lại để nhịp sau — tránh một nhịp vô hạn).</summary>
    public const int MaxThuLaiMoiNhip = 100;

    private readonly IRepository<Shipment, Guid> _shipments;
    private readonly IRepository<ShipmentCreateAttempt, Guid> _attempts;
    private readonly IRepository<ShpCarrier, Guid> _carriers;
    private readonly IOrderShippingDirectory _orders;
    private readonly ShipmentRequestBuilder _builder;
    private readonly IShippingCarrierProviderFactory _factory;
    private readonly IOptionsMonitor<ShippingHubOptions> _options;
    private readonly IAbpDistributedLock _lock;
    private readonly IIdempotencyGuard _guard;
    private readonly IDistributedEventBus _bus;
    private readonly ICorrelationIdProvider _correlation;
    private readonly IUnitOfWorkManager _uowManager;
    private readonly ICurrentTenant _tenant;
    private readonly IDataFilter _dataFilter;
    private readonly IAsyncQueryableExecuter _exec;
    private readonly ISettingProvider _settings;
    private readonly IClock _clock;
    private readonly IGuidGenerator _guid;
    private readonly ILogger<ShipmentSubmitRetryJob> _logger;
    private readonly eCommerceMetrics? _metrics;

    public ShipmentSubmitRetryJob(
        IRepository<Shipment, Guid> shipments,
        IRepository<ShipmentCreateAttempt, Guid> attempts,
        IRepository<ShpCarrier, Guid> carriers,
        IOrderShippingDirectory orders,
        ShipmentRequestBuilder builder,
        IShippingCarrierProviderFactory factory,
        IOptionsMonitor<ShippingHubOptions> options,
        IAbpDistributedLock distributedLock,
        IIdempotencyGuard guard,
        IDistributedEventBus bus,
        ICorrelationIdProvider correlation,
        IUnitOfWorkManager uowManager,
        ICurrentTenant tenant,
        IDataFilter dataFilter,
        IAsyncQueryableExecuter exec,
        ISettingProvider settings,
        IClock clock,
        IGuidGenerator guid,
        ILogger<ShipmentSubmitRetryJob> logger,
        eCommerceMetrics? metrics = null)
    {
        _shipments = shipments;
        _attempts = attempts;
        _carriers = carriers;
        _orders = orders;
        _builder = builder;
        _factory = factory;
        _options = options;
        _lock = distributedLock;
        _guard = guard;
        _bus = bus;
        _correlation = correlation;
        _uowManager = uowManager;
        _tenant = tenant;
        _dataFilter = dataFilter;
        _exec = exec;
        _settings = settings;
        _clock = clock;
        _guid = guid;
        _logger = logger;
        _metrics = metrics;
    }

    /// <summary>Một dòng của ảnh chụp thô (SQL lọc <c>Status</c>) — quyết định cuối do <see cref="ShipmentAttempts"/>.</summary>
    private sealed record Dong(Guid Id, Guid OrderId, ShipmentStatus Status, int SubmitAttemptCount, DateTime MocThoiGianUtc, IReadOnlyCollection<ShipmentAttemptResult> Attempts);

    /// <summary>Chu kỳ nhịp (giây) từ Setting <c>SubmitRetryPeriodSeconds</c>; hỏng/&lt; 1 ⇒ mặc định.</summary>
    public Task<int> DocChuKyGiayAsync()
        => DocIntAsync(ShippingHubSettingNames.SubmitRetryPeriodSeconds, ShippingHubSettingNames.Defaults.SubmitRetryPeriodSeconds);

    /// <summary>Một nhịp cho MỌI tenant còn vận đơn <c>SubmitFailed</c>/<c>Submitting</c>. Lỗi tenant này không chặn tenant khác. Trả số tenant lỗi.</summary>
    public async Task<int> ChayAsync()
    {
        var luc = _clock.Now.ToUniversalTime();
        var chuKy = await DocChuKyGiayAsync();
        var ky = ((long)(luc - DateTime.UnixEpoch).TotalSeconds / chuKy).ToString(CultureInfo.InvariantCulture);

        var tenants = await LietKeTenantAsync();
        long tongChoThuLai = 0;
        var tenantLoi = 0;
        var demDayDu = true;

        foreach (var tenantId in tenants)
        {
            try
            {
                using (_tenant.Change(tenantId))
                {
                    var (cho, loi) = await XuLyTenantAsync(tenantId, luc, ky);
                    tongChoThuLai += cho;
                    if (loi)
                        tenantLoi++;
                }
            }
            catch (Exception ex)
            {
                tenantLoi++;
                demDayDu = false; // không đếm được ⇒ KHÔNG ghi gauge (một số thấp giả còn tệ hơn số cũ).
                _logger.LogError(ex, "JOB {Job}: tenant {TenantId} kỳ {Ky} LỖI khi đọc danh sách vận đơn chờ. [SHP-RETRY-LOI]", TenJob, TenTenant(tenantId), ky);
            }
        }

        if (demDayDu)
            _metrics?.SetShippingShipmentsPendingSubmit(tongChoThuLai);

        return tenantLoi;
    }

    private async Task<List<Guid?>> LietKeTenantAsync()
    {
        using var uow = _uowManager.Begin(requiresNew: true);
        using (_dataFilter.Disable<IMultiTenant>())
        {
            var q = (await _shipments.GetQueryableAsync())
                .Where(s => s.Status == ShipmentStatus.SubmitFailed || s.Status == ShipmentStatus.Submitting)
                .Select(s => s.TenantId)
                .Distinct();
            var ds = await _exec.ToListAsync(q);
            await uow.CompleteAsync();
            return ds;
        }
    }

    private async Task<(long Cho, bool Loi)> XuLyTenantAsync(Guid? tenantId, DateTime luc, string ky)
    {
        var max = await DocIntAsync(ShippingHubSettingNames.MaxSubmitAttempts, ShippingHubSettingNames.Defaults.MaxSubmitAttempts);
        var dong = await ChupAsync();

        // Gauge: SubmitFailed còn trong diện job (vị từ D-511) + mọi Submitting.
        long cho = dong.Count(d => d.Status == ShipmentStatus.Submitting || ShipmentAttempts.JobDuocNhat(d.Status, d.SubmitAttemptCount, max, d.Attempts));

        if (dong.Count == 0)
            return (cho, false);

        try
        {
            var tenKhoa = ShippingHubLockKeys.SubmitRetry(tenantId);
            await using var giu = await _lock.TryAcquireAsync(tenKhoa, TimeSpan.Zero);
            if (giu is null)
            {
                _logger.LogWarning("JOB {Job}: bỏ nhịp tenant {TenantId} kỳ {Ky} — khoá {Khoa} đang bận (SkipIfBusy). [SHP-RETRY-SKIP]", TenJob, TenTenant(tenantId), ky, tenKhoa);
                GhiLockSkipped();
                return (cho, false);
            }

            var key = IdempotencyKey.Cua(ScopeIdempotency, $"{TenTenant(tenantId)}:{ky}");
            IdempotencyOutcome kq;
            // Guard đọc lười ⇒ cần UoW còn sống; KHÔNG transaction (bản ghi guard commit sớm — như đường HTTP).
            using (var uowGuard = _uowManager.Begin(requiresNew: true, isTransactional: false))
            {
                kq = await _guard.ThucThiAsync(
                    key,
                    JsonSerializer.Serialize(new { tenant = TenTenant(tenantId), ky }),
                    async _ =>
                    {
                        await XuLyDongAsync(tenantId, luc, max, dong);
                        return null;
                    });
                await uowGuard.CompleteAsync();
            }

            if (kq.LaPhatLai || kq.LaLoi)
            {
                _logger.LogInformation("JOB {Job}: tenant {TenantId} kỳ {Ky} — idempotency {Loai} ({Ma}) — không chạy lại. [SHP-RETRY-DAXONG]", TenJob, TenTenant(tenantId), ky, kq.Kind, kq.ErrorCode);
            }

            return (cho, false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "JOB {Job}: tenant {TenantId} kỳ {Ky} LỖI — lần chạy sau làm tiếp. [SHP-RETRY-LOI]", TenJob, TenTenant(tenantId), ky);
            return (cho, true);
        }
    }

    private async Task<List<Dong>> ChupAsync()
    {
        using var uow = _uowManager.Begin(requiresNew: true, isTransactional: false);
        var q = (await _shipments.GetQueryableAsync())
            .Where(s => s.Status == ShipmentStatus.SubmitFailed || s.Status == ShipmentStatus.Submitting)
            .OrderBy(s => s.CreatedAtUtc).ThenBy(s => s.Id)
            .Select(s => new { s.Id, s.OrderId, s.Status, s.SubmitAttemptCount, s.CreatedAtUtc });
        var rows = await _exec.ToListAsync(q);

        var ids = rows.Select(r => r.Id).ToList();
        var attempts = ids.Count == 0
            ? []
            : await _exec.ToListAsync((await _attempts.GetQueryableAsync())
                .Where(a => ids.Contains(a.ShipmentId))
                .Select(a => new { a.ShipmentId, a.Result, a.OccurredAtUtc }));
        await uow.CompleteAsync();

        var theoDon = attempts.GroupBy(a => a.ShipmentId).ToDictionary(g => g.Key, g => g.ToList());
        return rows.Select(r =>
        {
            theoDon.TryGetValue(r.Id, out var ds);
            var results = (IReadOnlyCollection<ShipmentAttemptResult>)(ds?.Select(a => a.Result).ToList() ?? []);
            // `Submitting` đã bắt đầu SAU lần tạo vận đơn và SAU attempt cuối ⇒ max(CreatedAtUtc, attempt cuối) là CẬN DƯỚI mốc bắt đầu (bảng chưa có cột mốc riêng).
            var moc = ds is { Count: > 0 } ? new[] { r.CreatedAtUtc, ds.Max(a => a.OccurredAtUtc) }.Max() : r.CreatedAtUtc;
            return new Dong(r.Id, r.OrderId, r.Status, r.SubmitAttemptCount, moc, results);
        }).ToList();
    }

    private async Task XuLyDongAsync(Guid? tenantId, DateTime luc, int max, List<Dong> dong)
    {
        var stuckPhut = await DocIntAsync(ShippingHubSettingNames.StuckSubmittingMinutes, ShippingHubSettingNames.Defaults.StuckSubmittingMinutes);
        var thuLai = 0;

        foreach (var d in dong)
        {
            try
            {
                if (d.Status == ShipmentStatus.SubmitFailed)
                {
                    if (!ShipmentAttempts.JobDuocNhat(d.Status, d.SubmitAttemptCount, max, d.Attempts))
                    {
                        // KHÔNG nhặt, KHÔNG gọi hãng (D-559). Toàn Rejected (D-511 a′, BR-SHP-001-028): chờ tạo lại Generation + 1 — Information, không 0104.
                        // Còn lại = vượt trần (0104): cảnh báo vận hành.
                        if (ShipmentAttempts.ChacChanHangChuaTao(d.Attempts))
                        {
                            _logger.LogInformation(
                                "JOB {Job}: shipment={ShipmentId} không được nhặt — mọi attempt Rejected, chờ tạo lại Generation + 1 (BR-SHP-001-028) (submitAttemptCount={Dem}, tối đa {Max}). [SHP-RETRY-TOAN-REJECTED]",
                                TenJob, d.Id, d.SubmitAttemptCount, max);
                            continue;
                        }

                        _logger.LogWarning(
                            "JOB {Job}: shipment={ShipmentId} không được nhặt — {Ma} (submitAttemptCount={Dem}, tối đa {Max}). [SHP-RETRY-VUOT-TRAN]",
                            TenJob, d.Id, ShippingHubErrorCodes.SubmitAttemptsExceeded, d.SubmitAttemptCount, max);
                        continue;
                    }

                    if (thuLai >= MaxThuLaiMoiNhip)
                        continue; // để nhịp sau

                    thuLai++;
                    await ThuLaiAsync(tenantId, d, max);
                }
                else if (d.Status == ShipmentStatus.Submitting && luc - d.MocThoiGianUtc >= TimeSpan.FromMinutes(stuckPhut))
                {
                    await XuLySubmittingMoCoiAsync(tenantId, d);
                }
            }
            catch (Exception ex)
            {
                // Lỗi một vận đơn không chặn các vận đơn khác; KHÔNG ném ra vòng lặp.
                _logger.LogError(ex, "JOB {Job}: shipment={ShipmentId} LỖI không lường trước — giữ nguyên trạng thái, nhịp sau xét lại. [SHP-RETRY-LOI]", TenJob, d.Id);
            }
        }
    }

    private async Task<(Shipment? S, ShpCarrier? Carrier, IReadOnlyCollection<ShipmentAttemptResult> Attempts)> DocLaiAsync(Guid shipmentId, string? providerCode = null)
    {
        using var uow = _uowManager.Begin(requiresNew: true, isTransactional: false);
        var s = await _shipments.FindAsync(shipmentId);
        ShpCarrier? carrier = null;
        IReadOnlyCollection<ShipmentAttemptResult> results = [];
        if (s is not null)
        {
            var code = s.ProviderCode;
            carrier = await _carriers.FindAsync(c => c.ProviderCode == code);
            results = await _exec.ToListAsync((await _attempts.GetQueryableAsync()).Where(a => a.ShipmentId == shipmentId).Select(a => a.Result));
        }

        await uow.CompleteAsync();
        return (s, carrier, results);
    }

    private async Task ThuLaiAsync(Guid? tenantId, Dong d, int max)
    {
        var tenKhoa = ShippingHubLockKeys.ShipmentCreate(tenantId, d.OrderId);
        await using var giu = await _lock.TryAcquireAsync(tenKhoa, TimeSpan.Zero);
        if (giu is null)
        {
            _logger.LogInformation("JOB {Job}: shipment={ShipmentId} bỏ lượt — khoá {Khoa} đang bận (SkipIfBusy). [SHP-RETRY-SKIP]", TenJob, d.Id, tenKhoa);
            GhiLockSkipped();
            return;
        }

        // Đọc MỚI dưới khoá (đã đổi trạng thái giữa chừng ⇒ bỏ).
        var (s, carrier, results) = await DocLaiAsync(d.Id);
        if (s is null || !ShipmentAttempts.JobDuocNhat(s.Status, s.SubmitAttemptCount, max, results))
            return;

        var providerCode = s.ProviderCode;
        var opts = _options.CurrentValue.GetProvider(providerCode);
        if (carrier is null || !carrier.IsEnabled || opts is null || !opts.Enabled || !_factory.IsSupported(providerCode))
        {
            GiuSubmitFailed(s, providerCode, "hãng chưa sẵn sàng (0101)", CarrierFailureKind.Configuration);
            return;
        }

        // Đọc đơn — D-131 (4): null/lỗi đọc ⇒ giữ SubmitFailed, KHÔNG gọi hãng, 0 attempt, SubmitAttemptCount không đổi.
        OrderShippingSourceDto? order;
        try
        {
            order = await _orders.GetAsync(s.OrderId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "JOB {Job}: shipment={ShipmentId} không đọc được đơn — giữ SubmitFailed, 0 lời gọi hãng. [SHP-RETRY-DON]", TenJob, s.Id);
            return;
        }

        if (order is null)
        {
            _logger.LogWarning("JOB {Job}: shipment={ShipmentId} không còn đơn trong tenant — giữ SubmitFailed, 0 lời gọi hãng. [SHP-RETRY-DON]", TenJob, s.Id);
            return;
        }

        var correlationId = _correlation.Get() ?? Guid.NewGuid().ToString("N");
        CarrierCreateShipmentRequest request;
        try
        {
            ShipmentRequestBuilder.EnsureFromAddressConfigured(providerCode, opts, carrier.AddressModel);
            CarrierAddressModels.EnsureTuongThich(providerCode, carrier.AddressModel, opts.AddressModel);
            request = await _builder.BuildAsync(s, opts, carrier.AddressModel, order.Lines, note: null, correlationId); // D-521 (1): note = null.
        }
        catch (BusinessException ex)
        {
            // D-131 (4): lỗi dựng ⇒ giữ SubmitFailed, SubmitAttemptCount không đổi, 0 attempt.
            if (ShippingTelemetry.IsInvalidAddressCode(ex.Code))
                ShippingTelemetry.InvalidAddress(_metrics, providerCode);
            else
                ShippingTelemetry.CarrierCallFailed(_metrics, providerCode, CarrierFailureKind.Configuration);

            _logger.LogWarning("JOB {Job}: shipment={ShipmentId} provider={Provider} không dựng được request ({Ma}) — giữ SubmitFailed, 0 lời gọi hãng. [SHP-RETRY-REQUEST]", TenJob, s.Id, providerCode, ex.Code);
            return;
        }

        var canonical = ShipmentRequestBuilder.CanonicalPayloadJson(request);
        var payloadHash = ShipmentRequestBuilder.PayloadHash(canonical);
        var pipeline = DungPipeline();

        // UoW ngoài KHÔNG transaction (guard idempotency đọc lười cần UoW sống; lời gọi hãng nằm NGOÀI mọi transaction). Mỗi pha ghi tự mở UoW requiresNew.
        using var uowNgoai = _uowManager.Begin(requiresNew: true, isTransactional: false);
        int attemptNo;
        try
        {
            attemptNo = await pipeline.MarkSubmittingAsync(s.Id, ShipmentStatus.SubmitFailed, max); // @expected = SubmitFailed.
        }
        catch (BusinessException ex)
        {
            _logger.LogWarning("JOB {Job}: shipment={ShipmentId} Pha 2 bị từ chối ({Ma}) — luồng khác đã ghi / vượt trần; bỏ. [SHP-RETRY-PHA2]", TenJob, s.Id, ex.Code);
            return;
        }

        var provider = _factory.Get(providerCode);
        ShipmentCallOutcome chay;
        try
        {
            chay = await pipeline.CallCarrierAndCommitAsync(provider, providerCode, s.Id, s.OrderId, s.Generation, attemptNo, request, canonical, payloadHash, correlationId);
        }
        catch (BusinessException ex)
        {
            // Pha 3 NÉM 0105 (đã có luồng khác ghi) — không mất dấu: UoW Pha 3 rollback nguyên khối.
            _logger.LogWarning("JOB {Job}: shipment={ShipmentId} attempt={AttemptNo} Pha 3 bị từ chối ({Ma}). [SHP-RETRY-PHA3]", TenJob, s.Id, attemptNo, ex.Code);
            return;
        }

        await uowNgoai.CompleteAsync();
        GhiKetQua(s, providerCode, attemptNo, chay);
    }

    private void GhiKetQua(Shipment s, string providerCode, int attemptNo, ShipmentCallOutcome chay)
    {
        if (chay.BiChanIdempotency)
            return; // đã log Warning trong pipeline; giữ Submitting cho nhịp sau.

        var map = chay.Map!;
        if (map.LaThanhCong)
        {
            _logger.LogInformation("JOB {Job}: shipment={ShipmentId} attempt={AttemptNo} thử lại THÀNH CÔNG ({Result}).", TenJob, s.Id, attemptNo, map.Result);
            if (map.Result == ShipmentAttemptResult.DuplicateIgnored)
                ShippingTelemetry.DuplicateIgnored(_metrics, providerCode);

            if (chay.Pha3?.EstimatedShippingFee is { } uocTinh && map.Fee is { } phiThat && uocTinh != phiThat)
            {
                _logger.LogWarning("Lệch phí so ước tính shipment={ShipmentId} provider={Provider}.", s.Id, providerCode);
                ShippingTelemetry.FeeDiscrepancy(_metrics, providerCode);
            }

            return;
        }

        _logger.LogWarning("JOB {Job}: shipment={ShipmentId} attempt={AttemptNo} thử lại THẤT BẠI code={FailureCode} kind={Kind}.", TenJob, s.Id, attemptNo, map.FailureCode, map.EtoKind);
        ShippingTelemetry.CarrierCallFailed(_metrics, providerCode, map.EtoKind);
    }

    private void GiuSubmitFailed(Shipment s, string providerCode, string lyDo, CarrierFailureKind kind)
    {
        ShippingTelemetry.CarrierCallFailed(_metrics, providerCode, kind);
        _logger.LogWarning("JOB {Job}: shipment={ShipmentId} provider={Provider} {LyDo} — giữ SubmitFailed, 0 lời gọi hãng. [SHP-RETRY-HANG]", TenJob, s.Id, providerCode, lyDo);
    }

    private async Task XuLySubmittingMoCoiAsync(Guid? tenantId, Dong d)
    {
        var tenKhoa = ShippingHubLockKeys.ShipmentCreate(tenantId, d.OrderId);
        await using var giu = await _lock.TryAcquireAsync(tenKhoa, TimeSpan.Zero);
        if (giu is null)
        {
            // Đường HTTP đang giữ khoá (Pha 2→3 còn chạy) ⇒ KHÔNG phải mồ côi.
            GhiLockSkipped();
            return;
        }

        var (s, _, _) = await DocLaiAsync(d.Id);
        if (s is null || s.Status != ShipmentStatus.Submitting)
            return;

        var lookup = _factory.TryGetLookup(s.ProviderCode);
        if (lookup is null)
        {
            // GHN hôm nay: API tra chưa xác minh (R3-2) ⇒ KHÔNG tự gọi lại hãng (SRS §12); chỉ báo vận hành. Gauge vẫn đếm dòng này.
            ShippingTelemetry.CarrierCallFailed(_metrics, s.ProviderCode, CarrierFailureKind.Configuration);
            _logger.LogWarning(
                "JOB {Job}: shipment={ShipmentId} provider={Provider} Submitting MỒ CÔI (attempt={AttemptNo}) — hãng không có API tra; KHÔNG tự gọi lại, cần vận hành xử lý thủ công. [SHP-SUBMITTING-MO-COI]",
                TenJob, s.Id, s.ProviderCode, s.SubmitAttemptCount);
            return;
        }

        CarrierLookupResult tra;
        try
        {
            tra = await lookup.LookupByClientOrderCodeAsync(s.ClientOrderCode);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "JOB {Job}: shipment={ShipmentId} provider={Provider} tra hãng NÉM — giữ Submitting. [SHP-SUBMITTING-MO-COI]", TenJob, s.Id, s.ProviderCode);
            return;
        }

        if (!tra.Success)
        {
            ShippingTelemetry.CarrierCallFailed(_metrics, s.ProviderCode, tra.FailureKind);
            _logger.LogWarning("JOB {Job}: shipment={ShipmentId} provider={Provider} tra hãng thất bại code={FailureCode} — giữ Submitting. [SHP-SUBMITTING-MO-COI]", TenJob, s.Id, s.ProviderCode, tra.FailureCode);
            return;
        }

        // Hãng xác nhận: CÓ vận đơn ⇒ như "đã tồn tại" (S17); KHÔNG có ⇒ lỗi tạm thời (Pha 3 → SubmitFailed, nhịp sau thử lại có chủ đích).
        var ketQua = tra.Found
            ? new CarrierCreateShipmentResult(true, true, tra.ProviderTrackingCode, tra.ActualShippingFee, tra.CurrencyCode, null, null, null, CarrierFailureKind.None, null)
            : new CarrierCreateShipmentResult(false, false, null, null, null, null, null, ShippingHubErrorCodes.CarrierRejected, CarrierFailureKind.Transient, "Hãng xác nhận chưa có vận đơn với mã này.");

        var correlationId = _correlation.Get() ?? Guid.NewGuid().ToString("N");
        try
        {
            var chay = await DungPipeline().CommitMappedAsync(
                s.Id, s.SubmitAttemptCount, ketQua, ShipmentRequestBuilder.PayloadHash($"lookup|{s.ClientOrderCode}"), 0, correlationId);
            GhiKetQua(s, s.ProviderCode, s.SubmitAttemptCount, chay);
        }
        catch (BusinessException ex)
        {
            _logger.LogWarning("JOB {Job}: shipment={ShipmentId} Pha 3 sau tra hãng bị từ chối ({Ma}). [SHP-RETRY-PHA3]", TenJob, s.Id, ex.Code);
        }
    }

    private ShipmentSubmitPipeline DungPipeline()
        => new(_shipments, _attempts, _guard, _bus, _uowManager, _guid, _clock, _tenant, _logger);

    private void GhiLockSkipped()
        => ShippingWebhookTelemetry.LockSkipped(_metrics); // BR-014: lỗi metric không lan ra nghiệp vụ

    private static string TenTenant(Guid? tenantId) => tenantId?.ToString() ?? "host";

    private async Task<int> DocIntAsync(string ten, int macDinh)
    {
        var raw = await _settings.GetOrNullAsync(ten);
        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) && v >= 1 ? v : macDinh;
    }
}
