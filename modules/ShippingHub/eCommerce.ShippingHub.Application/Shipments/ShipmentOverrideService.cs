using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using eCommerce.Kernel.Data;
using eCommerce.Kernel.Locking;
using eCommerce.Messaging.Idempotency;
using eCommerce.ShippingHub.Webhooks;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Auditing;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;
using Volo.Abp.Users;
using Volo.Abp.Validation;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>Sửa tay trạng thái</b> <c>OverrideStatusAsync</c> (<c>SHP-002-arch</c> §5.5, <c>D-536</c> AQ1 (4), <c>D-541</c> #3; lát <c>W21-2e</c>). Thứ tự giành khoá CỐ ĐỊNH (không vòng):
/// <c>ShipmentOverride</c> (chờ <c>LockWaitSeconds</c>) → đọc <c>Shipment</c> → nếu <c>Created</c> ⇒ THÊM <c>ShipmentCreate</c> (cùng thời gian chờ; bận ⇒ <c>eCommerce:Lock:0001</c>) → UoW transactional:
/// <c>Shipment.OverrideStatus</c> (kiểm <c>0206</c> → <c>0208</c> → <c>0205</c> — một nơi, ở Domain) + dòng sổ <c>manual:{guid}</c> <c>Applied</c> + ETO <c>ShipmentStatusChangedEto</c> qua outbox, cùng giao dịch.
/// 🔒 KHÔNG guard idempotency (BR-002: thao tác người dùng, gửi lại lần hai ⇒ trạng thái đã đổi ⇒ cạnh sai ⇒ <c>0205</c>); <c>xmin</c> lệch ⇒ <c>0205</c> (409). <c>Reason</c> CHỈ vào audit ABP (đã che) — bảng sổ không có cột lý do.
/// </summary>
public class ShipmentOverrideService : ITransientDependency
{
    private readonly IRepository<Shipment, Guid> _shipments;
    private readonly IRepository<ShipmentEvent, Guid> _events;
    private readonly IUnitOfWorkManager _uow;
    private readonly IAbpDistributedLock _lock;
    private readonly IDistributedEventBus _bus;
    private readonly ISettingProvider _settings;
    private readonly IGuidGenerator _guid;
    private readonly IClock _clock;
    private readonly ICorrelationIdProvider _correlation;
    private readonly ICurrentUser _user;
    private readonly ILogger<ShipmentOverrideService> _logger;
    private readonly IAuditingManager? _auditing;

    public ShipmentOverrideService(
        IRepository<Shipment, Guid> shipments,
        IRepository<ShipmentEvent, Guid> events,
        IUnitOfWorkManager uow,
        IAbpDistributedLock distributedLock,
        IDistributedEventBus bus,
        ISettingProvider settings,
        IGuidGenerator guid,
        IClock clock,
        ICorrelationIdProvider correlation,
        ICurrentUser user,
        ILogger<ShipmentOverrideService> logger,
        IAuditingManager? auditing = null)
    {
        _shipments = shipments;
        _events = events;
        _uow = uow;
        _lock = distributedLock;
        _bus = bus;
        _settings = settings;
        _guid = guid;
        _clock = clock;
        _correlation = correlation;
        _user = user;
        _logger = logger;
        _auditing = auditing;
    }

    public async Task<ShipmentDto> OverrideAsync(OverrideShipmentStatusDto input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var reason = input.Reason?.Trim();
        if (input.ShipmentId == Guid.Empty)
            throw new AbpValidationException(new List<ValidationResult> { new("shipmentId bắt buộc.", new[] { nameof(input.ShipmentId) }) });
        if (string.IsNullOrEmpty(reason) || reason.Length > ShippingHubConsts.OverrideReasonMaxLength)
        {
            throw new AbpValidationException(new List<ValidationResult>
            {
                new($"Lý do sửa tay bắt buộc (tối đa {ShippingHubConsts.OverrideReasonMaxLength} ký tự).", new[] { nameof(input.Reason) }),
            });
        }

        if (!Enum.IsDefined(input.TargetStatus))
            throw new AbpValidationException(new List<ValidationResult> { new("targetStatus không hợp lệ.", new[] { nameof(input.TargetStatus) }) });

        // Đọc lần đầu (không khoá) — chỉ để biết TenantId dựng tên khoá `ShipmentOverride`.
        var dau = await ReadAsync(input.ShipmentId);

        var waitSeconds = await ReadLockWaitSecondsAsync();
        var wait = TimeSpan.FromSeconds(waitSeconds);

        var overrideKey = ShippingHubLockKeys.ShipmentOverride(dau.TenantId, input.ShipmentId);
        await using var overrideHandle = await _lock.TryAcquireAsync(overrideKey, wait);
        if (overrideHandle is null)
            throw new BusinessException(LockErrorCodes.KhongGianhDuocKhoa).WithData("khoa", overrideKey);

        // ĐỌC LẠI trong khoá — trạng thái có thể đã đổi trong lúc chờ.
        var s = await ReadAsync(input.ShipmentId);

        // Vận đơn `Created` ⇒ THÊM `shipment-create` (huỷ SHP-001 / B2 / B3 cùng ghi): cùng thời gian chờ; bận ⇒ 0001 (409), 0 ghi.
        IAbpDistributedLockHandle? createHandle = null;
        try
        {
            if (s.Status == ShipmentStatus.Created)
            {
                var createKey = ShippingHubLockKeys.ShipmentCreate(s.TenantId, s.OrderId);
                createHandle = await _lock.TryAcquireAsync(createKey, wait);
                if (createHandle is null)
                    throw new BusinessException(LockErrorCodes.KhongGianhDuocKhoa).WithData("khoa", createKey);
            }

            return await CommitAsync(input.ShipmentId, input.TargetStatus, reason);
        }
        finally
        {
            if (createHandle is not null)
                await createHandle.DisposeAsync();
        }
    }

    private async Task<ShipmentDto> CommitAsync(Guid shipmentId, ShipmentStatus target, string reason)
    {
        Shipment s;
        ProviderEventDecision decision;
        var now = _clock.Now.ToUniversalTime();
        try
        {
            using var uow = _uow.Begin(requiresNew: true, isTransactional: true);
            s = await _shipments.GetAsync(shipmentId);

            // Domain NÉM 0206 (đích tiền/Cancelled) → 0208 (nguồn hấp thụ) → 0205 (cạnh không có) — KHÔNG viết lại ở đây.
            decision = s.OverrideStatus(target, reason, now);

            var ev = BuildManualEvent(s, decision, now);
            await _shipments.UpdateAsync(s);
            await _events.InsertAsync(ev, autoSave: true);

            foreach (var eto in ShipmentEtoFactory.ForProviderEvent(s, decision, ev))
                await _bus.PublishAsync(eto.GetType(), eto, onUnitOfWorkComplete: true, useOutbox: true);

            await uow.CompleteAsync();
        }
        catch (Exception ex) when (ViPhamRangBuocDb.LaXungDotDuLieu(ex))
        {
            // E7: `xmin` lệch (webhook/đối soát ghi cùng lúc) — rollback; KHÔNG im lặng (SRS §8.2 #6: lệch ⇒ NÉM).
            _logger.LogWarning(
                "Sửa tay gặp xung đột đồng thời (xmin) — rollback, 0 dòng manual:*, 0 ETO. ShipmentId={ShipmentId} To={To}",
                shipmentId, target);
            throw new BusinessException(ShippingHubErrorCodes.DeliveryStatusTransitionInvalid, innerException: ex)
                .WithData("shipmentId", shipmentId)
                .WithData("to", target.ToString())
                .WithData("reason", "ConcurrencyConflict");
        }

        // Audit (SRS §6.1: ghi audit): ai · vận đơn · trước → sau · lý do (đã che). Không secret.
        var maskedReason = ShipmentWebhookPayloadMasker.Apply(reason) ?? string.Empty;
        var ghiChu = $"ShipmentOverride {s.Id}: {decision.FromStatus}->{s.Status}; reason={maskedReason}; by {(_user.Id?.ToString("N") ?? "system")}.";
        _auditing?.Current?.Log.Comments.Add(ghiChu);
        _logger.LogWarning(
            "[SHP-AUDIT] ShipmentOverride {ShipmentId}: {From}->{To}; by {UserId}.",
            s.Id, decision.FromStatus, s.Status, _user.Id?.ToString("N") ?? "system");

        return ShipmentDtoMapper.ToDto(s);
    }

    /// <summary>Dòng sổ <c>manual:{guid}</c> chèn thẳng ở trạng thái cuối <c>Applied</c> (không có khoá tự nhiên — chống trùng bằng khoá phân tán + <c>xmin</c>). Thân tối thiểu, KHÔNG lý do/PII.</summary>
    private ShipmentEvent BuildManualEvent(Shipment s, ProviderEventDecision decision, DateTime now)
    {
        var id = _guid.Create();
        var payloadJson = JsonSerializer.Serialize(new
        {
            source = "manual",
            from = decision.FromStatus.ToString(),
            to = decision.ToStatus.ToString(),
            at = now.ToString("O", CultureInfo.InvariantCulture),
        });

        var ev = new ShipmentEvent(
            id,
            s.TenantId,
            s.ProviderCode,
            ShipmentEventKeys.Manual(id),
            s.ProviderTrackingCode,
            providerStatusCode: null,
            providerOccurredAtUtc: null,
            receivedAtUtc: now,
            CanonicalJsonHasher.Bam(payloadJson),
            CanonicalJsonHasher.PhienBanHienHanh,
            ShipmentWebhookPayloadMasker.Apply(payloadJson) ?? string.Empty,
            sourceIp: null,
            correlationId: Truncate(_correlation.Get() ?? Guid.NewGuid().ToString("N"), ShippingHubConsts.CorrelationIdMaxLength));
        ev.DanhDau(ShipmentEventStatus.Applied, null, decision.ToStatus, now);
        return ev;
    }

    private async Task<Shipment> ReadAsync(Guid shipmentId)
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        var s = await _shipments.GetAsync(shipmentId);
        await uow.CompleteAsync();
        return s;
    }

    private async Task<int> ReadLockWaitSecondsAsync()
    {
        var raw = await _settings.GetOrNullAsync(ShippingHubSettingNames.LockWaitSeconds);
        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) && v >= 1
            ? v
            : ShippingHubSettingNames.Defaults.LockWaitSeconds;
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
