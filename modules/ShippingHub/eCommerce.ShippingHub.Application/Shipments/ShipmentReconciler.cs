using System.Globalization;
using System.Text.Json;
using eCommerce.Kernel.Data;
using eCommerce.Kernel.Observability;
using eCommerce.Messaging.Idempotency;
using eCommerce.ShippingHub.Carriers;
using eCommerce.ShippingHub.Webhooks;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>B3 — ĐỐI SOÁT MỘT VẬN ĐƠN</b> (<c>SHP-002-arch</c> §5.3, lát <c>W21-2d</c>) — CÙNG một code cho job <c>ShipmentReconcileJob</c> và đường tay <c>TriggerReconcileAsync</c> (không có đường logic thứ hai).
/// Chạy trong <c>CurrentTenant</c> của vận đơn (bên gọi tự <c>Change(tenantId)</c>).
///
/// 🔒 <b>Khoá do BÊN GỌI giữ</b>: nếu <c>Status = Created</c> bên gọi (vòng job / <c>TriggerReconcileAsync</c>) đã giành <c>ShippingHubLockKeys.ShipmentCreate</c> (chờ 0) TRƯỚC khi gọi hàm này;
/// <see cref="ReconcileAsync"/> <b>không</b> tự xin khoá (tránh xin hai lần) và <b>không</b> tự bọc guard idempotency (đường tay bọc ngoài — <c>D-540</c>). Vì vậy <c>Busy</c> không do lớp này trả.
///
/// Thứ tự: (1) đọc vận đơn ngoài giao dịch, kiểm <see cref="ShipmentDeliveryStateMachine.IsReconcileEligible"/> (phòng thủ — job đã lọc, đường tay kiểm trước khoá) ⇒ <c>NotEligible</c>;
/// (2) <c>TryGetStatusReader</c> null ⇒ <c>NotSupported</c> (log <c>Warning</c> + <c>shipping_reconcile_failed_total</c>, 0 đổi dữ liệu); (3) gọi hãng <b>NGOÀI</b> transaction;
/// (4) thất bại / "không tìm thấy" ⇒ UoW <c>requiresNew</c> riêng: <c>ReconcileAttemptCount++</c> + <c>FailureReason</c> đã che, chạm <c>MaxReconcileAttempts</c> ⇒ <c>Discrepancy</c> + cảnh báo ⇒ <c>CarrierFailed</c>;
/// (5) thành công ⇒ <b>mỗi vận đơn MỘT UoW</b> <c>Begin(requiresNew: true, isTransactional: true)</c> (không lồng, không gộp lô): dòng sổ <c>reconcile:{runId}:{shipmentId:N}</c> chèn thẳng ở trạng thái cuối +
/// <c>ApplyProviderEvent(Reconciliation)</c> + <c>ClearPendingConfirm</c>/<c>WebhookOnly</c> + <c>AmountMismatch</c> + outbox ETO, tất cả cùng giao dịch.
///
/// Hai lớp <c>23505</c> bắt THEO TÊN ngay trong lớp này (trước mọi guard — bài học <c>25P02</c>, §5.2 bước 9): <c>UX_ShpShipmentEvents_…</c> (dòng đối soát cùng khoá đã có) ⇒ <c>Unchanged</c> + <c>IsReplay</c>;
/// hai unique của <c>ShpDiscrepancies</c> ⇒ đọc lại dòng mở ở UoW mới: có ⇒ <c>DiscrepancyFound</c>, không ⇒ <c>Unchanged</c>. Cả hai: giao dịch vận đơn đã rollback (trạng thái + outbox), 0 lỗi DB lọt ra API.
/// <c>xmin</c> lệch (webhook ghi cùng lúc, E7) KHÔNG phải outcome ⇒ NÉM <c>BusinessException(0205)</c> (<c>reason = ConcurrencyConflict</c>; job bỏ vận đơn, đường tay trả 409).
///
/// 🚫 P10: class public, DI transient, KHÔNG <c>IApplicationService</c>, KHÔNG <c>[RemoteService]</c> ⇒ không sinh route. Log/metric KHÔNG kèm payload (BR-006); lỗi metric không lan (BR-014).
/// </summary>
public class ShipmentReconciler : ITransientDependency
{
    private readonly IRepository<Shipment, Guid> _shipments;
    private readonly IRepository<ShipmentEvent, Guid> _events;
    private readonly IUnitOfWorkManager _uow;
    private readonly IShippingCarrierProviderFactory _factory;
    private readonly CarrierStatusMapper _mapper;
    private readonly ShipmentDiscrepancyWriter _discrepancyWriter;
    private readonly IDistributedEventBus _bus;
    private readonly IGuidGenerator _guid;
    private readonly IClock _clock;
    private readonly ISettingProvider _settings;
    private readonly ICorrelationIdProvider _correlation;
    private readonly ILogger<ShipmentReconciler> _logger;
    private readonly eCommerceMetrics? _metrics;

