using System.Net;
using System.Net.Http.Json;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `SHP-001` lát `W20-2h` ĐỢT 2 (phiên `N242`, vai `qa`) — **HTTP thật** (Host tiến trình con + PostgreSQL 17 + Redis 7 của `LoyaltyHttpHostFixture`; token OpenIddict thật,
/// quyền cấp thẳng vào `AbpPermissionGrants` — KHÔNG "allow all") cho **11 route** `/api/v1/shipping/**` (K-06): ma trận `401` (ẩn danh) · `403` (không quyền) · `403` (quyền CỦA ROUTE KHÁC)
/// · trạng thái pin cho người đủ quyền (thể hiện đã QUA cổng quyền: không 401/403, không 5xx) · `admin` cùng trạng thái. Người đủ quyền gọi với dữ liệu không có thật ⇒ hợp đồng lỗi nghiệp vụ
/// (404/400…) — chính là bằng chứng cổng quyền đã mở; hành vi nghiệp vụ của từng route đã phủ ở `ShippingHubLat2f2Tests`/`ShippingHubLat2gTests`/`ShippingHubLat2f2HostTests`.
/// </summary>
[Collection("loyalty-http")]
public class ShippingHubLat2hHttpTests(LoyaltyHttpHostFixture ha)
{
    private const string V1 = "/api/v1/shipping";

    private static class P
    {
        public const string View = eCommerceConsts.Permissions.Shipping.ShipmentsView;
        public const string Estimate = eCommerceConsts.Permissions.Shipping.ShipmentsEstimate;
        public const string Create = eCommerceConsts.Permissions.Shipping.ShipmentsCreate;
        public const string Cancel = eCommerceConsts.Permissions.Shipping.ShipmentsCancel;
        public const string CarriersView = eCommerceConsts.Permissions.Shipping.CarriersView;
        public const string CarriersManage = eCommerceConsts.Permissions.Shipping.CarriersManage;
        public const string RatesView = eCommerceConsts.Permissions.Shipping.RatesView;
        public const string RatesManage = eCommerceConsts.Permissions.Shipping.RatesManage;

        public static readonly string[] Tat = { View, Estimate, Create, Cancel, CarriersView, CarriersManage, RatesView, RatesManage };
    }

    private sealed record Tuyen(string Verb, string Duong, string Quyen, Func<HttpRequestMessage> Tao);

    private static IReadOnlyList<Tuyen> CacTuyen()
    {
        var id = Guid.NewGuid();
        return
        [
            new("POST", V1 + "/orders/{orderId}/shipments", P.Create, () => new(HttpMethod.Post, $"{V1}/orders/{id}/shipments") { Content = JsonContent.Create(new { note = "qa" }) }),
            new("POST", V1 + "/shipments/{id}/cancel", P.Cancel, () => new(HttpMethod.Post, $"{V1}/shipments/{id}/cancel") { Content = JsonContent.Create(new { reason = "qa huy" }) }),
            new("GET", V1 + "/shipments/{id}", P.View, () => new(HttpMethod.Get, $"{V1}/shipments/{id}")),
            new("GET", V1 + "/shipments", P.View, () => new(HttpMethod.Get, $"{V1}/shipments")),
            new("GET", V1 + "/shipments/{id}/create-attempts", P.View, () => new(HttpMethod.Get, $"{V1}/shipments/{id}/create-attempts")),
            new("POST", V1 + "/shipments/estimate-order-fee", P.Estimate, () => new(HttpMethod.Post, $"{V1}/shipments/estimate-order-fee") { Content = JsonContent.Create(new { orderId = id }) }),
            new("POST", V1 + "/shipments/estimate-cart-fee", P.Estimate, () => new(HttpMethod.Post, $"{V1}/shipments/estimate-cart-fee") { Content = JsonContent.Create(new { addressId = id, totalWeightGrams = 500 }) }),
            new("GET", V1 + "/carriers", P.CarriersView, () => new(HttpMethod.Get, $"{V1}/carriers")),
            new("PUT", V1 + "/carriers", P.CarriersManage, () => new(HttpMethod.Put, $"{V1}/carriers") { Content = JsonContent.Create(new { providerCode = "ghn", displayName = "GHN", isEnabled = true, addressModel = 0 }) }),
            new("GET", V1 + "/rates", P.RatesView, () => new(HttpMethod.Get, $"{V1}/rates")),
            new("POST", V1 + "/rates/import", P.RatesManage, () => new(HttpMethod.Post, $"{V1}/rates/import") { Content = JsonContent.Create(new { providerCode = "ghn", rows = Array.Empty<object>() }) }),
        ];
    }

    /// <summary>Trạng thái người ĐỦ QUYỀN nhận (đã qua cổng quyền) — pin sau lần chạy thật đầu tiên; khác ⇒ hợp đồng route đổi.</summary>
    private static readonly Dictionary<string, string> DuQuyen = new()
    {
        ["POST /api/v1/shipping/orders/{orderId}/shipments"] = "404",
        ["POST /api/v1/shipping/shipments/{id}/cancel"] = "404",
        ["GET /api/v1/shipping/shipments/{id}"] = "404",
        ["GET /api/v1/shipping/shipments"] = "200",
        ["GET /api/v1/shipping/shipments/{id}/create-attempts"] = "404",
        ["POST /api/v1/shipping/shipments/estimate-order-fee"] = "404",
        ["POST /api/v1/shipping/shipments/estimate-cart-fee"] = "400",
        ["GET /api/v1/shipping/carriers"] = "200",
        ["PUT /api/v1/shipping/carriers"] = "200",
        ["GET /api/v1/shipping/rates"] = "200",
        ["POST /api/v1/shipping/rates/import"] = "400",
    };

    [Fact]
    public async Task TC_ma_tran_11_route_shipping__anonymous_401__khong_quyen_403__quyen_CUA_ROUTE_KHAC_403__dung_quyen_va_admin_cung_trang_thai_da_qua_cong()
    {
        using var anDanh = new HttpClient { BaseAddress = ha.Host.DiaChi };
        anDanh.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        using var khongQuyen = await ha.NguoiDungAsync();
        var theoQuyen = new Dictionary<string, HttpClient>();
        try
        {
            foreach (var q in P.Tat)
                theoQuyen[q] = await ha.NguoiDungAsync(q);

            var thucTe = new List<string>();
            var kyVong = new List<string>();
            foreach (var t in CacTuyen())
            {
                // quyền KHÁC: lấy quyền kế tiếp trong danh sách tám quyền (luôn ≠ quyền của route)
                var quyenKhac = P.Tat[(Array.IndexOf(P.Tat, t.Quyen) + 1) % P.Tat.Length];
                var ketQua = new List<string>();
                foreach (var client in new[] { anDanh, khongQuyen, theoQuyen[quyenKhac], theoQuyen[t.Quyen], ha.Admin })
                {
                    using var phanHoi = await client.SendAsync(t.Tao());
                    ketQua.Add(((int)phanHoi.StatusCode).ToString());
                }

                var khoa = $"{t.Verb} {t.Duong}";
                thucTe.Add($"{khoa} => {string.Join('/', ketQua)}");
                kyVong.Add($"{khoa} => 401/403/403/{DuQuyen[khoa]}/{DuQuyen[khoa]}");
            }

            var lech = kyVong.Zip(thucTe, (k, t) => (K: k, T: t)).Where(x => x.K != x.T).Select(x => $"mong {x.K} | thật {x.T}").ToList();
            Assert.True(lech.Count == 0 && kyVong.Count == thucTe.Count, "Lệch:\n" + string.Join("\n", lech));
        }
        finally
        {
            foreach (var c in theoQuyen.Values)
                c.Dispose();
        }
    }

    [Fact]
    public async Task TC_Get_shipments_200_tra_PagedResult_JSON_hop_le_va_carriers_200_tra_ListResult_khong_lo_secret()
    {
        using var coQuyen = await ha.NguoiDungAsync(P.View, P.CarriersView);

        using var ds = await coQuyen.GetAsync($"{V1}/shipments");
        var dsBody = await ds.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, ds.StatusCode);
        using var dsDoc = System.Text.Json.JsonDocument.Parse(dsBody);
        Assert.Equal(System.Text.Json.JsonValueKind.Number, dsDoc.RootElement.GetProperty("totalCount").ValueKind);
        Assert.Equal(System.Text.Json.JsonValueKind.Array, dsDoc.RootElement.GetProperty("items").ValueKind);

        using var hang = await coQuyen.GetAsync($"{V1}/carriers");
        var hangBody = await hang.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, hang.StatusCode);
        using var hangDoc = System.Text.Json.JsonDocument.Parse(hangBody);
        Assert.Equal(System.Text.Json.JsonValueKind.Array, hangDoc.RootElement.GetProperty("items").ValueKind);
        Assert.DoesNotContain("apiToken", hangBody, StringComparison.OrdinalIgnoreCase); // BR-015: không lộ secret
        Assert.DoesNotContain("token", hangBody, StringComparison.OrdinalIgnoreCase);
    }
}
