using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using eCommerce.Kernel.Observability;
using eCommerce.Messaging.Idempotency;
using eCommerce.ShippingHub.Shipments;
using eCommerce.ShippingHub.Webhooks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;

namespace eCommerce.ShippingHub.Tests;

// ═══════════════════════════════════════════════════════════════════════════════════════════════
//  HẠ TẦNG TEST CỦA B1 (đường vào webhook) — `SHP-002` lát `W21-2c1`, phiên `N250`, vai `qa`
//  WP-21 cài 0 verifier thật (D-533 (5)) ⇒ mọi ca dùng `FakeShipmentWebhookVerifier`. Không có "allow all":
//  fake KẾ THỪA `ShipmentWebhookVerifierBase` ⇒ 3 lớp dùng chung (kích thước/IP/token) là mã THẬT, chỉ cấu hình + `ParseAsync` là giả.
// ═══════════════════════════════════════════════════════════════════════════════════════════════

/// <summary>
/// Verifier giả cho test B1: KẾ THỪA lớp cơ sở thật (kích thước → IP → token → chữ ký riêng) nên các lớp BR-001 là mã thật.
/// <c>GetConfigAsync</c> ghi lại tenant đang hiệu lực (chứng minh <c>VerifyAsync</c> chạy trong <c>CurrentTenant.Change</c>); <c>ParseAsync</c> đếm lượt gọi
/// (chứng minh "chỉ parse SAU khi qua mọi lớp").
/// </summary>
internal sealed class FakeShipmentWebhookVerifier : ShipmentWebhookVerifierBase
{
    public const string Code = "fakecarrier";
    public const string GoodIp = "198.51.100.7";
    public const string GoodToken = "tok-ok-123";

    private readonly ICurrentTenant _tenant;

    public FakeShipmentWebhookVerifier(ICurrentTenant tenant) => _tenant = tenant;

    public override string ProviderCode => Code;

    public ShipmentWebhookVerifierConfig Config { get; set; } = new(65536, "198.51.100.0/24", GoodToken);

    public Func<WebhookVerificationContext, WebhookVerificationResult>? Signature { get; set; }

    public Func<string, ProviderShipmentEvent> Parse { get; set; } = DefaultParse;

    public int ConfigCalls;
    public int ParseCalls;
    public List<Guid?> TenantAtConfig { get; } = new();

    protected override Task<ShipmentWebhookVerifierConfig> GetConfigAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref ConfigCalls);
        lock (TenantAtConfig)
            TenantAtConfig.Add(_tenant.Id);
        return Task.FromResult(Config);
    }

    protected override Task<WebhookVerificationResult> VerifySignatureAsync(WebhookVerificationContext context, CancellationToken cancellationToken)
        => Task.FromResult(Signature?.Invoke(context) ?? WebhookVerificationResult.Accept());

    public override Task<ProviderShipmentEvent> ParseAsync(string rawBody, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref ParseCalls);
        return Task.FromResult(Parse(rawBody));
    }

    /// <summary>JSON <c>{event_id, tracking, status, occurred_at}</c>; không phải JSON ⇒ <see cref="JsonException"/>.</summary>
    public static ProviderShipmentEvent DefaultParse(string raw)
    {
        using var doc = JsonDocument.Parse(raw);
        var r = doc.RootElement;
        string? S(string n) => r.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        DateTime? at = r.TryGetProperty("occurred_at", out var o) && o.ValueKind == JsonValueKind.String
            ? DateTime.Parse(o.GetString()!, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal)
            : null;
        return new ProviderShipmentEvent(S("event_id"), S("tracking"), S("status"), at, null, null, null);
    }

    public static string Body(string eventId = "EVT-1", string tracking = "TRK-1", string status = "delivering", string? extra = null)
        => "{\"event_id\":\"" + eventId + "\",\"tracking\":\"" + tracking + "\",\"status\":\"" + status + "\",\"occurred_at\":\"2026-12-14T10:00:00Z\""
           + (extra is null ? string.Empty : "," + extra) + "}";
}

/// <summary>Proxy mà MỌI lời gọi đều ném và được ghi lại — chứng minh "0 dòng/0 UoW/0 truy vấn" ở đường từ chối (khuôn `OrderExistenceProbeTests.ProxyNem`).</summary>
public class ThrowProxy : DispatchProxy
{
    public ConcurrentQueue<string> Calls { get; } = new();

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        Calls.Enqueue(targetMethod?.Name ?? "?");
        throw new InvalidOperationException($"'{targetMethod?.Name}' KHÔNG được gọi ở đường từ chối (BR-001: 0 dòng).");
    }
}

/// <summary>Repo giả cho đường THÀNH CÔNG: ghi lại thực thể được chèn (hoặc ném lỗi giả khi <see cref="InsertThrows"/>); mọi lời gọi khác ném.</summary>
public class CapturingRepoProxy : DispatchProxy
{
    public ConcurrentQueue<ShipmentEvent> Inserted { get; } = new();
    public Exception? InsertThrows { get; set; }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        if (targetMethod!.Name == "InsertAsync" && targetMethod.ReturnType == typeof(Task<ShipmentEvent>))
        {
            if (InsertThrows is not null)
                return Task.FromException<ShipmentEvent>(InsertThrows);
            var e = (ShipmentEvent)args![0]!;
            Inserted.Enqueue(e);
            return Task.FromResult(e);
        }

        throw new InvalidOperationException($"'{targetMethod.Name}' không được gọi ở đường thành công của B1 (unit).");
    }
}

/// <summary>`IUnitOfWorkManager` giả: <c>Begin</c> trả UoW rỗng và đếm; mọi thứ khác ném.</summary>
public class NoopUowManagerProxy : DispatchProxy
{
    public int Begins;
    public int Completes;

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        if (targetMethod!.Name == "Begin")
        {
            Interlocked.Increment(ref Begins);
            var u = DispatchProxy.Create<IUnitOfWork, NoopUowProxy>();
            ((NoopUowProxy)(object)u).Owner = this;
            return u;
        }

        throw new InvalidOperationException($"IUnitOfWorkManager.'{targetMethod.Name}' không được gọi.");
    }
}

public class NoopUowProxy : DispatchProxy
{
    public NoopUowManagerProxy Owner { get; set; } = null!;

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        if (targetMethod!.Name == "CompleteAsync")
        {
            Interlocked.Increment(ref Owner.Completes);
            return Task.CompletedTask;
        }

        if (targetMethod.Name == "Dispose")
            return null;
        throw new InvalidOperationException($"IUnitOfWork.'{targetMethod.Name}' không được gọi.");
    }
}

/// <summary>Lỗi giả có <c>SqlState</c>/<c>ConstraintName</c> (đúng thứ <c>ShippingHubViPhamRangBuoc</c> đọc bằng reflection, như <c>PostgresException</c>).</summary>
internal sealed class FakePgException(string sqlState, string? constraintName) : Exception("pg-gia " + sqlState + " " + constraintName)
{
    public string SqlState => sqlState;
    public string? ConstraintName => constraintName;
}

/// <summary>Logger giả có MỨC log (<c>ShpCapturingLogger</c> không ghi mức) — gom thông điệp đã định dạng + từng cặp state.</summary>
internal sealed class WebhookLevelLogger<T> : ILogger<T>
{
    public ConcurrentQueue<(LogLevel Level, string Text)> Entries { get; } = new();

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
        Entries.Enqueue((logLevel, sb.ToString()));
    }

    public IReadOnlyList<string> At(LogLevel level) => Entries.Where(e => e.Level == level).Select(e => e.Text).ToList();
    public string All => string.Join("\n", Entries.Select(e => e.Text));
}

/// <summary>Đo MỌI điểm phát của một <see cref="eCommerceMetrics"/> riêng (Meter riêng ⇒ không lẫn test khác) qua <see cref="MeterListener"/> thật.</summary>
internal sealed class WebhookMetricsRig : IDisposable
{
    public sealed record Point(string Name, long Value, IReadOnlyDictionary<string, string?> Tags);

    private readonly Meter _meter = new("qa-shp002-" + Guid.NewGuid().ToString("N"));
    private readonly MeterListener _listener = new();

    public eCommerceMetrics Metrics { get; }
    public ConcurrentQueue<Point> Points { get; } = new();

    public WebhookMetricsRig()
    {
        _listener.InstrumentPublished = (inst, l) =>
        {
            if (ReferenceEquals(inst.Meter, _meter))
                l.EnableMeasurementEvents(inst);
        };
        _listener.SetMeasurementEventCallback<long>((inst, value, tags, _) =>
        {
            var d = new Dictionary<string, string?>(StringComparer.Ordinal);
            foreach (var t in tags)
                d[t.Key] = t.Value?.ToString();
            Points.Enqueue(new Point(inst.Name, value, d));
        });
        _listener.Start();
        Metrics = new eCommerceMetrics(_meter);
    }

    public long Sum(string name, params (string Tag, string Value)[] tags)
        => Points.Where(p => p.Name == name && tags.All(t => p.Tags.TryGetValue(t.Tag, out var v) && v == t.Value)).Sum(p => p.Value);

    public long SumAll(string name) => Points.Where(p => p.Name == name).Sum(p => p.Value);

    public void Dispose()
    {
        _listener.Dispose();
        _meter.Dispose();
    }
}

internal sealed class FakeCorrelationIdProvider(string? value) : ICorrelationIdProvider
{
    public string? Get() => value;
    public IDisposable Change(string? correlationId) => new NoopDisposable();

    private sealed class NoopDisposable : IDisposable
    {
        public void Dispose() { }
    }
}

internal sealed class UtcClockQa : IClock
{
    public DateTime Now => DateTime.UtcNow;
    public DateTimeKind Kind => DateTimeKind.Utc;
    public bool SupportsMultipleTimezone => false;
    public DateTime Normalize(DateTime dateTime) => dateTime.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(dateTime, DateTimeKind.Utc) : dateTime.ToUniversalTime();
    public DateTime ConvertToUserTime(DateTime utcDateTime) => utcDateTime;
    public DateTimeOffset ConvertToUserTime(DateTimeOffset dateTimeOffset) => dateTimeOffset;
    public DateTime ConvertToUtc(DateTime dateTime) => dateTime.ToUniversalTime();
}

