namespace eCommerce.Reporting;

/// <summary>Các ngày làn tồn kho phải tính, tăng dần, và số ngày bị bỏ vì thuộc kỳ `DaChot` (bên gọi log một dòng gộp).</summary>
public sealed record TapNgay(IReadOnlyList<DateOnly> CacNgay, int SoNgayDaChot);

/// <summary>
/// **TẬP NGÀY CỦA LÀN L1** (`REP-003-arch` §5.3). Bút toán ghi lùi đổi số cuối ngày của mọi ngày sau nó, nên tính liền từ
/// ngày sớm nhất bị chạm tới hôm qua (`D-721` (4)).
/// </summary>
public static class TapNgayTonKho
{
    /// <param name="homNay">Ngày kinh doanh hiện tại; hôm nay chưa hết nên không vào tập.</param>
    /// <param name="ngayButToanSomNhat">Ngày kinh doanh sớm nhất của bút toán mới ghi trong cửa sổ đọc lại.</param>
    /// <param name="ngayAnhNhoNhat">Ngày ảnh nhỏ nhất đang có; không tính trước ngày này (cũ hơn thì rebuild).</param>
    /// <param name="ngayAnhLonNhat">Ngày ảnh lớn nhất đang có. Chưa có ảnh nào ⇒ tính `30` ngày gần nhất.</param>
    public static TapNgay Tinh(
        DateOnly homNay, DateOnly? ngayButToanSomNhat, DateOnly? ngayAnhNhoNhat, DateOnly? ngayAnhLonNhat,
        IReadOnlyList<KyDaChot> kyChot)
    {
        ArgumentNullException.ThrowIfNull(kyChot);

        var tu = homNay.AddDays(-KhoangTongHop.SoNgayLanDau);

        if (ngayAnhNhoNhat is { } nhoNhat && ngayAnhLonNhat is { } lonNhat)
        {
            tu = lonNhat.AddDays(1);

            if (ngayButToanSomNhat is { } som && som < tu)
            {
                tu = som;
            }

            if (tu < nhoNhat)
            {
                tu = nhoNhat;
            }
        }

        var cacNgay = new List<DateOnly>();
        var soNgayDaChot = 0;

        for (var ngay = tu; ngay < homNay; ngay = ngay.AddDays(1))
        {
            if (LuatKyChot.TimKy(kyChot, ngay) is null)
            {
                cacNgay.Add(ngay);
            }
            else
            {
                soNgayDaChot++;
            }
        }

        return new TapNgay(cacNgay, soNgayDaChot);
    }
}
