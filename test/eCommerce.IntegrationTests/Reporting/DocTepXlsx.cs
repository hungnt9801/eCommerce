using System.IO.Compression;
using System.Xml.Linq;

namespace eCommerce.IntegrationTests;

/// <summary>Đọc lại tệp XLSX của `REP-003` (một sheet). Tệp có phần tử công thức nào cũng là hỏng.</summary>
internal sealed class DocTepXlsx
{
    private readonly List<Dictionary<string, (bool LaChu, string GiaTri)>> _dong;

    public DocTepXlsx(byte[] noiDung)
    {
        using var zip = new ZipArchive(new MemoryStream(noiDung), ZipArchiveMode.Read);
        using var luong = zip.GetEntry("xl/worksheets/sheet1.xml")!.Open();
        var xml = XDocument.Load(luong);
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        Assert.Empty(xml.Descendants(ns + "f"));

        _dong = xml.Descendants(ns + "row").Select(r => r.Elements(ns + "c").ToDictionary(
            c => new string(c.Attribute("r")!.Value.TakeWhile(char.IsLetter).ToArray()),
            c => ((string?)c.Attribute("t") == "inlineStr", c.Value))).ToList();

        var dau = _dong.FindIndex(d => d.Values.Any(x => x.GiaTri == "Ghi chú"));
        Assert.True(dau >= 0, "Tệp không có dòng tiêu đề bảng.");
        var cot = _dong[dau].ToDictionary(x => x.Key, x => x.Value.GiaTri);

        TieuDe = _dong[dau].Values.Select(x => x.GiaTri).ToList();
        // Ô dữ liệu nằm ngoài mọi cột có tiêu đề sẽ ném `KeyNotFoundException` ở đây.
        Bang = _dong.Skip(dau + 1).Select(d => d.ToDictionary(x => cot[x.Key], x => x.Value)).ToList();
    }

    /// <summary>Tên cột theo thứ tự trong tệp.</summary>
    public List<string> TieuDe { get; }

    /// <summary>Các dòng của bảng, khoá là tên cột; ô bỏ trống thì vắng khoá.</summary>
    public List<Dictionary<string, (bool LaChu, string GiaTri)>> Bang { get; }

    /// <summary>Giá trị mọi ô của tệp, kể cả phần đầu.</summary>
    public IEnumerable<string> MoiO => _dong.SelectMany(x => x.Values).Select(x => x.GiaTri);

    public static decimal So((bool LaChu, string GiaTri) o)
    {
        Assert.False(o.LaChu, $"Ô số đang là chữ: {o.GiaTri}");
        return decimal.Parse(o.GiaTri, System.Globalization.CultureInfo.InvariantCulture);
    }
}
