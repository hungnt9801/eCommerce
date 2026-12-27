using System.ComponentModel.DataAnnotations;

namespace eCommerce.Reporting;

/// <summary>Đầu vào báo cáo doanh thu.</summary>
public class DoanhThuInput
{
    /// <summary>Ngày bắt đầu (bao gồm). `null` = theo mốc đã tổng hợp / mặc định 30 ngày.</summary>
    public DateOnly? TuNgay { get; set; }

    /// <summary>Ngày kết thúc (bao gồm). `null` = hôm nay.</summary>
    public DateOnly? DenNgay { get; set; }

    /// <summary>Chỉ lấy MỘT nguồn; `null` = cả hai (bán lẻ + đơn hàng).</summary>
    public NguonBaoCao? Nguon { get; set; }

    /// <summary>Gom theo **tháng** thay vì theo ngày (biểu đồ 12 tháng).</summary>
    public bool TheoThang { get; set; }
}

/// <summary>Một điểm trên biểu đồ doanh thu (một ngày hoặc một tháng).</summary>
public class DiemDoanhThuDto
{
    /// <summary>Nhãn hiển thị (`2026-11-04` hoặc `2026-11`).</summary>
    public string Nhan { get; set; } = default!;

    public DateOnly TuNgay { get; set; }

    public DateOnly DenNgay { get; set; }

    public decimal DoanhThuBanLe { get; set; }

    public decimal DoanhThuDonHang { get; set; }

    public decimal TongDoanhThu { get; set; }

    public decimal TienVat { get; set; }

    public int SoChungTu { get; set; }
}

/// <summary>
/// Kết quả báo cáo doanh thu — **đọc từ bảng tổng hợp** (`RptAggDailySales`), không đọc chứng từ sống.
/// 📌 `DinhNghiaTien` là **hợp đồng hiển thị**: UI in nguyên câu này để người dùng biết con số nghĩa là gì.
/// </summary>
public class BaoCaoDoanhThuDto
{
    public DateOnly TuNgay { get; set; }

    public DateOnly DenNgay { get; set; }

    public decimal TongDoanhThu { get; set; }

    public decimal DoanhThuBanLe { get; set; }

    public decimal DoanhThuDonHang { get; set; }

    public decimal TongTienVat { get; set; }

    public int TongSoChungTu { get; set; }

    /// <summary>`false` ⇒ khoảng này **chưa** có lượt tổng hợp nào (báo cáo rỗng, KHÔNG phải "0 đồng").</summary>
    public bool DaTongHop { get; set; }

    /// <summary>Ngày lớn nhất đã tổng hợp (từ mốc) — để người dùng biết số liệu mới tới đâu.</summary>
    public DateOnly? NgayTongHopMoiNhat { get; set; }

    /// <summary>
    /// Lúc (UTC) lượt tổng hợp thành công gần nhất tính tới hôm nay, lấy nguồn **chậm** hơn trong hai nguồn doanh thu;
    /// `null` = còn nguồn chưa có lượt nào. Gọi tổng hợp lại ngày cũ không đổi giá trị này (`D-686`).
    /// </summary>
    public DateTime? AsOfUtc { get; set; }

    /// <summary>`true` ⇒ số liệu cũ quá ngưỡng `Reporting.StaleSeconds`. Server tính; `null` cùng lúc với <see cref="AsOfUtc"/>.</summary>
    public bool? IsStale { get; set; }

    /// <summary>Câu giải thích công thức tiền (in thẳng lên UI, không viết lại ở FE).</summary>
    public string DinhNghiaTien { get; set; } = default!;

    public List<DiemDoanhThuDto> Diem { get; set; } = new();
}

/// <summary>Đầu vào tổng quan đơn hàng.</summary>
public class TongQuanDonInput
{
    public DateOnly? TuNgay { get; set; }

    public DateOnly? DenNgay { get; set; }
}

