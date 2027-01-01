using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;

namespace eCommerce.Inventory.Reporting;

/// <inheritdoc cref="IWarehouseNameLookup"/>
/// <remarks>
/// Để nguyên data filter của ABP (tenant, xoá mềm); KHÔNG lọc <c>IsActive</c>. Câu đọc chỉ chiếu ba cột. Xếp trong bộ nhớ như
/// <c>WarehouseAppService</c>: <c>ORDER BY</c> của PostgreSQL theo collation của DB nên thứ tự có thể khác giữa hai máy.
/// </remarks>
public class WarehouseNameLookup : IWarehouseNameLookup, ITransientDependency
{
    private const int SoIdToiDa = 1000;

    private readonly IRepository<Warehouse, Guid> _kho;
    private readonly IAsyncQueryableExecuter _exec;

    public WarehouseNameLookup(IRepository<Warehouse, Guid> kho, IAsyncQueryableExecuter exec)
    {
        _kho = kho;
        _exec = exec;
    }

    public async Task<IReadOnlyList<WarehouseNameDto>> GetByIdsAsync(
        IReadOnlyCollection<Guid> warehouseIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(warehouseIds);

        if (warehouseIds.Count > SoIdToiDa)
        {
            throw new ArgumentException($"Tối đa {SoIdToiDa} id kho một lần.", nameof(warehouseIds));
        }

        if (warehouseIds.Count == 0)
        {
            return [];
        }

        var ids = warehouseIds.Distinct().ToList();
        return await DocAsync((await _kho.GetQueryableAsync()).Where(x => ids.Contains(x.Id)), ct);
    }

    public async Task<IReadOnlyList<WarehouseNameDto>> GetAllAsync(CancellationToken ct = default)
        => await DocAsync(await _kho.GetQueryableAsync(), ct);

    private async Task<IReadOnlyList<WarehouseNameDto>> DocAsync(IQueryable<Warehouse> q, CancellationToken ct)
    {
        var ds = await _exec.ToListAsync(q.Select(x => new WarehouseNameDto { Id = x.Id, Code = x.Code, Name = x.Name }), ct);

        return ds.OrderBy(x => x.Code, StringComparer.Ordinal).ToList();
    }
}
