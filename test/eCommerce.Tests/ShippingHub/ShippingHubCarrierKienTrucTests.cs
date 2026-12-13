using System.Reflection;
using System.Text.RegularExpressions;
using eCommerce.ShippingHub.Carriers;
using eCommerce.ShippingHub.Carriers.Ghn;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-001` lát `W20-2e` (phiên `N238`, vai `qa`) — kiến trúc cổng adapter: B2/B3 (`SHP-001-arch` §2), BR-011 (tên trường GHN chỉ ở MỘT lớp, 0 URL thật), BR-015, S6 (GHN không cài lookup).
/// Bổ sung cho <c>ShippingHubModuleKienTrucTests</c> (lát `2c`): các ca ở đó vẫn chạy cùng bộ.
/// </summary>
public class ShippingHubCarrierKienTrucTests
{
    private static string GocRepo()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null)
        {
            if (File.Exists(Path.Combine(d.FullName, "eCommerce.slnx")))
                return d.FullName;
            d = d.Parent;
        }

        throw new DirectoryNotFoundException("KHÔNG TÌM THẤY `eCommerce.slnx` ⇒ phép kiểm VÔ NGHĨA.");
    }

    private static string Mod(params string[] phan) => Path.Combine(new[] { GocRepo(), "modules", "ShippingHub" }.Concat(phan).ToArray());

    private static IEnumerable<string> TepCs(string thuMuc)
        => Directory.GetFiles(thuMuc, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

    /// <summary>Dòng mã — bỏ dòng chú thích `//`, `///`.</summary>
    private static IEnumerable<string> DongMa(string tep)
        => File.ReadAllLines(tep).Where(l => !l.TrimStart().StartsWith("//", StringComparison.Ordinal));

    // ═════════════════════════ B2/B3 ═════════════════════════

    [Fact]
    public void B3_ShippingHub_Domain_0_tham_chieu_Microsoft_Extensions_Http_va_Application_ca_csproj_lan_assembly()
    {
        var csproj = File.ReadAllText(Mod("eCommerce.ShippingHub.Domain", "eCommerce.ShippingHub.Domain.csproj"));
        Assert.DoesNotContain("Microsoft.Extensions.Http", csproj, StringComparison.Ordinal);
        Assert.DoesNotContain("eCommerce.ShippingHub.Application", csproj, StringComparison.Ordinal);

        var tham = typeof(ShippingHubDomainModule).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToList();
        Assert.NotEmpty(tham); // điểm đo có tồn tại
        Assert.DoesNotContain(tham, n => n.StartsWith("Microsoft.Extensions.Http", StringComparison.Ordinal));
        Assert.DoesNotContain(tham, n => n.StartsWith("System.Net.Http", StringComparison.Ordinal)); // Domain không có HttpClient/HttpMessage*
        Assert.DoesNotContain(tham, n => n == "eCommerce.ShippingHub.Application");
    }

    [Fact]
    public void B2_ShippingHub_Application_chi_dung_kieu_Messaging_trong_namespace_Idempotency__D515_1()
    {
        // D-515 (1): Application ĐƯỢC tham chiếu `eCommerce.Messaging.Domain`, nhưng kiểu Messaging dùng ⊆ namespace `eCommerce.Messaging.Idempotency`.
        var csproj = File.ReadAllText(Mod("eCommerce.ShippingHub.Application", "eCommerce.ShippingHub.Application.csproj"));
        var thamChieu = Regex.Matches(csproj, "ProjectReference\\s+Include=\"([^\"]+)\"").Select(m => m.Groups[1].Value).ToList();
        Assert.NotEmpty(thamChieu); // điểm đo có tồn tại
        var messaging = thamChieu.Where(r => r.Contains("Messaging", StringComparison.Ordinal)).ToList();
        Assert.Single(messaging); // đúng một ProjectReference Messaging...
        Assert.Contains("eCommerce.Messaging.Domain.csproj", messaging[0], StringComparison.Ordinal); // ...và là Domain (không Application/EFCore/Contracts)

        var thamAsm = typeof(ShippingHubApplicationModule).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToList();
        Assert.Contains("eCommerce.ShippingHub.Domain", thamAsm); // không rỗng
        Assert.DoesNotContain(thamAsm, n => n.StartsWith("eCommerce.Messaging", StringComparison.Ordinal) && n != "eCommerce.Messaging.Domain");

        var kieuMessaging = ShippingHubModuleKienTrucTests.KieuNgoaiDuocDung(typeof(ShippingHubApplicationModule).Assembly)
            .Where(k => k.Assembly.StartsWith("eCommerce.Messaging", StringComparison.Ordinal)).ToList();
        Assert.NotEmpty(kieuMessaging); // điểm đo: lát 2f thật sự dùng IIdempotencyGuard
        Assert.All(kieuMessaging, k => Assert.Equal("eCommerce.Messaging.Idempotency", k.Namespace));
    }

    [Fact]
    public void B2_Application_Carriers_khong_goi_Thread_Sleep__backoff_dung_TimeProvider()
    {
        var tep = TepCs(Mod("eCommerce.ShippingHub.Application", "Carriers")).ToList();
        Assert.True(tep.Count >= 2, "quét rỗng: phải thấy ≥ 2 tệp trong Application/Carriers");

        var vp = tep.SelectMany(f => DongMa(f).Where(l => l.Contains("Thread.Sleep", StringComparison.Ordinal)).Select(l => $"{Path.GetFileName(f)}: {l.Trim()}")).ToList();
        Assert.True(vp.Count == 0, "Thread.Sleep bị cấm trong adapter (khó test, chặn luồng):\n  " + string.Join("\n  ", vp));
    }

    // ═════════════════════════ BR-011 / BR-015: 0 URL thật ═════════════════════════

    private static readonly Regex Url = new(@"https?://[^\s""'<>)]+", RegexOptions.CultureInvariant);

    [Fact]
    public void BR011_BR015_Application_Carriers_khong_co_URL_http_https_that_trong_ma__chi_cho_phep_ten_mien_invalid()
    {
        var tep = TepCs(Mod("eCommerce.ShippingHub.Application", "Carriers")).ToList();
        Assert.True(tep.Count >= 2);

        var vp = new List<string>();
        foreach (var f in tep)
        {
            foreach (var l in DongMa(f))
            {
                foreach (Match m in Url.Matches(l))
                {
                    var host = new Uri(m.Value, UriKind.RelativeOrAbsolute).IsAbsoluteUri ? new Uri(m.Value).Host : m.Value;
                    if (!host.EndsWith(".invalid", StringComparison.Ordinal))
                        vp.Add($"{Path.GetFileName(f)}: {m.Value}");
                }
            }
        }

        Assert.True(vp.Count == 0, "URL thật trong mã adapter (BR-011/BR-015):\n  " + string.Join("\n  ", vp));
    }

    [Fact]
    public void BR011_ShippingHub_modules_0_URL_http_https_trong_ma_san_pham_ngoai_Carriers_va_options()
    {
        var vp = new List<string>();
        foreach (var f in TepCs(Mod()))
        {
            foreach (var l in DongMa(f).Where(l => Url.IsMatch(l)))
                vp.Add($"{Path.GetRelativePath(GocRepo(), f)}: {l.Trim()}");
        }

        Assert.True(vp.Count == 0, "URL trong mã ShippingHub (BR-011):\n  " + string.Join("\n  ", vp));
    }

    // ═════════════════════════ BR-011: tên trường GHN chỉ ở GhnPayloadMapper ═════════════════════════

    private static readonly string[] TenTruongGhn =
    {
        "client_order_code", "to_ward_code", "to_district_id", "from_district_id", "from_ward_code", "service_id", "order_codes", "payment_type_id",
        "required_note", "cod_amount", "insurance_value", "to_phone", "to_address", "from_phone", "order_code", "total_fee", "expected_delivery_time",
        "\"Token\"", "\"ShopId\"",
    };

    [Fact]
    public void BR011_Ten_truong_va_header_GHN_chi_xuat_hien_trong_GhnPayloadMapper_cs()
    {
        var mapper = Mod("eCommerce.ShippingHub.Application", "Carriers", "Ghn", "GhnPayloadMapper.cs");
        var maMapper = string.Join("\n", DongMa(mapper));

        // điểm đo có tồn tại: mapper PHẢI chứa ≥ 15 tên (nếu không, quét ngoài mapper xanh vô nghĩa)
        Assert.True(TenTruongGhn.Count(t => maMapper.Contains(t, StringComparison.Ordinal)) >= 15, "GhnPayloadMapper.cs không chứa đủ tên trường GHN — danh sách quét lỗi thời");

        var vp = new List<string>();
        foreach (var f in TepCs(Mod()).Where(f => !string.Equals(Path.GetFullPath(f), Path.GetFullPath(mapper), StringComparison.OrdinalIgnoreCase)))
        {
            foreach (var l in DongMa(f))
            {
                foreach (var t in TenTruongGhn.Where(t => l.Contains(t, StringComparison.Ordinal)))
                    vp.Add($"{Path.GetRelativePath(GocRepo(), f)}: `{t}` trong `{l.Trim()}`");
            }
        }

        Assert.True(vp.Count == 0, "tên trường GHN lọt ra ngoài GhnPayloadMapper (BR-011, arch §3.4):\n  " + string.Join("\n  ", vp));
    }

    // ═════════════════════════ S6: GHN không cài lookup ═════════════════════════

    [Fact]
    public void S6_GhnCarrierProvider_khong_cai_IShippingCarrierLookup__IL_va_nguon()
    {
        Assert.DoesNotContain(typeof(GhnCarrierProvider).GetInterfaces(), i => i == typeof(IShippingCarrierLookup));
        Assert.Contains(typeof(GhnCarrierProvider).GetInterfaces(), i => i == typeof(IShippingCarrierProvider));

        var ma = string.Join("\n", DongMa(Mod("eCommerce.ShippingHub.Application", "Carriers", "Ghn", "GhnCarrierProvider.cs")));
        Assert.DoesNotContain("IShippingCarrierLookup", ma, StringComparison.Ordinal);
        Assert.DoesNotContain("LookupByClientOrderCodeAsync", ma, StringComparison.Ordinal);
    }

    [Fact]
    public void S6_Giao_dien_cong_adapter_giu_dung_chu_ky_B6__4_thanh_vien_va_Lookup_la_interface_rieng()
    {
        var thanhVien = typeof(IShippingCarrierProvider).GetMembers(BindingFlags.Public | BindingFlags.Instance).Select(m => m.Name).OrderBy(x => x, StringComparer.Ordinal).ToArray();

        Assert.Equal(new[] { "CancelShipmentAsync", "CreateShipmentAsync", "GetFeeAsync", "SupportedAddressModel", "get_ProviderCode", "get_SupportedAddressModel", "ProviderCode" }.OrderBy(x => x, StringComparer.Ordinal), thanhVien);
        Assert.False(typeof(IShippingCarrierProvider).IsAssignableFrom(typeof(IShippingCarrierLookup)));
        Assert.False(typeof(IShippingCarrierLookup).IsAssignableFrom(typeof(IShippingCarrierProvider)));
    }
}
