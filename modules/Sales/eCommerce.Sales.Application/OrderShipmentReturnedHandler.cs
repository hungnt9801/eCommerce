using System.Text.Json;
using eCommerce.Kernel.Observability;
using eCommerce.Marketplace;
using eCommerce.Messaging;
using eCommerce.Messaging.DeadLetter;
using eCommerce.Messaging.Idempotency;
using eCommerce.Orders;
using eCommerce.ShippingHub.Events;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;

namespace eCommerce.Application.Sales;

/// <summary>
/// Hàng hoàn đã về và đã đối soát ⇒ đưa ĐƠN tới `ReturnConfirmed` (`SAL-006-arch` §5.7, `D-651`). Không nhập kho, không tạo phiếu trả,
/// không đụng tiền: nhân viên đếm hàng rồi tự chuyển `Returned`, bước đó mới sinh chứng từ kho.
///
/// Đơn không có đường đi, hoặc cùng vận đơn mà khác `OrderId` (`D-674`), là lỗi tất định ⇒ một dòng DLQ rồi kết thúc, để inbox đi tiếp.
/// Mọi lỗi khác NÉM cho inbox thử lại.
/// Guard chạy ở ngữ cảnh host với khoá mang tenant, cùng transaction với đơn (khuôn <see cref="OrderCodAdjustmentHandler"/>).
/// </summary>
public class OrderShipmentReturnedHandler : IDistributedEventHandler<ShipmentReturnedEto>, ITransientDependency
{
    /// <summary>Khoá đầy đủ `SHP:{tenantId|host}:{providerCode}:{trackingCode}:Returned` (`SAL-006` §7.3).</summary>
    public const string IdempotencyScope = "SHP";

    private const string MaLyDo = "VAN_DON_HOAN";

    private readonly IRepository<Order, Guid> _orders;
    private readonly OrderFulfillmentTransition _chuyenThucHien;
    private readonly IIdempotencyGuard _guard;
    private readonly DeadLetterWriter _dlq;
    private readonly IUnitOfWorkManager _uow;
    private readonly ICurrentTenant _tenant;
    private readonly ICorrelationIdProvider _correlation;
    private readonly ILogger<OrderShipmentReturnedHandler> _logger;
    private readonly eCommerceMetrics? _metrics;

    public OrderShipmentReturnedHandler(
        IRepository<Order, Guid> orders,
        OrderFulfillmentTransition chuyenThucHien,
        IIdempotencyGuard guard,
        DeadLetterWriter dlq,
        IUnitOfWorkManager uow,
        ICurrentTenant tenant,
        ICorrelationIdProvider correlation,
        ILogger<OrderShipmentReturnedHandler> logger,
        eCommerceMetrics? metrics = null)
    {
        _orders = orders;
        _chuyenThucHien = chuyenThucHien;
        _guard = guard;
        _dlq = dlq;
        _uow = uow;
        _tenant = tenant;
        _correlation = correlation;
        _logger = logger;
        _metrics = metrics;
    }

    /// <summary>Ném ra khỏi guard và UoW để cả đơn lẫn bản ghi guard không ghi gì ⇒ phát lại từ DLQ vẫn chạy được.</summary>
    private sealed class KhongCoDuongDiException(string lyDo) : Exception(lyDo);

    public async Task HandleEventAsync(ShipmentReturnedEto eventData)
    {
        var maTuongQuan = OrderReturnService.CatMaTuongQuan(eventData.CorrelationId);
        using var correlation = _correlation.Change(maTuongQuan);

        // Chỉ đối soát hoặc người xác nhận mới là "hàng đã về" (`SHP-002` BR-004). So theo TÊN: Sales chỉ được dùng kiểu sự kiện của hãng.
        if (eventData.ConfirmedAtUtc is null || eventData.StatusSource.ToString() is not ("Reconciliation" or "Manual"))
        {
            _metrics?.MessagingInboxFailed.Add(1,
                new KeyValuePair<string, object?>(eCommerceMetricTags.Module, "sales"),
                new KeyValuePair<string, object?>(eCommerceMetricTags.Reason, "shipment_return_unconfirmed"));
            _logger.LogWarning(
                "Sự kiện hàng hoàn CHƯA đối soát ⇒ từ chối: đơn {OrderId}, vận đơn {ProviderCode}/{TrackingCode}, nguồn {StatusSource}. " +
                "[SAL-006-HANG-HOAN-CHUA-XAC-NHAN]",
                eventData.OrderId, eventData.ProviderCode, eventData.TrackingCode, eventData.StatusSource);
            return;
        }

        var khoaVanDon = $"{eventData.ProviderCode}:{eventData.TrackingCode}:Returned";

        try
        {
            if (!await ApDungAsync(eventData, khoaVanDon, maTuongQuan))
            {
                await DayVaoDlqAsync(
                    eventData, khoaVanDon, LyDoVaoDlq.XungDotPayload,
                    $"{MessagingErrorCodes.PayloadConflict}, vận đơn đã được xử lý cho đơn khác.");
            }
        }
        catch (KhongCoDuongDiException ex)
        {
            await DayVaoDlqAsync(eventData, khoaVanDon, LyDoVaoDlq.Khac, ex.Message);
        }
    }

