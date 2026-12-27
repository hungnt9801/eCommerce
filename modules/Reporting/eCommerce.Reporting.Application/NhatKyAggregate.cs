using Volo.Abp;

namespace eCommerce.Reporting;

/// <summary>Một dòng `RepRunLog` mà lượt tổng hợp định kỳ cần ghi (kết quả hàm thuần).</summary>
public sealed record QuyetDinhNhatKy(
    RepProjection Projection,
    DateOnly FromDate,
    DateOnly ToDate,
    int WindowsTotal,
    long RowsWritten);

/// <summary>
/// Kết quả đầy đủ của một lượt tổng hợp, chỉ dùng trong tiến trình (`REP-002-arch` §5.4). Khoảng CỦA LƯỢT (trong
/// <paramref name="Dto"/>) và khoảng ĐÃ GHI là hai thứ khác nhau: lượt tự động thường phủ 3 ngày mà chỉ ghi ô có số đổi.
/// </summary>
/// <param name="NgayGhiDau">Ngày nhỏ nhất trong các ô thật sự xoá–chèn; không ô nào ⇒ trống.</param>
/// <param name="NgayGhiCuoi">Ngày lớn nhất trong các ô đó.</param>
/// <param name="SoOGhi">Số ô `(ngày, nguồn)` đã xoá–chèn.</param>
/// <param name="SoDongGhi">Số dòng fact đã chèn ở các ô đó.</param>
public sealed record KetQuaLuotTongHop(
    KetQuaTongHopDto Dto,
    DateOnly? NgayGhiDau,
    DateOnly? NgayGhiCuoi,
    int SoOGhi,
    int SoDongGhi);

/// <summary>
/// **QUYẾT ĐỊNH GHI `RepRunLog` CHO LƯỢT TỔNG HỢP ĐỊNH KỲ** (`D-275`, giữ `D-271`) — hàm THUẦN, test được
/// không cần DB.
///
/// 🔑 **LUẬT (`D-271` + `D-275`):** lượt `Aggregate` **chỉ** ghi dòng khi **có việc** hoặc **lỗi**; lượt **không đổi số nào**
/// **không** tạo dòng (giữ log + metric as-built). Mỗi projection một dòng: `BanHang` khi có ô thật sự được ghi lại
/// (`SoOGhi > 0`), phạm vi là ngày đầu tới ngày cuối của các ô đó (`REP-002-arch` §5.4); `TonKho` khi `SoAnhTonKho > 0` (ảnh là
/// trạng thái hiện tại ⇒ `FromDate = ToDate =` ngày kinh doanh hôm nay, `WindowsTotal = 1`).
/// </summary>
public static class NhatKyAggregate
{
    /// <summary>
    /// Quyết định các dòng cần ghi cho **một lượt** tổng hợp có kết quả <paramref name="ketQua"/>.
    /// Trả **rỗng** khi lượt không có việc (⇒ 0 dòng `Aggregate`).
    /// </summary>
    public static IReadOnlyList<QuyetDinhNhatKy> QuyetDinh(KetQuaLuotTongHop ketQua, DateOnly homNay)
    {
        ArgumentNullException.ThrowIfNull(ketQua);

        var ket = new List<QuyetDinhNhatKy>(2);

        // `WindowsTotal` là số NGÀY từ ô ghi đầu tới ô ghi cuối, không phải số ô hay số ngày của lượt: bên gọi ghi một cửa sổ cho mỗi
        // ngày trong khoảng, lệch số là `RepRunLog` ném `0015` và cả lượt lùi. Ô vừa bị làm rỗng vẫn là thay đổi ⇒ `RowsWritten` có thể bằng 0.
        if (ketQua is { SoOGhi: > 0, NgayGhiDau: { } dau, NgayGhiCuoi: { } cuoi })
        {
            ket.Add(new QuyetDinhNhatKy(
                RepProjection.BanHang, dau, cuoi, cuoi.DayNumber - dau.DayNumber + 1, ketQua.SoDongGhi));
        }

        if (ketQua.Dto.SoAnhTonKho > 0)
        {
            ket.Add(new QuyetDinhNhatKy(
                RepProjection.TonKho, homNay, homNay, 1, ketQua.Dto.SoAnhTonKho));
        }

        return ket;
    }

    /// <summary>
    /// Mã lỗi ghi vào `RepRunLogs.LastErrorCode` khi lượt hỏng: `BusinessException.Code` nếu có, ngược lại
    /// tên kiểu exception. 🔒 **KHÔNG** bịa mã mới ngoài dải `0010–0017`.
    /// </summary>
    public static string MaLoi(Exception loi)
    {
        ArgumentNullException.ThrowIfNull(loi);

        return loi is BusinessException be && !string.IsNullOrWhiteSpace(be.Code)
            ? be.Code
            : loi.GetType().Name;
    }
}
