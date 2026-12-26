using System.Linq.Expressions;
using eCommerce.ShippingHub.Deliveries;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;

namespace eCommerce.ShippingHub.Shipments;

/// <inheritdoc cref="IDeliveredShipmentReader"/>
/// <remarks>Mỗi method MỘT câu SQL trên <c>ShpShipments</c>, chiếu thẳng ra các cột cần đọc ⇒ không entity nào bị theo dõi thay đổi.</remarks>
public class DeliveredShipmentReader : IDeliveredShipmentReader, ITransientDependency
{
    /// <summary>Trần một trang và một lô đơn.</summary>
    private const int MaxBatchSize = 1000;

    /// <summary>Cặp điều kiện của MỌI câu đọc: <c>CK_ShpShipments_BR004</c> bảo đảm dòng thoả nó có <c>ConfirmedAtUtc</c>.</summary>
    private static readonly Expression<Func<Shipment, bool>> DaGiaoDaDoiSoat =
        s => s.Status == ShipmentStatus.Delivered && s.StatusSource == ShipmentStatusSource.Reconciliation;

    private static readonly Expression<Func<Shipment, DeliveredShipmentDto>> SangDto = s => new DeliveredShipmentDto
    {
        ShipmentId = s.Id,
        OrderId = s.OrderId,
        DeliveryEventAtUtc = s.ProviderDeliveredAtUtc ?? s.ConfirmedAtUtc!.Value,
        ConfirmedAtUtc = s.ConfirmedAtUtc!.Value,
    };

    private readonly IRepository<Shipment, Guid> _shipments;
    private readonly IAsyncQueryableExecuter _exec;

    public DeliveredShipmentReader(IRepository<Shipment, Guid> shipments, IAsyncQueryableExecuter exec)
    {
        _shipments = shipments;
        _exec = exec;
    }

    public async Task<DeliveredShipmentPageDto> GetPageAsync(GetDeliveredShipmentPageInput input, CancellationToken ct = default)
    {
        Validate(input);
        var (fromUtc, toUtc, pageSize) = (input.FromUtc, input.ToUtc, input.PageSize);

        // Hai vế OR riêng, KHÔNG COALESCE: mỗi vế đi được một index partial của ShpShipments (shp-002 §5.2).
        var shipments = (await _shipments.GetQueryableAsync())
            .Where(DaGiaoDaDoiSoat)
            .Where(s => (s.ProviderDeliveredAtUtc >= fromUtc && s.ProviderDeliveredAtUtc < toUtc)
                        || (s.ConfirmedAtUtc >= fromUtc && s.ConfirmedAtUtc < toUtc));
        if (input is { AfterConfirmedAtUtc: { } afterUtc, AfterShipmentId: { } afterId })
        {
            // Keyset: so `uuid` do DB quyết.
            shipments = shipments.Where(s => s.ConfirmedAtUtc > afterUtc || (s.ConfirmedAtUtc == afterUtc && s.Id.CompareTo(afterId) > 0));
        }

        var rows = await _exec.ToListAsync(
            shipments.OrderBy(s => s.ConfirmedAtUtc).ThenBy(s => s.Id).Take(pageSize + 1).Select(SangDto), // +1 dòng chỉ để đặt HasMore
            ct);

        return new DeliveredShipmentPageDto { Items = rows.Take(pageSize).ToList(), HasMore = rows.Count > pageSize };
    }

    public async Task<IReadOnlyList<DeliveredShipmentDto>> GetByOrderIdsAsync(IReadOnlyCollection<Guid> orderIds, CancellationToken ct = default)
    {
        var ids = Validate(orderIds);

        return await _exec.ToListAsync(
            (await _shipments.GetQueryableAsync())
                .Where(DaGiaoDaDoiSoat)
                .Where(s => ids.Contains(s.OrderId))
                .OrderBy(s => s.ConfirmedAtUtc).ThenBy(s => s.Id)
                .Select(SangDto),
            ct);
    }

    private static void Validate(GetDeliveredShipmentPageInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        EnsureUtc(input.FromUtc, nameof(input.FromUtc));
        EnsureUtc(input.ToUtc, nameof(input.ToUtc));
        if (input.FromUtc >= input.ToUtc)
            throw new ArgumentException("FromUtc phải nhỏ hơn ToUtc.", nameof(input));
        if (input.AfterConfirmedAtUtc.HasValue != input.AfterShipmentId.HasValue)
            throw new ArgumentException("AfterConfirmedAtUtc và AfterShipmentId phải cùng có hoặc cùng trống.", nameof(input));
        if (input.AfterConfirmedAtUtc is { } afterUtc)
            EnsureUtc(afterUtc, nameof(input.AfterConfirmedAtUtc));
        if (input.PageSize is < 1 or > MaxBatchSize)
            throw new ArgumentOutOfRangeException(nameof(input), input.PageSize, $"PageSize phải trong [1, {MaxBatchSize}].");
    }

    /// <returns>Bản chụp danh sách đơn đã kiểm — câu truy vấn dùng đúng bản này.</returns>
    private static Guid[] Validate(IReadOnlyCollection<Guid> orderIds)
    {
        ArgumentNullException.ThrowIfNull(orderIds);

        var ids = orderIds.ToArray();
        if (ids.Length is < 1 or > MaxBatchSize)
            throw new ArgumentOutOfRangeException(nameof(orderIds), ids.Length, $"Số đơn phải trong [1, {MaxBatchSize}].");
        if (ids.Distinct().Count() != ids.Length)
            throw new ArgumentException("OrderId không được trùng.", nameof(orderIds));

        return ids;
    }

    private static void EnsureUtc(DateTime value, string name)
    {
        if (value.Kind != DateTimeKind.Utc)
            throw new ArgumentException($"{name} phải có Kind = Utc.", name);
    }
}
