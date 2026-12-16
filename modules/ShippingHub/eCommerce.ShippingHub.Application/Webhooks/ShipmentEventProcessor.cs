using System.Runtime.ExceptionServices;
using System.Globalization;
using eCommerce.Kernel.Data;
using eCommerce.Kernel.Observability;
using eCommerce.Messaging.Idempotency;
using eCommerce.ShippingHub.Shipments;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.ShippingHub.Webhooks;

/// <summary>Kết cục một lần <see cref="ShipmentEventProcessor.ProcessAsync"/> (để job nhặt lại / test phân biệt; không lưu DB).</summary>
public enum ShipmentEventProcessOutcome
{
    /// <summary>Dòng đã ở trạng thái hấp thụ (≠ <c>Received</c>) — thoát.</summary>
    AlreadyProcessed = 0,

    /// <summary>Chưa tìm thấy vận đơn (A4) — giữ <c>Received</c>, <c>AttemptCount</c> KHÔNG đổi.</summary>
    DeferredNoShipment = 1,

    /// <summary>Vận đơn <c>Created</c> mà khoá <c>shipment-create</c> bận (<c>D-536</c> AQ1) — giữ <c>Received</c>, <c>AttemptCount</c> KHÔNG đổi, 0 bản ghi guard.</summary>
    DeferredLockBusy = 2,

    /// <summary>Guard báo <c>DangXuLy</c> (nơi khác đang xử lý cùng khoá) — giữ <c>Received</c>.</summary>
    DeferredInProgress = 3,

    /// <summary>Guard báo <c>TraVeKetQuaCu</c> — thoát, <c>result="duplicate"</c>.</summary>
    Duplicate = 4,

    Applied = 5,

    /// <summary>#17 — hãng báo cùng trạng thái: dòng <c>Applied</c>, 0 ETO.</summary>
    Unchanged = 6,

    IgnoredStale = 7,
    PendingConfirmation = 8,

    /// <summary>Dòng <c>Rejected</c> (<c>0205</c>/<c>0210</c>/xung đột payload) đã commit.</summary>
    Rejected = 9,

    /// <summary>E7 vượt <c>MaxEventProcessAttempts</c> ⇒ <c>Rejected</c> + <c>0205</c>.</summary>
    RejectedExhausted = 10,
}

/// <summary>
/// <b>B2 — XỬ LÝ MỘT SỰ KIỆN ĐÃ GHI VẾT</b> (<c>SHP-002-arch</c> §5.2 bước 0–9). <c>ProcessAsync(eventId)</c> chạy trong <c>CurrentTenant</c> của dòng sự kiện (bên gọi tự <c>Change(tenantId)</c> — §2.3);
/// không thấy dòng dưới tenant hiện tại ⇒ <see cref="EntityNotFoundException"/> (0 <c>IgnoreQueryFilters()</c>, B5). Dùng cột đã lưu ở B1 (<c>ProviderStatusCode</c>/<c>ProviderTrackingCode</c>/<c>ProviderOccurredAtUtc</c>) — KHÔNG parse lại
/// thân đã che (nợ #4; ngoại lệ DUY NHẤT: cờ "hãng có gửi lý do" cho <c>DeliveryFailed</c>, đọc qua <c>ParseAsync</c> của verifier, lỗi/không có verifier ⇒ coi là KHÔNG có lý do — fail-closed).
///
/// Thứ tự cố định (không vòng, <c>D-536</c> AQ1): <b>bước 0</b> đọc ngoài transaction → (chỉ khi <c>Created</c>) khoá <c>shipment-create</c> chờ 0 → UoW transactional → đọc lại → guard idempotency → ánh xạ → <c>ApplyProviderEvent</c> → cập nhật + outbox ETO.
/// Bận khoá / chưa khớp vận đơn KHÔNG phải lỗi xử lý ⇒ không <c>TangSoLanXuLy</c>. <c>23505</c> của <c>ShpDiscrepancies</c> được ghi nhận TRONG <c>xuLy</c> (guard có thể che bằng <c>25P02</c>) rồi ném lại sau khi tăng <c>AttemptCount</c> ở UoW riêng.
///
/// 🚫 P10: class public, DI transient, KHÔNG <c>IApplicationService</c>, KHÔNG <c>[RemoteService]</c> ⇒ không sinh route. Metric/log KHÔNG kèm payload (BR-006); lỗi metric không lan (BR-014).
/// </summary>
public class ShipmentEventProcessor : ITransientDependency
{
    private readonly IRepository<ShipmentEvent, Guid> _events;
    private readonly IRepository<Shipment, Guid> _shipments;
    private readonly IAsyncQueryableExecuter _exec;
    private readonly IUnitOfWorkManager _uow;
    private readonly IAbpDistributedLock _lock;
    private readonly IIdempotencyGuard _guard;
    private readonly CarrierStatusMapper _mapper;
    private readonly ShipmentDiscrepancyWriter _discrepancyWriter;
    private readonly IShipmentWebhookVerifierFactory _verifiers;
    private readonly IDistributedEventBus _bus;
    private readonly IGuidGenerator _guid;
    private readonly IClock _clock;
    private readonly ISettingProvider _settings;
    private readonly ILogger<ShipmentEventProcessor> _logger;
    private readonly eCommerceMetrics? _metrics;

