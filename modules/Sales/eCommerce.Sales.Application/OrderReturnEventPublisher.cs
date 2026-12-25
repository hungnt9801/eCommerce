using eCommerce.Orders;
using eCommerce.Sales.Events;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Tracing;

namespace eCommerce.Application.Sales;

/// <summary>Dựng và phát 6 sự kiện phiếu trả qua outbox của UoW hiện tại: UoW rollback thì không sự kiện nào ra ngoài.</summary>
public class OrderReturnEventPublisher : IOrderReturnEventPublisher, ITransientDependency
{
    private readonly IDistributedEventBus _bus;
    private readonly ICorrelationIdProvider _correlation;

    public OrderReturnEventPublisher(IDistributedEventBus bus, ICorrelationIdProvider correlation)
    {
        _bus = bus;
        _correlation = correlation;
    }

    public Task DaYeuCauAsync(OrderReturn phieu, IReadOnlyCollection<OrderReturnLine> dong, MocSuKienPhieuTra moc)
        => PhatAsync(new OrderReturnRequestedEto { ReasonCode = phieu.ReasonCode, Lines = CacDong(dong) }, phieu, moc);

    public Task DaDuyetAsync(OrderReturn phieu, IReadOnlyCollection<OrderReturnLine> dong, MocSuKienPhieuTra moc, Guid? nguoiDuyet)
        => PhatAsync(new OrderReturnApprovedEto
        {
            ReasonCode = phieu.ReasonCode,
            Lines = CacDong(dong),
            ApprovedBy = nguoiDuyet,
            RefundExpectedAmount = dong.Sum(x => x.RefundAmount)
        }, phieu, moc);

    public Task DaTuChoiAsync(OrderReturn phieu, IReadOnlyCollection<OrderReturnLine> dong, MocSuKienPhieuTra moc, string reasonCode)
        => PhatAsync(new OrderReturnRejectedEto { ReasonCode = reasonCode, Lines = CacDong(dong) }, phieu, moc);

    public Task DaNhanHangAsync(OrderReturn phieu, IReadOnlyCollection<OrderReturnLine> dong, MocSuKienPhieuTra moc)
        => PhatAsync(new OrderReturnReceivedEto
        {
            WarehouseId = phieu.WarehouseId,
            ReceiptRevision = phieu.LastReceiptRevision!.Value,
            Lines = dong.Select(x => new OrderReturnReceivedLineEto
            {
                OrderLineId = x.OrderLineId,
                Sku = x.Sku,
                ReceivedQuantity = x.ReceivedQuantity,
                Disposition = x.Disposition.ToString()
            }).ToList()
        }, phieu, moc);

    public Task DaDongAsync(OrderReturn phieu, IReadOnlyCollection<OrderReturnLine> dong, MocSuKienPhieuTra moc)
        => PhatAsync(new OrderReturnedEto
        {
            RefundedAmount = phieu.RefundedAmount,
            RefundCurrency = phieu.RefundCurrency,
            TaxRefundedAmount = phieu.TaxRefundedAmount,
            Lines = CacDong(dong)
        }, phieu, moc);

    public Task DaHoanTienAsync(OrderReturn phieu, OrderRefund lanHoan, MocSuKienPhieuTra moc)
        => PhatAsync(new RefundIssuedEto
        {
            RefundId = lanHoan.Id,
            Amount = lanHoan.Amount,
            Currency = lanHoan.Currency,
            Method = lanHoan.Method.ToString(),
            ProviderRefundId = lanHoan.ProviderRefundId
        }, phieu, moc);

    private Task PhatAsync<TEto>(TEto eto, OrderReturn phieu, MocSuKienPhieuTra moc)
        where TEto : OrderReturnEtoBase
    {
        eto.EventId = moc.EventId;
        eto.AggregateVersion = moc.Version;
        eto.OccurredOn = moc.AtUtc;
        eto.ReturnId = phieu.Id;
        eto.OrderId = phieu.OrderId;
        eto.TenantId = phieu.TenantId;
        eto.ChannelCode = phieu.ChannelCode;
        eto.CorrelationId = OrderReturnService.CatMaTuongQuan(_correlation.Get());

        return _bus.PublishAsync(eto, onUnitOfWorkComplete: true, useOutbox: true);
    }

    private static List<OrderReturnLineEto> CacDong(IReadOnlyCollection<OrderReturnLine> dong)
        => dong.Select(x => new OrderReturnLineEto
        {
            OrderLineId = x.OrderLineId, Sku = x.Sku, Quantity = x.Quantity, RefundAmount = x.RefundAmount
        }).ToList();
}
