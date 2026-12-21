using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `WP-54` — bảo vệ việc chia shard integration (`D-592` (1), `R-WP54-02` = `BR-02`, `TC-WP54-03`/`04`/`05`). Không cần Docker.
/// <para>
/// Quy tắc (khai ĐỘC LẬP ở đây, `ShardTheoQuyTac`): `loyalty-host` → G2, `wp53` → G3, mọi thứ khác → G1 (phần bù).
/// Bộ lọc KHÔNG chép tay: gọi đúng `Chay-IntegrationShard` của `tools/shard-integration.ps1` (hàm mà bước [4] của cổng gọi)
/// rồi áp ba bộ lọc nó sinh ra lên từng ca của assembly này ⇒ script lệch quy tắc thì ca đỏ.
/// Chỉ thay ba chỗ chạm `dotnet` (đếm `--list-tests`, chạy shard) bằng hàm giả.
/// </para>
/// <para>
/// Lớp không `[Collection]` (arch `WP-54` §1.3 điểm 2): chọn **danh sách miễn đích danh**, không gắn collection. Lý do: đó là ca
/// hàm thuần không cần Docker; gắn `wp53` sẽ kéo fixture container và dồn thêm vào shard găng G3, gắn tên mới thì phải mở rộng
/// tập collection đã biết. Lớp mới không `[Collection]` mà chưa được khai miễn ⇒ đỏ.
/// </para>
/// </summary>
public class ShardBaoPhuTests
{
    private static readonly string[] CollectionDaBiet = ["postgres", "loyalty-host", "loyalty-http", "chuanhoa", "anhxa", "wp53"];

    private static readonly string[] LopMienCollection = [nameof(Wp53LaMoiTruongPhatTrienTests), nameof(ShardBaoPhuTests)];

    private static readonly Lazy<IReadOnlyDictionary<string, string>> BoLocCuaCong = new(SinhBoLoc);

    private static string ShardTheoQuyTac(string? collection) => collection switch
    {
        "loyalty-host" => "G2",
        "wp53" => "G3",
        _ => "G1",
    };

    [Fact]
    public void TC_WP54_03_moi_lop_test_thuoc_collection_da_biet_hoac_duoc_mien_dich_danh()
    {
        var lop = LopTest().Select(t => (t.Name, Collection: CollectionCua(t))).ToList();

        Assert.Empty(LoiCollection(lop));

        // Danh sách miễn không được mục: mỗi tên phải còn là lớp test và thật sự không có collection.
        Assert.All(LopMienCollection, ten => Assert.Contains((ten, (string?)null), lop));
    }

    [Fact]
    public void TC_WP54_05_collection_la_hoac_lop_thieu_collection_chua_khai_mien_bi_bao_loi()
    {
        var loi = LoiCollection(
        [
            ("LopLa", "khong-co-trong-quy-tac"),
            ("LopSaiHoaThuong", "Loyalty-Host"),
            ("LopThieu", null),
            ("LopDung", "postgres"),
            (nameof(Wp53LaMoiTruongPhatTrienTests), null),
        ]);

        Assert.Equal(3, loi.Count);
        Assert.Contains(loi, l => l.StartsWith("LopLa:", StringComparison.Ordinal));
        Assert.Contains(loi, l => l.StartsWith("LopSaiHoaThuong:", StringComparison.Ordinal));
        Assert.Contains(loi, l => l.StartsWith("LopThieu:", StringComparison.Ordinal));
    }

