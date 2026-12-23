using System.Reflection;
using System.Text.RegularExpressions;
using eCommerce.HttpApi.Controllers;
using eCommerce.ShippingHub.Cod;
using eCommerce.ShippingHub.Shipments;
using eCommerce.Tests.Pricing.HaTang;
using Microsoft.AspNetCore.Mvc.Routing;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Linq;
using Volo.Abp.Uow;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-003` lát `W28-2e` — <see cref="ICodLedgerReader"/> (hình dạng hợp đồng, đầu vào sai, lọc/trang trên repo bộ nhớ) và phép quét kiến trúc `TC-30`, `TC-31`, `TC-34` (a)(b), `TC-52`.
/// Tenant, thứ tự `uuid` của DB, số lệnh SQL ⇒ <c>ShippingHubCodHostTests</c> (PostgreSQL). `TC-66` (c) (index trong model) đã có ở <c>ShippingHubModelTests</c>.
/// </summary>
public class ShippingHubCodLedgerTests
{
    private const string Hang = "hanggia";
    private static readonly DateTime Tu = new(2026, 11, 30, 17, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Den = new(2026, 12, 15, 17, 0, 0, DateTimeKind.Utc);

    private static void Dat(object o, string ten, object? v) => o.GetType().GetProperty(ten, BindingFlags.Public | BindingFlags.Instance)!.SetValue(o, v);

    /// <summary>Repo <c>null</c>: mọi truy vấn sẽ ra <see cref="NullReferenceException"/> ⇒ ném <see cref="ArgumentException"/> chứng minh 0 truy vấn.</summary>
    private static CodLedgerReader KhongCoDb() => new(null!, null!, null!);

    private sealed class So
    {
        public RepoGia<Shipment> Shipments { get; } = new();
        public RepoGia<ShipmentCodRecord> Records { get; } = new();

        public CodLedgerReader Reader => new(Shipments, Records, new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()));

        public Shipment Them(
            string ma, ShipmentStatus status = ShipmentStatus.Delivered, DateTime? xacNhan = null, decimal amount = 300_000m,
            ShipmentCodRecordStatus cod = ShipmentCodRecordStatus.Pending, string hang = Hang, string? tracking = "auto")
        {
            var orderId = Guid.NewGuid();
            var s = new Shipment(Guid.NewGuid(), null, orderId, "DH", 1, "pos", hang, ShipmentCodes.TaoClientOrderCode(orderId, 1), 250_000m, "VND", Tu.AddDays(-3));
            Dat(s, nameof(Shipment.Status), status);
            Dat(s, nameof(Shipment.ProviderTrackingCode), tracking == "auto" ? ma : tracking);
            Dat(s, nameof(Shipment.ConfirmedAtUtc), xacNhan);
            Shipments.Them(s);

            var r = new ShipmentCodRecord(Guid.NewGuid(), s);
            Dat(r, nameof(ShipmentCodRecord.Amount), amount);
            Dat(r, nameof(ShipmentCodRecord.Status), cod);
            Records.Them(r);
            return s;
        }
    }

    private static GetCodLedgerPageInput Ky(int pageSize = 500, DateTime? sau = null, Guid? sauId = null)
        => new() { CarrierCode = Hang, FromUtc = Tu, ToUtc = Den, PageSize = pageSize, AfterConfirmedAtUtc = sau, AfterShipmentId = sauId };

    private static GetCodLedgerByTrackingCodesInput TheoMa(params string[] ma) => new() { CarrierCode = Hang, TrackingCodes = ma };

    // ═════════════════════════ TC-66 (a) — hình dạng hợp đồng ═════════════════════════

    [Fact]
    public void TC66_a_dung_2_method_khong_phai_app_service_0_route()
    {
        var t = typeof(ICodLedgerReader);
        Assert.Equal("eCommerce.ShippingHub.Application.Contracts", t.Assembly.GetName().Name);
        Assert.Equal(
            [nameof(ICodLedgerReader.GetByTrackingCodesAsync), nameof(ICodLedgerReader.GetConfirmedDeliveredPageAsync)],
            t.GetMethods().Select(m => m.Name).OrderBy(n => n, StringComparer.Ordinal));
        Assert.Empty(t.GetInterfaces());

        foreach (var kieu in new[] { t, typeof(CodLedgerReader) })
        {
            Assert.False(typeof(IApplicationService).IsAssignableFrom(kieu), $"{kieu.Name} là app service");
            Assert.False(typeof(IRemoteService).IsAssignableFrom(kieu), $"{kieu.Name} bị ABP dựng route");
        }

        var controller = typeof(ShipmentController).Assembly.GetTypes();
        var mauRoute = controller
            .SelectMany(c => c.GetCustomAttributes<Microsoft.AspNetCore.Mvc.RouteAttribute>(false).Select(a => a.Template)
                .Concat(c.GetMethods().SelectMany(m => m.GetCustomAttributes<HttpMethodAttribute>(false)).Select(a => a.Template ?? "")))
            .ToList();
        Assert.True(mauRoute.Count > 30, "quét route rỗng");
        Assert.DoesNotContain(mauRoute, r => r.Replace("-", "").Contains("codledger", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(controller.SelectMany(c => c.GetConstructors()).SelectMany(c => c.GetParameters()), p => p.ParameterType == t);
    }

    [Fact]
    public void TC66_a_CodLedgerEntryDto_dung_7_thuoc_tinh_va_ConfirmedAtUtc_nullable()
    {
        Assert.Equal(
            [
                "CodAmountMinorUnits:Int64", "ConfirmedAtUtc:DateTime?", "Currency:String", "OrderId:Guid", "ShipmentId:Guid", "Status:ShipmentCodRecordStatus", "TrackingCode:String",
            ],
            typeof(CodLedgerEntryDto).GetProperties()
                .Select(p => $"{p.Name}:{(Nullable.GetUnderlyingType(p.PropertyType) is { } g ? g.Name + "?" : p.PropertyType.Name)}")
                .OrderBy(x => x, StringComparer.Ordinal));
    }

    // ═════════════════════════ TC-66 (b) — đầu vào sai, 0 truy vấn ═════════════════════════

    public static TheoryData<string, GetCodLedgerPageInput> KySai()
    {
        var local = DateTime.SpecifyKind(Tu, DateTimeKind.Local);
        var unspecified = DateTime.SpecifyKind(Den, DateTimeKind.Unspecified);
        GetCodLedgerPageInput G(string carrier = Hang, DateTime? tu = null, DateTime? den = null, int size = 500, DateTime? sau = null, Guid? sauId = null)
            => new() { CarrierCode = carrier, FromUtc = tu ?? Tu, ToUtc = den ?? Den, PageSize = size, AfterConfirmedAtUtc = sau, AfterShipmentId = sauId };

        return new()
        {
            { "PageSize 0", G(size: 0) },
            { "PageSize 1001", G(size: 1001) },
            { "From = To", G(den: Tu) },
            { "From > To", G(tu: Den, den: Tu) },
            { "From Local", G(tu: local) },
            { "To Unspecified", G(den: unspecified) },
            { "After Local", G(sau: local, sauId: Guid.NewGuid()) },
            { "chỉ AfterShipmentId", G(sauId: Guid.NewGuid()) },
            { "chỉ AfterConfirmedAtUtc", G(sau: Tu) },
            { "CarrierCode rỗng", G(carrier: "") },
            { "CarrierCode trắng", G(carrier: "  ") },
            { "CarrierCode 33", G(carrier: new string('a', 33)) },
        };
    }

    [Theory]
    [MemberData(nameof(KySai))]
    public async Task TC66_b_theo_ky_dau_vao_sai_NEM_ArgumentException_0_truy_van(string ca, GetCodLedgerPageInput input)
    {
        var ex = await Record.ExceptionAsync(() => KhongCoDb().GetConfirmedDeliveredPageAsync(input));
        Assert.True(ex is ArgumentException, $"{ca}: {ex?.GetType().Name ?? "không ném"}");
    }

    public static TheoryData<string, string?, string?[]?> MaSai() => new()
    {
        { "CarrierCode rỗng", "", ["GHN1"] },
        { "CarrierCode 33", new string('a', 33), ["GHN1"] },
        { "TrackingCodes null", Hang, null },
        { "rỗng", Hang, [] },
        { "1001 mã", Hang, [.. Enumerable.Range(0, 1001).Select(i => "M" + i)] },
        { "phần tử null", Hang, ["GHN1", null] },
        { "phần tử rỗng", Hang, [""] },
        { "phần tử trắng", Hang, ["   "] },
        { "phần tử 65", Hang, [new string('x', 65)] },
        { "trùng", Hang, ["GHN1", "GHN1"] },
    };

    [Theory]
    [MemberData(nameof(MaSai))]
    public async Task TC66_b_theo_ma_dau_vao_sai_NEM_ArgumentException_0_truy_van(string ca, string? carrier, string?[]? ma)
    {
        var ex = await Record.ExceptionAsync(() => KhongCoDb().GetByTrackingCodesAsync(new GetCodLedgerByTrackingCodesInput { CarrierCode = carrier!, TrackingCodes = ma! }));
        Assert.True(ex is ArgumentException, $"{ca}: {ex?.GetType().Name ?? "không ném"}");
    }

    [Fact]
    public async Task TC66_b_bien_hop_le_khong_nem()
    {
        var reader = new So().Reader;
        foreach (var size in new[] { 1, 1000 })
            Assert.Empty((await reader.GetConfirmedDeliveredPageAsync(Ky(size))).Items);
        Assert.Empty(await reader.GetByTrackingCodesAsync(new GetCodLedgerByTrackingCodesInput
        {
            CarrierCode = new string('a', 32),
            TrackingCodes = [.. Enumerable.Range(0, 999).Select(i => "M" + i), new string('x', 64)],
        }));
        Assert.Empty(await reader.GetByTrackingCodesAsync(TheoMa("ghn1", "GHN1"))); // trùng xét theo ordinal
    }

    // ═════════════════════════ Lọc / trang / dữ liệu hỏng (repo bộ nhớ) ═════════════════════════

    [Fact]
    public async Task BR23_theo_ky_loc_dung_tap_va_trang_keyset()
    {
        var so = new So();
        so.Them("T1", xacNhan: Tu);
        so.Them("T2", xacNhan: Tu.AddDays(1), cod: ShipmentCodRecordStatus.Collected);
        so.Them("T3", xacNhan: Tu.AddDays(2));
        so.Them("X-0", xacNhan: Tu.AddDays(1), amount: 0m);
        so.Them("X-huy", xacNhan: Tu.AddDays(1), cod: ShipmentCodRecordStatus.Cancelled);
        so.Them("X-hoan", ShipmentStatus.Returned, xacNhan: Tu.AddDays(1));
        so.Them("X-chua-xac-nhan", xacNhan: null);
        so.Them("X-to", xacNhan: Den);
        so.Them("X-truoc", xacNhan: Tu.AddTicks(-10));
        so.Them("X-hang-khac", xacNhan: Tu.AddDays(1), hang: "khac");

        var trang1 = await so.Reader.GetConfirmedDeliveredPageAsync(Ky(2));
        Assert.Equal(["T1", "T2"], trang1.Items.Select(i => i.TrackingCode));
        Assert.True(trang1.HasMore);

        var cuoi = trang1.Items[^1];
        var trang2 = await so.Reader.GetConfirmedDeliveredPageAsync(Ky(2, cuoi.ConfirmedAtUtc, cuoi.ShipmentId));
        Assert.Equal(["T3"], trang2.Items.Select(i => i.TrackingCode));
        Assert.False(trang2.HasMore);

        var mot = trang1.Items[0];
        Assert.Equal((300_000L, "VND", ShipmentCodRecordStatus.Pending, (DateTime?)Tu), (mot.CodAmountMinorUnits, mot.Currency, mot.Status, mot.ConfirmedAtUtc));
    }

    [Fact]
    public async Task BR23_theo_ky_Delivered_khong_co_ma_van_don_NEM_InvalidOperationException()
    {
        var so = new So();
        so.Them("T1", xacNhan: Tu, tracking: null);
        await Assert.ThrowsAsync<InvalidOperationException>(() => so.Reader.GetConfirmedDeliveredPageAsync(Ky()));
    }

    [Fact]
    public async Task TC66_d_so_tien_co_phan_le_NEM_0111_ca_hai_method()
    {
        var so = new So();
        so.Them("T1", xacNhan: Tu);
        so.Them("T2", xacNhan: Tu.AddDays(1), amount: 300_000.5m);

        var theoKy = await Assert.ThrowsAsync<BusinessException>(() => so.Reader.GetConfirmedDeliveredPageAsync(Ky()));
        var theoMa = await Assert.ThrowsAsync<BusinessException>(() => so.Reader.GetByTrackingCodesAsync(TheoMa("T1", "T2")));
        Assert.Equal(("eCommerce:Shipping:0111", "eCommerce:Shipping:0111"), (theoKy.Code, theoMa.Code));
    }

    // ═════════════════════════ TC-30 — 0 double/float (reflection) ═════════════════════════

    private static bool LaSoThuc(Type t)
        => t == typeof(double) || t == typeof(float) || t == typeof(Half)
           || (t.HasElementType && LaSoThuc(t.GetElementType()!))
           || (t.IsGenericType && t.GetGenericArguments().Any(LaSoThuc));

    [Fact]
    public void TC30_0_double_float_o_moi_property_va_field_cua_module()
    {
        Assert.True(LaSoThuc(typeof(List<double?>)) && LaSoThuc(typeof(float[])), "bộ dò mù");
        const BindingFlags tat = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        var kieu = ShippingHubModuleKienTrucTests.NamAssembly.SelectMany(a => a.GetTypes()).ToList();
        var thanhVien = kieu
            .SelectMany(t => t.GetProperties(tat).Select(p => (Ten: $"{t.FullName}.{p.Name}", Kieu: p.PropertyType))
                .Concat(t.GetFields(tat).Select(f => (Ten: $"{t.FullName}.{f.Name}", Kieu: f.FieldType))))
            .ToList();

        Assert.True(thanhVien.Count > 500, $"chỉ quét {thanhVien.Count} thành viên ⇒ vô nghĩa");
        Assert.Contains(thanhVien, m => m.Ten.EndsWith("CodLedgerEntryDto.CodAmountMinorUnits", StringComparison.Ordinal));
        Assert.Empty(thanhVien.Where(m => LaSoThuc(m.Kieu)).Select(m => m.Ten));
    }

    // ═════════════════════════ Quét mã nguồn ═════════════════════════

    private static List<(string Tep, string Ma)> MaNguonModule()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "eCommerce.slnx")))
            d = d.Parent;
        Assert.NotNull(d);

        var ds = Directory.GetFiles(Path.Combine(d!.FullName, "modules", "ShippingHub"), "*.cs", SearchOption.AllDirectories)
            .Select(f => f.Replace('\\', '/'))
            .Where(f => !f.Contains("/obj/", StringComparison.Ordinal) && !f.Contains("/bin/", StringComparison.Ordinal))
            .Select(f => (Path.GetFileName(f), string.Join('\n', File.ReadAllLines(f).Where(l => !l.TrimStart().StartsWith("//", StringComparison.Ordinal)))))
            .ToList();
        Assert.True(ds.Count > 50, "quét rỗng");
        return ds;
    }

    /// <summary>So <c>==</c>/<c>!=</c> trên biểu thức tên <c>*Amount</c> (tiền <c>decimal</c>); <c>*MinorUnits</c> (<c>long</c>) và so với <c>null</c> là hợp lệ. Họ tên <c>*Fee</c> đã khoá ở <c>ShippingHubW204BrTests</c>.</summary>
    private static readonly Regex SoTienBangBang = new(@"\b\w*Amount\b(\.Value)?\s*(==|!=)(?!\s*null\b)|(?<!\bnull\s*)(==|!=)\s*(?!null\b)[\w.]*Amount\b(?!\s*\.)", RegexOptions.Compiled);

    [Fact]
    public void TC31_0_so_sanh_bang_bang_tren_tien_trong_module()
    {
        Assert.Matches(SoTienBangBang, "if (a.Amount == b)");
        Assert.Matches(SoTienBangBang, "if (x != adjustment.NewCodAmount)");
        Assert.DoesNotMatch(SoTienBangBang, "if (declaredMinorUnits != amount || input.NewCodAmount == null)");

        var viPham = MaNguonModule().SelectMany(x => x.Ma.Split('\n').Where(l => SoTienBangBang.IsMatch(l)).Select(l => $"{x.Tep}: {l.Trim()}")).ToList();
        Assert.True(viPham.Count == 0, "NFR-006/BR-09: so tiền bằng ==/!=:\n  " + string.Join("\n  ", viPham));
    }

    /// <summary>Tham số của mỗi lời gọi <c>TryAcquireAsync(</c>, tách ở dấu phẩy ngoài ngoặc.</summary>
    private static List<List<string>> LoiGoiKhoa(string ma)
    {
        var kq = new List<List<string>>();
        foreach (Match m in Regex.Matches(ma, @"\.TryAcquireAsync\("))
        {
            var thamSo = new List<string> { "" };
            var sau = 0;
            for (var i = m.Index + m.Length; i < ma.Length; i++)
            {
                var c = ma[i];
                if (c == ')' && sau == 0)
                    break;
                sau += c == '(' ? 1 : c == ')' ? -1 : 0;
                if (c == ',' && sau == 0)
                    thamSo.Add("");
                else
                    thamSo[^1] += c;
            }

            kq.Add(thamSo.Select(x => x.Trim()).ToList());
        }

        return kq;
    }

    [Fact]
    public void TC52_0_acquire_thieu_timeout_trong_module()
    {
        var goi = MaNguonModule().SelectMany(x => LoiGoiKhoa(x.Ma).Select(a => (x.Tep, ThamSo: a))).ToList();
        Assert.True(goi.Count >= 15, $"chỉ thấy {goi.Count} lời gọi khoá ⇒ phép quét vô nghĩa");
        Assert.Contains(goi, g => g.Tep == "ShipmentCodAdjuster.cs");

        var thieu = goi.Where(g => g.ThamSo.Count < 2 || g.ThamSo[1].StartsWith("cancellationToken", StringComparison.Ordinal) || g.ThamSo[1].StartsWith("default", StringComparison.Ordinal))
            .Select(g => $"{g.Tep}: ({string.Join(", ", g.ThamSo)})").ToList();
        Assert.True(thieu.Count == 0, "NFR-007: acquire thiếu timeout:\n  " + string.Join("\n  ", thieu));
    }

    [Fact]
    public void TC34_a_job_dieu_phoi_COD_khong_transaction()
    {
        foreach (var job in new[] { typeof(CodReconcileJob), typeof(CodStaleRequestJob) })
        {
            var chay = job.GetMethod(nameof(CodReconcileJob.ChayAsync))!;
            Assert.False(Assert.Single(chay.GetCustomAttributes<UnitOfWorkAttribute>(false)).IsTransactional, $"{job.Name}.ChayAsync");
            Assert.True(chay.IsVirtual, $"{job.Name}.ChayAsync phải virtual để interceptor chạy");
        }
    }

    [Fact]
    public void TC34_b_moi_Begin_trong_luong_COD_co_requiresNew()
    {
        var goi = MaNguonModule().Where(x => x.Tep.Contains("Cod", StringComparison.Ordinal))
            .SelectMany(x => Regex.Matches(x.Ma, @"\b_uow\w*\.Begin\(([^)]*)\)").Select(m => (x.Tep, ThamSo: m.Groups[1].Value)))
            .ToList();
        Assert.True(goi.Count >= 20, $"chỉ thấy {goi.Count} lời gọi Begin ⇒ phép quét vô nghĩa");
        Assert.All(goi, g => Assert.Contains("requiresNew: true", g.ThamSo, StringComparison.Ordinal));
    }
}

/// <summary>`SHP-003` `TC-52` — mỗi thao tác đổi COD giành ĐÚNG MỘT khoá <c>shipping:cod-adjust</c> (không lồng cùng tên). Dùng chung <c>Rig</c>.</summary>
public partial class ShippingHubCodAdjusterTests
{
    private static int SoLanKhoaDoiCod(Rig r, int tuViTri)
        => r.Lock.Asked.Skip(tuViTri).Count(k => k.Name.StartsWith("shipping:cod-adjust:", StringComparison.Ordinal));

    [Fact]
    public async Task TC52_yeu_cau_va_xac_thuc_moi_thao_tac_1_khoa()
    {
        var r = new Rig();
        r.Client.DocLai = Carriers.Cod.CodProviderSnapshot.Read(350_000, "VND");

        var dto = await r.YeuCau(350_000m);
        Assert.Equal(1, SoLanKhoaDoiCod(r, 0));

        var truoc = r.Lock.Asked.Count;
        Assert.Equal(CodAdjustmentStatus.Confirmed, (await r.Sut.VerifyAsync(dto.Id, "739154")).Status);
        Assert.Equal(1, SoLanKhoaDoiCod(r, truoc));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TC52_duyet_va_tu_choi_moi_thao_tac_1_khoa(bool duyet)
    {
        var r = new Rig();
        var dto = await r.YeuCau(0m);
        Assert.Equal(CodAdjustmentStatus.PendingApproval, dto.Status);

        var truoc = r.Lock.Asked.Count;
        if (duyet)
            await r.Duyet(dto.Id);
        else
            await r.Sut.RejectAsync(dto.Id, "Khach da doi y roi");

        // Từ chối không đổi COD (0 gọi hãng) ⇒ không giành khoá, `xmin` chặn ca duyệt/từ chối cùng lúc (arch §5.4).
        Assert.Equal(duyet ? 1 : 0, SoLanKhoaDoiCod(r, truoc));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TC52_doi_soat_tay_va_dong_tay_moi_thao_tac_1_khoa(bool dongTay)
    {
        var r = new Rig(otp: false);
        r.Client.DocLai = Carriers.Cod.CodProviderSnapshot.Unreadable;
        var dto = await r.YeuCau(350_000m);
        Assert.Equal(CodAdjustmentStatus.Unknown, dto.Status);

        var truoc = r.Lock.Asked.Count;
        if (dongTay)
            await r.DongTay(dto.Id, "Da goi hang xac nhan khong doi");
        else
            await r.DoiSoat.ReconcileAsync(r.VanDon.Id);

        Assert.Equal(1, SoLanKhoaDoiCod(r, truoc));
    }
}
