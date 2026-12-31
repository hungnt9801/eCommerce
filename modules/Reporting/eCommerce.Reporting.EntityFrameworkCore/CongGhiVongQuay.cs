using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace eCommerce.Reporting;

/// <summary>
/// Hiện thực <see cref="ICongGhiVongQuay"/> bằng <see cref="ChenLo"/> (`REP-003-arch` §5.3). Bảng đủ điều kiện bỏ sự kiện
/// entity như bảng ảnh tồn: `Entity&lt;Guid&gt;` trơn, không cột audit, không ai nghe sự kiện hay chép lịch sử của nó.
/// </summary>
public class CongGhiVongQuay : ICongGhiVongQuay, ITransientDependency
{
    private const string Bang = "RptInventoryTurnover";

    private static readonly CotChen<RptInventoryTurnover>[] CotMang =
    [
        Cot("Id", "uuid", x => x.Id),
        Cot("PeriodStart", "date", x => x.PeriodStart),
        Cot("PeriodEnd", "date", x => x.PeriodEnd),
        Cot("WarehouseId", "uuid", x => x.WarehouseId),
        Cot("Sku", "text", x => x.Sku),
        Cot("OpeningQty", "numeric", x => x.OpeningQty),
        Cot("ClosingQty", "numeric", x => x.ClosingQty),
        Cot("AverageQty", "numeric", x => x.AverageQty),
        Cot("CogsAmount", "numeric", x => x.CogsAmount),
        Cot("OpeningValueAmount", "numeric", x => x.OpeningValueAmount),
        Cot("ClosingValueAmount", "numeric", x => x.ClosingValueAmount),
        Cot("TurnoverRatio", "numeric", x => x.TurnoverRatio),
        Cot("DaysOfInventory", "integer", x => x.DaysOfInventory),
        Cot("MovementClass", "integer", x => (int)x.MovementClass),
        Cot("CoveredDays", "integer", x => x.CoveredDays),
        Cot("CostMissing", "boolean", x => x.CostMissing),
        Cot("Currency", "text", x => x.Currency),
        Cot("RunId", "uuid", x => x.RunId)
    ];

    /// <summary>Mọi cột của câu `INSERT`, kể cả `TenantId`; phải bằng đúng danh sách cột của bảng trong model EF.</summary>
    public static IReadOnlyList<string> CacCot { get; } = [ChenLo.CotTenant, .. CotMang.Select(x => x.Ten)];

    private readonly IRepository<RptInventoryTurnover, Guid> _bang;
    private readonly IUnitOfWorkManager _uow;
    private readonly ICurrentTenant _tenant;

    public CongGhiVongQuay(IRepository<RptInventoryTurnover, Guid> bang, IUnitOfWorkManager uow, ICurrentTenant tenant)
    {
        _bang = bang;
        _uow = uow;
        _tenant = tenant;
    }

    /// <inheritdoc />
    public Task ChenAsync(IReadOnlyList<RptInventoryTurnover> dong, CancellationToken ct = default)
        => ChenLo.ChenAsync(_uow, _tenant, () => _bang.GetDbContextAsync(), Bang, CotMang, dong, ct);

    private static CotChen<RptInventoryTurnover> Cot<TGiaTri>(
        string ten, string kieuPg, Converter<RptInventoryTurnover, TGiaTri> lay)
        => new(ten, kieuPg, lo => Array.ConvertAll(lo, lay));
}
