using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using System.Text;
using System.Text.Json;
using eCommerce.Kernel.Observability;
using eCommerce.Messaging.Idempotency;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Shipments;
using eCommerce.ShippingHub.Webhooks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.MultiTenancy.ConfigurationStore;
using Volo.Abp.SettingManagement;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `SHP-002` lát `W21-2c1` (phiên `N250`, vai `qa`) — <b>B1 trên hạ tầng THẬT</b>: Host ABP trong tiến trình + PostgreSQL 17 + Redis 7 của Testcontainers (`LoyaltyHostFixture`; KHÔNG đụng DB dev),
/// DB sinh bằng `DbMigrator` thật (có trigger append-only). Receiver THẬT (repo/UoW `requiresNew`/Setting/`ISettingProvider` thật); chỉ verifier là giả (WP-21: 0 verifier hãng thật — D-533 (5)),
/// KẾ THỪA lớp cơ sở thật nên IP/token/kích thước là mã thật và ĐỌC SETTING THẬT. Phủ: <b>TC-02</b> (1.000 lần trùng, tuần tự VÀ song song ⇒ đúng 1 dòng, 0 lỗi 25P02/500, metric duplicate = 999),
/// <b>TC-03</b> (cùng khoá khác hash ⇒ dòng gốc nguyên vẹn, log Error + metric payload_conflict), bắt <c>23505</c> THEO TÊN index (lỗi unique khác không bị nuốt), <b>TC-13</b> (IP lạ ⇒ 0 dòng),
/// <b>TC-15</b> (ngưỡng mặc định 65536 theo byte), <b>TC-07</b> (dòng lưu đã che, log không payload), cách ly tenant của khoá, resolver THẬT với <c>ITenantStore</c> THẬT (TC-49), nối DI thật.
/// </summary>
[Collection("loyalty-host")]
public class ShippingHubWebhookB1HostTests(LoyaltyHostFixture ha)
{
    private const string Prov = "ghn";
    private const string Ip = "198.51.100.7";
    private const string Token = "tok-qa-integration-123";

    // ═════════════════════════ hạ tầng test ═════════════════════════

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

    private sealed class DoMetric : IDisposable
    {
        private readonly Meter _meter = new("qa-shp002-it-" + Guid.NewGuid().ToString("N"));
        private readonly MeterListener _l = new();
        public ConcurrentQueue<(string Name, long Value, Dictionary<string, string?> Tags)> Points { get; } = new();
        public eCommerceMetrics Metrics { get; }

        public DoMetric()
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
                Points.Enqueue((i.Name, v, d));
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

    /// <summary>Verifier giả KẾ THỪA lớp cơ sở thật; cấu hình đọc từ <c>ISettingProvider</c> THẬT (allowlist `ghn`, ngưỡng); token cố định (secret ngoài). Ghi tenant lúc đọc cấu hình.</summary>
    private sealed class VerifierGia(ISettingProvider settings, ICurrentTenant tenant) : ShipmentWebhookVerifierBase
    {
        public override string ProviderCode => Prov;
        public ConcurrentQueue<Guid?> TenantKhiXacThuc { get; } = new();

        protected override async Task<ShipmentWebhookVerifierConfig> GetConfigAsync(CancellationToken ct)
        {
            TenantKhiXacThuc.Enqueue(tenant.Id);
            var raw = await settings.GetOrNullAsync(ShippingHubSettingNames.MaxWebhookBodyBytes);
            var max = int.TryParse(raw, out var v) && v >= 1 ? v : ShippingHubSettingNames.Defaults.MaxWebhookBodyBytes;
            return new ShipmentWebhookVerifierConfig(max, await settings.GetOrNullAsync(ShippingHubSettingNames.WebhookIpAllowlist(Prov)), Token);
        }

        public override Task<ProviderShipmentEvent> ParseAsync(string rawBody, CancellationToken cancellationToken = default)
        {
            using var doc = JsonDocument.Parse(rawBody);
            var r = doc.RootElement;
            string? S(string n) => r.TryGetProperty(n, out var x) && x.ValueKind == JsonValueKind.String ? x.GetString() : null;
            return Task.FromResult(new ProviderShipmentEvent(S("event_id"), S("tracking"), S("status"), null, null, null, null));
        }
    }

    private sealed class TenantCoDinh(Dictionary<string, WebhookTenantResolution> map) : IWebhookTenantResolver
    {
        public Task<WebhookTenantResolution> ResolveAsync(string tenantCode, CancellationToken cancellationToken = default)
            => Task.FromResult(map.GetValueOrDefault(tenantCode.ToLowerInvariant(), WebhookTenantResolution.Unknown()));
    }

    private sealed class GuidCoDinh(Guid id) : IGuidGenerator
    {
        public Guid Create() => id;
    }

    private sealed record Bo(ShipmentWebhookReceiver Receiver, VerifierGia Verifier);

    private static string Body(string eventId, string tracking = "TRK-QA-1", string status = "delivering", string? extra = null)
        => "{\"event_id\":" + JsonSerializer.Serialize(eventId) + ",\"tracking\":" + JsonSerializer.Serialize(tracking) + ",\"status\":" + JsonSerializer.Serialize(status)
           + (extra is null ? string.Empty : "," + extra) + "}";

