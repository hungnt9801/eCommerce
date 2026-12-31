namespace eCommerce.Reporting;

/// <summary>
/// **CỔNG CHÈN LÔ VÒNG QUAY** (`REP-003-arch` §5.3, lát 8), hợp đồng nội bộ `Reporting`: một ô ngày cuối kỳ ghi tới ba kỳ
/// trong một UoW. Cùng điều kiện với <see cref="ICongGhiAnhTon"/>: không phát sự kiện entity và audit của ABP.
/// </summary>
public interface ICongGhiVongQuay
{
    /// <summary>Chèn <paramref name="dong"/> trên kết nối và giao dịch của UoW đang mở.</summary>
    /// <exception cref="InvalidOperationException">
    /// Không có giao dịch, có dòng khác tenant hiện tại, hoặc số dòng DB báo đã chèn khác số dòng đưa vào.
    /// </exception>
    Task ChenAsync(IReadOnlyList<RptInventoryTurnover> dong, CancellationToken ct = default);
}
