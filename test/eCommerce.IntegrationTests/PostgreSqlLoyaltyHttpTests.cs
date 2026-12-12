using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using eCommerce.DbMigrator;
using Npgsql;

namespace eCommerce.IntegrationTests;

/// <summary>
/// Host THẬT (tiến trình con) + PostgreSQL 17 + Redis 7 cho mặt HTTP của `LOY-001` lát `2c` lượt ①. DbMigrator chạy ở môi trường `Development`
/// **kèm đúng `appsettings.Development.json` của DbMigrator** (fixture rule điểm — `D-492` (2)) ⇒ vừa là bằng chứng seed end-to-end vừa cấp rule cho `preview`.
/// </summary>
public sealed class LoyaltyHttpHostFixture : IAsyncLifetime
{
    private HostThu? _host;
    private NpgsqlDataSource? _nguon;

    public Wp53MoiTruongFixture MoiTruong { get; } = new();

    public string Db { get; private set; } = null!;

    public HttpClient Admin { get; private set; } = null!;

    public HostThu Host => _host!;

    /// <summary>Stdout + stderr của DbMigrator (để thông điệp lỗi test đọc được khi seed không như mong đợi).</summary>
    public string NhatKyDbMigrator { get; private set; } = "";

    public NpgsqlDataSource Nguon => _nguon!;

    public async Task InitializeAsync()
    {
        await MoiTruong.InitializeAsync();
        Db = await MoiTruong.TaoDbMoiAsync();

        // Khoá `Loyalty:SeedRule:*` đưa qua BIẾN MÔI TRƯỜNG (cùng giá trị fixture của `appsettings.Development.json` của DbMigrator): DbMigrator hiện
        // KHÔNG nạp tệp Development (xem `PostgreSqlLoyaltySeedTests.D492_that_appsettings_Development…` — DEFECT) nên đây là cách duy nhất cấp rule cho `preview`.
        var seed = await MoiTruong.ChayDbMigratorAsync(
            Db, "Development", bienMoiTruong: new Dictionary<string, string>
            {
                ["Loyalty__SeedRule__EarningRate"] = "0.0001",
                ["Loyalty__SeedRule__MinRedeemAmount"] = "10",
                ["Loyalty__SeedRule__MaxRedeemPercentOfOrder"] = "50"
            });
        Assert.True(seed.MaThoat == 0, $"DbMigrator exit {seed.MaThoat}:\n{seed.Stderr}");

        _nguon = NpgsqlDataSource.Create(MoiTruong.ChuoiKetNoi(Db));
        _host = await MoiTruong.MoHostAsync(Db);
        Admin = await TaoClientAsync("admin", eCommerceIdentityDataSeedContributor.AdminPassword);
    }

    public async Task<HttpClient> TaoClientAsync(string ten, string matKhau)
    {
        var (status, body) = await _host!.DangNhapAsync(ten, matKhau);
        Assert.True(status == HttpStatusCode.OK, $"/connect/token: HTTP {(int)status} {body}");

        var client = new HttpClient { BaseAddress = _host.DiaChi, Timeout = TimeSpan.FromSeconds(60) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("access_token").GetString());
        client.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        return client;
    }

    /// <summary>Người dùng mới, không vai trò, chỉ có đúng các quyền nêu ra (cấp thẳng vào `AbpPermissionGrants` trước lần đăng nhập đầu).</summary>
    public async Task<HttpClient> NguoiDungAsync(params string[] quyen)
    {
        var ten = "qa_loy_" + Guid.NewGuid().ToString("N")[..10];
        await using (var cmd = _nguon!.CreateCommand(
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
                await using var g = _nguon.CreateCommand(
                    """insert into "AbpPermissionGrants" ("Id", "TenantId", "Name", "ProviderName", "ProviderKey") values (gen_random_uuid(), null, $1, 'U', $2)""");
                g.Parameters.AddWithValue(q);
                g.Parameters.AddWithValue(id.ToString());
                await g.ExecuteNonQueryAsync();
            }
        }

        return await TaoClientAsync(ten, eCommerceIdentityDataSeedContributor.AdminPassword);
    }