    private static WebhookInbound Vao(string body, string tenant = "host", string ip = Ip, string? token = Token, long? len = null, string provider = Prov)
        => new(provider, tenant, body, len ?? Encoding.UTF8.GetByteCount(body), ip, token, new Dictionary<string, string>());

    // 🔑 thứ tự khai báo static QUAN TRỌNG: TenantA/TenantB phải đứng TRƯỚC BanDo (nếu không BanDo chụp Guid.Empty).
    private static readonly Guid TenantA = Guid.Parse("a0a0a0a0-0000-4000-8000-00000000000a");
    private static readonly Guid TenantB = Guid.Parse("b0b0b0b0-0000-4000-8000-00000000000b");

    private static readonly Dictionary<string, WebhookTenantResolution> BanDo = new(StringComparer.Ordinal)
    {
        ["host"] = WebhookTenantResolution.Host(),
        ["tenant-a"] = WebhookTenantResolution.Tenant(TenantA),
        ["tenant-b"] = WebhookTenantResolution.Tenant(TenantB),
    };

    /// <summary>Dựng receiver THẬT trong một scope (như một request): repo/UoW/Setting/clock/correlation thật; verifier + resolver (+ guid) tuỳ biến.</summary>
    private Bo Dung(IServiceProvider sp, DoLoi log, DoMetric metric, IWebhookTenantResolver? tenants = null, IGuidGenerator? guid = null)
    {
        var verifier = new VerifierGia(sp.GetRequiredService<ISettingProvider>(), sp.GetRequiredService<ICurrentTenant>());
        var services = new ServiceCollection();
        services.AddSingleton(verifier);
        var factory = new ShipmentWebhookVerifierFactory(services.BuildServiceProvider(), [new ShipmentWebhookVerifierRegistration(Prov, typeof(VerifierGia))]);
        var receiver = new ShipmentWebhookReceiver(
            factory,
            tenants ?? new TenantCoDinh(BanDo),
            sp.GetRequiredService<IRepository<ShipmentEvent, Guid>>(),
            sp.GetRequiredService<IAsyncQueryableExecuter>(),
            sp.GetRequiredService<IUnitOfWorkManager>(),
            sp.GetRequiredService<ICurrentTenant>(),
            guid ?? sp.GetRequiredService<IGuidGenerator>(),
            sp.GetRequiredService<IClock>(),
            sp.GetRequiredService<ISettingProvider>(),
            sp.GetRequiredService<ICorrelationIdProvider>(),
            new LogGom<ShipmentWebhookReceiver>(log),
            metric.Metrics);
        return new Bo(receiver, verifier);
    }

    private async Task<WebhookReceiveResult> NhanAsync(WebhookInbound vao, DoLoi log, DoMetric metric, IWebhookTenantResolver? tenants = null, IGuidGenerator? guid = null)
    {
        using var scope = ha.Di.CreateScope();
        return await Dung(scope.ServiceProvider, log, metric, tenants, guid).Receiver.ReceiveAsync(vao);
    }

    private async Task DatAllowlistAsync(string? value)
    {
        using var scope = ha.Di.CreateScope();
        using var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
        await scope.ServiceProvider.GetRequiredService<ISettingManager>().SetGlobalAsync(ShippingHubSettingNames.WebhookIpAllowlist(Prov), value);
        await uow.CompleteAsync();
    }

    /// <summary>Bật allowlist `ghn` = 198.51.100.0/24 cho ca (Setting THẬT, toàn cục); trả đối tượng dọn dẹp về rỗng.</summary>
    private async Task<IAsyncDisposable> BatAllowlistAsync()
    {
        await DatAllowlistAsync("198.51.100.0/24");
        return new Don(() => DatAllowlistAsync(null));
    }

    private sealed class Don(Func<Task> viec) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync() => await viec();
    }

    private async Task<long> DemAsync(string sql, params object[] thamSo)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        foreach (var t in thamSo)
            cmd.Parameters.AddWithValue(t);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    private Task<long> DemSuKienAsync(string eventId) => DemAsync("""select count(*) from "ShpShipmentEvents" where "ProviderCode" = 'ghn' and "ProviderEventId" = $1""", eventId);
    private Task<long> DemBangAsync() => DemAsync("""select count(*) from "ShpShipmentEvents" """);

    private sealed record Dong(Guid Id, Guid? TenantId, string ProviderCode, string ProviderEventId, string? Tracking, string? StatusCode, int Status, int AttemptCount, string PayloadHash,
        int PayloadHashVersion, string Raw, string? SourceIp, string? CorrelationId, DateTime ReceivedAtUtc, int? MappedStatus);

    private async Task<List<Dong>> DocAsync(string eventId)
    {
        var kq = new List<Dong>();
        await using var cmd = ha.Nguon.CreateCommand("""
            select "Id","TenantId","ProviderCode","ProviderEventId","ProviderTrackingCode","ProviderStatusCode","Status","AttemptCount","PayloadHash","PayloadHashVersion",
                   "RawPayloadMasked","SourceIp","CorrelationId","ReceivedAtUtc","MappedStatus"
            from "ShpShipmentEvents" where "ProviderCode" = 'ghn' and "ProviderEventId" = $1 order by "TenantId" nulls first
            """);
        cmd.Parameters.AddWithValue(eventId);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            kq.Add(new Dong(r.GetGuid(0), r.IsDBNull(1) ? null : r.GetGuid(1), r.GetString(2), r.GetString(3), r.IsDBNull(4) ? null : r.GetString(4), r.IsDBNull(5) ? null : r.GetString(5),
                r.GetInt32(6), r.GetInt32(7), r.GetString(8), r.GetInt32(9), r.GetString(10), r.IsDBNull(11) ? null : r.GetString(11), r.IsDBNull(12) ? null : r.GetString(12),
                r.GetDateTime(13), r.IsDBNull(14) ? null : r.GetInt32(14)));
        }

