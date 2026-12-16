using System.Globalization;
using System.Text;
using Volo.Abp;

namespace eCommerce.Address;

/// <summary>
/// Một dòng đã đọc được từ file ánh xạ. `ToLevel`/`ToCode` = `null` **chỉ** khi `MappingKind = Withdrawn`
/// (rút hẳn nhóm, không kèm đích — `D-106` Q18).
/// </summary>
public sealed record DongFileAnhXa(
    int FromSchemaVersion,
    int ToSchemaVersion,
    AdministrativeLevel FromLevel,
    string FromCode,
    AdministrativeLevel? ToLevel,
    string? ToCode,
    MappingKind MappingKind,
    string? CoverageNote,
    string LegalBasis)
{
    /// <summary>Khoá nhóm thay thế (`D-100`).</summary>
    public (int FromSchemaVersion, int ToSchemaVersion, AdministrativeLevel FromLevel, string FromCode) Nhom
        => (FromSchemaVersion, ToSchemaVersion, FromLevel, FromCode);
}

/// <summary>
/// Kết quả đọc file. `SoLoi = 0` ⇔ file hợp lệ. `DocDuocHet` = mọi dòng dữ liệu đọc được (kể cả khi còn lỗi
/// chéo dòng) ⇒ tính được hash chuẩn hoá.
/// </summary>
public sealed record KetQuaDocFileAnhXa(
    IReadOnlyList<DongFileAnhXa> Dong,
    IReadOnlyList<string> LoiMau,
    int SoLoi,
    bool DocDuocHet)
{
    public bool HopLe => SoLoi == 0;
}

/// <summary>
/// **Parser file ánh xạ — định dạng GIẢ LẬP** (`D-93`: định dạng file công bố chưa xác định; tách riêng để đổi
/// được mà không đụng lõi nạp). CSV UTF-8 (BOM tuỳ chọn), phân cách `,`, trích dẫn kiểu RFC 4180.
/// Dòng đầu là tiêu đề gồm đúng 9 cột của <see cref="CotBatBuoc"/> (thứ tự tự do, không phân biệt hoa thường).
/// Gom **mọi** lỗi (giữ tối đa <see cref="SoMauLoiToiDa"/> mẫu), không dừng ở lỗi đầu.
/// </summary>
public static class UnitMappingFileParser
{
    public const int SoMauLoiToiDa = 20;

    private const string CotFromSchema = "FromSchemaVersion";
    private const string CotToSchema = "ToSchemaVersion";
    private const string CotFromLevel = "FromLevel";
    private const string CotFromCode = "FromCode";
    private const string CotToLevel = "ToLevel";
    private const string CotToCode = "ToCode";
    private const string CotKind = "MappingKind";
    private const string CotCoverage = "CoverageNote";
    private const string CotLegal = "LegalBasis";

    public static readonly IReadOnlyList<string> CotBatBuoc =
    [
        CotFromSchema, CotToSchema, CotFromLevel, CotFromCode, CotToLevel, CotToCode, CotKind, CotCoverage, CotLegal
    ];

    public static KetQuaDocFileAnhXa Doc(byte[] noiDung)
    {
        ArgumentNullException.ThrowIfNull(noiDung);

        var loi = new GomLoi();

        string vanBan;

        try
        {
            vanBan = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
                .GetString(noiDung)
                .TrimStart('﻿');
        }
        catch (DecoderFallbackException)
        {
            return loi.Hong("File không phải văn bản UTF-8 hợp lệ.");
        }

        // PostgreSQL không nhận ký tự NUL trong chuỗi.
        if (vanBan.Contains('\0'))
        {
            return loi.Hong("File chứa ký tự NUL.");
        }

        var banGhi = TachCsv(vanBan, out var loiCuPhap);

        if (loiCuPhap is not null)
        {
            return loi.Hong(loiCuPhap);
        }

        if (banGhi.Count == 0)
        {
            return loi.Hong("File rỗng.");
        }

        var tieuDe = banGhi[0].Cot.Select(x => x.Trim()).ToList();
        var viTri = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < tieuDe.Count; i++)
        {
            viTri.TryAdd(tieuDe[i], i);
        }

        var thieu = CotBatBuoc.Where(x => !viTri.ContainsKey(x)).ToList();

        if (thieu.Count > 0 || tieuDe.Count != CotBatBuoc.Count)
        {
            return loi.Hong(
                $"Dòng tiêu đề phải gồm đúng {CotBatBuoc.Count} cột: {string.Join(',', CotBatBuoc)}"
                + (thieu.Count > 0 ? $" (thiếu: {string.Join(',', thieu)})." : "."));
        }

        if (banGhi.Count == 1)
        {
            return loi.Hong("File không có dòng ánh xạ nào.");
        }

