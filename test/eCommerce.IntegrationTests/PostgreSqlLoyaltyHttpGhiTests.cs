using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `LOY-001` lát `2c` **lượt ②** (`N225`, vai `qa`) — **mặt HTTP của 3 route ghi v1** (`adjust`/`approve`/`reject`) và **`redeem`/`void` ở route ABP tự sinh**
/// (`/api/app/loyalty/**`, header `Idempotency-Key` đi qua `HttpLoyaltyIdempotencyKeyAccessor` THẬT): ma trận `401/403/200`, `Adjust` KHÔNG kéo theo
/// `Adjust.Approve`, `0006` ở HTTP (TC-24), phát lại / xung đột payload (`Messaging:0001`), `void` + `0010`. Host thật tiến trình con.
/// </summary>
[Collection("loyalty-http")]
public class PostgreSqlLoyaltyHttpGhiTests(LoyaltyHttpHostFixture ha)
{
    private const string V1 = "/api/v1/loyalty";

    private static string Adjust => eCommerceConsts.Permissions.Loyalty.Adjust;

    private static string Approve => eCommerceConsts.Permissions.Loyalty.AdjustApprove;

    private static string View => eCommerceConsts.Permissions.Loyalty.View;

    private static string Redeem => eCommerceConsts.Permissions.Loyalty.Redeem;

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

    private async Task<Guid> TaoKhachAsync()
    {
        var (status, body) = await DocAsync(await ha.Admin.PostAsJsonAsync(
            "/api/v1/customers", new { name = "QA Loy Ghi", email = $"{Guid.NewGuid():N}@example.com", phone = "09" + Random.Shared.Next(10_000_000, 99_999_999) }));
        Assert.True(status == HttpStatusCode.OK, $"POST /api/v1/customers: HTTP {(int)status} {body}\n{ha.Host.Duoi()}");
        return body.GetProperty("id").GetGuid();
    }

    private static string Phieu() => "HTTP-" + Guid.NewGuid().ToString("N")[..12];

    private async Task<Guid> TaoChoDuyetAsync(Guid khach, decimal amount)
    {
        var (status, body) = await DocAsync(await ha.Admin.PostAsJsonAsync($"{V1}/adjust", new { customerId = khach, amount, reason = "qa http", ticketId = Phieu() }));
        Assert.True(status == HttpStatusCode.OK, $"adjust HTTP {(int)status} {body}\n{ha.Host.Duoi()}");
        Assert.Equal("PendingApproval", body.GetProperty("status").GetString());
        return body.GetProperty("id").GetGuid();
    }

    private static (int Status, string? Ma) Loi((HttpStatusCode Status, JsonElement Body) kq)
    {
        Assert.True(kq.Body.ValueKind == JsonValueKind.Object && kq.Body.TryGetProperty("error", out _), $"HTTP {(int)kq.Status} {kq.Body}");
        return ((int)kq.Status, kq.Body.GetProperty("error").GetProperty("code").GetString());
    }

    // ══ Ma trận 401/403/200 — 3 route ghi v1 ══════════════════════════════════════════════════════

    [Fact]
    public async Task TC_ma_tran_POST_adjust__anonymous_401__khong_quyen_403__chi_View_403__chi_Approve_403__chi_Adjust_200__admin_200_phat_lai()
    {
        var khach = await TaoKhachAsync();
        var phieu = Phieu();
        var than = new { customerId = khach, amount = 5, reason = "qa matrix", ticketId = phieu };
        using var anDanh = new HttpClient { BaseAddress = ha.Host.DiaChi };
        anDanh.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        using var khongQuyen = await ha.NguoiDungAsync();
        using var chiView = await ha.NguoiDungAsync(View);
        using var chiApprove = await ha.NguoiDungAsync(Approve);
        using var chiAdjust = await ha.NguoiDungAsync(Adjust);

        var status = new List<int>();
        foreach (var client in new[] { anDanh, khongQuyen, chiView, chiApprove, chiAdjust, ha.Admin })
        {
            using var phanHoi = await client.PostAsJsonAsync($"{V1}/adjust", than);
            status.Add((int)phanHoi.StatusCode);
        }

        Assert.Equal([401, 403, 403, 403, 200, 200], status);
    }

