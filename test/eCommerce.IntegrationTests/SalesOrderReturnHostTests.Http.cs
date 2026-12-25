using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using eCommerce.DbMigrator;
using eCommerce.PaymentHub;
using eCommerce.PaymentHub.Payments;
using eCommerce.Sales;
using eCommerce.Sales.Dtos;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>Host thật mở Kestrel trong tiến trình test (xem <see cref="LoyaltyHostFixture.CoHttp"/>) + người dùng theo đúng bộ quyền.</summary>
public sealed class TraHangHttpFixture : IAsyncLifetime
{
    private readonly ConcurrentDictionary<string, HttpClient> _client = new(StringComparer.Ordinal);

    public LoyaltyHostFixture Ha { get; } = LoyaltyHostFixture.CoHttp();

    public Task InitializeAsync() => Ha.InitializeAsync();

    public async Task DisposeAsync()
    {
        foreach (var c in _client.Values)
        {
            c.Dispose();
        }

        await Ha.DisposeAsync();
    }

    public HttpClient AnDanh() => _client.GetOrAdd("(an-danh)", _ => TaoClient(null));

    public Task<HttpClient> AdminAsync() => DangNhapAsync("admin");

    /// <summary>Người dùng không vai trò, chỉ có đúng các quyền nêu ra (cấp thẳng vào `AbpPermissionGrants`).</summary>
    public async Task<HttpClient> NguoiDungAsync(params string[] quyen)
    {
        var khoa = string.Join(",", quyen.Order(StringComparer.Ordinal));
        if (_client.TryGetValue(khoa, out var san))
        {
            return san;
        }

        var ten = "qa_rma_" + Guid.NewGuid().ToString("N")[..10];
        await using (var cmd = Ha.Nguon.CreateCommand(
            """
            insert into "AbpUsers"
            select (jsonb_populate_record(null::"AbpUsers", to_jsonb(u) || jsonb_build_object(
                        'Id', gen_random_uuid(),
                        'UserName', $1, 'NormalizedUserName', upper($1),
                        'Email', $1 || '@thu.invalid', 'NormalizedEmail', upper($1 || '@thu.invalid')))).*
            from "AbpUsers" u
            where u."NormalizedUserName" = 'ADMIN'
            returning "Id"
            """))
        {
            cmd.Parameters.AddWithValue(ten);
            var id = (Guid)(await cmd.ExecuteScalarAsync())!;
            foreach (var q in quyen)
            {
                await using var g = Ha.Nguon.CreateCommand(
                    """insert into "AbpPermissionGrants" ("Id","TenantId","Name","ProviderName","ProviderKey") values (gen_random_uuid(), null, $1, 'U', $2)""");
                g.Parameters.AddWithValue(q);
                g.Parameters.AddWithValue(id.ToString());
                await g.ExecuteNonQueryAsync();
            }
        }

        return _client.GetOrAdd(khoa, await TaoTuTokenAsync(ten));
    }

    private async Task<HttpClient> DangNhapAsync(string ten)
        => _client.TryGetValue(ten, out var san) ? san : _client.GetOrAdd(ten, await TaoTuTokenAsync(ten));

    private async Task<HttpClient> TaoTuTokenAsync(string ten)
    {
        using var noiDung = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["username"] = ten,
            ["password"] = eCommerceIdentityDataSeedContributor.AdminPassword,
            ["client_id"] = "eCommerce_App",
            ["client_secret"] = "1q2w3e*",
            ["scope"] = "eCommerce offline_access",
        });
        using var phanHoi = await AnDanh().PostAsync("/connect/token", noiDung);
        var chuoi = await phanHoi.Content.ReadAsStringAsync();
        Assert.True(phanHoi.StatusCode == HttpStatusCode.OK, $"/connect/token: HTTP {(int)phanHoi.StatusCode} {chuoi}");
        using var doc = JsonDocument.Parse(chuoi);
        return TaoClient(doc.RootElement.GetProperty("access_token").GetString());
    }

    private HttpClient TaoClient(string? token)
    {
        var client = new HttpClient { BaseAddress = Ha.DiaChiHttp, Timeout = TimeSpan.FromSeconds(90) };
        if (token is not null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        client.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        return client;
    }
}

/// <summary>
/// `SAL-006` lát `W30-2g` — **mặt HTTP** của `/api/v1/order-returns` trên Host thật (Kestrel, OpenIddict, quyền thật, PostgreSQL 17):
/// ma trận `200/401/403` (TC-32), cách ly tenant (TC-28), lịch sử (TC-26), danh sách lọc/phân trang, TC-49 (ii)(iii), `D-665`,
/// `D-667`, hai action không transaction, trường DTO mới. Dữ liệu gieo bằng đúng các hàm của <see cref="SalesOrderReturnHostTests"/>.
/// </summary>
[Collection("loyalty-host")]
public class SalesOrderReturnHostTestsHttp(TraHangHttpFixture fx) : IClassFixture<TraHangHttpFixture>
{
    private const string Goc = "/api/v1/order-returns";

    private readonly SalesOrderReturnHostTests _du = new(fx.Ha);

    // ── Tiện ích ──────────────────────────────────────────────────────────────────────────────────

    private sealed record PhanHoi(HttpStatusCode Status, JsonElement Body, string Tho)
    {
        public string? MaLoi => Body.ValueKind == JsonValueKind.Object && Body.TryGetProperty("error", out var e)
            ? e.GetProperty("code").GetString()
            : null;
    }

    private static async Task<PhanHoi> GuiAsync(
        HttpClient client, HttpMethod method, string url, object? than = null, string? maTuongQuan = null)
    {
        using var yeuCau = new HttpRequestMessage(method, url);
        if (than is not null)
        {
            yeuCau.Content = JsonContent.Create(than, than.GetType());
        }

        if (maTuongQuan is not null)
        {
            yeuCau.Headers.Add("X-Correlation-Id", maTuongQuan);
        }

        using var phanHoi = await client.SendAsync(yeuCau);
        var chuoi = await phanHoi.Content.ReadAsStringAsync();
        JsonElement body = default;
        if (chuoi.Length > 0 && chuoi[0] is '{' or '[')
        {
            using var doc = JsonDocument.Parse(chuoi);
            body = doc.RootElement.Clone();
        }

        return new PhanHoi(phanHoi.StatusCode, body, chuoi);
    }

