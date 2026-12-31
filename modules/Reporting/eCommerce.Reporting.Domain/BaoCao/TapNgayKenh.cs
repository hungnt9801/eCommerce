namespace eCommerce.Reporting;

/// <summary>Hai mốc của một sự kiện đếm đơn hoặc một khoản hoàn: mốc nghiệp vụ (ngày gốc) và lúc hệ thống ghi nhận.</summary>
public readonly record struct MocSuKien(DateTime MocGocUtc, DateTime MocHeThongUtc);

/// <summary>Khoảng ngày của một kỳ vừa được chốt hoặc mở lại, gồm cả hai đầu.</summary>
public sealed record KhoangKy(DateOnly Tu, DateOnly Den);

/// <summary>Năm phần đã đọc từ nguồn (`REP-003-arch` §5.5, bảng a–e).</summary>
/// <param name="NgayOGop">(a) Ngày có ô `DonHang` được tổng hợp trong cửa sổ.</param>
/// <param name="NgayMatOGop">(b) Ngày bảng kênh còn đơn doanh thu mà không còn ô `DonHang`.</param>
/// <param name="SuKienMoi">(c) Sự kiện có mốc hệ thống trong cửa sổ.</param>
/// <param name="NgayDoiSoat">(d) Ngày fact của đơn có trục đối soát đổi trong cửa sổ.</param>
/// <param name="KyDoi">(e) Kỳ được chốt hoặc mở lại trong cửa sổ.</param>
/// <param name="SuKienKyDoi">(e) Sự kiện đọc theo khoảng của các kỳ đó; hàm tự lọc theo ngày gốc.</param>
public sealed record NguonTapNgayKenh(
    IReadOnlyCollection<DateOnly> NgayOGop,
    IReadOnlyCollection<DateOnly> NgayMatOGop,
    IReadOnlyCollection<MocSuKien> SuKienMoi,
    IReadOnlyCollection<DateOnly> NgayDoiSoat,
    IReadOnlyCollection<KhoangKy> KyDoi,
    IReadOnlyCollection<MocSuKien> SuKienKyDoi);

/// <summary>Số sự kiện của phần (c) nằm trong ảnh đã chốt của một kỳ, để bên gọi log một dòng gộp.</summary>
public sealed record SuKienAnhChot(KyDaChot Ky, int SoSuKien);

/// <param name="Ghi">Ngày của lượt ghi, tăng dần, không trùng. Có thể gồm ngày `DaChot`: cổng `0011` phải gặp nó.</param>
/// <param name="ChiSo">Ngày chỉ đưa cho đối chiếu đêm so, tăng dần, không trùng.</param>
public sealed record TapKenh(
    IReadOnlyList<DateOnly> Ghi, IReadOnlyList<DateOnly> ChiSo, IReadOnlyList<SuKienAnhChot> AnhChot);

/// <summary>
/// **TẬP NGÀY ĐÍCH CỦA LÀN HIỆU SUẤT KÊNH** (`REP-003-arch` §5.5): hàm thuần. Làn lấy <see cref="TapKenh.Ghi"/>, đối chiếu đêm
/// lấy <see cref="TapKenh.ChiSo"/>.
/// </summary>
public static class TapNgayKenh
{
    public static TapKenh Tinh(NguonTapNgayKenh nguon, IReadOnlyList<KyDaChot> kyChot, int gioLech)
    {
        ArgumentNullException.ThrowIfNull(nguon);
        ArgumentNullException.ThrowIfNull(kyChot);

        var ghi = new SortedSet<DateOnly>();
        var chiSo = new SortedSet<DateOnly>();
        var anhChot = new Dictionary<KyDaChot, int>();

        // (a), (b), (d): ô của ngày đã chốt đứng yên nên bỏ.
        foreach (var ngay in nguon.NgayOGop.Concat(nguon.NgayMatOGop).Concat(nguon.NgayDoiSoat))
        {
            if (LuatKyChot.TimKy(kyChot, ngay) is null)
            {
                ghi.Add(ngay);
            }
        }

        // (c)
        foreach (var suKien in nguon.SuKienMoi)
        {
            var dem = NgayDemSuKien.Tinh(
                NgayKinhDoanh.TuUtc(suKien.MocGocUtc, gioLech), suKien.MocHeThongUtc, kyChot, gioLech);

            if (!dem.ThuocAnhChot)
            {
                // Kể cả ngày `DaChot`: không được lọc im lặng (`D-577` (5), `D-720` (7)).
                ghi.Add(dem.Ngay);
                continue;
            }

            chiSo.Add(dem.Ngay);

            // `ThuocAnhChot` chỉ bật khi ngày đích nằm trong một kỳ đã chốt.
            var ky = LuatKyChot.TimKy(kyChot, dem.Ngay)!;
            anhChot[ky] = anhChot.GetValueOrDefault(ky) + 1;
        }

        // (e): mở lại rồi chốt lại đổi ngày đích, nên lấy cả ngày gốc lẫn ngày ghi nhận (`D-577` (6)).
        foreach (var suKien in nguon.SuKienKyDoi)
        {
            var goc = NgayKinhDoanh.TuUtc(suKien.MocGocUtc, gioLech);
            var ghiNhan = NgayKinhDoanh.TuUtc(suKien.MocHeThongUtc, gioLech);

            if (goc == ghiNhan || !nguon.KyDoi.Any(x => x.Tu <= goc && x.Den >= goc))
            {
                continue;
            }

            foreach (var ngay in new[] { goc, ghiNhan })
            {
                (LuatKyChot.TimKy(kyChot, ngay) is null ? ghi : chiSo).Add(ngay);
            }
        }

        return new TapKenh(
            ghi.ToList(), chiSo.ToList(), anhChot.OrderBy(x => x.Key.Tu).Select(x => new SuKienAnhChot(x.Key, x.Value)).ToList());
    }
}
