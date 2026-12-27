namespace eCommerce.Reporting;

/// <summary>Một dòng lệch do <see cref="SoDoiChieu.KiemNgay"/> phát hiện (chưa ghi DB).</summary>
public sealed record LechSo(
    RepProjection Projection,
    RepMismatchKind Kind,
    string FactKey,
    decimal? ExpectedValue,
    decimal? ActualValue)
{
    /// <summary>`Actual − Expected` khi cả hai vế có số; ngược lại NULL.</summary>
    public decimal? Delta => ExpectedValue.HasValue && ActualValue.HasValue
        ? ActualValue.Value - ExpectedValue.Value
        : null;
}

/// <summary>Kết quả so một ngày × một phép chiếu. Chỉ trong bộ nhớ, không lưu DB.</summary>
public enum TrangThaiSo
{
    /// <summary>Không có gì để so (ảnh tồn kho của ngày khác hôm nay, phép chiếu chưa có bộ so). **Không** phải là khớp.</summary>
    KhongSoDuoc = 0,
    Khop = 1,
    Lech = 2
}

/// <summary>
/// Kết quả ba trạng thái của một ngày × một phép chiếu (`REP-002-arch` §4.4). <paramref name="LoaiDaKiem"/> là các loại lệch bộ so
/// đã thật sự kiểm: chỉ dòng thuộc các loại này mới được đóng.
/// </summary>
public sealed record KetQuaSoNgay(
    TrangThaiSo TrangThai,
    IReadOnlyList<LechSo> DongLech,
    IReadOnlySet<RepMismatchKind> LoaiDaKiem)
{
    public static readonly KetQuaSoNgay KhongSoDuoc = new(TrangThaiSo.KhongSoDuoc, [], new HashSet<RepMismatchKind>());

    /// <summary>Đã so xong: `Khop` khi không có dòng lệch, ngược lại `Lech`.</summary>
    public static KetQuaSoNgay DaSo(IReadOnlyList<LechSo> dongLech, params RepMismatchKind[] loaiDaKiem)
        => new(dongLech.Count == 0 ? TrangThaiSo.Khop : TrangThaiSo.Lech, dongLech, loaiDaKiem.ToHashSet());
}

/// <summary>
/// **ĐỐI CHIẾU SỐ NGUỒN VỚI READ-MODEL** — hàm THUẦN (`REP-001` §3.5, BR-012).
///
/// 🚨 **SO TIỀN BẰNG `Delta`** — `decimal.Compare(delta, 0m) != 0`; **CẤM** `==`/`!=` trên `decimal`
/// (`XC-001` BR-003). Số đếm (`int`) thì dùng `!=` bình thường.
/// 📌 Hàm **không** đọc DB/`IClock` ⇒ test được bằng tay, hành vi tất định.
/// </summary>
public static class SoDoiChieu
{
    /// <summary>
    /// So **một ngày** × **một phép chiếu**: số dòng, số chứng từ, doanh thu (và ảnh tồn kho nếu có).
    /// Trả **rỗng** khi khớp; mỗi vế lệch ⇒ đúng **một** <see cref="LechSo"/>.
    /// </summary>
    public static IReadOnlyList<LechSo> KiemNgay(
        RepProjection projection,
        DateOnly ngay,
        decimal doanhThuNguon,
        decimal doanhThuReadModel,
        int soDongNguon,
        int soDongReadModel,
        int soChungTuNguon,
        int soChungTuReadModel,
        decimal? anhTonKhoNguon = null,
        decimal? anhTonKhoReadModel = null)
    {
        var khoa = $"{projection.MaChuoi()}:{ngay:yyyy-MM-dd}";
        var ket = new List<LechSo>();

        if (soDongNguon != soDongReadModel)
        {
            ket.Add(new LechSo(projection, RepMismatchKind.SoDong, khoa, soDongNguon, soDongReadModel));
        }

        if (soChungTuNguon != soChungTuReadModel)
        {
            ket.Add(new LechSo(projection, RepMismatchKind.SoChungTu, khoa, soChungTuNguon, soChungTuReadModel));
        }

        // 🚨 Tiền so bằng Delta, KHÔNG `==`.
        if (decimal.Compare(doanhThuReadModel - doanhThuNguon, 0m) != 0)
        {
            ket.Add(new LechSo(projection, RepMismatchKind.DoanhThu, khoa, doanhThuNguon, doanhThuReadModel));
        }

        if (anhTonKhoNguon.HasValue && anhTonKhoReadModel.HasValue
            && decimal.Compare(anhTonKhoReadModel.Value - anhTonKhoNguon.Value, 0m) != 0)
        {
            ket.Add(new LechSo(projection, RepMismatchKind.AnhTonKho, khoa, anhTonKhoNguon, anhTonKhoReadModel));
        }

        return ket;
    }

    /// <summary>
    /// Trong các dòng đang mở của **đúng** ngày × phép chiếu này, chọn dòng được đóng: loại lệch đã được kiểm và
    /// `(MismatchKind, FactKey)` không còn trong <see cref="KetQuaSoNgay.DongLech"/>. Không so được ⇒ không đóng dòng nào.
    /// </summary>
    public static IReadOnlyList<RepConsistencyCheck> ChonDongDong(KetQuaSoNgay ketQua, IReadOnlyList<RepConsistencyCheck> dangMo)
    {
        if (ketQua.TrangThai == TrangThaiSo.KhongSoDuoc)
        {
            return [];
        }

        var conLech = ketQua.DongLech.Select(x => (x.Kind, x.FactKey)).ToHashSet();

        return dangMo
            .Where(x => x.ResolvedAtUtc is null
                        && ketQua.LoaiDaKiem.Contains(x.MismatchKind)
                        && !conLech.Contains((x.MismatchKind, x.FactKey)))
            .ToList();
    }
}
