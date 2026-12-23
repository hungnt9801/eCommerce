using System.Text.Json;
using eCommerce.Kernel.Observability;
using eCommerce.Messaging.Idempotency;
using eCommerce.ShippingHub.Events;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>Vận đơn vừa tạo ⇒ có dòng sổ COD (<c>shp-003</c> §3.3). Giao lặp ⇒ vẫn một dòng; lỗi ⇒ NÉM để inbox thử lại.</summary>
public class ShipmentCodRecordCreatedHandler : IDistributedEventHandler<ShipmentCreatedEto>, ITransientDependency
{
    /// <summary>Khoá đầy đủ <c>CodRecordCreate:{tenant|host}:{shipmentId}</c>.</summary>
    public const string IdempotencyScope = "CodRecordCreate";

    private readonly ShipmentCodRecordProvisioner _provisioner;
    private readonly IIdempotencyGuard _guard;
    private readonly IUnitOfWorkManager _uow;
    private readonly ICurrentTenant _tenant;

    public ShipmentCodRecordCreatedHandler(ShipmentCodRecordProvisioner provisioner, IIdempotencyGuard guard, IUnitOfWorkManager uow, ICurrentTenant tenant)
    {
        _provisioner = provisioner;
        _guard = guard;
        _uow = uow;
        _tenant = tenant;
    }

    public async Task HandleEventAsync(ShipmentCreatedEto eventData)
    {
        // Guard không gán TenantId cho bản ghi của nó ⇒ chạy guard ở phía host thì lần giao lại mới tìm thấy bản ghi; khoá đã mang tenant. Phần ghi dòng COD đổi sang tenant của sự kiện.
        using var host = _tenant.Change(null);
        var key = IdempotencyKey.Cua(IdempotencyScope, $"{eventData.TenantId?.ToString() ?? ShippingHubConsts.HostTenantKey}:{eventData.ShipmentId}");
        var payload = JsonSerializer.Serialize(new { shipmentId = eventData.ShipmentId });

        // Bản ghi guard và dòng COD commit trong CÙNG một transaction (D-646): lỗi hay chết giữa chừng không để lại bản ghi DangXuLy chặn mọi lần giao lại.
        // Thua đua chèn ⇒ chạy lại cả UoW, gồm guard.
        await _provisioner.RetryOnInsertRaceAsync(async () =>
        {
            using var uow = _uow.Begin(requiresNew: true, isTransactional: true);
            var outcome = await _guard.ThucThiAsync(
                key, payload, async _ => (await ProvisionAsync(eventData.TenantId, eventData.ShipmentId)).ToString("D"), CancellationToken.None);
            if (outcome.LaLoi)
                throw new BusinessException(outcome.ErrorCode!).WithData("shipmentId", eventData.ShipmentId);

            await uow.CompleteAsync();
            return outcome;
        });
    }

    private async Task<Guid> ProvisionAsync(Guid? tenantId, Guid shipmentId)
    {
        using var tenant = _tenant.Change(tenantId);
        return (await _provisioner.DamBaoDongAsync(shipmentId)).Id;
    }
}

/// <summary>
/// Vận đơn được xác nhận đã giao ⇒ đánh giá lại dòng COD đã khớp đối soát trước đó (<c>shp-003</c> §3.3, cửa 2). Chưa đủ điều kiện ⇒ 0 ghi, 0 sự kiện, không lỗi.
/// Giao lặp ⇒ dòng đã <c>Collected</c> nên không phát lần hai; hai luồng cùng ghi ⇒ <c>xmin</c> cho một bên thắng, bên kia NÉM để inbox thử lại.
/// </summary>
public class ShipmentCodRecordDeliveredHandler : IDistributedEventHandler<ShipmentDeliveredEto>, ITransientDependency
{
    private readonly IRepository<Shipment, Guid> _shipments;
    private readonly IRepository<ShipmentCodRecord, Guid> _codRecords;
    private readonly IUnitOfWorkManager _uow;
    private readonly IDistributedEventBus _bus;
    private readonly ICurrentTenant _tenant;
    private readonly IGuidGenerator _guid;
    private readonly IClock _clock;
    private readonly ILogger<ShipmentCodRecordDeliveredHandler> _logger;
    private readonly eCommerceMetrics? _metrics;

    public ShipmentCodRecordDeliveredHandler(
        IRepository<Shipment, Guid> shipments,
        IRepository<ShipmentCodRecord, Guid> codRecords,
        IUnitOfWorkManager uow,
        IDistributedEventBus bus,
        ICurrentTenant tenant,
        IGuidGenerator guid,
        IClock clock,
        ILogger<ShipmentCodRecordDeliveredHandler> logger,
        eCommerceMetrics? metrics = null)
    {
        _shipments = shipments;
        _codRecords = codRecords;
        _uow = uow;
        _bus = bus;
        _tenant = tenant;
        _guid = guid;
        _clock = clock;
        _logger = logger;
        _metrics = metrics;
    }

    public async Task HandleEventAsync(ShipmentDeliveredEto eventData)
    {
        using var tenant = _tenant.Change(eventData.TenantId);
        using var uow = _uow.Begin(requiresNew: true, isTransactional: true);

        // Trạng thái lấy từ DB, không từ sự kiện: sự kiện có thể tới muộn hoặc tới lại.
        var record = await _codRecords.FindAsync(r => r.ShipmentId == eventData.ShipmentId);
        if (record is null)
            return;
        var shipment = await _shipments.GetAsync(eventData.ShipmentId);
        if (!record.DanhGiaLaiKhiVanDonXacNhan(shipment))
            return;

        await _codRecords.UpdateAsync(record, autoSave: true);
        await _bus.PublishAsync(
            CodEtoFactory.Collected(record, shipment, _guid.Create(), _clock.Now.ToUniversalTime(), eventData.CorrelationId), onUnitOfWorkComplete: true, useOutbox: true);
        await uow.CompleteAsync();

        ShippingCodTelemetry.Collected(_metrics, shipment.ProviderCode, record.Amount);
        _logger.LogInformation(
            "COD: đã thu theo đối soát. Provider={Provider} ShipmentId={ShipmentId} Amount={Amount} ReconLineId={ReconLineId} CollectedAtUtc={CollectedAtUtc} CorrelationId={CorrelationId}",
            shipment.ProviderCode, record.ShipmentId, record.Amount, record.ReconLineId, record.CollectedAtUtc, eventData.CorrelationId);
    }
}