    public async Task DisposeAsync()
    {
        Admin?.Dispose();

        if (_host is not null)
        {
            await _host.DisposeAsync();
        }

        if (_nguon is not null)
        {
            await _nguon.DisposeAsync();
        }

        await MoiTruong.DisposeAsync();
    }
}

[CollectionDefinition("loyalty-http", DisableParallelization = true)]
public sealed class LoyaltyHttpCollection : ICollectionFixture<LoyaltyHttpHostFixture>
{
}

/// <summary>
/// `LOY-001` lát `2c` **lượt ①** — **ma trận `401`/`403`/`200`** cho 5 route đọc `/api/v1/loyalty/**` + route ABP tự sinh, `D-500` (iv)/(v),
/// bảng mã lỗi → HTTP, biên `Status`, hình dạng JSON (`balance` không có `debt`; `preview` mang tham số rule thô).
/// </summary>
[Collection("loyalty-http")]
public class PostgreSqlLoyaltyHttpTests(LoyaltyHttpHostFixture ha)
{
    private const string V1 = "/api/v1/loyalty";

    private static string View => eCommerceConsts.Permissions.Loyalty.View;

    private static string Adjust => eCommerceConsts.Permissions.Loyalty.Adjust;

    private static async Task<(HttpStatusCode Status, JsonElement Body)> DocAsync(HttpResponseMessage phanHoi)
    {
        using (phanHoi)
        {
            var chuoi = await phanHoi.Content.ReadAsStringAsync();
            JsonElement body = default;
            if (chuoi.Length > 0 && chuoi[0] is '{' or '[')
            {
                using var doc = JsonDocument.Parse(chuoi);
                body = doc.RootElement.Clone();
            }

            return (phanHoi.StatusCode, body);
        }
    }

    private async Task<Guid> TaoKhachAsync(decimal points = 0m)
    {
        var (status, body) = await DocAsync(await ha.Admin.PostAsJsonAsync(
            "/api/v1/customers", new { name = "QA Loy HTTP", email = $"{Guid.NewGuid():N}@example.com", phone = "09" + Random.Shared.Next(10_000_000, 99_999_999) }));
        Assert.True(status == HttpStatusCode.OK, $"POST /api/v1/customers: HTTP {(int)status} {body}\n{ha.Host.Duoi()}");
        var id = body.GetProperty("id").GetGuid();

        if (points > 0m)
        {
            await using var cmd = ha.Nguon.CreateCommand("""update "CusCustomers" set "Points" = $1 where "Id" = $2""");
            cmd.Parameters.AddWithValue(points);
            cmd.Parameters.AddWithValue(id);
            Assert.Equal(1, await cmd.ExecuteNonQueryAsync());
        }

        return id;
    }

    private sealed record Tuyen(string Verb, string Duong, string Quyen, Func<Guid, HttpRequestMessage> Tao);

    private static IReadOnlyList<Tuyen> CacTuyen() =>
    [
        new("GET", V1 + "/balance", View, k => new(HttpMethod.Get, $"{V1}/balance?customerId={k}")),
        new("GET", V1 + "/ledger", View, k => new(HttpMethod.Get, $"{V1}/ledger?customerId={k}")),
        new("POST", V1 + "/preview", View, k => new(HttpMethod.Post, $"{V1}/preview")
        {
            Content = JsonContent.Create(new { customerId = k, orderAmount = 50000, currency = "VND" })
        }),
        new("GET", V1 + "/adjustments", Adjust, _ => new(HttpMethod.Get, $"{V1}/adjustments")),
        new("GET", V1 + "/reconciliation", View, k => new(HttpMethod.Get, $"{V1}/reconciliation?customerId={k}"))
    ];

