namespace eCommerce.Reporting;

/// <summary>
/// **KHOẢNG NGÀY CỦA DẤU VÂN** cho một lần chốt kỳ [<paramref name="Tu"/>, <paramref name="Den"/>] (`REP-003-arch` §5.7.4): hàm
/// thuần. Suy từ câu đọc thật của từng bộ so; thêm câu đọc `Rpt*` ngoài khoảng này thì phải sửa ở đây.
/// </summary>
/// <param name="TuAnhTon">Ảnh tồn đọc từ ngày này: bộ so vòng quay cần cả ngày liền trước kỳ của nó.</param>
/// <param name="TuFact">Fact bán đọc từ ngày này.</param>
/// <param name="CoRep003">Công tắc `REP-003` tắt ⇒ chỉ fact và ô doanh thu.</param>
public sealed record PhamViDauVan(DateOnly Tu, DateOnly Den, DateOnly TuAnhTon, DateOnly TuFact, bool CoRep003)
{
    public static PhamViDauVan Tinh(DateOnly tu, DateOnly den, bool coRep003)
    {
        var tuKy = coRep003 ? CacKyKetThucTrong(tu, den).Select(x => x.Tu).ToList() : [];

        return new PhamViDauVan(
            tu, den, tuKy.Select(x => x.AddDays(-1)).Append(tu).Min(), tuKy.Append(tu).Min(), coRep003);
    }

    /// <summary>
    /// Ngày phải so lại khi hai lần đọc dấu vân khác nhau, tăng dần. Ô chỉ có ở một bên cũng là khác. Khác nhau ở đâu đó thì
    /// luôn có ít nhất một ngày trả về.
    /// </summary>
    /// <returns>`ChiVongQuay`: ngày chỉ phải so lại `VongQuay`, không trùng ngày nào của `MoiPhepChieu`.</returns>
    public (IReadOnlyList<DateOnly> MoiPhepChieu, IReadOnlyList<DateOnly> ChiVongQuay) NgaySoLai(
        IReadOnlyList<DauVanO> truoc, IReadOnlyList<DauVanO> sau)
    {
        ArgumentNullException.ThrowIfNull(truoc);
        ArgumentNullException.ThrowIfNull(sau);

        var doi = truoc.ToHashSet();
        doi.SymmetricExceptWith(sau);

        var moiPhepChieu = doi.Select(x => x.Ngay).Where(x => x >= Tu && x <= Den).ToHashSet();

        var chiVongQuay = CoRep003 && doi.Count > 0
            ? CacKyKetThucTrong(Tu, Den)
                .Where(ky => !moiPhepChieu.Contains(ky.Den) && doi.Any(o => KyDoc(ky, o)))
                .Select(ky => ky.Den)
                .Distinct()
            : [];

        return (moiPhepChieu.Order().ToList(), chiVongQuay.Order().ToList());
    }

    /// <summary>Bộ so vòng quay của <paramref name="ky"/> có đọc ô này không.</summary>
    private static bool KyDoc(KyVongQuay ky, DauVanO o) => o.Bang switch
    {
        BangDauVan.AnhTon => o.Ngay >= ky.Tu.AddDays(-1) && o.Ngay <= ky.Den,
        BangDauVan.FactBan => o.Ngay >= ky.Tu && o.Ngay <= ky.Den,
        _ => false
    };

    private static IEnumerable<KyVongQuay> CacKyKetThucTrong(DateOnly tu, DateOnly den)
    {
        for (var ngay = tu; ngay <= den; ngay = ngay.AddDays(1))
        {
            foreach (var ky in KyVongQuay.KetThucTai(ngay))
            {
                yield return ky;
            }
        }
    }
}
