using eCommerce.Pricing;
using eCommerce.Pricing.Dtos;

namespace eCommerce.Reporting;

/// <summary>
/// **GIÁ VỐN CHO CẢ KHOẢNG** (`REP-003-arch` §5.6), sống trong một lượt đối chiếu: SKU gặp lần đầu được tra cho mọi ngày còn
/// lại của khoảng, nên mỗi SKU chỉ đọc từ DB một lần.
/// </summary>
internal sealed class GiaVonTheoKhoang(ICostPriceLookup tra)
{
    private const int SoSkuMoiLo = 2000;

    private readonly Dictionary<string, (DateOnly Tu, (decimal? Gia, string? LoaiTien)[] Ngay)> _da = new(StringComparer.Ordinal);

    public async Task NapAsync(IEnumerable<string> cacSku, DateOnly tu, DateOnly den)
    {
        var moi = cacSku.Where(x => !_da.ContainsKey(x)).Distinct(StringComparer.Ordinal).ToList();
        var soNgay = den.DayNumber - tu.DayNumber + 1;

        foreach (var lo in moi.Chunk(SoSkuMoiLo))
        {
            var hoi = lo
                .SelectMany(sku => Enumerable.Range(0, soNgay).Select(i => new CostLookupItemDto { Sku = sku, At = tu.AddDays(i) }))
                .ToList();

            var traVe = await tra.GetApprovedCostManyAsync(new GetApprovedCostManyInput { Items = hoi });

            // Lệch thứ tự hoặc thiếu dòng là SKU này nhận giá vốn của SKU khác.
            if (traVe.Count != hoi.Count || !traVe.Zip(hoi).All(x => x.First.Sku == x.Second.Sku && x.First.At == x.Second.At))
            {
                throw new InvalidOperationException(
                    $"`ICostPriceLookup` trả {traVe.Count} kết quả không khớp thứ tự {hoi.Count} mục đã hỏi.");
            }

            for (var s = 0; s < lo.Length; s++)
            {
                _da[lo[s]] = (tu, traVe.Skip(s * soNgay).Take(soNgay).Select(x => (x.AmountValue, x.CurrencyCode)).ToArray());
            }
        }
    }

    /// <summary>Chỉ hỏi SKU đã nạp và ngày thuộc khoảng đã nạp của SKU đó.</summary>
    public (decimal? Gia, string? LoaiTien) Lay(string sku, DateOnly ngay)
    {
        var (tu, theoNgay) = _da[sku];

        return theoNgay[ngay.DayNumber - tu.DayNumber];
    }
}
