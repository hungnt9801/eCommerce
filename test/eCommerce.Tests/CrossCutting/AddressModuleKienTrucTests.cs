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

    /// <summary>
    /// `TC-27` · `BR-15` — `.csproj` của module `Address` **không** tham chiếu `src/` ngoài allowlist
    /// `src/eCommerce.Domain.Shared` (đã có ở `eCommerce.Address.Application.csproj`); module khác chỉ tham chiếu
    /// `eCommerce.Address.Application.Contracts` (kiểm ở phía bên gọi — `HaTang`/kiến trúc chung).
    /// </summary>
    [Fact]
    public void TC27_BR015_csproj_Address_khong_tham_chieu_src_ngoai_allowlist_Domain_Shared()
    {
        var goc = Path.GetFullPath(Path.Combine(ThuMucModule(), "..", ".."));
        var thuMucSrc = Path.Combine(goc, "src") + Path.DirectorySeparatorChar;
        var allowlist = Path.GetFullPath(Path.Combine(goc, "src", "eCommerce.Domain.Shared", "eCommerce.Domain.Shared.csproj"));

        var csproj = Tep("*.csproj");
        // Đối chứng: đúng 4 csproj của module (không thì phép quét rỗng vô nghĩa).
        Assert.Equal(4, csproj.Count);

        var thamChieuSrc = csproj
            .SelectMany(p => Regex.Matches(File.ReadAllText(p), "ProjectReference Include=\"([^\"]+)\"")
                .Select(m => (Csproj: Path.GetFileName(p),
                    Dich: Path.GetFullPath(Path.Combine(Path.GetDirectoryName(p)!, m.Groups[1].Value.Replace('\\', '/'))))))
            .Where(x => x.Dich.StartsWith(thuMucSrc, StringComparison.OrdinalIgnoreCase))
            .ToList();

        // Đối chứng: phép quét thấy đúng tham chiếu allowlist đang có (nếu mất thì test này không còn bắt gì).
        Assert.Contains(thamChieuSrc, x => x.Csproj == "eCommerce.Address.Application.csproj"
            && string.Equals(x.Dich, allowlist, StringComparison.OrdinalIgnoreCase));

        Assert.All(thamChieuSrc, x => Assert.Equal(allowlist, x.Dich, ignoreCase: true));
        Assert.Equal(["eCommerce.Address.Application.csproj"], thamChieuSrc.Select(x => x.Csproj).Distinct().ToArray());
    }

    /// <summary>`TC-27` · `BR-15` · `D-455` — mã `Address` **0** token `MessagingErrorCodes` (mã `Messaging:0001/0002` do guard trả).</summary>
    [Fact]
    public void TC27_BR015_ma_Address_khong_co_token_MessagingErrorCodes()
    {
        var cs = Tep("*.cs");
        Assert.NotEmpty(cs);

        var viPham = cs
            .Where(p => File.ReadAllText(p).Contains("MessagingErrorCodes", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.True(viPham.Count == 0, "Mã Address có token MessagingErrorCodes ở: " + string.Join(", ", viPham));
    }
}
