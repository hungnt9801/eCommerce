using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// 🚨 **KIẾN TRÚC MODULE `ShippingHub`** (`SHP-001` lát `W20-2c`, phiên `N237`, vai `qa`) — khoá ranh giới B1/B2/B3/B7 của `SHP-001-arch` §2 bằng test
/// (khuôn `SalesModuleKienTrucTests`, `D-490` (2)(ii) cho Loyalty, `D-515` (3) cho 5 project).
///
/// 🔑 **B2 đo theo KIỂU DÙNG, không theo `.csproj`**: `Sales.Application.Contracts` có `ProjectReference` tới `Sales.Domain` ⇒ assembly `Sales.Domain` có mặt dù
/// ShippingHub không tham chiếu trực tiếp (bắc cầu, `D-514` (3)) ⇒ quét `.csproj` KHÔNG đủ. Test đọc **bảng `TypeRef` của metadata IL** của 5 assembly
/// `eCommerce.ShippingHub.*` — bảng này liệt kê MỌI kiểu ngoài assembly mà mã dùng (chữ ký, trường, thuộc tính, kiểu cục bộ trong thân hàm, attribute, kế thừa),
/// mạnh hơn reflection trên chữ ký công khai (không thấy biến cục bộ).
/// 📌 Hôm nay (W20-2c) các assembly chỉ có khung + entity + enum ⇒ **0** kiểu `eCommerce.*` ngoài module/Kernel; các ngoại lệ có chủ của §2 (Messaging.Idempotency,
/// 4 kiểu Sales, Address cửa mã + `IAddressDirectory`, `eCommerce.Domain.Shared`) đã nằm sẵn trong danh sách cho lát `W20-2e`/`2f` — thêm kiểu/namespace ngoài danh sách
/// ⇒ test đỏ ⇒ phải có dòng `D-xx` mới (§2 B2).
/// </summary>
public class ShippingHubModuleKienTrucTests
{
    // ── hạ tầng ──────────────────────────────────────────────────────────────

    private static string GocRepo()
    {
        var thuMuc = new DirectoryInfo(AppContext.BaseDirectory);
        while (thuMuc is not null)
        {
            if (File.Exists(Path.Combine(thuMuc.FullName, "eCommerce.slnx"))) return thuMuc.FullName;
            thuMuc = thuMuc.Parent;
        }
        throw new DirectoryNotFoundException("KHÔNG TÌM THẤY `eCommerce.slnx` ⇒ phép kiểm VÔ NGHĨA.");
    }

    internal static readonly Assembly[] NamAssembly =
    {
        typeof(ShippingHubDomainSharedModule).Assembly,
        typeof(ShippingHubDomainModule).Assembly,
        typeof(Contracts.ShippingHubApplicationContractsModule).Assembly,
        typeof(ShippingHubApplicationModule).Assembly,
        typeof(EntityFrameworkCore.ShippingHubEntityFrameworkCoreModule).Assembly,
    };

    private static readonly string[] NamTenProject =
    {
        "eCommerce.ShippingHub.Domain.Shared", "eCommerce.ShippingHub.Domain", "eCommerce.ShippingHub.Application.Contracts",
        "eCommerce.ShippingHub.Application", "eCommerce.ShippingHub.EntityFrameworkCore",
    };

    private static string TenAssembly(Assembly a) => a.GetName().Name!;

    private static List<string> ProjectReferences(string tepCsproj)
        => Regex.Matches(File.ReadAllText(tepCsproj), "ProjectReference\\s+Include=\"([^\"]+)\"")
            .Select(m => Path.GetFileNameWithoutExtension(m.Groups[1].Value.Replace('\\', '/').Split('/').Last()))
            .ToList();

    private static string Csproj(string tenProject)
        => Path.Combine(GocRepo(), "modules", "ShippingHub", tenProject, $"{tenProject}.csproj");

    /// <summary>Mọi kiểu NGOÀI assembly mà assembly này dùng (bảng `TypeRef` của IL) — dạng <c>(tenAssembly, namespace, tenKieu)</c>; kiểu lồng được quy về kiểu ngoài cùng.</summary>
    internal static List<(string Assembly, string Namespace, string Ten)> KieuNgoaiDuocDung(Assembly assembly)
    {
        using var stream = File.OpenRead(assembly.Location);
        using var pe = new PEReader(stream);
        var md = pe.GetMetadataReader();
        var ra = new List<(string, string, string)>();

        foreach (var h in md.TypeReferences)
        {
            var goc = md.GetTypeReference(h);
            // kiểu lồng: ResolutionScope là TypeRef khác ⇒ đi lên tới kiểu ngoài cùng để lấy assembly + namespace
            var cur = goc;
            while (cur.ResolutionScope.Kind == HandleKind.TypeReference)
                cur = md.GetTypeReference((TypeReferenceHandle)cur.ResolutionScope);

            if (cur.ResolutionScope.Kind != HandleKind.AssemblyReference)
                continue; // ModuleRef/null — không phải tham chiếu assembly khác

            var asm = md.GetAssemblyReference((AssemblyReferenceHandle)cur.ResolutionScope);
            ra.Add((md.GetString(asm.Name), md.GetString(cur.Namespace), md.GetString(cur.Name)));
        }

        return ra.Distinct().ToList();
    }

