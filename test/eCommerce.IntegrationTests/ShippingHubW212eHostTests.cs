using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using eCommerce.Kernel.Observability;
using eCommerce.Messaging.Idempotency;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Carriers;
using eCommerce.ShippingHub.Shipments;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>Gieo dữ liệu bằng SQL thẳng vào PostgreSQL THẬT cho lát `W21-2e` (dùng chung hai lớp test — HTTP và Host trong tiến trình). Mỗi lần gọi dùng mã hãng/Id mới ⇒ không đụng ca khác.</summary>
internal static class W212eGieo
{
    public static string MaHang() => "q" + Guid.NewGuid().ToString("N")[..10];

    public static async Task ExecAsync(NpgsqlDataSource nguon, string sql, params object?[] tham)
    {
        await using var cmd = nguon.CreateCommand(sql);
        foreach (var t in tham)
            cmd.Parameters.AddWithValue(t ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync();
    }

    public static async Task<long> DemAsync(NpgsqlDataSource nguon, string sql, params object[] tham)
    {
        await using var cmd = nguon.CreateCommand(sql);
        foreach (var t in tham)
            cmd.Parameters.AddWithValue(t);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    public sealed record VanDon(string Prov, Guid? Tenant, Guid OrderId, Guid ShipmentId, string? Tracking);

    /// <param name="tracking">"auto" ⇒ sinh mã; null ⇒ chưa có mã hãng (Draft/SubmitFailed).</param>
    public static async Task<VanDon> VanDonAsync(
        NpgsqlDataSource nguon, ShipmentStatus status, Guid? tenant = null, string? prov = null, ShipmentStatus? dangCho = null, string? tracking = "auto", int daDem = 0,
        DateTime? moc = null, string? lyDoCu = null)
    {
        var maHang = tracking == "auto" ? "TRK-" + Guid.NewGuid().ToString("N")[..12] : tracking;
        var c = new VanDon(prov ?? MaHang(), tenant, Guid.NewGuid(), Guid.NewGuid(), maHang);
        var laCuoi = status is ShipmentStatus.Delivered or ShipmentStatus.Returned;
        var chuaCoHang = status is ShipmentStatus.Draft or ShipmentStatus.Submitting or ShipmentStatus.SubmitFailed;
        var nguonTt = laCuoi ? ShipmentStatusSource.Reconciliation : status is ShipmentStatus.Created or ShipmentStatus.Cancelled || chuaCoHang ? ShipmentStatusSource.Command : ShipmentStatusSource.Webhook;
        await ExecAsync(nguon, """
            insert into "ShpShipments"
              ("Id","TenantId","OrderId","Generation","ProviderCode","ClientOrderCode","ProviderTrackingCode","Status","StatusSource","ConfirmedAtUtc","ReconcileAttemptCount",
               "CodAmount","CodCurrency","ShippingFee","ShippingFeeCurrency","SubmitAttemptCount","CreatedAtUtc","LastProviderEventAtUtc","PendingConfirmStatus","FailureReason")
            values ($1,$2::uuid,$3,1,$4,$5,$6,$7,$8,$9::timestamptz,$10,$11,$12,$13::numeric,$14,$15,$16::timestamptz,$17::timestamptz,$18::int,$19)
            """,
            c.ShipmentId, tenant, c.OrderId, c.Prov, "C-" + c.ShipmentId.ToString("N"), c.Tracking, (int)status, (int)nguonTt,
            laCuoi ? DateTime.UtcNow.AddHours(-1) : null, daDem, 250000m, "VND",
            chuaCoHang ? null : 25000m, chuaCoHang ? null : "VND", status == ShipmentStatus.Draft ? 0 : 1, DateTime.UtcNow.AddHours(-2), moc,
            dangCho is null ? null : (int)dangCho.Value, lyDoCu);
        return c;
    }

    public static Task MappingAsync(NpgsqlDataSource nguon, string prov, string code, ShipmentStatus dich, bool xacNhan = false, DateOnly? tu = null, Guid? id = null)
        => ExecAsync(nguon, """
            insert into "ShpCarrierStatusMappings"
              ("Id","TenantId","ProviderCode","ProviderStatusCode","InternalStatus","IsConfirmedByCarrier","Note","EffectiveFrom","EffectiveTo","ApprovedBy","ApprovedAtUtc")
            values ($1,null,$2,$3,$4,$5,null,$6,null,$7,$8::timestamptz)
            """,
            id ?? Guid.NewGuid(), prov, code, (int)dich, xacNhan, tu ?? new DateOnly(2020, 1, 1), xacNhan ? Guid.NewGuid() : null, xacNhan ? DateTime.UtcNow : null);

    /// <param name="xacNhanKetThuc">D-550 C1: cờ <c>IsConfirmedByCarrier</c> của HAI dòng <c>delivered</c>/<c>returned</c>; mặc định <c>false</c> — ca kỳ vọng đối soát XÁC NHẬN phải truyền <c>true</c> ở arrange.</param>
    public static async Task BoMappingAsync(NpgsqlDataSource nguon, string prov, bool xacNhanKetThuc = false)
    {
        foreach (var (ma, dich) in new (string, ShipmentStatus)[]
                 {
                     ("picked", ShipmentStatus.PickedUp), ("transit", ShipmentStatus.InTransit), ("out", ShipmentStatus.OutForDelivery), ("failed", ShipmentStatus.DeliveryFailed),
                     ("redeliver", ShipmentStatus.Redelivery), ("returning", ShipmentStatus.Returning), ("delivered", ShipmentStatus.Delivered), ("returned", ShipmentStatus.Returned),
                     ("cancel", ShipmentStatus.Cancelled),
                 })
            await MappingAsync(nguon, prov, ma, dich, xacNhan: xacNhanKetThuc && dich is ShipmentStatus.Delivered or ShipmentStatus.Returned);
    }

    public static async Task<Guid> ChenLechAsync(NpgsqlDataSource nguon, Guid? tenant, Guid shipmentId, ShipmentDiscrepancyKind kind, ShipmentStatus expected, ShipmentStatus? actual = null)
    {
        var id = Guid.NewGuid();
        await ExecAsync(nguon, """
            insert into "ShpDiscrepancies"
              ("Id","TenantId","ShipmentId","RunId","Kind","ExpectedStatus","ActualStatus","ExpectedAmount","ActualAmount","Currency","ActualCurrency","DetectedAtUtc","LastSeenAtUtc","ResolvedAtUtc","ResolutionNote")
            values ($1,$2::uuid,$3,$4,$5,$6,$8::int,null,null,null,null,$7,$7,null,null)
            """,
            id, tenant, shipmentId, "qa-" + Guid.NewGuid().ToString("N")[..8], (int)kind, (int)expected, DateTime.UtcNow, actual is null ? null : (int)actual.Value);
        return id;
    }
}

/// <summary>
/// `SHP-002` lát `W21-2e` lượt 2a (phiên `N255`, vai `qa`) — <b>HTTP thật</b> cho 8 route quản trị mới (Host tiến trình con + PostgreSQL 17 + Redis 7 của `LoyaltyHttpHostFixture`; token OpenIddict thật,
/// quyền cấp thẳng vào `AbpPermissionGrants` — KHÔNG "allow all"): ma trận `401` (ẩn danh) · `403` (không quyền) · `403` (quyền CỦA ROUTE KHÁC) · `200` (đủ quyền) · `200` (`admin`) — mỗi lần gọi
/// dùng dữ liệu gieo MỚI nên `200` là kết quả nghiệp vụ thật (không phải 404), cộng đường `Approve` kép của `UpsertStatusMapping` (BR-004/BR-012) và `0205` ⇒ `409` thật (BR-008).
/// </summary>
[Collection("loyalty-http")]
public class ShippingHubW212eHttpTests(LoyaltyHttpHostFixture ha)
{
    private const string V1 = "/api/v1/shipping";

    private static class P
    {
        public const string View = eCommerceConsts.Permissions.Shipping.ShipmentsView;
        public const string Reconcile = eCommerceConsts.Permissions.Shipping.ShipmentsReconcile;
        public const string Override = eCommerceConsts.Permissions.Shipping.ShipmentsOverride;
        public const string DiscView = eCommerceConsts.Permissions.Shipping.DiscrepanciesView;
        public const string DiscResolve = eCommerceConsts.Permissions.Shipping.DiscrepanciesResolve;
        public const string MapView = eCommerceConsts.Permissions.Shipping.StatusMappingsView;
        public const string MapManage = eCommerceConsts.Permissions.Shipping.StatusMappingsManage;
        public const string MapApprove = eCommerceConsts.Permissions.Shipping.StatusMappingsApprove;

        public static readonly string[] Tat = { View, Reconcile, Override, DiscView, DiscResolve, MapView, MapManage, MapApprove };
    }

    private sealed record Tuyen(string Verb, string Duong, string Quyen, Func<Task<HttpRequestMessage>> Tao);

    /// <summary>Mỗi lời gọi gieo dữ liệu MỚI (vận đơn đang chạy / lệch mở / ánh xạ chưa duyệt) ⇒ người đủ quyền và `admin` đều nhận `200` thật.</summary>
    private IReadOnlyList<Tuyen> CacTuyen()
    {
        var n = ha.Nguon;
        return
        [
            new("GET", V1 + "/shipments/{id}/events", P.View, async () =>
            {
                var v = await W212eGieo.VanDonAsync(n, ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));
                return new(HttpMethod.Get, $"{V1}/shipments/{v.ShipmentId}/events");
            }),
            new("POST", V1 + "/shipments/{id}/reconcile", P.Reconcile, async () =>
            {
                var v = await W212eGieo.VanDonAsync(n, ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));
                return new(HttpMethod.Post, $"{V1}/shipments/{v.ShipmentId}/reconcile");
            }),
            new("POST", V1 + "/shipments/{id}/override-status", P.Override, async () =>
            {
                var v = await W212eGieo.VanDonAsync(n, ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));
                return new(HttpMethod.Post, $"{V1}/shipments/{v.ShipmentId}/override-status")
                {
                    Content = JsonContent.Create(new { targetStatus = (int)ShipmentStatus.OutForDelivery, reason = "qa sua tay" }),
                };
            }),
            new("GET", V1 + "/discrepancies", P.DiscView, () => Task.FromResult(new HttpRequestMessage(HttpMethod.Get, $"{V1}/discrepancies"))),
            new("POST", V1 + "/discrepancies/{id}/resolve", P.DiscResolve, async () =>
            {
                var v = await W212eGieo.VanDonAsync(n, ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));
                var lech = await W212eGieo.ChenLechAsync(n, null, v.ShipmentId, ShipmentDiscrepancyKind.StuckInTransit, ShipmentStatus.InTransit);
                return new(HttpMethod.Post, $"{V1}/discrepancies/{lech}/resolve") { Content = JsonContent.Create(new { resolutionNote = "qa da xu ly" }) };
            }),
            new("GET", V1 + "/status-mappings", P.MapView, () => Task.FromResult(new HttpRequestMessage(HttpMethod.Get, $"{V1}/status-mappings"))),
            new("PUT", V1 + "/status-mappings", P.MapManage, () => Task.FromResult(new HttpRequestMessage(HttpMethod.Put, $"{V1}/status-mappings")
            {
                Content = JsonContent.Create(new
                {
                    providerCode = W212eGieo.MaHang(),
                    providerStatusCode = "qa-" + Guid.NewGuid().ToString("N")[..6],
                    internalStatus = (int)ShipmentStatus.InTransit,
                    effectiveFrom = new DateOnly(2020, 1, 1),
                    isConfirmedByCarrier = false,
                }),
            })),
            new("POST", V1 + "/status-mappings/{id}/approve", P.MapApprove, async () =>
            {
                var id = Guid.NewGuid();
                await W212eGieo.MappingAsync(n, W212eGieo.MaHang(), "qa-" + Guid.NewGuid().ToString("N")[..6], ShipmentStatus.InTransit, id: id);
                return new(HttpMethod.Post, $"{V1}/status-mappings/{id}/approve");
            }),
        ];
    }

    private static async Task<(string Dong, HttpStatusCode Status)> GoiAsync(HttpClient client, Tuyen t)
    {
        using var yeuCau = await t.Tao();
        using var phanHoi = await client.SendAsync(yeuCau);
        var body = await phanHoi.Content.ReadAsStringAsync();
        // Q6: in HTTP STATUS trước body khi sai.
        return ($"HTTP {(int)phanHoi.StatusCode} {body[..Math.Min(body.Length, 200)]}", phanHoi.StatusCode);
    }

    [Fact]
    public async Task W212e_HTTP_ma_tran_8_route__401_an_danh__403_khong_quyen__403_quyen_CUA_ROUTE_KHAC__200_dung_quyen_va_admin_BR012()
    {
        using var anDanh = new HttpClient { BaseAddress = ha.Host.DiaChi };
        anDanh.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        using var khongQuyen = await ha.NguoiDungAsync();
        var theoQuyen = new Dictionary<string, HttpClient>();
        try
        {
            foreach (var q in P.Tat)
                theoQuyen[q] = await ha.NguoiDungAsync(q);

            var lech = new List<string>();
            var tuyen = CacTuyen();
            Assert.Equal(8, tuyen.Count);
            foreach (var t in tuyen)
            {
                // quyền KHÁC: quyền kế tiếp trong danh sách tám quyền (luôn ≠ quyền của route)
                var quyenKhac = P.Tat[(Array.IndexOf(P.Tat, t.Quyen) + 1) % P.Tat.Length];
                Assert.NotEqual(t.Quyen, quyenKhac);
                var cac = new (string Ten, HttpClient Client, HttpStatusCode KyVong)[]
                {
                    ("an danh", anDanh, HttpStatusCode.Unauthorized),
                    ("khong quyen", khongQuyen, HttpStatusCode.Forbidden),
                    ("quyen route khac (" + quyenKhac + ")", theoQuyen[quyenKhac], HttpStatusCode.Forbidden),
                    ("dung quyen", theoQuyen[t.Quyen], HttpStatusCode.OK),
                    ("admin", ha.Admin, HttpStatusCode.OK),
                };
                foreach (var (ten, client, kyVong) in cac)
                {
                    var (dong, status) = await GoiAsync(client, t);
                    if (status != kyVong)
                        lech.Add($"{t.Verb} {t.Duong} [{ten}]: mong {(int)kyVong} | thật {dong}");
                }
            }

            Assert.True(lech.Count == 0, "Lệch:\n" + string.Join("\n", lech));
        }
        finally
        {
            foreach (var c in theoQuyen.Values)
                c.Dispose();
        }
    }

    [Fact]
    public async Task W212e_HTTP_200_hinh_dang_body__events_la_PagedResult_khong_lo_RawPayload_SourceIp__reconcile_tra_outcome_NotSupported_BR006()
    {
        using var coQuyen = await ha.NguoiDungAsync(P.View, P.Reconcile);
        var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));

        using var ev = await coQuyen.GetAsync($"{V1}/shipments/{v.ShipmentId}/events");
        var evBody = await ev.Content.ReadAsStringAsync();
        Assert.True(ev.StatusCode == HttpStatusCode.OK, $"HTTP {(int)ev.StatusCode} {evBody}");
        using var evDoc = JsonDocument.Parse(evBody);
        Assert.Equal(JsonValueKind.Number, evDoc.RootElement.GetProperty("totalCount").ValueKind);
        Assert.Equal(JsonValueKind.Array, evDoc.RootElement.GetProperty("items").ValueKind);
        Assert.DoesNotContain("rawPayload", evBody, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("sourceIp", evBody, StringComparison.OrdinalIgnoreCase);

        using var rc = await coQuyen.PostAsync($"{V1}/shipments/{v.ShipmentId}/reconcile", null);
        var rcBody = await rc.Content.ReadAsStringAsync();
        Assert.True(rc.StatusCode == HttpStatusCode.OK, $"HTTP {(int)rc.StatusCode} {rcBody}");
        using var rcDoc = JsonDocument.Parse(rcBody);
        Assert.Equal(v.ShipmentId, rcDoc.RootElement.GetProperty("shipmentId").GetGuid());
        Assert.True(rcDoc.RootElement.TryGetProperty("outcome", out _), rcBody);
        Assert.True(rcDoc.RootElement.TryGetProperty("isReplay", out _), rcBody);
    }

    /// <summary>BR-004/BR-012 (SRS §6.1, D-548 ③): bật `IsConfirmedByCarrier` cần THÊM `StatusMappings.Approve` ⇒ thiếu ⇒ 403 thật, 0 dòng được ghi; có đủ hai quyền ⇒ 200 + `isConfirmedByCarrier = true`, `ApprovedBy` ghi vào DB.</summary>
    [Fact]
    public async Task W212e_HTTP_Upsert_IsConfirmedByCarrier_true_thieu_Approve__403_that_0_dong_ghi__du_Manage_va_Approve__200_ApprovedBy_ghi_BR004()
    {
        var prov = W212eGieo.MaHang();
        var body = new
        {
            providerCode = prov,
            providerStatusCode = "delivered",
            internalStatus = (int)ShipmentStatus.Delivered,
            effectiveFrom = new DateOnly(2020, 1, 1),
            isConfirmedByCarrier = true,
        };
        using var chiManage = await ha.NguoiDungAsync(P.MapManage);
        using var duHaiQuyen = await ha.NguoiDungAsync(P.MapManage, P.MapApprove);

        using var thieu = await chiManage.PutAsJsonAsync($"{V1}/status-mappings", body);
        var thieuBody = await thieu.Content.ReadAsStringAsync();
        Assert.True(thieu.StatusCode == HttpStatusCode.Forbidden, $"HTTP {(int)thieu.StatusCode} {thieuBody}");
        Assert.Equal(0, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpCarrierStatusMappings" where "ProviderCode" = $1""", prov));

        using var du = await duHaiQuyen.PutAsJsonAsync($"{V1}/status-mappings", body);
        var duBody = await du.Content.ReadAsStringAsync();
        Assert.True(du.StatusCode == HttpStatusCode.OK, $"HTTP {(int)du.StatusCode} {duBody}");
        using var doc = JsonDocument.Parse(duBody);
        Assert.True(doc.RootElement.GetProperty("isConfirmedByCarrier").GetBoolean());
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpCarrierStatusMappings" where "ProviderCode" = $1 and "IsConfirmedByCarrier" and "ApprovedBy" is not null""", prov));
    }

    /// <summary>D-548 ③: đóng khung đã "xác nhận cuối" cũng cần `Approve` — thiếu ⇒ 403 và khung cũ KHÔNG bị đóng (`EffectiveTo` vẫn NULL, 0 dòng mới); đủ quyền ⇒ 200, khung cũ đóng tại `EffectiveFrom` mới.</summary>
    [Fact]
    public async Task W212e_HTTP_Upsert_dong_khung_da_xac_nhan_thieu_Approve__403_khung_cu_khong_dong__du_quyen_200_khung_cu_dong_D548_3()
    {
        var prov = W212eGieo.MaHang();
        const string ma = "delivered";
        await W212eGieo.MappingAsync(ha.Nguon, prov, ma, ShipmentStatus.Delivered, xacNhan: true);
        var homNay = DateOnly.FromDateTime(DateTime.UtcNow);
        var body = new
        {
            providerCode = prov,
            providerStatusCode = ma,
            internalStatus = (int)ShipmentStatus.Returned,
            effectiveFrom = homNay,
            isConfirmedByCarrier = false,
        };
        using var chiManage = await ha.NguoiDungAsync(P.MapManage);
        using var duHaiQuyen = await ha.NguoiDungAsync(P.MapManage, P.MapApprove);

        using var thieu = await chiManage.PutAsJsonAsync($"{V1}/status-mappings", body);
        var thieuBody = await thieu.Content.ReadAsStringAsync();
        Assert.True(thieu.StatusCode == HttpStatusCode.Forbidden, $"HTTP {(int)thieu.StatusCode} {thieuBody}");
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpCarrierStatusMappings" where "ProviderCode" = $1""", prov));
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpCarrierStatusMappings" where "ProviderCode" = $1 and "EffectiveTo" is null""", prov));

        using var du = await duHaiQuyen.PutAsJsonAsync($"{V1}/status-mappings", body);
        var duBody = await du.Content.ReadAsStringAsync();
        Assert.True(du.StatusCode == HttpStatusCode.OK, $"HTTP {(int)du.StatusCode} {duBody}");
        Assert.Equal(2, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpCarrierStatusMappings" where "ProviderCode" = $1""", prov));
        Assert.Equal(1, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpCarrierStatusMappings" where "ProviderCode" = $1 and "EffectiveTo" = $2""", prov, homNay));
    }

    /// <summary>BR-008: mã `0205` đi ra HTTP là `409` thật (Host map `DeliveryStatusTransitionInvalid` → Conflict); sửa tay đích = trạng thái hiện tại ⇒ `0205` — 0 dòng `manual:*`, trạng thái nguyên.</summary>
    [Fact]
    public async Task W212e_HTTP_409_that__sua_tay_dich_bang_hien_tai__0205_Conflict_0_dong_manual_trang_thai_nguyen_BR008()
    {
        using var coQuyen = await ha.NguoiDungAsync(P.Override);
        var v = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));

        using var phanHoi = await coQuyen.PostAsJsonAsync($"{V1}/shipments/{v.ShipmentId}/override-status", new { targetStatus = (int)ShipmentStatus.InTransit, reason = "qa trung dich" });
        var body = await phanHoi.Content.ReadAsStringAsync();

        Assert.True(phanHoi.StatusCode == HttpStatusCode.Conflict, $"HTTP {(int)phanHoi.StatusCode} {body}");
        Assert.Contains("eCommerce:Shipping:0205", body, StringComparison.Ordinal);
        Assert.Equal(0, await W212eGieo.DemAsync(ha.Nguon, """select count(*) from "ShpShipmentEvents" where "ProviderEventId" like 'manual:%' and "ProviderTrackingCode" = $1""", v.Tracking!));
        Assert.Equal((int)ShipmentStatus.InTransit, await W212eGieo.DemAsync(ha.Nguon, """select "Status" from "ShpShipments" where "Id" = $1""", v.ShipmentId));
    }
}

