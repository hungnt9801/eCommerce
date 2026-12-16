using System.Reflection;
using System.Text.RegularExpressions;
using eCommerce.HttpApi.Controllers;
using eCommerce.HttpApi.Dtos;
using eCommerce.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Uow;

namespace eCommerce.Loyalty.Tests;

/// <summary>
/// `LOY-001` lát `2c` **lượt ①** (`N225`, vai `qa`) — **phân quyền + ranh giới + cấu hình** của bề mặt đọc điểm thưởng:
/// `TC-17`/`TC-18` (reflection, `XC-004` TC-01/TC-02), `D-500` (iii) (quét `modules/Loyalty/**`), `D-471` ([Authorize] cấp class),
/// `arch §2/§3.4/§3.5/§6.4`, cấu hình 4 Setting (`D-114` P1/P13).
/// 📌 Ma trận `200/401/403` qua HTTP thật ở `eCommerce.IntegrationTests/PostgreSqlLoyaltyHttpTests.cs`; ở đây là phần **không cần host**.
/// </summary>
public class LoyaltyAppServiceKienTrucTests
{
    private static readonly Assembly LoyApplication = typeof(LoyaltyAppService).Assembly;
    private static readonly Assembly LoyContracts = typeof(ILoyaltyAppService).Assembly;
    private static readonly Assembly LoyDomain = typeof(LoyaltyProgramRule).Assembly;

