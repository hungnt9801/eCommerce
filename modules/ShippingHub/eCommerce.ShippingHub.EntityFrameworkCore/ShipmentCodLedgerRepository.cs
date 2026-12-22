using Microsoft.EntityFrameworkCore;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;

namespace eCommerce.ShippingHub.Shipments;

/// <inheritdoc cref="IShipmentCodLedgerRepository"/>
public class ShipmentCodLedgerRepository : IShipmentCodLedgerRepository, ITransientDependency
{
    private readonly IRepository<Shipment, Guid> _shipments;

    public ShipmentCodLedgerRepository(IRepository<Shipment, Guid> shipments) => _shipments = shipments;

    public async Task<bool> TrySetCodAmountAsync(
        Guid shipmentId, decimal oldCodAmount, decimal newCodAmount, DateTime confirmedAtUtc, CancellationToken cancellationToken = default)
    {
        var changed = await (await _shipments.GetQueryableAsync())
            .Where(s => s.Id == shipmentId && s.CodAmount.Equals(oldCodAmount))
            .ExecuteUpdateAsync(
                set => set.SetProperty(s => s.CodAmount, newCodAmount).SetProperty(s => s.CodLastConfirmedAtUtc, confirmedAtUtc),
                cancellationToken);
        return changed == 1;
    }
}