    // ══ Route thật của Host ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task Arch34_swagger_that_co_DUNG_8_route_v1_loyalty__5_doc_3_ghi__khong_redeem_void()
    {
        var (status, swagger) = await DocAsync(await ha.Admin.GetAsync("/swagger/v1/swagger.json"));
        Assert.Equal(HttpStatusCode.OK, status);

        var that = swagger.GetProperty("paths").EnumerateObject()
            .Where(p => p.Name.StartsWith(V1, StringComparison.Ordinal))
            .SelectMany(p => p.Value.EnumerateObject().Select(op => $"{op.Name.ToUpperInvariant()} {p.Name}"))
            .Order(StringComparer.Ordinal)
            .ToList();

        // Lượt ②: + 3 route GHI; redeem/void KHÔNG ở v1 (bên gọi là hệ thống — arch §3.4).
        var kyVong = CacTuyen().Select(t => $"{t.Verb} {t.Duong}")
            .Concat([$"POST {V1}/adjust", $"POST {V1}/adjustments/{{id}}/approve", $"POST {V1}/adjustments/{{id}}/reject"])
            .Order(StringComparer.Ordinal).ToList();
        Assert.Equal(kyVong, that.Select(x => x.Replace("{id}", "{id}")).ToList());
        Assert.DoesNotContain(that, x => x.Contains("redeem", StringComparison.OrdinalIgnoreCase) || x.Contains("void", StringComparison.OrdinalIgnoreCase));
    }

    // ══ Ma trận 401 / 403 / 200 cho 5 route v1 ════════════════════════════════════════════════════════

    [Fact]
    public async Task TC_ma_tran_5_route_v1__anonymous_401__khong_quyen_403__quyen_CUA_ROUTE_KHAC_403__dung_quyen_200__admin_200()
    {
        var khach = await TaoKhachAsync(100m);
        using var anDanh = new HttpClient { BaseAddress = ha.Host.DiaChi };
        anDanh.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        using var khongQuyen = await ha.NguoiDungAsync();
        using var chiView = await ha.NguoiDungAsync(View);
        using var chiAdjust = await ha.NguoiDungAsync(Adjust);

        var thucTe = new List<string>();
        foreach (var t in CacTuyen())
        {
            var dungQuyen = t.Quyen == View ? chiView : chiAdjust;
            var quyenKhac = t.Quyen == View ? chiAdjust : chiView;
            var status = new List<int>();

            // Ba lượt bị chặn đi TRƯỚC lượt được phép.
            foreach (var client in new[] { anDanh, khongQuyen, quyenKhac, dungQuyen, ha.Admin })
            {
                using var phanHoi = await client.SendAsync(t.Tao(khach));
                status.Add((int)phanHoi.StatusCode);
            }

            thucTe.Add($"{t.Verb} {t.Duong} => {string.Join('/', status)}");
        }

        Assert.Equal(CacTuyen().Select(t => $"{t.Verb} {t.Duong} => 401/403/403/200/200"), thucTe);
    }

