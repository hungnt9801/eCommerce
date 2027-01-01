using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Dtos;

namespace eCommerce.Reporting.Inventory;

/// <summary>Kỳ vòng quay được hỏi: loại kỳ cộng một ngày bất kỳ trong kỳ (`REP-003` §5.2).</summary>
public class GetInventoryTurnoverInput
{
    [EnumDataType(typeof(LoaiKyVongQuay))]
    public LoaiKyVongQuay LoaiKy { get; set; } = LoaiKyVongQuay.Thang;

    /// <summary>Một ngày trong kỳ; để trống = kỳ đã kết thúc gần nhất. Ngày tương lai ⇒ `Reports:0002`.</summary>
    public DateOnly? Ngay { get; set; }

    public Guid? WarehouseId { get; set; }

    public string? Sku { get; set; }

    [EnumDataType(typeof(MovementClass))]
    public MovementClass? MovementClass { get; set; }

    /// <summary>`true` ⇒ kỳ còn dòng thiếu giá vốn thì từ chối (`Reports:0018`). Xét cả kỳ, không theo bộ lọc.</summary>
    public bool BatBuocCoGiaVon { get; set; }

    [Range(0, int.MaxValue)]
    public int SkipCount { get; set; }

    [Range(1, 500)]
    public int MaxResultCount { get; set; } = 100;
}

/// <summary>Tồn theo ngày: bắt buộc có <see cref="Sku"/>, hoặc khoảng đúng một ngày.</summary>
public class GetInventoryDailyInput
{
    public DateOnly? TuNgay { get; set; }

    public DateOnly? DenNgay { get; set; }

    public string? Sku { get; set; }

    public Guid? WarehouseId { get; set; }

    [Range(0, int.MaxValue)]
    public int SkipCount { get; set; }

    [Range(1, 500)]
    public int MaxResultCount { get; set; } = 100;
}

/// <summary>Hàng chậm / hàng chết của một kỳ.</summary>
public class GetSlowMovingInput
{
    [EnumDataType(typeof(LoaiKyVongQuay))]
    public LoaiKyVongQuay LoaiKy { get; set; } = LoaiKyVongQuay.Thang;

    public DateOnly? Ngay { get; set; }

    public Guid? WarehouseId { get; set; }

    [Range(0, int.MaxValue)]
    public int SkipCount { get; set; }

    [Range(1, 500)]
    public int MaxResultCount { get; set; } = 100;
}

/// <summary>Xuất tệp một kỳ: cùng bộ lọc với bảng vòng quay, không phân trang.</summary>
public class ExportInventoryTurnoverInput
{
    [EnumDataType(typeof(LoaiKyVongQuay))]
    public LoaiKyVongQuay LoaiKy { get; set; } = LoaiKyVongQuay.Thang;

    /// <summary>Một ngày trong kỳ; để trống = kỳ đã kết thúc gần nhất. Ngày tương lai ⇒ `Reports:0002`.</summary>
    public DateOnly? Ngay { get; set; }

    public Guid? WarehouseId { get; set; }

    public string? Sku { get; set; }

    [EnumDataType(typeof(MovementClass))]
    public MovementClass? MovementClass { get; set; }
}

/// <summary>Tuổi tồn cuối một ngày; không phân trang (`D-762` (1)).</summary>
public class GetInventoryAgingInput
{
    /// <summary>Ngày xem; để trống = hôm qua giờ Việt Nam. Ngày tương lai ⇒ `Reports:0002`.</summary>
    public DateOnly? Ngay { get; set; }

    public Guid? WarehouseId { get; set; }

    public string? Sku { get; set; }
}

/// <summary>Một (kho, SKU) của kỳ. Không có trường giá vốn (`D-575` (2)). Số trống là chưa biết, không phải `0`.</summary>
public class InventoryTurnoverDto
{
    public DateOnly PeriodStart { get; set; }

    public DateOnly PeriodEnd { get; set; }

    public Guid WarehouseId { get; set; }

    public string Sku { get; set; } = default!;

    public decimal OpeningQty { get; set; }

    public decimal ClosingQty { get; set; }

    public decimal AverageQty { get; set; }

    public decimal? TurnoverRatio { get; set; }

    public int? DaysOfInventory { get; set; }

    public MovementClass MovementClass { get; set; }

    /// <summary>Số ngày của kỳ có ảnh tồn; ít hơn số ngày của kỳ ⇒ thiếu dữ liệu (BR-013).</summary>
    public int CoveredDays { get; set; }

    public bool CostMissing { get; set; }

    /// <summary>Số dòng bán trống kho của SKU trong kỳ; lớn hơn `0` ⇒ "chưa biết đơn xuất từ kho nào" (`D-724`).</summary>
    public int FactLinesWithoutWarehouse { get; set; }
}

/// <summary>Cùng hàng cộng số giá vốn; đòi thêm `Reports.GrossMargin`.</summary>
public class InventoryTurnoverCostDto : InventoryTurnoverDto
{
    public decimal? CogsAmount { get; set; }

    public decimal? OpeningValueAmount { get; set; }

    public decimal? ClosingValueAmount { get; set; }

    /// <summary>Giá trị tồn cuối ngày <c>PeriodEnd</c>; cùng số với <see cref="ClosingValueAmount"/> (`REP-003` §5.2).</summary>
    public decimal? InventoryValueAmount { get; set; }

    public string Currency { get; set; } = default!;
}

/// <summary>Một (kho, SKU) cuối một ngày, chỉ số lượng.</summary>
public class InventoryDailySnapshotDto
{
    public DateOnly BusinessDate { get; set; }

    public Guid WarehouseId { get; set; }

    public string Sku { get; set; } = default!;

    public decimal OpeningQty { get; set; }

