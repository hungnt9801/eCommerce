using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace eCommerce.Reporting;

/// <summary>Phân loại luân chuyển (`rep-003` §5.2, `D-576` (4)). Số lưu DB, chỉ thêm ở cuối.</summary>
public enum MovementClass
{
    Fast = 0,
    Moving = 1,
    Slow = 2,
    Dead = 3,
    Unclassified = 4
}

/// <summary>
/// **VÒNG QUAY THEO KỲ** (tuần, tháng, quý) của một (kho, SKU) — `rep-003` §5.2. Ô ghi là mọi kỳ có cùng
/// <see cref="PeriodEnd"/> (`D-723`).
/// </summary>
public class RptInventoryTurnover : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public DateOnly PeriodStart { get; protected set; }

    public DateOnly PeriodEnd { get; protected set; }

    public Guid WarehouseId { get; protected set; }

    public string Sku { get; protected set; } = default!;

    public decimal OpeningQty { get; protected set; }

    public decimal ClosingQty { get; protected set; }

    public decimal AverageQty { get; protected set; }

    /// <summary>Cùng với hai cột giá trị: hoặc đủ cả ba, hoặc cả ba `null` ⇔ <see cref="CostMissing"/> (`D-576` (3)).</summary>
    public decimal? CogsAmount { get; protected set; }

    public decimal? OpeningValueAmount { get; protected set; }

    public decimal? ClosingValueAmount { get; protected set; }

    public decimal? TurnoverRatio { get; protected set; }

    public int? DaysOfInventory { get; protected set; }

    public MovementClass MovementClass { get; protected set; }

    /// <summary>Số ngày có snapshot trong kỳ (BR-013).</summary>
    public int CoveredDays { get; protected set; }

    public bool CostMissing { get; protected set; }

    public string Currency { get; protected set; } = default!;

    /// <summary>Tham chiếu mềm `RepRunLogs.Id` (không FK).</summary>
    public Guid RunId { get; protected set; }

    protected RptInventoryTurnover() { }

    public RptInventoryTurnover(Guid id, Guid? tenantId, KyVongQuay ky, DongVongQuay dong, Guid runId) : base(id)
    {
        ArgumentNullException.ThrowIfNull(ky);
        ArgumentNullException.ThrowIfNull(dong);

        TenantId = tenantId;
        PeriodStart = ky.Tu;
        PeriodEnd = ky.Den;
        WarehouseId = dong.KhoId;
        Sku = dong.Sku;
        OpeningQty = dong.OpeningQty;
        ClosingQty = dong.ClosingQty;
        AverageQty = dong.AverageQty;
        CogsAmount = dong.CogsAmount;
        OpeningValueAmount = dong.OpeningValueAmount;
        ClosingValueAmount = dong.ClosingValueAmount;
        TurnoverRatio = dong.TurnoverRatio;
        DaysOfInventory = dong.DaysOfInventory;
        MovementClass = dong.MovementClass;
        CoveredDays = dong.CoveredDays;
        CostMissing = dong.CostMissing;
        Currency = eCommerce.Kernel.Money.Currency.Vnd.Code;
        RunId = runId;
    }
}
