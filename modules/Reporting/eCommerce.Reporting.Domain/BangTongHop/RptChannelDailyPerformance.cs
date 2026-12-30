using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace eCommerce.Reporting;

/// <summary>
/// **HIỆU SUẤT KÊNH** theo (ngày, kênh, shop) — `rep-003` §5.2. Nhóm tiền và nhóm đếm theo hai mốc khác nhau (`D-573`).
/// </summary>
public class RptChannelDailyPerformance : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public DateOnly BusinessDate { get; protected set; }

    public string ChannelCode { get; protected set; } = default!;

    /// <summary>`null` = đơn không gắn shop của đúng kênh (`D-180`).</summary>
    public Guid? ChannelShopId { get; protected set; }

    public int GrossOrders { get; protected set; }

    public int CancelledOrders { get; protected set; }

    public int ReturnedOrders { get; protected set; }

    public decimal UnitsSold { get; protected set; }

    public int RevenueOrderCount { get; protected set; }

    public decimal GrossRevenueAmount { get; protected set; }

    public decimal DiscountAmount { get; protected set; }

    public decimal TaxAmount { get; protected set; }

    public decimal ShippingCollectedAmount { get; protected set; }

    public decimal? ChannelFeeEstimatedAmount { get; protected set; }

    public decimal? ChannelFeeActualAmount { get; protected set; }

    public decimal NetRevenueAmount { get; protected set; }

    public decimal RefundAmount { get; protected set; }

    /// <summary>`null` khi <see cref="RevenueOrderCount"/> = 0.</summary>
    public decimal? AovAmount { get; protected set; }

    /// <summary>Hai cột lãi gộp cùng `null` ⇔ <see cref="CostMissing"/> (`D-181`).</summary>
    public decimal? GrossMargin1Amount { get; protected set; }

    public decimal? GrossMargin2Amount { get; protected set; }

    public int ShippingFeeMissingCount { get; protected set; }

    public int ChannelFeeMissingCount { get; protected set; }

    public bool CostMissing { get; protected set; }

    /// <summary>`false` ⇒ <see cref="ChannelFeeActualAmount"/> mới được có số (`D-179`).</summary>
    public bool SettlementPending { get; protected set; }

    public bool CodUnreconciled { get; protected set; }

    public int UnclassifiedTaxSkuCount { get; protected set; }

    public string Currency { get; protected set; } = default!;

    /// <summary>Tham chiếu mềm `RepRunLogs.Id` (không FK).</summary>
    public Guid RunId { get; protected set; }

    public DateTime LastAggregatedAtUtc { get; protected set; }

    protected RptChannelDailyPerformance() { }

    /// <summary>Phí sàn thực tế để trống: chưa có nguồn đối soát sàn.</summary>
    public RptChannelDailyPerformance(
        Guid id, Guid? tenantId, DateOnly businessDate, SoOKenh so, DateTime lucUtc, Guid runId) : base(id)
    {
        ArgumentNullException.ThrowIfNull(so);

        TenantId = tenantId;
        BusinessDate = businessDate;
        ChannelCode = so.ChannelCode;
        ChannelShopId = so.ChannelShopId;
        GrossOrders = so.GrossOrders;
        CancelledOrders = so.CancelledOrders;
        ReturnedOrders = so.ReturnedOrders;
        UnitsSold = so.UnitsSold;
        RevenueOrderCount = so.RevenueOrderCount;
        GrossRevenueAmount = so.GrossRevenueAmount;
        DiscountAmount = so.DiscountAmount;
        TaxAmount = so.TaxAmount;
        ShippingCollectedAmount = so.ShippingCollectedAmount;
        ChannelFeeEstimatedAmount = so.ChannelFeeEstimatedAmount;
        NetRevenueAmount = so.NetRevenueAmount;
        RefundAmount = so.RefundAmount;
        AovAmount = so.AovAmount;
        GrossMargin1Amount = so.GrossMargin1Amount;
        GrossMargin2Amount = so.GrossMargin2Amount;
        ShippingFeeMissingCount = so.ShippingFeeMissingCount;
        ChannelFeeMissingCount = so.ChannelFeeMissingCount;
        CostMissing = so.CostMissing;
        SettlementPending = so.SettlementPending;
        CodUnreconciled = so.CodUnreconciled;
        UnclassifiedTaxSkuCount = so.UnclassifiedTaxSkuCount;
        Currency = eCommerce.Kernel.Money.Currency.Vnd.Code;
        LastAggregatedAtUtc = lucUtc;
        RunId = runId;
    }
}
