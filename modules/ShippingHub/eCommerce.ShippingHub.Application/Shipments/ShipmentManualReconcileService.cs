using System.Text.Json;
using eCommerce.Kernel.Observability;
using eCommerce.Messaging.Idempotency;
using eCommerce.ShippingHub.Webhooks;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>Đường tay <c>TriggerReconcileAsync</c></b> (<c>SHP-002-arch</c> §5.3 "Đường tay", <c>D-540</c> (A), S19/S21/S25; lát <c>W21-2e</c>). Dùng CÙNG <see cref="ShipmentReconciler"/> với job
/// (không có đường logic thứ hai); lớp này chỉ thêm: bước 1b <c>NotEligible</c> · khoá <c>shipment-create</c> (chờ 0, chỉ khi <c>Created</c>) · guard idempotency <c>shipping:reconcile-manual:{ProviderCode}</c>.
///
/// Thứ tự (cố định, không vòng khoá — <c>SHP-002-arch</c> §3.5): <b>1</b> đọc vận đơn (UoW không transaction) → <b>1b</b> <c>!CoTheDoiSoat()</c> ⇒ <c>NotEligible</c> (TRƯỚC khoá + guard: 0 khoá, 0 bản ghi guard, 0 gọi hãng, 0 đổi đếm) →
/// <b>2</b> <c>Created</c> ⇒ <c>shipment-create</c> chờ 0 (bận ⇒ <c>Busy</c>) → <b>3</b> guard (khoá phân tán theo khoá idempotency, tên khác khoá guard của job ⇒ không vòng với B3) bọc <c>ReconcileAsync</c> →
/// <b>4</b> ánh xạ mọi nhánh <see cref="IdempotencyOutcomeKind"/>.
/// </summary>
public class ShipmentManualReconcileService : ITransientDependency
{
    /// <summary>Tên phạm vi guard đường tay: khoá = <c>shipping:reconcile-manual:{ProviderCode}</c> + <c>{tenantId|host}:{shipmentId:N}:{runId}</c> (SRS §7.3, arch §5.3 bước 3).</summary>
    public const string IdempotencyScopePrefix = "shipping:reconcile-manual:";

    private readonly IRepository<Shipment, Guid> _shipments;
    private readonly IUnitOfWorkManager _uow;
    private readonly IAbpDistributedLock _lock;
    private readonly IIdempotencyGuard _guard;
    private readonly ShipmentReconciler _reconciler;
    private readonly IClock _clock;
    private readonly ILogger<ShipmentManualReconcileService> _logger;
    private readonly eCommerceMetrics? _metrics;

    public ShipmentManualReconcileService(
        IRepository<Shipment, Guid> shipments,
        IUnitOfWorkManager uow,
        IAbpDistributedLock distributedLock,
        IIdempotencyGuard guard,
        ShipmentReconciler reconciler,
        IClock clock,
        ILogger<ShipmentManualReconcileService> logger,
        eCommerceMetrics? metrics = null)
    {
        _shipments = shipments;
        _uow = uow;
        _lock = distributedLock;
        _guard = guard;
        _reconciler = reconciler;
        _clock = clock;
        _logger = logger;
        _metrics = metrics;
    }

    /// <exception cref="EntityNotFoundException">Không thấy vận đơn dưới tenant hiện tại.</exception>
    /// <exception cref="Volo.Abp.BusinessException"><c>0205</c> (<c>reason = ConcurrencyConflict</c>) khi <c>xmin</c> lệch (409); guard <c>XungDotPayload</c> không thể xảy ra với payload tất định ⇒ <see cref="InvalidOperationException"/> (lỗi lập trình).</exception>
    public async Task<ReconcileResultDto> TriggerAsync(Guid shipmentId, CancellationToken cancellationToken = default)
    {
        // ── Bước 1: đọc vận đơn (UoW không transaction; không thấy ⇒ EntityNotFoundException) ──
        Shipment shipment;
        using (var uow = _uow.Begin(requiresNew: true, isTransactional: false))
        {
            shipment = await _shipments.FindAsync(shipmentId, cancellationToken: cancellationToken)
                       ?? throw new EntityNotFoundException(typeof(Shipment), shipmentId);
            await uow.CompleteAsync(cancellationToken);
        }

        // ── Bước 1b (S25): MỘT vị từ với job — `CoTheDoiSoat()` = `ShipmentDeliveryStateMachine.IsReconcileEligible`; kiểm TRƯỚC khoá + guard ──
        if (!shipment.CoTheDoiSoat())
        {
            _logger.LogInformation(
                "Đối soát tay: vận đơn không đủ điều kiện — NotEligible (bước 1b), 0 khoá, 0 guard, 0 gọi hãng. ShipmentId={ShipmentId} Status={Status} reason={Reason}",
                shipment.Id, shipment.Status, ShipmentDeliveryStateMachine.IsActive(shipment.Status) ? "no_tracking_code" : "not_active");
            return Dto(shipment, ShipmentReconcileOutcome.NotEligible, runId: null);
        }

        // ── Bước 2: `Created` ⇒ khoá shipment-create chờ 0; bận ⇒ Busy (0 bản ghi guard, 0 gọi hãng) ──
        IAbpDistributedLockHandle? handle = null;
        try
        {
            if (shipment.Status == ShipmentStatus.Created)
            {
                var lockName = ShippingHubLockKeys.ShipmentCreate(shipment.TenantId, shipment.OrderId);
                handle = await _lock.TryAcquireAsync(lockName, TimeSpan.Zero, cancellationToken);
                if (handle is null)
                {
                    _logger.LogInformation(
                        "Đối soát tay: khoá {Khoa} đang bận — Busy, 0 bản ghi guard, 0 gọi hãng, không đổi đếm. ShipmentId={ShipmentId}",
                        lockName, shipment.Id);
                    ShippingWebhookTelemetry.LockSkipped(_metrics); // BR-014: lỗi metric không lan ra nghiệp vụ
                    return Dto(shipment, ShipmentReconcileOutcome.Busy, runId: null);
                }
            }

            return await RunUnderGuardAsync(shipment, cancellationToken);
        }
        finally
        {
            if (handle is not null)
                await handle.DisposeAsync();
        }
    }