/// <summary>Một nhóm trạng thái của đơn.</summary>
public class NhomTrangThaiDonDto
{
    /// <summary>Mã trạng thái trục thực hiện (`Pending`, `Delivered`, `Packed`…) — **số** được gửi về dạng chuỗi để UI tra nhãn.</summary>
    public string TrangThai { get; set; } = default!;

    public int SoDon { get; set; }

    public decimal GiaTriDon { get; set; }
}

/// <summary>
/// Tổng quan **đơn hàng** trong kỳ — đọc **trực tiếp** `OrdOrders` (không qua bảng tổng hợp) vì cần **cả**
/// đơn đã huỷ: bảng sự kiện doanh thu **cố ý** loại đơn huỷ (chúng không phải doanh thu), nên đếm đơn huỷ
/// từ đó sẽ luôn ra `0` — sai mà không có lỗi nào.
/// </summary>
public class TongQuanDonHangDto
{
    public DateOnly TuNgay { get; set; }

    public DateOnly DenNgay { get; set; }

    public int TongDon { get; set; }

    public int SoDonHuy { get; set; }

    /// <summary>Σ `Subtotal − DiscountTotal` của đơn **không huỷ** (cùng định nghĩa tiền với báo cáo doanh thu).</summary>
    public decimal GiaTriDon { get; set; }

    public List<NhomTrangThaiDonDto> TheoTrangThai { get; set; } = new();
}

/// <summary>Đầu vào tổng quan tồn kho.</summary>
public class TongQuanTonKhoInput
{
    /// <summary>Ngày chụp; `null` = ảnh **mới nhất** có trong read-model.</summary>
    public DateOnly? Ngay { get; set; }
}

/// <summary>Một dòng tồn kho theo kho.</summary>
public class DongTonKhoDto
{
    public Guid WarehouseId { get; set; }

    public string? Kho { get; set; }

    public int SoSku { get; set; }

    public decimal OnHand { get; set; }

    public decimal KhaDung { get; set; }

    public decimal TamGiu { get; set; }
}

/// <summary>Mặt hàng sắp hết (khả dụng ≤ ngưỡng).</summary>
public class MatHangSapHetDto
{
    public Guid WarehouseId { get; set; }

    public string? Kho { get; set; }

    public string Sku { get; set; } = default!;

    public decimal OnHand { get; set; }

    public decimal KhaDung { get; set; }
}

/// <summary>
/// Tổng quan **tồn kho** từ ảnh chụp mới nhất.
/// 🚨 `DaCoDuLieu = false` ⇒ **chưa chụp lần nào**; UI phải hiện *"chưa có dữ liệu"*, **không** hiện `0`.
/// </summary>
public class TongQuanTonKhoDto
{
    public DateOnly? NgayChup { get; set; }

    public bool DaCoDuLieu { get; set; }

    public int SoKho { get; set; }

    public int SoSku { get; set; }

    public decimal TongOnHand { get; set; }

    public decimal TongKhaDung { get; set; }

    public decimal TongTamGiu { get; set; }

    public List<DongTonKhoDto> TheoKho { get; set; } = new();

    public List<MatHangSapHetDto> SapHet { get; set; } = new();
}

/// <summary>
/// **4 KPI của Dashboard** (`07 §WP-08`). 📌 Mọi con số đọc từ read-model; `NgayTongHopMoiNhat` cho người
/// dùng biết *"số liệu mới tới ngày nào"* thay vì đoán.
/// </summary>
public class TongQuanDashboardDto
{
    public DateOnly Ngay { get; set; }

    public decimal DoanhThuHomNay { get; set; }

    public decimal DoanhThuBanLeHomNay { get; set; }

    public decimal DoanhThuDonHangHomNay { get; set; }

    public int SoHoaDonBanLeHomNay { get; set; }

    public int SoDonHangHomNay { get; set; }

    /// <summary>Σ khả dụng của ảnh tồn kho mới nhất (0 khi chưa có ảnh — kèm `NgayTonKhoMoiNhat = null`).</summary>
    public decimal TongKhaDung { get; set; }

    public int SoSkuSapHet { get; set; }

