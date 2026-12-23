using System.Text.Json;
using eCommerce.Kernel.Money;
using eCommerce.Messaging.Idempotency;
using eCommerce.Orders;
using eCommerce.ShippingHub.Events;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace eCommerce.Application.Sales;

/// <summary>
/// Hãng đã xác nhận đổi COD ⇒ đặt lại <c>Order.CodAmount</c> (<c>SHP-003</c> §7.1 khối <c>D-117</c>; CR-1 <c>sal-003</c> §7.5; <c>D-626</c>).
///
/// Fail-closed: không thấy đơn (<c>eCommerce:Order:0012</c>) hoặc số đang lưu lệch (<c>0013</c>) ⇒ NÉM để inbox giữ sự kiện — KHÔNG log rồi bỏ qua như
/// <see cref="OrderPaymentStatusHandler"/>. Không đổi trạng thái đơn, không phát ETO.
///
/// Guard chạy ở ngữ cảnh host với khoá mang tenant (bản ghi guard không được gán tenant ⇒ ở tenant khác host lần giao lại không tìm thấy nó);
/// đơn được đọc/ghi trong tenant của sự kiện. Bản ghi guard và số tiền của đơn commit trong CÙNG một transaction: so-và-đặt áp lần hai sẽ ném,
/// nên không được phép có khoảng "đơn đã đổi mà guard chưa ghi xong".
/// </summary>
public class OrderCodAdjustmentHandler : IDistributedEventHandler<CodAdjustmentConfirmedEto>, ITransientDependency
{
    /// <summary>Khoá đầy đủ <c>CodAdjustConfirmed:{tenantId|host}:{adjustmentId}</c>.</summary>
    public const string IdempotencyScope = "CodAdjustConfirmed";

    private readonly IRepository<Order, Guid> _orders;
    private readonly IIdempotencyGuard _guard;
    private readonly IUnitOfWorkManager _uow;
    private readonly ICurrentTenant _tenant;
    private readonly ILogger<OrderCodAdjustmentHandler> _logger;

    public OrderCodAdjustmentHandler(
        IRepository<Order, Guid> orders,
        IIdempotencyGuard guard,
        IUnitOfWorkManager uow,
        ICurrentTenant tenant,
        ILogger<OrderCodAdjustmentHandler> logger)
    {
        _orders = orders;
        _guard = guard;
        _uow = uow;
        _tenant = tenant;
        _logger = logger;
    }

    public async Task HandleEventAsync(CodAdjustmentConfirmedEto eventData)
    {
        using var host = _tenant.Change(null);
        var key = IdempotencyKey.Cua(IdempotencyScope, $"{eventData.TenantId?.ToString() ?? "host"}:{eventData.AggregateId}");
        var payload = JsonSerializer.Serialize(new
        {
            orderId = eventData.OrderId,
            oldCodAmount = eventData.OldCodAmount,
            newCodAmount = eventData.NewCodAmount,
            currency = eventData.Currency,
        });

        // requiresNew: UoW của nơi giao sự kiện không dùng lại được.
        using var uow = _uow.Begin(requiresNew: true, isTransactional: true);
        var outcome = await _guard.ThucThiAsync(
            key, payload, async ct =>
            {
                await ApplyAsync(eventData, ct);
                return eventData.OrderId.ToString("D");
            }, CancellationToken.None);

        if (outcome.LaLoi)
        {
            throw new BusinessException(outcome.ErrorCode!).WithData("adjustmentId", eventData.AggregateId);
        }

        await uow.CompleteAsync();

        if (outcome.DaChayXuLy)
        {
            _logger.LogInformation(
                "COD đơn đổi theo vận đơn: AdjustmentId={AdjustmentId} OrderId={OrderId} {OldCodAmount} -> {NewCodAmount} {Currency}",
                eventData.AggregateId, eventData.OrderId, eventData.OldCodAmount, eventData.NewCodAmount, eventData.Currency);
        }
    }

    private async Task ApplyAsync(CodAdjustmentConfirmedEto eventData, CancellationToken ct)
    {
        using var tenant = _tenant.Change(eventData.TenantId);

        var order = await _orders.FindAsync(eventData.OrderId, includeDetails: false, cancellationToken: ct)
                    ?? throw new BusinessException(OrderErrorCodes.KhongTimThayDon)
                        .WithData("orderId", eventData.OrderId)
                        .WithData("adjustmentId", eventData.AggregateId);

        if (!Currency.TryFromCode(eventData.Currency, out var currency))
        {
            throw new BusinessException(OrderErrorCodes.CodKhongKhopVanDon)
                .WithData("orderId", eventData.OrderId)
                .WithData("adjustmentId", eventData.AggregateId);
        }

        order.CapNhatCodTheoVanDon(
            Money.Cua(eventData.OldCodAmount, currency), Money.Cua(eventData.NewCodAmount, currency), eventData.AggregateId);

        await _orders.UpdateAsync(order, autoSave: true, cancellationToken: ct);
    }
}