    public ShipmentReconciler(
        IRepository<Shipment, Guid> shipments,
        IRepository<ShipmentEvent, Guid> events,
        IUnitOfWorkManager uow,
        IShippingCarrierProviderFactory factory,
        CarrierStatusMapper mapper,
        ShipmentDiscrepancyWriter discrepancyWriter,
        IDistributedEventBus bus,
        IGuidGenerator guid,
        IClock clock,
        ISettingProvider settings,
        ICorrelationIdProvider correlation,
        ILogger<ShipmentReconciler> logger,
        eCommerceMetrics? metrics = null)
    {
        _shipments = shipments;
        _events = events;
        _uow = uow;
        _factory = factory;
        _mapper = mapper;
        _discrepancyWriter = discrepancyWriter;
        _bus = bus;
        _guid = guid;
        _clock = clock;
        _settings = settings;
        _correlation = correlation;
        _logger = logger;
        _metrics = metrics;
    }

    private sealed record Snapshot(Guid Id, Guid? TenantId, string ProviderCode, string? TrackingCode, ShipmentStatus Status, ShipmentStatus? Pending);

    private sealed record Lech(
        ShipmentDiscrepancyKind Kind,
        ShipmentStatus Expected,
        ShipmentStatus? Actual,
        decimal? ExpectedAmount = null,
        decimal? ActualAmount = null,
        string? Currency = null,
        string? ActualCurrency = null);

    private sealed class RunState
    {
        /// <summary>Loại lệch mà <c>23505</c> của <c>ShpDiscrepancies</c> xảy ra khi ghi (writer đã cập nhật <c>LastSeenAtUtc</c> nếu có dòng mở rồi ném lại).</summary>
        public ShipmentDiscrepancyKind? RaceKind { get; set; }
    }

    /// <param name="shipmentId">Vận đơn (dưới <c>CurrentTenant</c> hiện tại).</param>
    /// <param name="runId">Job: <c>yyyyMMddHHmm</c> · tay: <c>man:yyyyMMddHHmm</c> (<see cref="ShipmentEventKeys"/>); ≤ 40 ký tự.</param>
    /// <exception cref="EntityNotFoundException">Không thấy vận đơn dưới tenant hiện tại.</exception>
    /// <exception cref="BusinessException"><c>eCommerce:Shipping:0205</c> (<c>reason = ConcurrencyConflict</c>) khi <c>xmin</c> lệch lúc commit (E7) — rollback, không phải outcome.</exception>
    /// <exception cref="Exception">Mọi lỗi DB/hạ tầng KHÁC hai nhóm <c>23505</c> trên — để bên gọi (job: bỏ vận đơn, đường tay: 500) xử lý.</exception>
    public async Task<ReconcileResultDto> ReconcileAsync(Guid shipmentId, string runId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);
        if (runId.Length > ShippingHubConsts.RunIdMaxLength)
            throw new ArgumentException($"RunId dài tối đa {ShippingHubConsts.RunIdMaxLength} ký tự.", nameof(runId));

        // ── Bước 1: đọc NGOÀI transaction + vị từ dùng chung ──
        var snap = await ReadSnapshotAsync(shipmentId, cancellationToken);
        if (!ShipmentDeliveryStateMachine.IsReconcileEligible(snap.Status, snap.TrackingCode))
        {
            _logger.LogInformation(
                "Vận đơn không đủ điều kiện đối soát — NotEligible, 0 gọi hãng. ShipmentId={ShipmentId} Status={Status} reason={Reason}",
                snap.Id, snap.Status, ShipmentDeliveryStateMachine.IsActive(snap.Status) ? "no_tracking_code" : "not_active");
            return Dto(snap.Id, snap.Status, snap.Pending, ShipmentReconcileOutcome.NotEligible, runId: null);
        }

        var provider = snap.ProviderCode.ToLowerInvariant();

        // ── Bước 2: cổng đọc trạng thái hãng (tuỳ chọn) ──
        var reader = _factory.TryGetStatusReader(snap.ProviderCode);
        if (reader is null)
        {
            _logger.LogWarning(
                "Hãng chưa có cổng đọc trạng thái (TryGetStatusReader = null) — NotSupported, 0 đổi dữ liệu. Provider={Provider} ShipmentId={ShipmentId} RunId={RunId}",
                provider, snap.Id, runId);
            OnReconcileFailed(provider);
            return Dto(snap.Id, snap.Status, snap.Pending, ShipmentReconcileOutcome.NotSupported, runId);
        }

