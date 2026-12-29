using eCommerce.Kernel.Money;

namespace eCommerce.Reporting;

/// <summary>**GIÁ TRỊ TỒN CUỐI NGÀY** (`rep-003` §5.2). Bộ ghi và bộ đối chiếu dùng chung đúng hàm này (`D-728`).</summary>
public static class GiaTriTon
{
    /// <summary>
    /// Đơn giá vốn đã duyệt × tồn cuối, làm tròn một lần. Không có giá hoặc giá khác VND ⇒ `null`, không phải `0`;
    /// giá vốn `0` là giá hợp lệ.
    /// </summary>
    public static Money? Tinh(decimal closingOnHand, decimal? donGiaVon, string? loaiTien, IRoundingPolicy lamTron)
        => donGiaVon is { } gia && string.Equals(loaiTien, Currency.Vnd.Code, StringComparison.OrdinalIgnoreCase)
            ? TinhLaiGop.GiaVonDong(closingOnHand, gia, lamTron)
            : null;
}
