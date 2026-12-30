using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace eCommerce.Reporting;

/// <summary>Hiện thực <see cref="ICongGhiAnhTon"/> bằng <see cref="ChenLo"/> (`REP-003-arch` §5.3, `D-744`).</summary>
public class CongGhiAnhTon : ICongGhiAnhTon, ITransientDependency
{
    private const string Bang = "RptInventoryDailySnapshots";

    private static readonly CotChen<RptInventoryDailySnapshot>[] CotMang =
    [
        Cot("Id", "uuid", x => x.Id),
        Cot("BusinessDate", "date", x => x.BusinessDate),
        Cot("WarehouseId", "uuid", x => x.WarehouseId),
        Cot("Sku", "text", x => x.Sku),
        Cot("OpeningQty", "numeric", x => x.OpeningQty),
        Cot("ReceiptQty", "numeric", x => x.ReceiptQty),
        Cot("SaleQty", "numeric", x => x.SaleQty),
        Cot("ReturnQty", "numeric", x => x.ReturnQty),
        Cot("AdjustmentDelta", "numeric", x => x.AdjustmentDelta),
        Cot("TransferInQty", "numeric", x => x.TransferInQty),
        Cot("TransferOutQty", "numeric", x => x.TransferOutQty),
        Cot("ClosingOnHand", "numeric", x => x.ClosingOnHand),
        Cot("ClosingReserved", "numeric", x => x.ClosingReserved),
        Cot("ClosingAvailable", "numeric", x => x.ClosingAvailable),
        Cot("InventoryValueAmount", "numeric", x => x.InventoryValueAmount),
        Cot("Currency", "text", x => x.Currency),
        Cot("CostMissing", "boolean", x => x.CostMissing),
        Cot("LastAggregatedAtUtc", "timestamptz", x => x.LastAggregatedAtUtc),
        Cot("RunId", "uuid", x => x.RunId)
    ];

    /// <summary>Mọi cột của câu `INSERT`, kể cả `TenantId`; phải bằng đúng danh sách cột của bảng trong model EF.</summary>
    public static IReadOnlyList<string> CacCot { get; } = [ChenLo.CotTenant, .. CotMang.Select(x => x.Ten)];

    private readonly IRepository<RptInventoryDailySnapshot, Guid> _anh;
    private readonly IUnitOfWorkManager _uow;
    private readonly ICurrentTenant _tenant;

    public CongGhiAnhTon(IRepository<RptInventoryDailySnapshot, Guid> anh, IUnitOfWorkManager uow, ICurrentTenant tenant)
    {
        _anh = anh;
        _uow = uow;
        _tenant = tenant;
    }

    /// <inheritdoc />
    public Task ChenAsync(IReadOnlyList<RptInventoryDailySnapshot> dong, CancellationToken ct = default)
        => ChenLo.ChenAsync(_uow, _tenant, () => _anh.GetDbContextAsync(), Bang, CotMang, dong, ct);

    private static CotChen<RptInventoryDailySnapshot> Cot<TGiaTri>(
        string ten, string kieuPg, Converter<RptInventoryDailySnapshot, TGiaTri> lay)
        => new(ten, kieuPg, lo => Array.ConvertAll(lo, lay));
}