        // ── Bước 3: gọi hãng NGOÀI transaction ──
        var result = await CallReaderAsync(reader, snap, provider, cancellationToken);

        try
        {
            if (!result.Success)
                return await RecordFailureAsync(snap, runId, result.FailureCode!, result.FailureMessage, cancellationToken);

            if (!result.Found)
            {
                // S20: hãng "không tìm thấy" ⇒ CarrierFailed + 0204, tính vào ReconcileAttemptCount, KHÔNG ghi lệch ngay (chỉ khi chạm trần).
                return await RecordFailureAsync(snap, runId, ShippingHubErrorCodes.ShipmentNotMatched, "Hãng không tìm thấy vận đơn.", cancellationToken);
            }

            return await ApplyAsync(snap, result, runId, cancellationToken);
        }
        catch (Exception ex) when (ViPhamRangBuocDb.LaXungDotDuLieu(ex))
        {
            // E7: `xmin` lệch (webhook ghi cùng lúc) — rollback đã xảy ra; không phải outcome.
            _logger.LogWarning(
                "Đối soát gặp xung đột đồng thời (xmin) — rollback. Provider={Provider} ShipmentId={ShipmentId} RunId={RunId}",
                provider, snap.Id, runId);
            throw new BusinessException(ShippingHubErrorCodes.DeliveryStatusTransitionInvalid, innerException: ex)
                .WithData("shipmentId", snap.Id)
                .WithData("reason", "ConcurrencyConflict");
        }
    }

    // ═════════════════════════════════════ Bước 1, 3 ═════════════════════════════════════

    private async Task<Snapshot> ReadSnapshotAsync(Guid shipmentId, CancellationToken ct)
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        var s = await _shipments.FindAsync(shipmentId, cancellationToken: ct)
                ?? throw new EntityNotFoundException(typeof(Shipment), shipmentId);
        await uow.CompleteAsync(ct);
        return new Snapshot(s.Id, s.TenantId, s.ProviderCode, s.ProviderTrackingCode, s.Status, s.PendingConfirmStatus);
    }

    /// <summary>Reader KHÔNG nên ném; nếu ném (lỗi lạ) ⇒ coi là lỗi tạm thời của hãng (<c>0113</c>) — fail-closed, đếm như thất bại. <see cref="OperationCanceledException"/> vẫn lan.</summary>
    private async Task<CarrierShipmentStatusResult> CallReaderAsync(IShippingCarrierStatusReader reader, Snapshot snap, string provider, CancellationToken ct)
    {
        try
        {
            return await reader.GetStatusAsync(snap.TrackingCode!, ct)
                   ?? CarrierShipmentStatusResult.Failure(CarrierFailureKind.Transient, ShippingHubErrorCodes.HangKhongPhanHoi, "Cổng đọc trạng thái trả null.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(
                "Cổng đọc trạng thái hãng ném ngoại lệ — coi là thất bại tạm thời. Provider={Provider} ShipmentId={ShipmentId} ExceptionType={ExceptionType}",
                provider, snap.Id, ex.GetType().Name);
            return CarrierShipmentStatusResult.Failure(
                CarrierFailureKind.Transient, ShippingHubErrorCodes.HangKhongPhanHoi, CarrierFailureMessageMasker.Apply(ex.Message));
        }
    }

    // ═════════════════════════════════════ Bước 4 — thất bại ═════════════════════════════════════

    private async Task<ReconcileResultDto> RecordFailureAsync(Snapshot snap, string runId, string failureCode, string? failureMessage, CancellationToken ct)
    {
        var provider = snap.ProviderCode.ToLowerInvariant();
        var masked = CarrierFailureMessageMasker.Apply(failureCode) ?? failureCode;
        var code = masked.Length <= ShippingHubConsts.FailureCodeMaxLength ? masked : masked[..ShippingHubConsts.FailureCodeMaxLength];
        var reason = CarrierFailureMessageMasker.Apply(string.IsNullOrWhiteSpace(failureMessage) ? code : $"{code}: {failureMessage}");

        var max = await ReadMaxAttemptsAsync();
        var state = new RunState();
        var status = snap.Status;
        var pending = snap.Pending;
        var reachedCeiling = false;
        var daDem = false;
        try
        {
            using var uow = _uow.Begin(requiresNew: true, isTransactional: true);
            var shipment = await _shipments.FindAsync(snap.Id, cancellationToken: ct)
                           ?? throw new EntityNotFoundException(typeof(Shipment), snap.Id);

            // Webhook có thể đã đưa vận đơn tới trạng thái hấp thụ trong lúc ta gọi hãng ⇒ không đếm thất bại trên vận đơn đã đóng.
            if (shipment.CoTheDoiSoat())
            {
                daDem = true;
                var count = shipment.RecordReconcileFailure(reason);
                await _shipments.UpdateAsync(shipment, cancellationToken: ct);

                if (count >= max)
                {
                    reachedCeiling = true;
                    await WriteDiscrepancyAsync(state, shipment, runId, new Lech(ShipmentDiscrepancyKind.StuckInTransit, shipment.Status, Actual: null), Now(), ct);
                }
            }

            status = shipment.Status;
            pending = shipment.PendingConfirmStatus;
            await uow.CompleteAsync(ct);
        }
        catch (Exception) when (state.RaceKind is not null)
        {
            // 23505 của ShpDiscrepancies ở nhánh trần: writer đã đánh dấu "thấy lại" (nếu có dòng mở); giao dịch (đếm + FailureReason) rollback — nhịp sau đếm lại. Không lọt ra API.
            _logger.LogInformation(
                "Lệch (chạm trần đối soát) trùng khoá ở nhánh thất bại — rollback lần đếm này, nhịp sau thử lại. Provider={Provider} ShipmentId={ShipmentId} RunId={RunId}",
                provider, snap.Id, runId);
        }

        OnReconcileFailed(provider);
        if (reachedCeiling)
        {
            _logger.LogWarning(
                "Đối soát vận đơn chạm MaxReconcileAttempts — ghi Discrepancy, job bỏ qua tới khi đối soát tay thành công. Provider={Provider} ShipmentId={ShipmentId} RunId={RunId} Max={Max} ErrorCode={ErrorCode}",
                provider, snap.Id, runId, max, code);
        }
        else if (daDem)
        {
            _logger.LogWarning(
                "Đối soát vận đơn: hãng trả lỗi/không tìm thấy — ReconcileAttemptCount tăng, thử lại nhịp sau. Provider={Provider} ShipmentId={ShipmentId} RunId={RunId} ErrorCode={ErrorCode}",
                provider, snap.Id, runId, code);
        }
        else
        {
            // D-547: webhook đã đưa vận đơn về hấp thụ TRONG LÚC gọi hãng (`!CoTheDoiSoat()` khi đọc lại) ⇒ KHÔNG đếm, không ghi FailureReason, không xét trần; outcome vẫn CarrierFailed.
            _logger.LogWarning(
                "Đối soát vận đơn: hãng trả lỗi/không tìm thấy nhưng vận đơn đã hấp thụ giữa chừng — ReconcileAttemptCount KHÔNG tăng. Provider={Provider} ShipmentId={ShipmentId} RunId={RunId} ErrorCode={ErrorCode}",
                provider, snap.Id, runId, code);
        }

        return Dto(snap.Id, status, pending, ShipmentReconcileOutcome.CarrierFailed, runId, failureCode: code);
    }

    // ═════════════════════════════════════ Bước 5 — thành công ═════════════════════════════════════

    private async Task<ReconcileResultDto> ApplyAsync(Snapshot snap, CarrierShipmentStatusResult result, string runId, CancellationToken ct)
    {
        var state = new RunState();
        var provider = snap.ProviderCode.ToLowerInvariant();
        try
        {
            return await ApplyInUnitOfWorkAsync(snap, result, runId, state, ct);
        }
        catch (Exception ex) when (ShippingHubViPhamRangBuoc.LaTrungTheoTen(ex, ShippingHubConsts.IndexNames.UxShipmentEventProviderEventId))
        {
            // Lớp hai (D-540 (A)(3)): dòng đối soát cùng (ProviderCode, reconcile:{runId}:{shipmentId}) đã có ⇒ UoW vận đơn đã dispose (rollback trạng thái + outbox + lệch); KHÔNG lỗi DB ra API.
            _logger.LogInformation(
                "Dòng sự kiện đối soát đã tồn tại (23505 UX_ShpShipmentEvents_…) — bản phát lại, Unchanged. Provider={Provider} ShipmentId={ShipmentId} RunId={RunId}",
                provider, snap.Id, runId);
            return Dto(snap.Id, snap.Status, snap.Pending, ShipmentReconcileOutcome.Unchanged, runId, isReplay: true);
        }
        catch (Exception) when (state.RaceKind is { } kind)
        {
            // Đường (i): UoW vận đơn đã dispose (rollback); writer đã cập nhật LastSeenAtUtc nếu có dòng mở. UoW MỚI đọc lại để phân loại.
            var open = await _discrepancyWriter.HasOpenAsync(snap.Id, kind, ct);
            if (!open)
            {
                _logger.LogInformation(
                    "Lệch trùng khoá …_RunId nhưng không có dòng mở (dòng cùng RunId đã xử lý) — bỏ qua, Unchanged. Provider={Provider} ShipmentId={ShipmentId} RunId={RunId} Kind={Kind}",
                    provider, snap.Id, runId, kind);
            }
            else
            {
                _logger.LogInformation(
                    "Lệch đang mở được thấy lại (23505 ShpDiscrepancies) — LastSeenAtUtc đã dời, trạng thái rollback, vận đơn được chọn lại nhịp sau. Provider={Provider} ShipmentId={ShipmentId} RunId={RunId} Kind={Kind}",
                    provider, snap.Id, runId, kind);
            }

            return Dto(
                snap.Id, snap.Status, snap.Pending,
                open ? ShipmentReconcileOutcome.DiscrepancyFound : ShipmentReconcileOutcome.Unchanged,
                runId);
        }
    }

    private async Task<ReconcileResultDto> ApplyInUnitOfWorkAsync(Snapshot snap, CarrierShipmentStatusResult result, string runId, RunState state, CancellationToken ct)
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: true);
        var now = Now();

        // Đọc lại trong UoW transactional — bản dùng để áp + `xmin`.
        var shipment = await _shipments.FindAsync(snap.Id, cancellationToken: ct)
                       ?? throw new EntityNotFoundException(typeof(Shipment), snap.Id);
        if (!shipment.CoTheDoiSoat())
        {
            // Webhook đã đưa vận đơn tới trạng thái hấp thụ trong lúc ta gọi hãng ⇒ không ghi gì.
            await uow.CompleteAsync(ct);
            _logger.LogInformation(
                "Vận đơn không còn đủ điều kiện đối soát sau khi gọi hãng — NotEligible, không ghi gì. ShipmentId={ShipmentId} Status={Status}",
                shipment.Id, shipment.Status);
            return Dto(shipment.Id, shipment.Status, shipment.PendingConfirmStatus, ShipmentReconcileOutcome.NotEligible, runId: null);
        }

        var provider = shipment.ProviderCode.ToLowerInvariant();
        var statusBefore = shipment.Status;
        var pendingBefore = shipment.PendingConfirmStatus;
        var code = result.ProviderStatusCode!;
        var occurred = NormalizeUtc(result.ProviderOccurredAtUtc);

        // Dòng sổ đối soát: ProviderEventId = reconcile:{runId}:{shipmentId:N} (khoá chống trùng tầng transport); chèn THẲNG ở trạng thái cuối (DanhDau trong bộ nhớ trước InsertAsync).
        var hasCarrierReason = !string.IsNullOrWhiteSpace(result.Reason);
        var payloadJson = BuildPayloadJson(code, occurred, result.CodAmount, result.CodCurrency, hasCarrierReason);
        var ev = new ShipmentEvent(
            _guid.Create(),
            shipment.TenantId,
            shipment.ProviderCode,
            ShipmentEventKeys.Reconcile(runId, shipment.Id),
            shipment.ProviderTrackingCode,
            code,
            occurred,
            now,
            CanonicalJsonHasher.Bam(payloadJson),
            CanonicalJsonHasher.PhienBanHienHanh,
            ShipmentWebhookPayloadMasker.Apply(payloadJson) ?? string.Empty,
            sourceIp: null,
            correlationId: Truncate(_correlation.Get() ?? Guid.NewGuid().ToString("N"), ShippingHubConsts.CorrelationIdMaxLength));

        var mapped = await _mapper.ResolveAsync(shipment.ProviderCode, code, occurred ?? now, ct);
        var lech = new List<Lech>();
        ProviderEventDecision? decision = null;

        if (mapped is null)
        {
            // D-541 #9: Rejected + 0210 + Discrepancy(UnmappedStatusCode) (không có ActualStatus — mã thô truy qua dòng sự kiện reconcile:…).
            ev.DanhDau(ShipmentEventStatus.Rejected, ShippingHubErrorCodes.UnmappedProviderStatus, null, now);
            lech.Add(new Lech(ShipmentDiscrepancyKind.UnmappedStatusCode, statusBefore, Actual: null));
            _logger.LogWarning(
                "Đối soát: mã trạng thái hãng KHÔNG ánh xạ được — dòng sự kiện Rejected. Provider={Provider} ShipmentId={ShipmentId} RunId={RunId} ProviderStatusCode={ProviderStatusCode} ErrorCode={ErrorCode}",
                provider, shipment.Id, runId, code, ShippingHubErrorCodes.UnmappedProviderStatus);
        }
        else
        {
            var target = mapped.InternalStatus;

            // D-550 (2): đích kết thúc Delivered/Returned mà dòng ánh xạ hiệu lực CHƯA được duyệt là "xác nhận cuối" (IsConfirmedByCarrier = false) ⇒ đối soát KHÔNG được xác nhận (BR-004, ảnh hưởng tiền):
            // đi nguồn Pull ⇒ PendingConfirmation/IgnoredStale/Unchanged — 0 ConfirmedAtUtc, 0 ETO Delivered/Returned, StatusSource không đổi. Đích khác không đọc cờ.
            var source = ShipmentStatusSource.Reconciliation;
            if (target is ShipmentStatus.Delivered or ShipmentStatus.Returned && !mapped.IsConfirmedByCarrier)
            {
                source = ShipmentStatusSource.Pull;
                _logger.LogWarning(
                    "Đối soát: mã hãng chưa được duyệt là xác nhận cuối — không xác nhận, chỉ ghi nhận chờ. Provider={Provider} ShipmentId={ShipmentId} RunId={RunId} ProviderStatusCode={ProviderStatusCode} Target={Target}",
                    provider, shipment.Id, runId, code, target);
            }

            // D-551 A2: mốc hãng ở TƯƠNG LAI so với lúc ta nhận (now) — Shipment kẹp mốc #14, cột sổ giữ nguyên; chỉ quan sát (0 metric, log không PII).
            if (occurred is { } hangBao && hangBao > now + Shipment.ProviderClockSkewWarnThreshold)
            {
                _logger.LogWarning(
                    "Đối soát: mốc thời gian của hãng ở TƯƠNG LAI so với lúc nhận (> ngưỡng) — mốc #14 bị kẹp về thời điểm nhận. Provider={Provider} ShipmentId={ShipmentId} RunId={RunId} SkewSeconds={SkewSeconds}",
                    provider, shipment.Id, runId, (long)(hangBao - now).TotalSeconds);
            }

            try
            {
                // D-546 (1): `Reason` của reader chỉ là CỜ (không lưu/log) — thiếu ⇒ ApplyProviderEvent NÉM 0205 MissingCarrierReason (fail-closed, cạnh #4).
                decision = shipment.ApplyProviderEvent(target, source, code, occurred, now, hasCarrierReason: hasCarrierReason, nowUtc: now);
                ev.DanhDau(decision.EventStatus, null, target, now);
            }
            catch (BusinessException be) when (be.Code == ShippingHubErrorCodes.DeliveryStatusTransitionInvalid)
            {
                ev.DanhDau(ShipmentEventStatus.Rejected, ShippingHubErrorCodes.DeliveryStatusTransitionInvalid, target, now);
                if (!string.Equals(be.Data["reason"] as string, "MissingCarrierReason", StringComparison.Ordinal))
                    lech.Add(new Lech(ShipmentDiscrepancyKind.StatusMismatch, statusBefore, target));

                _logger.LogError(
                    "Đối soát: chuyển trạng thái vận đơn KHÔNG hợp lệ — dòng sự kiện Rejected. Provider={Provider} ShipmentId={ShipmentId} RunId={RunId} From={From} To={To} ErrorCode={ErrorCode}",
                    provider, shipment.Id, runId, statusBefore, target, ShippingHubErrorCodes.DeliveryStatusTransitionInvalid);
            }

            // D-546 (6): hãng KHÔNG xác nhận điều webhook đã báo (đang chờ Delivered/Returned mà trạng thái hãng đã ánh xạ ≠ trạng thái chờ) ⇒ xoá trạng thái chờ + Discrepancy(WebhookOnly) — KỂ CẢ khi ApplyProviderEvent NÉM 0205
            // (decision == null; `stale` = false vì #14 kiểm trước mọi lần ném). IgnoredStale ⇒ giữ chờ (tin cũ không đủ sức bác bỏ). Mã không ánh xạ được ⇒ nhánh `mapped is null` ở trên (chỉ UnmappedStatusCode).
            var stale = decision is { Kind: ProviderEventDecisionKind.IgnoredStale };
            if (!stale && pendingBefore is { } pending && target != pending)
            {
                if (shipment.PendingConfirmStatus is not null)
                    shipment.ClearPendingConfirm();
                lech.Add(new Lech(ShipmentDiscrepancyKind.WebhookOnly, pending, target));
            }
        }

        // COD lệch (BR-007, dung sai 0, cùng Currency — Money.Equals qua ShipmentCodComparer; khác loại tiền ⇒ lệch, không quy đổi).
        if (result.CodAmount is { } cod && result.CodCurrency is { } codCurrency
            && ShipmentCodComparer.IsMismatch(shipment.CodAmount, shipment.CodCurrency, cod, codCurrency))
        {
            lech.Add(new Lech(ShipmentDiscrepancyKind.AmountMismatch, shipment.Status, mapped?.InternalStatus, shipment.CodAmount, cod, shipment.CodCurrency, codCurrency));
        }

        shipment.RecordReconcileSuccess(now);
        await _shipments.UpdateAsync(shipment, cancellationToken: ct);

        // Chèn dòng sổ TRƯỚC mọi ghi lệch: 23505 UX_ShpShipmentEvents_… (lớp hai) lộ ở đây, trong chính UoW này, rồi ReconcileAsync bắt theo tên sau khi UoW dispose.
        await _events.InsertAsync(ev, autoSave: true, cancellationToken: ct);

        if (decision is not null)
        {
            foreach (var eto in ShipmentEtoFactory.ForProviderEvent(shipment, decision, ev))
                await _bus.PublishAsync(eto.GetType(), eto, onUnitOfWorkComplete: true, useOutbox: true);
        }

        foreach (var l in lech)
            await WriteDiscrepancyAsync(state, shipment, runId, l, now, ct);

        await uow.CompleteAsync(ct);

        // ── Sau commit: quan sát (không đếm giao dịch rollback) ──
        if (decision is { Kind: ProviderEventDecisionKind.Applied })
        {
            if (decision.SkippedSteps)
            {
                _logger.LogWarning(
                    "Đối soát: vận đơn chuyển tiến nhiều bước (mất webhook trung gian). Provider={Provider} ShipmentId={ShipmentId} RunId={RunId} From={From} To={To}",
                    provider, shipment.Id, runId, decision.FromStatus, decision.ToStatus);
                ShippingWebhookTelemetry.StatusSkipped(_metrics, provider, decision.FromStatus, decision.ToStatus);
            }

            // D-546 (5): đối soát ÁP đích kết thúc (Delivered/Returned) mà webhook chưa báo đúng đích đó (trạng thái chờ trước đó ≠ đích, gồm null) ⇒ webhook bị mất (TC-30). Đích hấp thụ ⇒ mỗi vận đơn ≤ 1 lần.
            if (decision.ToStatus is ShipmentStatus.Delivered or ShipmentStatus.Returned && pendingBefore != decision.ToStatus)
            {
                _logger.LogWarning(
                    "Đối soát đóng trạng thái kết thúc mà webhook chưa báo đúng đích — webhook bị mất. Provider={Provider} ShipmentId={ShipmentId} RunId={RunId} To={To}",
                    provider, shipment.Id, runId, decision.ToStatus);
                OnWebhookMissing(provider);
            }

            // D-567: nhánh Applied + Delivered chỉ có ở nguồn Reconciliation; mốc giao trống ⇔ mốc hãng trước lúc tạo vận đơn (Shipment.XacNhanDoiSoat).
            if (decision.ToStatus is ShipmentStatus.Delivered && shipment.ProviderDeliveredAtUtc is null)
            {
                _logger.LogWarning(
                    "Đối soát: mốc giao của hãng TRƯỚC lúc tạo vận đơn — không ghi mốc giao, báo cáo dùng thời điểm xác nhận. Provider={Provider} ShipmentId={ShipmentId} RunId={RunId}",
                    provider, shipment.Id, runId);
            }
        }
        else if (decision is { Kind: ProviderEventDecisionKind.IgnoredStale })
        {
            _logger.LogInformation(
                "Đối soát: trạng thái hãng cũ hơn mốc đã áp — IgnoredStale. Provider={Provider} ShipmentId={ShipmentId} RunId={RunId}",
                provider, shipment.Id, runId);
        }

        var outcome = lech.Count > 0
            ? ShipmentReconcileOutcome.DiscrepancyFound
            : decision is { Kind: ProviderEventDecisionKind.Applied }
                ? ShipmentReconcileOutcome.Applied
                : ShipmentReconcileOutcome.Unchanged;

        return Dto(shipment.Id, shipment.Status, shipment.PendingConfirmStatus, outcome, runId);
    }

    /// <summary>
    /// Ghi lệch qua writer (một cửa — BR-013); ETO <c>ShipmentDiscrepancyFoundEto</c> CHỈ khi chèn dòng MỚI. <c>23505</c> của <c>ShpDiscrepancies</c> (writer đã cập nhật <c>LastSeenAtUtc</c> ở UoW riêng và ném lại)
    /// được GHI NHẬN vào <paramref name="state"/> rồi ném tiếp để UoW vận đơn rollback; <see cref="ApplyAsync"/>/<see cref="RecordFailureAsync"/> phân loại sau khi UoW dispose.
    /// </summary>
    private async Task WriteDiscrepancyAsync(RunState state, Shipment shipment, string runId, Lech l, DateTime now, CancellationToken ct)
    {
        var candidate = new ShipmentDiscrepancy(
            _guid.Create(),
            shipment.TenantId,
            shipment.Id,
            runId,
            l.Kind,
            l.Expected,
            l.Actual,
            l.ExpectedAmount,
            l.ActualAmount,
            l.Currency,
            l.ActualCurrency,
            now);

        try
        {
            var written = await _discrepancyWriter.WriteAsync(candidate, shipment.ProviderCode, ct);
            if (written.IsNew)
                await _bus.PublishAsync(ShipmentEtoFactory.DiscrepancyFound(written.Row), onUnitOfWorkComplete: true, useOutbox: true);
        }
        catch (Exception ex) when (ShippingHubViPhamRangBuoc.LaTrungTheoTen(ex, ShippingHubConsts.IndexNames.UxDiscrepancyOpen)
                                   || ShippingHubViPhamRangBuoc.LaTrungTheoTen(ex, ShippingHubConsts.IndexNames.UxDiscrepancyRun))
        {
            state.RaceKind = l.Kind;
            throw;
        }
    }

    // ═════════════════════════════════════ Điểm phát metric (SAU commit / không có giao dịch) ═════════════════════════════════════

    /// <summary><c>shipping_reconcile_failed_total{provider}</c> — gọi hãng thất bại / "không tìm thấy" / <c>NotSupported</c>. Gọi SAU khi UoW thất bại đã commit/dispose (không phát khi rollback do <c>xmin</c>). Metric null ⇒ im lặng (BR-014).</summary>
    private void OnReconcileFailed(string provider) => ShippingWebhookTelemetry.ReconcileFailed(_metrics, provider);

    /// <summary><c>shipping_webhook_missing_total{provider}</c> — đối soát áp <c>Delivered</c>/<c>Returned</c> mà webhook chưa báo đúng đích (<c>D-546</c> (5)). Gọi SAU <c>CompleteAsync</c>.</summary>
    private void OnWebhookMissing(string provider) => ShippingWebhookTelemetry.WebhookMissing(_metrics, provider);

    // ═════════════════════════════════════ Tiện ích ═════════════════════════════════════

    private static ReconcileResultDto Dto(
        Guid shipmentId,
        ShipmentStatus status,
        ShipmentStatus? pending,
        ShipmentReconcileOutcome outcome,
        string? runId,
        string? failureCode = null,
        bool isReplay = false)
        => new()
        {
            ShipmentId = shipmentId,
            Outcome = outcome,
            Status = status,
            PendingConfirmStatus = pending,
            RunId = runId,
            FailureCode = failureCode,
            IsReplay = isReplay,
        };

    /// <summary>Thân tối thiểu, tất định của dòng sổ đối soát (mã trạng thái + mốc + COD hãng báo) — KHÔNG mã vận đơn/PII; vẫn đi qua masker (BR-006).</summary>
    private static string BuildPayloadJson(string statusCode, DateTime? occurredAtUtc, decimal? codAmount, string? codCurrency, bool hasCarrierReason)
        => JsonSerializer.Serialize(new
        {
            source = "reconcile",
            providerStatusCode = statusCode,
            providerOccurredAtUtc = occurredAtUtc?.ToString("O", CultureInfo.InvariantCulture),
            codAmount = codAmount?.ToString(CultureInfo.InvariantCulture),
            codCurrency,
            hasCarrierReason,
        });

    private static DateTime? NormalizeUtc(DateTime? value)
        => value is null
            ? null
            : value.Value.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
                : value.Value.ToUniversalTime();

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];

    private async Task<int> ReadMaxAttemptsAsync()
    {
        var raw = await _settings.GetOrNullAsync(ShippingHubSettingNames.MaxReconcileAttempts);
        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) && v >= 1
            ? v
            : ShippingHubSettingNames.Defaults.MaxReconcileAttempts;
    }

    private DateTime Now() => _clock.Now.ToUniversalTime();
}