    [Theory]
    [InlineData("approve")]
    [InlineData("reject")]
    public async Task TC_ma_tran_POST_approve_reject__401_403__chi_Adjust_KHONG_du_403__chi_Adjust_Approve_200__admin_sau_do_409_0016(string hanhDong)
    {
        var khach = await TaoKhachAsync();
        var id = await TaoChoDuyetAsync(khach, 5m);
        var duong = $"{V1}/adjustments/{id}/{hanhDong}";
        object than = new { reason = "qa matrix" };
        using var anDanh = new HttpClient { BaseAddress = ha.Host.DiaChi };
        anDanh.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        using var khongQuyen = await ha.NguoiDungAsync();
        using var chiAdjust = await ha.NguoiDungAsync(Adjust);   // Adjust (cha) KHÔNG kéo theo Adjust.Approve
        using var chiView = await ha.NguoiDungAsync(View);
        using var chiApprove = await ha.NguoiDungAsync(Approve);

        var status = new List<int>();
        foreach (var client in new[] { anDanh, khongQuyen, chiView, chiAdjust, chiApprove })
        {
            using var phanHoi = await client.PostAsJsonAsync(duong, than);
            status.Add((int)phanHoi.StatusCode);
        }

        Assert.Equal([401, 403, 403, 403, 200], status);

        // Admin (có đủ quyền) trên yêu cầu ĐÃ quyết ⇒ 409 + 0016 (máy trạng thái NÉM, không im lặng).
        var admin = Loi(await DocAsync(await ha.Admin.PostAsJsonAsync(duong, than)));
        Assert.Equal((409, "eCommerce:Loyalty:0016"), admin);
    }

    [Fact]
    public async Task BR024_adjust_HTTP__thieu_reason_hoac_ticketId_400_0017__so_tien_0_400_0003__khach_la_404_0004()
    {
        var khach = await TaoKhachAsync();

        Assert.Equal((400, "eCommerce:Loyalty:0017"), Loi(await DocAsync(await ha.Admin.PostAsJsonAsync($"{V1}/adjust", new { customerId = khach, amount = 5, reason = "", ticketId = "T" }))));
        Assert.Equal((400, "eCommerce:Loyalty:0017"), Loi(await DocAsync(await ha.Admin.PostAsJsonAsync($"{V1}/adjust", new { customerId = khach, amount = 5, reason = "x" }))));
        Assert.Equal((400, "eCommerce:Loyalty:0003"), Loi(await DocAsync(await ha.Admin.PostAsJsonAsync($"{V1}/adjust", new { customerId = khach, amount = 0, reason = "x", ticketId = Phieu() }))));
        Assert.Equal((404, "eCommerce:Loyalty:0004"), Loi(await DocAsync(await ha.Admin.PostAsJsonAsync($"{V1}/adjust", new { customerId = Guid.NewGuid(), amount = 5, reason = "x", ticketId = Phieu() }))));
    }

    [Fact]
    public async Task Arch34_redeem_va_void_KHONG_co_o_v1__404_hoac_405()
    {
        foreach (var duong in new[] { $"{V1}/redeem", $"{V1}/redemptions/{Guid.NewGuid()}/void" })
        {
            using var phanHoi = await ha.Admin.PostAsJsonAsync(duong, new { });
            Assert.True(phanHoi.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed, $"{duong}: HTTP {(int)phanHoi.StatusCode}");
        }
    }

    // ══ redeem / void qua route ABP tự sinh — Idempotency-Key THẬT ═══════════════════════════════════

    private async Task<(string Redeem, string Void)> TuyenAppAsync()
    {
        var (_, swagger) = await DocAsync(await ha.Admin.GetAsync("/swagger/v1/swagger.json"));
        var duong = swagger.GetProperty("paths").EnumerateObject().Select(p => p.Name).Where(p => p.StartsWith("/api/app/loyalty", StringComparison.Ordinal)).ToList();
        var redeem = duong.Single(p => p.EndsWith("/redeem", StringComparison.Ordinal));
        var huy = duong.Single(p => p.EndsWith("/void", StringComparison.Ordinal));
        return (redeem, huy);
    }

    private async Task<HttpResponseMessage> GuiAsync(HttpClient client, string duong, object than, string? khoa)
    {
        using var yeuCau = new HttpRequestMessage(HttpMethod.Post, duong) { Content = JsonContent.Create(than) };
        if (khoa is not null)
        {
            yeuCau.Headers.Add("Idempotency-Key", khoa);
        }

        return await client.SendAsync(yeuCau);
    }