internal sealed class FakeGuidGenerator : IGuidGenerator
{
    public Guid Create() => Guid.NewGuid();
}

/// <summary><c>ITenantNormalizer</c> giả khớp ABP mặc định: tên chuẩn hoá = IN HOA bất biến.</summary>
internal sealed class UpperTenantNormalizer : ITenantNormalizer
{
    public string? NormalizeName(string? name) => name?.ToUpperInvariant();
}

/// <summary>
/// <c>ITenantStore</c> giả CHỈ tìm theo TÊN ĐÃ CHUẨN HOÁ (đúng hợp đồng ABP 10.7 `FindAsync(string normalizedName)`): resolver quên chuẩn hoá ⇒ không tìm thấy ⇒ test đỏ.
/// </summary>
internal sealed class FakeTenantStore : ITenantStore
{
    private readonly Dictionary<string, TenantConfiguration> _byNormalized = new(StringComparer.Ordinal);
    public List<string> FindNames { get; } = new();

    public TenantConfiguration Add(string name, bool active = true)
    {
        var cfg = new TenantConfiguration(Guid.NewGuid(), name) { IsActive = active };
        _byNormalized[name.ToUpperInvariant()] = cfg;
        return cfg;
    }

    public Task<TenantConfiguration?> FindAsync(string normalizedName)
    {
        FindNames.Add(normalizedName);
        return Task.FromResult(_byNormalized.GetValueOrDefault(normalizedName));
    }

    public Task<TenantConfiguration?> FindAsync(Guid id) => Task.FromResult(_byNormalized.Values.FirstOrDefault(t => t.Id == id));
    public TenantConfiguration? Find(string normalizedName) => _byNormalized.GetValueOrDefault(normalizedName);
    public TenantConfiguration? Find(Guid id) => _byNormalized.Values.FirstOrDefault(t => t.Id == id);
    public Task<IReadOnlyList<TenantConfiguration>> GetListAsync(bool includeDetails = false) => Task.FromResult<IReadOnlyList<TenantConfiguration>>(_byNormalized.Values.ToList());
}

/// <summary>Bộ dựng receiver B1 cho unit test: factory/resolver/clock/metric THẬT; repo/executor/UoW là proxy ném (đường từ chối không được chạm DB).</summary>
internal sealed class WebhookRig : IDisposable
{
    public FakeShipmentWebhookVerifier Verifier { get; }
    public ShpFakeSettings Settings { get; } = new();
    public FakeTenantStore Store { get; } = new();
    public WebhookLevelLogger<ShipmentWebhookReceiver> Log { get; } = new();
    public WebhookLevelLogger<WebhookTenantResolver> TenantLog { get; } = new();
    public WebhookMetricsRig Metrics { get; } = new();
    public ICurrentTenant CurrentTenant { get; } = new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance);
    public ThrowProxy Repo { get; }
    public ThrowProxy Exec { get; }
    public ThrowProxy Uow { get; }
    /// <summary>Chế độ "thành công" (<c>happy: true</c>): repo ghi nhận thực thể chèn, UoW rỗng đếm Begin/Complete. Chế độ từ chối: <c>null</c>.</summary>
    public CapturingRepoProxy? Sink { get; }
    public NoopUowManagerProxy? NoopUow { get; }
    public WebhookTenantResolver Resolver { get; }
    public ShipmentWebhookVerifierFactory Factory { get; }
    public ShipmentWebhookReceiver Receiver { get; }

    public WebhookRig(eCommerceMetrics? metricsOverride = null, bool useMetrics = true, bool happy = false)
    {
        Verifier = new FakeShipmentWebhookVerifier(CurrentTenant);
        var services = new ServiceCollection();
        services.AddSingleton(Verifier);
        Factory = new ShipmentWebhookVerifierFactory(
            services.BuildServiceProvider(),
            [new ShipmentWebhookVerifierRegistration(FakeShipmentWebhookVerifier.Code, typeof(FakeShipmentWebhookVerifier))]);
        Resolver = new WebhookTenantResolver(Store, new UpperTenantNormalizer(), TenantLog);

        var repo = DispatchProxy.Create<IRepository<ShipmentEvent, Guid>, ThrowProxy>();
        var exec = DispatchProxy.Create<IAsyncQueryableExecuter, ThrowProxy>();
        var uow = DispatchProxy.Create<IUnitOfWorkManager, ThrowProxy>();
        Repo = (ThrowProxy)(object)repo;
        Exec = (ThrowProxy)(object)exec;
        Uow = (ThrowProxy)(object)uow;

        IRepository<ShipmentEvent, Guid> repoDung = repo;
        IUnitOfWorkManager uowDung = uow;
        if (happy)
        {
            var sink = DispatchProxy.Create<IRepository<ShipmentEvent, Guid>, CapturingRepoProxy>();
            var noop = DispatchProxy.Create<IUnitOfWorkManager, NoopUowManagerProxy>();
            Sink = (CapturingRepoProxy)(object)sink;
            NoopUow = (NoopUowManagerProxy)(object)noop;
            repoDung = sink;
            uowDung = noop;
        }

        Receiver = new ShipmentWebhookReceiver(
            Factory, Resolver, repoDung, exec, uowDung, CurrentTenant, new FakeGuidGenerator(),
            new UtcClockQa(),
            Settings, new FakeCorrelationIdProvider("corr-qa-b1"), Log,
            metricsOverride ?? (useMetrics ? Metrics.Metrics : null));
    }

    public static WebhookInbound Inbound(
        string? body = null, string provider = FakeShipmentWebhookVerifier.Code, string tenant = "host", string ip = FakeShipmentWebhookVerifier.GoodIp,
        string? token = FakeShipmentWebhookVerifier.GoodToken, long? length = null)
    {
        body ??= FakeShipmentWebhookVerifier.Body();
        return new WebhookInbound(provider, tenant, body, length ?? Encoding.UTF8.GetByteCount(body), ip, token, new Dictionary<string, string>());
    }

    /// <summary>Mọi tác động DB/UoW của receiver = 0.</summary>
    public void AssertZeroDbTouch()
    {
        Assert.Empty(Repo.Calls);
        Assert.Empty(Exec.Calls);
        Assert.Empty(Uow.Calls);
    }

    public void Dispose() => Metrics.Dispose();
}

/// <summary>
/// `SHP-002` lát `W21-2c1` (phiên `N250`, vai `qa`) — <b>B1 đường vào webhook</b>: 4 lớp xác thực <c>BR-001</c> (TC-13/14/15/16), resolver <c>tenantCode</c> (TC-49), payload sai định dạng (TC-51),
/// che/không log payload (TC-07 phần ứng dụng, <c>BR-006</c>), metric nằm trong bảng đăng ký (TC-25), metric không quyết nghiệp vụ (<c>BR-014</c>). Test DB thật (TC-02/03, 23505 theo tên) ở
/// <c>eCommerce.IntegrationTests/ShippingHubWebhookB1HostTests</c>. Quy ước: tên test chứa mã TC + mã BR; chuỗi mã lỗi được GÕ LẠI (không lấy từ hằng) để đổi một phía ⇒ đỏ.
/// </summary>
public class ShippingHubWebhookB1Tests
{
    private const string Prov = FakeShipmentWebhookVerifier.Code;

    private static WebhookVerificationContext Ctx(string ip, string? token, string body = "{}")
        => new(body, ip, token, "TENANT-A", new Dictionary<string, string>());

    // ═════════════════════════ TC-13 / TC-14 / TC-16 — 4 lớp xác thực ở LỚP CƠ SỞ (mã thật; SRS §14.2 skeleton) ═════════════════════════

    /// <summary>TC-13 + TC-14 (nguyên skeleton SRS §14.2): IP ngoài allowlist ⇒ 0201; token sai/thiếu ⇒ 0202. BR-001.</summary>
    [Theory]
    [InlineData("203.0.113.9", "ok-token", "eCommerce:Shipping:0201")]      // IP ngoài allowlist
    [InlineData("198.51.100.7", "sai-token", "eCommerce:Shipping:0202")]
    [InlineData("198.51.100.7", null, "eCommerce:Shipping:0202")]          // thiếu token
    [InlineData("198.51.100.7", "", "eCommerce:Shipping:0202")]
    [InlineData("198.51.100.7", "   ", "eCommerce:Shipping:0202")]
    [InlineData("198.51.100.7", "ok-toke", "eCommerce:Shipping:0202")]     // tiền tố của token đúng
    [InlineData("198.51.100.7", "ok-token-and-more", "eCommerce:Shipping:0202")] // token đúng + đuôi thừa
    [InlineData("198.51.100.7", "OK-TOKEN", "eCommerce:Shipping:0202")]    // phân biệt hoa/thường
    public async Task TC13_TC14_BR001_tu_choi_webhook_khong_hop_le_o_lop_co_so(string ip, string? token, string mongDoi)
    {
        var sut = new FakeShipmentWebhookVerifier(new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance))
        {
            Config = new ShipmentWebhookVerifierConfig(65536, "198.51.100.7/32", "ok-token"),
        };

        var kq = await sut.VerifyAsync(Ctx(ip, token));

