using eCommerce.Inventory;
using eCommerce.Reporting;
using Volo.Abp;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-003-arch` §9.1 lát 5c ca (vii): `TinhTonNgay` một vòng trùng bản trước lát 5c (chép nguyên ở <see cref="BanCu"/>, commit
/// `e46da259`) trên dữ liệu ngẫu nhiên có hạt giống: từng dòng, đúng thứ tự, và cùng lỗi `0006` ở dòng vi phạm đầu tiên.
/// </summary>
public class TinhTonNgaySoBanCuTests
{
    private static readonly DateOnly Ngay = new(2026, 12, 1);

    private static IReadOnlyList<TonNgay> BanCu(DateOnly ngay, IReadOnlyList<SoDuKho> dauNgay, IReadOnlyList<PhatSinhKho> phatSinh)
    {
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
                    .WithData("kho", kho).WithData("sku", sku).WithData("ngay", ngay);
            }

            ketQua.Add(ton);
        }

        return ketQua;
    }

    private static decimal Tong(IEnumerable<PhatSinhKho> dong, params StockMovementType[] loai)
        => dong.Where(x => loai.Contains(x.Loai)).Sum(x => x.SoLuong);

    [Fact]
    public void Lat5c_vii_trung_tung_dong_dung_thu_tu_va_cung_loi_0006()
    {
        var kho = new[] { Guid.Parse("b0000000-0000-0000-0000-000000000002"), Guid.Parse("a0000000-0000-0000-0000-000000000001") };
        var sku = new[] { "a", "A", "B", "a-1", "a_1", "Đ", "z", "10", "9" };
        var loai = Enum.GetValues<StockMovementType>();
        var (soOn, soLoi) = (0, 0);

        for (var hat = 0; hat < 600; hat++)
        {
            var r = new Random(hat);
            var am = hat % 2 == 0 ? 0 : -3;
            var dau = kho.SelectMany(k => sku.Select(s => (k, s))).Where(_ => r.Next(3) > 0)
                .Select(x => new SoDuKho(x.k, x.s, r.Next(50, 90), r.Next(0, 5), r.Next(0, 3), r.Next(0, 3))).ToList();
            var ps = Enumerable.Range(0, r.Next(0, 60)).Select(_ =>
            {
                var i = r.Next(dau.Count + 2);
                var (k, s) = i < dau.Count ? (dau[i].KhoId, dau[i].Sku) : (kho[r.Next(2)], sku[r.Next(sku.Length)]);
                var sl = r.Next(1, 9) / 1000m + r.Next(0, 5);
                return new PhatSinhKho(k, s, loai[r.Next(loai.Length)], sl,
                    r.Next(am * (hat % 7 == 1 ? 20 : 1), 4) + (am == 0 ? r.Next(0, 1000) / 1000m : 0m),
                    r.Next(Math.Min(am, 0) / 3, 3), r.Next(0, 2), r.Next(0, 2));
            }).ToList();

            IReadOnlyList<TonNgay>? cu = null;
            BusinessException? loiCu = null;
            try { cu = BanCu(Ngay, dau, ps); } catch (BusinessException ex) { loiCu = ex; }

            if (loiCu is null)
            {
                Assert.Equal(cu!, TinhTonNgay.Tinh(Ngay, dau, ps));
                soOn++;
            }
            else
            {
                var moi = Assert.Throws<BusinessException>(() => TinhTonNgay.Tinh(Ngay, dau, ps));
                Assert.Equal(
                    (loiCu.Code, loiCu.Data["kho"], loiCu.Data["sku"], loiCu.Data["ngay"]),
                    (moi.Code, moi.Data["kho"], moi.Data["sku"], moi.Data["ngay"]));
                soLoi++;
            }
        }

        Assert.True(soOn > 50 && soLoi > 50, $"Dữ liệu ngẫu nhiên lệch một phía: ổn {soOn}, lỗi {soLoi}.");
    }
}