    [Fact]
    public async Task BR012_BR013_TC24_redeem_HTTP__thieu_header_400_0006__quyen_403__co_diem_200_phat_lai_cung_Id__khac_payload_409_Messaging_0001__void_200_roi_409_0010()
    {
        var (duongRedeem, duongVoid) = await TuyenAppAsync();
        var khach = await TaoKhachAsync();
        // Cấp 100 điểm thật: adjust(+100) rồi approve (admin).
        var yc = await TaoChoDuyetAsync(khach, 100m);
        var (sDuyet, bDuyet) = await DocAsync(await ha.Admin.PostAsJsonAsync($"{V1}/adjustments/{yc}/approve", new { }));
        Assert.True(sDuyet == HttpStatusCode.OK, $"approve HTTP {(int)sDuyet} {bDuyet}\n{ha.Host.Duoi()}");
        var order = Guid.NewGuid();
        var than = new { customerId = khach, orderId = order, amount = 40, currency = "VND" };
        using var chiAdjust = await ha.NguoiDungAsync(Adjust);
        using var anDanh = new HttpClient { BaseAddress = ha.Host.DiaChi };
        anDanh.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        var khoa = "http-" + Guid.NewGuid().ToString("N");

        // 401 / 403 (không có Loyalty.Redeem) / thiếu header ⇒ 400 + 0006 (không có khoá, redeem KHÔNG chạy)
        using (var r1 = await GuiAsync(anDanh, duongRedeem, than, khoa)) Assert.Equal(HttpStatusCode.Unauthorized, r1.StatusCode);
        using (var r2 = await GuiAsync(chiAdjust, duongRedeem, than, khoa)) Assert.Equal(HttpStatusCode.Forbidden, r2.StatusCode);
        Assert.Equal((400, "eCommerce:Loyalty:0006"), Loi(await DocAsync(await GuiAsync(ha.Admin, duongRedeem, than, null))));

        var (s1, b1) = await DocAsync(await GuiAsync(ha.Admin, duongRedeem, than, khoa));
        var (s2, b2) = await DocAsync(await GuiAsync(ha.Admin, duongRedeem, than, khoa));
        Assert.True(s1 == HttpStatusCode.OK, $"redeem HTTP {(int)s1} {b1}\n{ha.Host.Duoi()}");
        Assert.Equal(HttpStatusCode.OK, s2);
        Assert.Equal(b1.GetProperty("id").GetGuid(), b2.GetProperty("id").GetGuid());
        Assert.Equal(("Applied", 40m, 60m), (b1.GetProperty("status").GetString(), b1.GetProperty("amount").GetDecimal(), b1.GetProperty("balanceAfter").GetDecimal()));

        Assert.Equal((409, "eCommerce:Messaging:0001"), Loi(await DocAsync(await GuiAsync(ha.Admin, duongRedeem, new { customerId = khach, orderId = order, amount = 41, currency = "VND" }, khoa))));

        // Số dư chỉ trừ MỘT lần (đọc lại qua balance).
        var (_, bal) = await DocAsync(await ha.Admin.GetAsync($"{V1}/balance?customerId={khach}"));
        Assert.Equal(60m, bal.GetProperty("balance").GetDecimal());

        // void: route có {id}; thay chỗ giữ.
        var duongHuy = duongVoid.Replace("{id}", b1.GetProperty("id").GetGuid().ToString());
        var (sv, bv) = await DocAsync(await ha.Admin.PostAsJsonAsync(duongHuy, new { reason = "huy don qa" }));
        Assert.True(sv == HttpStatusCode.OK, $"void HTTP {(int)sv} {bv} ({duongHuy})\n{ha.Host.Duoi()}");
        Assert.Equal("Voided", bv.GetProperty("status").GetString());
        Assert.Equal((409, "eCommerce:Loyalty:0010"), Loi(await DocAsync(await ha.Admin.PostAsJsonAsync(duongHuy, new { reason = "lan 2" }))));
        var (_, bal2) = await DocAsync(await ha.Admin.GetAsync($"{V1}/balance?customerId={khach}"));
        Assert.Equal(100m, bal2.GetProperty("balance").GetDecimal());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task D500_ii_redeem_HTTP__amount_0_hoac_am_400_0003(int amount)
    {
        var (duongRedeem, _) = await TuyenAppAsync();
        var khach = await TaoKhachAsync();

        var kq = Loi(await DocAsync(await GuiAsync(ha.Admin, duongRedeem, new { customerId = khach, orderId = Guid.NewGuid(), amount, currency = "VND" }, "k-" + Guid.NewGuid().ToString("N"))));

        Assert.Equal((400, "eCommerce:Loyalty:0003"), kq);
    }
}