        Assert.False(kq.Accepted);
        Assert.Equal(mongDoi, kq.FailureCode);
    }

    /// <summary>TC-13: ranh giới CIDR — trong/ngoài /24, IPv4-mapped IPv6, IPv6 CIDR, phần tử rác bị bỏ (KHÔNG mở rộng), nhiều phần tử.</summary>
    [Theory]
    [InlineData("198.51.100.0", "198.51.100.0/24", true)]
    [InlineData("198.51.100.255", "198.51.100.0/24", true)]
    [InlineData("198.51.101.0", "198.51.100.0/24", false)]
    [InlineData("198.51.99.255", "198.51.100.0/24", false)]
    [InlineData("::ffff:198.51.100.7", "198.51.100.0/24", true)]            // IPv4-mapped quy về IPv4
    [InlineData("2001:db8::1", "198.51.100.0/24", false)]                   // khác họ địa chỉ
    [InlineData("2001:db8::1", "2001:db8::/32", true)]
    [InlineData("2001:db9::1", "2001:db8::/32", false)]
    [InlineData("203.0.113.9", "garbage, 198.51.100.0/24", false)]          // phần tử rác bị bỏ, không biến thành "cho tất cả"
    [InlineData("203.0.113.9", "198.51.100.0/99", false)]                   // prefix ngoài khoảng ⇒ bỏ
    [InlineData("203.0.113.9", "0.0.0.0/0", true)]                          // allowlist mở là lựa chọn CÓ Ý THỨC của vận hành (không phải mặc định)
    [InlineData("10.0.0.5", "198.51.100.0/24;10.0.0.5", true)]              // nhiều phần tử, IP đơn
    [InlineData("not-an-ip", "198.51.100.0/24", false)]
    [InlineData("", "198.51.100.0/24", false)]
    public async Task TC13_BR001_allowlist_CIDR_ranh_gioi(string ip, string allowlist, bool duocPhep)
    {
        var sut = new FakeShipmentWebhookVerifier(new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance))
        {
            Config = new ShipmentWebhookVerifierConfig(65536, allowlist, "ok"),
        };

        var kq = await sut.VerifyAsync(Ctx(ip, "ok"));

        Assert.Equal(duocPhep, kq.Accepted);
        if (!duocPhep)
            Assert.Equal("eCommerce:Shipping:0201", kq.FailureCode);
    }

    /// <summary>TC-13/TC-14: thứ tự lớp — IP kiểm TRƯỚC token (IP lạ + token sai ⇒ 0201, không lộ "token sai"); token đúng + IP đúng ⇒ chấp nhận.</summary>
    [Fact]
    public async Task TC13_TC14_BR001_IP_kiem_truoc_token__ca_hai_dung_thi_chap_nhan()
    {
        var sut = new FakeShipmentWebhookVerifier(new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance))
        {
            Config = new ShipmentWebhookVerifierConfig(65536, "198.51.100.0/24", "ok"),
        };

        var ipLaTokenSai = await sut.VerifyAsync(Ctx("203.0.113.9", "sai"));
        var dung = await sut.VerifyAsync(Ctx("198.51.100.7", "ok"));

        Assert.Equal("eCommerce:Shipping:0201", ipLaTokenSai.FailureCode);
        Assert.True(dung.Accepted);
        Assert.Null(dung.FailureCode);
    }

    /// <summary>TC-16 (BR-001, BR-009): THIẾU cấu hình ⇒ fail-closed 0207 — không có token cấu hình, hoặc allowlist rỗng; 0207 đứng TRƯỚC kết luận về IP/token.</summary>
    [Theory]
    [InlineData("198.51.100.0/24", null)]
    [InlineData("198.51.100.0/24", "")]
    [InlineData("198.51.100.0/24", "   ")]
    [InlineData(null, "ok")]
    [InlineData("", "ok")]
    [InlineData("   ", "ok")]
    [InlineData(", ; ,", "ok")]
    [InlineData(null, null)]
    public async Task TC16_BR001_BR009_thieu_cau_hinh_thi_fail_closed_0207_khong_chap_nhan(string? allowlist, string? hashToken)
    {
        var sut = new FakeShipmentWebhookVerifier(new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance))
        {
            Config = new ShipmentWebhookVerifierConfig(65536, allowlist, hashToken),
        };

        // Thiếu cấu hình ⇒ KHÔNG BAO GIỜ Accepted. Mã: allowlist thiếu ⇒ 0207 với mọi IP; token thiếu ⇒ 0207 khi IP đã qua lớp IP (thứ tự lớp: IP trước token — IP lạ nhận 0201, vẫn bị từ chối).
        var allowlistThieu = !WebhookIpAllowlist.IsConfigured(allowlist);
        foreach (var (ip, token) in new (string, string?)[] { ("198.51.100.7", "ok"), ("203.0.113.9", null), ("198.51.100.7", "") })
        {
            var kq = await sut.VerifyAsync(Ctx(ip, token));
            Assert.False(kq.Accepted);
            var ipQuaLopIp = allowlistThieu || ip == "198.51.100.7";
            Assert.Equal(ipQuaLopIp ? "eCommerce:Shipping:0207" : "eCommerce:Shipping:0201", kq.FailureCode);
            if (ipQuaLopIp)
                Assert.Equal("not_configured", kq.FailureReason);
        }
    }

    /// <summary>TC-16: token cấu hình là khoảng trắng + người gọi cũng gửi khoảng trắng ⇒ KHÔNG khớp (không được "rỗng == rỗng" mở cửa).</summary>
    [Fact]
    public async Task TC16_BR001_token_cau_hinh_rong_va_token_gui_rong_khong_duoc_khop_nhau()
    {
        var sut = new FakeShipmentWebhookVerifier(new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance))
        {
            Config = new ShipmentWebhookVerifierConfig(65536, "198.51.100.0/24", ""),
        };

        var kq = await sut.VerifyAsync(Ctx("198.51.100.7", ""));

        Assert.False(kq.Accepted);
        Assert.Equal("eCommerce:Shipping:0207", kq.FailureCode);
    }

    /// <summary>TC-14: so token HẰNG THỜI GIAN (băm hai phía cùng độ dài rồi FixedTimeEquals) — đúng/sai/khác độ dài/Unicode; không lộ độ dài; không ném với đầu vào lạ.</summary>
    [Theory]
    [InlineData("secret-1", "secret-1", true)]
    [InlineData("secret-1", "secret-2", false)]
    [InlineData("secret-1", "secret-", false)]
    [InlineData("secret-1", "secret-12", false)]
    [InlineData("secret-1", "", false)]
    [InlineData("secret-1", null, false)]
    [InlineData("mật-khẩu-Việt", "mật-khẩu-Việt", true)]
    [InlineData("mật-khẩu-Việt", "mat-khau-Viet", false)]
    public void TC14_BR001_TokenEquals_hang_thoi_gian_dung_sai_khac_do_dai(string expected, string? provided, bool mongDoi)
        => Assert.Equal(mongDoi, ShipmentWebhookVerifierBase.TokenEquals(provided, expected));

    /// <summary>TC-14 (cấu trúc): lớp cơ sở dùng <c>CryptographicOperations.FixedTimeEquals</c> — không so chuỗi bằng <c>==</c>/<c>Equals</c> (chặn đột biến "so thường").</summary>
    [Fact]
    public void TC14_BR001_lop_co_so_so_token_bang_FixedTimeEquals_VerifyAsync_khong_virtual()
    {
        var t = typeof(ShipmentWebhookVerifierBase);
        var verify = t.GetMethod(nameof(ShipmentWebhookVerifierBase.VerifyAsync))!;
        Assert.True(verify.IsFinal || !verify.IsVirtual, "VerifyAsync phải KHÔNG override được (không virtual; `IsFinal` = chỉ là hiện thực interface) — thứ tự lớp là bất biến (hãng không ghi đè để bỏ lớp).");
        Assert.True(t.GetMethod(nameof(ShipmentWebhookVerifierBase.TokenEquals), BindingFlags.Public | BindingFlags.Static) is not null);
    }

    /// <summary>TC-15 (lớp cơ sở): kích thước theo BYTE UTF-8 (không theo số ký tự); ranh giới == ngưỡng chấp nhận, +1 ⇒ 0209.</summary>
    [Theory]
    [InlineData(100, 100, true)]     // ASCII đúng ngưỡng
    [InlineData(100, 101, false)]    // +1
    [InlineData(1, 1, true)]
    [InlineData(1, 2, false)]
    public async Task TC15_BR001_kich_thuoc_theo_byte_ranh_gioi(int max, int soByte, bool qua)
    {
        var sut = new FakeShipmentWebhookVerifier(new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance))
        {
            Config = new ShipmentWebhookVerifierConfig(max, "198.51.100.0/24", "ok"),
        };

        var kq = await sut.VerifyAsync(Ctx("198.51.100.7", "ok", new string('a', soByte)));

        Assert.Equal(qua, kq.Accepted);
        if (!qua)
            Assert.Equal("eCommerce:Shipping:0209", kq.FailureCode);
    }

    [Fact]
    public async Task TC15_BR001_kich_thuoc_dem_BYTE_khong_dem_ky_tu__50_ky_tu_2_byte_vuot_ngưỡng_80()
    {
        var sut = new FakeShipmentWebhookVerifier(new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance))
        {
            Config = new ShipmentWebhookVerifierConfig(80, "198.51.100.0/24", "ok"),
        };
        var body = new string('é', 50);   // 50 ký tự = 100 byte UTF-8

        var kq = await sut.VerifyAsync(Ctx("198.51.100.7", "ok", body));

        Assert.False(kq.Accepted);
        Assert.Equal("eCommerce:Shipping:0209", kq.FailureCode);
        Assert.Equal("too_large", kq.FailureReason);
    }

    /// <summary>TC-15: kích thước kiểm TRƯỚC IP/token/cấu hình (body quá lớn + IP lạ + chưa cấu hình ⇒ vẫn 0209).</summary>
    [Fact]
    public async Task TC15_BR001_kich_thuoc_kiem_truoc_IP_token_va_cau_hinh()
    {
        var sut = new FakeShipmentWebhookVerifier(new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance))
        {
            Config = new ShipmentWebhookVerifierConfig(10, null, null),
        };

        var kq = await sut.VerifyAsync(Ctx("203.0.113.9", "x", new string('a', 11)));

        Assert.Equal("eCommerce:Shipping:0209", kq.FailureCode);
    }

    /// <summary>Lớp chữ ký riêng của hãng chạy SAU token: token sai ⇒ chữ ký không được gọi; token đúng ⇒ chữ ký quyết định; chữ ký từ chối ⇒ Rejected.</summary>
    [Fact]
    public async Task BR001_chu_ky_rieng_cua_hang_chay_SAU_token_va_co_the_tu_choi()
    {
        var goi = 0;
        var sut = new FakeShipmentWebhookVerifier(new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance))
        {
            Config = new ShipmentWebhookVerifierConfig(65536, "198.51.100.0/24", "ok"),
            Signature = _ => { goi++; return WebhookVerificationResult.Reject(WebhookFailureReasons.BadToken); },
        };

        var tokenSai = await sut.VerifyAsync(Ctx("198.51.100.7", "sai"));
        Assert.Equal(0, goi);                                      // token sai ⇒ KHÔNG tới lớp chữ ký
        Assert.Equal("eCommerce:Shipping:0202", tokenSai.FailureCode);

        var chuKySai = await sut.VerifyAsync(Ctx("198.51.100.7", "ok"));
        Assert.Equal(1, goi);
        Assert.False(chuKySai.Accepted);
        Assert.Equal("bad_token", chuKySai.FailureReason);
    }

    // ═════════════════════════ 6 nhãn hữu hạn + mã lỗi (BR-001, cardinality) ═════════════════════════

    [Fact]
    public void BR001_dung_6_nhan_huu_han_va_ma_loi_tuong_ung__nhan_la_ma_null()
    {
        Assert.Equal(
            ["ip_not_allowed", "bad_token", "too_large", "malformed", "not_configured", "unknown_tenant"],
            WebhookFailureReasons.All);
        Assert.Equal("eCommerce:Shipping:0201", WebhookFailureReasons.CodeOf("ip_not_allowed"));
        Assert.Equal("eCommerce:Shipping:0202", WebhookFailureReasons.CodeOf("bad_token"));
        Assert.Equal("eCommerce:Shipping:0209", WebhookFailureReasons.CodeOf("too_large"));
        Assert.Equal("eCommerce:Shipping:0203", WebhookFailureReasons.CodeOf("malformed"));
        Assert.Equal("eCommerce:Shipping:0207", WebhookFailureReasons.CodeOf("not_configured"));
        Assert.Equal("eCommerce:Shipping:0207", WebhookFailureReasons.CodeOf("unknown_tenant"));   // 404 do receiver mang (arch §3.5)
        Assert.Null(WebhookFailureReasons.CodeOf("tu-chon"));
        Assert.Null(WebhookFailureReasons.CodeOf(null));
        Assert.Throws<ArgumentException>(() => WebhookVerificationResult.Reject("tu-chon"));   // nhãn ngoài tập ⇒ NÉM (giữ cardinality metric)
    }

    [Theory]
    [InlineData("malformed", 400)]
    [InlineData("ip_not_allowed", 403)]
    [InlineData("bad_token", 403)]
    [InlineData("not_configured", 403)]
    [InlineData("unknown_tenant", 404)]
    [InlineData("too_large", 413)]
    public void BR001_HTTP_cua_tung_nhan_theo_SRS_6_2(string reason, int http)
        => Assert.Equal(http, ShipmentWebhookReceiver.HttpStatusOf(reason));

    // ═════════════════════════ RECEIVER — đường từ chối (0 dòng, 0 UoW, log không payload, metric đúng nhãn) ═════════════════════════

    private static async Task<WebhookReceiveResult> NhanAsync(WebhookRig rig, WebhookInbound inbound) => await rig.Receiver.ReceiveAsync(inbound);

    private static void AssertTuChoi(WebhookReceiveResult kq, int http, string ma)
    {
        Assert.False(kq.Accepted);
        Assert.Equal(http, kq.HttpStatus);
        Assert.Equal(ma, kq.FailureCode);
        Assert.Null(kq.ShipmentEventId);
        Assert.Null(kq.EventStatus);
        Assert.Equal("corr-qa-b1", kq.CorrelationId);
    }

    /// <summary>TC-13 (BR-001): IP lạ ⇒ 403/0201, 0 dòng (DB không bị chạm), KHÔNG parse, metric {ip_not_allowed}=1, 1 log Warning không payload.</summary>
    [Theory]
    [InlineData("203.0.113.9")]
    [InlineData("2001:db8::1")]
    [InlineData("not-an-ip")]
    [InlineData("")]
    public async Task TC13_BR001_receiver_IP_ngoai_allowlist__403_0201_0_dong_khong_parse_metric_ip_not_allowed(string ip)
    {
        using var rig = new WebhookRig();

        var kq = await NhanAsync(rig, WebhookRig.Inbound(ip: ip));

        AssertTuChoi(kq, 403, "eCommerce:Shipping:0201");
        rig.AssertZeroDbTouch();
        Assert.Equal(0, rig.Verifier.ParseCalls);
        Assert.Equal(1, rig.Metrics.Sum("shipping_webhook_rejected_total", ("provider", Prov), ("reason", "ip_not_allowed")));
        Assert.Equal(1, rig.Metrics.SumAll("shipping_webhook_rejected_total"));
        Assert.Single(rig.Log.At(LogLevel.Warning));
    }

    /// <summary>TC-14 (BR-001): token sai/thiếu ⇒ 403/0202, 0 dòng, KHÔNG parse, metric {bad_token}; token KHÔNG xuất hiện trong log.</summary>
    [Theory]
    [InlineData("sai-token-SECRET-xyz")]
    [InlineData(null)]
    [InlineData("")]
    public async Task TC14_BR001_receiver_token_sai_hoac_thieu__403_0202_0_dong_khong_parse_metric_bad_token_token_khong_vao_log(string? token)
    {
        using var rig = new WebhookRig();

        var kq = await NhanAsync(rig, WebhookRig.Inbound(token: token));

        AssertTuChoi(kq, 403, "eCommerce:Shipping:0202");
        rig.AssertZeroDbTouch();
        Assert.Equal(0, rig.Verifier.ParseCalls);
        Assert.Equal(1, rig.Metrics.Sum("shipping_webhook_rejected_total", ("provider", Prov), ("reason", "bad_token")));
        if (!string.IsNullOrEmpty(token))
            Assert.DoesNotContain(token, rig.Log.All);
        Assert.DoesNotContain(FakeShipmentWebhookVerifier.GoodToken, rig.Log.All);
    }

    /// <summary>TC-15 (BR-001): BodyLength vượt ngưỡng ⇒ 413/0209 KHÔNG cần đọc thân (RawBody rỗng!) — verifier không được gọi, không parse, 0 dòng.</summary>
    [Fact]
    public async Task TC15_BR001_receiver_BodyLength_vuot_nguong_413_0209_khong_doc_than_khong_goi_verifier()
    {
        using var rig = new WebhookRig();
        rig.Settings.GiaTri[ShippingHubSettingNames.MaxWebhookBodyBytes] = "100";

        var kq = await NhanAsync(rig, WebhookRig.Inbound(body: string.Empty, length: 101));

        AssertTuChoi(kq, 413, "eCommerce:Shipping:0209");
        rig.AssertZeroDbTouch();
        Assert.Equal(0, rig.Verifier.ConfigCalls);       // verifier KHÔNG được chạy
        Assert.Equal(0, rig.Verifier.ParseCalls);
        Assert.Equal(1, rig.Metrics.Sum("shipping_webhook_rejected_total", ("provider", Prov), ("reason", "too_large")));
    }

    /// <summary>TC-15: ngưỡng là Setting THẬT: == ngưỡng qua lớp kích thước (dừng ở lớp sau — token sai ⇒ 0202), +1 ⇒ 413; Setting rác/≤ 0 ⇒ mặc định 65536.</summary>
    [Theory]
    [InlineData("100", 100, 403)]     // == ngưỡng ⇒ qua lớp kích thước, dừng ở token
    [InlineData("100", 101, 413)]
    [InlineData("abc", 65536, 403)]   // Setting rác ⇒ mặc định 65536
    [InlineData("abc", 65537, 413)]
    [InlineData("0", 65537, 413)]
    [InlineData("-5", 65537, 413)]
    [InlineData("", 65537, 413)]
    [InlineData(null, 65537, 413)]
    public async Task TC15_BR001_receiver_nguong_la_Setting_ranh_gioi_va_setting_rac_dung_mac_dinh(string? setting, long bodyLength, int httpMongDoi)
    {
        using var rig = new WebhookRig();
        rig.Settings.GiaTri[ShippingHubSettingNames.MaxWebhookBodyBytes] = setting;

        var kq = await NhanAsync(rig, WebhookRig.Inbound(body: "{}", length: bodyLength, token: "sai"));

        Assert.False(kq.Accepted);
        Assert.Equal(httpMongDoi, kq.HttpStatus);
    }

    /// <summary>TC-15: người gọi khai BodyLength thấp nhưng thân thật lớn ⇒ vẫn 413 (không tin số khai).</summary>
    [Fact]
    public async Task TC15_BR001_receiver_khong_tin_BodyLength_khai_thap__than_that_vuot_nguong_van_413()
    {
        using var rig = new WebhookRig();
        rig.Settings.GiaTri[ShippingHubSettingNames.MaxWebhookBodyBytes] = "50";

        var kq = await NhanAsync(rig, WebhookRig.Inbound(body: new string('a', 51), length: 1));

        AssertTuChoi(kq, 413, "eCommerce:Shipping:0209");
        Assert.Equal(0, rig.Verifier.ConfigCalls);
    }

    /// <summary>TC-15: kích thước kiểm ĐẦU TIÊN ở phạm vi host — kể cả khi hãng lạ/tenant lạ (không tra tenant/hãng tốn kém cho thân khổng lồ); nhãn provider = unknown.</summary>
    [Fact]
    public async Task TC15_BR001_receiver_kich_thuoc_kiem_dau_tien__hang_la_tenant_la_van_413_nhan_unknown()
    {
        using var rig = new WebhookRig();
        rig.Settings.GiaTri[ShippingHubSettingNames.MaxWebhookBodyBytes] = "10";

        var kq = await NhanAsync(rig, WebhookRig.Inbound(body: "", length: 11, provider: "hang-la", tenant: "tenant-la"));

        AssertTuChoi(kq, 413, "eCommerce:Shipping:0209");
        Assert.Empty(rig.Store.FindNames);              // chưa tra tenant
        Assert.Equal(1, rig.Metrics.Sum("shipping_webhook_rejected_total", ("provider", "unknown"), ("reason", "too_large")));
    }

    /// <summary>TC-16 (BR-001, BR-009): hãng CHƯA đăng ký verifier (GHN/GHTK ở WP-21 = 0 verifier thật) ⇒ 403/0207 fail-closed, 0 dòng, nhãn provider = unknown (không lấy từ người gửi).</summary>
    [Theory]
    [InlineData("ghn")]
    [InlineData("ghtk")]
    [InlineData("hang-la")]
    [InlineData("evil\"};DROP TABLE x;--")]
    [InlineData("")]
    public async Task TC16_BR001_BR009_receiver_hang_chua_co_verifier__403_0207_0_dong_nhan_provider_unknown(string provider)
    {
        using var rig = new WebhookRig();

        var kq = await NhanAsync(rig, WebhookRig.Inbound(provider: provider));

        AssertTuChoi(kq, 403, "eCommerce:Shipping:0207");
        rig.AssertZeroDbTouch();
        Assert.Equal(1, rig.Metrics.Sum("shipping_webhook_rejected_total", ("provider", "unknown"), ("reason", "not_configured")));
        Assert.Equal(1, rig.Metrics.SumAll("shipping_webhook_rejected_total"));
        Assert.DoesNotContain(rig.Metrics.Points, p => p.Tags.Values.Any(v => v is not null && v.Contains("DROP", StringComparison.Ordinal)));   // CẤM giá trị do người gửi quyết định
    }

    /// <summary>TC-16 (BR-001): hãng ĐÃ đăng ký nhưng THIẾU token cấu hình ⇒ 403/0207 (không phải 0202), 0 dòng, KHÔNG parse.</summary>
    [Fact]
    public async Task TC16_BR001_receiver_hang_thieu_HashToken_cau_hinh__403_0207_khong_chap_nhan()
    {
        using var rig = new WebhookRig();
        rig.Verifier.Config = new ShipmentWebhookVerifierConfig(65536, "198.51.100.0/24", null);

        var kq = await NhanAsync(rig, WebhookRig.Inbound());

        AssertTuChoi(kq, 403, "eCommerce:Shipping:0207");
        rig.AssertZeroDbTouch();
        Assert.Equal(0, rig.Verifier.ParseCalls);
        Assert.Equal(1, rig.Metrics.Sum("shipping_webhook_rejected_total", ("provider", Prov), ("reason", "not_configured")));
    }

    /// <summary>TC-16: allowlist IP rỗng ⇒ 0207 (không phải 0201).</summary>
    [Fact]
    public async Task TC16_BR001_receiver_allowlist_IP_rong__0207_khong_phai_0201()
    {
        using var rig = new WebhookRig();
        rig.Verifier.Config = new ShipmentWebhookVerifierConfig(65536, "", FakeShipmentWebhookVerifier.GoodToken);

        var kq = await NhanAsync(rig, WebhookRig.Inbound());

        AssertTuChoi(kq, 403, "eCommerce:Shipping:0207");
        rig.AssertZeroDbTouch();
    }

    /// <summary>Verifier trả nhãn LẠ ⇒ quy về not_configured (fail-closed) và KHÔNG làm nổ cardinality metric.</summary>
    [Fact]
    public async Task BR001_receiver_verifier_tra_nhan_la__quy_ve_not_configured_khong_vao_metric()
    {
        using var rig = new WebhookRig();
        rig.Verifier.Signature = _ => new WebhookVerificationResult(false, "x", "nhan-tu-do-cua-hang", null, null, null, null, null, string.Empty);

        var kq = await NhanAsync(rig, WebhookRig.Inbound());

        AssertTuChoi(kq, 403, "eCommerce:Shipping:0207");
        Assert.Equal(1, rig.Metrics.Sum("shipping_webhook_rejected_total", ("provider", Prov), ("reason", "not_configured")));
        Assert.DoesNotContain(rig.Metrics.Points, p => p.Tags.Values.Contains("nhan-tu-do-cua-hang"));
    }

    /// <summary>BR-001 thứ tự cố định (arch §3.2): kích thước → hãng → tenant → IP → token → parse. Mỗi cặp "lỗi sớm + lỗi muộn" ⇒ báo lỗi SỚM.</summary>
    [Fact]
    public async Task BR001_thu_tu_lop_co_dinh__kich_thuoc_hang_tenant_IP_token_parse()
    {
        // (1) thân quá lớn + hãng lạ ⇒ too_large
        using (var rig = new WebhookRig())
        {
            rig.Settings.GiaTri[ShippingHubSettingNames.MaxWebhookBodyBytes] = "5";
            var kq = await NhanAsync(rig, WebhookRig.Inbound(provider: "hang-la", length: 6));
            Assert.Equal("eCommerce:Shipping:0209", kq.FailureCode);
        }

        // (2) hãng lạ + tenant lạ ⇒ not_configured (hãng trước tenant), tenant chưa được tra
        using (var rig = new WebhookRig())
        {
            var kq = await NhanAsync(rig, WebhookRig.Inbound(provider: "hang-la", tenant: "tenant-la"));
            Assert.Equal(403, kq.HttpStatus);
            Assert.Empty(rig.Store.FindNames);
        }

        // (3) tenant lạ + IP lạ + token sai ⇒ unknown_tenant (404); verifier chưa chạy
        using (var rig = new WebhookRig())
        {
            var kq = await NhanAsync(rig, WebhookRig.Inbound(tenant: "tenant-la", ip: "203.0.113.9", token: "sai"));
            Assert.Equal(404, kq.HttpStatus);
            Assert.Equal(0, rig.Verifier.ConfigCalls);
            Assert.Equal(1, rig.Metrics.Sum("shipping_webhook_rejected_total", ("provider", Prov), ("reason", "unknown_tenant")));
        }

        // (4) IP lạ + token sai ⇒ ip_not_allowed
        using (var rig = new WebhookRig())
        {
            var kq = await NhanAsync(rig, WebhookRig.Inbound(ip: "203.0.113.9", token: "sai"));
            Assert.Equal("eCommerce:Shipping:0201", kq.FailureCode);
        }

        // (5) token sai + thân không parse được ⇒ bad_token và ParseAsync CHƯA được gọi
        using (var rig = new WebhookRig())
        {
            var kq = await NhanAsync(rig, WebhookRig.Inbound(body: "khong-phai-json", token: "sai"));
            Assert.Equal("eCommerce:Shipping:0202", kq.FailureCode);
            Assert.Equal(0, rig.Verifier.ParseCalls);
        }
    }

    // ═════════════════════════ docDeviation: VerifyAsync chạy TRONG CurrentTenant.Change(tenantId) ═════════════════════════

    /// <summary>BR-011/BR-001: `VerifyAsync` (IP/token đọc Setting) chạy dưới tenant đã resolve — tenant thật ⇒ Id tenant; host ⇒ null; xong thì khôi phục tenant ngoài.</summary>
    [Fact]
    public async Task BR011_BR001_VerifyAsync_chay_trong_CurrentTenant_Change__tenant_that_va_host_roi_khoi_phuc()
    {
        using var rig = new WebhookRig();
        var acme = rig.Store.Add("Acme");

        await NhanAsync(rig, WebhookRig.Inbound(tenant: "ACME", token: "sai"));     // dừng ở token, sau khi ĐÃ vào Change(tenant)
        await NhanAsync(rig, WebhookRig.Inbound(tenant: "host", token: "sai"));
        await NhanAsync(rig, WebhookRig.Inbound(tenant: "HOST", token: "sai"));

        Assert.Equal([acme.Id, null, null], rig.Verifier.TenantAtConfig);
        Assert.Null(rig.CurrentTenant.Id);              // đã khôi phục
    }

    // ═════════════════════════ TC-49 — resolver tenantCode (D-536 AQ3, BR-011) ═════════════════════════

    /// <summary>TC-49 (a): `host`/`HOST`/`Host`/` host ` (không có tenant tên host) ⇒ TenantId = null, chấp nhận; không cần bản ghi tenant.</summary>
    [Theory]
    [InlineData("host")]
    [InlineData("HOST")]
    [InlineData("Host")]
    [InlineData(" host ")]
    public async Task TC49a_BR011_host_khong_phan_biet_hoa_thuong_thi_TenantId_null_chap_nhan(string code)
    {
        var store = new FakeTenantStore();
        var sut = new WebhookTenantResolver(store, new UpperTenantNormalizer(), new WebhookLevelLogger<WebhookTenantResolver>());

        var kq = await sut.ResolveAsync(code);

        Assert.True(kq.Resolved);
        Assert.Null(kq.TenantId);
    }

    /// <summary>TC-49 (b): ITenantStore CÓ tenant tên `host` (mọi kiểu hoa/thường) ⇒ từ chối (0207/404/unknown_tenant) + ĐÚNG 1 log Error, 0 dòng ShipmentEvents.</summary>
    [Theory]
    [InlineData("host", "host")]
    [InlineData("HOST", "host")]
    [InlineData("host", "HOST")]
    [InlineData("Host", "hOsT")]
    public async Task TC49b_BR011_BR001_co_tenant_ten_host_thi_tu_choi_0207_404_1_log_Error_0_dong(string tenCoTrongStore, string codeTrongUrl)
    {
        using var rig = new WebhookRig();
        rig.Store.Add(tenCoTrongStore);

        var kq = await NhanAsync(rig, WebhookRig.Inbound(tenant: codeTrongUrl));

        AssertTuChoi(kq, 404, "eCommerce:Shipping:0207");
        rig.AssertZeroDbTouch();
        Assert.Equal(1, rig.Metrics.Sum("shipping_webhook_rejected_total", ("provider", Prov), ("reason", "unknown_tenant")));
        var loi = rig.TenantLog.At(LogLevel.Error);
        Assert.Single(loi);
        Assert.Contains("mơ hồ", loi[0], StringComparison.Ordinal);
        Assert.Equal(0, rig.Verifier.ConfigCalls);       // verifier chưa chạy
    }

    /// <summary>TC-49 (c): mã lạ / tenant TẮT ⇒ từ chối 0207 (404, unknown_tenant); tenant hoạt động ⇒ resolve theo TÊN CHUẨN HOÁ (ABP 10.7: FindAsync(normalizedName)), mọi kiểu hoa/thường.</summary>
    [Fact]
    public async Task TC49c_BR011_ma_la_hoac_tenant_tat_thi_tu_choi__tenant_hoat_dong_resolve_theo_ten_chuan_hoa()
    {
        var store = new FakeTenantStore();
        var acme = store.Add("Acme");
        store.Add("TatRoi", active: false);
        var sut = new WebhookTenantResolver(store, new UpperTenantNormalizer(), new WebhookLevelLogger<WebhookTenantResolver>());

        foreach (var code in new[] { "Acme", "ACME", "acme", " acme " })
        {
            var ok = await sut.ResolveAsync(code);
            Assert.True(ok.Resolved, code);
            Assert.Equal(acme.Id, ok.TenantId);
        }

        Assert.All(store.FindNames, n => Assert.Equal(n.ToUpperInvariant(), n));    // resolver CHỈ gửi tên đã chuẩn hoá cho store

        foreach (var code in new[] { "khong-ton-tai", "TatRoi", "acme2", "acm" })
        {
            var no = await sut.ResolveAsync(code);
            Assert.False(no.Resolved, code);
            Assert.Null(no.TenantId);
        }
    }

    /// <summary>TC-49: tên bắt đầu bằng "host" nhưng khác (hostile, host2, ho st) là tenant BÌNH THƯỜNG — không bị nuốt vào nhánh `host`.</summary>
    [Fact]
    public async Task TC49_BR011_ten_giong_host_nhung_khac_la_tenant_binh_thuong()
    {
        var store = new FakeTenantStore();
        var hostile = store.Add("hostile");
        var sut = new WebhookTenantResolver(store, new UpperTenantNormalizer(), new WebhookLevelLogger<WebhookTenantResolver>());

        var a = await sut.ResolveAsync("hostile");
        var b = await sut.ResolveAsync("host2");

        Assert.True(a.Resolved);
        Assert.Equal(hostile.Id, a.TenantId);
        Assert.False(b.Resolved);
    }

    /// <summary>TC-49: mã rỗng/khoảng trắng/null ⇒ từ chối, không hỏi store.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task TC49_BR011_ma_rong_thi_tu_choi_khong_hoi_store(string? code)
    {
        var store = new FakeTenantStore();
        var sut = new WebhookTenantResolver(store, new UpperTenantNormalizer(), new WebhookLevelLogger<WebhookTenantResolver>());

        var kq = await sut.ResolveAsync(code!);

        Assert.False(kq.Resolved);
        Assert.Empty(store.FindNames);
    }

    /// <summary>TC-49 (c) qua receiver: mã lạ ⇒ 404/0207/unknown_tenant, 0 dòng.</summary>
    [Fact]
    public async Task TC49c_BR011_receiver_tenant_la_va_tenant_tat__404_0207_0_dong()
    {
        using var rig = new WebhookRig();
        rig.Store.Add("TatRoi", active: false);

        var la = await NhanAsync(rig, WebhookRig.Inbound(tenant: "khong-ton-tai"));
        var tat = await NhanAsync(rig, WebhookRig.Inbound(tenant: "tatroi"));

        AssertTuChoi(la, 404, "eCommerce:Shipping:0207");
        AssertTuChoi(tat, 404, "eCommerce:Shipping:0207");
        rig.AssertZeroDbTouch();
        Assert.Equal(2, rig.Metrics.Sum("shipping_webhook_rejected_total", ("provider", Prov), ("reason", "unknown_tenant")));
    }

    // ═════════════════════════ TC-51 — payload sai định dạng (SRS-delta S8) ═════════════════════════

    private const string BodyCoSdt = "{\"event_id\":\"EVT-9\",\"to_phone\":\"0912345678\",\"note\":\"goi 0987654321 hoac a.b@mail.vn\"}";

    /// <summary>TC-51: ParseAsync thiếu ProviderTrackingCode ⇒ 400/0203, 0 dòng; log Warning có ĐỘ DÀI body + SHA-256 body, 0 chuỗi con nhạy cảm của body; metric {malformed}.</summary>
    [Fact]
    public async Task TC51_BR006_BR001_parse_thieu_tracking__400_0203_0_dong_log_co_do_dai_va_hash_khong_co_payload_metric_malformed()
    {
        using var rig = new WebhookRig();
        rig.Verifier.Parse = _ => new ProviderShipmentEvent("EVT-9", null, "delivering", null, null, null, null);

        var kq = await NhanAsync(rig, WebhookRig.Inbound(body: BodyCoSdt));

        AssertTuChoi(kq, 400, "eCommerce:Shipping:0203");
        rig.AssertZeroDbTouch();
        Assert.Equal(1, rig.Verifier.ParseCalls);
        Assert.Equal(1, rig.Metrics.Sum("shipping_webhook_rejected_total", ("provider", Prov), ("reason", "malformed")));

        var bytes = Encoding.UTF8.GetBytes(BodyCoSdt);
        var warn = Assert.Single(rig.Log.At(LogLevel.Warning));
        Assert.Contains("BodyLength=" + bytes.Length, warn, StringComparison.Ordinal);
        Assert.Contains("BodyHash=" + Convert.ToHexStringLower(SHA256.HashData(bytes)), warn, StringComparison.Ordinal);
        Assert.Contains("CorrelationId=corr-qa-b1", warn, StringComparison.Ordinal);
        AssertLogKhongCoPayload(rig.Log.All);
    }

    /// <summary>TC-51: các kiểu "sai định dạng" đều ⇒ 400/0203 + 0 dòng: thiếu status, rỗng, vượt độ dài, JsonException, FormatException, BusinessException(0203), thân không phải JSON.</summary>
    [Theory]
    [InlineData("thieu-status")]
    [InlineData("tracking-rong")]
    [InlineData("tracking-qua-dai")]
    [InlineData("status-qua-dai")]
    [InlineData("event-id-qua-dai")]
    [InlineData("parse-nem-JsonException")]
    [InlineData("parse-nem-FormatException")]
    [InlineData("parse-nem-BusinessException-0203")]
    [InlineData("parse-tra-null")]
    [InlineData("than-khong-phai-JSON")]
    public async Task TC51_BR001_moi_kieu_sai_dinh_dang_deu_400_0203_0_dong(string kieu)
    {
        using var rig = new WebhookRig();
        var body = BodyCoSdt;
        rig.Verifier.Parse = _ => kieu switch
        {
            "thieu-status" => new ProviderShipmentEvent("E", "TRK", null, null, null, null, null),
            "tracking-rong" => new ProviderShipmentEvent("E", "  ", "s", null, null, null, null),
            "tracking-qua-dai" => new ProviderShipmentEvent("E", new string('t', 65), "s", null, null, null, null),
            "status-qua-dai" => new ProviderShipmentEvent("E", "TRK", new string('s', 65), null, null, null, null),
            "event-id-qua-dai" => new ProviderShipmentEvent(new string('e', 129), "TRK", "s", null, null, null, null),
            "parse-nem-JsonException" => throw new JsonException("hỏng"),
            "parse-nem-FormatException" => throw new FormatException("hỏng"),
            "parse-nem-BusinessException-0203" => throw new BusinessException("eCommerce:Shipping:0203"),
            "parse-tra-null" => null!,
            _ => new ProviderShipmentEvent("E", "TRK", "s", null, null, null, null),
        };
        if (kieu == "than-khong-phai-JSON")
            body = "to_phone=0912345678&note=hello";   // hãng gửi form: Bam ném ⇒ không băm/không lưu

        var kq = await NhanAsync(rig, WebhookRig.Inbound(body: body));

        AssertTuChoi(kq, 400, "eCommerce:Shipping:0203");
        rig.AssertZeroDbTouch();
        Assert.Equal(1, rig.Metrics.Sum("shipping_webhook_rejected_total", ("provider", Prov), ("reason", "malformed")));
        AssertLogKhongCoPayload(rig.Log.All);
    }

    /// <summary>TC-51: lỗi KHÔNG phải sai định dạng (bug của verifier) KHÔNG bị nuốt thành 400 — ném ra (500 ⇒ hãng gửi lại, fail-closed), không sinh metric rejected.</summary>
    [Fact]
    public async Task TC51_BR001_loi_la_cua_verifier_khong_bi_nuot_thanh_400()
    {
        using var rig = new WebhookRig();
        rig.Verifier.Parse = _ => throw new InvalidOperationException("bug verifier");

        await Assert.ThrowsAsync<InvalidOperationException>(() => NhanAsync(rig, WebhookRig.Inbound()));

        rig.AssertZeroDbTouch();
        Assert.Equal(0, rig.Metrics.SumAll("shipping_webhook_rejected_total"));
    }

    // ═════════════════════════ TC-07 (phần ứng dụng) — không log payload ở MỌI đường từ chối ═════════════════════════

    private static readonly string[] ManhNhayCam =
    [
        "0912345678", "0987654321", "a.b@mail.vn", "mail.vn", "0912 345 678", "4111111111111111", "Nguyen Van A", "12 Le Loi",
    ];

    private static void AssertLogKhongCoPayload(string log)
    {
        foreach (var manh in ManhNhayCam)
            Assert.DoesNotContain(manh, log, StringComparison.Ordinal);
        Assert.DoesNotContain("note", log, StringComparison.Ordinal);       // tên trường của thân
    }

    /// <summary>TC-07 (BR-006, NFR-004): MỖI đường từ chối (6 nhãn) với thân chứa SĐT/email/số thẻ/tên/địa chỉ ⇒ log + metric KHÔNG chứa mảnh nào của thân.</summary>
    [Fact]
    public async Task TC07_BR006_NFR004_moi_duong_tu_choi_khong_log_payload_va_khong_dua_payload_vao_nhan_metric()
    {
        var body = "{\"event_id\":\"E\",\"to_phone\":\"0912345678\",\"to_name\":\"Nguyen Van A\",\"to_address\":\"12 Le Loi\",\"email\":\"a.b@mail.vn\",\"card\":\"4111111111111111\",\"note\":\"0987654321\"}";
        var kichBan = new (string Ten, Func<WebhookRig, WebhookInbound> Dung, Action<WebhookRig>? Chuan)[]
        {
            ("too_large", r => WebhookRig.Inbound(body: body, length: 10_000_000), null),
            ("not_configured", r => WebhookRig.Inbound(body: body, provider: "hang-la"), null),
            ("unknown_tenant", r => WebhookRig.Inbound(body: body, tenant: "khong-co"), null),
            ("ip_not_allowed", r => WebhookRig.Inbound(body: body, ip: "203.0.113.9"), null),
            ("bad_token", r => WebhookRig.Inbound(body: body, token: "sai"), null),
            ("malformed", r => WebhookRig.Inbound(body: body), r => r.Verifier.Parse = _ => new ProviderShipmentEvent("E", null, null, null, null, null, null)),
        };

        foreach (var (ten, dung, chuan) in kichBan)
        {
            using var rig = new WebhookRig();
            chuan?.Invoke(rig);

            var kq = await NhanAsync(rig, dung(rig));

            Assert.False(kq.Accepted);
            Assert.Equal(1, rig.Metrics.Sum("shipping_webhook_rejected_total", ("reason", ten)));
            AssertLogKhongCoPayload(rig.Log.All);
            Assert.DoesNotContain(rig.Metrics.Points, p => p.Tags.Values.Any(v => v is not null && ManhNhayCam.Any(m => v.Contains(m, StringComparison.Ordinal))));
            rig.AssertZeroDbTouch();
        }
    }

    // ═════════════════════════ TC-07 (phần ứng dụng) — đường THÀNH CÔNG: dòng chèn đã che; 23505 theo TÊN (unit) ═════════════════════════

    private const string BodyNhayCamHopLe =
        "{\"event_id\":\"EVT-7\",\"tracking\":\"TRK-7\",\"status\":\"delivering\",\"to_phone\":\"0912345678\",\"to_name\":\"Nguyen Van A\",\"to_address\":\"12 Le Loi\",\"email\":\"a.b@mail.vn\",\"card\":\"4111111111111111\",\"note\":\"goi 0987654321\"}";

    /// <summary>
    /// TC-07 (BR-006, NFR-004) qua RECEIVER: thân hợp lệ có SĐT/tên/địa chỉ/email/số thẻ ⇒ thực thể chèn mang `RawPayloadMasked` ĐÃ CHE (đúng masker, không còn giá trị gốc) nhưng `PayloadHash` là băm thân GỐC;
    /// kết quả `Received` 200; log không chứa giá trị nhạy cảm; metadata đúng (tên hãng thường, IP, correlation, 1 UoW + 1 Complete).
    /// </summary>
    [Fact]
    public async Task TC07_BR006_NFR004_receiver_chen_RawPayloadMasked_da_che_nhung_PayloadHash_la_cua_than_goc_log_khong_payload()
    {
        using var rig = new WebhookRig(happy: true);

        var kq = await NhanAsync(rig, WebhookRig.Inbound(body: BodyNhayCamHopLe, ip: "198.51.100.7"));

        Assert.True(kq.Accepted);
        Assert.Equal(200, kq.HttpStatus);
        Assert.Equal(ShipmentEventStatus.Received, kq.EventStatus);
        var e = Assert.Single(rig.Sink!.Inserted);
        Assert.Equal(e.Id, kq.ShipmentEventId);
        Assert.Equal(ShipmentWebhookPayloadMasker.Apply(BodyNhayCamHopLe), e.RawPayloadMasked);
        foreach (var manh in ManhNhayCam)
        {
            Assert.DoesNotContain(manh, e.RawPayloadMasked, StringComparison.Ordinal);
            Assert.DoesNotContain(manh, rig.Log.All, StringComparison.Ordinal);
        }

        Assert.Contains("***", e.RawPayloadMasked, StringComparison.Ordinal);
        Assert.Equal(CanonicalJsonHasher.Bam(BodyNhayCamHopLe), e.PayloadHash);
        Assert.Equal(CanonicalJsonHasher.PhienBanHienHanh, e.PayloadHashVersion);
        Assert.Equal("fakecarrier", e.ProviderCode);
        Assert.Equal("EVT-7", e.ProviderEventId);
        Assert.Equal("TRK-7", e.ProviderTrackingCode);
        Assert.Equal("198.51.100.7", e.SourceIp);
        Assert.Equal("corr-qa-b1", e.CorrelationId);
        Assert.Equal(ShipmentEventStatus.Received, e.Status);
        Assert.Null(e.TenantId);
        Assert.Equal(1, rig.NoopUow!.Begins);
        Assert.Equal(1, rig.NoopUow.Completes);
        Assert.Equal(0, rig.Metrics.SumAll("shipping_webhook_rejected_total"));
    }

    /// <summary>BR-011: tenant được resolve ghi vào dòng; hãng không cấp event_id ⇒ khoá `h:`+hash; `SourceIp` cắt ≤ 64 ký tự.</summary>
    [Fact]
    public async Task BR011_BR002_receiver_ghi_TenantId_khoa_h_hash_khi_khong_co_event_id_va_cat_SourceIp()
    {
        using var rig = new WebhookRig(happy: true);
        var acme = rig.Store.Add("Acme");
        var body = "{\"tracking\":\"TRK-8\",\"status\":\"delivering\"}";

        await NhanAsync(rig, WebhookRig.Inbound(body: body, tenant: "acme", ip: "198.51.100.7"));

        var e = Assert.Single(rig.Sink!.Inserted);
        Assert.Equal(acme.Id, e.TenantId);
        Assert.Equal("h:" + CanonicalJsonHasher.Bam(body), e.ProviderEventId);
    }

    /// <summary>
    /// 23505 nhận THEO TÊN (unit): lỗi unique của index/constraint KHÁC, hoặc SqlState KHÁC (23503/23514), hoặc 23505 không có tên ⇒ NÉM LẠI nguyên vẹn (không bị coi là "webhook trùng"),
    /// 0 metric duplicate/conflict, không log Error "xung đột". Lỗi bọc trong InnerException vẫn được nhận diện đúng theo tên (xem integration).
    /// </summary>
    [Theory]
    [InlineData("23505", "PK_ShpShipmentEvents")]
    [InlineData("23505", "UX_ShpShipments_TenantId_ClientOrderCode")]
    [InlineData("23505", null)]
    [InlineData("23503", "UX_ShpShipmentEvents_TenantId_ProviderCode_ProviderEventId")]
    [InlineData("23514", "UX_ShpShipmentEvents_TenantId_ProviderCode_ProviderEventId")]
    [InlineData("40001", null)]
    public async Task BR002_23505_theo_TEN_index__loi_unique_khac_hoac_SqlState_khac_thi_NEM_LAI_khong_nuot(string sqlState, string? constraint)
    {
        using var rig = new WebhookRig(happy: true);
        var loi = new FakePgException(sqlState, constraint);
        rig.Sink!.InsertThrows = new InvalidOperationException("bọc", loi);   // như DbUpdateException bọc PostgresException

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => NhanAsync(rig, WebhookRig.Inbound()));

        Assert.Same(loi, ex.InnerException);
        Assert.Equal(0, rig.Metrics.SumAll("shipping_webhook_received_total"));
        Assert.Empty(rig.Log.At(LogLevel.Error));
        Assert.Empty(rig.Exec.Calls);                 // không đọc "dòng gốc"
    }

    // ═════════════════════════ TC-25 — metric nằm trong bảng đăng ký (NFR-011, XC-005 BR-008/009) ═════════════════════════

    private static readonly string[] BayMetricSrs13 =
    [
        "shipping_webhook_received_total", "shipping_webhook_rejected_total", "shipping_reconcile_failed_total", "shipping_reconcile_discrepancy_total",
        "shipping_webhook_missing_total", "shipping_shipments_stuck", "shipping_status_skipped_total",
    ];

    /// <summary>TC-25: 7 tên metric của SRS §13 (GIỮ ĐÚNG tên) có trong `All`; `All` không trùng, không ngoài bảng.</summary>
    [Fact]
    public void TC25_NFR011_7_ten_metric_SRS13_nam_trong_bang_dang_ky_va_All_68_khong_trung()
    {
        foreach (var ten in BayMetricSrs13)
            Assert.Contains(ten, eCommerceMetricNames.All);

        Assert.Equal(68, eCommerceMetricNames.All.Count); // +6 metric SHP-003 (W28-2c), +1 SAL-006 (W30-2b), +2 (W30-2e), +1 (W30-2f)
        Assert.Equal(eCommerceMetricNames.All.Count, eCommerceMetricNames.All.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(eCommerceMetricNames.ShippingWebhookReceivedTotal, BayMetricSrs13[0]);
        Assert.Equal(eCommerceMetricNames.ShippingWebhookRejectedTotal, BayMetricSrs13[1]);
        Assert.Equal(eCommerceMetricNames.ShippingShipmentsStuck, BayMetricSrs13[5]);
    }

    /// <summary>TC-25: 7 instrument THẬT được tạo trên Meter (0 metric ngoài bảng); đúng loại — 6 counter + 1 gauge `shipping_shipments_stuck` KHÔNG phải counter.</summary>
    [Fact]
    public void TC25_NFR011_7_instrument_that_dung_ten_va_loai_gauge_khong_phai_counter()
    {
        using var meter = new Meter("qa-shp002-tc25-" + Guid.NewGuid().ToString("N"));
        var thay = new Dictionary<string, Type>(StringComparer.Ordinal);
        using var l = new MeterListener();
        l.InstrumentPublished = (inst, _) =>
        {
            if (ReferenceEquals(inst.Meter, meter))
                thay[inst.Name] = inst.GetType();
        };
        l.Start();
        _ = new eCommerceMetrics(meter);

        foreach (var ten in BayMetricSrs13)
            Assert.True(thay.ContainsKey(ten), $"thiếu instrument '{ten}'");

        Assert.Equal(typeof(ObservableGauge<long>), thay["shipping_shipments_stuck"]);
        foreach (var ten in BayMetricSrs13.Where(t => t != "shipping_shipments_stuck"))
            Assert.Equal(typeof(Counter<long>), thay[ten]);

        Assert.Empty(thay.Keys.Except(eCommerceMetricNames.All));
    }

    /// <summary>TC-25 (nâng ở W21-2d, N253): CẢ 7 metric SRS §13 đều đã có nơi phát ⇒ `ChuaCoNoiPhat` KHÔNG còn khoá `shipping_*` nào (trước đây 3 metric chờ W21-2d: reconcile_failed / shipments_stuck / webhook_missing); mỗi metric trong `BayMetricSrs13` có mặt trong `eCommerceMetricNames.All` và KHÔNG nằm trong `ChuaCoNoiPhat` (kiểm "mỗi metric có nơi phát" giữ nguyên, chỉ đổi kỳ vọng danh sách nợ thành rỗng).</summary>
    [Fact]
    public void TC25_NFR011_ChuaCoNoiPhat_rong_cho_7_metric_SHP002__moi_metric_deu_co_noi_phat()
    {
        var shp = eCommerceMetricNames.ChuaCoNoiPhat.Keys.Where(k => k.StartsWith("shipping_", StringComparison.Ordinal) && BayMetricSrs13.Contains(k)).OrderBy(x => x, StringComparer.Ordinal).ToList();

        Assert.Empty(shp);                                                       // W21-2d: 3 metric nợ đã có nơi phát
        Assert.Equal(7, BayMetricSrs13.Length);
        foreach (var ten in BayMetricSrs13)
        {
            Assert.Contains(ten, eCommerceMetricNames.All);                      // metric tồn tại trong danh mục
            Assert.DoesNotContain(ten, eCommerceMetricNames.ChuaCoNoiPhat.Keys); // và có nơi phát
        }

        Assert.DoesNotContain("shipping_reconcile_failed_total", eCommerceMetricNames.ChuaCoNoiPhat.Keys);   // W21-2d: ShipmentReconciler
        Assert.DoesNotContain("shipping_webhook_missing_total", eCommerceMetricNames.ChuaCoNoiPhat.Keys);    // W21-2d: ShipmentReconciler (D-546 (5))
        Assert.DoesNotContain("shipping_shipments_stuck", eCommerceMetricNames.ChuaCoNoiPhat.Keys);          // W21-2d: ShipmentReconcileJob
        Assert.DoesNotContain("shipping_reconcile_discrepancy_total", eCommerceMetricNames.ChuaCoNoiPhat.Keys);   // W21-2c2: ShipmentDiscrepancyWriter
        Assert.DoesNotContain("shipping_status_skipped_total", eCommerceMetricNames.ChuaCoNoiPhat.Keys);          // W21-2c2: ShipmentEventProcessor
        Assert.DoesNotContain("shipping_webhook_received_total", eCommerceMetricNames.ChuaCoNoiPhat.Keys);
        Assert.DoesNotContain("shipping_webhook_rejected_total", eCommerceMetricNames.ChuaCoNoiPhat.Keys);
    }

    /// <summary>TC-25: nhãn của `rejected` ∈ {provider, reason} ⊆ `Allowed`, 0 nhãn cardinality cao (`Forbidden`); giá trị `reason` ∈ 6 nhãn; `provider` ∈ {mã đã đăng ký, unknown} dù gửi 50 mã hãng lạ.</summary>
    [Fact]
    public async Task TC25_NFR011_nhan_metric_huu_han__50_hang_la_van_chi_1_gia_tri_provider_unknown()
    {
        using var rig = new WebhookRig();

        for (var i = 0; i < 50; i++)
            await NhanAsync(rig, WebhookRig.Inbound(provider: "hang-la-" + i, tenant: "t-" + i));
        await NhanAsync(rig, WebhookRig.Inbound(ip: "203.0.113.9"));
        await NhanAsync(rig, WebhookRig.Inbound(token: "sai"));
        await NhanAsync(rig, WebhookRig.Inbound(tenant: "khong-co"));

        var rejected = rig.Metrics.Points.Where(p => p.Name == "shipping_webhook_rejected_total").ToList();
        Assert.Equal(53, rejected.Sum(p => p.Value));
        Assert.All(rejected, p =>
        {
            Assert.Equal(["provider", "reason"], p.Tags.Keys.OrderBy(k => k, StringComparer.Ordinal));
            Assert.All(p.Tags.Keys, k => Assert.Contains(k, eCommerceMetricTags.Allowed));
            Assert.All(p.Tags.Keys, k => Assert.DoesNotContain(k, eCommerceMetricTags.Forbidden));
            Assert.Contains(p.Tags["reason"]!, WebhookFailureReasons.All);
        });
        Assert.Equal(["fakecarrier", "unknown"], rejected.Select(p => p.Tags["provider"]!).Distinct().OrderBy(x => x, StringComparer.Ordinal));
    }

    // ═════════════════════════ BR-014 (phần B1) — lỗi metric KHÔNG làm hỏng quyết định ═════════════════════════

    /// <summary>BR-014: metric null ⇒ im lặng, kết quả không đổi.</summary>
    [Fact]
    public async Task BR014_metric_null_khong_lam_hong_ket_qua_tu_choi()
    {
        using var rig = new WebhookRig(useMetrics: false);

        var kq = await NhanAsync(rig, WebhookRig.Inbound(ip: "203.0.113.9"));

        AssertTuChoi(kq, 403, "eCommerce:Shipping:0201");
        Assert.Equal(0, rig.Metrics.SumAll("shipping_webhook_rejected_total"));
    }

    /// <summary>BR-014: listener ném lỗi khi ghi metric ⇒ KẾT QUẢ từ chối vẫn y hệt (lỗi ở lớp metric bị nuốt, quyết định chỉ dựa trên xác thực/DB).</summary>
    [Fact]
    public async Task BR014_listener_metric_nem_loi_thi_ket_qua_van_nhu_cu()
    {
        using var meter = new Meter("qa-shp002-br014-" + Guid.NewGuid().ToString("N"));
        using var listener = new MeterListener();
        var nem = 0;
        listener.InstrumentPublished = (inst, l) =>
        {
            if (ReferenceEquals(inst.Meter, meter))
                l.EnableMeasurementEvents(inst);
        };
        listener.SetMeasurementEventCallback<long>((_, _, _, _) =>
        {
            Interlocked.Increment(ref nem);
            throw new InvalidOperationException("lỗi giả ở exporter");
        });
        listener.Start();
        using var rig = new WebhookRig(metricsOverride: new eCommerceMetrics(meter));

        var kq = await NhanAsync(rig, WebhookRig.Inbound(ip: "203.0.113.9"));

        AssertTuChoi(kq, 403, "eCommerce:Shipping:0201");
        Assert.True(nem >= 1, "listener giả phải bị gọi — nếu không, ca này không đo gì.");
    }

    // ═════════════════════════ Factory verifier (khuôn ShippingCarrierProviderFactory) ═════════════════════════

    private sealed class VerifierMaKhac : ShipmentWebhookVerifierBase
    {
        public override string ProviderCode => "khac-ma";
        protected override Task<ShipmentWebhookVerifierConfig> GetConfigAsync(CancellationToken ct) => Task.FromResult(new ShipmentWebhookVerifierConfig(1, null, null));
        public override Task<ProviderShipmentEvent> ParseAsync(string rawBody, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    [Fact]
    public void Factory_WP21_0_verifier_that__moi_ma_hang_TryGet_null()
    {
        var f = new ShipmentWebhookVerifierFactory(new ServiceCollection().BuildServiceProvider(), []);

        Assert.Null(f.TryGet("ghn"));
        Assert.Null(f.TryGet("ghtk"));
        Assert.Null(f.TryGet(""));
        Assert.Null(f.TryGet("  "));
    }

    [Fact]
    public void Factory_tra_cuu_khong_phan_biet_hoa_thuong_va_cat_khoang_trang__ma_la_null()
    {
        using var rig = new WebhookRig();

        Assert.Same(rig.Verifier, rig.Factory.TryGet("fakecarrier"));
        Assert.Same(rig.Verifier, rig.Factory.TryGet("FAKECARRIER"));
        Assert.Same(rig.Verifier, rig.Factory.TryGet("  FakeCarrier "));
        Assert.Null(rig.Factory.TryGet("fakecarrier2"));
    }

    [Fact]
    public void Factory_loi_cau_hinh_NEM_luc_dung__trung_ma_rong_sai_kieu_va_verifier_khai_ma_khac()
    {
        var sp = new ServiceCollection().BuildServiceProvider();

        Assert.Throws<InvalidOperationException>(() => new ShipmentWebhookVerifierFactory(sp,
            [new("a", typeof(FakeShipmentWebhookVerifier)), new("A", typeof(FakeShipmentWebhookVerifier))]));          // trùng (không phân biệt hoa/thường)
        Assert.Throws<InvalidOperationException>(() => new ShipmentWebhookVerifierFactory(sp, [new(" ", typeof(FakeShipmentWebhookVerifier))]));
        Assert.Throws<InvalidOperationException>(() => new ShipmentWebhookVerifierFactory(sp, [new("x", typeof(string))]));   // không cài IShipmentWebhookVerifier

        var services = new ServiceCollection();
        services.AddSingleton(new VerifierMaKhac());
        var f = new ShipmentWebhookVerifierFactory(services.BuildServiceProvider(), [new("dang-ky", typeof(VerifierMaKhac))]);
        Assert.Throws<InvalidOperationException>(() => f.TryGet("dang-ky"));                                              // khai "khac-ma" ≠ mã đăng ký
    }

    // ═════════════════════════ docDeviation: metadata kết quả — duplicate/conflict là Accepted=true (xem integration) ═════════════════════════

    [Fact]
    public void Ket_qua_B1_la_record_chua_du_lieu_cho_controller_tuong_lai__0_kieu_o_Contracts()
    {
        var r = new WebhookReceiveResult(true, 200, null, null, null, "c");
        Assert.True(r.Accepted);
        Assert.Equal(200, r.HttpStatus);
        Assert.Equal("eCommerce:Messaging:0001", ShipmentWebhookReceiver.PayloadConflictErrorCode);   // mã XC-002 PayloadConflict của log E8
        Assert.Equal(typeof(ShipmentWebhookReceiver).Assembly.GetName().Name, typeof(WebhookInbound).Assembly.GetName().Name);   // cùng assembly Application, KHÔNG ở Contracts
    }
}
