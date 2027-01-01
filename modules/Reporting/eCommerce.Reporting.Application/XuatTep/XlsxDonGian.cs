using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

namespace eCommerce.Reporting;

/// <summary>
/// Ghi tệp XLSX tối thiểu (`REP-003-arch` §6.4): một sheet, không công thức, không định dạng, không gói ngoài. Chuỗi nằm ngay
/// trong ô (`inlineStr`) và tệp không có phần tử công thức nào, nên chuỗi người dùng nhập bắt đầu bằng `=`, `+`, `-`, `@` vẫn
/// là chữ.
/// </summary>
public static partial class XlsxDonGian
{
    public const int SoDongToiDa = 1_048_576;

    private const int SoKyTuToiDaMotO = 32_767;

    private const string NsBang = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    private const string NsQuanHe = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    private const string DauXml = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>";

    /// <param name="dong">Mỗi ô là `null` (bỏ trống), `string`, `int`, `long` hoặc `decimal`.</param>
    /// <returns>Luồng đã tua về đầu.</returns>
    /// <exception cref="ArgumentException">Ô có kiểu khác.</exception>
    /// <exception cref="InvalidOperationException">Quá số dòng của một sheet.</exception>
    public static MemoryStream Ghi(string tenSheet, IEnumerable<IReadOnlyList<object?>> dong)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tenSheet);
        ArgumentNullException.ThrowIfNull(dong);

        var ket = new MemoryStream();

        using (var zip = new ZipArchive(ket, ZipArchiveMode.Create, leaveOpen: true))
        {
            GhiPhan(zip, "[Content_Types].xml",
                "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">"
                + "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>"
                + "<Default Extension=\"xml\" ContentType=\"application/xml\"/>"
                + "<Override PartName=\"/xl/workbook.xml\" "
                + "ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>"
                + "<Override PartName=\"/xl/worksheets/sheet1.xml\" "
                + "ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>"
                + "</Types>");
            GhiPhan(zip, "_rels/.rels",
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">"
                + $"<Relationship Id=\"rId1\" Type=\"{NsQuanHe}/officeDocument\" Target=\"xl/workbook.xml\"/>"
                + "</Relationships>");
            GhiPhan(zip, "xl/workbook.xml",
                $"<workbook xmlns=\"{NsBang}\" xmlns:r=\"{NsQuanHe}\"><sheets>"
                + $"<sheet name=\"{System.Security.SecurityElement.Escape(tenSheet)}\" sheetId=\"1\" r:id=\"rId1\"/>"
                + "</sheets></workbook>");
            GhiPhan(zip, "xl/_rels/workbook.xml.rels",
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">"
                + $"<Relationship Id=\"rId1\" Type=\"{NsQuanHe}/worksheet\" Target=\"worksheets/sheet1.xml\"/>"
                + "</Relationships>");
            GhiSheet(zip, dong);
        }

        ket.Position = 0;
        return ket;
    }

    private static void GhiPhan(ZipArchive zip, string ten, string noiDung)
    {
        using var luong = zip.CreateEntry(ten).Open();
        var byteNoiDung = Encoding.UTF8.GetBytes(DauXml + noiDung);
        luong.Write(byteNoiDung, 0, byteNoiDung.Length);
    }

    private static void GhiSheet(ZipArchive zip, IEnumerable<IReadOnlyList<object?>> dong)
    {
        using var luong = zip.CreateEntry("xl/worksheets/sheet1.xml").Open();
        using var xml = XmlWriter.Create(luong, new XmlWriterSettings { Encoding = new UTF8Encoding(false) });

        xml.WriteStartElement("worksheet", NsBang);
        xml.WriteStartElement("sheetData", NsBang);

        var soDong = 0;

        foreach (var o in dong)
        {
            if (++soDong > SoDongToiDa)
            {
                throw new InvalidOperationException($"Quá {SoDongToiDa} dòng của một sheet XLSX; thu hẹp bộ lọc.");
            }

            var chiSoDong = soDong.ToString(CultureInfo.InvariantCulture);
            xml.WriteStartElement("row", NsBang);
            xml.WriteAttributeString("r", chiSoDong);

            for (var cot = 0; cot < o.Count; cot++)
            {
                if (o[cot] is { } giaTri)
                {
                    GhiO(xml, TenCot(cot) + chiSoDong, giaTri);
                }
            }

            xml.WriteEndElement();
        }

        xml.WriteEndElement();
        xml.WriteEndElement();
    }

    private static void GhiO(XmlWriter xml, string viTri, object giaTri)
    {
        xml.WriteStartElement("c", NsBang);
        xml.WriteAttributeString("r", viTri);

        switch (giaTri)
        {
            case string chuoi:
                xml.WriteAttributeString("t", "inlineStr");
                xml.WriteStartElement("is", NsBang);
                xml.WriteStartElement("t", NsBang);
                xml.WriteAttributeString("xml", "space", null, "preserve");
                xml.WriteString(LamSach(chuoi));
                xml.WriteEndElement();
                xml.WriteEndElement();
                break;

            case int or long or decimal:
                xml.WriteElementString("v", NsBang, Convert.ToString(giaTri, CultureInfo.InvariantCulture));
                break;

            default:
                throw new ArgumentException($"Ô {viTri} có kiểu không ghi được: {giaTri.GetType().Name}.", nameof(giaTri));
        }

        xml.WriteEndElement();
    }

    private static string TenCot(int chiSo)
    {
        var ten = string.Empty;

        for (var n = chiSo; n >= 0; n = (n / 26) - 1)
        {
            ten = (char)('A' + (n % 26)) + ten;
        }

        return ten;
    }

    /// <summary>Ký tự XML cấm làm hỏng cả tệp nên bị thay; `_xHHHH_` được thoát để Excel không đọc thành ký tự khác.</summary>
    private static string LamSach(string chuoi)
    {
        var sach = new StringBuilder(chuoi.Length);

        foreach (var ky in chuoi.EnumerateRunes())
        {
            var hopLe = ky.Value is 0x9 or 0xA or 0xD || (ky.Value >= 0x20 && ky.Value is not (0xFFFE or 0xFFFF));
            var chu = hopLe ? ky.ToString() : "\uFFFD";

            if (sach.Length + chu.Length > SoKyTuToiDaMotO)
            {
                break;
            }

            sach.Append(chu);
        }

        return MaThoatCuaExcel().Replace(sach.ToString(), "_x005F_");
    }

    [GeneratedRegex("_(?=x[0-9A-Fa-f]{4}_)")]
    private static partial Regex MaThoatCuaExcel();
}