    public ShipmentEventProcessor(
        IRepository<ShipmentEvent, Guid> events,
        IRepository<Shipment, Guid> shipments,
        IAsyncQueryableExecuter exec,
        IUnitOfWorkManager uow,
        IAbpDistributedLock distributedLock,
        IIdempotencyGuard guard,
        CarrierStatusMapper mapper,
        ShipmentDiscrepancyWriter discrepancyWriter,
        IShipmentWebhookVerifierFactory verifiers,
        IDistributedEventBus bus,
        IGuidGenerator guid,
        IClock clock,
        ISettingProvider settings,
        ILogger<ShipmentEventProcessor> logger,
        eCommerceMetrics? metrics = null)
    {
        _events = events;
        _shipments = shipments;
        _exec = exec;
        _uow = uow;
        _lock = distributedLock;
        _guard = guard;
        _mapper = mapper;
        _discrepancyWriter = discrepancyWriter;
        _verifiers = verifiers;
        _bus = bus;
        _guid = guid;
        _clock = clock;
        _settings = settings;
        _logger = logger;
        _metrics = metrics;
    }

    /// <exception cref="EntityNotFoundException">Không thấy dòng sự kiện dưới <c>CurrentTenant</c> (sai tenant/sai id — fail-closed).</exception>
    /// <exception cref="BusinessException"><c>eCommerce:Shipping:0205</c> khi E7 (<c>xmin</c> lệch) mà chưa chạm trần — rollback, dòng giữ <c>Received</c>, <c>AttemptCount</c> đã tăng (TC-12).</exception>
    /// <exception cref="Exception">Chính <c>23505</c> của <c>ShpDiscrepancies</c> (sau khi tăng <c>AttemptCount</c>) và mọi lỗi lạ khác — để job nhặt lại.</exception>
    public async Task<ShipmentEventProcessOutcome> ProcessAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        // ── Bước 0: đọc NGOÀI transaction, TRƯỚC UoW transactional và TRƯỚC IIdempotencyGuard ──
        var probe = await ProbeAsync(eventId, cancellationToken);
        if (probe.Early is { } early)
            return early;

        // Chỉ vận đơn `Created` mới tranh khoá với tạo/huỷ SHP-001; trạng thái khác KHÔNG xin khoá (TC-47).
        if (probe.Status == ShipmentStatus.Created)
        {
            var lockName = ShippingHubLockKeys.ShipmentCreate(probe.TenantId, probe.OrderId);
            await using var handle = await _lock.TryAcquireAsync(lockName, TimeSpan.Zero, cancellationToken);
            if (handle is null)
            {
                _logger.LogInformation(
                    "Bỏ nhịp xử lý sự kiện vận đơn — khoá shipment-create đang bận, dòng giữ Received (không tăng AttemptCount). ShipmentEventId={ShipmentEventId} LockName={LockName}",
                    eventId, lockName);
                ShippingWebhookTelemetry.LockSkipped(_metrics);
                return ShipmentEventProcessOutcome.DeferredLockBusy;
            }

            return await ProcessTransactionalAsync(eventId, cancellationToken);
        }