    // ═════════════════════════════════════ Bước 3–4: guard + ánh xạ outcome ═════════════════════════════════════

    private async Task<ReconcileResultDto> RunUnderGuardAsync(Shipment shipment, CancellationToken ct)
    {
        var provider = shipment.ProviderCode.ToLowerInvariant();
        var runId = ShipmentEventKeys.ManualRunId(_clock.Now.ToUniversalTime());
        var tenantKey = shipment.TenantId?.ToString() ?? ShippingHubConsts.HostTenantKey;
        var key = IdempotencyKey.Cua(IdempotencyScopePrefix + provider, $"{tenantKey}:{shipment.Id:N}:{runId}");

        // Payload JSON tất định {"shipmentId","runId"} ⇒ XungDotPayload không thể xảy ra (cùng khoá ⇒ cùng payload).
        var payload = JsonSerializer.Serialize(new { shipmentId = shipment.Id.ToString("N"), runId });

        ReconcileResultDto? chay = null;
        IdempotencyOutcome kq;

        // Guard đọc lười ⇒ cần UoW còn sống; KHÔNG transaction (bản ghi guard commit sớm — khuôn job SHP-001/SHP-002). `xuLy` chạy `ReconcileAsync` (tự mở UoW requiresNew cho từng bước ghi).
        using (var uowGuard = _uow.Begin(requiresNew: true, isTransactional: false))
        {
            kq = await _guard.ThucThiAsync(
                key,
                payload,
                async token =>
                {
                    chay = await _reconciler.ReconcileAsync(shipment.Id, runId, token);
                    return JsonSerializer.Serialize(chay);
                },
                ct);
            await uowGuard.CompleteAsync(ct);
        }

        switch (kq.Kind)
        {
            case IdempotencyOutcomeKind.DaThucThi:
                // Giữ nguyên `IsReplay` do reconciler đặt (nhánh trùng 23505 `UX_ShpShipmentEvents_…` ⇒ true).
                return chay!;

            case IdempotencyOutcomeKind.TraVeKetQuaCu:
            {
                // Bấm lại cùng phút cùng vận đơn (bấm đúp / proxy thử lại): 0 gọi hãng, 0 dòng sự kiện mới.
                var cu = string.IsNullOrWhiteSpace(kq.Result) ? null : JsonSerializer.Deserialize<ReconcileResultDto>(kq.Result);
                if (cu is null)
                {
                    throw new InvalidOperationException(
                        $"Guard {key} trả TraVeKetQuaCu nhưng Result rỗng/không giải được (ShipmentId={shipment.Id}) — lỗi lập trình.");
                }

                cu.IsReplay = true;
                _logger.LogInformation(
                    "Đối soát tay: bản phát lại của guard — 0 gọi hãng. ShipmentId={ShipmentId} RunId={RunId} Outcome={Outcome}",
                    shipment.Id, runId, cu.Outcome);
                return cu;
            }

            case IdempotencyOutcomeKind.DangXuLy:
                // KHÔNG ném `eCommerce:Messaging:0002` (chưa map ở Host ⇒ thành 403): trả Busy; guard chưa hoàn thành ⇒ hết bận bấm lại chạy thật.
                _logger.LogInformation(
                    "Đối soát tay: guard đang xử lý ở nơi khác — Busy, 0 gọi hãng. ShipmentId={ShipmentId} RunId={RunId}",
                    shipment.Id, runId);
                return Dto(shipment, ShipmentReconcileOutcome.Busy, runId: null);

            default:
                // XungDotPayload: payload tất định ⇒ không thể; nếu xảy ra là lỗi lập trình/khoá ⇒ ồn (500), không im lặng.
                _logger.LogError(
                    "Đối soát tay: guard trả {Kind} ({ErrorCode}) với payload tất định — lỗi lập trình. ShipmentId={ShipmentId} RunId={RunId}",
                    kq.Kind, kq.ErrorCode, shipment.Id, runId);
                throw new InvalidOperationException($"Guard {key} trả {kq.Kind} ({kq.ErrorCode}) với payload tất định — lỗi lập trình.");
        }
    }

    private static ReconcileResultDto Dto(Shipment s, ShipmentReconcileOutcome outcome, string? runId)
        => new()
        {
            ShipmentId = s.Id,
            Outcome = outcome,
            Status = s.Status,
            PendingConfirmStatus = s.PendingConfirmStatus,
            RunId = runId,
            FailureCode = null,
            IsReplay = false,
        };
}
