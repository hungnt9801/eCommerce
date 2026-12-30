using System.Runtime.InteropServices;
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

        // Một vòng qua phát sinh: cộng dồn theo khoá, không gom danh sách cho từng khoá (chốt kỳ gọi 31 lần, mỗi lần hàng chục
        // nghìn khoá, `D-744`).
        var trongNgay = new Dictionary<(Guid KhoId, string Sku), CongDon>();

        foreach (var x in phatSinh)
        {
            ref var cong = ref CollectionsMarshal.GetValueRefOrAddDefault(trongNgay, (x.KhoId, x.Sku), out _);
            cong.Cong(x);
        }

        var khoa = new List<(Guid KhoId, string Sku)>(Math.Max(dau.Count, trongNgay.Count));
        khoa.AddRange(dau.Keys);
        khoa.AddRange(trongNgay.Keys.Where(x => !dau.ContainsKey(x)));

        khoa.Sort(static (a, b) =>
        {
            var theoKho = a.KhoId.CompareTo(b.KhoId);

            return theoKho != 0 ? theoKho : string.CompareOrdinal(a.Sku, b.Sku);
        });

        var ketQua = new List<TonNgay>(khoa.Count);

        foreach (var (kho, sku) in khoa)
        {
            var truoc = dau.GetValueOrDefault((kho, sku)) ?? new SoDuKho(kho, sku, 0m, 0m, 0m, 0m);
            var cong = trongNgay.GetValueOrDefault((kho, sku));

            var cuoi = new SoDuKho(
                kho, sku,
                truoc.OnHand + cong.OnHand,
                truoc.Reserved + cong.Reserved,
                truoc.Holding + cong.Holding,
                truoc.Damaged + cong.Damaged);

            var ton = new TonNgay(
                truoc.OnHand,
                cong.Nhap,
                cong.Ban,
                cong.KhachTra,
                cong.DieuChinh,
                cong.ChuyenDen,
                cong.ChuyenDi,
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

    /// <summary>Phát sinh cộng dồn của một (kho, SKU) trong ngày: bốn chiều có dấu và sáu cột phân rã theo độ lớn.</summary>
    private struct CongDon
    {
        public decimal OnHand, Reserved, Holding, Damaged;
        public decimal Nhap, Ban, KhachTra, DieuChinh, ChuyenDen, ChuyenDi;

        public void Cong(PhatSinhKho x)
        {
            OnHand += x.OnHandDelta;
            Reserved += x.ReservedDelta;
            Holding += x.HoldingDelta;
            Damaged += x.DamagedDelta;

            switch (x.Loai)
            {
                case StockMovementType.Receipt:
                    Nhap += x.SoLuong;
                    break;
                case StockMovementType.Sale or StockMovementType.RetailSaleOut or StockMovementType.ShippingOut:
                    Ban += x.SoLuong;
                    break;
                case StockMovementType.CustomerReturn:
                    KhachTra += x.SoLuong;
                    break;
                case StockMovementType.Adjustment:
                    DieuChinh += x.SoLuong;
                    break;
                case StockMovementType.TransferIn:
                    ChuyenDen += x.SoLuong;
                    break;
                case StockMovementType.TransferOut:
                    ChuyenDi += x.SoLuong;
                    break;
            }
        }
    }
}