    public decimal ReceiptQty { get; set; }

    public decimal SaleQty { get; set; }

    public decimal ReturnQty { get; set; }

    public decimal AdjustmentDelta { get; set; }

    public decimal TransferInQty { get; set; }

    public decimal TransferOutQty { get; set; }

    public decimal ClosingOnHand { get; set; }

    public decimal ClosingReserved { get; set; }

    public decimal ClosingAvailable { get; set; }

    public DateTime LastAggregatedAtUtc { get; set; }
}

/// <summary>Trang báo cáo tồn kho cùng trạng thái của phạm vi đọc. Các cờ chỉ đổi nhãn, không đổi số.</summary>
public abstract class InventoryReportPageDto<T> : PagedResultDto<T>
{
    /// <summary>Ngày đầu phạm vi đọc.</summary>
    public DateOnly TuNgay { get; set; }

    public DateOnly DenNgay { get; set; }

    /// <summary>Kỳ chưa kết thúc ⇒ danh sách rỗng, có số từ ngày <c>DenNgay + 1</c> (`D-723` (4)).</summary>
    public bool PeriodNotEnded { get; set; }

    /// <summary>Trạng thái lượt tổng hợp gần nhất của phép chiếu đang đọc; trống = chưa chạy lần nào.</summary>
    public RepRunStatus? LatestRunStatus { get; set; }

    /// <summary>Phạm vi có ngày thuộc kỳ đã chốt mà ô doanh thu chưa có cột phí (`D-571`).</summary>
    public bool ReadModelBeforeGrossMargin { get; set; }

    /// <summary>Phạm vi có ngày ở kỳ mở mà ô doanh thu chưa có cột phí ⇒ cần tổng hợp lại.</summary>
    public bool FeesNotAggregated { get; set; }

    /// <summary>Phạm vi có ngày thuộc kỳ đã chốt trước khi có báo cáo này (`D-572` (2)).</summary>
    public bool ReadModelBeforeChannelReport { get; set; }

    /// <summary>Phạm vi có ngày còn dòng lệch mở (`D-575` (4)).</summary>
    public bool HasOpenMismatch { get; set; }
}

public class InventoryTurnoverPageDto : InventoryReportPageDto<InventoryTurnoverDto>
{
}

public class InventoryTurnoverCostPageDto : InventoryReportPageDto<InventoryTurnoverCostDto>
{
}

public class InventoryDailySnapshotPageDto : InventoryReportPageDto<InventoryDailySnapshotDto>
{
}

public abstract class SlowMovingPageDto<T> : InventoryReportPageDto<T>
{
    /// <summary>Số SKU `Unclassified` còn tồn trong kỳ; không được giấu (`D-576` (4)).</summary>
    public int UnclassifiedSkuCount { get; set; }
}

public class SlowMovingStockPageDto : SlowMovingPageDto<InventoryTurnoverDto>
{
}

/// <summary>Cùng tập dòng cộng số giá vốn; đòi thêm `Reports.GrossMargin` (`D-757` (2)).</summary>
public class SlowMovingStockCostPageDto : SlowMovingPageDto<InventoryTurnoverCostDto>
{
}

/// <summary>Sáu nhóm tuổi cộng theo bộ lọc, chỉ số lượng. Sáu nhóm cộng lại bằng <see cref="ClosingOnHand"/>.</summary>
public class InventoryAgingTotalDto
{
    public decimal ClosingOnHand { get; set; }

    public decimal Age0To30Qty { get; set; }

    public decimal Age31To60Qty { get; set; }

    public decimal Age61To90Qty { get; set; }

    public decimal Age91To180Qty { get; set; }

    public decimal AgeOver180Qty { get; set; }

    /// <summary>Phần tồn không tìm thấy lần nhập tương ứng từ ngày <see cref="InventoryAgingDto.TuNgay"/>.</summary>
    public decimal UnknownAgeQty { get; set; }
}

/// <summary>Tuổi tồn của ngày <see cref="DenNgay"/> (`D-762` (2)). Các cờ chỉ đổi nhãn, không đổi số.</summary>
public class InventoryAgingDto
{
    /// <summary>
    /// Ngày đầu của chuỗi ngày liền nhau có ảnh tồn, tính trên cả tenant; bằng <see cref="DenNgay"/> khi ngày xem chưa có ảnh.
    /// </summary>
    public DateOnly TuNgay { get; set; }

    /// <summary>Ngày xem.</summary>
    public DateOnly DenNgay { get; set; }

    /// <summary>Ngày xem là hôm nay, chưa kết thúc ⇒ <see cref="Total"/> trống.</summary>
    public bool PeriodNotEnded { get; set; }

    /// <summary>Trạng thái lượt tổng hợp tồn theo ngày gần nhất; trống = chưa chạy lần nào.</summary>
    public RepRunStatus? LatestRunStatus { get; set; }

    /// <summary>Ngày xem thuộc kỳ đã chốt trước khi có báo cáo này.</summary>
    public bool ReadModelBeforeChannelReport { get; set; }

    /// <summary>Còn dòng lệch mở của tồn theo ngày trong khoảng đã đọc.</summary>
    public bool HasOpenMismatch { get; set; }

    /// <summary>Trống là không có số (chưa có ảnh, hoặc bộ lọc không khớp dòng nào), không phải `0`.</summary>
    public InventoryAgingTotalDto? Total { get; set; }
}

/// <summary>Một kho cho ô lọc và cột kho của màn tồn kho (`D-767` (2)). Không có địa chỉ, không có trạng thái.</summary>
public class InventoryReportWarehouseDto
{
    public Guid Id { get; set; }

    public string Code { get; set; } = default!;

    public string Name { get; set; } = default!;
}
