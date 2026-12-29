using Volo.Abp;

namespace eCommerce.Reporting;

/// <summary>Số dư bốn chiều tồn của một (kho, SKU) tại một mốc giờ, cộng từ sổ cái (`D-721`).</summary>
public sealed record SoDuKho(Guid KhoId, string Sku, decimal OnHand, decimal Reserved, decimal Holding, decimal Damaged);

/// <summary>Phát sinh một ngày của một (kho, SKU, loại). `SoLuong` là độ lớn dương; `*Delta` đã nhân dấu của loại.</summary>
public sealed record PhatSinhKho(
    Guid KhoId, string Sku, StockMovementType Loai, decimal SoLuong,
    decimal OnHandDelta, decimal ReservedDelta, decimal HoldingDelta, decimal DamagedDelta);

/// <summary>Một dòng tồn ngày: tồn đầu, các cột phân rã và số dư cuối ngày.</summary>
public sealed record TonNgay(
    decimal OpeningQty, decimal ReceiptQty, decimal SaleQty, decimal ReturnQty, decimal AdjustmentDelta,
    decimal TransferInQty, decimal TransferOutQty, SoDuKho CuoiNgay)
{
    /// <summary>`Transferring` luôn bằng `0` vì không bút toán nào đổi chiều này (`D-721` (1)).</summary>
    public decimal ClosingAvailable => CuoiNgay.OnHand - CuoiNgay.Reserved - CuoiNgay.Holding - CuoiNgay.Damaged;
}

/// <summary>**TÍNH TỒN MỘT NGÀY** (`REP-003-arch` §5.3, `rep-003` §5.2): hàm thuần trên số dư đầu ngày và phát sinh của ngày.</summary>
public static class TinhTonNgay
{
    /// <summary>
    /// Mỗi (kho, SKU) có số dư đầu hoặc phát sinh trong ngày là một dòng, kể cả ngày không phát sinh. Trả theo thứ tự (kho, SKU).
    /// </summary>
    /// <exception cref="BusinessException">
    /// `0006`: có chiều tồn cuối ngày âm hoặc khả dụng âm. Không kẹp về `0`; dữ liệu lỗi mang `kho`, `sku`, `ngay`.
    /// </exception>
    public static IReadOnlyList<TonNgay> Tinh(DateOnly ngay, IReadOnlyList<SoDuKho> dauNgay, IReadOnlyList<PhatSinhKho> phatSinh)
    {
        ArgumentNullException.ThrowIfNull(dauNgay);
        ArgumentNullException.ThrowIfNull(phatSinh);

        var dau = dauNgay.ToDictionary(x => (x.KhoId, x.Sku));
        var trongNgay = phatSinh.ToLookup(x => (x.KhoId, x.Sku));
        var ketQua = new List<TonNgay>(dau.Count);

        foreach (var (kho, sku) in dau.Keys.Union(trongNgay.Select(x => x.Key))
                     .OrderBy(x => x.KhoId).ThenBy(x => x.Sku, StringComparer.Ordinal))
        {
            var truoc = dau.GetValueOrDefault((kho, sku)) ?? new SoDuKho(kho, sku, 0m, 0m, 0m, 0m);
            var dong = trongNgay[(kho, sku)].ToList();

            var cuoi = new SoDuKho(
                kho, sku,
                truoc.OnHand + dong.Sum(x => x.OnHandDelta),
                truoc.Reserved + dong.Sum(x => x.ReservedDelta),
                truoc.Holding + dong.Sum(x => x.HoldingDelta),
                truoc.Damaged + dong.Sum(x => x.DamagedDelta));

            var ton = new TonNgay(
                truoc.OnHand,
                Tong(dong, StockMovementType.Receipt),
                Tong(dong, StockMovementType.Sale, StockMovementType.RetailSaleOut, StockMovementType.ShippingOut),
                Tong(dong, StockMovementType.CustomerReturn),
                Tong(dong, StockMovementType.Adjustment),
                Tong(dong, StockMovementType.TransferIn),
                Tong(dong, StockMovementType.TransferOut),
                cuoi);

            if (cuoi.OnHand < 0 || cuoi.Reserved < 0 || cuoi.Holding < 0 || cuoi.Damaged < 0 || ton.ClosingAvailable < 0)
            {
                throw new BusinessException(ReportingErrorCodes.TonKhoAm)
                    .WithData("kho", kho)
                    .WithData("sku", sku)
                    .WithData("ngay", ngay)
                    .WithData("lyDo", "Sổ cái cộng ra số âm: sửa sổ cái rồi tính lại.");
            }

            ketQua.Add(ton);
        }

        return ketQua;
    }

    private static decimal Tong(IEnumerable<PhatSinhKho> dong, params StockMovementType[] loai)
        => dong.Where(x => loai.Contains(x.Loai)).Sum(x => x.SoLuong);
}
