namespace eCommerce.Reporting;

/// <summary>
/// `REP-003-arch` §6.3 (R2) — cổng thuế do Reporting khai, tầng app cài vì module <c>Tax</c> chưa có dự án Contracts.
/// </summary>
public interface IUnclassifiedTaxSkuLookup
{
    /// <summary>
    /// Trong các SKU đưa vào, SKU nào chưa phân loại thuế tại ngày <paramref name="at"/>. Cùng luật <c>TaxRateResolver</c> với
    /// <c>TaxUnclassifiedSkuCounter</c>. SKU không có biến thể trong danh mục ⇒ chưa phân loại. So SKU phân biệt hoa thường.
    /// <paramref name="skus"/> <c>null</c> hoặc chứa mã trống ⇒ NÉM <see cref="ArgumentException"/>; rỗng ⇒ rỗng, không truy vấn.
    /// </summary>
    Task<IReadOnlySet<string>> GetUnclassifiedAsync(IReadOnlyCollection<string> skus, DateOnly at, CancellationToken ct = default);
}
