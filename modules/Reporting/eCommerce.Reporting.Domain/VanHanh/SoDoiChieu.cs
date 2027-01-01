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

/// <summary>Một dòng lệch đang mở trong DB, phần mà <see cref="SoDoiChieu.Gon"/> cần.</summary>
public sealed record DongMo(Guid Id, RepProjection Projection, DateOnly Ngay, RepMismatchKind Kind, string FactKey);

/// <summary>Các lệch chưa có dòng mở của một loại: <paramref name="TongThat"/> là số thật, <paramref name="Dong"/> đã cắt trần.</summary>
public sealed record LechMoi(RepMismatchKind Kind, int TongThat, IReadOnlyList<LechSo> Dong);

/// <summary>
/// Kết quả một ngày × một phép chiếu đã rút gọn: giữ được cho cả kỳ mà không giữ mọi <see cref="LechSo"/>.
/// <paramref name="SoLech"/> đếm trước khi lọc và cắt trần.
/// </summary>
public sealed record KetQuaNgayGon(int SoLech, IReadOnlyList<Guid> IdDuocDong, IReadOnlyList<LechMoi> Moi);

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
        return ChonDong(ketQua, dangMo.Where(x => x.ResolvedAtUtc is null), x => (x.MismatchKind, x.FactKey));
    }

    /// <summary>
    /// Rút gọn kết quả so thành đúng phần phải ghi (`REP-003-arch` §5.7.4). <paramref name="dangMo"/> chỉ gồm dòng của **đúng**
    /// ngày × phép chiếu đã so; trần <paramref name="tran"/> tính riêng cho từng loại lệch. Không so được ⇒ không có gì để ghi.
    /// </summary>
    public static KetQuaNgayGon Gon(KetQuaSoNgay ketQua, IReadOnlyList<DongMo> dangMo, int tran)
    {
        if (ketQua.TrangThai == TrangThaiSo.KhongSoDuoc)
        {
            return new KetQuaNgayGon(0, [], []);
        }

        // Chọn dòng đóng trên danh sách lệch ĐỦ: cắt theo trần trước thì dòng còn lệch bị đóng nhầm.
        var idDuocDong = ChonDong(ketQua, dangMo, x => (x.Kind, x.FactKey)).Select(x => x.Id).ToList();

        var daCo = dangMo.Select(x => (x.Kind, x.FactKey)).ToHashSet();
        var moi = new List<LechMoi>();

        foreach (var nhom in ketQua.DongLech.GroupBy(x => x.Kind))
        {
            // 📌 Đã có dòng lệch MỞ ⇒ KHÔNG tạo thêm (unique partial chống trùng) — không phải "mới".
            var chuaMo = nhom.Where(x => daCo.Add((x.Kind, x.FactKey))).ToList();

            if (chuaMo.Count > 0)
            {
                moi.Add(new LechMoi(nhom.Key, chuaMo.Count, chuaMo.Take(tran).ToList()));
            }
        }

        return new KetQuaNgayGon(ketQua.DongLech.Count, idDuocDong, moi);
    }

    /// <summary>Luật chọn dòng được đóng, MỘT bản cho <see cref="ChonDongDong"/> và <see cref="Gon"/>.</summary>
    private static List<T> ChonDong<T>(
        KetQuaSoNgay ketQua, IEnumerable<T> dangMo, Func<T, (RepMismatchKind Kind, string FactKey)> khoa)
    {
        if (ketQua.TrangThai == TrangThaiSo.KhongSoDuoc)
        {
            return [];
        }

        var conLech = ketQua.DongLech.Select(x => (x.Kind, x.FactKey)).ToHashSet();

        return dangMo.Where(x => ketQua.LoaiDaKiem.Contains(khoa(x).Kind) && !conLech.Contains(khoa(x))).ToList();
    }
}