        var dong = new List<(int SoDong, DongFileAnhXa Dong)>();
        var docDuocHet = true;

        foreach (var (soDong, cot) in banGhi.Skip(1))
        {
            if (cot.Count != tieuDe.Count)
            {
                loi.Them(soDong, $"có {cot.Count} cột, cần {tieuDe.Count}");
                docDuocHet = false;
                continue;
            }

            var doc = DocDong(soDong, ten => cot[viTri[ten]].Trim(), loi);

            if (doc is null)
            {
                docDuocHet = false;
            }
            else
            {
                dong.Add((soDong, doc));
            }
        }

        KiemCheoDong(dong, loi);

        return new KetQuaDocFileAnhXa(
            dong.Select(x => x.Dong).ToList(), loi.Mau, loi.Tong, docDuocHet);
    }

    private static DongFileAnhXa? DocDong(int soDong, Func<string, string> o, GomLoi loi)
    {
        var truoc = loi.Tong;

        var tuPhienBan = DocPhienBan(soDong, CotFromSchema, o(CotFromSchema), loi);
        var denPhienBan = DocPhienBan(soDong, CotToSchema, o(CotToSchema), loi);
        var tuCap = DocCap(soDong, CotFromLevel, o(CotFromLevel), choPhepHuyen: true, loi);
        var loai = DocLoai(soDong, o(CotKind), loi);

        var tuMa = tuCap is null ? null : DocMa(soDong, CotFromCode, tuCap.Value, o(CotFromCode), loi);

        AdministrativeLevel? denCap = null;
        string? denMa = null;

        if (loai == MappingKind.Withdrawn)
        {
            if (o(CotToLevel).Length > 0 || o(CotToCode).Length > 0)
            {
                loi.Them(soDong, "`Withdrawn` không được kèm ToLevel/ToCode");
            }
        }
        else if (loai is not null)
        {
            denCap = DocCap(soDong, CotToLevel, o(CotToLevel), choPhepHuyen: false, loi);
            denMa = denCap is null ? null : DocMa(soDong, CotToCode, denCap.Value, o(CotToCode), loi);
        }

        var ghiChu = o(CotCoverage);
        var canCu = o(CotLegal);

        if (ghiChu.Length > UnitMapping.DoDaiCoverageNote)
        {
            loi.Them(soDong, $"CoverageNote dài quá {UnitMapping.DoDaiCoverageNote} ký tự");
        }

        if (loai == MappingKind.Partial && ghiChu.Length == 0)
        {
            loi.Them(soDong, "`Partial` bắt buộc có CoverageNote");
        }

        if (canCu.Length == 0)
        {
            loi.Them(soDong, "thiếu LegalBasis (căn cứ pháp lý)");
        }
        else if (canCu.Length > UnitMapping.DoDaiLegalBasis)
        {
            loi.Them(soDong, $"LegalBasis dài quá {UnitMapping.DoDaiLegalBasis} ký tự");
        }

        return loi.Tong != truoc
            ? null
            : new DongFileAnhXa(
                tuPhienBan!.Value,
                denPhienBan!.Value,
                tuCap!.Value,
                tuMa!,
                denCap,
                denMa,
                loai!.Value,
                ghiChu.Length == 0 ? null : ghiChu,
                canCu);
    }

    private static void KiemCheoDong(IReadOnlyList<(int SoDong, DongFileAnhXa Dong)> dong, GomLoi loi)
    {
        var daCo = new HashSet<(int, int, AdministrativeLevel, string, AdministrativeLevel?, string?)>();

        foreach (var (soDong, d) in dong)
        {
            if (!daCo.Add((d.FromSchemaVersion, d.ToSchemaVersion, d.FromLevel, d.FromCode, d.ToLevel, d.ToCode)))
            {
                loi.Them(soDong, $"trùng dòng (cùng nhóm {d.FromCode} và đích {d.ToCode ?? "-"})");
            }
        }

        foreach (var nhom in dong.GroupBy(x => x.Dong.Nhom))
        {
            if (nhom.Any(x => x.Dong.MappingKind == MappingKind.Withdrawn)
                && nhom.Any(x => x.Dong.MappingKind != MappingKind.Withdrawn))
            {
                loi.Them(nhom.First().SoDong, $"nhóm {nhom.Key.FromCode} vừa `Withdrawn` vừa có dòng đích");
            }
        }
    }

    private static int? DocPhienBan(int soDong, string cot, string giaTri, GomLoi loi)
    {
        if (int.TryParse(giaTri, NumberStyles.None, CultureInfo.InvariantCulture, out var so) && so is 1 or 2)
        {
            return so;
        }

        loi.Them(soDong, $"{cot} phải là 1 hoặc 2");
        return null;
    }

    private static AdministrativeLevel? DocCap(
        int soDong, string cot, string giaTri, bool choPhepHuyen, GomLoi loi)
    {
        switch (giaTri)
        {
            case "1":
                return AdministrativeLevel.Tinh;
            case "2":
                return AdministrativeLevel.Xa;
            case "3" when choPhepHuyen:
                return AdministrativeLevel.QuanHuyen;
            default:
                loi.Them(soDong, $"{cot} phải là {(choPhepHuyen ? "1, 2 hoặc 3" : "1 hoặc 2")}");
                return null;
        }
    }

    private static MappingKind? DocLoai(int soDong, string giaTri, GomLoi loi)
    {
        // `Enum.TryParse` nhận cả danh sách "A,B" ⇒ chặn riêng.
        if (!giaTri.Contains(',')
            && Enum.TryParse<MappingKind>(giaTri, ignoreCase: true, out var loai)
            && Enum.IsDefined(loai))
        {
            return loai;
        }

        loi.Them(soDong, "MappingKind phải là Exact, Partial, RenamedOnly hoặc Withdrawn");
        return null;
    }

    private static string? DocMa(
        int soDong, string cot, AdministrativeLevel cap, string giaTri, GomLoi loi)
    {
        try
        {
            return AdministrativeUnit.ChuanHoaMa(cap, giaTri);
        }
        catch (BusinessException)
        {
            loi.Them(soDong, $"{cot} không đúng định dạng mã {AdministrativeSchemaVersion.DoDaiMa(cap)} chữ số");
            return null;
        }
    }

    /// <summary>Tách CSV; bỏ bản ghi trắng. `SoDong` = số dòng vật lý nơi bản ghi bắt đầu.</summary>
    private static List<(int SoDong, List<string> Cot)> TachCsv(string vanBan, out string? loiCuPhap)
    {
        loiCuPhap = null;

        var ketQua = new List<(int, List<string>)>();
        var cot = new List<string>();
        var o = new StringBuilder();
        var trongNhay = false;
        var daDongNhay = false;
        var dong = 1;
        var dongBatDau = 1;

        void KetThucO()
        {
            cot.Add(o.ToString());
            o.Clear();
            daDongNhay = false;
        }

        void KetThucBanGhi()
        {
            KetThucO();

            if (cot.Any(x => !string.IsNullOrWhiteSpace(x)))
            {
                ketQua.Add((dongBatDau, cot));
            }

            cot = [];
        }

        for (var i = 0; i < vanBan.Length; i++)
        {
            var c = vanBan[i];

            if (c == '\n')
            {
                dong++;
            }

            if (trongNhay)
            {
                if (c != '"')
                {
                    o.Append(c);
                }
                else if (i + 1 < vanBan.Length && vanBan[i + 1] == '"')
                {
                    o.Append('"');
                    i++;
                }
                else
                {
                    trongNhay = false;
                    daDongNhay = true;
                }

                continue;
            }

            switch (c)
            {
                case ',':
                    KetThucO();
                    break;
                case '\r' when i + 1 < vanBan.Length && vanBan[i + 1] == '\n':
                    break;
                case '\r':
                case '\n':
                    KetThucBanGhi();
                    dongBatDau = c == '\n' ? dong : dong + 1;
                    break;
                case '"' when o.Length == 0 && !daDongNhay:
                    trongNhay = true;
                    break;
                default:
                    if (daDongNhay || c == '"')
                    {
                        loiCuPhap = $"Dòng {dong}: dấu nháy kép đặt sai chỗ.";
                        return ketQua;
                    }

                    o.Append(c);
                    break;
            }
        }

        if (trongNhay)
        {
            loiCuPhap = $"Dòng {dongBatDau}: thiếu dấu nháy kép đóng.";
            return ketQua;
        }

        if (o.Length > 0 || cot.Count > 0 || daDongNhay)
        {
            KetThucBanGhi();
        }

        return ketQua;
    }

    private sealed class GomLoi
    {
        private readonly List<string> _mau = [];

        public IReadOnlyList<string> Mau => _mau;

        public int Tong { get; private set; }

        public void Them(int soDong, string lyDo) => Them($"Dòng {soDong}: {lyDo}");

        private void Them(string loi)
        {
            Tong++;

            if (_mau.Count < SoMauLoiToiDa)
            {
                _mau.Add(loi);
            }
        }

        /// <summary>Lỗi cấp file: không đọc tiếp được.</summary>
        public KetQuaDocFileAnhXa Hong(string lyDo)
        {
            Them(lyDo);
            return new KetQuaDocFileAnhXa([], _mau, Tong, DocDuocHet: false);
        }
    }
}