    /// <summary>Trả `false` khi vận đơn đã được xử lý cho đơn khác; lúc đó UoW bị bỏ, không ghi gì.</summary>
    private async Task<bool> ApDungAsync(ShipmentReturnedEto eventData, string khoaVanDon, string maTuongQuan)
    {
        using var host = _tenant.Change(null);
        var key = IdempotencyKey.Cua(IdempotencyScope, $"{eventData.TenantId?.ToString() ?? "host"}:{khoaVanDon}");

        // requiresNew: UoW của nơi giao sự kiện không dùng lại được.
        using var uow = _uow.Begin(requiresNew: true, isTransactional: true);
        var outcome = await _guard.ThucThiAsync(
            key, JsonSerializer.Serialize(new { orderId = eventData.OrderId }), async ct =>
            {
                await ChuyenDonAsync(eventData, maTuongQuan, ct);
                return eventData.OrderId.ToString("D");
            }, CancellationToken.None);

        if (outcome.Kind == IdempotencyOutcomeKind.XungDotPayload)
        {
            return false;
        }

        if (outcome.LaLoi)
        {
            throw new BusinessException(outcome.ErrorCode!).WithData("orderId", eventData.OrderId);
        }

        await uow.CompleteAsync();
        return true;
    }

    /// <summary>Đường đi tính từ trạng thái hiện tại của ĐƠN, không từ `FromStatus` của sự kiện. Thứ tự xét không đổi được (§5.7).</summary>
    private async Task ChuyenDonAsync(ShipmentReturnedEto eventData, string maTuongQuan, CancellationToken ct)
    {
        using var tenant = _tenant.Change(eventData.TenantId);

        var don = await _orders.FindAsync(eventData.OrderId, includeDetails: false, cancellationToken: ct)
                  ?? throw new KhongCoDuongDiException("Không thấy đơn.");

        if (don.FulfillmentStatus is FulfillmentStatus.ReturnConfirmed or FulfillmentStatus.Returned)
        {
            _logger.LogInformation(
                "Đơn {OrderId} đã {Status} ⇒ bỏ qua sự kiện hàng hoàn. [SAL-006-HANG-HOAN-BO-QUA]", don.Id, don.FulfillmentStatus);
            return;
        }

        // Xét TRƯỚC đường đi: đơn đã kết thúc mà trục thực hiện còn dở thì `Order` NÉM `Order:0006` và inbox thử lại vô ích.
        if (don.IsCancelled || don.ReturnStatus is ReturnStatus.Returned or ReturnStatus.ReturnRejected or ReturnStatus.Cancelled)
        {
            throw new KhongCoDuongDiException($"Đơn đã kết thúc (huỷ: {don.IsCancelled}, trục kết thúc: {don.ReturnStatus}).");
        }

        FulfillmentStatus[] cacBuoc = don.FulfillmentStatus switch
        {
            FulfillmentStatus.AwaitingPickup =>
                [FulfillmentStatus.OutForDelivery, FulfillmentStatus.Returning, FulfillmentStatus.ReturnConfirmed],
            FulfillmentStatus.OutForDelivery or FulfillmentStatus.DeliveryFailed =>
                [FulfillmentStatus.Returning, FulfillmentStatus.ReturnConfirmed],
            FulfillmentStatus.Returning => [FulfillmentStatus.ReturnConfirmed],
            _ => throw new KhongCoDuongDiException($"Đơn đang ở {don.FulfillmentStatus}, không có đường tới ReturnConfirmed.")
        };

        foreach (var buoc in cacBuoc)
        {
            await _chuyenThucHien.ChuyenAsync(
                don, buoc, StatusActorType.SystemJob, actorId: null, MaLyDo,
                reasonText: $"{eventData.ProviderCode}:{eventData.TrackingCode}", correlationId: maTuongQuan);
        }

        await _orders.UpdateAsync(don, autoSave: true, cancellationToken: ct);
    }

    /// <summary>Ghi DLQ hỏng thì NÉM (không dùng `DayVaoDlqUoWRiengAsync`, hàm đó nuốt lỗi ghi và sự kiện mất).</summary>
    private async Task DayVaoDlqAsync(ShipmentReturnedEto eventData, string khoaVanDon, LyDoVaoDlq loai, string lyDo)
    {
        using var tenant = _tenant.Change(eventData.TenantId);
        using var uow = _uow.Begin(requiresNew: true, isTransactional: true);
        var payload = JsonSerializer.Serialize(eventData);

        await _dlq.DayVaoDlqAsync(
            tenSuKien: nameof(ShipmentReturnedEto),
            khoaNghiepVu: $"{IdempotencyScope}:{khoaVanDon}",
            payloadJson: payload,
            payloadHash: CanonicalJsonHasher.Bam(payload),
            lyDo: loai,
            moTaLyDo: $"Hàng hoàn đã về nhưng đơn {eventData.OrderId} không chuyển được: {lyDo}",
            tenantId: eventData.TenantId);

        await uow.CompleteAsync();
    }
}