    private static JsonElement Ok(PhanHoi kq)
    {
        Assert.True(kq.Status == HttpStatusCode.OK, $"HTTP {(int)kq.Status} {kq.Tho}");
        return kq.Body;
    }

    private static void Loi(PhanHoi kq, HttpStatusCode status, string ma)
        => Assert.True(kq.Status == status && kq.MaLoi == ma, $"Chờ {(int)status} {ma}, nhận HTTP {(int)kq.Status} {kq.Tho}");

    private async Task<PhanHoi> AdminAsync(HttpMethod method, string url, object? than = null, string? maTuongQuan = null)
        => await GuiAsync(await fx.AdminAsync(), method, url, than, maTuongQuan);

    private static List<Guid> CacId(JsonElement trang)
        => trang.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("id").GetGuid()).ToList();

    /// <summary>Toàn bộ trạng thái ghi của đường trả hàng: số phiếu, từng phiếu, số lần hoàn, số dòng lịch sử.</summary>
    private async Task<string> AnhAsync()
        => (string)(await _du.DocAsync("""
            select concat_ws('#',
                (select coalesce(string_agg(concat_ws('|', "Id", "Status", "GoodsStatus", "RefundStatus", "RefundedAmount"::bigint, "Version"),
                        ';' order by "Id"), '-') from "OrdReturns"),
                (select count(*) from "OrdRefunds"),
                (select count(*) from "OrdReturnHistory"))
            """))!;

    private async Task<long> DemAsync(string bang, Guid phieuId)
        => (long)(await _du.DocAsync($"""select count(*) from "{bang}" where "ReturnId" = $1""", phieuId))!;

    // ══ TC-32 — ma trận 200 / 401 / 403 ═══════════════════════════════════════════════════════════

    private static readonly string[] MoiQuyen =
    [
        eCommerceConsts.Permissions.Orders.Default,
        eCommerceConsts.Permissions.Orders.Manage,
        eCommerceConsts.Permissions.Orders.ReturnView,
        eCommerceConsts.Permissions.Orders.ReturnRequest,
        eCommerceConsts.Permissions.Orders.ReturnApprove,
        eCommerceConsts.Permissions.Orders.ReturnReceive,
        eCommerceConsts.Permissions.Orders.ReturnRefundManual,
        eCommerceConsts.Permissions.Payments.Default,
        eCommerceConsts.Permissions.Payments.Refund
    ];

    private sealed record Viec(HttpMethod Method, string Url, object? Than);

    private async Task<(Viec Viec, IAsyncDisposable? Don)> ChuanBiAsync(string route)
    {
        switch (route)
        {
            case "list":
            case "get":
            case "history":
            case "cancel":
            case "approve":
            case "reject":
            {
                var (donId, dongId, khoId, _) = await _du.GieoDonDaGiaoAsync();
                var p = await _du.TaoQuaDichVuAsync(donId, dongId, khoId, 2);
                var lyDo = new LyDoTraHangInput { LyDo = "Khách đổi ý" };
                return (route switch
                {
                    "list" => new Viec(HttpMethod.Get, $"{Goc}?orderId={donId}", null),
                    "get" => new Viec(HttpMethod.Get, $"{Goc}/{p.Id}", null),
                    "history" => new Viec(HttpMethod.Get, $"{Goc}/{p.Id}/history", null),
                    "approve" => new Viec(HttpMethod.Post, $"{Goc}/{p.Id}/approve", null),
                    _ => new Viec(HttpMethod.Post, $"{Goc}/{p.Id}/{route}", lyDo)
                }, null);
            }

            case "create":
            {
                var (donId, dongId, khoId, _) = await _du.GieoDonDaGiaoAsync();
                return (new Viec(HttpMethod.Post, Goc, SalesOrderReturnHostTests.YeuCau(donId, dongId, khoId, 1)), null);
            }

            case "receipt":
            {
                var p = await _du.GieoPhieuDaDuyetAsync(2);
                return (new Viec(HttpMethod.Post, $"{Goc}/{p.PhieuId}/receipt",
                    SalesOrderReturnHostTests.DotNhan(1, (p.Dong[0], 2, "Restock"))), null);
            }

            default:
            {
                var p = await _du.GieoPhieuDaNhanDuAsync(daThu: 300_000m);
                switch (route)
                {
                    case "manual":
                        return (new Viec(HttpMethod.Post, $"{Goc}/{p.PhieuId}/refund/manual", SalesOrderReturnHostTests.Hoan(1, 1_000m)), null);
                    case "settle":
                        return (new Viec(HttpMethod.Post, $"{Goc}/{p.PhieuId}/refund/settle", new ChotTienHoanInput { LyDo = "Khách bỏ" }), null);
                    case "refund":
                        var cong = await _du.BatCongAsync();
                        return (new Viec(HttpMethod.Post, $"{Goc}/{p.PhieuId}/refund", SalesOrderReturnHostTests.QuaCong(1, 1_000m)), cong);
                    default:
                        await _du.GoiAsync(s => s.ChotTienHoanAsync(p.PhieuId, new ChotTienHoanInput { LyDo = "Khách bỏ" }));
                        return (new Viec(HttpMethod.Post, $"{Goc}/{p.PhieuId}/close", null), null);
                }
            }
        }
    }

    /// <summary>
    /// Mỗi route: ẩn danh `401`; có **mọi quyền khác** mà thiếu đúng quyền của route `403`; có quyền của route mà thiếu quyền cấp class
    /// `Orders` `403`; cả ba không ghi gì; đúng hai quyền (`Orders` + quyền của route) `200`.
    /// </summary>
    [Theory]
    [InlineData("list", eCommerceConsts.Permissions.Orders.ReturnView)]
    [InlineData("get", eCommerceConsts.Permissions.Orders.ReturnView)]
    [InlineData("history", eCommerceConsts.Permissions.Orders.ReturnView)]
    [InlineData("create", eCommerceConsts.Permissions.Orders.ReturnRequest)]
    [InlineData("cancel", eCommerceConsts.Permissions.Orders.ReturnRequest)]
    [InlineData("approve", eCommerceConsts.Permissions.Orders.ReturnApprove)]
    [InlineData("reject", eCommerceConsts.Permissions.Orders.ReturnApprove)]
    [InlineData("close", eCommerceConsts.Permissions.Orders.ReturnApprove)]
    [InlineData("receipt", eCommerceConsts.Permissions.Orders.ReturnReceive)]
    [InlineData("manual", eCommerceConsts.Permissions.Orders.ReturnRefundManual)]
    [InlineData("settle", eCommerceConsts.Permissions.Orders.ReturnRefundManual)]
    [InlineData("refund", eCommerceConsts.Permissions.Payments.Refund)]
    public async Task TC32_ma_tran_401_403_200(string route, string quyen)
    {
        var (viec, don) = await ChuanBiAsync(route);
        await using var donDep = don;
        var thieuDung = await fx.NguoiDungAsync(MoiQuyen.Where(q => q != quyen).ToArray());
        var thieuClass = await fx.NguoiDungAsync(quyen);
        var du = await fx.NguoiDungAsync(eCommerceConsts.Permissions.Orders.Default, quyen);
        var truoc = await AnhAsync();

        var tuChoi = new List<int>();
        foreach (var client in new[] { fx.AnDanh(), thieuDung, thieuClass })
        {
            tuChoi.Add((int)(await GuiAsync(client, viec.Method, viec.Url, viec.Than)).Status);
        }

        Assert.Equal([401, 403, 403], tuChoi);
        Assert.Equal(truoc, await AnhAsync());

        var body = Ok(await GuiAsync(du, viec.Method, viec.Url, viec.Than));

        if (viec.Method == HttpMethod.Post)
        {
            Assert.NotEqual(truoc, await AnhAsync());
            Assert.NotEqual(Guid.Empty, body.GetProperty("id").GetGuid());
        }
        else
        {
            Assert.Equal(truoc, await AnhAsync());
            Assert.True(route == "get" ? body.TryGetProperty("returnNumber", out _) : body.GetProperty("totalCount").GetInt64() >= 1);
        }
    }

    [Fact]
    public async Task TC32_route_quy_uoc_api_app_khong_con__swagger_co_dung_12_route_v1()
    {
        var swagger = Ok(await AdminAsync(HttpMethod.Get, "/swagger/v1/swagger.json"));
        var duong = swagger.GetProperty("paths").EnumerateObject().ToList();

        var v1 = duong.Where(p => p.Name.StartsWith(Goc, StringComparison.Ordinal))
            .SelectMany(p => p.Value.EnumerateObject().Select(op => $"{op.Name.ToUpperInvariant()} {p.Name[Goc.Length..]}"))
            .Order(StringComparer.Ordinal).ToList();

        Assert.Equal(
            new[]
            {
                "GET ", "GET /{id}", "GET /{id}/history", "POST ", "POST /{id}/approve", "POST /{id}/cancel", "POST /{id}/close",
                "POST /{id}/receipt", "POST /{id}/refund", "POST /{id}/refund/manual", "POST /{id}/refund/settle", "POST /{id}/reject"
            }.Order(StringComparer.Ordinal),
            v1);
        Assert.DoesNotContain(duong, p => p.Name.StartsWith("/api/app/order-return", StringComparison.OrdinalIgnoreCase));
    }

    // ══ Danh sách: lọc + phân trang ═══════════════════════════════════════════════════════════════

    /// <summary>
    /// Bốn phiếu của bốn đơn, ngày tạo 01..04/03/2026 (UTC 03:00): `[0]` Requested · `[1]` Approved · `[2]` Cancelled ·
    /// `[3]` Received + đã chốt tiền (hàng `Received`, tiền `Succeeded`).
    /// </summary>
    private async Task<(List<Guid> Phieu, List<Guid> Don)> GieoBonPhieuAsync()
    {
        var phieu = new List<Guid>();
        var don = new List<Guid>();

        var nhan = await _du.GieoPhieuDaNhanDuAsync(daThu: 300_000m);       // lần gieo đầu dọn phiếu của ca trước
        await _du.GoiAsync(s => s.GhiNhanHoanTienAsync(nhan.PhieuId, SalesOrderReturnHostTests.Hoan(1, 1_000m)));
        await _du.GoiAsync(s => s.ChotTienHoanAsync(nhan.PhieuId, new ChotTienHoanInput { LyDo = "Khách bỏ" }));      // đã hoàn một phần ⇒ `Succeeded`
        _du._giuPhieuCu = true;

        for (var i = 0; i < 3; i++)
        {
            var (donId, dongId, khoId, _) = await _du.GieoDonDaGiaoAsync();
            var p = await _du.TaoQuaDichVuAsync(donId, dongId, khoId, 1);
            phieu.Add(p.Id);
            don.Add(donId);
        }

        await _du.GoiAsync(s => s.DuyetAsync(phieu[1]));
        await _du.GoiAsync(s => s.HuyAsync(phieu[2], new LyDoTraHangInput { LyDo = "Khách đổi ý" }));
        phieu.Add(nhan.PhieuId);
        don.Add(nhan.DonId);

        for (var i = 0; i < phieu.Count; i++)
        {
            await _du.DocAsync("""update "OrdReturns" set "CreationTime" = $2 where "Id" = $1""",
                phieu[i], new DateTime(2026, 3, i + 1, 3, 0, 0, DateTimeKind.Utc));
        }

        return (phieu, don);
    }

    [Fact]
    public async Task DanhSach_mac_dinh_moi_nhat_truoc__phan_trang__loc_don__loc_ba_truc_va_ngay()
    {
        var (p, don) = await GieoBonPhieuAsync();

        async Task<(long Tong, List<Guid> Id)> LayAsync(string query)
        {
            var body = Ok(await AdminAsync(HttpMethod.Get, Goc + query));
            return (body.GetProperty("totalCount").GetInt64(), CacId(body));
        }

        async Task KiemAsync(string query, long tong, params Guid[] ids)
        {
            var kq = await LayAsync(query);
            Assert.True(kq.Tong == tong && kq.Id.SequenceEqual(ids),
                $"`{query}`: chờ {tong} [{string.Join(",", ids)}], nhận {kq.Tong} [{string.Join(",", kq.Id)}]");
        }

        await KiemAsync("", 4, p[3], p[2], p[1], p[0]);
        await KiemAsync("?pageSize=3", 4, p[3], p[2], p[1]);
        await KiemAsync("?page=2&pageSize=3", 4, p[0]);
        await KiemAsync("?page=9&pageSize=3", 4);
        await KiemAsync("?page=0&pageSize=0", 4, p[3], p[2], p[1], p[0]);
        await KiemAsync($"?orderId={don[1]}", 1, p[1]);
        await KiemAsync($"?orderId={Guid.NewGuid()}", 0);
        await KiemAsync("?status=approved", 1, p[1]);
        await KiemAsync("?status=Requested", 1, p[0]);
        await KiemAsync("?goodsStatus=Received", 1, p[3]);
        await KiemAsync("?goodsStatus=Awaiting", 3, p[2], p[1], p[0]);
        await KiemAsync("?refundStatus=Succeeded", 1, p[3]);
        await KiemAsync("?refundStatus=NotRequired", 1, p[2]);
        await KiemAsync("?refundStatus=Pending", 2, p[1], p[0]);
        await KiemAsync("?refundStatus=Pending&status=Approved&goodsStatus=Awaiting", 1, p[1]);
        await KiemAsync("?refundStatus=Succeeded&status=Approved", 0);
        await KiemAsync("?fromUtc=2026-03-02T03:00:00Z&toUtc=2026-03-03T03:00:00Z", 2, p[2], p[1]);      // tính cả hai đầu
        await KiemAsync("?fromUtc=2026-03-02T03:00:01Z", 2, p[3], p[2]);
        await KiemAsync("?toUtc=2026-03-02T02:59:59Z", 1, p[0]);
        await KiemAsync("?fromUtc=2026-03-02T03:00:00&toUtc=2026-03-02T03:00:00", 1, p[1]);             // không ghi `Z` vẫn là UTC
        await KiemAsync("?fromUtc=2026-03-02T10:00:00%2B07:00&toUtc=2026-03-02T10:00:00%2B07:00", 1, p[1]);
    }

    [Fact]
    public async Task DanhSach_hai_phieu_cung_gio_tao__tung_trang_mot_dong_khong_lap_khong_mat()
    {
        var (p, _) = await GieoBonPhieuAsync();
        await _du.DocAsync("""update "OrdReturns" set "CreationTime" = $1""", new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc));

        var thay = new List<Guid>();
        for (var trang = 1; trang <= 4; trang++)
        {
            thay.AddRange(CacId(Ok(await AdminAsync(HttpMethod.Get, $"{Goc}?page={trang}&pageSize=1"))));
        }

        Assert.Equal(p.Order(), thay.Order());
    }

    /// <summary>Tên lạ ⇒ `400`, không lặng lẽ bỏ hoặc đổi bộ lọc (`Approved,Rejected` không phải một tên trạng thái).</summary>
    [Theory]
    [InlineData("status=KhongCo")]
    [InlineData("status=99")]
    [InlineData("goodsStatus=KhongCo")]
    [InlineData("refundStatus=KhongCo")]
    [InlineData("status=Approved,Rejected")]
    [InlineData("refundStatus=Pending,Processing")]
    public async Task DanhSach_ten_trang_thai_la__400(string query)
    {
        var kq = await AdminAsync(HttpMethod.Get, $"{Goc}?{query}");

        Assert.True(kq.Status == HttpStatusCode.BadRequest, $"`{query}`: HTTP {(int)kq.Status} {kq.Tho}");
    }

    // ══ TC-28 — cách ly tenant ════════════════════════════════════════════════════════════════════

    private async Task ChuyenSangTenantAsync(Guid phieuId, Guid tenant)
    {
        foreach (var sql in new[]
                 {
                     """update "OrdReturns" set "TenantId" = $2 where "Id" = $1""",
                     """update "OrdReturnLines" set "TenantId" = $2 where "ReturnId" = $1""",
                     """update "OrdReturnHistory" set "TenantId" = $2 where "ReturnId" = $1""",
                     """update "OrdRefunds" set "TenantId" = $2 where "ReturnId" = $1"""
                 })
        {
            await _du.DocAsync(sql, phieuId, tenant);
        }
    }

    [Fact]
    public async Task TC28_phieu_tenant_khac__404_o_doc_va_ghi__khong_lo_trong_danh_sach__va_chieu_nguoc_lai()
    {
        var (donId, dongId, khoId, _) = await _du.GieoDonDaGiaoAsync();
        var cuaMinh = await _du.TaoQuaDichVuAsync(donId, dongId, khoId, 1);
        _du._giuPhieuCu = true;
        var (don2, dong2, kho2, _) = await _du.GieoDonDaGiaoAsync();
        var cuaHo = await _du.TaoQuaDichVuAsync(don2, dong2, kho2, 1);
        var tenant = Guid.NewGuid();
        await ChuyenSangTenantAsync(cuaHo.Id, tenant);
        var truoc = await AnhAsync();

        // Chiều 1: người của host không đọc được phiếu của tenant (`404`, không `403`).
        foreach (var url in new[] { $"{Goc}/{cuaHo.Id}", $"{Goc}/{cuaHo.Id}/history", $"{Goc}/{Guid.NewGuid()}/history" })
        {
            var kq = await AdminAsync(HttpMethod.Get, url);
            Assert.True(kq.Status == HttpStatusCode.NotFound, $"GET {url}: HTTP {(int)kq.Status} {kq.Tho}");
        }

        // Thao tác ghi: trả lời y như phiếu không tồn tại (không lộ là phiếu có thật) và không ghi gì.
        foreach (var (hanhDong, than) in new (string, object?)[] { ("approve", null), ("cancel", new LyDoTraHangInput { LyDo = "Khách đổi ý" }) })
        {
            var cua = await AdminAsync(HttpMethod.Post, $"{Goc}/{cuaHo.Id}/{hanhDong}", than);
            var khongCo = await AdminAsync(HttpMethod.Post, $"{Goc}/{Guid.NewGuid()}/{hanhDong}", than);
            foreach (var kq in new[] { cua, khongCo })
            {
                Assert.True(kq.Status == HttpStatusCode.NotFound && kq.MaLoi is null, $"POST {hanhDong}: HTTP {(int)kq.Status} {kq.Tho}");
            }
        }

        var danhSachHost = Ok(await AdminAsync(HttpMethod.Get, Goc));
        Assert.Equal([cuaMinh.Id], CacId(danhSachHost));
        // `D-680` (6): danh sách mang số đơn gốc.
        Assert.False(string.IsNullOrWhiteSpace(danhSachHost.GetProperty("items")[0].GetProperty("orderNumber").GetString()));
        Assert.Equal(0L, Ok(await AdminAsync(HttpMethod.Get, $"{Goc}?orderId={don2}")).GetProperty("totalCount").GetInt64());
        Assert.Equal(truoc, await AnhAsync());

        // Chiều 2: người của tenant (quyền thật trong tenant đó) chỉ thấy phiếu của tenant.
        var nguoiId = Guid.NewGuid();
        foreach (var q in new[] { eCommerceConsts.Permissions.Orders.Default, eCommerceConsts.Permissions.Orders.ReturnView })
        {
            await _du.DocAsync("""
                insert into "AbpPermissionGrants" ("Id","TenantId","Name","ProviderName","ProviderKey") values (gen_random_uuid(), $1, $2, 'U', $3)
                """, tenant, q, nguoiId.ToString());
        }

        using var scope = fx.Ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        using var doiTenant = sp.GetRequiredService<ICurrentTenant>().Change(tenant);
        using var doiNguoi = sp.GetRequiredService<ICurrentPrincipalAccessor>().Change(
            new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(
                [new System.Security.Claims.Claim(AbpClaimTypes.UserId, nguoiId.ToString())], "qa-w302g")));
        var sut = sp.GetRequiredService<IOrderReturnAppService>();

        var trang = await sut.GetPagedAsync(new OrderReturnListInput());
        Assert.Equal((1L, cuaHo.Id), (trang.TotalCount, Assert.Single(trang.Items).Id));
        // Đơn gốc vẫn của host (chỉ phiếu được chuyển tenant): truy vấn số đơn giữ tenant filter nên không đọc ra.
        Assert.Null(trang.Items[0].OrderNumber);
        await Assert.ThrowsAnyAsync<EntityNotFoundException>(() => sut.GetAsync(cuaMinh.Id));
        await Assert.ThrowsAnyAsync<EntityNotFoundException>(() => sut.GetHistoryAsync(cuaMinh.Id, new()));
        Assert.Equal(cuaHo.Id, (await sut.GetAsync(cuaHo.Id)).Id);
    }

    // ══ Lịch sử: TC-26, CorrelationId (`D-666`) ═══════════════════════════════════════════════════

    private async Task<string> DongLichSuAsync(Guid phieuId, Guid[] chi)
        => (string)(await _du.DocAsync("""
            select coalesce(string_agg(h::text, ';' order by h."Id"), '') from "OrdReturnHistory" h
            where h."ReturnId" = $1 and h."Id" = any($2)
            """, phieuId, chi))!;

    [Fact]
    public async Task TC26_lich_su_moi_nhat_truoc__phan_trang__khong_co_duong_sua_xoa__dong_cu_khong_doi()
    {
        var (donId, dongId, khoId, _) = await _du.GieoDonDaGiaoAsync();
        // 100 ký tự qua HTTP trên PostgreSQL thật: cột chỉ nhận 64 ⇒ phải cắt, không được vỡ `22001` (`D-666`).
        var ma = string.Concat(Enumerable.Repeat("0123456789", 10));
        var taoBody = Ok(await AdminAsync(HttpMethod.Post, Goc, SalesOrderReturnHostTests.YeuCau(donId, dongId, khoId, 2), ma));
        var id = taoBody.GetProperty("id").GetGuid();
        var dongPhieu = taoBody.GetProperty("lines")[0].GetProperty("id").GetGuid();
        Ok(await AdminAsync(HttpMethod.Post, $"{Goc}/{id}/approve", maTuongQuan: ma));

        var chi = Ok(await AdminAsync(HttpMethod.Get, $"{Goc}/{id}/history")).GetProperty("items").EnumerateArray()
            .Select(x => x.GetProperty("id").GetGuid()).ToArray();
        var cu = await DongLichSuAsync(id, chi);
        Assert.NotEmpty(cu);

        Ok(await AdminAsync(HttpMethod.Post, $"{Goc}/{id}/receipt", SalesOrderReturnHostTests.DotNhan(1, (dongPhieu, 2, "Restock")), ma));
        Ok(await AdminAsync(HttpMethod.Post, $"{Goc}/{id}/refund/manual", SalesOrderReturnHostTests.Hoan(1, 200_000m), ma));
        Ok(await AdminAsync(HttpMethod.Post, $"{Goc}/{id}/close", maTuongQuan: ma));

        foreach (var method in new[] { HttpMethod.Put, HttpMethod.Delete, HttpMethod.Patch, HttpMethod.Post })
        {
            var kq = await AdminAsync(method, $"{Goc}/{id}/history", new { reasonCode = "SUA" });
            Assert.True(kq.Status is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed, $"{method}: HTTP {(int)kq.Status}");
        }

        Assert.Equal(cu, await DongLichSuAsync(id, chi));

        var tatCa = Ok(await AdminAsync(HttpMethod.Get, $"{Goc}/{id}/history"));
        var muc = tatCa.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(await DemAsync("OrdReturnHistory", id), tatCa.GetProperty("totalCount").GetInt64());
        Assert.True(muc.Count > chi.Length);
        var moc = muc.Select(x => (Luc: x.GetProperty("occurredAtUtc").GetDateTime(), Ban: x.GetProperty("versionAfter").GetInt64())).ToList();
        Assert.Equal(moc.OrderByDescending(x => x.Luc).ThenByDescending(x => x.Ban).ToList(), moc);
        Assert.Contains(muc, x => (x.GetProperty("axis").GetString(), x.GetProperty("fromStatus").GetString(), x.GetProperty("toStatus").GetString())
                                  == ("Lifecycle", "Requested", "Approved"));
        Assert.Contains(muc, x => (x.GetProperty("axis").GetString(), x.GetProperty("toStatus").GetString()) == ("Goods", "Received"));
        Assert.Contains(muc, x => (x.GetProperty("axis").GetString(), x.GetProperty("toStatus").GetString()) == ("Refund", "Succeeded"));
        Assert.All(muc, x => Assert.Equal(ma[..64], x.GetProperty("correlationId").GetString()));
        Assert.Equal($"{ma[..64]}|{ma[..64]}", await _du.DocAsync("""
            select concat_ws('|', p."CorrelationId", f."CorrelationId") from "OrdReturns" p join "OrdRefunds" f on f."ReturnId" = p."Id"
            where p."Id" = $1
            """, id));

        var giua = Ok(await AdminAsync(HttpMethod.Get, $"{Goc}/{id}/history?skipCount=1&maxResultCount=2"));
        Assert.Equal(muc.Count, giua.GetProperty("totalCount").GetInt64());
        Assert.Equal(muc.Skip(1).Take(2).Select(x => x.GetProperty("id").GetGuid()), CacId(giua));
    }

    // ══ TC-49 (ii)(iii) ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task TC49_ii_POST_tra_vuot_so_da_mua__don_chua_co_phieu__400_Sales_0011__0_phieu_moi()
    {
        var (donId, dongId, khoId, _) = await _du.GieoDonDaGiaoAsync();
        Assert.Equal(0L, await _du.DemPhieuAsync(donId));

        var kq = await AdminAsync(HttpMethod.Post, Goc, SalesOrderReturnHostTests.YeuCau(donId, dongId, khoId, 4));

        Loi(kq, HttpStatusCode.BadRequest, "eCommerce:Sales:0011");
        Assert.Equal(0L, await _du.DemPhieuAsync(donId));
        Assert.Equal(0, await _du.DaGiuAsync(dongId));
    }

    [Fact]
    public async Task TC49_iii_POST_duyet_lan_hai__409_Sales_0010__phieu_khong_doi()
    {
        var (donId, dongId, khoId, _) = await _du.GieoDonDaGiaoAsync();
        var p = await _du.TaoQuaDichVuAsync(donId, dongId, khoId, 1);
        Ok(await AdminAsync(HttpMethod.Post, $"{Goc}/{p.Id}/approve"));
        var truoc = await AnhAsync();

        var kq = await AdminAsync(HttpMethod.Post, $"{Goc}/{p.Id}/approve");

        Loi(kq, HttpStatusCode.Conflict, "eCommerce:Sales:0010");
        Assert.Equal(truoc, await AnhAsync());
    }

    // ══ `D-665`, `D-667` ══════════════════════════════════════════════════════════════════════════

    private async Task ThemGiaoDichDaThuAsync(Guid donId, decimal tien)
    {
        var gdId = Guid.NewGuid();
        await _du.TrongUowAsync(async sp =>
        {
            var gd = new PaymentTransaction(gdId, "vnpay", "MR-" + gdId.ToString("N")[..12], tien) { OrderId = donId };
            Assert.True(gd.MarkSucceeded("VNP-" + gdId.ToString("N")[..10], "K-" + gdId, "{}", DateTime.UtcNow));
            await sp.GetRequiredService<IRepository<PaymentTransaction, Guid>>().InsertAsync(gd, autoSave: true);
            return true;
        });
    }

    private async Task<long> DemDongHoanCongAsync(Guid donId)
        => (long)(await _du.DocAsync("""
            select count(*) from "PayRefunds" r join "PayTransactions" t on t."Id" = r."PaymentTransactionId" where t."OrderId" = $1
            """, donId))!;

    [Fact]
    public async Task D665_don_hai_giao_dich_da_thu__POST_hoan_tay_va_qua_cong__409_Payment_0012__0_dong()
    {
        var p = await _du.GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await ThemGiaoDichDaThuAsync(p.DonId, 300_000m);
        await using var cong = await _du.BatCongAsync();
        var truoc = await AnhAsync();

        Loi(await AdminAsync(HttpMethod.Post, $"{Goc}/{p.PhieuId}/refund/manual", SalesOrderReturnHostTests.Hoan(1, 1_000m)),
            HttpStatusCode.Conflict, "eCommerce:Payment:0012");
        Loi(await AdminAsync(HttpMethod.Post, $"{Goc}/{p.PhieuId}/refund", SalesOrderReturnHostTests.QuaCong(1, 1_000m)),
            HttpStatusCode.Conflict, "eCommerce:Payment:0012");

        Assert.Equal(truoc, await AnhAsync());
        Assert.Equal(0L, await DemAsync("OrdRefunds", p.PhieuId));
        Assert.Equal(0L, await DemDongHoanCongAsync(p.DonId));
        Assert.Equal(0, fx.Ha.CongHoan.SoLanHoan);
    }

    /// <summary>
    /// Hai phiếu cùng một giao dịch (khác khoá phiếu) đều đọc "còn 300.000" rồi cùng chờ khoá giao dịch do ca này giữ ⇒ bên vào sau
    /// vượt trần **lúc port kiểm** (`Payment:0002`) và phải ra `409 Return:0007`, không `403`.
    /// </summary>
    [Fact]
    public async Task D667_hai_POST_hoan_tay_chen_nhau__mot_200__ben_thua_409_Return_0007()
    {
        var dau = await _du.GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        _du._giuPhieuCu = true;
        var sau = await _du.GieoPhieuDaNhanDuAsync();
        // Một đơn không tạo được hai phiếu qua API; dời phiếu thứ hai sang đơn đầu để hai bên tranh cùng một giao dịch.
        await _du.DocAsync("""update "OrdReturns" set "OrderId" = $2 where "Id" = $1""", sau.PhieuId, dau.DonId);
        var admin = await fx.AdminAsync();

        Task<PhanHoi>[] goi;
        var khoa = fx.Ha.Di.GetRequiredService<Volo.Abp.DistributedLocking.IAbpDistributedLock>();
        await using (var giu = await khoa.TryAcquireAsync($"payments:refund:{dau.GiaoDichId}", TimeSpan.FromSeconds(5)))
        {
            Assert.NotNull(giu);
            goi = new[] { dau.PhieuId, sau.PhieuId }
                .Select(id => GuiAsync(admin, HttpMethod.Post, $"{Goc}/{id}/refund/manual", SalesOrderReturnHostTests.Hoan(1, 200_000m)))
                .ToArray();
            await Task.Delay(TimeSpan.FromSeconds(4));
            Assert.All(goi, x => Assert.False(x.IsCompleted, "Request xong khi khoá giao dịch đang bị giữ ⇒ ca này không dựng được cuộc đua."));
        }

        var kq = await Task.WhenAll(goi);

        Assert.Equal([200, 409], kq.Select(x => (int)x.Status).Order());
        Assert.Equal("eCommerce:Return:0007", kq.Single(x => x.Status == HttpStatusCode.Conflict).MaLoi);
        Assert.Equal(1L, await DemDongHoanCongAsync(dau.DonId));
        Assert.Equal(1L, await DemAsync("OrdRefunds", dau.PhieuId) + await DemAsync("OrdRefunds", sau.PhieuId));
    }

    // ══ Hai action không transaction ══════════════════════════════════════════════════════════════

    /// <summary>
    /// Đọc UoW đang mở **trong lúc request chạy**: tạo phiếu qua dòng log `[S14-API-TAO]`, hoàn qua cổng ngay trong lời gọi cổng.
    /// Đối chứng: hoàn tay (action thường) phải đọc ra `true`, nếu không thì phép đo này vô nghĩa.
    /// </summary>
    [Fact]
    public async Task Tao_phieu_va_hoan_qua_cong__UoW_cua_request_khong_transaction__hoan_tay_thi_co()
    {
        var (donId, dongId, khoId, _) = await _du.GieoDonDaGiaoAsync();
        var truocTao = fx.Ha.NhatKy.Tim("[S14-API-TAO]").Count;
        Ok(await AdminAsync(HttpMethod.Post, Goc, SalesOrderReturnHostTests.YeuCau(donId, dongId, khoId, 1)));
        var tao = fx.Ha.NhatKy.Tim("[S14-API-TAO]").Skip(truocTao).ToList();
        Assert.Equal((bool?)false, Assert.Single(tao).UowCoTransaction);

        var p = await _du.GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        bool? lucGoiCong = null;
        var daGoi = false;
        await using var cong = await _du.BatCongAsync(() =>
        {
            daGoi = true;
            lucGoiCong = fx.Ha.NhatKy.DocUow!();
            return Task.FromResult(new RefundResult { DaHoanThat = true, MaPhanHoi = "00", MaGiaoDichHoan = "VNP-UOW" });
        });
        Ok(await AdminAsync(HttpMethod.Post, $"{Goc}/{p.PhieuId}/refund", SalesOrderReturnHostTests.QuaCong(1, 1_000m)));
        Assert.True(daGoi);
        Assert.Equal((bool?)false, lucGoiCong);

        var truocTay = fx.Ha.NhatKy.Tim("[PAY-HOAN-TAY]").Count;
        Ok(await AdminAsync(HttpMethod.Post, $"{Goc}/{p.PhieuId}/refund/manual", SalesOrderReturnHostTests.Hoan(2, 1_000m)));
        Assert.Equal((bool?)true, Assert.Single(fx.Ha.NhatKy.Tim("[PAY-HOAN-TAY]").Skip(truocTay)).UowCoTransaction);
    }

    // ══ Trường DTO mới ════════════════════════════════════════════════════════════════════════════

    private async Task<(bool Bat, bool HetLuot)> CoCongAsync(Guid phieuId)
    {
        var mot = Ok(await AdminAsync(HttpMethod.Get, $"{Goc}/{phieuId}"));
        var trongDs = Ok(await AdminAsync(HttpMethod.Get, Goc)).GetProperty("items").EnumerateArray()
            .Single(x => x.GetProperty("id").GetGuid() == phieuId);
        var kq = (mot.GetProperty("gatewayRefundEnabled").GetBoolean(), mot.GetProperty("gatewayRefundAttemptsExhausted").GetBoolean());
        Assert.Equal(kq, (trongDs.GetProperty("gatewayRefundEnabled").GetBoolean(), trongDs.GetProperty("gatewayRefundAttemptsExhausted").GetBoolean()));
        return kq;
    }

    private static List<(int Lan, string Cach, string Trang, string? ChungTu)> CacLan(JsonElement phieu)
        => phieu.GetProperty("refunds").EnumerateArray()
            .Select(x => (x.GetProperty("attemptNo").GetInt32(), x.GetProperty("method").GetString()!, x.GetProperty("status").GetString()!,
                x.GetProperty("evidenceReference").GetString()))
            .ToList();

    [Fact]
    public async Task DTO_co_bat_tat__het_luot_cong_sau_3_lan_tu_choi__409_400__chi_hoan_tay_co_so_chung_tu__log_het_luot()
    {
        var p = await _du.GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        Assert.Equal((false, false), await CoCongAsync(p.PhieuId));
        Loi(await AdminAsync(HttpMethod.Post, $"{Goc}/{p.PhieuId}/refund", SalesOrderReturnHostTests.QuaCong(1, 1_000m)),
            HttpStatusCode.Conflict, "eCommerce:Return:0015");

        await using (await _du.BatCongAsync(SalesOrderReturnHostTests.CongTra(daHoan: false, "94")))
        {
            Assert.Equal((true, false), await CoCongAsync(p.PhieuId));
            for (var lan = 1; lan <= 3; lan++)
            {
                Assert.Equal((true, false), await CoCongAsync(p.PhieuId));
                Loi(await AdminAsync(HttpMethod.Post, $"{Goc}/{p.PhieuId}/refund", SalesOrderReturnHostTests.QuaCong(lan, 1_000m)),
                    HttpStatusCode.Conflict, "eCommerce:Return:0016");
            }

            Assert.Equal((true, true), await CoCongAsync(p.PhieuId));
            Loi(await AdminAsync(HttpMethod.Post, $"{Goc}/{p.PhieuId}/refund", SalesOrderReturnHostTests.QuaCong(4, 1_000m)),
                HttpStatusCode.BadRequest, "eCommerce:Return:0010");
            Assert.Equal(3, fx.Ha.CongHoan.SoLanHoan);
        }

        // `D-672`: hết lượt chỉ để lại log cảnh báo.
        var log = Assert.Single(fx.Ha.NhatKy.Tim("[SAL-006-HET-LUOT-CONG]"), d => d.Noi.Contains(p.PhieuId.ToString(), StringComparison.Ordinal));
        Assert.Equal(Microsoft.Extensions.Logging.LogLevel.Warning, log.Muc);

        // Cờ tắt không làm mất dấu "hết lượt"; hoàn tay không mở lại lượt.
        Assert.Equal((false, true), await CoCongAsync(p.PhieuId));
        var body = Ok(await AdminAsync(HttpMethod.Post, $"{Goc}/{p.PhieuId}/refund/manual", SalesOrderReturnHostTests.Hoan(4, 1_000m, "UNC-4")));
        Assert.True(body.GetProperty("gatewayRefundAttemptsExhausted").GetBoolean());
        Assert.Equal(
            [(1, "Original", "Failed", null), (2, "Original", "Failed", null), (3, "Original", "Failed", null), (4, "Manual", "Succeeded", "UNC-4")],
            CacLan(body));
    }

    [Theory]
    [InlineData("VNP-MA-HOAN")]
    [InlineData(null)]      // cổng không trả mã hoàn: cột bằng chứng trong DB là con trỏ `PayRefunds:…`, DTO không được lộ ra
    public async Task DTO_lan_hoan_qua_cong_thanh_cong__EvidenceReference_null(string? maHoan)
    {
        var p = await _du.GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await using var cong = await _du.BatCongAsync(SalesOrderReturnHostTests.CongTra(daHoan: true, "00", maHoan));

        var body = Ok(await AdminAsync(HttpMethod.Post, $"{Goc}/{p.PhieuId}/refund", SalesOrderReturnHostTests.QuaCong(1, 200_000m)));

        Assert.Equal([(1, "Original", "Succeeded", null)], CacLan(body));
        Assert.Equal(maHoan, body.GetProperty("refunds")[0].GetProperty("providerRefundId").GetString());
        Assert.Equal(("Succeeded", 200_000m), (body.GetProperty("refundStatus").GetString(), body.GetProperty("refundedAmount").GetDecimal()));
        Assert.Equal(maHoan is null, ((string)(await _du.DocAsync(
            """select coalesce("EvidenceReference", '') from "OrdRefunds" where "ReturnId" = $1""", p.PhieuId))!).StartsWith("PayRefunds:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task POST_hoan_qua_cong_khong_ro_ket_qua__502_Return_0009()
    {
        var p = await _du.GieoPhieuDaNhanDuAsync(daThu: 300_000m);
        await using var cong = await _du.BatCongAsync(SalesOrderReturnHostTests.CongTra(daHoan: false, null));

        Loi(await AdminAsync(HttpMethod.Post, $"{Goc}/{p.PhieuId}/refund", SalesOrderReturnHostTests.QuaCong(1, 1_000m)),
            HttpStatusCode.BadGateway, "eCommerce:Return:0009");
    }

    [Fact]
    public async Task DTO_tien_thue_va_so_da_mua__phieu_cu_sai_tien_thi_TaxAmount_null()
    {
        var (donId, dongId, khoId, _) = await _du.GieoDonDaGiaoAsync();
        await _du.DocAsync("""update "OrdOrders" set "DiscountTotal" = 10000, "TaxTotal" = 29000 where "Id" = $1""", donId);

        var tao = Ok(await AdminAsync(HttpMethod.Post, Goc, SalesOrderReturnHostTests.YeuCau(donId, dongId, khoId, 3)));
        var id = tao.GetProperty("id").GetGuid();

        Assert.Equal((29_000m, 319_000m), (tao.GetProperty("taxRefundedAmount").GetDecimal(), tao.GetProperty("refundProposedAmount").GetDecimal()));
        var dong = tao.GetProperty("lines")[0];
        Assert.Equal((29_000m, 3), (dong.GetProperty("taxAmount").GetDecimal(), dong.GetProperty("orderLineQuantity").GetInt32()));
        Assert.Equal(0, tao.GetProperty("refunds").GetArrayLength());
        Assert.False(tao.GetProperty("alreadyExists").GetBoolean());

        await _du.DocAsync("""update "OrdReturnLines" set "OrderTaxAllocatedSnapshot" = null where "ReturnId" = $1""", id);

        var cu = Ok(await AdminAsync(HttpMethod.Get, $"{Goc}/{id}"));
        Assert.Equal(JsonValueKind.Null, cu.GetProperty("lines")[0].GetProperty("taxAmount").ValueKind);
    }
}