/// <summary>
/// `SHP-002` lát `W21-2e` lượt 2a (phiên `N255`, vai `qa`) — <b>đường tay <c>TriggerReconcileAsync</c> (<c>ShipmentManualReconcileService</c>) trên hạ tầng THẬT</b>: Host ABP trong tiến trình + PostgreSQL 17 + Redis 7
/// của Testcontainers (`LoyaltyHostFixture`). Dịch vụ tay, reconciler, mapper, writer, repo, UoW, `IIdempotencyGuard`, khoá Redis, outbox đều THẬT; chỉ GIẢ: reader hãng (hãng thật chưa có reader — Q1), Setting, `IClock`,
/// khoá bọc (ép "bận" theo tên), hook repo (dựng ca đua `xmin`). Phủ: TC-53 (c)(e) + `xmin` ⇒ `0205`, `Q14` (D-547), TC-39 phần đường tay, TC-31 đường tay.
/// </summary>
[Collection("loyalty-host")]
public class ShippingHubW212eHostTests(LoyaltyHostFixture ha)
{
    private const string Err0113 = "eCommerce:Shipping:0113";
    private const string Err0204 = "eCommerce:Shipping:0204";
    private const string Err0205 = "eCommerce:Shipping:0205";

    // ═════════════════════════ hạ tầng ghi nhận / giả ═════════════════════════