    public DateOnly? NgayTonKhoMoiNhat { get; set; }

    public DateOnly? NgayTongHopMoiNhat { get; set; }

    public string DinhNghiaTien { get; set; } = default!;
}

/// <summary>Đầu vào lượt tổng hợp (job định kỳ hoặc backfill theo khoảng).</summary>
public class ChayTongHopInput
{
    /// <summary>
    /// Để trống cả `TuNgay` lẫn `DenNgay` = lượt tự động (job định kỳ). Chỉ có `DenNgay` = chạy từ `mốc + 1`, không bảo đảm đẩy mốc.
    /// </summary>
    public DateOnly? TuNgay { get; set; }

    /// <summary>`null` = hôm nay.</summary>
    public DateOnly? DenNgay { get; set; }

    /// <summary>Chụp ảnh tồn kho ở lượt này (mặc định `true`).</summary>
    public bool GhiAnhTonKho { get; set; } = true;
}

/// <summary>Kết quả một lượt tổng hợp — **số đo được**, không phải lời khẳng định "đã chạy".</summary>
public class KetQuaTongHopDto
{
    public DateOnly TuNgay { get; set; }

    public DateOnly DenNgay { get; set; }

    public int SoNgay { get; set; }

    /// <summary>`true` ⇒ không có việc (mốc đã ở cuối khoảng) — **không** phải lỗi.</summary>
    public bool Rong { get; set; }

    public int SoDongSuKien { get; set; }

    public int SoDongTongHop { get; set; }

    public int SoAnhTonKho { get; set; }

    public DateOnly? MocBanLe { get; set; }

    public DateOnly? MocDonHang { get; set; }

    public DateOnly? MocTonKho { get; set; }
}

/// <summary>Đầu vào báo cáo lãi gộp. Luật khoảng ngày như <see cref="DoanhThuInput"/>.</summary>
public class GrossMarginInput
{
    public DateOnly? TuNgay { get; set; }

    public DateOnly? DenNgay { get; set; }

    public NguonBaoCao? Nguon { get; set; }

    public bool TheoThang { get; set; }

    /// <summary>Lọc bảng hàng theo một SKU; lãi gộp sau phí khi đó luôn trống. Tổng kỳ và điểm vẫn của mọi SKU.</summary>
    public string? Sku { get; set; }

    /// <summary>`true` ⇒ còn dòng thiếu giá vốn thì từ chối (`Reports:0018`) thay vì trả số trống (`D-689`). Xét cả phạm vi, không riêng SKU đang lọc.</summary>
    public bool BatBuocCoGiaVon { get; set; }

    [Range(0, int.MaxValue)]
    public int SkipCount { get; set; }

    [Range(1, 500)]
    public int MaxResultCount { get; set; } = 100;
}

/// <summary>Số liệu lãi gộp của một phạm vi (cả kỳ hoặc một điểm). Số trống nghĩa là chưa biết, không phải `0`.</summary>
public class GrossMarginTotalsDto
{
    /// <summary>Doanh thu chưa VAT, đã trừ chiết khấu chứng từ.</summary>
    public decimal RevenueNet { get; set; }

    public decimal DocumentDiscountTotal { get; set; }

    public decimal? CostAmount { get; set; }

    public decimal? ChannelFeeAmount { get; set; }

    public decimal? ShippingFeeActualAmount { get; set; }

    /// <summary>Số đơn chưa có số phí ship; chỉ để cảnh báo (`D-692`).</summary>
    public int? ShippingFeeMissingCount { get; set; }

    /// <summary>Số đơn sàn chưa có số phí sàn; chỉ để cảnh báo (`D-692`).</summary>
    public int? ChannelFeeMissingCount { get; set; }

    /// <summary>Số chứng từ đơn hàng trong phạm vi, làm mẫu số của hai số đếm thiếu phí.</summary>
    public int OrderDocumentCount { get; set; }

    /// <summary>Lãi gộp sau phí sàn và phí ship.</summary>
    public decimal? GrossProfitAmount { get; set; }