    /// <summary>Quyền mong đợi của TỪNG method đọc (SRS §9; `GetAdjustmentsAsync` là `Adjust`, `D-493` (2)(c)).</summary>
    private static readonly IReadOnlyDictionary<string, string> QuyenMethod = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["GetBalanceAsync"] = eCommerceConsts.Permissions.Loyalty.View,
        ["GetLedgerAsync"] = eCommerceConsts.Permissions.Loyalty.View,
        ["PreviewAsync"] = eCommerceConsts.Permissions.Loyalty.View,
        ["GetReconciliationAsync"] = eCommerceConsts.Permissions.Loyalty.View,
        ["GetAdjustmentsAsync"] = eCommerceConsts.Permissions.Loyalty.Adjust,
        // Lượt ② (GHI) — SRS §9: redeem/void = Redeem (hệ thống); adjust = Adjust; approve/reject = Adjust.Approve.
        ["RedeemAsync"] = eCommerceConsts.Permissions.Loyalty.Redeem,
        ["VoidAsync"] = eCommerceConsts.Permissions.Loyalty.Redeem,
        ["AdjustAsync"] = eCommerceConsts.Permissions.Loyalty.Adjust,
        ["ApproveAdjustmentAsync"] = eCommerceConsts.Permissions.Loyalty.AdjustApprove,
        ["RejectAdjustmentAsync"] = eCommerceConsts.Permissions.Loyalty.AdjustApprove
    };

    private static string GocRepo()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "eCommerce.slnx")))
        {
            d = d.Parent;
        }

        Assert.NotNull(d);
        return d!.FullName;
    }

    private static string BoChuThich(string ma)
        => Regex.Replace(ma, @"/\*.*?\*/|//[^\r\n]*", string.Empty, RegexOptions.Singleline);

    private static IEnumerable<string> TepNguonLoyalty(string duoi = "*.cs")
        => Directory.EnumerateFiles(Path.Combine(GocRepo(), "modules", "Loyalty"), duoi, SearchOption.AllDirectories)
            .Where(f =>
            {
                var t = f.Replace('\\', '/');
                return !t.Contains("/bin/", StringComparison.Ordinal) && !t.Contains("/obj/", StringComparison.Ordinal);
            });

    private static MethodInfo[] MethodCongKhai(Type t)
        => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(m => !m.IsSpecialName).ToArray();

    // ═══ TC-17 — [Authorize] cấp CLASS, không policy, 0 AllowAnonymous ═════════════════════════════

    [Fact]
    public void TC17_BR011_LoyaltyAppService_co_Authorize_CAP_CLASS_khong_policy_D471()
    {
        var a = typeof(LoyaltyAppService).GetCustomAttributes<AuthorizeAttribute>(inherit: false).ToArray();

        var chiMot = Assert.Single(a);
        Assert.True(string.IsNullOrEmpty(chiMot.Policy), "class [Authorize] không được mang policy/permission (khuôn D-471).");
        Assert.True(string.IsNullOrEmpty(chiMot.Roles));
    }

    [Fact]
    public void TC17_Moi_kieu_AppService_cua_assembly_Loyalty_Application_deu_co_Authorize_cap_class()
    {
        var kieu = LoyApplication.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && t.Name.EndsWith("AppService", StringComparison.Ordinal))
            .ToArray();

        Assert.NotEmpty(kieu); // quét không rỗng (chống xanh vô nghĩa)
        Assert.All(kieu, t => Assert.NotEmpty(t.GetCustomAttributes<AuthorizeAttribute>(inherit: true)));
    }

    [Fact]
    public void TC17_0_AllowAnonymous_o_bat_ky_kieu_hay_method_cua_Loyalty_va_controller()
    {
        var kieu = LoyApplication.GetTypes().Concat(LoyContracts.GetTypes()).Concat(LoyDomain.GetTypes()).Append(typeof(LoyaltyController)).ToArray();
        Assert.True(kieu.Length > 30);

        var vi = new List<string>();
        foreach (var t in kieu)
        {
            if (t.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true).Any())
            {
                vi.Add(t.FullName!);
            }

            vi.AddRange(t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(m => m.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true).Any())
                .Select(m => $"{t.Name}.{m.Name}"));
        }

        Assert.Empty(vi);
        Assert.DoesNotContain(
            TepNguonLoyalty().Select(f => BoChuThich(File.ReadAllText(f))),
            ma => ma.Contains("AllowAnonymous", StringComparison.Ordinal));
    }

    [Fact]
    public void TC17_Moi_method_cong_khai_cua_LoyaltyAppService_la_virtual_co_Authorize_permission_DUNG_theo_SRS_9()
    {
        var methods = MethodCongKhai(typeof(LoyaltyAppService));
        Assert.NotEmpty(methods);

        foreach (var m in methods)
        {
            Assert.True(m.IsVirtual && !m.IsFinal, $"{m.Name} phải virtual (interceptor audit/authorize).");
            var a = Assert.Single(m.GetCustomAttributes<AuthorizeAttribute>(inherit: false));
            Assert.False(string.IsNullOrWhiteSpace(a.Policy), $"{m.Name}: [Authorize] phải mang permission cụ thể.");
            Assert.StartsWith("eCommerce.Loyalty.", a.Policy, StringComparison.Ordinal);

            // Method ĐỌC đã biết phải đúng quyền theo bảng SRS §9; method mới (lượt ②) chỉ cần thoả luật chung ở trên.
            if (QuyenMethod.TryGetValue(m.Name, out var kyVong))
            {
                Assert.Equal(kyVong, a.Policy);
            }
        }

        // Cả 5 method đọc đều tồn tại — không được âm thầm mất method.
        Assert.Equal(QuyenMethod.Keys.Order(), methods.Select(m => m.Name).Intersect(QuyenMethod.Keys).Order()); // đủ 5 đọc + 5 ghi
    }

    [Fact]
    public void TC17_GetAdjustmentsAsync_la_Adjust_con_4_method_doc_con_lai_la_View__khong_method_nao_nhan_Redeem_hay_Expire()
    {
        var methods = MethodCongKhai(typeof(LoyaltyAppService)).ToDictionary(m => m.Name, m => m.GetCustomAttribute<AuthorizeAttribute>()!.Policy!);

        Assert.Equal(eCommerceConsts.Permissions.Loyalty.Adjust, methods["GetAdjustmentsAsync"]);
        Assert.Equal(4, methods.Count(kv => kv.Value == eCommerceConsts.Permissions.Loyalty.View && QuyenMethod.ContainsKey(kv.Key)));
        // `Expire` chỉ cho client_credentials của job (không qua app service HTTP); `Redeem` CHỈ cho RedeemAsync/VoidAsync (hệ thống, SRS §9).
        Assert.DoesNotContain(methods, kv => kv.Value == eCommerceConsts.Permissions.Loyalty.Expire);
        Assert.Equal(["RedeemAsync", "VoidAsync"], methods.Where(kv => kv.Value == eCommerceConsts.Permissions.Loyalty.Redeem).Select(kv => kv.Key).Order());
        Assert.Equal(["ApproveAdjustmentAsync", "RejectAdjustmentAsync"], methods.Where(kv => kv.Value == eCommerceConsts.Permissions.Loyalty.AdjustApprove).Select(kv => kv.Key).Order());
        Assert.Equal(["AdjustAsync", "GetAdjustmentsAsync"], methods.Where(kv => kv.Value == eCommerceConsts.Permissions.Loyalty.Adjust).Select(kv => kv.Key).Order());
    }

    [Fact]
    public void TC17_ILoyaltyAppService_5_method_doc_trung_ten_voi_hien_thuc_va_chua_co_method_ghi_o_luot_1()
    {
        var ten = typeof(ILoyaltyAppService).GetMethods().Select(m => m.Name).Order().ToArray();

        // Mọi method của interface PHẢI có hiện thực cùng tên (không "thiếu [Authorize]" vì quên method).
        var hienThuc = MethodCongKhai(typeof(LoyaltyAppService)).Select(m => m.Name).ToHashSet();
        Assert.All(ten, t => Assert.Contains(t, hienThuc));
        Assert.Equal(QuyenMethod.Keys.Order(), ten.Intersect(QuyenMethod.Keys).Order());
        Assert.True(typeof(Volo.Abp.Application.Services.IApplicationService).IsAssignableFrom(typeof(ILoyaltyAppService)));
    }

    // ═══ TC-18 — permission khai CẢ HAI NƠI ═════════════════════════════════════════════════════════

    private static List<PermissionDefinition> CayQuyenLoyalty()
    {
        var ctx = new PermissionDefinitionContext(new ServiceCollection().BuildServiceProvider());
        new eCommercePermissionDefinitionProvider().Define(ctx);
        var goc = ctx.Groups.Values.SelectMany(g => g.Permissions).Single(p => p.Name == eCommerceConsts.Permissions.Loyalty.Default);
        return LayCaCay(goc).ToList();
    }

    private static IEnumerable<PermissionDefinition> LayCaCay(PermissionDefinition p)
        => new[] { p }.Concat(p.Children.SelectMany(LayCaCay));

    [Fact]
    public void TC18_6_permission_Loyalty_duoc_dinh_nghia_trong_provider_dung_cay_cha_con()
    {
        var cay = CayQuyenLoyalty();

        Assert.Equal(
            new[]
            {
                "eCommerce.Loyalty",
                "eCommerce.Loyalty.Adjust",
                "eCommerce.Loyalty.Adjust.Approve",
                "eCommerce.Loyalty.Expire",
                "eCommerce.Loyalty.Redeem",
                "eCommerce.Loyalty.View"
            },
            cay.Select(p => p.Name).Order(StringComparer.Ordinal).ToArray());

        var goc = cay.Single(p => p.Name == eCommerceConsts.Permissions.Loyalty.Default);
        Assert.Equal(
            new[] { "eCommerce.Loyalty.Adjust", "eCommerce.Loyalty.Expire", "eCommerce.Loyalty.Redeem", "eCommerce.Loyalty.View" },
            goc.Children.Select(c => c.Name).Order(StringComparer.Ordinal).ToArray());
        var adjust = goc.Children.Single(c => c.Name == eCommerceConsts.Permissions.Loyalty.Adjust);
        Assert.Equal(["eCommerce.Loyalty.Adjust.Approve"], adjust.Children.Select(c => c.Name));
        Assert.Equal(MultiTenancySides.Both, cay.Single(p => p.Name == eCommerceConsts.Permissions.Loyalty.View).MultiTenancySide);
    }

    [Fact]
    public void TC18_moi_hang_so_eCommerceConsts_Permissions_Loyalty_deu_duoc_dinh_nghia__0_mo_coi_hai_chieu()
    {
        var hangSo = typeof(eCommerceConsts.Permissions.Loyalty)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue()!)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var dinhNghia = CayQuyenLoyalty().Select(p => p.Name).Order(StringComparer.Ordinal).ToArray();

        Assert.Equal(6, hangSo.Length);
        Assert.Equal(dinhNghia, hangSo);
    }

    [Fact]
    public void TC18_moi_permission_dung_trong_Authorize_cua_AppService_va_controller_Loyalty_deu_da_dinh_nghia()
    {
        var dinhNghia = CayQuyenLoyalty().Select(p => p.Name).ToHashSet(StringComparer.Ordinal);

        var dung = typeof(LoyaltyAppService).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Concat(typeof(LoyaltyController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .SelectMany(m => m.GetCustomAttributes<AuthorizeAttribute>(inherit: false))
            .Select(a => a.Policy)
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Distinct()
            .ToArray();

        Assert.NotEmpty(dung);
        Assert.All(dung, p => Assert.Contains(p!, dinhNghia));
    }

    // ═══ Controller `/api/v1/loyalty` ════════════════════════════════════════════════════════════════

    private static readonly (string Method, string Verb, string Route, string Quyen)[] TuyenV1 =
    [
        ("GetBalanceAsync", "GET", "balance", eCommerceConsts.Permissions.Loyalty.View),
        ("GetLedgerAsync", "GET", "ledger", eCommerceConsts.Permissions.Loyalty.View),
        ("PreviewAsync", "POST", "preview", eCommerceConsts.Permissions.Loyalty.View),
        ("GetAdjustmentsAsync", "GET", "adjustments", eCommerceConsts.Permissions.Loyalty.Adjust),
        ("GetReconciliationAsync", "GET", "reconciliation", eCommerceConsts.Permissions.Loyalty.View),
        // Lượt ②: 3 route GHI (redeem/void KHÔNG ở v1 — bên gọi là hệ thống, arch §3.4).
        ("AdjustAsync", "POST", "adjust", eCommerceConsts.Permissions.Loyalty.Adjust),
        ("ApproveAdjustmentAsync", "POST", "adjustments/{id:guid}/approve", eCommerceConsts.Permissions.Loyalty.AdjustApprove),
        ("RejectAdjustmentAsync", "POST", "adjustments/{id:guid}/reject", eCommerceConsts.Permissions.Loyalty.AdjustApprove)
    ];

    [Fact]
    public void TC17_Controller_Loyalty_co_Authorize_cap_class_ApiController_va_route_goc_api_v1_loyalty()
    {
        var kieu = typeof(LoyaltyController);

        var a = Assert.Single(kieu.GetCustomAttributes<AuthorizeAttribute>(inherit: false));
        Assert.True(string.IsNullOrEmpty(a.Policy));
        Assert.NotNull(kieu.GetCustomAttribute<ApiControllerAttribute>());
        Assert.Equal("api/v1/loyalty", Assert.Single(kieu.GetCustomAttributes<RouteAttribute>(inherit: false)).Template);
    }

    [Fact]
    public void TC17_TC18_Controller_Loyalty_dung_8_route_5_doc_3_ghi_moi_action_co_Authorize_permission_trung_voi_method_app_service_cung_ten()
    {
        var hanh = MethodCongKhai(typeof(LoyaltyController));

        Assert.Equal(8, hanh.Length);
        Assert.DoesNotContain(hanh, m => m.Name.Contains("Redeem", StringComparison.Ordinal) && m.Name != "RedeemAsync" || m.Name is "RedeemAsync" or "VoidAsync");
        Assert.Equal(TuyenV1.Select(t => t.Method).Order(), hanh.Select(m => m.Name).Order()); // đúng 8; KHÔNG có redeem/void ở v1

        foreach (var (method, verb, route, quyen) in TuyenV1)
        {
            var m = hanh.Single(x => x.Name == method);

            var a = Assert.Single(m.GetCustomAttributes<AuthorizeAttribute>(inherit: false));
            Assert.Equal(quyen, a.Policy);
            Assert.Equal(QuyenMethod[method], a.Policy); // controller KHÔNG nới/siết lệch app service
            Assert.Equal(
                m.GetCustomAttributes<AuthorizeAttribute>().Single().Policy,
                typeof(LoyaltyAppService).GetMethod(method)!.GetCustomAttribute<AuthorizeAttribute>()!.Policy);

            var http = Assert.Single(m.GetCustomAttributes<HttpMethodAttribute>(inherit: false));
            Assert.Equal(verb, Assert.Single(http.HttpMethods));
            Assert.Equal(route, http.Template);
        }
    }

    [Fact]
    public void BR003_Controller_chi_phu_thuoc_ILoyaltyAppService__0_repository_0_DbContext_0_kieu_Domain()
    {
        var ctor = Assert.Single(typeof(LoyaltyController).GetConstructors());
        Assert.Equal([typeof(ILoyaltyAppService)], ctor.GetParameters().Select(p => p.ParameterType));

        var truong = typeof(LoyaltyController).GetFields(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(f => f.FieldType).ToArray();
        Assert.Equal([typeof(ILoyaltyAppService)], truong);

        var ma = BoChuThich(File.ReadAllText(Path.Combine(GocRepo(), "src", "eCommerce.HttpApi", "Controllers", "LoyaltyController.cs")));
        Assert.DoesNotContain("IRepository", ma, StringComparison.Ordinal);
        Assert.DoesNotContain("DbContext", ma, StringComparison.Ordinal);
        Assert.DoesNotContain("eCommerce.Loyalty.Domain", ma, StringComparison.Ordinal);
    }

    [Fact]
    public void BR003_HttpApi_csproj_chi_tham_chieu_Loyalty_Application_Contracts__khong_Domain_khong_Application()
    {
        var refs = System.Xml.Linq.XDocument.Load(Path.Combine(GocRepo(), "src", "eCommerce.HttpApi", "eCommerce.HttpApi.csproj"))
            .Descendants("ProjectReference")
            .Select(x => Path.GetFileNameWithoutExtension(((string)x.Attribute("Include")!).Replace('\\', '/')))
            .Where(n => n.StartsWith("eCommerce.Loyalty", StringComparison.Ordinal))
            .ToArray();

        Assert.Equal(["eCommerce.Loyalty.Application.Contracts"], refs);
    }

    // ── Chuyển query → input app service (không cần host) ───────────────────────────────────────

    private sealed class DichVuGhiLai : ILoyaltyAppService
    {
        public GetLoyaltyLedgerInput? Ledger { get; private set; }
        public GetLoyaltyAdjustmentsInput? DieuChinh { get; private set; }
        public PreviewRedeemDto? Preview { get; private set; }

        public Task<LoyaltyBalanceDto> GetBalanceAsync(Guid customerId) => Task.FromResult(new LoyaltyBalanceDto { CustomerId = customerId });

        public Task<PagedResultDto<LoyaltyLedgerEntryDto>> GetLedgerAsync(GetLoyaltyLedgerInput input)
        {
            Ledger = input;
            return Task.FromResult(new PagedResultDto<LoyaltyLedgerEntryDto>(7, [new LoyaltyLedgerEntryDto { EntryType = "Earn" }]));
        }

        public Task<RedeemPreviewDto> PreviewAsync(PreviewRedeemDto input)
        {
            Preview = input;
            return Task.FromResult(new RedeemPreviewDto { CustomerId = input.CustomerId });
        }

        public Task<PagedResultDto<LoyaltyAdjustmentRequestDto>> GetAdjustmentsAsync(GetLoyaltyAdjustmentsInput input)
        {
            DieuChinh = input;
            return Task.FromResult(new PagedResultDto<LoyaltyAdjustmentRequestDto>(3, []));
        }

        public Task<LoyaltyReconciliationDto> GetReconciliationAsync(Guid? customerId) => Task.FromResult(new LoyaltyReconciliationDto { CustomerId = customerId });

        public AdjustPointsDto? Adjust { get; private set; }
        public (Guid Id, RejectAdjustmentDto Dto)? Reject { get; private set; }
        public Guid? Approve { get; private set; }

        public Task<LoyaltyRedemptionDto> RedeemAsync(RedeemPointsDto input) => throw new NotSupportedException("redeem không ở controller v1");

        public Task<LoyaltyRedemptionDto> VoidAsync(Guid id, VoidRedeemDto input) => throw new NotSupportedException("void không ở controller v1");

        public Task<LoyaltyAdjustmentRequestDto> AdjustAsync(AdjustPointsDto input)
        {
            Adjust = input;
            return Task.FromResult(new LoyaltyAdjustmentRequestDto { CustomerId = input.CustomerId, Status = "PendingApproval" });
        }

        public Task<LoyaltyAdjustmentRequestDto> ApproveAdjustmentAsync(Guid id)
        {
            Approve = id;
            return Task.FromResult(new LoyaltyAdjustmentRequestDto { Id = id, Status = "Applied" });
        }

        public Task<LoyaltyAdjustmentRequestDto> RejectAdjustmentAsync(Guid id, RejectAdjustmentDto input)
        {
            Reject = (id, input);
            return Task.FromResult(new LoyaltyAdjustmentRequestDto { Id = id, Status = "Rejected" });
        }
    }

    [Fact]
    public async Task BR024_Controller_3_route_ghi_chuyen_dung_tham_so_cho_app_service()
    {
        var dv = new DichVuGhiLai();
        var c = new LoyaltyController(dv);
        var khach = Guid.NewGuid();
        var id = Guid.NewGuid();

        var a = await c.AdjustAsync(new AdjustPointsDto { CustomerId = khach, Amount = -5m, Reason = "r", TicketId = "T1" });
        var b = await c.ApproveAdjustmentAsync(id);
        var r = await c.RejectAdjustmentAsync(id, new RejectAdjustmentDto { Reason = "sai" });

        Assert.Equal((khach, -5m, "T1"), (dv.Adjust!.CustomerId, dv.Adjust.Amount, dv.Adjust.TicketId));
        Assert.Equal(id, dv.Approve);
        Assert.Equal((id, "sai"), (dv.Reject!.Value.Id, dv.Reject.Value.Dto.Reason));
        Assert.Equal(["PendingApproval", "Applied", "Rejected"], [a.Status, b.Status, r.Status]);
    }

    [Fact]
    public async Task BR004_Controller_Ledger_chuyen_page_pageSize_thanh_Skip_Max_va_Sort_trang_thanh_null_tra_ApiPage()
    {
        var dv = new DichVuGhiLai();
        var c = new LoyaltyController(dv);
        var khach = Guid.NewGuid();

        var kq = await c.GetLedgerAsync(new LoyaltyLedgerQuery { CustomerId = khach, Page = 3, PageSize = 20, Sort = "   " });

        Assert.Equal(khach, dv.Ledger!.CustomerId);
        Assert.Equal(40, dv.Ledger.SkipCount);
        Assert.Equal(20, dv.Ledger.MaxResultCount);
        Assert.Null(dv.Ledger.Sorting);
        Assert.Equal((7L, 3, 20), (kq.Total, kq.Page, kq.PageSize));
        Assert.Single(kq.Items);

        await c.GetLedgerAsync(new LoyaltyLedgerQuery { CustomerId = khach, Sort = "OccurredAtUtc asc" });
        Assert.Equal("OccurredAtUtc asc", dv.Ledger.Sorting);
    }

    [Theory]
    [InlineData(0, 0, 1, 50, 0, 50)]
    [InlineData(-5, -1, 1, 50, 0, 50)]
    [InlineData(1, 200, 1, 200, 0, 200)]
    [InlineData(1, 201, 1, 50, 0, 50)]
    [InlineData(2, 10, 2, 10, 10, 10)]
    public void BR004_LoyaltyApiPaging_ChuanHoa_trang_nho_hon_1_ve_1__pageSize_ngoai_1_200_ve_50(int page, int size, int tp, int ts, int skip, int max)
    {
        var kieu = typeof(LoyaltyController).Assembly.GetType("eCommerce.HttpApi.Controllers.LoyaltyApiPaging")!;
        var kq = ((int, int, int, int))kieu.GetMethod("ChuanHoa", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [page, size])!;

        Assert.Equal((tp, ts, skip, max), kq);
    }

    [Fact]
    public async Task BR024_Controller_Adjustments_chuyen_Status_CustomerId_Sort_va_paging_dung()
    {
        var dv = new DichVuGhiLai();
        var c = new LoyaltyController(dv);
        var khach = Guid.NewGuid();

        var kq = await c.GetAdjustmentsAsync(new LoyaltyAdjustmentsQuery { Status = "Approved", CustomerId = khach, Page = 2, PageSize = 5, Sort = "CreationTime asc" });

        Assert.Equal("Approved", dv.DieuChinh!.Status);
        Assert.Equal(khach, dv.DieuChinh.CustomerId);
        Assert.Equal(5, dv.DieuChinh.SkipCount);
        Assert.Equal(5, dv.DieuChinh.MaxResultCount);
        Assert.Equal("CreationTime asc", dv.DieuChinh.Sorting);
        Assert.Equal((3L, 2, 5), (kq.Total, kq.Page, kq.PageSize));

        await c.GetAdjustmentsAsync(new LoyaltyAdjustmentsQuery { Status = "  ", Sort = "" });
        Assert.Null(dv.DieuChinh.Status);
        Assert.Null(dv.DieuChinh.Sorting);
    }

    // ═══ DTO — hợp đồng cứng (tiền/số lượng là decimal; không PII) ═══════════════════════════════════

    [Fact]
    public void TC19_BR001_moi_property_diem_trong_DTO_Loyalty_la_decimal__0_double_float()
    {
        var kieuDto = LoyContracts.GetTypes().Where(t => t.Namespace == "eCommerce.Loyalty" && t.Name.EndsWith("Dto", StringComparison.Ordinal)).ToArray();
        Assert.True(kieuDto.Length >= 6);

        var sai = kieuDto.SelectMany(t => t.GetProperties())
            .Where(p => p.PropertyType == typeof(double) || p.PropertyType == typeof(float)
                                                          || p.PropertyType == typeof(double?) || p.PropertyType == typeof(float?))
            .Select(p => $"{p.DeclaringType!.Name}.{p.Name}")
            .ToArray();

        Assert.Empty(sai);
    }

    [Fact]
    public void BR019_DTO_Balance_khong_co_debt_va_DTO_Ledger_khong_co_RuleId_khong_PII()
    {
        var balance = typeof(LoyaltyBalanceDto).GetProperties().Select(p => p.Name).ToArray();
        Assert.DoesNotContain(balance, n => n.Contains("Debt", StringComparison.OrdinalIgnoreCase)); // D-114 P13

        var tatCa = LoyContracts.GetTypes().Where(t => t.Namespace == "eCommerce.Loyalty").SelectMany(t => t.GetProperties()).Select(p => p.Name).ToArray();
        Assert.DoesNotContain(tatCa, n => n is "Phone" or "Email" or "Address" or "CustomerName");
        Assert.DoesNotContain(typeof(LoyaltyLedgerEntryDto).GetProperties(), p => p.Name == "RuleId");
    }

    // ═══ Ranh giới module ════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Arch2_Contracts_KHONG_tham_chieu_Loyalty_Domain__ca_metadata_lan_csproj()
    {
        Assert.DoesNotContain(LoyContracts.GetReferencedAssemblies(), a => a.Name!.StartsWith("eCommerce.Loyalty.Domain", StringComparison.Ordinal));
        Assert.DoesNotContain(LoyContracts.GetReferencedAssemblies(), a => a.Name!.StartsWith("eCommerce.Customers", StringComparison.Ordinal));

        var refs = System.Xml.Linq.XDocument.Load(Path.Combine(GocRepo(), "modules", "Loyalty", "eCommerce.Loyalty.Application.Contracts", "eCommerce.Loyalty.Application.Contracts.csproj"))
            .Descendants("ProjectReference")
            .Select(x => Path.GetFileNameWithoutExtension(((string)x.Attribute("Include")!).Replace('\\', '/')))
            .ToArray();

        Assert.Equal(["eCommerce.Kernel"], refs);
    }

    [Fact]
    public void Arch2_B2_Loyalty_khong_tham_chieu_Pos_Sales_Domain_Application_Customers_Domain_hay_HttpApi__csproj_va_metadata()
    {
        var cam = new[] { "eCommerce.Pos", "eCommerce.Sales.Domain", "eCommerce.Sales.Application.csproj", "eCommerce.Customers.Domain", "eCommerce.Customers.Application.csproj",
            "eCommerce.HttpApi", "eCommerce.Domain.csproj", "eCommerce.Application.csproj" };

        foreach (var tep in TepNguonLoyalty("*.csproj"))
        {
            var refs = System.Xml.Linq.XDocument.Load(tep).Descendants("ProjectReference")
                .Select(x => ((string)x.Attribute("Include")!).Replace('\\', '/')).ToArray();
            foreach (var r in refs)
            {
                var ten = Path.GetFileName(r);
                Assert.DoesNotContain(cam, c => ten.StartsWith(c, StringComparison.Ordinal) && !ten.StartsWith("eCommerce.Customers.Application.Contracts", StringComparison.Ordinal));
            }
        }

        foreach (var asm in new[] { LoyApplication, LoyContracts, LoyDomain })
        {
            Assert.DoesNotContain(asm.GetReferencedAssemblies(), a => a.Name!.StartsWith("eCommerce.Pos", StringComparison.Ordinal));
            Assert.DoesNotContain(asm.GetReferencedAssemblies(), a => a.Name == "eCommerce.HttpApi");
        }
    }

    [Fact]
    public void Arch2_Loyalty_0_using_eCommerce_Messaging_ngoai_namespace_Idempotency_ngoai_le_D490__Domain_va_Contracts_0_hoan_toan()
    {
        // Lượt ①: 0 chỗ nào. Ngoại lệ có chủ D-490 (2) (lượt ②) CHỈ cho `eCommerce.Messaging.Idempotency` và CHỈ ở Loyalty.Application.
        var vi = new List<string>();
        foreach (var tep in TepNguonLoyalty())
        {
            var t = tep.Replace('\\', '/');
            var ma = BoChuThich(File.ReadAllText(tep));
            foreach (Match mt in Regex.Matches(ma, @"using\s+eCommerce\.Messaging[\w.]*\s*;"))
            {
                var duocPhep = mt.Value.Contains("eCommerce.Messaging.Idempotency", StringComparison.Ordinal)
                               && t.Contains("/eCommerce.Loyalty.Application/", StringComparison.Ordinal);
                if (!duocPhep)
                {
                    vi.Add($"{Path.GetFileName(tep)}: {mt.Value}");
                }
            }
        }

        Assert.Empty(vi);
    }

    // ═══ D-500 (iii) — Loyalty KHÔNG đặt hằng tỉ lệ điểm→tiền, KHÔNG phụ thuộc Pos ═════════════════════

    internal static IReadOnlyList<string> ViPhamTiLeDiem(string maNguon)
    {
        var ma = BoChuThich(maNguon);
        var vi = new List<string>();
        if (Regex.IsMatch(ma, @"\b1000m\b|\b1_000m\b|\b1000\.0*m\b"))
        {
            vi.Add("1000m");
        }

        if (ma.Contains("TyLeDiem", StringComparison.Ordinal))
        {
            vi.Add("TyLeDiem");
        }

        if (Regex.IsMatch(ma, @"\beCommerce\.Pos\b"))
        {
            vi.Add("eCommerce.Pos");
        }

        return vi;
    }

    [Fact]
    public void D500_iii_bo_quet_phat_hien_dung__1000m_TyLeDiem_va_eCommerce_Pos_trong_ma_that_nhung_bo_qua_chu_thich()
    {
        // Chống "xanh vô nghĩa": chứng minh hàm quét BẮT được vi phạm thật và BỎ QUA chú thích.
        Assert.Equal(["1000m"], ViPhamTiLeDiem("var x = diem * 1000m;"));
        Assert.Equal(["TyLeDiem"], ViPhamTiLeDiem("const decimal TyLeDiemMacDinh = 5;"));
        Assert.Equal(["eCommerce.Pos"], ViPhamTiLeDiem("using eCommerce.Pos;"));
        Assert.Empty(ViPhamTiLeDiem("// TyLeDiemMacDinh = 1000m ở eCommerce.Pos\n/* 1000m */ var ok = 1;"));
        Assert.Empty(ViPhamTiLeDiem("var gioiHan = 10000m; var y = 1000000m;")); // không khớp nhầm số lớn hơn
    }

    [Fact]
    public void D500_iii_modules_Loyalty_khong_co_1000m_TyLeDiem_hay_tham_chieu_eCommerce_Pos_trong_ma_khong_phai_chu_thich()
    {
        var tep = TepNguonLoyalty().ToArray();
        Assert.True(tep.Length > 20, "quét không đủ tệp ⇒ xanh vô nghĩa");

        var vi = tep.SelectMany(f => ViPhamTiLeDiem(File.ReadAllText(f)).Select(v => $"{Path.GetRelativePath(GocRepo(), f)}: {v}")).ToArray();
        Assert.Empty(vi);

        foreach (var f in TepNguonLoyalty("*.csproj"))
        {
            Assert.DoesNotContain("eCommerce.Pos", File.ReadAllText(f), StringComparison.Ordinal);
        }
    }

    // ═══ 4 Setting (arch §6.4, D-114 P1/P13) ════════════════════════════════════════════════════════

    private static Dictionary<string, SettingDefinition> DinhNghiaSetting()
    {
        var kho = new Dictionary<string, SettingDefinition>();
        new LoyaltySettingDefinitionProvider().Define(new SettingDefinitionContext(kho));
        return kho;
    }

    [Fact]
    public void D114_P1_P13_Setting_dung_4_khoa_va_gia_tri_mac_dinh__nguong_null_RequireDifferentUser_false_AutoVoid_false_Grace_24()
    {
        var s = DinhNghiaSetting();

        Assert.Equal(
            ["Loyalty:AdjustApprovalRequireDifferentUser", "Loyalty:AdjustApprovalThreshold", "Loyalty:OrphanAutoVoidEnabled", "Loyalty:OrphanRedemptionGraceHours"],
            s.Keys.Order(StringComparer.Ordinal));
        Assert.Null(s["Loyalty:AdjustApprovalThreshold"].DefaultValue);      // TRỐNG ⇒ mọi điều chỉnh phải duyệt (TC-40) — KHÔNG seed 1.000
        Assert.Equal("false", s["Loyalty:AdjustApprovalRequireDifferentUser"].DefaultValue);
        Assert.Equal("false", s["Loyalty:OrphanAutoVoidEnabled"].DefaultValue); // D-164: TẮT
        Assert.Equal("24", s["Loyalty:OrphanRedemptionGraceHours"].DefaultValue);
    }

    [Fact]
    public void D114_Setting_hang_so_ten_khoa_trung_voi_khoa_da_khai_bao_va_pham_vi_loai_tru_User()
    {
        var s = DinhNghiaSetting();

        Assert.Equal("Loyalty:AdjustApprovalThreshold", LoyaltySettingNames.AdjustApprovalThreshold);
        Assert.Equal("Loyalty:AdjustApprovalRequireDifferentUser", LoyaltySettingNames.AdjustApprovalRequireDifferentUser);
        Assert.Equal("Loyalty:OrphanAutoVoidEnabled", LoyaltySettingNames.OrphanAutoVoidEnabled);
        Assert.Equal("Loyalty:OrphanRedemptionGraceHours", LoyaltySettingNames.OrphanRedemptionGraceHours);
        Assert.Equal("24", LoyaltySettingNames.OrphanRedemptionGraceHoursMacDinh);

        foreach (var d in s.Values)
        {
            Assert.DoesNotContain(UserSettingValueProvider.ProviderName, d.Providers); // chính sách không bị ghi đè theo từng người dùng (D-218)
            Assert.Contains(TenantSettingValueProvider.ProviderName, d.Providers);       // theo tenant
            Assert.Contains(DefaultValueSettingValueProvider.ProviderName, d.Providers);
            Assert.False(d.IsVisibleToClients);
            Assert.False(d.IsEncrypted);
        }
    }

    [Fact]
    public void D114_P1_Setting_Threshold_khong_duoc_co_gia_tri_so_nao_trong_ma_nguon_khong_seed_1000()
    {
        var ma = BoChuThich(File.ReadAllText(Path.Combine(GocRepo(), "modules", "Loyalty", "eCommerce.Loyalty.Domain", "LoyaltySettingDefinitionProvider.cs")));

        Assert.Matches(@"AdjustApprovalThreshold,\s*defaultValue:\s*null\)", ma);
        Assert.DoesNotMatch(@"AdjustApprovalThreshold[^;]*""\d", ma);
    }

    // ═══ TC-58 — UoW của action controller ↔ app service đồng bộ (`D-503` Q3) ═══════════════════════

    /// <summary>`isTransactional` khai tường minh trên method (null ⇒ không khai).</summary>
    private static bool? IsTransactionalKhaiBao(MethodInfo m)
        => m.GetCustomAttribute<UnitOfWorkAttribute>(inherit: false)?.IsTransactional;

    [Fact]
    public void TC58_BR018_Moi_action_LoyaltyController_tro_method_AppService_isTransactional_false_thi_action_co_CUNG_thuoc_tinh()
    {
        var dichVu = MethodCongKhai(typeof(LoyaltyAppService)).ToDictionary(m => m.Name, StringComparer.Ordinal);
        var action = typeof(LoyaltyController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => m.GetCustomAttributes<HttpMethodAttribute>(inherit: false).Any())
            .ToArray();
        Assert.NotEmpty(action); // quét không rỗng

        var daKiem = new List<string>();
        var lech = new List<string>();
        foreach (var a in action)
        {
            if (!dichVu.TryGetValue(a.Name, out var svc) || IsTransactionalKhaiBao(svc) != false)
            {
                continue;
            }

            daKiem.Add(a.Name);
            if (IsTransactionalKhaiBao(a) != false)
            {
                lech.Add(a.Name);
            }
        }

        // Chống xanh vô nghĩa: hôm nay đúng `AdjustAsync` là action v1 trỏ method có thuộc tính (`RedeemAsync` không mở ở v1).
        Assert.Contains("AdjustAsync", daKiem);
        Assert.Empty(lech);
    }

    [Fact]
    public void TC58_Adjust_action_v1_va_app_service_deu_UnitOfWork_isTransactional_false()
    {
        var action = typeof(LoyaltyController).GetMethod(nameof(LoyaltyController.AdjustAsync))!;
        var svc = typeof(LoyaltyAppService).GetMethod(nameof(LoyaltyAppService.AdjustAsync))!;

        Assert.False(IsTransactionalKhaiBao(svc));
        Assert.False(IsTransactionalKhaiBao(action));
    }
}