    private sealed class DoLoi
    {
        public ConcurrentQueue<(LogLevel Level, string Text)> Entries { get; } = new();
        public IReadOnlyList<string> At(LogLevel l) => Entries.Where(e => e.Level == l).Select(e => e.Text).ToList();
        public string All => string.Join("\n", Entries.Select(e => e.Text));
    }

    private sealed class LogGom<T>(DoLoi nguon) : ILogger<T>
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var sb = new StringBuilder(formatter(state, exception));
            if (state is IEnumerable<KeyValuePair<string, object?>> kvs)
            {
                foreach (var kv in kvs)
                    sb.Append('|').Append(kv.Key).Append('=').Append(kv.Value);
            }

            if (exception is not null)
                sb.Append('|').Append(exception);
            nguon.Entries.Enqueue((logLevel, sb.ToString()));
        }
    }

    /// <summary>`MeterListener` thật. <paramref name="chup"/> chạy ĐỒNG BỘ ngay lúc điểm đo được phát (đọc DB bằng kết nối KHÁC ⇒ chỉ thấy dữ liệu ĐÃ commit); <paramref name="nem"/> ⇒ callback ném lỗi (TC-31).</summary>
    private sealed class DoMetric : IDisposable
    {
        private readonly Meter _meter = new("qa-shp002-e-" + Guid.NewGuid().ToString("N"));
        private readonly MeterListener _l = new();
        public ConcurrentQueue<(string Name, long Value, Dictionary<string, string?> Tags, string? Chup)> Points { get; } = new();
        public eCommerceMetrics Metrics { get; }

        public DoMetric(Func<string?>? chup = null, bool nem = false)
        {
            _l.InstrumentPublished = (i, l) =>
            {
                if (ReferenceEquals(i.Meter, _meter))
                    l.EnableMeasurementEvents(i);
            };
            _l.SetMeasurementEventCallback<long>((i, v, tags, _) =>
            {
                var d = new Dictionary<string, string?>();
                foreach (var t in tags)
                    d[t.Key] = t.Value?.ToString();
                Points.Enqueue((i.Name, v, d, chup?.Invoke()));
                if (nem)
                    throw new InvalidOperationException("listener metric nổ (qa TC-31)");
            });
            _l.Start();
            Metrics = new eCommerceMetrics(_meter);
        }

        public long Sum(string name, params (string K, string V)[] tags)
            => Points.Where(p => p.Name == name && tags.All(t => p.Tags.TryGetValue(t.K, out var v) && v == t.V)).Sum(p => p.Value);

        public void Dispose()
        {
            _l.Dispose();
            _meter.Dispose();
        }
    }

    private sealed class DongHo(IOptions<AbpClockOptions> o, ICurrentTimezoneProvider c, ITimezoneProvider t) : Clock(o, c, t)
    {
        public DateTime Moc { get; set; } = DateTime.UtcNow;
        public override DateTime Now => Moc;
    }

    private sealed class CaiDat : ISettingProvider
    {
        public Dictionary<string, string> GiaTri { get; } = new();
        public Task<string?> GetOrNullAsync(string name) => Task.FromResult(GiaTri.TryGetValue(name, out var v) ? v : null);
        public Task<List<SettingValue>> GetAllAsync(string[] names) => Task.FromResult(names.Where(GiaTri.ContainsKey).Select(n => new SettingValue(n, GiaTri[n])).ToList());
        public Task<List<SettingValue>> GetAllAsync() => Task.FromResult(GiaTri.Select(kv => new SettingValue(kv.Key, kv.Value)).ToList());
    }

    private sealed class KhoaGia(IAbpDistributedLock inner, Func<string, bool> ban) : IAbpDistributedLock
    {
        public ConcurrentQueue<string> DaXin { get; } = new();

        public Task<IAbpDistributedLockHandle?> TryAcquireAsync(string name, TimeSpan timeout = default, CancellationToken cancellationToken = default)
        {
            DaXin.Enqueue(name);
            return ban(name) ? Task.FromResult<IAbpDistributedLockHandle?>(null) : inner.TryAcquireAsync(name, timeout, cancellationToken);
        }
    }

    private sealed class DocGia(string prov, Func<string, Task<CarrierShipmentStatusResult?>> tra) : IShippingCarrierStatusReader
    {
        public string ProviderCode => prov;
        public ConcurrentQueue<string> DaGoi { get; } = new();

        public async Task<CarrierShipmentStatusResult> GetStatusAsync(string providerTrackingCode, CancellationToken ct = default)
        {
            DaGoi.Enqueue(providerTrackingCode);
            return (await tra(providerTrackingCode))!;
        }
    }

    private sealed class FactoryGia(Dictionary<string, IShippingCarrierStatusReader> readers) : IShippingCarrierProviderFactory
    {
        public IShippingCarrierProvider Get(string providerCode) => throw new NotSupportedException();
        public bool IsSupported(string providerCode) => readers.ContainsKey(providerCode);
        public IShippingCarrierLookup? TryGetLookup(string providerCode) => null;
        public IShippingCarrierStatusReader? TryGetStatusReader(string providerCode) => readers.GetValueOrDefault(providerCode);
    }

    private sealed class Rig : IDisposable
    {
        public IServiceScope Scope { get; init; } = default!;
        public DoLoi Log { get; } = new();
        public DoMetric Metric { get; set; } = default!;
        public CaiDat Settings { get; } = new();
        public DongHo Clock { get; set; } = default!;
        public KhoaGia Lock { get; set; } = default!;
        public Dictionary<string, IShippingCarrierStatusReader> Readers { get; } = new();
        public ICurrentTenant Tenant { get; set; } = default!;
        public ShipmentReconciler Reconciler { get; set; } = default!;
        public ShipmentManualReconcileService Tay { get; set; } = default!;
        public ShipmentReconcileJob Job { get; set; } = default!;

        public DocGia Doc(string prov, Func<string, Task<CarrierShipmentStatusResult?>> tra)
        {
            var r = new DocGia(prov, tra);
            Readers[prov] = r;
            return r;
        }

        public DocGia Doc(string prov, Func<string, CarrierShipmentStatusResult?> tra) => Doc(prov, ma => Task.FromResult(tra(ma)));

        public void Dispose()
        {
            Metric.Dispose();
            Scope.Dispose();
        }
    }

    private Rig Dung(
        Func<IRepository<ShipmentEvent, Guid>, IRepository<ShipmentEvent, Guid>>? boEvents = null,
        Func<string, bool>? khoaBan = null,
        Func<string?>? chupMetric = null,
        bool listenerNem = false)
    {
        var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        var rig = new Rig { Scope = scope };
        rig.Metric = new DoMetric(chupMetric, listenerNem);
        rig.Tenant = sp.GetRequiredService<ICurrentTenant>();
        rig.Clock = new DongHo(sp.GetRequiredService<IOptions<AbpClockOptions>>(), sp.GetRequiredService<ICurrentTimezoneProvider>(), sp.GetRequiredService<ITimezoneProvider>());
        rig.Lock = new KhoaGia(sp.GetRequiredService<IAbpDistributedLock>(), khoaBan ?? (_ => false));

        var exec = sp.GetRequiredService<IAsyncQueryableExecuter>();
        var uow = sp.GetRequiredService<IUnitOfWorkManager>();
        var events = sp.GetRequiredService<IRepository<ShipmentEvent, Guid>>();
        var discRepo = sp.GetRequiredService<IRepository<ShipmentDiscrepancy, Guid>>();
        var guard = sp.GetRequiredService<IIdempotencyGuard>();
        var mapper = new CarrierStatusMapper(sp.GetRequiredService<IRepository<CarrierStatusMapping, Guid>>(), exec, rig.Tenant);
        var writer = new ShipmentDiscrepancyWriter(discRepo, exec, uow, new LogGom<ShipmentDiscrepancyWriter>(rig.Log), rig.Metric.Metrics);
        var bus = sp.GetRequiredService<IDistributedEventBus>();
        var guid = sp.GetRequiredService<IGuidGenerator>();
        var shipments = sp.GetRequiredService<IRepository<Shipment, Guid>>();

        rig.Reconciler = new ShipmentReconciler(
            shipments,
            boEvents is null ? events : boEvents(events),
            uow,
            new FactoryGia(rig.Readers),
            mapper,
            writer,
            bus,
            guid,
            rig.Clock,
            rig.Settings,
            sp.GetRequiredService<ICorrelationIdProvider>(),
            new LogGom<ShipmentReconciler>(rig.Log),
            rig.Metric.Metrics);

        rig.Tay = new ShipmentManualReconcileService(shipments, uow, rig.Lock, guard, rig.Reconciler, rig.Clock, new LogGom<ShipmentManualReconcileService>(rig.Log), rig.Metric.Metrics);

        rig.Job = new ShipmentReconcileJob(
            shipments, rig.Reconciler, writer, rig.Lock, guard, bus, uow, rig.Tenant, sp.GetRequiredService<IDataFilter>(), exec,
            rig.Settings, rig.Clock, guid, new LogGom<ShipmentReconcileJob>(rig.Log), rig.Metric.Metrics);
        return rig;
    }

    // ═════════════════════════ gieo / đọc dữ liệu ═════════════════════════

    private static string MaHang() => W212eGieo.MaHang();

    private Task ExecAsync(string sql, params object?[] tham) => W212eGieo.ExecAsync(ha.Nguon, sql, tham);

    private Task<long> DemAsync(string sql, params object[] tham) => W212eGieo.DemAsync(ha.Nguon, sql, tham);

    private Task<W212eGieo.VanDon> VanDonAsync(ShipmentStatus status, string? prov = null, int daDem = 0, DateTime? moc = null, string? lyDoCu = null)
        => W212eGieo.VanDonAsync(ha.Nguon, status, prov: prov, daDem: daDem, moc: moc, lyDoCu: lyDoCu);

    private sealed record VD(int Status, int Nguon, DateTime? XacNhan, int Dem, DateTime? LastRecon, string? LyDo);

    private async Task<VD> DocVanDonAsync(Guid id)
    {
        await using var cmd = ha.Nguon.CreateCommand("""select "Status","StatusSource","ConfirmedAtUtc","ReconcileAttemptCount","LastReconciledAtUtc","FailureReason" from "ShpShipments" where "Id" = $1""");
        cmd.Parameters.AddWithValue(id);
        await using var r = await cmd.ExecuteReaderAsync();
        Assert.True(await r.ReadAsync());
        return new VD(r.GetInt32(0), r.GetInt32(1), r.IsDBNull(2) ? null : r.GetDateTime(2), r.GetInt32(3), r.IsDBNull(4) ? null : r.GetDateTime(4), r.IsDBNull(5) ? null : r.GetString(5));
    }

    private Task<long> DemDongSoAsync(Guid shipmentId)
        => DemAsync("""select count(*) from "ShpShipmentEvents" where "ProviderEventId" like $1""", "reconcile:%:" + shipmentId.ToString("N"));

    private Task<long> DemLechAsync(Guid shipmentId) => DemAsync("""select count(*) from "ShpDiscrepancies" where "ShipmentId" = $1""", shipmentId);

    private Task<long> DemOutboxAsync(string tenEto, Guid shipmentId)
        => DemAsync("""select count(*) from "AbpEventOutbox" where "EventName" ilike $1 and convert_from("EventData", 'UTF8') ilike $2""", "%" + tenEto + "%", "%" + shipmentId + "%");

    private async Task<ReconcileResultDto> TayAsync(Rig rig, W212eGieo.VanDon c)
    {
        using (rig.Tenant.Change(c.Tenant))
            return await rig.Tay.TriggerAsync(c.ShipmentId);
    }

    private async Task<Exception?> TayLoiAsync(Rig rig, W212eGieo.VanDon c)
    {
        try
        {
            await TayAsync(rig, c);
            return null;
        }
        catch (Exception ex)
        {
            return ex;
        }
    }

    private static CarrierShipmentStatusResult Tt(string ma, DateTime? luc = null) => CarrierShipmentStatusResult.Status(ma, luc, null, null, null);

    // ═════════════════════════ TC-53 (c)(e) + xmin ═════════════════════════

    /// <summary>TC-53 (c) / BR-002 / S23: bấm 2 lần cùng phút cùng vận đơn ⇒ lần 2 `IsReplay = true` (giữ `Outcome`/`RunId` lần đầu), **0 gọi hãng thêm, 0 dòng sổ mới, 0 ETO thêm**; sang phút kế ⇒ chạy thật (runId khác).</summary>
    [Fact]
    public async Task TC53c_BR002_bam_hai_lan_cung_phut__lan_2_IsReplay_0_goi_hang_them_0_dong_so_moi_0_ETO_them__phut_ke_chay_that()
    {
        var c = await VanDonAsync(ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));
        await W212eGieo.BoMappingAsync(ha.Nguon, c.Prov);
        using var rig = Dung();
        var doc = rig.Doc(c.Prov, _ => Tt("out", DateTime.UtcNow.AddMinutes(-10)));
        var runDuKien = ShipmentEventKeys.ManualRunId(rig.Clock.Now.ToUniversalTime());

        var lan1 = await TayAsync(rig, c);
        var lan2 = await TayAsync(rig, c);

        Assert.Equal(ShipmentReconcileOutcome.Applied, lan1.Outcome);
        Assert.False(lan1.IsReplay);
        Assert.Equal(runDuKien, lan1.RunId);
        Assert.StartsWith("man:", lan1.RunId, StringComparison.Ordinal);
        Assert.True(lan2.IsReplay);
        Assert.Equal(lan1.Outcome, lan2.Outcome);
        Assert.Equal(lan1.RunId, lan2.RunId);
        Assert.Equal(lan1.Status, lan2.Status);
        Assert.Single(doc.DaGoi);                                                  // 0 gọi hãng thêm
        Assert.Equal(1, await DemDongSoAsync(c.ShipmentId));                       // 0 dòng sổ mới
        Assert.Equal(1, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        Assert.Equal((int)ShipmentStatus.OutForDelivery, (await DocVanDonAsync(c.ShipmentId)).Status);

        rig.Clock.Moc = rig.Clock.Moc.AddMinutes(1);                               // phút kế ⇒ khoá guard khác ⇒ chạy thật (trạng thái đã đổi ⇒ Unchanged)
        var lan3 = await TayAsync(rig, c);
        Assert.False(lan3.IsReplay);
        Assert.NotEqual(lan1.RunId, lan3.RunId);
        Assert.Equal(2, doc.DaGoi.Count);
    }

    /// <summary>TC-53 (e): đã có dòng sổ `reconcile:man:{phút}:{id}` TRƯỚC khi guard thấy khoá ⇒ guard `DaThucThi` chạy reconciler ⇒ trùng `UX_ShpShipmentEvents_…` (23505 bắt THEO TÊN) ⇒ `Unchanged` + `IsReplay = true`, 1 dòng sổ, 0 lệch/ETO, trạng thái nguyên.</summary>
    [Fact]
    public async Task TC53e_co_san_dong_so_reconcile_man__Unchanged_IsReplay_1_dong_so_0_lech_0_ETO_trang_thai_nguyen()
    {
        var c = await VanDonAsync(ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));
        await W212eGieo.BoMappingAsync(ha.Nguon, c.Prov);
        using var rig = Dung();
        var doc = rig.Doc(c.Prov, _ => Tt("out", DateTime.UtcNow.AddMinutes(-10)));
        var run = ShipmentEventKeys.ManualRunId(rig.Clock.Now.ToUniversalTime());
        await ChenDongSoAsync(c, ShipmentEventKeys.Reconcile(run, c.ShipmentId));

        var dto = await TayAsync(rig, c);

        Assert.Equal(ShipmentReconcileOutcome.Unchanged, dto.Outcome);
        Assert.True(dto.IsReplay);
        Assert.Equal(run, dto.RunId);
        Assert.Equal(1, await DemDongSoAsync(c.ShipmentId));                       // chỉ dòng chèn sẵn
        Assert.Equal(0, await DemLechAsync(c.ShipmentId));
        Assert.Equal(0, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        Assert.Equal((int)ShipmentStatus.InTransit, (await DocVanDonAsync(c.ShipmentId)).Status);
        Assert.Single(doc.DaGoi);                                                  // reconciler có chạy 1 lần (guard `DaThucThi`), dòng sổ chặn ở DB
    }

    private async Task ChenDongSoAsync(W212eGieo.VanDon c, string eventId)
    {
        var raw = "{\"event_id\":\"" + eventId + "\",\"status\":\"out\"}";
        var nhanLuc = DateTime.UtcNow;
        var ev = new ShipmentEvent(
            Guid.NewGuid(), c.Tenant, c.Prov, eventId, c.Tracking, "out",
            nhanLuc.AddSeconds(-5), nhanLuc, CanonicalJsonHasher.Bam(raw), CanonicalJsonHasher.PhienBanHienHanh, raw, "198.51.100.7", null);
        using var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        using (sp.GetRequiredService<ICurrentTenant>().Change(c.Tenant))
        {
            using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
            await sp.GetRequiredService<IRepository<ShipmentEvent, Guid>>().InsertAsync(ev, autoSave: true);
            await uow.CompleteAsync();
        }
    }

    /// <summary>TC-53 / E7 / TC-31 (rollback): guard `DaThucThi` + `xmin` lệch (người khác ghi vận đơn giữa chừng) ⇒ NÉM `0205` `reason = ConcurrencyConflict` (Host map ⇒ 409, chứng minh ở lớp HTTP) — rollback: 0 dòng sổ, đếm nguyên,
    /// 0 ETO, **0 điểm đo** nào được phát (điểm phát chỉ SAU commit).</summary>
    [Fact]
    public async Task TC53_TC31_xmin_lech_qua_duong_tay__NEM_0205_ConcurrencyConflict_rollback_0_dong_so_0_ETO_0_diem_do_metric()
    {
        var c = await VanDonAsync(ShipmentStatus.PickedUp, daDem: 1, moc: DateTime.UtcNow.AddHours(-1));
        await W212eGieo.BoMappingAsync(ha.Nguon, c.Prov);
        using var rig = Dung(boEvents: r => QaHookRepoProxy.Boc(r, () => ExecAsync("""update "ShpShipments" set "ProviderStatusCode" = 'race' where "Id" = $1""", c.ShipmentId)));
        rig.Doc(c.Prov, _ => Tt("delivered", DateTime.UtcNow));

        var err = await TayLoiAsync(rig, c);

        var be = Assert.IsType<BusinessException>(err);
        Assert.Equal(Err0205, be.Code);
        Assert.Equal("ConcurrencyConflict", be.Data["reason"]);
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal((int)ShipmentStatus.PickedUp, vd.Status);
        Assert.Equal(1, vd.Dem);
        Assert.Equal(0, await DemDongSoAsync(c.ShipmentId));
        Assert.Equal(0, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        Assert.Empty(rig.Metric.Points);                                           // TC-31: không phát điểm đo khi rollback
    }

    // ═════════════════════════ Q14 (D-547) ═════════════════════════

    /// <summary>
    /// Q14 / D-547 (TC-38/TC-39 nhánh hấp thụ giữa chừng): đếm đặt sẵn `Max − 1`; reader GIẢ đưa vận đơn sang `Delivered` (webhook, UoW riêng) TRONG LÚC `GetStatusAsync` rồi trả `Failure`/`NotFound` ⇒ `CarrierFailed` + `FailureCode` đã che;
    /// vận đơn `Delivered` (đã hấp thụ) — đếm + `FailureReason` GIỮ NGUYÊN (không tăng), **0 `StuckInTransit`** (không xét trần), `shipping_reconcile_failed_total` +1, 1 `Warning` "hấp thụ giữa chừng".
    /// </summary>
    [Theory]
    [InlineData("loi")]
    [InlineData("khong_thay")]
    public async Task Q14_CarrierFailed_HapThuGiuaChung_D547__dem_va_FailureReason_giu_0_StuckInTransit_failed_total_1(string kieu)
    {
        var c = await VanDonAsync(ShipmentStatus.InTransit, daDem: 2, moc: DateTime.UtcNow.AddHours(-1), lyDoCu: "ly-do-cu-qa");
        using var rig = Dung();
        rig.Settings.GiaTri[ShippingHubSettingNames.MaxReconcileAttempts] = "3";
        rig.Doc(c.Prov, async _ =>
        {
            // webhook đưa vận đơn về Delivered (BR-004: ConfirmedAtUtc + StatusSource = Reconciliation) NGAY trong lúc ta gọi hãng
            await ExecAsync("""update "ShpShipments" set "Status" = $2, "StatusSource" = 1, "ConfirmedAtUtc" = now() where "Id" = $1""", c.ShipmentId, (int)ShipmentStatus.Delivered);
            return kieu == "loi" ? CarrierShipmentStatusResult.Failure(CarrierFailureKind.Transient, Err0113, "timeout") : CarrierShipmentStatusResult.NotFound();
        });

        var dto = await TayAsync(rig, c);

        Assert.Equal(ShipmentReconcileOutcome.CarrierFailed, dto.Outcome);
        Assert.Equal(kieu == "loi" ? Err0113 : Err0204, dto.FailureCode);
        Assert.Equal(ShipmentStatus.Delivered, dto.Status);
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal((int)ShipmentStatus.Delivered, vd.Status);
        Assert.Equal(2, vd.Dem);                                                   // KHÔNG tăng (D-547)
        Assert.Equal("ly-do-cu-qa", vd.LyDo);                                      // KHÔNG ghi FailureReason mới
        Assert.Equal(0, await DemLechAsync(c.ShipmentId));                         // 0 StuckInTransit (không xét trần)
        Assert.Equal(1, rig.Metric.Sum("shipping_reconcile_failed_total", ("provider", c.Prov)));
        Assert.Single(rig.Log.At(LogLevel.Warning), t => t.Contains("hấp thụ giữa chừng", StringComparison.Ordinal));
    }

    // ═════════════════════════ TC-39 phần đường tay ═════════════════════════

    /// <summary>
    /// TC-39 (phần `TriggerReconcileAsync`): vận đơn chạm trần `ReconcileAttemptCount = Max` — job BỎ QUA (0 gọi hãng); đối soát tay thành công ⇒ đếm = 0, `LastReconciledAtUtc` đặt, **job chọn lại được** (gọi hãng lần sau);
    /// thất bại × 3 qua đường tay (`MaxReconcileAttempts = 3`) ⇒ đếm = 3, ĐÚNG 1 `Discrepancy` `StuckInTransit` (`ActualStatus` NULL), outcome `CarrierFailed`.
    /// </summary>
    [Fact]
    public async Task TC39_duong_tay__cham_tran_job_bo_qua__tay_thanh_cong_dem_0_job_chon_lai__that_bai_x3_dung_1_StuckInTransit()
    {
        var prov = MaHang();
        await W212eGieo.BoMappingAsync(ha.Nguon, prov);
        var daTran = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.InTransit, prov: prov, daDem: 3, moc: DateTime.UtcNow.AddHours(-1), lyDoCu: "tran");
        using var rig = Dung();
        rig.Settings.GiaTri[ShippingHubSettingNames.MaxReconcileAttempts] = "3";
        // Job quét CẢ DB dùng chung và ghi bản ghi guard theo (hãng, tenant, PHÚT): đặt đồng hồ giả sang một phút ngẫu nhiên +3..+18 giờ (dưới ngưỡng quá hạn) để khoá guard của ca này
        // KHÔNG trùng khoá của job ở ca khác (`W21-2d`) chạy ở phút thật — nếu không, ca đó thấy `XungDotPayload`/bản phát lại và log `Error` lạ.
        rig.Clock.Moc = DateTime.UtcNow.AddHours(3).AddMinutes(Random.Shared.Next(0, 900));
        var doc = rig.Doc(prov, _ => Tt("transit", DateTime.UtcNow.AddHours(-9)));

        await rig.Job.ChayAsync();
        Assert.DoesNotContain(daTran.Tracking!, doc.DaGoi);                        // job bỏ qua vận đơn chạm trần

        var tay = await TayAsync(rig, daTran);

        Assert.Equal(ShipmentReconcileOutcome.Unchanged, tay.Outcome);
        Assert.False(tay.IsReplay);
        var vd = await DocVanDonAsync(daTran.ShipmentId);
        Assert.Equal(0, vd.Dem);
        Assert.NotNull(vd.LastRecon);
        Assert.Equal(1, doc.DaGoi.Count(x => x == daTran.Tracking));

        rig.Clock.Moc = rig.Clock.Moc.AddMinutes(1);                               // sang kỳ job khác (guard job theo phút) — job chọn lại được
        await ExecAsync("""update "ShpShipments" set "LastReconciledAtUtc" = $2 where "Id" = $1""", daTran.ShipmentId, DateTime.UtcNow.AddHours(-5));
        await rig.Job.ChayAsync();
        Assert.Equal(2, doc.DaGoi.Count(x => x == daTran.Tracking));

        // thất bại × 3 qua đường tay ⇒ đếm = 3, đúng 1 StuckInTransit
        var hong = await W212eGieo.VanDonAsync(ha.Nguon, ShipmentStatus.InTransit, prov: prov, moc: DateTime.UtcNow.AddHours(-1));
        rig.Readers[prov] = new DocGia(prov, _ => Task.FromResult<CarrierShipmentStatusResult?>(CarrierShipmentStatusResult.Failure(CarrierFailureKind.Transient, Err0113, "x")));
        for (var i = 0; i < 3; i++)
        {
            rig.Clock.Moc = rig.Clock.Moc.AddMinutes(1);                           // mỗi lần một phút ⇒ không dính guard phát lại
            var kq = await TayAsync(rig, hong);
            Assert.Equal(ShipmentReconcileOutcome.CarrierFailed, kq.Outcome);
            Assert.False(kq.IsReplay);
        }

        Assert.Equal(3, (await DocVanDonAsync(hong.ShipmentId)).Dem);
        Assert.Equal(1, await DemAsync("""select count(*) from "ShpDiscrepancies" where "ShipmentId" = $1 and "Kind" = $2 and "ActualStatus" is null""", hong.ShipmentId, (int)ShipmentDiscrepancyKind.StuckInTransit));
        Assert.Equal(1, await DemLechAsync(hong.ShipmentId));
    }

    // ═════════════════════════ TC-31 đường tay ═════════════════════════

    /// <summary>TC-31 / BR-014: điểm phát metric của đường tay SAU commit — lúc `webhook_missing` được phát, một kết nối KHÁC đã thấy `Status = Delivered` (7) ĐÃ commit.</summary>
    [Fact]
    public async Task TC31_BR014_duong_tay__diem_phat_webhook_missing_SAU_commit__ket_noi_khac_da_thay_Delivered()
    {
        var c = await VanDonAsync(ShipmentStatus.PickedUp, moc: DateTime.UtcNow.AddHours(-1));
        await W212eGieo.BoMappingAsync(ha.Nguon, c.Prov, xacNhanKetThuc: true);   // D-550 C1: đối soát xác nhận Delivered ⇒ cờ true ở arrange
        using var rig = Dung(chupMetric: () =>
        {
            using var cmd = ha.Nguon.CreateCommand("""select "Status" from "ShpShipments" where "Id" = $1""");
            cmd.Parameters.AddWithValue(c.ShipmentId);
            return Convert.ToString(cmd.ExecuteScalar());
        });
        rig.Doc(c.Prov, _ => Tt("delivered", DateTime.UtcNow));

        var dto = await TayAsync(rig, c);

        Assert.Equal(ShipmentReconcileOutcome.Applied, dto.Outcome);
        var diem = Assert.Single(rig.Metric.Points, p => p.Name == "shipping_webhook_missing_total");
        Assert.Equal("7", diem.Chup);                                              // đã commit khi điểm đo phát
        Assert.Equal(c.Prov, diem.Tags["provider"]);
    }

    /// <summary>TC-31 / BR-014: listener metric ném lỗi ở MỌI điểm đo ⇒ kết quả đường tay + DB y như khi không có metric (đã `Applied`, `Delivered`, 1 dòng sổ, 1 ETO).</summary>
    [Fact]
    public async Task TC31_BR014_duong_tay__listener_metric_nem_loi__Applied_DB_ETO_nhu_cu()
    {
        var c = await VanDonAsync(ShipmentStatus.PickedUp, moc: DateTime.UtcNow.AddHours(-1));
        await W212eGieo.BoMappingAsync(ha.Nguon, c.Prov, xacNhanKetThuc: true);   // D-550 C1: đối soát xác nhận Delivered ⇒ cờ true ở arrange
        using var rig = Dung(listenerNem: true);
        rig.Doc(c.Prov, _ => Tt("delivered", DateTime.UtcNow));

        var dto = await TayAsync(rig, c);

        Assert.Equal(ShipmentReconcileOutcome.Applied, dto.Outcome);
        Assert.Equal(ShipmentStatus.Delivered, dto.Status);
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal((int)ShipmentStatus.Delivered, vd.Status);
        Assert.NotNull(vd.XacNhan);
        Assert.Equal(1, await DemDongSoAsync(c.ShipmentId));
        Assert.Equal(1, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        Assert.NotEmpty(rig.Metric.Points);                                        // listener có chạy (và ném) — nghiệp vụ vẫn xong
    }

    /// <summary>
    /// TC-54 (a)(b) / BR-004 / D-550 — đường TAY (`TriggerReconcileAsync`, `ShipmentManualReconcileService`) cùng luật với job: cờ `false` ⇒ KHÔNG xác nhận (giữ `OutForDelivery`, 0 `ConfirmedAtUtc`, `StatusSource` không đổi,
    /// 0 ETO `Delivered`, `Unchanged`); cờ `true` ⇒ `Applied` + `Reconciliation` + `ConfirmedAtUtc` + 1 ETO `Delivered`.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TC54_BR004_D550_a_b_duong_tay__co_quyet_dinh_xac_nhan_Delivered(bool coXacNhan)
    {
        var c = await VanDonAsync(ShipmentStatus.OutForDelivery, moc: DateTime.UtcNow.AddHours(-1));
        await W212eGieo.BoMappingAsync(ha.Nguon, c.Prov, xacNhanKetThuc: coXacNhan);
        var truoc = await DocVanDonAsync(c.ShipmentId);
        using var rig = Dung();
        rig.Doc(c.Prov, _ => Tt("delivered", DateTime.UtcNow));

        var dto = await TayAsync(rig, c);

        var vd = await DocVanDonAsync(c.ShipmentId);
        if (coXacNhan)
        {
            Assert.Equal(ShipmentReconcileOutcome.Applied, dto.Outcome);
            Assert.Equal((int)ShipmentStatus.Delivered, vd.Status);
            Assert.Equal((int)ShipmentStatusSource.Reconciliation, vd.Nguon);
            Assert.NotNull(vd.XacNhan);
            Assert.Equal(1, await DemOutboxAsync("ShipmentDelivered", c.ShipmentId));
        }
        else
        {
            Assert.Equal(ShipmentReconcileOutcome.Unchanged, dto.Outcome);
            Assert.Equal((int)ShipmentStatus.OutForDelivery, vd.Status);
            Assert.Equal(truoc.Nguon, vd.Nguon);
            Assert.Null(vd.XacNhan);
            Assert.Equal(0, await DemOutboxAsync("ShipmentDelivered", c.ShipmentId));
            Assert.Equal(0, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        }
    }

    /// <summary>TC-31 / S19: `Created` + khoá `shipment-create` bận ⇒ `Busy` (0 bản ghi guard, 0 gọi hãng, đếm giữ), `lock_skipped` +1 (điểm đo thật).</summary>
    [Fact]
    public async Task TC31_S19_duong_tay_Created_khoa_ban__Busy_0_goi_hang_dem_giu_lock_skipped_1()
    {
        var (dto, rig, c, tenKhoaBan, doc) = await ChayCreatedBanAsync(listenerNem: false);
        using (rig)
        {
            Assert.Equal(ShipmentReconcileOutcome.Busy, dto.Outcome);
            Assert.Equal(1, rig.Metric.Sum("lock_skipped_total", (eCommerceMetricTags.Module, "shipping")));
            AssertBusy(dto, rig, c, tenKhoaBan, doc);
        }
    }

    /// <summary>
    /// TC-31 / BR-014 (lỗi metric KHÔNG được làm hỏng nghiệp vụ): listener ném lỗi ở điểm `lock_skipped` của đường tay ⇒ kết quả vẫn phải là `Busy` (không 500).
    /// ⚠ **ĐỎ CÓ CHỦ ĐÍCH — BUG ở code `be`**: `ShipmentManualReconcileService.cs:91` gọi trực tiếp `_metrics?.LockSkipped.Add(...)` không bọc `try/catch` (khác `ShippingWebhookTelemetry.LockSkipped`, đã nuốt lỗi) ⇒ ngoại lệ listener lan ra thành 500.
    /// QA không sửa code sản phẩm và không nới ca này; xanh khi `be` đổi sang `ShippingWebhookTelemetry.LockSkipped(_metrics)`.
    /// </summary>
    [Fact]
    public async Task TC31_BR014_S19_duong_tay_Created_khoa_ban__listener_nem_loi_van_Busy_khong_500()
    {
        var (dto, rig, c, tenKhoaBan, doc) = await ChayCreatedBanAsync(listenerNem: true);
        using (rig)
            AssertBusy(dto, rig, c, tenKhoaBan, doc);
    }

    private async Task<(ReconcileResultDto Dto, Rig Rig, W212eGieo.VanDon C, string TenKhoaBan, DocGia Doc)> ChayCreatedBanAsync(bool listenerNem)
    {
        var c = await VanDonAsync(ShipmentStatus.Created, daDem: 1);
        var tenKhoaBan = ShippingHubLockKeys.ShipmentCreate(null, c.OrderId);
        var rig = Dung(khoaBan: ten => ten == tenKhoaBan, listenerNem: listenerNem);
        var doc = rig.Doc(c.Prov, _ => Tt("transit"));
        try
        {
            return (await TayAsync(rig, c), rig, c, tenKhoaBan, doc);
        }
        catch
        {
            rig.Dispose();
            throw;
        }
    }

    // ═════════════════════════ W21-4 (N257): khe còn mở (3) + TC-53 (d) với guard THẬT ═════════════════════════

    private Task<long> DemGuardAsync(Guid shipmentId)
        => DemAsync("""select count(*) from "MsgIdempotencyRecords" m where position($1 in to_jsonb(m)::text) > 0""", shipmentId.ToString("N"));

    /// <summary>
    /// SRS §6.1 "`NotEligible` muộn" (S25) ở ĐƯỜNG TAY — hai điểm: (i) `truoc_doc_anh`: webhook hấp thụ vận đơn SAU bước 1b nhưng TRƯỚC khi reconciler đọc ảnh (chen ở lúc xin khoá `shipment-create`, vận đơn `Created`) — chưa gọi hãng;
    /// (ii) `sau_goi_hang`: hấp thụ TRONG LÚC gọi hãng thành công (đã tốn quota) — 0 ghi. Cả hai chạy TRONG `xuLy` của guard ⇒ CÓ đúng 1 bản ghi guard, `RunId = null`, `IsReplay = false` lần đầu, 0 dòng sổ/lệch/ETO, đếm + `LastReconciledAtUtc` giữ.
    /// Bấm lại cùng phút khi vận đơn VẪN hấp thụ ⇒ bước 1b trả `NotEligible` mới (KHÔNG qua guard: 0 bản ghi guard thêm, 0 khoá, 0 gọi hãng); chỉ khi trạng thái bị đưa NGƯỢC ra khỏi hấp thụ (test dựng bằng SQL — production không có đường này) guard mới phát lại ⇒ `IsReplay = true`.
    /// </summary>
    [Theory]
    [InlineData("truoc_doc_anh")]
    [InlineData("sau_goi_hang")]
    public async Task S25_NotEligible_muon_duong_tay__co_ban_ghi_guard_lan_dau_IsReplay_0_0_ghi_dem_giu__bam_lai_khi_con_hap_thu_la_1b_moi__guard_chi_phat_lai_khi_het_hap_thu(string cach)
    {
        var truoc = cach == "truoc_doc_anh";
        var c = await VanDonAsync(truoc ? ShipmentStatus.Created : ShipmentStatus.InTransit, daDem: 1, moc: truoc ? null : DateTime.UtcNow.AddHours(-1));
        await W212eGieo.BoMappingAsync(ha.Nguon, c.Prov);
        var tenKhoa = ShippingHubLockKeys.ShipmentCreate(c.Tenant, c.OrderId);
        var daHapThu = false;
        void HapThu()
        {
            daHapThu = true;
            ExecAsync("""update "ShpShipments" set "Status" = $2, "StatusSource" = 1, "ConfirmedAtUtc" = now() where "Id" = $1""", c.ShipmentId, (int)ShipmentStatus.Delivered).GetAwaiter().GetResult();
        }

        using var rig = Dung(khoaBan: ten =>
        {
            if (truoc && !daHapThu && ten == tenKhoa)
                HapThu();                                                          // chen giữa bước 1b và lúc reconciler đọc ảnh
            return false;                                                          // khoá KHÔNG bận
        });
        var doc = rig.Doc(c.Prov, _ =>
        {
            if (!truoc && !daHapThu)
                HapThu();                                                          // hấp thụ NGAY trong lúc gọi hãng
            return Tt("out", DateTime.UtcNow.AddMinutes(-10));                     // hãng trả THÀNH CÔNG
        });

        var lan1 = await TayAsync(rig, c);

        Assert.Equal(ShipmentReconcileOutcome.NotEligible, lan1.Outcome);
        Assert.Null(lan1.RunId);
        Assert.False(lan1.IsReplay);
        Assert.Equal(ShipmentStatus.Delivered, lan1.Status);
        Assert.Equal(truoc ? 0 : 1, doc.DaGoi.Count);                              // (i) chưa gọi hãng · (ii) đã gọi đúng 1 lần
        Assert.Equal(1, await DemGuardAsync(c.ShipmentId));                        // CÓ bản ghi guard (chạy trong xuLy) — khác 1b (0 bản ghi)
        Assert.Equal(0, await DemDongSoAsync(c.ShipmentId));                       // 0 dòng sổ
        Assert.Equal(0, await DemLechAsync(c.ShipmentId));
        Assert.Equal(0, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal((int)ShipmentStatus.Delivered, vd.Status);
        Assert.Equal(1, vd.Dem);                                                   // đếm giữ
        Assert.Null(vd.LastRecon);                                                 // LastReconciledAtUtc giữ

        // bấm lại cùng phút, vận đơn VẪN hấp thụ ⇒ bước 1b: NotEligible mới, không qua guard/khoá/hãng
        var khoaTruoc = rig.Lock.DaXin.Count;
        var lan2 = await TayAsync(rig, c);
        Assert.Equal(ShipmentReconcileOutcome.NotEligible, lan2.Outcome);
        Assert.False(lan2.IsReplay);
        Assert.Equal(1, await DemGuardAsync(c.ShipmentId));
        Assert.Equal(khoaTruoc, rig.Lock.DaXin.Count);
        Assert.Equal(truoc ? 0 : 1, doc.DaGoi.Count);

        // đưa vận đơn NGƯỢC ra khỏi hấp thụ (chỉ bằng SQL của test) ⇒ guard phát lại bản ghi cũ: IsReplay = true, 0 gọi hãng thêm
        await ExecAsync("""update "ShpShipments" set "Status" = $2, "StatusSource" = $3, "ConfirmedAtUtc" = null where "Id" = $1""",
            c.ShipmentId, (int)(truoc ? ShipmentStatus.Created : ShipmentStatus.InTransit), truoc ? 4 : 0);
        var lan3 = await TayAsync(rig, c);
        Assert.Equal(ShipmentReconcileOutcome.NotEligible, lan3.Outcome);
        Assert.True(lan3.IsReplay);
        Assert.Null(lan3.RunId);
        Assert.Equal(truoc ? 0 : 1, doc.DaGoi.Count);                              // guard chặn: reconciler không chạy lại
        Assert.Equal(1, await DemGuardAsync(c.ShipmentId));
        Assert.Equal(0, await DemDongSoAsync(c.ShipmentId));
    }

    /// <summary>TC-53 (d) với guard THẬT (PostgreSQL): hai vận đơn CÙNG hãng, CÙNG phút (đồng hồ cố định) ⇒ khoá guard khác nhau ⇒ cả hai đối soát thật (`Applied`, `IsReplay = false`, 2 lần gọi hãng, 2 dòng sổ), 2 bản ghi guard.</summary>
    [Fact]
    public async Task TC53d_hai_van_don_cung_hang_cung_phut__guard_that__ca_hai_doi_soat_that_IsReplay_0_2_goi_hang_2_dong_so_2_ban_ghi_guard()
    {
        var prov = MaHang();
        var x = await VanDonAsync(ShipmentStatus.InTransit, prov: prov, moc: DateTime.UtcNow.AddHours(-1));
        var y = await VanDonAsync(ShipmentStatus.InTransit, prov: prov, moc: DateTime.UtcNow.AddHours(-1));
        await W212eGieo.BoMappingAsync(ha.Nguon, prov);
        using var rig = Dung();
        var doc = rig.Doc(prov, _ => Tt("out", DateTime.UtcNow.AddMinutes(-10)));

        var kx = await TayAsync(rig, x);
        var ky = await TayAsync(rig, y);                                           // cùng đồng hồ cố định ⇒ cùng `man:{phút}`

        Assert.Equal(kx.RunId, ky.RunId);
        Assert.Equal(ShipmentReconcileOutcome.Applied, kx.Outcome);
        Assert.Equal(ShipmentReconcileOutcome.Applied, ky.Outcome);
        Assert.False(kx.IsReplay);
        Assert.False(ky.IsReplay);                                                 // đỏ nếu khoá guard KHÔNG chứa shipmentId (vận đơn 2 nhận kết quả của vận đơn 1)
        Assert.Equal(2, doc.DaGoi.Count);
        Assert.Equal(1, await DemDongSoAsync(x.ShipmentId));
        Assert.Equal(1, await DemDongSoAsync(y.ShipmentId));
        Assert.Equal(1, await DemGuardAsync(x.ShipmentId));
        Assert.Equal(1, await DemGuardAsync(y.ShipmentId));
        Assert.Equal((int)ShipmentStatus.OutForDelivery, (await DocVanDonAsync(y.ShipmentId)).Status);
    }

    private void AssertBusy(ReconcileResultDto dto, Rig rig, W212eGieo.VanDon c, string tenKhoaBan, DocGia doc)
    {
        Assert.Equal(ShipmentReconcileOutcome.Busy, dto.Outcome);
        Assert.Null(dto.RunId);
        Assert.False(dto.IsReplay);
        Assert.Contains(tenKhoaBan, rig.Lock.DaXin);
        Assert.Empty(doc.DaGoi);
        Assert.Equal(1, DocVanDonAsync(c.ShipmentId).GetAwaiter().GetResult().Dem);
    }
}