        return kq;
    }

    private static string MaDuyNhat() => "EVT-" + Guid.NewGuid().ToString("N");

    /// <summary>
    /// D-558: như <see cref="MaDuyNhat"/> nhưng chữ số `0–9` của GUID đổi thành chữ `g–p` ⇒ vẫn duy nhất, 0 chữ số thập phân.
    /// Chỉ cho ca đọc `Raw` đã che (TC07): masker (`LongDigitRun`/`VnPhone`) che đoạn số dài trong GUID ngẫu nhiên ⇒ `Contains(eventId, Raw)` đỏ theo xác suất.
    /// </summary>
    private static string MaDuyNhatKhongChuSo()
        => "EVT-" + string.Concat(Guid.NewGuid().ToString("N").Select(c => c is >= '0' and <= '9' ? (char)('g' + (c - '0')) : c));

    // ═════════════════════════ TC-02 — gửi trùng 1.000 lần ═════════════════════════

    /// <summary>
    /// TC-02 (BR-002, NFR-002), TUẦN TỰ: cùng `ProviderEventId` × 1.000 trên PostgreSQL thật ⇒ ĐÚNG 1 dòng; mọi lần trả 200 (Accepted) — đúng 1 lần có `ShipmentEventId`/`Received`, 999 lần `null`;
    /// 0 lỗi (không `25P02`/500 — bước đọc hash chạy ở UoW mới); `Status` dòng vẫn `Received` (0 đổi); metric `duplicate` = 999; 0 log Error.
    /// </summary>
    [Fact]
    public async Task TC02_BR002_NFR002_1000_lan_trung_TUAN_TU__dung_1_dong_999_duplicate_200_moi_lan_0_loi_25P02()
    {
        await using var _ = await BatAllowlistAsync();
        using var metric = new DoMetric();
        var log = new DoLoi();
        var eventId = MaDuyNhat();
        var body = Body(eventId);
        var kq = new List<WebhookReceiveResult>();

        for (var i = 0; i < 1000; i++)
            kq.Add(await NhanAsync(Vao(body), log, metric));

        Assert.Equal(1000, kq.Count);
        Assert.All(kq, r =>
        {
            Assert.True(r.Accepted);
            Assert.Equal(200, r.HttpStatus);
            Assert.Null(r.FailureCode);
        });
        Assert.Equal(1, kq.Count(r => r.ShipmentEventId is not null));
        Assert.NotNull(kq[0].ShipmentEventId);
        Assert.Equal(ShipmentEventStatus.Received, kq[0].EventStatus);
        Assert.Equal(999, kq.Count(r => r.ShipmentEventId is null && r.EventStatus is null));

        var dong = Assert.Single(await DocAsync(eventId));
        Assert.Equal(kq[0].ShipmentEventId, dong.Id);
        Assert.Equal((int)ShipmentEventStatus.Received, dong.Status);
        Assert.Equal(0, dong.AttemptCount);
        Assert.Null(dong.MappedStatus);

        Assert.Equal(999, metric.Sum("shipping_webhook_received_total", ("provider", Prov), ("result", "duplicate")));
        Assert.Equal(0, metric.Sum("shipping_webhook_received_total", ("result", "payload_conflict")));
        Assert.Equal(0, metric.Sum("shipping_webhook_rejected_total"));
        Assert.Empty(log.At(LogLevel.Error));
        Assert.DoesNotContain("25P02", log.All, StringComparison.Ordinal);
        Assert.Equal(999, log.At(LogLevel.Information).Count(t => t.Contains("trùng ProviderEventId", StringComparison.Ordinal)));
    }

    /// <summary>TC-02 SONG SONG: 1.000 lời gọi cùng khoá, 32 luồng cùng lúc, mỗi lời gọi một scope+UoW riêng ⇒ ĐÚNG 1 dòng; đúng 1 kết quả mang `ShipmentEventId`; 0 ngoại lệ; duplicate = 999.</summary>
    [Fact]
    public async Task TC02_BR002_NFR002_1000_lan_trung_SONG_SONG_32_luong__dung_1_dong_999_duplicate_0_ngoai_le()
    {
        await using var _ = await BatAllowlistAsync();
        using var metric = new DoMetric();
        var log = new DoLoi();
        var eventId = MaDuyNhat();
        var body = Body(eventId);
        var kq = new ConcurrentBag<WebhookReceiveResult>();
        var loi = new ConcurrentBag<string>();

        await Parallel.ForEachAsync(Enumerable.Range(0, 1000), new ParallelOptions { MaxDegreeOfParallelism = 32 }, async (_, _) =>
        {
            try
            {
                kq.Add(await NhanAsync(Vao(body), log, metric));
            }
            catch (Exception ex)
            {
                loi.Add(ex.GetType().Name + ": " + ex.Message);
            }
        });

        Assert.True(loi.IsEmpty, $"{loi.Count} lời gọi lỗi, ví dụ: {string.Join(" | ", loi.Distinct().Take(3))}");
        Assert.Equal(1000, kq.Count);
        Assert.All(kq, r =>
        {
            Assert.True(r.Accepted);
            Assert.Equal(200, r.HttpStatus);
        });
        var thang = Assert.Single(kq, r => r.ShipmentEventId is not null);
        Assert.Equal(ShipmentEventStatus.Received, thang.EventStatus);
        var dong = Assert.Single(await DocAsync(eventId));
        Assert.Equal(thang.ShipmentEventId, dong.Id);
        Assert.Equal(999, metric.Sum("shipping_webhook_received_total", ("provider", Prov), ("result", "duplicate")));
        Assert.Empty(log.At(LogLevel.Error));
        Assert.DoesNotContain("25P02", log.All, StringComparison.Ordinal);
    }

    /// <summary>TC-02: hãng KHÔNG cấp `event_id` ⇒ khoá = `"h:" + PayloadHash`; thân giống hệt (khác khoảng trắng/thứ tự khoá — canonical) ⇒ vẫn đúng 1 dòng, 49 duplicate.</summary>
    [Fact]
    public async Task TC02_BR002_khong_co_event_id__khoa_h_hash__than_cung_noi_dung_khac_dinh_dang_van_1_dong()
    {
        await using var _ = await BatAllowlistAsync();
        using var metric = new DoMetric();
        var log = new DoLoi();
        var tracking = "TRK-" + Guid.NewGuid().ToString("N");
        var b1 = "{\"tracking\":\"" + tracking + "\",\"status\":\"delivering\"}";
        var b2 = "{ \"status\" : \"delivering\",\n \"tracking\" : \"" + tracking + "\" }";   // cùng nội dung, khác khoảng trắng + thứ tự khoá

        var kq = new List<WebhookReceiveResult>();
        for (var i = 0; i < 50; i++)
            kq.Add(await NhanAsync(Vao(i % 2 == 0 ? b1 : b2), log, metric));

        Assert.Equal(1, kq.Count(r => r.ShipmentEventId is not null));
        var hash = CanonicalJsonHasher.Bam(b1);
        Assert.Equal(hash, CanonicalJsonHasher.Bam(b2));
        var dong = Assert.Single(await DocAsync("h:" + hash));
        Assert.Equal(hash, dong.PayloadHash);
        Assert.Equal(49, metric.Sum("shipping_webhook_received_total", ("result", "duplicate")));
        Assert.Equal(0, metric.Sum("shipping_webhook_received_total", ("result", "payload_conflict")));
    }

    // ═════════════════════════ TC-03 — cùng khoá, khác PayloadHash (E8) ═════════════════════════

    /// <summary>
    /// TC-03 (BR-002, E8): cùng `ProviderEventId`, payload sửa ⇒ 200 (không 25P02/500); KHÔNG có dòng mới; dòng gốc (`PayloadHash`, `RawPayloadMasked`, `ReceivedAtUtc`) KHÔNG đổi;
    /// log `Error` mang `ErrorCode = eCommerce:Messaging:0001` + hash cũ/mới, KHÔNG chứa payload; metric `payload_conflict` = 1, `duplicate` = 0.
    /// </summary>
    [Fact]
    public async Task TC03_BR002_E8_cung_khoa_khac_hash__200_khong_dong_moi_dong_goc_khong_doi_log_Error_0001_metric_payload_conflict()
    {
        await using var _ = await BatAllowlistAsync();
        using var metric = new DoMetric();
        var log = new DoLoi();
        var eventId = MaDuyNhat();
        var goc = Body(eventId, extra: "\"note\":\"GOC-0912345678\"");
        var sua = Body(eventId, extra: "\"note\":\"SUA-0987654321\"");

        var lan1 = await NhanAsync(Vao(goc), log, metric);
        var truoc = Assert.Single(await DocAsync(eventId));
        var lan2 = await NhanAsync(Vao(sua), log, metric);
        var sau = Assert.Single(await DocAsync(eventId));

        Assert.NotNull(lan1.ShipmentEventId);
        Assert.True(lan2.Accepted);
        Assert.Equal(200, lan2.HttpStatus);
        Assert.Null(lan2.ShipmentEventId);
        Assert.Equal(truoc, sau);                                                  // dòng gốc KHÔNG đổi (mọi cột đọc)
        Assert.Equal(CanonicalJsonHasher.Bam(goc), sau.PayloadHash);
        Assert.NotEqual(CanonicalJsonHasher.Bam(sua), sau.PayloadHash);

        var loi = Assert.Single(log.At(LogLevel.Error));
        Assert.Contains("ErrorCode=eCommerce:Messaging:0001", loi, StringComparison.Ordinal);
        Assert.Contains("OldHash=" + CanonicalJsonHasher.Bam(goc), loi, StringComparison.Ordinal);
        Assert.Contains("NewHash=" + CanonicalJsonHasher.Bam(sua), loi, StringComparison.Ordinal);
        Assert.DoesNotContain("0987654321", log.All, StringComparison.Ordinal);    // KHÔNG payload (BR-006)
        Assert.DoesNotContain("0912345678", log.All, StringComparison.Ordinal);
        Assert.DoesNotContain("25P02", log.All, StringComparison.Ordinal);
        Assert.Equal(1, metric.Sum("shipping_webhook_received_total", ("provider", Prov), ("result", "payload_conflict")));
        Assert.Equal(0, metric.Sum("shipping_webhook_received_total", ("result", "duplicate")));
    }

    /// <summary>TC-03: 20 payload KHÁC NHAU cùng khoá, song song ⇒ đúng 1 dòng (kẻ thắng), 20 lời gọi đều 200, 19 conflict; dòng lưu = payload của kẻ thắng.</summary>
    [Fact]
    public async Task TC03_BR002_E8_song_song_20_payload_khac_nhau_cung_khoa__dung_1_dong_19_conflict_0_loi()
    {
        await using var _ = await BatAllowlistAsync();
        using var metric = new DoMetric();
        var log = new DoLoi();
        var eventId = MaDuyNhat();
        var kq = new ConcurrentBag<(int I, WebhookReceiveResult R)>();
        var loi = new ConcurrentBag<string>();

        await Parallel.ForEachAsync(Enumerable.Range(0, 20), new ParallelOptions { MaxDegreeOfParallelism = 20 }, async (i, _) =>
        {
            try
            {
                kq.Add((i, await NhanAsync(Vao(Body(eventId, extra: "\"seq\":\"" + i + "\"")), log, metric)));
            }
            catch (Exception ex)
            {
                loi.Add(ex.Message);
            }
        });

        Assert.True(loi.IsEmpty, string.Join(" | ", loi.Take(3)));
        Assert.Equal(20, kq.Count);
        var thang = Assert.Single(kq, x => x.R.ShipmentEventId is not null);
        var dong = Assert.Single(await DocAsync(eventId));
        Assert.Equal(CanonicalJsonHasher.Bam(Body(eventId, extra: "\"seq\":\"" + thang.I + "\"")), dong.PayloadHash);
        Assert.Equal(19, metric.Sum("shipping_webhook_received_total", ("result", "payload_conflict")));
        Assert.Equal(19, log.At(LogLevel.Error).Count);
    }

    // ═════════════════════════ 23505 THEO TÊN index — lỗi unique khác KHÔNG bị nuốt ═════════════════════════

    /// <summary>
    /// 23505 nhận THEO TÊN index (`UX_ShpShipmentEvents_…_ProviderEventId`): va khoá chính (`PK_ShpShipmentEvents`, cũng `23505` nhưng KHÁC tên) phải NÉM LẠI nguyên vẹn
    /// (`DbUpdateException` ← `PostgresException 23505 ConstraintName=PK_…`) — KHÔNG bị coi là "trùng webhook" (nuốt ⇒ mất sự kiện mà vẫn 200). 0 dòng cho event mới, 0 metric duplicate/conflict.
    /// </summary>
    [Fact]
    public async Task BR002_23505_nhan_theo_TEN_index__va_khoa_chinh_la_23505_khac_ten_thi_NEM_LAI_khong_bi_coi_la_trung()
    {
        await using var _ = await BatAllowlistAsync();
        using var metric = new DoMetric();
        var log = new DoLoi();
        var idCoDinh = Guid.NewGuid();
        var e1 = MaDuyNhat();
        var e2 = MaDuyNhat();

        var lan1 = await NhanAsync(Vao(Body(e1)), log, metric, guid: new GuidCoDinh(idCoDinh));
        Assert.Equal(idCoDinh, lan1.ShipmentEventId);

        var ex = await Assert.ThrowsAnyAsync<Exception>(() => NhanAsync(Vao(Body(e2)), log, metric, guid: new GuidCoDinh(idCoDinh)));

        Assert.IsType<DbUpdateException>(ex);
        var pg = Assert.IsType<PostgresException>(ex.InnerException);
        Assert.Equal("23505", pg.SqlState);
        Assert.Equal("PK_ShpShipmentEvents", pg.ConstraintName);
        Assert.Equal(0, await DemSuKienAsync(e2));
        Assert.Equal(1, await DemSuKienAsync(e1));
        Assert.Equal(0, metric.Sum("shipping_webhook_received_total"));
        Assert.Empty(log.At(LogLevel.Error));
    }

    // ═════════════════════════ TC-13 — IP ngoài allowlist: 0 dòng (Setting THẬT) ═════════════════════════

    /// <summary>TC-13 (BR-001) tích hợp: allowlist đọc từ Setting THẬT; IP lạ ⇒ 403/0201 + 0 dòng (bảng không đổi); IP trong dải ⇒ dòng được ghi (đối chứng); allowlist rỗng ⇒ 0207.</summary>
    [Fact]
    public async Task TC13_BR001_IP_la_thi_0_dong__IP_trong_dai_co_dong__allowlist_rong_0207()
    {
        using var metric = new DoMetric();
        var log = new DoLoi();
        var eventId = MaDuyNhat();
        var tr = await DemBangAsync();

        // allowlist CHƯA đặt (mặc định rỗng) ⇒ 0207, kể cả IP "đẹp".
        var chuaCauHinh = await NhanAsync(Vao(Body(eventId)), log, metric);
        Assert.False(chuaCauHinh.Accepted);
        Assert.Equal("eCommerce:Shipping:0207", chuaCauHinh.FailureCode);

        await using (await BatAllowlistAsync())
        {
            var la = await NhanAsync(Vao(Body(eventId), ip: "203.0.113.9"), log, metric);
            Assert.False(la.Accepted);
            Assert.Equal(403, la.HttpStatus);
            Assert.Equal("eCommerce:Shipping:0201", la.FailureCode);
            Assert.Equal(tr, await DemBangAsync());
            Assert.Equal(0, await DemSuKienAsync(eventId));

            var token = await NhanAsync(Vao(Body(eventId), token: "sai"), log, metric);
            Assert.Equal("eCommerce:Shipping:0202", token.FailureCode);
            Assert.Equal(tr, await DemBangAsync());

            var dung = await NhanAsync(Vao(Body(eventId)), log, metric);
            Assert.True(dung.Accepted);
            Assert.Equal(1, await DemSuKienAsync(eventId));
        }

        Assert.Equal(1, metric.Sum("shipping_webhook_rejected_total", ("provider", Prov), ("reason", "ip_not_allowed")));
        Assert.Equal(1, metric.Sum("shipping_webhook_rejected_total", ("provider", Prov), ("reason", "bad_token")));
        Assert.Equal(1, metric.Sum("shipping_webhook_rejected_total", ("provider", Prov), ("reason", "not_configured")));
    }

    /// <summary>BR-001: MỌI nhãn từ chối ⇒ bảng sổ sự kiện KHÔNG đổi một dòng (6 nhãn, DB thật).</summary>
    [Fact]
    public async Task BR001_moi_nhan_tu_choi__0_dong_ShipmentEvents_DB_that()
    {
        await using var _ = await BatAllowlistAsync();
        using var metric = new DoMetric();
        var log = new DoLoi();
        var eventId = MaDuyNhat();
        var tr = await DemBangAsync();

        var kq = new[]
        {
            await NhanAsync(Vao(Body(eventId), ip: "203.0.113.9"), log, metric),                         // ip_not_allowed
            await NhanAsync(Vao(Body(eventId), token: "sai"), log, metric),                              // bad_token
            await NhanAsync(Vao(Body(eventId), len: 1_000_000), log, metric),                            // too_large
            await NhanAsync(Vao("to_phone=0912345678"), log, metric),                                    // malformed (không phải JSON)
            await NhanAsync(Vao(Body(eventId), provider: "ghtk"), log, metric),                          // not_configured (0 verifier thật)
            await NhanAsync(Vao(Body(eventId), tenant: "tenant-la"), log, metric),                       // unknown_tenant
            await NhanAsync(Vao("{\"event_id\":\"" + eventId + "\"}"), log, metric),                     // malformed (thiếu tracking/status)
        };

        Assert.All(kq, r => Assert.False(r.Accepted));
        Assert.Equal([403, 403, 413, 400, 403, 404, 400], kq.Select(r => r.HttpStatus));
        Assert.Equal(tr, await DemBangAsync());
        foreach (var reason in WebhookFailureReasons.All)
            Assert.True(metric.Sum("shipping_webhook_rejected_total", ("reason", reason)) >= 1, reason);
    }

    // ═════════════════════════ TC-15 — ngưỡng kích thước mặc định (Setting thật) ═════════════════════════

    /// <summary>TC-15 (BR-001): ngưỡng mặc định 65.536 BYTE: đúng 65.536 byte ⇒ ghi; 65.537 ⇒ 413/0209 + 0 dòng.</summary>
    [Fact]
    public async Task TC15_BR001_nguong_mac_dinh_65536_byte__bang_nguong_ghi_vuot_1_byte_413_0_dong()
    {
        await using var _ = await BatAllowlistAsync();
        using var metric = new DoMetric();
        var log = new DoLoi();

        string BodyDen(int soByte, string eventId)
        {
            var khung = Body(eventId)[..^1] + ",\"pad\":\"";   // {…,"pad":"
            const string cuoi = "\"}";
            return khung + new string('a', soByte - Encoding.UTF8.GetByteCount(khung) - cuoi.Length) + cuoi;
        }

        var e1 = MaDuyNhat();
        var vua = BodyDen(65536, e1);
        Assert.Equal(65536, Encoding.UTF8.GetByteCount(vua));
        var ok = await NhanAsync(Vao(vua), log, metric);
        Assert.True(ok.Accepted);
        Assert.NotNull(ok.ShipmentEventId);
        Assert.Equal(1, await DemSuKienAsync(e1));

        var e2 = MaDuyNhat();
        var qua = BodyDen(65537, e2);
        Assert.Equal(65537, Encoding.UTF8.GetByteCount(qua));
        var tuChoi = await NhanAsync(Vao(qua), log, metric);
        Assert.False(tuChoi.Accepted);
        Assert.Equal(413, tuChoi.HttpStatus);
        Assert.Equal("eCommerce:Shipping:0209", tuChoi.FailureCode);
        Assert.Equal(0, await DemSuKienAsync(e2));
    }

    // ═════════════════════════ TC-07 — dòng lưu đã che; log không payload ═════════════════════════

    /// <summary>
    /// TC-07 (BR-006, NFR-004) tích hợp: thân có SĐT/email/số thẻ/tên/địa chỉ ⇒ `RawPayloadMasked` trong DB KHÔNG chứa giá trị gốc nào (có `***`); `PayloadHash` là băm của thân GỐC (canonical),
    /// không phải thân đã che (phát hiện xung đột ở phần bị che); log KHÔNG chứa giá trị nhạy cảm; metadata dòng đúng (tenant, IP, correlation, giờ UTC, `Received`, 0 lần xử lý).
    /// </summary>
    [Fact]
    public async Task TC07_BR006_NFR004_dong_luu_da_che_hash_cua_than_goc_log_khong_payload_metadata_dung()
    {
        await using var _ = await BatAllowlistAsync();
        using var metric = new DoMetric();
        var log = new DoLoi();
        var eventId = MaDuyNhatKhongChuSo();
        var raw = Body(eventId, extra: "\"to_phone\":\"0912345678\",\"to_name\":\"Nguyen Van Anh\",\"to_address\":\"12 Le Loi, Q1\",\"email\":\"a.b@mail.vn\",\"card\":\"4111111111111111\",\"note\":\"goi 0987654321\"");
        var truoc = DateTime.UtcNow.AddSeconds(-5);

        var kq = await NhanAsync(Vao(raw), log, metric);

        var dong = Assert.Single(await DocAsync(eventId));
        Assert.Equal(kq.ShipmentEventId, dong.Id);
        foreach (var nhayCam in new[] { "0912345678", "Nguyen Van Anh", "12 Le Loi", "a.b@mail.vn", "4111111111111111", "0987654321" })
        {
            Assert.DoesNotContain(nhayCam, dong.Raw, StringComparison.Ordinal);
            Assert.DoesNotContain(nhayCam, log.All, StringComparison.Ordinal);
        }

        Assert.Contains("***", dong.Raw, StringComparison.Ordinal);
        Assert.Contains(eventId, dong.Raw, StringComparison.Ordinal);                          // phần không nhạy cảm còn nguyên (khớp masker độc lập)
        Assert.Equal(ShipmentWebhookPayloadMasker.Apply(raw), dong.Raw);
        Assert.Equal(CanonicalJsonHasher.Bam(raw), dong.PayloadHash);                           // băm thân GỐC
        Assert.Equal(CanonicalJsonHasher.PhienBanHienHanh, dong.PayloadHashVersion);
        Assert.NotEqual(CanonicalJsonHasher.Bam(dong.Raw), dong.PayloadHash);

        Assert.Null(dong.TenantId);
        Assert.Equal("ghn", dong.ProviderCode);
        Assert.Equal("TRK-QA-1", dong.Tracking);
        Assert.Equal("delivering", dong.StatusCode);
        Assert.Equal(Ip, dong.SourceIp);
        Assert.Equal(kq.CorrelationId, dong.CorrelationId);
        Assert.Equal(0, dong.AttemptCount);
        Assert.Null(dong.MappedStatus);
        Assert.True(dong.ReceivedAtUtc >= truoc && dong.ReceivedAtUtc <= DateTime.UtcNow.AddSeconds(5), dong.ReceivedAtUtc.ToString("O"));
        Assert.Contains(log.At(LogLevel.Information), t => t.Contains("đã ghi vết", StringComparison.Ordinal) && t.Contains("CorrelationId=" + kq.CorrelationId, StringComparison.Ordinal));
    }

    // ═════════════════════════ BR-011 — tenant: khoá theo tenant, xác thực trong Change(tenant) ═════════════════════════

    /// <summary>
    /// BR-011 + docDeviation: cùng `ProviderEventId` ở tenant A, tenant B và host ⇒ 3 dòng (khoá unique gồm `TenantId`), mỗi dòng đúng tenant; gửi lại ở tenant A ⇒ duplicate CỦA A (đọc dưới `Change(A)`),
    /// không đụng B/host; `VerifyAsync` thấy đúng tenant (A/B/null).
    /// </summary>
    [Fact]
    public async Task BR011_cung_ProviderEventId_o_2_tenant_va_host__3_dong_rieng__trung_trong_tenant_la_duplicate_cua_tenant_do()
    {
        await using var _ = await BatAllowlistAsync();
        using var metric = new DoMetric();
        var log = new DoLoi();
        var eventId = MaDuyNhat();
        var body = Body(eventId);

        var a = await NhanAsync(Vao(body, tenant: "tenant-a"), log, metric);
        var b = await NhanAsync(Vao(body, tenant: "tenant-b"), log, metric);
        var h = await NhanAsync(Vao(body, tenant: "host"), log, metric);
        var a2 = await NhanAsync(Vao(body, tenant: "tenant-a"), log, metric);

        Assert.NotNull(a.ShipmentEventId);
        Assert.NotNull(b.ShipmentEventId);
        Assert.NotNull(h.ShipmentEventId);
        Assert.Null(a2.ShipmentEventId);
        var dong = await DocAsync(eventId);
        Assert.Equal(3, dong.Count);
        Assert.Equal(new Guid?[] { null, TenantA, TenantB }, dong.Select(d => d.TenantId).ToArray());
        Assert.Equal(a.ShipmentEventId, dong.Single(d => d.TenantId == TenantA).Id);
        Assert.Equal(b.ShipmentEventId, dong.Single(d => d.TenantId == TenantB).Id);
        Assert.Equal(h.ShipmentEventId, dong.Single(d => d.TenantId == null).Id);
        Assert.Equal(1, metric.Sum("shipping_webhook_received_total", ("result", "duplicate")));
    }

    [Fact]
    public async Task BR011_BR001_VerifyAsync_chay_trong_CurrentTenant_Change__tenant_that_thay_dung_Id_va_roi_khoi_phuc()
    {
        await using var _ = await BatAllowlistAsync();
        using var metric = new DoMetric();
        var log = new DoLoi();
        using var scope = ha.Di.CreateScope();
        var bo = Dung(scope.ServiceProvider, log, metric);
        var cur = scope.ServiceProvider.GetRequiredService<ICurrentTenant>();

        await bo.Receiver.ReceiveAsync(Vao(Body(MaDuyNhat()), tenant: "tenant-a"));
        await bo.Receiver.ReceiveAsync(Vao(Body(MaDuyNhat()), tenant: "tenant-b", token: "sai"));
        await bo.Receiver.ReceiveAsync(Vao(Body(MaDuyNhat()), tenant: "host"));

        Assert.Equal(new Guid?[] { TenantA, TenantB, null }, bo.Verifier.TenantKhiXacThuc.ToArray());
        Assert.Null(cur.Id);
    }

    // ═════════════════════════ TC-49 — resolver THẬT + ITenantStore THẬT của ABP 10.7 ═════════════════════════

    /// <summary>
    /// TC-49 trên ABP THẬT: `ITenantStore` mặc định (cấu hình qua `AbpDefaultTenantStoreOptions`) + `ITenantNormalizer` thật. (a) `host`/`HOST` ⇒ host; (c) tenant `Acme` resolve với `ACME`/`acme`/`Acme`; tenant tắt/lạ ⇒ từ chối;
    /// (b) khi có tenant tên `Host` ⇒ `host` bị từ chối (chống mơ hồ). Khôi phục options sau ca.
    /// </summary>
    [Fact]
    public async Task TC49_BR011_resolver_THAT_voi_ITenantStore_THAT__host_Acme_tat_la_va_chong_mo_ho()
    {
        var opts = ha.Di.GetRequiredService<IOptionsMonitor<AbpDefaultTenantStoreOptions>>().CurrentValue;   // DefaultTenantStore đọc IOptionsMonitor (instance khác IOptions.Value)
        var cu = opts.Tenants;
        using var scope = ha.Di.CreateScope();
        var chuanHoa = scope.ServiceProvider.GetRequiredService<ITenantNormalizer>();
        // ABP 10.7: `DefaultTenantStore` so `NormalizedName` của cấu hình ⇒ phải truyền tên đã chuẩn hoá (đúng thứ `TenantManagement` ghi vào DB).
        TenantConfiguration Cfg(string ten, bool hoatDong = true)
            => new(Guid.NewGuid(), ten, chuanHoa.NormalizeName(ten)!) { IsActive = hoatDong };
        var acme = Cfg("Acme");
        var tat = Cfg("TatRoi", hoatDong: false);
        try
        {
            opts.Tenants = [acme, tat];
            var sut = scope.ServiceProvider.GetRequiredService<IWebhookTenantResolver>();

            foreach (var code in new[] { "host", "HOST", "Host" })
            {
                var h = await sut.ResolveAsync(code);
                Assert.True(h.Resolved, code);
                Assert.Null(h.TenantId);
            }

            foreach (var code in new[] { "Acme", "ACME", "acme" })
            {
                var a = await sut.ResolveAsync(code);
                Assert.True(a.Resolved, code);
                Assert.Equal(acme.Id, a.TenantId);
            }

            Assert.False((await sut.ResolveAsync("TatRoi")).Resolved);        // tenant tắt
            Assert.False((await sut.ResolveAsync("khong-co")).Resolved);

            opts.Tenants = [acme, Cfg("Host")];
            Assert.False((await sut.ResolveAsync("host")).Resolved);           // chống mơ hồ
            Assert.False((await sut.ResolveAsync("HOST")).Resolved);
            Assert.True((await sut.ResolveAsync("acme")).Resolved);
        }
        finally
        {
            opts.Tenants = cu;
        }
    }

    // ═════════════════════════ DI thật — WP-21: 0 verifier hãng thật ═════════════════════════

    /// <summary>
    /// Nối DI THẬT: receiver/factory/resolver resolve được từ host; WP-21 đăng ký 0 verifier hãng thật ⇒ `ghn`/`ghtk` ⇒ `TryGet` null ⇒ receiver trả 403/0207 `not_configured`, 0 dòng (D-533 (5), fail-closed).
    /// </summary>
    [Fact]
    public async Task DI_that_WP21_0_verifier_hang__ghn_ghtk_403_0207_0_dong()
    {
        using var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        var factory = sp.GetRequiredService<IShipmentWebhookVerifierFactory>();
        var receiver = sp.GetRequiredService<ShipmentWebhookReceiver>();
        Assert.NotNull(sp.GetRequiredService<IWebhookTenantResolver>());
        Assert.Null(factory.TryGet("ghn"));
        Assert.Null(factory.TryGet("ghtk"));
        var tr = await DemBangAsync();

        foreach (var hang in new[] { "ghn", "ghtk" })
        {
            var kq = await receiver.ReceiveAsync(Vao(Body(MaDuyNhat()), provider: hang));
            Assert.False(kq.Accepted);
            Assert.Equal(403, kq.HttpStatus);
            Assert.Equal("eCommerce:Shipping:0207", kq.FailureCode);
        }

        Assert.Equal(tr, await DemBangAsync());
    }
}
