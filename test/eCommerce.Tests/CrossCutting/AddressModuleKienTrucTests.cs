using System.Text.RegularExpressions;

namespace eCommerce.Tests.CrossCutting;

/// <summary>
/// **Ranh giới B2 của module `Address`** (`D-455` ⑥): ngoại lệ tham chiếu Messaging chỉ mở **đúng một**
/// namespace `eCommerce.Messaging.Idempotency`, **chỉ** ở `Address.Application`.
/// </summary>
public class AddressModuleKienTrucTests
{
    private static string ThuMucModule()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
        {
            if (File.Exists(Path.Combine(d.FullName, "eCommerce.slnx")))
            {
                return Path.Combine(d.FullName, "modules", "Address");
            }
        }

        throw new DirectoryNotFoundException("Không tìm thấy `eCommerce.slnx` — phép kiểm vô nghĩa.");
    }

    private static List<string> Tep(string mau)
    {
        var sep = Path.DirectorySeparatorChar;

        return Directory.EnumerateFiles(ThuMucModule(), mau, SearchOption.AllDirectories)
            .Where(p => !p.Contains($"{sep}bin{sep}") && !p.Contains($"{sep}obj{sep}"))
            .ToList();
    }

    [Fact]
    public void RanhGioi__Address_chi_Application_dung_Messaging_Idempotency()
    {
        var cs = Tep("*.cs");
        Assert.NotEmpty(cs);

        var dung = cs
            .SelectMany(p => Regex.Matches(File.ReadAllText(p), @"eCommerce\.Messaging\.(\w+)")
                .Select(m => (Tep: p, Namespace: "eCommerce.Messaging." + m.Groups[1].Value)))
            .ToList();

        // Đối chứng: phép quét thật sự thấy lời `using` đang có (không thì mọi khẳng định dưới là rỗng).
        Assert.NotEmpty(dung);
        Assert.All(dung, x => Assert.Equal("eCommerce.Messaging.Idempotency", x.Namespace));
        Assert.All(dung, x => Assert.Contains(
            $"{Path.DirectorySeparatorChar}eCommerce.Address.Application{Path.DirectorySeparatorChar}", x.Tep));

        var thamChieu = Tep("*.csproj")
            .SelectMany(p => Regex.Matches(File.ReadAllText(p), "ProjectReference Include=\"([^\"]+)\"")
                .Select(m => (Csproj: Path.GetFileName(p), Dich: Path.GetFileName(m.Groups[1].Value.Replace('\\', '/')))))
            .Where(x => x.Dich.Contains("Messaging", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.Equal(
            [("eCommerce.Address.Application.csproj", "eCommerce.Messaging.Domain.csproj")],
            thamChieu);
    }
}
