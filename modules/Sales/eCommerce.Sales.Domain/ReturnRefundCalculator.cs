using System.Globalization;
using eCommerce.Kernel.Money;
using Volo.Abp;

namespace eCommerce.Orders;

/// <summary>Phần giảm giá/thuế **cấp đơn** phân bổ cho **cả** một dòng đơn (`Dc`, `Tc` — `BR-SAL-006-005`).</summary>
public sealed record PhanBoCapDon(decimal Giam, decimal Thue);

/// <summary>Tiền hoàn của một dòng trả, tách tiền hàng và thuế.</summary>
public sealed record TienHoanDong(decimal TienHang, decimal Thue)
{
    public decimal RefundAmount => TienHang + Thue;
}

/// <summary>
/// Tiền hoàn của phiếu trả (`BR-SAL-006-005`, `D-136`, `D-138`) — hàm thuần, chỉ dùng số **đã chốt** trên đơn.
/// </summary>
public static class ReturnRefundCalculator
{
    private static readonly RoundHalfAwayFromZeroPolicy LamTron = new();

    /// <summary>
    /// Phân bổ giảm/thuế cấp đơn xuống **mọi** dòng đơn (không chỉ dòng đang trả), trọng số `LineTotal`. Xếp theo
    /// `OrderLine.Id` để đồng dư rơi vào cùng một dòng ở mọi lần tính.
    /// </summary>
    public static IReadOnlyDictionary<Guid, PhanBoCapDon> PhanBo(
        IReadOnlyCollection<OrderLine> dongDon, decimal giamCapDon, decimal thueCapDon, string loaiTien)
    {
        var xep = dongDon.OrderBy(x => x.Id).ToList();
        var trongSo = xep.Select(x => x.LineTotal).ToList();
        var tien = Currency.FromCode(loaiTien);

        var giam = ChiaXuongDong(Money.Cua(giamCapDon, tien), trongSo);
        var thue = ChiaXuongDong(Money.Cua(thueCapDon, tien), trongSo);

        return xep.Select((x, i) => (x.Id, Phan: new PhanBoCapDon(giam[i], thue[i]))).ToDictionary(x => x.Id, x => x.Phan);
    }

    /// <summary>
    /// Tính **luỹ kế**: `P(x, k) = tròn(x × k / soLuongDon)`, mỗi lần trả lấy hiệu hai mốc ⇒ trả hết thành nhiều lần
    /// vẫn khớp từng đồng.
    /// </summary>
    /// <param name="giamCaDong">Giảm của **cả dòng đơn**, đã cộng phần cấp đơn.</param>
    /// <param name="thueCaDong">Thuế của **cả dòng đơn**, đã cộng phần cấp đơn.</param>
    public static TienHoanDong TinhDong(
        decimal donGia, int soLuongDon, int daTraTruoc, int soLuongTra, decimal giamCaDong, decimal thueCaDong, string loaiTien)
    {
        if (soLuongTra < 1 || daTraTruoc < 0 || daTraTruoc + soLuongTra > soLuongDon)
        {
            throw Loi("Số lượng trả không khớp số đã mua của dòng.")
                .WithData("soLuongDon", soLuongDon).WithData("daTraTruoc", daTraTruoc).WithData("soLuongTra", soLuongTra);
        }

        var tien = Currency.FromCode(loaiTien);

        decimal Phan(decimal caDong)
            => LuyKe(caDong, daTraTruoc + soLuongTra) - LuyKe(caDong, daTraTruoc);

        decimal LuyKe(decimal caDong, int k)
            => LamTron.Round(Money.Cua(caDong * k / soLuongDon, tien)).Amount;

        return new TienHoanDong((donGia * soLuongTra) - Phan(giamCaDong), Phan(thueCaDong));
    }

    /// <summary>
    /// Hàng rào luỹ kế: dòng đã có lần trả trước mà phần phân bổ nay khác (tổng đơn đổi, hoặc phiếu cũ chưa ghi
    /// phân bổ) ⇒ NÉM, vì hiệu hai mốc không còn khớp với số đã đề nghị hoàn.
    /// </summary>
    public static void KiemPhanBoKhongDoi(PhanBoCapDon nay, decimal? giamTruoc, decimal? thueTruoc)
    {
        if (giamTruoc is not { } g || thueTruoc is not { } t
            || decimal.Compare(g, nay.Giam) != 0 || decimal.Compare(t, nay.Thue) != 0)
        {
            throw Loi("Giảm giá/thuế phân bổ cho dòng đã đổi so với lần trả trước.")
                .WithData("giamTruoc", giamTruoc?.ToString(CultureInfo.InvariantCulture) ?? "(chưa ghi)").WithData("giamNay", nay.Giam)
                .WithData("thueTruoc", thueTruoc?.ToString(CultureInfo.InvariantCulture) ?? "(chưa ghi)").WithData("thueNay", nay.Thue);
        }
    }

    private static IReadOnlyList<decimal> ChiaXuongDong(Money tong, IReadOnlyList<decimal> trongSo)
    {
        if (tong.IsZero)
        {
            return trongSo.Select(_ => 0m).ToList();        // đơn tặng 0 đồng: trọng số toàn 0, allocator sẽ NÉM
        }

        if (trongSo.Count == 0)
        {
            throw Loi("Đơn có giảm giá/thuế cấp đơn nhưng không có dòng nào để phân bổ.");   // allocator trả `[]` im lặng
        }

        return MoneyAllocator.PhanBo(tong, trongSo, LamTron).Select(x => x.Amount).ToList();
    }

    private static BusinessException Loi(string lyDo)
        => new BusinessException(SalesErrorCodes.PhieuTraKhongHopLe).WithData("lyDo", lyDo);
}