    [Fact]
    public async Task D500_iv_nguoi_KHONG_co_Loyalty_View_goi_balance_cua_khach_khac_la_403_khong_lo_du_lieu()
    {
        var khachKhac = await TaoKhachAsync(777m);
        using var khongQuyen = await ha.NguoiDungAsync();
        using var chiAdjust = await ha.NguoiDungAsync(Adjust);

        foreach (var client in new[] { khongQuyen, chiAdjust })
        {
            var phanHoi = await client.GetAsync($"{V1}/balance?customerId={khachKhac}");
            var chuoi = await phanHoi.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.Forbidden, phanHoi.StatusCode);
            Assert.DoesNotContain("777", chuoi, StringComparison.Ordinal);
            Assert.DoesNotContain("\"balance\"", chuoi, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task D500_v_sau_DataSeeder_CHI_vai_admin_co_Loyalty_View__khong_grant_nao_cho_nguoi_dung_hay_vai_khac()
    {
        await using var cmd = ha.Nguon.CreateCommand(
            """
            select "ProviderName" || ':' || "ProviderKey" from "AbpPermissionGrants"
            where "Name" = $1 group by 1 order by 1
            """);
        cmd.Parameters.AddWithValue(View);
        var ai = new List<string>();
        await using (var doc = await cmd.ExecuteReaderAsync())
        {
            while (await doc.ReadAsync())
            {
                ai.Add(doc.GetString(0));
            }
        }

        // Các tài khoản `qa_loy_*` do CÁC CA KHÁC của lớp này cấp (provider `U`) — loại ra: ở đây chỉ xét kết quả của DataSeeder (provider `R`).
        Assert.Equal(["R:admin"], ai.Where(x => x.StartsWith("R:", StringComparison.Ordinal)));

        await using var tatCa = ha.Nguon.CreateCommand(
            """select distinct "ProviderKey" from "AbpPermissionGrants" where "Name" like 'eCommerce.Loyalty%' and "ProviderName" = 'R'""");
        var vai = new List<string>();
        await using (var doc = await tatCa.ExecuteReaderAsync())
        {
            while (await doc.ReadAsync())
            {
                vai.Add(doc.GetString(0));
            }
        }

        Assert.Equal(["admin"], vai);
    }

    // ══ 200 — hình dạng JSON ════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task BR003_D114_balance_200_JSON_co_hasAccount_false_balance_la_Points_va_KHONG_co_debt()
    {
        var khach = await TaoKhachAsync(100m);

        var (status, body) = await DocAsync(await ha.Admin.GetAsync($"{V1}/balance?customerId={khach}"));

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(100m, body.GetProperty("balance").GetDecimal());
        Assert.False(body.GetProperty("hasAccount").GetBoolean());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("status").ValueKind);
        Assert.Equal(0m, body.GetProperty("expiringSoon").GetDecimal());
        Assert.Equal(30, body.GetProperty("expiringSoonWindowDays").GetInt32());
        Assert.DoesNotContain(body.EnumerateObject(), p => p.Name.Contains("debt", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task D492_D500_preview_200_rule_SEED_theo_cau_hinh_Development_chay_that__min_10_max_50_va_maxRedeemable_0_khi_chua_co_diem()
    {
        var khach = await TaoKhachAsync(0m);

        var (status, body) = await DocAsync(await ha.Admin.PostAsJsonAsync($"{V1}/preview", new { customerId = khach, orderAmount = 50000, currency = "VND" }));

        Assert.True(status == HttpStatusCode.OK, $"preview HTTP {(int)status} {body} DbMigrator: {ha.NhatKyDbMigrator[^Math.Min(3000, ha.NhatKyDbMigrator.Length)..]}");
        Assert.Equal(0m, body.GetProperty("maxRedeemable").GetDecimal());
        Assert.Equal(10m, body.GetProperty("minRedeemAmount").GetDecimal());          // từ `Loyalty:SeedRule:MinRedeemAmount`
        Assert.Equal(50, body.GetProperty("maxRedeemPercentOfOrder").GetInt32());     // từ `Loyalty:SeedRule:MaxRedeemPercentOfOrder`
        Assert.Equal(khach, body.GetProperty("customerId").GetGuid());
    }

    [Fact]
    public async Task BR004_ledger_va_adjustments_200_tra_ApiPage_Items_Total_Page_PageSize_theo_kieu_v1()
    {
        var khach = await TaoKhachAsync(0m);

        var (s1, ledger) = await DocAsync(await ha.Admin.GetAsync($"{V1}/ledger?customerId={khach}&page=2&pageSize=20"));
        var (s2, dieuChinh) = await DocAsync(await ha.Admin.GetAsync($"{V1}/adjustments?status=PendingApproval"));

        Assert.Equal(HttpStatusCode.OK, s1);
        Assert.Equal(JsonValueKind.Array, ledger.GetProperty("items").ValueKind);
        Assert.Equal(0, ledger.GetProperty("total").GetInt64());
        Assert.Equal(2, ledger.GetProperty("page").GetInt32());
        Assert.Equal(20, ledger.GetProperty("pageSize").GetInt32());
        Assert.Equal(HttpStatusCode.OK, s2);
        Assert.Equal(JsonValueKind.Array, dieuChinh.GetProperty("items").ValueKind);
        Assert.Equal(50, dieuChinh.GetProperty("pageSize").GetInt32()); // mặc định
    }

    [Fact]
    public async Task NFR003_reconciliation_200_co_customerId_tra_dung_1_dong_lech_bang_Points_khi_chua_co_lo()
    {
        var khach = await TaoKhachAsync(42m);

        var (status, body) = await DocAsync(await ha.Admin.GetAsync($"{V1}/reconciliation?customerId={khach}"));

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(42m, body.GetProperty("pointsFromDirectory").GetDecimal());
        Assert.Equal(0m, body.GetProperty("pointsFromLots").GetDecimal());
        Assert.Equal(42m, body.GetProperty("difference").GetDecimal());
        Assert.Equal(1, body.GetProperty("customersChecked").GetInt32());
        Assert.False(body.GetProperty("truncated").GetBoolean());
        Assert.Equal(khach, Assert.Single(body.GetProperty("items").EnumerateArray()).GetProperty("customerId").GetGuid());
    }

    // ══ Bảng mã lỗi → HTTP (SRS §6.2) ═══════════════════════════════════════════════════════════════

    private static (int Status, string? Ma) Loi((HttpStatusCode Status, JsonElement Body) kq)
    {
        Assert.True(kq.Body.ValueKind == JsonValueKind.Object && kq.Body.TryGetProperty("error", out _), $"HTTP {(int)kq.Status} {kq.Body}");
        return ((int)kq.Status, kq.Body.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task TC_balance_khach_khong_ton_tai_404_va_ma_0004()
    {
        var kq = Loi(await DocAsync(await ha.Admin.GetAsync($"{V1}/balance?customerId={Guid.NewGuid()}")));

        Assert.Equal((404, "eCommerce:Loyalty:0004"), kq);
    }

    [Fact]
    public async Task TC_balance_thieu_customerId_la_Guid_rong_nen_404_0004_khong_phai_500()
    {
        var kq = Loi(await DocAsync(await ha.Admin.GetAsync($"{V1}/balance")));

        Assert.Equal((404, "eCommerce:Loyalty:0004"), kq);
    }

    [Fact]
    public async Task T2_preview_tien_te_USD_400_Money_0001_va_khach_la_404_0004()
    {
        var khach = await TaoKhachAsync(1m);

        var usd = Loi(await DocAsync(await ha.Admin.PostAsJsonAsync($"{V1}/preview", new { customerId = khach, orderAmount = 1, currency = "USD" })));
        var la = Loi(await DocAsync(await ha.Admin.PostAsJsonAsync($"{V1}/preview", new { customerId = Guid.NewGuid(), orderAmount = 1, currency = "VND" })));

        Assert.Equal((400, "eCommerce:Money:0001"), usd);
        Assert.Equal((404, "eCommerce:Loyalty:0004"), la);
    }

    [Theory]
    [InlineData(-1, "VND")]
    [InlineData(1, "VN")]
    [InlineData(1, "")]
    public async Task BR005_preview_dau_vao_sai_bi_chan_o_bien_HTTP_400_khong_toi_app_service(int donHang, string tien)
    {
        var khach = await TaoKhachAsync(1m);

        var (status, _) = await DocAsync(await ha.Admin.PostAsJsonAsync($"{V1}/preview", new { customerId = khach, orderAmount = donHang, currency = tien }));

        Assert.Equal(HttpStatusCode.BadRequest, status);
    }

    [Theory]
    [InlineData("bogus")]
    [InlineData("0")]
    [InlineData("Applied,Rejected")]
    [InlineData("pendingapproval")]
    [InlineData("1")]
    public async Task BR024_adjustments_Status_la_hoac_so_bi_chan_o_bien_HTTP_400__khong_tra_tat_ca_hoac_trang_thai_khac(string trangThai)
    {
        var (status, _) = await DocAsync(await ha.Admin.GetAsync($"{V1}/adjustments?status={Uri.EscapeDataString(trangThai)}"));

        Assert.Equal(HttpStatusCode.BadRequest, status);
    }

    [Theory]
    [InlineData("PendingApproval")]
    [InlineData("Approved")]
    [InlineData("Rejected")]
    [InlineData("Applied")]
    [InlineData("Cancelled")]
    public async Task BR024_adjustments_Status_hop_le_5_gia_tri_deu_200(string trangThai)
    {
        var (status, _) = await DocAsync(await ha.Admin.GetAsync($"{V1}/adjustments?status={trangThai}"));

        Assert.Equal(HttpStatusCode.OK, status);
    }
}
