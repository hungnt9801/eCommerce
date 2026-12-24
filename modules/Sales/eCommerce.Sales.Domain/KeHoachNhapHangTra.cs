using Volo.Abp;

namespace eCommerce.Orders;

/// <summary>Một chứng từ kho của một đợt nhận hàng hoàn; <paramref name="DongTraIds"/> là các dòng phiếu trả gắn vào nó.</summary>
public sealed record ChungTuNhapHangTra(
    string So, bool HangLoi, IReadOnlyList<(string Sku, int Quantity)> Dong, IReadOnlyList<Guid> DongTraIds);

/// <summary>
/// **HÀM THUẦN: một đợt nhận hàng ⇒ các chứng từ kho phải ghi** (`BR-SAL-006-012`, `D-139`). Tối đa hai, `Restock` trước:
/// `TH-{ReturnNumber}-{rev}` cho hàng bán lại được, `…-L` cho hàng lỗi. Hai nhánh **không** dùng chung số, vì cổng kho coi
/// số đã có là gọi lại và bỏ qua ⇒ mất nhánh sau.
/// </summary>
public static class KeHoachNhapHangTra
{
    /// <summary>Độ dài cột `InvStockDocuments.Number`. Dài hơn ⇒ NÉM; cắt bớt thì hai đợt có thể ra cùng một số.</summary>
    public const int DoDaiSoToiDa = 64;

    /// <param name="phanTang">Phần **tăng thêm** của đợt, không phải số luỹ kế. Dòng `0` bị bỏ qua.</param>
    public static IReadOnlyList<ChungTuNhapHangTra> Lap(
        string returnNumber, int receiptRevision, IEnumerable<(OrderReturnLine Dong, int Delta)> phanTang)
        => phanTang
            .Where(x => x.Delta > 0)
            .GroupBy(x => x.Dong.LaHangLoi)
            .OrderBy(nhanh => nhanh.Key)
            .Select(nhanh => new ChungTuNhapHangTra(
                SoChungTu(returnNumber, receiptRevision, nhanh.Key),
                nhanh.Key,
                // Unique `(TenantId, StockDocumentId, Sku)`: hai dòng trả cùng SKU phải gộp thành một dòng chứng từ.
                nhanh.GroupBy(x => x.Dong.Sku, StringComparer.Ordinal)
                    .Select(sku => (sku.Key, sku.Sum(x => x.Delta)))
                    .ToList(),
                nhanh.Select(x => x.Dong.Id).ToList()))
            .ToList();

    private static string SoChungTu(string returnNumber, int receiptRevision, bool hangLoi)
    {
        var so = $"TH-{returnNumber}-{receiptRevision}{(hangLoi ? "-L" : string.Empty)}";

        return so.Length <= DoDaiSoToiDa
            ? so
            : throw new BusinessException(SalesErrorCodes.PhieuTraKhongHopLe)
                .WithData("lyDo", $"Số chứng từ kho dài quá {DoDaiSoToiDa} ký tự.").WithData("number", so);
    }
}