    [Fact]
    public void TC_WP54_04_moi_ca_thuoc_dung_mot_shard_theo_bo_loc_that_cua_cong()
    {
        var boLoc = BoLocCuaCong.Value;
        Assert.Equal(["G1", "G2", "G3"], boLoc.Keys.Order(StringComparer.Ordinal));

        var lech = new List<string>();
        var shardDaThay = new HashSet<string>(StringComparer.Ordinal);

        foreach (var lop in LopTest())
        {
            var mongDoi = ShardTheoQuyTac(CollectionCua(lop));
            shardDaThay.Add(mongDoi);

            foreach (var ca in CaCua(lop))
            {
                var fqn = $"{lop.FullName}.{ca.Name}";
                var thuc = boLoc.Where(b => Khop(b.Value, fqn)).Select(b => b.Key).Order(StringComparer.Ordinal).ToList();

                if (thuc.Count != 1 || thuc[0] != mongDoi)
                {
                    lech.Add($"{fqn}: quy tắc = {mongDoi}, bộ lọc của cổng = [{string.Join(",", thuc)}]");
                }
            }
        }

        Assert.True(lech.Count == 0, $"{lech.Count} ca lệch shard:\n{string.Join("\n", lech.Take(20))}");
        Assert.Equal(["G1", "G2", "G3"], shardDaThay.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void TC_WP54_04_lop_moi_chua_co_trong_nguon_chi_roi_vao_G1()
    {
        var fqn = $"{typeof(ShardBaoPhuTests).Namespace}.LopMoiChuaCoTrongNguonTests.Ca";

        var thuc = BoLocCuaCong.Value.Where(b => Khop(b.Value, fqn)).Select(b => b.Key).ToList();

        Assert.Equal(["G1"], thuc);
    }

    // ── Lớp/ca của assembly ────────────────────────────────────────────────────────────────────

    private static IEnumerable<MethodInfo> CaCua(Type lop) =>
        lop.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(m => m.GetCustomAttributes(typeof(FactAttribute), inherit: true).Length > 0);

    private static List<Type> LopTest() =>
        typeof(ShardBaoPhuTests).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && CaCua(t).Any())
            .ToList();

    /// <summary>Tên collection như xUnit thấy (kể cả kế thừa từ lớp cha); không có ⇒ <c>null</c>.</summary>
    private static string? CollectionCua(Type lop)
    {
        for (var t = lop; t is not null; t = t.BaseType)
        {
            var khai = t.GetCustomAttributesData().FirstOrDefault(a => a.AttributeType == typeof(CollectionAttribute));
            if (khai is not null)
            {
                return (string?)khai.ConstructorArguments[0].Value;
            }
        }

        return null;
    }

    private static List<string> LoiCollection(IEnumerable<(string Lop, string? Collection)> lop) =>
        lop.Where(l => l.Collection is null
                ? !LopMienCollection.Contains(l.Lop, StringComparer.Ordinal)
                : !CollectionDaBiet.Contains(l.Collection, StringComparer.Ordinal))
            .Select(l => $"{l.Lop}: collection '{l.Collection ?? "(không có)"}' chưa có trong quy tắc chia shard")
            .ToList();

    // ── Bộ lọc ─────────────────────────────────────────────────────────────────────────────────

    /// <summary>Đúng phần ngữ pháp `--filter` mà cổng sinh: `FullyQualifiedName~X` / `!~X`, nối toàn `|` hoặc toàn `&amp;`.</summary>
    private static bool Khop(string boLoc, string fqn)
    {
        var laVa = boLoc.Contains('&');
        Assert.False(laVa && boLoc.Contains('|'), "Bộ lọc trộn `|` và `&` — bộ đánh giá không hỗ trợ: " + boLoc);

        var ketQua = boLoc.Split(laVa ? '&' : '|').Select(dieuKien =>
        {
            var m = Regex.Match(dieuKien, @"^FullyQualifiedName(?<phu>!?)~(?<gt>[A-Za-z0-9_.+]+)$");
            Assert.True(m.Success, "Điều kiện lọc ngoài ngữ pháp bộ đánh giá hỗ trợ: " + dieuKien);
            var chua = fqn.Contains(m.Groups["gt"].Value, StringComparison.OrdinalIgnoreCase);
            return m.Groups["phu"].Value == "!" ? !chua : chua;
        }).ToList();

        return laVa ? ketQua.All(k => k) : ketQua.Any(k => k);
    }

    private const string KichBanLayBoLoc = """
        param([string]$Goc, [string]$ThuMucLog)
        $ErrorActionPreference = 'Stop'
        . (Join-Path $Goc 'tools/shard-integration.ps1')

        function Gia-Dotnet { }
        function Dem-SoCaListTests { param([string]$DuongLog) if ($DuongLog -like '*-N0.log') { 3 } else { 1 } }
        function Chay-CacShard {
            param([object[]]$Shards, [string]$Tep, [string[]]$ThamSoCoSo, [string]$ThuMucLog, [int]$SoSongSong)
            @($Shards | ForEach-Object {
                [pscustomobject]@{ Ten = $_.Ten; Filter = $_.Filter; Ma = 0; Log = ''; NoiDung = 'Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1' }
            })
        }

        $r = Chay-IntegrationShard -Tep 'Gia-Dotnet' -ThamSoCoSo @('test') `
            -ThuMucNguon (Join-Path $Goc 'test/eCommerce.IntegrationTests') `
            -ThuMucLog $ThuMucLog -LogGop (Join-Path $ThuMucLog 'integration.log') -SoSongSong 3 -Nguong 1

        $kq = [ordered]@{}
        foreach ($s in $r.Shards) { $kq[$s.Ten] = $s.Filter }
        $kq | ConvertTo-Json -Compress
        """;

    private static IReadOnlyDictionary<string, string> SinhBoLoc()
    {
        var thuMuc = Directory.CreateTempSubdirectory("wp54-shard-").FullName;
        try
        {
            var kichBan = Path.Combine(thuMuc, "lay-bo-loc.ps1");
            File.WriteAllText(kichBan, KichBanLayBoLoc);

            var psi = new ProcessStartInfo("pwsh")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
                UseShellExecute = false,
            };
            foreach (var a in new[] { "-NoProfile", "-NonInteractive", "-File", kichBan, "-Goc", Wp53MoiTruongFixture.GocRepo(), "-ThuMucLog", thuMuc })
            {
                psi.ArgumentList.Add(a);
            }

            using var tienTrinh = Process.Start(psi)!;
            var stdout = tienTrinh.StandardOutput.ReadToEndAsync();
            var stderr = tienTrinh.StandardError.ReadToEndAsync();
            if (!tienTrinh.WaitForExit(TimeSpan.FromMinutes(2)))
            {
                tienTrinh.Kill(entireProcessTree: true);
                throw new TimeoutException("pwsh lấy bộ lọc shard không kết thúc trong 2 phút.");
            }

            Assert.True(tienTrinh.ExitCode == 0, $"pwsh exit {tienTrinh.ExitCode}:\n{stderr.Result}\n{stdout.Result}");

            return JsonSerializer.Deserialize<Dictionary<string, string>>(stdout.Result.Trim())!;
        }
        finally
        {
            Directory.Delete(thuMuc, recursive: true);
        }
    }
}
