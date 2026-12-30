using eCommerce.Catalog;
using eCommerce.Reporting;
using eCommerce.Tax.Classifications;
using eCommerce.Tax.RateSchedules;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;

namespace eCommerce.Tax;

/// <inheritdoc cref="IUnclassifiedTaxSkuLookup"/>
/// <remarks>
/// Ở tầng app cùng lý do với <see cref="TaxUnclassifiedSkusWorker"/>: cần cả <c>ProductVariant</c> (Catalog) lẫn <c>Tax</c>. Luật nằm
/// trọn ở <see cref="TaxUnclassifiedSkuCounter"/>; lớp này chỉ nạp dữ liệu của đúng các SKU được hỏi.
/// </remarks>
public class UnclassifiedTaxSkuLookup : IUnclassifiedTaxSkuLookup, ITransientDependency
{
    private readonly IRepository<ProductVariant, Guid> _bienThe;
    private readonly IRepository<TaxClassification, Guid> _phanLoai;
    private readonly IRepository<TaxRateSchedule, Guid> _bieuThue;
    private readonly IAsyncQueryableExecuter _exec;

    public UnclassifiedTaxSkuLookup(
        IRepository<ProductVariant, Guid> bienThe,
        IRepository<TaxClassification, Guid> phanLoai,
        IRepository<TaxRateSchedule, Guid> bieuThue,
        IAsyncQueryableExecuter exec)
    {
        _bienThe = bienThe;
        _phanLoai = phanLoai;
        _bieuThue = bieuThue;
        _exec = exec;
    }

    public async Task<IReadOnlySet<string>> GetUnclassifiedAsync(
        IReadOnlyCollection<string> skus, DateOnly at, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(skus);

        var ma = skus.ToArray();
        if (ma.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("SKU không được trống.", nameof(skus));

        var ket = new HashSet<string>(StringComparer.Ordinal);
        if (ma.Length == 0)
            return ket;

        var bienThe = await _exec.ToListAsync(
            (await _bienThe.GetQueryableAsync()).Where(x => ma.Contains(x.Sku)).Select(x => new { x.Id, x.Sku }), ct);

        // Không có biến thể thì không có đối tượng nào để phân loại.
        ket.UnionWith(ma);
        ket.ExceptWith(bienThe.Select(x => x.Sku));

        var ids = bienThe.Select(x => x.Id).ToList();
        var phanLoai = await _exec.ToListAsync((await _phanLoai.GetQueryableAsync()).Where(x => ids.Contains(x.TargetId)), ct);
        var bieuThue = await _bieuThue.GetListAsync(cancellationToken: ct);

        // `IsActive: true` cho mọi biến thể: báo cáo hỏi về hàng ĐÃ BÁN, kể cả nay đã ngừng bán.
        var chua = TaxUnclassifiedSkuCounter.Dem(
                bienThe.Select(x => new SkuCanDem(x.Id, IsActive: true)),
                phanLoai.Where(x => x.IsUsableAt(at)).ToList(),
                bieuThue.Where(x => x.IsEffectiveAt(at)).ToList(),
                at)
            .SkuChuaPhanLoai.ToHashSet();

        ket.UnionWith(bienThe.Where(x => chua.Contains(x.Id)).Select(x => x.Sku));

        return ket;
    }
}
