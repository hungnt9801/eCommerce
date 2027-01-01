using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Dtos;

namespace eCommerce.Reporting.Channels;

/// <summary>Bộ lọc chung của hiệu suất kênh. Trống cả hai ngày = 30 ngày tới hôm nay.</summary>
public class GetChannelPerformanceInput
{
    public DateOnly? TuNgay { get; set; }

    public DateOnly? DenNgay { get; set; }

    public string? ChannelCode { get; set; }

    public Guid? ChannelShopId { get; set; }

    /// <summary>Chỉ bảng theo ngày dùng phân trang.</summary>
    [Range(0, int.MaxValue)]
    public int SkipCount { get; set; }

    [Range(1, 500)]
    public int MaxResultCount { get; set; } = 100;
}

/// <summary>Xuất tệp: cùng bộ lọc với bảng theo ngày, không phân trang. Trống cả hai ngày = 30 ngày tới hôm nay.</summary>
public class ExportChannelPerformanceInput
{
    public DateOnly? TuNgay { get; set; }

    public DateOnly? DenNgay { get; set; }

    public string? ChannelCode { get; set; }

    public Guid? ChannelShopId { get; set; }
}

public class GetChannelTrendInput : GetChannelPerformanceInput
{
    [EnumDataType(typeof(DonViXuHuong))]
    public DonViXuHuong DonVi { get; set; } = DonViXuHuong.Ngay;
}

/// <summary>Một ô (ngày, kênh, shop). Không có lãi gộp (`D-575` (2)). Số trống là chưa biết, không phải `0`.</summary>
public class ChannelPerformanceDto
{
    public DateOnly BusinessDate { get; set; }

    public string ChannelCode { get; set; } = default!;

    public Guid? ChannelShopId { get; set; }

    /// <summary>Trống khi đơn không gắn shop, hoặc shop đã xoá.</summary>
    public string? ChannelShopName { get; set; }

    public int GrossOrders { get; set; }

    public int CancelledOrders { get; set; }

    public int ReturnedOrders { get; set; }

    public decimal UnitsSold { get; set; }

    public int RevenueOrderCount { get; set; }

    public decimal GrossRevenueAmount { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal ShippingCollectedAmount { get; set; }

    public decimal? ChannelFeeEstimatedAmount { get; set; }

    public decimal? ChannelFeeActualAmount { get; set; }

    public decimal NetRevenueAmount { get; set; }

    /// <summary>Tiền đã hoàn trong ngày; chưa trừ vào doanh thu ròng và lãi gộp (`D-731`).</summary>
    public decimal RefundAmount { get; set; }

    public decimal? AovAmount { get; set; }

    public int ShippingFeeMissingCount { get; set; }

    public int ChannelFeeMissingCount { get; set; }

    public bool CostMissing { get; set; }

    public bool SettlementPending { get; set; }

    public bool CodUnreconciled { get; set; }

    public int UnclassifiedTaxSkuCount { get; set; }

    public string Currency { get; set; } = default!;
}

/// <summary>Cùng hàng cộng lãi gộp; đòi thêm `Reports.GrossMargin`.</summary>
public class ChannelPerformanceMarginDto : ChannelPerformanceDto
{
    public decimal? GrossMargin1Amount { get; set; }

    public decimal? GrossMargin2Amount { get; set; }
}

/// <summary>Số gộp từ nhiều ô. Phí sàn là Σ số đã biết.</summary>
public class ChannelTotalDto
{
    /// <summary>Trống = gộp mọi kênh trong bộ lọc.</summary>
    public string? ChannelCode { get; set; }

    public int GrossOrders { get; set; }

    public int CancelledOrders { get; set; }

    public int ReturnedOrders { get; set; }

    public decimal UnitsSold { get; set; }

    public int RevenueOrderCount { get; set; }

    public decimal GrossRevenueAmount { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal ShippingCollectedAmount { get; set; }

    public decimal? ChannelFeeEstimatedAmount { get; set; }

    public decimal? ChannelFeeActualAmount { get; set; }

    public decimal NetRevenueAmount { get; set; }

    public decimal RefundAmount { get; set; }

    public decimal? AovAmount { get; set; }

    public int ShippingFeeMissingCount { get; set; }

    public int ChannelFeeMissingCount { get; set; }

    public bool CostMissing { get; set; }

    public int CostMissingCellCount { get; set; }

    public bool SettlementPending { get; set; }

    public bool CodUnreconciled { get; set; }

    /// <summary>Có ô còn SKU chưa phân loại thuế. Không cộng số SKU: cùng SKU nằm ở nhiều ô.</summary>
    public bool HasUnclassifiedTaxSku { get; set; }

    public string Currency { get; set; } = default!;
}

/// <summary>Trống khi phạm vi có ô thiếu giá vốn.</summary>
public class ChannelMarginTotalDto : ChannelTotalDto
{
    public decimal? GrossMargin1Amount { get; set; }

    public decimal? GrossMargin2Amount { get; set; }
}

public class ChannelTrendPointDto : ChannelTotalDto
{
    public DateOnly TuNgay { get; set; }

    public DateOnly DenNgay { get; set; }
}

public class ChannelTrendMarginPointDto : ChannelTrendPointDto
{
    public decimal? GrossMargin1Amount { get; set; }

    public decimal? GrossMargin2Amount { get; set; }
}

/// <summary>Trạng thái của phạm vi đọc. Các cờ chỉ đổi nhãn, không đổi số.</summary>
public abstract class ChannelReportDto
{
    public DateOnly TuNgay { get; set; }

    public DateOnly DenNgay { get; set; }

    /// <summary>Lượt tổng hợp gần nhất; trống = chưa chạy lần nào.</summary>
    public RepRunStatus? LatestRunStatus { get; set; }

    /// <summary>Độ mới của số kênh; trống = làn chưa thành công lần nào.</summary>
    public DateTime? LastSuccessAtUtc { get; set; }

    /// <summary>`false` ⇒ số cập nhật theo đêm (T+1).</summary>
    public bool IsIntraday { get; set; }

    public bool ReadModelBeforeGrossMargin { get; set; }

    public bool FeesNotAggregated { get; set; }

    public bool ReadModelBeforeChannelReport { get; set; }

    public bool HasOpenMismatch { get; set; }
}

public abstract class ChannelDailyPageDto<T> : ChannelReportDto, IPagedResult<T>
{
    public long TotalCount { get; set; }

    public IReadOnlyList<T> Items { get; set; } = [];
}

public class ChannelPerformancePageDto : ChannelDailyPageDto<ChannelPerformanceDto>
{
}

public class ChannelPerformanceMarginPageDto : ChannelDailyPageDto<ChannelPerformanceMarginDto>
{
}

public abstract class ChannelSummaryDto<T> : ChannelReportDto
    where T : ChannelTotalDto
{
    /// <summary>Trống khi phạm vi không có ô nào.</summary>
    public T? Total { get; set; }

    public IReadOnlyList<T> Channels { get; set; } = [];
}

public class ChannelPerformanceSummaryDto : ChannelSummaryDto<ChannelTotalDto>
{
}

public class ChannelPerformanceSummaryMarginDto : ChannelSummaryDto<ChannelMarginTotalDto>
{
}
