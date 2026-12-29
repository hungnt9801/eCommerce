using eCommerce.Kernel.Money;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace eCommerce.Reporting;

/// <summary>
/// **TỒN CUỐI NGÀY** theo (ngày, kho, SKU) — `rep-003` §5.2. Read-model: thay thế cả ô ngày, không sửa từng dòng.
/// </summary>
public class RptInventoryDailySnapshot : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    /// <summary>Ngày kinh doanh.</summary>
    public DateOnly BusinessDate { get; protected set; }

    public Guid WarehouseId { get; protected set; }

    public string Sku { get; protected set; } = default!;

    public decimal OpeningQty { get; protected set; }

    public decimal ReceiptQty { get; protected set; }

    public decimal SaleQty { get; protected set; }

    public decimal ReturnQty { get; protected set; }

    public decimal AdjustmentDelta { get; protected set; }

    public decimal TransferInQty { get; protected set; }

    public decimal TransferOutQty { get; protected set; }

    public decimal ClosingOnHand { get; protected set; }

    public decimal ClosingReserved { get; protected set; }

    public decimal ClosingAvailable { get; protected set; }

    /// <summary>`null` ⇔ <see cref="CostMissing"/>; cấm ghi `0` thay "chưa biết".</summary>
    public decimal? InventoryValueAmount { get; protected set; }

    public string Currency { get; protected set; } = default!;

    public bool CostMissing { get; protected set; }

    public DateTime LastAggregatedAtUtc { get; protected set; }

    /// <summary>Tham chiếu mềm `RepRunLogs.Id` (không FK).</summary>
    public Guid RunId { get; protected set; }

    protected RptInventoryDailySnapshot() { }

    /// <param name="giaTri">`null` ⇒ thiếu giá vốn: cột giá trị để trống và bật <see cref="CostMissing"/>.</param>
    public RptInventoryDailySnapshot(
        Guid id, Guid? tenantId, DateOnly businessDate, TonNgay ton, Money? giaTri, DateTime lucUtc, Guid runId) : base(id)
    {
        ArgumentNullException.ThrowIfNull(ton);

        TenantId = tenantId;
        BusinessDate = businessDate;
        WarehouseId = ton.CuoiNgay.KhoId;
        Sku = ton.CuoiNgay.Sku;
        OpeningQty = ton.OpeningQty;
        ReceiptQty = ton.ReceiptQty;
        SaleQty = ton.SaleQty;
        ReturnQty = ton.ReturnQty;
        AdjustmentDelta = ton.AdjustmentDelta;
        TransferInQty = ton.TransferInQty;
        TransferOutQty = ton.TransferOutQty;
        ClosingOnHand = ton.CuoiNgay.OnHand;
        ClosingReserved = ton.CuoiNgay.Reserved;
        ClosingAvailable = ton.ClosingAvailable;
        InventoryValueAmount = giaTri?.Amount;
        Currency = eCommerce.Kernel.Money.Currency.Vnd.Code;
        CostMissing = giaTri is null;
        LastAggregatedAtUtc = lucUtc;
        RunId = runId;
    }
}