    private static IEnumerable<string> TepCs(string thuMuc)
        => Directory.GetFiles(thuMuc, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

    /// <summary>Dòng mã (bỏ dòng chú thích `//`, `///`) — để `IgnoreQueryFilters` trong lời giải thích không làm đỏ giả.</summary>
    private static IEnumerable<string> DongMa(string tep)
        => File.ReadAllLines(tep).Where(l => !l.TrimStart().StartsWith("//", StringComparison.Ordinal));

    // ── khung ────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData("eCommerce.ShippingHub.Domain.Shared")]
    [InlineData("eCommerce.ShippingHub.Domain")]
    [InlineData("eCommerce.ShippingHub.Application.Contracts")]
    [InlineData("eCommerce.ShippingHub.Application")]
    [InlineData("eCommerce.ShippingHub.EntityFrameworkCore")]
    public void D515_Module_ShippingHub_PHAI_co_du_5_project(string ten)
    {
        Assert.True(File.Exists(Csproj(ten)), $"KHÔNG TÌM THẤY project `{ten}`.");
        Assert.Contains($"\"modules/ShippingHub/{ten}/{ten}.csproj\"", File.ReadAllText(Path.Combine(GocRepo(), "eCommerce.slnx")).Replace('\\', '/'));
    }

    [Fact]
    public void D515_Module_ShippingHub_dung_5_project_khong_hon_khong_kem()
    {
        var thuMuc = Path.Combine(GocRepo(), "modules", "ShippingHub");
        var csproj = Directory.GetFiles(thuMuc, "*.csproj", SearchOption.AllDirectories).Select(Path.GetFileNameWithoutExtension).OrderBy(x => x, StringComparer.Ordinal).ToArray();

        Assert.Equal(NamTenProject.OrderBy(x => x, StringComparer.Ordinal), csproj);
    }

    [Fact]
    public void Test_nay_thuc_su_doc_duoc_IL__moi_assembly_ShippingHub_tham_chieu_it_nhat_Abp_hoac_System()
    {
        // 🚨 Chống "test rỗng": nếu đọc TypeRef hỏng (rỗng) thì mọi ca B2 bên dưới XANH vô nghĩa.
        foreach (var a in NamAssembly)
        {
            var kieu = KieuNgoaiDuocDung(a);
            Assert.True(kieu.Count >= 3, $"{TenAssembly(a)}: chỉ đọc được {kieu.Count} TypeRef — cách đọc IL có vẻ SAI.");
            Assert.Contains(kieu, k => k.Assembly is "System.Runtime" or "System.Private.CoreLib" or "netstandard");
        }

        // và EntityFrameworkCore PHẢI thấy kiểu của chính module (Domain) + ABP/EF — kiểm chứng đọc đúng nhiều assembly.
        var ef = KieuNgoaiDuocDung(typeof(EntityFrameworkCore.ShippingHubEntityFrameworkCoreModule).Assembly);
        Assert.Contains(ef, k => k.Assembly == "eCommerce.ShippingHub.Domain");
    }

    // ── B2: kiểu dùng ────────────────────────────────────────────────────────

    /// <summary>
    /// Danh sách ngoại lệ ĐÍCH DANH của §2 B2 (theo assembly): ngoài danh sách ⇒ đỏ. Ngoại lệ chưa được dùng (hôm nay) cũng nằm ở đây — KHÔNG thêm kiểu mới mà không có `D-xx`.
    /// </summary>
    private static bool KieuDuocPhep((string Assembly, string Namespace, string Ten) k)
    {
        // Nội bộ module — chỉ đi theo chiều phụ thuộc đã chốt (kiểm ở ca .csproj), ở đây cho phép mọi assembly eCommerce.ShippingHub.*
        if (k.Assembly.StartsWith("eCommerce.ShippingHub", StringComparison.Ordinal)) return true;

        return k.Assembly switch
        {
            "eCommerce.Kernel" => true,                                                  // shared/eCommerce.Kernel (Money, metric, INotificationEvent)
            "eCommerce.Domain.Shared" => true,                                           // hằng permission (allowlist như Promotions/Loyalty) — D-515
            "eCommerce.Messaging.Domain" => k.Namespace == "eCommerce.Messaging.Idempotency", // D-515 (1): CHỈ namespace Idempotency
            "eCommerce.Sales.Application.Contracts" => k.Namespace == "eCommerce.Sales"
                && k.Ten is "IOrderShippingDirectory" or "OrderShippingSourceDto" or "OrderShippingLineDto" or "OrderDeliverySnapshotDto", // D-514 (3)
            "eCommerce.Address.Application.Contracts" => k.Ten is "ICarrierAddressCodeDirectory" or "IAddressDirectory"
                or "ResolveCarrierAddressCodeByCodeRequest" or "CarrierAddressCodeResultDto" or "DiaChiSnapshotDto" or "TaoDiaChiInput"
                or "CarrierAddressMappingContractDto", // D-110 + DTO trong chữ ký của hai interface; D-523 mục 9 (tiền lệ D-515 (1)/D-514 (3)): đích danh DTO ánh xạ (đích của ResolveCarrierAddressCodeByCodeAsync)
            _ => !k.Assembly.StartsWith("eCommerce.", StringComparison.Ordinal),         // ABP, EF Core, System.*, Microsoft.* ... — không phải module khác
        };
    }

    [Fact]
    public void B2_5_assembly_ShippingHub_KHONG_dung_kieu_cua_assembly_eCommerce_ngoai_danh_sach_ngoai_le()
    {
        var viPham = NamAssembly
            .SelectMany(a => KieuNgoaiDuocDung(a).Where(k => !KieuDuocPhep(k)).Select(k => $"{TenAssembly(a)} dùng {k.Assembly}: {k.Namespace}.{k.Ten}"))
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToList();

        Assert.True(viPham.Count == 0, "ShippingHub dùng kiểu ngoài danh sách ngoại lệ B2 (cần dòng D-xx mới):\n  " + string.Join("\n  ", viPham));
    }

    /// <summary>`Sales.Domain`/`Sales.Application`/`Address.Domain`/`Address.Application`/`Catalog.*`/`Orders` — KHÔNG kiểu nào, kể cả khi bắc cầu có mặt (D-514 (3)).</summary>
    [Fact]
    public void B2_khong_dung_kieu_Sales_Domain_Sales_Application_Address_Domain_Address_Application_Catalog_Orders()
    {
        var cam = new[]
        {
            "eCommerce.Sales.Domain", "eCommerce.Sales.Application", "eCommerce.Sales.EntityFrameworkCore",
            "eCommerce.Address.Domain", "eCommerce.Address.Application", "eCommerce.Address.EntityFrameworkCore",
            "eCommerce.Catalog.Domain", "eCommerce.Catalog.Application", "eCommerce.Catalog.EntityFrameworkCore",
            "eCommerce.Domain", "eCommerce.Application", "eCommerce.HttpApi", "eCommerce.HttpApi.Host", "eCommerce.EntityFrameworkCore",
        };

        var viPham = NamAssembly.SelectMany(a => KieuNgoaiDuocDung(a).Where(k => cam.Contains(k.Assembly)).Select(k => $"{TenAssembly(a)} dùng {k.Assembly}: {k.Namespace}.{k.Ten}")).ToList();

        Assert.True(viPham.Count == 0, "kiểu bị CẤM (B2):\n  " + string.Join("\n  ", viPham));
    }

    [Fact]
    public void B2_Domain_Shared_Domain_Contracts_EntityFrameworkCore_khong_phu_thuoc_assembly_module_khac_ke_ca_ngoai_le()
    {
        // Ngoại lệ Messaging/Sales/Address chỉ có ở `.Application` (§2 B2: "ProjectReference Messaging CHỈ ở ShippingHub.Application.csproj").
        foreach (var a in new[] { typeof(ShippingHubDomainSharedModule).Assembly, typeof(ShippingHubDomainModule).Assembly,
                     typeof(Contracts.ShippingHubApplicationContractsModule).Assembly, typeof(EntityFrameworkCore.ShippingHubEntityFrameworkCoreModule).Assembly })
        {
            var ngoai = a.GetReferencedAssemblies().Select(r => r.Name!)
                .Where(n => n.StartsWith("eCommerce.", StringComparison.Ordinal) && !n.StartsWith("eCommerce.ShippingHub", StringComparison.Ordinal) && n != "eCommerce.Kernel")
                .ToList();

            Assert.True(ngoai.Count == 0, $"{TenAssembly(a)} tham chiếu assembly module khác: {string.Join(", ", ngoai)}");
        }
    }

    [Fact]
    public void B2_csproj_ShippingHub_KHONG_co_ProjectReference_toi_module_cam()
    {
        var cam = new[]
        {
            "eCommerce.Sales.Domain", "eCommerce.Sales.Application", "eCommerce.Sales.EntityFrameworkCore",
            "eCommerce.Address.Domain", "eCommerce.Address.Application", "eCommerce.Address.EntityFrameworkCore",
            "eCommerce.Catalog.Domain", "eCommerce.Catalog.Application", "eCommerce.Catalog.Application.Contracts", "eCommerce.Catalog.EntityFrameworkCore",
            "eCommerce.HttpApi.Host", "eCommerce.HttpApi", "eCommerce.Domain", "eCommerce.Application", "eCommerce.EntityFrameworkCore",
        };

        var viPham = NamTenProject
            .SelectMany(p => ProjectReferences(Csproj(p)).Where(r => cam.Contains(r)).Select(r => $"{p}.csproj → {r}"))
            .ToList();

        Assert.True(viPham.Count == 0, "ShippingHub có ProjectReference bị CẤM (B2):\n  " + string.Join("\n  ", viPham));
    }

    /// <summary>`ProjectReference` Messaging CHỈ ở `ShippingHub.Application.csproj` (ngoại lệ có chủ `D-515` (1)); mọi project khác 0.</summary>
    [Fact]
    public void B2_ProjectReference_Messaging_chi_duoc_o_ShippingHub_Application()
    {
        foreach (var p in NamTenProject.Where(p => p != "eCommerce.ShippingHub.Application"))
            Assert.DoesNotContain(ProjectReferences(Csproj(p)), r => r.StartsWith("eCommerce.Messaging", StringComparison.Ordinal));
    }

    /// <summary>Quét `using` của `modules/ShippingHub/**`: không `using` namespace module khác ngoài danh sách (0 `eCommerce.Orders`, 0 `Messaging.EventCoverage`, 0 `MessagingErrorCodes`).</summary>
    [Fact]
    public void B2_quet_using_modules_ShippingHub_khong_co_Orders_EventCoverage_MessagingErrorCodes()
    {
        var viPham = new List<string>();
        foreach (var tep in TepCs(Path.Combine(GocRepo(), "modules", "ShippingHub")))
        {
            foreach (var d in DongMa(tep))
            {
                var t = d.Trim();
                if (t.StartsWith("using eCommerce.Orders", StringComparison.Ordinal)
                    || t.StartsWith("using eCommerce.Messaging.EventCoverage", StringComparison.Ordinal)
                    || t.Contains("MessagingErrorCodes", StringComparison.Ordinal)
                    || (t.StartsWith("using eCommerce.Messaging", StringComparison.Ordinal) && !t.StartsWith("using eCommerce.Messaging.Idempotency", StringComparison.Ordinal)))
                {
                    viPham.Add($"{Path.GetRelativePath(GocRepo(), tep)}: {t}");
                }
            }
        }

        Assert.True(viPham.Count == 0, "using bị CẤM (B2):\n  " + string.Join("\n  ", viPham));
    }

    // ── B3 ───────────────────────────────────────────────────────────────────

    [Fact]
    public void B3_Application_Contracts_KHONG_tham_chieu_ShippingHub_Domain_ca_csproj_lan_assembly()
    {
        var refs = ProjectReferences(Csproj("eCommerce.ShippingHub.Application.Contracts"));
        Assert.DoesNotContain("eCommerce.ShippingHub.Domain", refs); // so BẰNG tên: `Domain.Shared` là hợp lệ

        var asm = typeof(Contracts.ShippingHubApplicationContractsModule).Assembly.GetReferencedAssemblies().Select(a => a.Name).ToList();
        Assert.DoesNotContain("eCommerce.ShippingHub.Domain", asm);
        Assert.DoesNotContain("eCommerce.ShippingHub.EntityFrameworkCore", asm);
        Assert.DoesNotContain("eCommerce.ShippingHub.Application", asm);

        // Test không rỗng: Contracts PHẢI tham chiếu Domain.Shared (enum dùng chung cho DTO/ETO — D-515 (3)).
        Assert.Contains("eCommerce.ShippingHub.Domain.Shared", refs);
    }

    [Fact]
    public void B3_Domain_Shared_co_0_ProjectReference_trong_repo_chi_goi_ABP_core()
    {
        var csproj = Csproj("eCommerce.ShippingHub.Domain.Shared");
        Assert.True(File.Exists(csproj));
        Assert.Empty(ProjectReferences(csproj));
        var thamChieuNoiBo = typeof(ShippingHubDomainSharedModule).Assembly.GetReferencedAssemblies().Select(a => a.Name!).Where(n => n.StartsWith("eCommerce.", StringComparison.Ordinal)).ToList();
        Assert.True(thamChieuNoiBo.Count == 0, "Domain.Shared tham chiếu: " + string.Join(", ", thamChieuNoiBo));
    }

    /// <summary>
    /// Module khác vào ShippingHub CHỈ qua ETO hoặc `IShipmentAppService` (`.Application.Contracts`): quét `modules/**` ngoài ShippingHub — `ProjectReference` tới ShippingHub ≠ Contracts = 0
    /// và `using eCommerce.ShippingHub*` chỉ được ở project có tham chiếu Contracts (không bắc cầu Domain/Application).
    /// </summary>
    [Fact]
    public void B3_modules_ngoai_ShippingHub_chi_duoc_tham_chieu_ShippingHub_Application_Contracts()
    {
        var modules = Path.Combine(GocRepo(), "modules");
        var viPham = new List<string>();

        foreach (var csproj in Directory.GetFiles(modules, "*.csproj", SearchOption.AllDirectories)
                     .Where(f => !f.Replace('\\', '/').Contains("/modules/ShippingHub/", StringComparison.Ordinal)))
        {
            foreach (var r in ProjectReferences(csproj).Where(r => r.StartsWith("eCommerce.ShippingHub", StringComparison.Ordinal) && r != "eCommerce.ShippingHub.Application.Contracts"))
                viPham.Add($"{Path.GetRelativePath(GocRepo(), csproj)} → {r}");
        }

        foreach (var cs in TepCs(modules).Where(f => !f.Replace('\\', '/').Contains("/modules/ShippingHub/", StringComparison.Ordinal)))
        {
            if (!DongMa(cs).Any(l => l.TrimStart().StartsWith("using eCommerce.ShippingHub", StringComparison.Ordinal)))
                continue;

            // tìm csproj gần nhất của tệp
            var thuMuc = new DirectoryInfo(Path.GetDirectoryName(cs)!);
            while (thuMuc is not null && thuMuc.GetFiles("*.csproj").Length == 0)
                thuMuc = thuMuc.Parent;

            var refs = thuMuc is null ? [] : ProjectReferences(thuMuc.GetFiles("*.csproj")[0].FullName);
            if (!refs.Contains("eCommerce.ShippingHub.Application.Contracts"))
                viPham.Add($"{Path.GetRelativePath(GocRepo(), cs)}: `using eCommerce.ShippingHub` nhưng project không tham chiếu .Application.Contracts");
        }

        Assert.True(viPham.Count == 0, "module khác vào ShippingHub sai cửa (B3):\n  " + string.Join("\n  ", viPham));
    }

    // ── B7 ───────────────────────────────────────────────────────────────────

    [Fact]
    public void B7_modules_ShippingHub_co_0_IgnoreQueryFilters_trong_ma()
    {
        var thuMuc = Path.Combine(GocRepo(), "modules", "ShippingHub");
        var tep = TepCs(thuMuc).ToList();
        Assert.NotEmpty(tep); // điểm đo có tồn tại

        var viPham = tep.SelectMany(f => DongMa(f).Where(l => l.Contains("IgnoreQueryFilters", StringComparison.Ordinal)).Select(l => $"{Path.GetRelativePath(GocRepo(), f)}: {l.Trim()}")).ToList();

        Assert.True(viPham.Count == 0, "IgnoreQueryFilters bị CẤM (B7 — job chạy theo từng tenant bằng ICurrentTenant.Change):\n  " + string.Join("\n  ", viPham));
    }

    /// <summary>Quét thật sự đọc được mã: ở lát này có ≥ 5 tệp entity/enum — nếu đường dẫn quét sai thì B7 xanh VÔ NGHĨA.</summary>
    [Fact]
    public void B7_phep_quet_doc_duoc_du_tep_ShippingHub()
    {
        var tep = TepCs(Path.Combine(GocRepo(), "modules", "ShippingHub")).Select(f => Path.GetFileName(f)).ToList();

        foreach (var ten in new[] { "Shipment.cs", "ShipmentCreateAttempt.cs", "ShpCarrier.cs", "ShpShippingService.cs", "ShpShippingRate.cs", "ShippingHubConsts.cs", "ShipmentEnums.cs" })
            Assert.Contains(ten, tep);
    }
}