    /// <summary>Tỷ số `GrossProfitAmount / RevenueNet` (chưa nhân 100).</summary>
    public decimal? GrossMarginPercent { get; set; }

    public bool CostMissing { get; set; }

    public bool SettlementPending { get; set; }

    /// <summary>Có ô chưa tổng hợp phí ở ngày chưa chốt: cần tổng hợp lại.</summary>
    public bool FeesNotAggregated { get; set; }

    /// <summary>Có ô chưa tổng hợp phí thuộc kỳ đã chốt: kỳ đó không có số lãi gộp.</summary>
    public bool ReadModelBeforeGrossMargin { get; set; }

    public bool OrderLevelFeesNotAllocated { get; set; }
}

public class GrossMarginPointDto : GrossMarginTotalsDto
{
    public string Nhan { get; set; } = default!;

    public DateOnly TuNgay { get; set; }

    public DateOnly DenNgay { get; set; }
}

/// <summary>Một hàng SKU. `LineGrossMarginAmount` là lãi gộp dòng: trước chiết khấu chứng từ, phí sàn, phí ship.</summary>
public class GrossMarginSkuDto
{
    public string Sku { get; set; } = default!;

    public decimal Quantity { get; set; }

    public decimal LineAmountTotal { get; set; }

    public decimal? CostAmount { get; set; }

    public bool CostMissing { get; set; }

    public decimal? LineGrossMarginAmount { get; set; }

    /// <summary>Luôn trống ở hàng SKU: phí cấp đơn không chia về SKU (`D-570`).</summary>
    public decimal? GrossProfitAmount { get; set; }

    public bool OrderLevelFeesNotAllocated { get; set; }
}

/// <summary>Cầu nối cộng được từ lãi gộp dòng của mọi SKU xuống lãi gộp kỳ.</summary>
public class GrossMarginBridgeDto
{
    public decimal TongLineGrossMarginAmount { get; set; }

    public decimal DocumentDiscountTotal { get; set; }

    public decimal ChannelFeeAmount { get; set; }

    public decimal ShippingFeeActualAmount { get; set; }

    public decimal GrossProfitAmount { get; set; }
}

public class GrossMarginReportDto : GrossMarginTotalsDto
{
    public DateOnly TuNgay { get; set; }

    public DateOnly DenNgay { get; set; }

    /// <summary>`false` ⇒ phạm vi không có ô nào, gồm cả khoảng đã chạy tổng hợp mà không có chứng từ.</summary>
    public bool DaTongHop { get; set; }

    public List<GrossMarginPointDto> Diem { get; set; } = new();

    /// <summary>Một trang hàng SKU, `LineAmountTotal` giảm dần rồi `Sku`.</summary>
    public List<GrossMarginSkuDto> HangSku { get; set; } = new();

    /// <summary>Tổng số SKU khớp bộ lọc, không theo trang.</summary>
    public int TongSoSku { get; set; }

    public GrossMarginBridgeDto? CauNoi { get; set; }
}

/// <summary>Đầu vào số đếm chất lượng dữ liệu. Luật khoảng ngày như <see cref="DoanhThuInput"/>.</summary>
public class DataQualityInput
{
    public DateOnly? TuNgay { get; set; }

    public DateOnly? DenNgay { get; set; }
}

/// <summary>Chỉ số đếm. Không thêm trường giá vốn hay lãi gộp vào đây: người chỉ có quyền xem báo cáo đọc được DTO này.</summary>
public class DataQualityReportDto
{
    /// <summary>Số dòng bán hàng chưa có giá vốn.</summary>
    public int CostMissingCount { get; set; }

    /// <summary>Số dòng đơn hàng không có thuế suất chụp lại.</summary>
    public int TaxSnapshotMissingCount { get; set; }

    /// <summary>Số đơn mang phí sàn dự kiến, chưa settlement.</summary>
    public int SettlementPendingCount { get; set; }

    public int ShippingFeeMissingCount { get; set; }

    public int ChannelFeeMissingCount { get; set; }
}