        return await ProcessTransactionalAsync(eventId, cancellationToken);
    }

    // ═════════════════════════════════════ Bước 0 ═════════════════════════════════════

    private sealed record Probe(ShipmentEventProcessOutcome? Early, Guid? TenantId, Guid OrderId, ShipmentStatus Status);

    private async Task<Probe> ProbeAsync(Guid eventId, CancellationToken ct)
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        var ev = await _events.FindAsync(eventId, cancellationToken: ct)
                 ?? throw new EntityNotFoundException(typeof(ShipmentEvent), eventId);
        if (ev.Status != ShipmentEventStatus.Received)
        {
            await uow.CompleteAsync(ct);
            return new Probe(ShipmentEventProcessOutcome.AlreadyProcessed, null, Guid.Empty, default);
        }

        var shipment = await FindShipmentAsync(ev, ct);
        await uow.CompleteAsync(ct);

        if (shipment is null)
        {
            _logger.LogInformation(
                "Chưa tìm thấy vận đơn cho sự kiện — giữ Received, không tăng AttemptCount. CorrelationId={CorrelationId} Provider={Provider} ShipmentEventId={ShipmentEventId}",
                ev.CorrelationId, ev.ProviderCode, ev.Id);
            return new Probe(ShipmentEventProcessOutcome.DeferredNoShipment, null, Guid.Empty, default);
        }

        return new Probe(null, shipment.TenantId, shipment.OrderId, shipment.Status);
    }

    private async Task<Shipment?> FindShipmentAsync(ShipmentEvent ev, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(ev.ProviderTrackingCode))
            return null;

        var provider = ev.ProviderCode;
        var tracking = ev.ProviderTrackingCode;
        var query = (await _shipments.GetQueryableAsync())
            .Where(s => s.ProviderCode == provider && s.ProviderTrackingCode == tracking);
        return await _exec.FirstOrDefaultAsync(query, ct);
    }

    // ═════════════════════════════════════ Bước 1–9 ═════════════════════════════════════

    private sealed class RunState
    {
        /// <summary><c>23505</c> của <c>ShpDiscrepancies</c> do writer ném (bước 9) — giữ lại vì guard có thể che bằng <c>25P02</c>.</summary>
        public Exception? DiscrepancyRace { get; set; }

        /// <summary><c>AbpDbConcurrencyException</c> (<c>xmin</c> lệch, E7) bắt được TRONG <c>xuLy</c> — giữ lại vì guard có thể che bằng lỗi khác khi ghi <c>ThatBai</c>.</summary>
        public Exception? Concurrency { get; set; }
    }

    private sealed record Applied(ShipmentEventProcessOutcome Outcome, string ResultLabel, ProviderEventDecision? Skipped);

    private async Task<ShipmentEventProcessOutcome> ProcessTransactionalAsync(Guid eventId, CancellationToken ct)
    {
        var state = new RunState();
        try
        {
            return await RunAsync(eventId, state, ct);
        }
        catch (Exception) when (state.DiscrepancyRace is not null)
        {
            // Bước 9: rollback đã xảy ra (UoW dispose không Complete); bước 8 tăng AttemptCount; rồi NÉM LẠI chính 23505 (không phải 25P02 do guard che).
            await BumpAttemptAsync(eventId, ct);
            ExceptionDispatchInfo.Capture(state.DiscrepancyRace).Throw();
            throw; // không tới được
        }
        catch (Exception ex) when (state.Concurrency is not null || ViPhamRangBuocDb.LaXungDotDuLieu(ex))
        {
            // Bước 8 / E7: `xmin` lệch — rollback; UoW requiresNew riêng tăng đếm; chạm trần ⇒ Rejected + 0205 + Error.
            var exhausted = await BumpAttemptAsync(eventId, ct);
            if (exhausted)
                return ShipmentEventProcessOutcome.RejectedExhausted;

            throw new BusinessException(ShippingHubErrorCodes.DeliveryStatusTransitionInvalid, innerException: state.Concurrency ?? ex)
                .WithData("shipmentEventId", eventId)
                .WithData("reason", "ConcurrencyConflict");
        }
    }

    private async Task<ShipmentEventProcessOutcome> RunAsync(Guid eventId, RunState state, CancellationToken ct)
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: true);

        // Bước 1: đọc lại trong UoW transactional.
        var ev = await _events.FindAsync(eventId, cancellationToken: ct)
                 ?? throw new EntityNotFoundException(typeof(ShipmentEvent), eventId);
        if (ev.Status != ShipmentEventStatus.Received)
            return ShipmentEventProcessOutcome.AlreadyProcessed;

        // Bước 3 (đọc lại vận đơn trong UoW transactional — bản dùng để áp + `xmin`): đặt TRƯỚC guard để vận đơn biến mất ⇒ giữ Received mà KHÔNG để lại bản ghi guard.
        var shipment = await FindShipmentAsync(ev, ct);
        if (shipment is null)
        {
            _logger.LogInformation(
                "Vận đơn biến mất giữa bước 0 và 3 — giữ Received, không tăng AttemptCount. CorrelationId={CorrelationId} Provider={Provider} ShipmentEventId={ShipmentEventId}",
                ev.CorrelationId, ev.ProviderCode, ev.Id);
            return ShipmentEventProcessOutcome.DeferredNoShipment;
        }

        // Bước 2: guard idempotency (scope theo hãng, value = ProviderEventId, payload = thân đã che).
        Applied? applied = null;
        var outcome = await _guard.ThucThiAsync(
            IdempotencyKey.Cua($"shipping:webhook:{ev.ProviderCode}", ev.ProviderEventId),
            ev.RawPayloadMasked,
            async token =>
            {
                try
                {
                    applied = await ApplyAsync(ev, shipment, state, token);

                    // E7: FLUSH ngay TRONG xuLy. Nếu để guard flush (EfCoreIdempotencyStore.CapNhatAsync autoSave sau `HoanThanh`), `xmin` lệch làm guard gọi `ThatBai` trên bản ghi đã `HoanThanh`
                    // ⇒ BusinessException `eCommerce:Messaging:0004` che mất AbpDbConcurrencyException (không InnerException). Flush ở đây thì lỗi còn nguyên và được ghi vào `state`.
                    await uow.SaveChangesAsync(token);
                }
                catch (Exception ex) when (ViPhamRangBuocDb.LaXungDotDuLieu(ex))
                {
                    state.Concurrency = ex;
                    throw;
                }

                return applied.Outcome.ToString();
            },
            ct);

        var provider = ev.ProviderCode.ToLowerInvariant();
        switch (outcome.Kind)
        {
            case IdempotencyOutcomeKind.TraVeKetQuaCu:
                _logger.LogInformation(
                    "Sự kiện vận đơn đã được xử lý trước đó (guard TraVeKetQuaCu) — thoát. CorrelationId={CorrelationId} Provider={Provider} ShipmentEventId={ShipmentEventId} result={Result}",
                    ev.CorrelationId, provider, ev.Id, ShippingWebhookTelemetry.ResultDuplicate);
                ShippingWebhookTelemetry.Received(_metrics, provider, ShippingWebhookTelemetry.ResultDuplicate);
                return ShipmentEventProcessOutcome.Duplicate;

            case IdempotencyOutcomeKind.DangXuLy:
                return ShipmentEventProcessOutcome.DeferredInProgress;

            case IdempotencyOutcomeKind.XungDotPayload:
                // E8: cùng khoá, khác payload ⇒ Rejected + mã XC-002, log Error (chỉ mã, không payload — BR-006).
                ev.DanhDau(ShipmentEventStatus.Rejected, ShipmentWebhookReceiver.PayloadConflictErrorCode, null, Now());
                await _events.UpdateAsync(ev, cancellationToken: ct);
                await uow.CompleteAsync(ct);
                _logger.LogError(
                    "Sự kiện vận đơn xung đột payload ở guard idempotency — Rejected. CorrelationId={CorrelationId} Provider={Provider} ShipmentEventId={ShipmentEventId} ErrorCode={ErrorCode}",
                    ev.CorrelationId, provider, ev.Id, ShipmentWebhookReceiver.PayloadConflictErrorCode);
                ShippingWebhookTelemetry.Received(_metrics, provider, ShippingWebhookTelemetry.ResultPayloadConflict);
                return ShipmentEventProcessOutcome.Rejected;
        }

        await uow.CompleteAsync(ct);

        // Sau commit mới phát metric quan sát (không đếm giao dịch rollback).
        var a = applied!;
        ShippingWebhookTelemetry.Received(_metrics, provider, a.ResultLabel);
        if (a.Skipped is { } sk)
            ShippingWebhookTelemetry.StatusSkipped(_metrics, provider, sk.FromStatus, sk.ToStatus);
        return a.Outcome;
    }

    /// <summary>Bước 4–7 — chạy TRONG <c>xuLy</c> của guard (cùng UoW transactional).</summary>
    private async Task<Applied> ApplyAsync(ShipmentEvent ev, Shipment shipment, RunState state, CancellationToken ct)
    {
        var now = Now();
        var provider = ev.ProviderCode.ToLowerInvariant();
        var at = ev.ProviderOccurredAtUtc ?? ev.ReceivedAtUtc;

        // Bước 4: ánh xạ (dữ liệu, không hard-code).
        var mapped = string.IsNullOrWhiteSpace(ev.ProviderStatusCode)
            ? null
            : await _mapper.ResolveAsync(ev.ProviderCode, ev.ProviderStatusCode, at, ct);

        if (mapped is null)
        {
            // `D-541` #9: giữ Rejected + 0210 (không giữ Received — job sẽ lặp mãi); Discrepancy(UnmappedStatusCode) không có ActualStatus (mã thô truy qua dòng sự kiện evt:{id}).
            ev.DanhDau(ShipmentEventStatus.Rejected, ShippingHubErrorCodes.UnmappedProviderStatus, null, now);
            await _events.UpdateAsync(ev, cancellationToken: ct);
            await WriteDiscrepancyAsync(state, ev, shipment, ShipmentDiscrepancyKind.UnmappedStatusCode, actualStatus: null, now, ct);
            _logger.LogWarning(
                "Sự kiện vận đơn có mã trạng thái hãng KHÔNG ánh xạ được — Rejected. CorrelationId={CorrelationId} Provider={Provider} ShipmentEventId={ShipmentEventId} ShipmentId={ShipmentId} ProviderStatusCode={ProviderStatusCode} ErrorCode={ErrorCode}",
                ev.CorrelationId, provider, ev.Id, shipment.Id, ev.ProviderStatusCode, ShippingHubErrorCodes.UnmappedProviderStatus);
            return new Applied(ShipmentEventProcessOutcome.Rejected, ShippingWebhookTelemetry.ResultRejected, null);
        }

        var target = mapped.InternalStatus; // D-550: webhook KHÔNG đọc cờ IsConfirmedByCarrier (luôn PendingConfirmation với Delivered/Returned).

        // D-551 A2: mốc hãng ở TƯƠNG LAI (giờ VN không offset +7 h / đồng hồ hãng lệch) — Shipment kẹp mốc #14 về ReceivedAtUtc, cột sổ giữ nguyên; chỉ quan sát (0 metric, log không PII).
        if (ev.ProviderOccurredAtUtc is { } hangBao && hangBao > ev.ReceivedAtUtc + Shipment.ProviderClockSkewWarnThreshold)
        {
            _logger.LogWarning(
                "Mốc thời gian của hãng ở TƯƠNG LAI so với lúc nhận (> ngưỡng) — mốc #14 bị kẹp về ReceivedAtUtc. CorrelationId={CorrelationId} Provider={Provider} ShipmentEventId={ShipmentEventId} ShipmentId={ShipmentId} SkewSeconds={SkewSeconds}",
                ev.CorrelationId, provider, ev.Id, shipment.Id, (long)(hangBao - ev.ReceivedAtUtc).TotalSeconds);
        }

        // Bước 6: máy trạng thái (NÉM 0205 ⇒ bắt TRONG xuLy, trả bình thường để dòng Rejected commit).
        ProviderEventDecision decision;
        try
        {
            var hasReason = target == ShipmentStatus.DeliveryFailed && await HasCarrierReasonAsync(ev, ct);
            decision = shipment.ApplyProviderEvent(target, ShipmentStatusSource.Webhook, ev.ProviderStatusCode, ev.ProviderOccurredAtUtc, ev.ReceivedAtUtc, hasReason, now);
        }
        catch (BusinessException be) when (be.Code == ShippingHubErrorCodes.DeliveryStatusTransitionInvalid)
        {
            ev.DanhDau(ShipmentEventStatus.Rejected, ShippingHubErrorCodes.DeliveryStatusTransitionInvalid, target, now);
            await _events.UpdateAsync(ev, cancellationToken: ct);

            // Thiếu lý do hãng (#4) là lỗi dữ liệu, không phải lệch trạng thái; còn lại (chuyển ngược / hấp thụ / không đến được) ⇒ Discrepancy(StatusMismatch) — SRS §12.
            if (!string.Equals(be.Data["reason"] as string, "MissingCarrierReason", StringComparison.Ordinal))
                await WriteDiscrepancyAsync(state, ev, shipment, ShipmentDiscrepancyKind.StatusMismatch, target, now, ct);

            _logger.LogError(
                "Chuyển trạng thái vận đơn KHÔNG hợp lệ — Rejected. CorrelationId={CorrelationId} Provider={Provider} ShipmentEventId={ShipmentEventId} ShipmentId={ShipmentId} From={From} To={To} ErrorCode={ErrorCode}",
                ev.CorrelationId, provider, ev.Id, shipment.Id, shipment.Status, target, ShippingHubErrorCodes.DeliveryStatusTransitionInvalid);
            return new Applied(ShipmentEventProcessOutcome.Rejected, ShippingWebhookTelemetry.ResultRejected, null);
        }

        // Bước 7: cập nhật + dòng sự kiện + outbox ETO — cùng UoW.
        ev.DanhDau(decision.EventStatus, null, target, now);
        await _events.UpdateAsync(ev, cancellationToken: ct);
        if (decision.Kind != ProviderEventDecisionKind.IgnoredStale)
            await _shipments.UpdateAsync(shipment, cancellationToken: ct);

        foreach (var eto in ShipmentEtoFactory.ForProviderEvent(shipment, decision, ev))
            await _bus.PublishAsync(eto.GetType(), eto, onUnitOfWorkComplete: true, useOutbox: true);

        if (decision.SkippedSteps)
        {
            _logger.LogWarning(
                "Vận đơn chuyển tiến nhiều bước (mất webhook trung gian). CorrelationId={CorrelationId} Provider={Provider} ShipmentEventId={ShipmentEventId} ShipmentId={ShipmentId} From={From} To={To}",
                ev.CorrelationId, provider, ev.Id, shipment.Id, decision.FromStatus, decision.ToStatus);
        }

        var skipped = decision.SkippedSteps ? decision : null;
        switch (decision.Kind)
        {
            case ProviderEventDecisionKind.IgnoredStale:
                _logger.LogInformation(
                    "Sự kiện vận đơn đến muộn — IgnoredStale. CorrelationId={CorrelationId} Provider={Provider} ShipmentEventId={ShipmentEventId} ShipmentId={ShipmentId}",
                    ev.CorrelationId, provider, ev.Id, shipment.Id);
                return new Applied(ShipmentEventProcessOutcome.IgnoredStale, ShippingWebhookTelemetry.ResultStale, null);

            case ProviderEventDecisionKind.PendingConfirmation:
                return new Applied(ShipmentEventProcessOutcome.PendingConfirmation, ShippingWebhookTelemetry.ResultPendingConfirmation, skipped);

            case ProviderEventDecisionKind.Unchanged:
                _logger.LogInformation(
                    "Hãng báo cùng trạng thái đang giữ — Applied, 0 ETO. CorrelationId={CorrelationId} Provider={Provider} ShipmentEventId={ShipmentEventId} ShipmentId={ShipmentId} Status={Status}",
                    ev.CorrelationId, provider, ev.Id, shipment.Id, shipment.Status);
                return new Applied(ShipmentEventProcessOutcome.Unchanged, ShippingWebhookTelemetry.ResultApplied, null);

            default:
                return new Applied(ShipmentEventProcessOutcome.Applied, ShippingWebhookTelemetry.ResultApplied, skipped);
        }
    }

    /// <summary>
    /// Ghi lệch qua writer; ETO <c>ShipmentDiscrepancyFoundEto</c> CHỈ khi chèn dòng MỚI (BR-013). <c>23505</c> của <c>ShpDiscrepancies</c> (writer đã cập nhật <c>LastSeenAtUtc</c> ở UoW riêng và ném lại)
    /// được GHI NHẬN vào <paramref name="state"/> rồi ném tiếp — guard sẽ cố ghi <c>ThatBai</c> trong giao dịch đã huỷ (<c>25P02</c>) và che mất lỗi gốc, nên <see cref="ProcessTransactionalAsync"/> dựa vào <paramref name="state"/>.
    /// </summary>
    private async Task WriteDiscrepancyAsync(
        RunState state, ShipmentEvent ev, Shipment shipment, ShipmentDiscrepancyKind kind, ShipmentStatus? actualStatus, DateTime now, CancellationToken ct)
    {
        var candidate = new ShipmentDiscrepancy(
            _guid.Create(),
            shipment.TenantId,
            shipment.Id,
            ShipmentEventKeys.WebhookRunId(ev.Id),
            kind,
            expectedStatus: shipment.Status,
            actualStatus: actualStatus,
            expectedAmount: null,
            actualAmount: null,
            currency: null,
            actualCurrency: null,
            detectedAtUtc: now);

        try
        {
            var result = await _discrepancyWriter.WriteAsync(candidate, shipment.ProviderCode, ct);
            if (result.IsNew)
                await _bus.PublishAsync(ShipmentEtoFactory.DiscrepancyFound(result.Row), onUnitOfWorkComplete: true, useOutbox: true);
        }
        catch (Exception ex) when (ShippingHubViPhamRangBuoc.LaTrungTheoTen(ex, ShippingHubConsts.IndexNames.UxDiscrepancyOpen)
                                   || ShippingHubViPhamRangBuoc.LaTrungTheoTen(ex, ShippingHubConsts.IndexNames.UxDiscrepancyRun))
        {
            state.DiscrepancyRace = ex;
            throw;
        }
    }

    /// <summary>Cờ "hãng có gửi lý do" (guard #4 của <c>DeliveryFailed</c>) — B1 không lưu cột này, đọc qua <c>ParseAsync</c>; không có verifier / lỗi parse ⇒ <c>false</c> (fail-closed ⇒ <c>0205</c>).</summary>
    private async Task<bool> HasCarrierReasonAsync(ShipmentEvent ev, CancellationToken ct)
    {
        try
        {
            var verifier = _verifiers.TryGet(ev.ProviderCode);
            if (verifier is null)
                return false;
            var parsed = await verifier.ParseAsync(ev.RawPayloadMasked, ct);
            return !string.IsNullOrWhiteSpace(parsed?.Reason);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return false;
        }
    }

    // ═════════════════════════════════════ Bước 8 ═════════════════════════════════════

    /// <summary>UoW <c>requiresNew</c> riêng: <c>TangSoLanXuLy()</c>; chạm trần <c>MaxEventProcessAttempts</c> ⇒ <c>Rejected</c> + <c>0205</c> + log <c>Error</c>. Trả <c>true</c> khi đã <c>Rejected</c>.</summary>
    private async Task<bool> BumpAttemptAsync(Guid eventId, CancellationToken ct)
    {
        var max = await ReadMaxAttemptsAsync();
        using var uow = _uow.Begin(requiresNew: true, isTransactional: true);
        var ev = await _events.FindAsync(eventId, cancellationToken: ct);
        if (ev is null || ev.Status != ShipmentEventStatus.Received)
        {
            await uow.CompleteAsync(ct);
            return false;
        }

        var count = ev.TangSoLanXuLy();
        var exhausted = count >= max;
        if (exhausted)
            ev.DanhDau(ShipmentEventStatus.Rejected, ShippingHubErrorCodes.DeliveryStatusTransitionInvalid, null, Now());

        await _events.UpdateAsync(ev, cancellationToken: ct);
        await uow.CompleteAsync(ct);

        if (exhausted)
        {
            _logger.LogError(
                "Sự kiện vận đơn vượt MaxEventProcessAttempts — Rejected. CorrelationId={CorrelationId} Provider={Provider} ShipmentEventId={ShipmentEventId} AttemptCount={AttemptCount} ErrorCode={ErrorCode}",
                ev.CorrelationId, ev.ProviderCode.ToLowerInvariant(), ev.Id, count, ShippingHubErrorCodes.DeliveryStatusTransitionInvalid);
            ShippingWebhookTelemetry.Received(_metrics, ev.ProviderCode.ToLowerInvariant(), ShippingWebhookTelemetry.ResultRejected);
        }

        return exhausted;
    }

    private async Task<int> ReadMaxAttemptsAsync()
    {
        var raw = await _settings.GetOrNullAsync(ShippingHubSettingNames.MaxEventProcessAttempts);
        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) && v >= 1
            ? v
            : ShippingHubSettingNames.Defaults.MaxEventProcessAttempts;
    }

    private DateTime Now() => _clock.Now.ToUniversalTime();
}
