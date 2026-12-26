using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using System.Text;
using eCommerce.Kernel.Observability;
using eCommerce.Messaging.Idempotency;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Carriers;
using eCommerce.ShippingHub.Shipments;
using eCommerce.ShippingHub.Webhooks;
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

/// <summary>
/// `SHP-002` lát `W21-2d` (phiên `N253`, vai `qa`, lượt 1) — <b>B3 đối soát (<c>ShipmentReconciler</c>, <c>ShipmentReconcileJob</c>) + job nhặt lại (<c>ShipmentEventRetryJob</c>) trên hạ tầng THẬT</b>
/// (Host ABP + PostgreSQL 17 + Redis 7 của Testcontainers qua `LoyaltyHostFixture`; DB sinh bằng `DbMigrator`). Reconciler, mapper, writer, repo, UoW, `IIdempotencyGuard`, khoá Redis, outbox đều THẬT;
/// chỉ GIẢ: (i) <c>IShippingCarrierStatusReader</c>/factory (hãng thật chưa có reader — Q1), (ii) <c>ISettingProvider</c> (đặt MaxReconcileAttempts/batch/ngưỡng cho từng ca), (iii) <c>IClock</c> (nhịp tiến từng phút),
/// (iv) khoá bọc (ép "bận" theo tên), (v) hook repo (dựng ca đua `xmin`/23505). Mỗi ca dùng mã hãng NGẪU NHIÊN ⇒ không đụng ca khác.
/// Phủ: TC-05, 08, 19, 20, 21, 30, 33, 38, 40, 42, 50, 53 (e) + D-546 (1)(4)(5)(6) + NotSupported/NotEligible/CarrierFailed/S20.
/// </summary>
[Collection("loyalty-host")]
public class ShippingHubW212dHostTests(LoyaltyHostFixture ha)
{
    private const string Err0113 = "eCommerce:Shipping:0113";
    private const string Err0204 = "eCommerce:Shipping:0204";
    private const string Err0205 = "eCommerce:Shipping:0205";
    private const string Err0210 = "eCommerce:Shipping:0210";
    private static readonly Guid TenantA = Guid.Parse("a2a2a2a2-0000-4000-8000-0000000000a2");
    private static readonly Guid TenantB = Guid.Parse("b2b2b2b2-0000-4000-8000-0000000000b2");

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

    private sealed class DoMetric : IDisposable
    {
        private readonly Meter _meter = new("qa-shp002-d-" + Guid.NewGuid().ToString("N"));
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

        public long SumTen(string chua) => Points.Where(p => p.Name.Contains(chua, StringComparison.Ordinal)).Sum(p => p.Value);

        /// <summary>Đọc gauge quan sát được (ObservableGauge) ngay lúc này.</summary>
        public long? DocGauge(string name)
        {
            long? kq = null;
            _l.SetMeasurementEventCallback<long>((i, v, tags, _) =>
            {
                if (i.Name == name)
                    kq = v;
                var d = new Dictionary<string, string?>();
                foreach (var t in tags)
                    d[t.Key] = t.Value?.ToString();
                Points.Enqueue((i.Name, v, d));
            });
            _l.RecordObservableInstruments();
            return kq;
        }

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

        /// <summary>Công tắc "Redis mất kết nối" (D-549, TC-40): khoá có tên thoả vị từ này ⇒ NÉM như StackExchange.Redis khi mất kết nối (khác "khoá bận ⇒ null"). Mặc định tắt.</summary>
        public Func<string, bool> MatKetNoi { get; set; } = _ => false;

        public Task<IAbpDistributedLockHandle?> TryAcquireAsync(string name, TimeSpan timeout = default, CancellationToken cancellationToken = default)
        {
            DaXin.Enqueue(name);
            if (MatKetNoi(name))
                throw new StackExchange.Redis.RedisConnectionException(StackExchange.Redis.ConnectionFailureType.UnableToConnect, "qa: Redis mat ket noi (tiem loi D-549)");
            return ban(name) ? Task.FromResult<IAbpDistributedLockHandle?>(null) : inner.TryAcquireAsync(name, timeout, cancellationToken);
        }
    }

    /// <summary>Verifier giả KẾ THỪA lớp cơ sở thật (IP/token/kích thước là mã thật); cấu hình cố định, không đọc Setting — dùng cho receiver B1 ở ca TC-40 (Redis mất kết nối).</summary>
    private sealed class VerifierQa(string prov) : ShipmentWebhookVerifierBase
    {
        public const string Token = "tok-qa-w214-tc40";
        public const string Ip = "198.51.100.7";

        public override string ProviderCode => prov;

        protected override Task<ShipmentWebhookVerifierConfig> GetConfigAsync(CancellationToken ct)
            => Task.FromResult(new ShipmentWebhookVerifierConfig(65536, "198.51.100.0/24", Token));

        public override Task<ProviderShipmentEvent> ParseAsync(string rawBody, CancellationToken cancellationToken = default)
        {
            using var doc = System.Text.Json.JsonDocument.Parse(rawBody);
            var r = doc.RootElement;
            string? S(string n) => r.TryGetProperty(n, out var x) && x.ValueKind == System.Text.Json.JsonValueKind.String ? x.GetString() : null;
            return Task.FromResult(new ProviderShipmentEvent(S("event_id"), S("tracking"), S("status"), DateTime.UtcNow.AddSeconds(-10), null, null, null));
        }
    }

    private sealed class TenantMot(Guid id) : IWebhookTenantResolver
    {
        public Task<WebhookTenantResolution> ResolveAsync(string tenantCode, CancellationToken cancellationToken = default) => Task.FromResult(WebhookTenantResolution.Tenant(id));
    }

    private sealed class DocGia(string prov, Func<string, CarrierShipmentStatusResult?> tra) : IShippingCarrierStatusReader
    {
        public string ProviderCode => prov;
        public ConcurrentQueue<string> DaGoi { get; } = new();

        public Task<CarrierShipmentStatusResult> GetStatusAsync(string providerTrackingCode, CancellationToken ct = default)
        {
            DaGoi.Enqueue(providerTrackingCode);
            return Task.FromResult(tra(providerTrackingCode)!);
        }
    }

    private sealed class FactoryGia(Dictionary<string, IShippingCarrierStatusReader> readers) : IShippingCarrierProviderFactory
    {
        public IShippingCarrierProvider Get(string providerCode) => throw new NotSupportedException();
        public bool IsSupported(string providerCode) => readers.ContainsKey(providerCode);
        public IShippingCarrierLookup? TryGetLookup(string providerCode) => null;
        public IShippingCarrierStatusReader? TryGetStatusReader(string providerCode) => readers.GetValueOrDefault(providerCode);
    }

    private sealed class GuardNem(IIdempotencyGuard inner, string dauHieu) : IIdempotencyGuard
    {
        public Task<IdempotencyOutcome> ThucThiAsync(IdempotencyKey key, string? payloadJson, Func<CancellationToken, Task<string?>> xuLy, CancellationToken cancellationToken = default)
            => key.ToString()!.Contains(dauHieu, StringComparison.Ordinal)
                ? throw new InvalidOperationException("guard nổ (qa)")
                : inner.ThucThiAsync(key, payloadJson, xuLy, cancellationToken);
    }

    private sealed class Rig : IDisposable
    {
        public IServiceScope Scope { get; init; } = default!;
        public DoLoi Log { get; } = new();
        public DoMetric Metric { get; } = new();
        public CaiDat Settings { get; } = new();
        public DongHo Clock { get; set; } = default!;
        public KhoaGia Lock { get; set; } = default!;
        public Dictionary<string, IShippingCarrierStatusReader> Readers { get; } = new();
        public ICurrentTenant Tenant { get; set; } = default!;
        public ShipmentReconciler Reconciler { get; set; } = default!;
        public ShipmentReconcileJob Job { get; set; } = default!;
        public ShipmentEventRetryJob Retry { get; set; } = default!;

        public DocGia Doc(string prov, Func<string, CarrierShipmentStatusResult?> tra)
        {
            var r = new DocGia(prov, tra);
            Readers[prov] = r;
            return r;
        }

        public void Dispose()
        {
            Metric.Dispose();
            Scope.Dispose();
        }
    }

    private Rig Dung(
        Func<IRepository<ShipmentEvent, Guid>, IRepository<ShipmentEvent, Guid>>? boEvents = null,
        Func<IRepository<ShipmentDiscrepancy, Guid>, IRepository<ShipmentDiscrepancy, Guid>>? boLech = null,
        Func<string, bool>? khoaBan = null,
        Func<IIdempotencyGuard, IIdempotencyGuard>? boGuard = null)
    {
        var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        var rig = new Rig { Scope = scope };
        rig.Tenant = sp.GetRequiredService<ICurrentTenant>();
        rig.Clock = new DongHo(sp.GetRequiredService<IOptions<AbpClockOptions>>(), sp.GetRequiredService<ICurrentTimezoneProvider>(), sp.GetRequiredService<ITimezoneProvider>());
        rig.Lock = new KhoaGia(sp.GetRequiredService<IAbpDistributedLock>(), khoaBan ?? (_ => false));

        var exec = sp.GetRequiredService<IAsyncQueryableExecuter>();
        var uow = sp.GetRequiredService<IUnitOfWorkManager>();
        var events = sp.GetRequiredService<IRepository<ShipmentEvent, Guid>>();
        var discRepo = sp.GetRequiredService<IRepository<ShipmentDiscrepancy, Guid>>();
        if (boLech is not null)
            discRepo = boLech(discRepo);
        var guard = sp.GetRequiredService<IIdempotencyGuard>();
        if (boGuard is not null)
            guard = boGuard(guard);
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

        rig.Job = new ShipmentReconcileJob(
            shipments, rig.Reconciler, writer, rig.Lock, guard, bus, uow, rig.Tenant, sp.GetRequiredService<IDataFilter>(), exec,
            rig.Settings, rig.Clock, guid, new LogGom<ShipmentReconcileJob>(rig.Log), rig.Metric.Metrics);

        var processor = new ShipmentEventProcessor(
            events, shipments, exec, uow, rig.Lock, guard, mapper, writer,
            sp.GetRequiredService<IShipmentWebhookVerifierFactory>(), bus, guid, rig.Clock, rig.Settings,
            new LogGom<ShipmentEventProcessor>(rig.Log), rig.Metric.Metrics);
        rig.Retry = new ShipmentEventRetryJob(
            events, processor, rig.Lock, uow, rig.Tenant, sp.GetRequiredService<IDataFilter>(), exec,
            rig.Settings, rig.Clock, new LogGom<ShipmentEventRetryJob>(rig.Log), rig.Metric.Metrics);
        return rig;
    }

    // ═════════════════════════ gieo / đọc dữ liệu ═════════════════════════

    private sealed record Ctx(string Prov, Guid? Tenant, Guid OrderId, Guid ShipmentId, string? Tracking);

    private static string MaHang() => "q" + Guid.NewGuid().ToString("N")[..10];

    private static string RunId() => "run-" + Guid.NewGuid().ToString("N")[..10];

    private async Task ExecAsync(string sql, params object?[] tham)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        foreach (var t in tham)
            cmd.Parameters.AddWithValue(t ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task<long> DemAsync(string sql, params object[] tham)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        foreach (var t in tham)
            cmd.Parameters.AddWithValue(t);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    /// <param name="tracking">"auto" ⇒ sinh mã; null ⇒ chưa có mã hãng (Draft/SubmitFailed).</param>
    private async Task<Ctx> VanDonAsync(
        ShipmentStatus status, Guid? tenant = null, string? prov = null, ShipmentStatus? dangCho = null, string? tracking = "auto", int daDem = 0,
        DateTime? sla = null, DateTime? lastRecon = null, DateTime? moc = null, DateTime? taoLuc = null, decimal cod = 250000m, string codTien = "VND", Guid? orderId = null)
    {
        var maHang = tracking == "auto" ? "TRK-" + Guid.NewGuid().ToString("N")[..12] : tracking;
        var c = new Ctx(prov ?? MaHang(), tenant, orderId ?? Guid.NewGuid(), Guid.NewGuid(), maHang);
        var laCuoi = status is ShipmentStatus.Delivered or ShipmentStatus.Returned;
        var chuaCoHang = status is ShipmentStatus.Draft or ShipmentStatus.Submitting or ShipmentStatus.SubmitFailed;
        var nguon = laCuoi ? ShipmentStatusSource.Reconciliation : status is ShipmentStatus.Created or ShipmentStatus.Cancelled || chuaCoHang ? ShipmentStatusSource.Command : ShipmentStatusSource.Webhook;
        await ExecAsync("""
            insert into "ShpShipments"
              ("Id","TenantId","OrderId","Generation","ProviderCode","ClientOrderCode","ProviderTrackingCode","Status","StatusSource","ConfirmedAtUtc","ReconcileAttemptCount",
               "CodAmount","CodCurrency","ShippingFee","ShippingFeeCurrency","SubmitAttemptCount","CreatedAtUtc","LastProviderEventAtUtc","PendingConfirmStatus","SlaDueAtUtc","LastReconciledAtUtc")
            values ($1,$2::uuid,$3,1,$4,$5,$6,$7,$8,$9::timestamptz,$10,$11,$12,$13::numeric,$14,$15,$16::timestamptz,$17::timestamptz,$18::int,$19::timestamptz,$20::timestamptz)
            """,
            c.ShipmentId, tenant, c.OrderId, c.Prov, "C-" + c.ShipmentId.ToString("N"), c.Tracking, (int)status, (int)nguon,
            laCuoi ? DateTime.UtcNow.AddHours(-1) : null, daDem, cod, codTien,
            chuaCoHang ? null : 25000m, chuaCoHang ? null : "VND", status == ShipmentStatus.Draft ? 0 : 1, taoLuc ?? DateTime.UtcNow.AddHours(-2), moc,
            dangCho is null ? null : (int)dangCho.Value, sla, lastRecon);
        return c;
    }

    /// <param name="xacNhan">D-550: cờ <c>IsConfirmedByCarrier</c> của dòng (true kèm người duyệt/ngày duyệt như ctor).</param>
    private Task MappingAsync(string prov, string code, ShipmentStatus dich, bool xacNhan = false)
        => ExecAsync("""
            insert into "ShpCarrierStatusMappings"
              ("Id","TenantId","ProviderCode","ProviderStatusCode","InternalStatus","IsConfirmedByCarrier","Note","EffectiveFrom","EffectiveTo","ApprovedBy","ApprovedAtUtc")
            values ($1,null,$2,$3,$4,$5,null,$6,null,$7,$8::timestamptz)
            """,
            Guid.NewGuid(), prov, code, (int)dich, xacNhan, new DateOnly(2020, 1, 1), xacNhan ? Guid.NewGuid() : null, xacNhan ? DateTime.UtcNow : null);

    /// <param name="xacNhanKetThuc">D-550 C1: cờ <c>IsConfirmedByCarrier</c> của HAI dòng đích kết thúc (<c>delivered</c>/<c>returned</c>); mặc định <c>false</c> (mã chưa được duyệt) — ca kỳ vọng đối soát XÁC NHẬN Delivered/Returned phải truyền <c>true</c> ở phần dựng dữ liệu.</param>
    private async Task BoMappingAsync(string prov, bool xacNhanKetThuc = false)
    {
        foreach (var (ma, dich) in new (string, ShipmentStatus)[]
                 {
                     ("picked", ShipmentStatus.PickedUp), ("transit", ShipmentStatus.InTransit), ("out", ShipmentStatus.OutForDelivery), ("failed", ShipmentStatus.DeliveryFailed),
                     ("redeliver", ShipmentStatus.Redelivery), ("returning", ShipmentStatus.Returning), ("delivered", ShipmentStatus.Delivered), ("returned", ShipmentStatus.Returned),
                     ("cancel", ShipmentStatus.Cancelled),
                 })
            await MappingAsync(prov, ma, dich, xacNhan: xacNhanKetThuc && dich is ShipmentStatus.Delivered or ShipmentStatus.Returned);
    }

    private async Task<Guid> SuKienAsync(Ctx c, string maTho, DateTime nhanLuc, string? eventId = null, string? tracking = null)
    {
        using var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        var cur = sp.GetRequiredService<ICurrentTenant>();
        var raw = "{\"event_id\":\"" + (eventId ?? "x") + "\",\"status\":\"" + maTho + "\"}";
        var ev = new ShipmentEvent(
            Guid.NewGuid(), c.Tenant, c.Prov, eventId ?? "EVT-" + Guid.NewGuid().ToString("N"), tracking ?? c.Tracking, maTho,
            nhanLuc.AddSeconds(-5), nhanLuc, CanonicalJsonHasher.Bam(raw), CanonicalJsonHasher.PhienBanHienHanh, raw, "198.51.100.7", null);
        using (cur.Change(c.Tenant))
        {
            using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
            await sp.GetRequiredService<IRepository<ShipmentEvent, Guid>>().InsertAsync(ev, autoSave: true);
            await uow.CompleteAsync();
        }

        return ev.Id;
    }

    private sealed record VD(int Status, int Nguon, int? Cho, DateTime? XacNhan, DateTime? Moc, string? MaThoHang, int Dem, DateTime? LastRecon, string? LyDo);

    private async Task<VD> DocVanDonAsync(Guid id)
    {
        await using var cmd = ha.Nguon.CreateCommand("""select "Status","StatusSource","PendingConfirmStatus","ConfirmedAtUtc","LastProviderEventAtUtc","ProviderStatusCode","ReconcileAttemptCount","LastReconciledAtUtc","FailureReason" from "ShpShipments" where "Id" = $1""");
        cmd.Parameters.AddWithValue(id);
        await using var r = await cmd.ExecuteReaderAsync();
        Assert.True(await r.ReadAsync());
        return new VD(r.GetInt32(0), r.GetInt32(1), r.IsDBNull(2) ? null : r.GetInt32(2), r.IsDBNull(3) ? null : r.GetDateTime(3), r.IsDBNull(4) ? null : r.GetDateTime(4), r.IsDBNull(5) ? null : r.GetString(5), r.GetInt32(6), r.IsDBNull(7) ? null : r.GetDateTime(7), r.IsDBNull(8) ? null : r.GetString(8));
    }

    private sealed record ED(int Status, string? FailureCode, int? Mapped, string? SourceIp, string PayloadHash, string Raw, string EventId, string? Tracking);

    private async Task<List<ED>> DocDongDoiSoatAsync(Guid shipmentId, string? runId = null)
    {
        var kq = new List<ED>();
        var like = runId is null ? "reconcile:%:" + shipmentId.ToString("N") : ShipmentEventKeys.Reconcile(runId, shipmentId);
        await using var cmd = ha.Nguon.CreateCommand("""select "Status","FailureCode","MappedStatus","SourceIp","PayloadHash","RawPayloadMasked","ProviderEventId","ProviderTrackingCode" from "ShpShipmentEvents" where "ProviderEventId" like $1""");
        cmd.Parameters.AddWithValue(like);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            kq.Add(new ED(r.GetInt32(0), r.IsDBNull(1) ? null : r.GetString(1), r.IsDBNull(2) ? null : r.GetInt32(2), r.IsDBNull(3) ? null : r.GetString(3), r.GetString(4), r.GetString(5), r.GetString(6), r.IsDBNull(7) ? null : r.GetString(7)));
        return kq;
    }

    private sealed record LD(int Kind, int Expected, int? Actual, string RunId, DateTime LastSeen, DateTime? Resolved, decimal? ExpAmount, decimal? ActAmount, string? Currency, string? ActCurrency);

    private async Task<List<LD>> DocLechAsync(Guid shipmentId)
    {
        var kq = new List<LD>();
        await using var cmd = ha.Nguon.CreateCommand("""select "Kind","ExpectedStatus","ActualStatus","RunId","LastSeenAtUtc","ResolvedAtUtc","ExpectedAmount","ActualAmount","Currency","ActualCurrency" from "ShpDiscrepancies" where "ShipmentId" = $1 order by "DetectedAtUtc","Kind" """);
        cmd.Parameters.AddWithValue(shipmentId);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            kq.Add(new LD(r.GetInt32(0), r.GetInt32(1), r.IsDBNull(2) ? null : r.GetInt32(2), r.GetString(3), r.GetDateTime(4), r.IsDBNull(5) ? null : r.GetDateTime(5),
                r.IsDBNull(6) ? null : r.GetDecimal(6), r.IsDBNull(7) ? null : r.GetDecimal(7), r.IsDBNull(8) ? null : r.GetString(8), r.IsDBNull(9) ? null : r.GetString(9)));
        return kq;
    }

    private Task<long> DemOutboxAsync(string tenEto, Guid shipmentId)
        => DemAsync("""select count(*) from "AbpEventOutbox" where "EventName" ilike $1 and convert_from("EventData", 'UTF8') ilike $2""", "%" + tenEto + "%", "%" + shipmentId + "%");

    private Task ChenLechAsync(Guid? tenant, Guid shipmentId, string runId, ShipmentDiscrepancyKind kind, ShipmentStatus expected, DateTime lastSeen, ShipmentStatus? actual = null)
        => ExecAsync("""
            insert into "ShpDiscrepancies"
              ("Id","TenantId","ShipmentId","RunId","Kind","ExpectedStatus","ActualStatus","ExpectedAmount","ActualAmount","Currency","ActualCurrency","DetectedAtUtc","LastSeenAtUtc","ResolvedAtUtc","ResolutionNote")
            values ($1,$2::uuid,$3,$4,$5,$6,$8::int,null,null,null,null,$7,$7,null,null)
            """,
            Guid.NewGuid(), tenant, shipmentId, runId, (int)kind, (int)expected, lastSeen, actual is null ? null : (int)actual.Value);

    private async Task<(ReconcileResultDto? Dto, Exception? Err)> DoiSoatAsync(Rig rig, Ctx c, string? runId = null)
    {
        using (rig.Tenant.Change(c.Tenant))
        {
            try
            {
                return (await rig.Reconciler.ReconcileAsync(c.ShipmentId, runId ?? RunId()), null);
            }
            catch (Exception ex)
            {
                return (null, ex);
            }
        }
    }

    /// <summary>DB dùng chung với ca khác ⇒ `ChayAsync` trả số nhóm lỗi CỦA CẢ DB; chỉ khẳng định KHÔNG có lỗi nhóm của chính hãng ca này.</summary>
    private static void KhongLoiNhom(Rig rig, string prov)
        => Assert.DoesNotContain(rig.Log.At(LogLevel.Error), t => t.Contains(prov, StringComparison.Ordinal));

    private static CarrierShipmentStatusResult Tt(string ma, DateTime? luc = null, decimal? cod = null, string? tien = null, string? lyDo = null)
        => CarrierShipmentStatusResult.Status(ma, luc, cod, tien, lyDo);

    // ═════════════════════════ ShipmentReconciler — thành công ═════════════════════════

    /// <summary>TC-05 (BR-004, BR-005, D-546 (4)): webhook `Delivered` đang chờ + hãng trả `Delivered` ⇒ `Applied`: `Status = Delivered`, `StatusSource = Reconciliation`, `ConfirmedAtUtc ≠ null`, `ShipmentDeliveredEto` CÓ; 0 `webhook_missing`; dòng sổ `reconcile:` Applied với `SourceIp` NULL + JSON có `hasCarrierReason`, không mã vận đơn.</summary>
    [Fact]
    public async Task TC05_BR004_cho_Delivered_hang_Delivered__Applied_Delivered_Reconciliation_ConfirmedAt_ETO_Delivered_0_webhook_missing_dong_so_SourceIp_NULL()
    {
        var c = await VanDonAsync(ShipmentStatus.OutForDelivery, dangCho: ShipmentStatus.Delivered, moc: DateTime.UtcNow.AddHours(-1), daDem: 2);
        await BoMappingAsync(c.Prov, xacNhanKetThuc: true);   // D-550 C1: ca kỳ vọng đối soát XÁC NHẬN Delivered ⇒ dòng ánh xạ phải có cờ true
        using var rig = Dung();
        rig.Doc(c.Prov, _ => Tt("delivered", DateTime.UtcNow));
        var run = RunId();

        var (dto, err) = await DoiSoatAsync(rig, c, run);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.Applied, dto!.Outcome);
        Assert.Equal(ShipmentStatus.Delivered, dto.Status);
        Assert.Null(dto.PendingConfirmStatus);
        Assert.Equal(run, dto.RunId);
        Assert.False(dto.IsReplay);
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal((int)ShipmentStatus.Delivered, vd.Status);
        Assert.Equal((int)ShipmentStatusSource.Reconciliation, vd.Nguon);
        Assert.NotNull(vd.XacNhan);
        Assert.Null(vd.Cho);
        Assert.Equal(0, vd.Dem);                                   // gọi hãng THÀNH CÔNG ⇒ đếm thất bại về 0
        Assert.NotNull(vd.LastRecon);
        Assert.Equal(1, await DemOutboxAsync("ShipmentDelivered", c.ShipmentId));
        Assert.Equal(0, rig.Metric.Sum("shipping_webhook_missing_total"));       // webhook ĐÃ báo đúng đích
        Assert.Equal(0, rig.Metric.Sum("shipping_reconcile_failed_total"));
        var dong = Assert.Single(await DocDongDoiSoatAsync(c.ShipmentId, run));
        Assert.Equal((int)ShipmentEventStatus.Applied, dong.Status);
        Assert.Equal((int)ShipmentStatus.Delivered, dong.Mapped);
        Assert.Null(dong.SourceIp);                                // D-546 (4): không nguồn IP
        Assert.Equal(64, dong.PayloadHash.Length);
        Assert.Contains("hasCarrierReason", dong.Raw, StringComparison.Ordinal);
        Assert.DoesNotContain(c.Tracking!, dong.Raw, StringComparison.Ordinal);  // không mã vận đơn trong JSON
        Assert.Empty(await DocLechAsync(c.ShipmentId));
    }

    /// <summary>TC-30 (BR-005, D-546 (5)): `PickedUp`, KHÔNG webhook, hãng `Delivered` ⇒ `Delivered` + Reconciliation + `ConfirmedAtUtc`, đúng 1 `ShipmentStatusChanged`, `webhook_missing` +1 (provider), log Warning; chạy lại ⇒ `NotEligible` (hấp thụ), metric vẫn 1 (≤ 1 lần/vận đơn).</summary>
    [Fact]
    public async Task TC30_BR005_PickedUp_khong_webhook_hang_Delivered__Delivered_Reconciliation_1_ETO_webhook_missing_1_chay_lai_NotEligible_van_1()
    {
        var c = await VanDonAsync(ShipmentStatus.PickedUp, moc: DateTime.UtcNow.AddHours(-1));
        await BoMappingAsync(c.Prov, xacNhanKetThuc: true);   // D-550 C1: đối soát xác nhận Delivered ⇒ cờ true ở arrange
        using var rig = Dung();
        var doc = rig.Doc(c.Prov, _ => Tt("delivered", DateTime.UtcNow));

        var (dto, err) = await DoiSoatAsync(rig, c);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.Applied, dto!.Outcome);
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal((int)ShipmentStatus.Delivered, vd.Status);
        Assert.Equal((int)ShipmentStatusSource.Reconciliation, vd.Nguon);
        Assert.NotNull(vd.XacNhan);
        Assert.Equal(1, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        Assert.Equal(1, rig.Metric.Sum("shipping_webhook_missing_total", ("provider", c.Prov)));
        Assert.Contains(rig.Log.At(LogLevel.Warning), t => t.Contains("webhook bị mất", StringComparison.Ordinal));

        var (dto2, err2) = await DoiSoatAsync(rig, c);

        Assert.Null(err2);
        Assert.Equal(ShipmentReconcileOutcome.NotEligible, dto2!.Outcome);
        Assert.Single(doc.DaGoi);                                  // KHÔNG gọi hãng lần hai
        Assert.Equal(1, rig.Metric.Sum("shipping_webhook_missing_total", ("provider", c.Prov)));
    }

    [Fact]
    public async Task TC30_BR005_Returning_khong_webhook_hang_Returned__Returned_webhook_missing_1()
    {
        var c = await VanDonAsync(ShipmentStatus.Returning, moc: DateTime.UtcNow.AddHours(-1));
        await BoMappingAsync(c.Prov, xacNhanKetThuc: true);   // D-550 C1: đối soát xác nhận Returned ⇒ cờ true ở arrange
        using var rig = Dung();
        rig.Doc(c.Prov, _ => Tt("returned", DateTime.UtcNow));

        var (dto, err) = await DoiSoatAsync(rig, c);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.Applied, dto!.Outcome);
        Assert.Equal((int)ShipmentStatus.Returned, (await DocVanDonAsync(c.ShipmentId)).Status);
        Assert.Equal(1, rig.Metric.Sum("shipping_webhook_missing_total", ("provider", c.Prov)));
    }

    /// <summary>D-546 (5): chờ `Delivered` mà hãng báo `Delivered` ⇒ 0; đang `InTransit` hãng `OutForDelivery` (không phải đích kết thúc) ⇒ 0.</summary>
    [Fact]
    public async Task D546_5_InTransit_hang_OutForDelivery__Applied_khong_phat_webhook_missing()
    {
        var c = await VanDonAsync(ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));
        await BoMappingAsync(c.Prov);
        using var rig = Dung();
        rig.Doc(c.Prov, _ => Tt("out", DateTime.UtcNow));

        var (dto, err) = await DoiSoatAsync(rig, c);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.Applied, dto!.Outcome);
        Assert.Equal((int)ShipmentStatus.OutForDelivery, (await DocVanDonAsync(c.ShipmentId)).Status);
        Assert.Equal(0, rig.Metric.Sum("shipping_webhook_missing_total"));
        Assert.Equal(1, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
    }

    /// <summary>TC-33 (D-119): `InTransit` không qua `OutForDelivery`, hãng `Delivered` ⇒ đóng ngay; đúng 1 dòng sổ `Applied`; log Warning + metric `status_skipped`.</summary>
    [Fact]
    public async Task TC33_InTransit_nhay_toi_Delivered__Delivered_Reconciliation_ConfirmedAt_1_dong_so_Applied_status_skipped_1()
    {
        var c = await VanDonAsync(ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));
        await BoMappingAsync(c.Prov, xacNhanKetThuc: true);   // D-550 C1: đối soát xác nhận Delivered (nhảy cấp) ⇒ cờ true ở arrange
        using var rig = Dung();
        rig.Doc(c.Prov, _ => Tt("delivered", DateTime.UtcNow));

        var (dto, err) = await DoiSoatAsync(rig, c);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.Applied, dto!.Outcome);
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal((int)ShipmentStatus.Delivered, vd.Status);
        Assert.Equal((int)ShipmentStatusSource.Reconciliation, vd.Nguon);
        Assert.NotNull(vd.XacNhan);
        var dong = Assert.Single(await DocDongDoiSoatAsync(c.ShipmentId));
        Assert.Equal((int)ShipmentEventStatus.Applied, dong.Status);
        Assert.Equal(1, rig.Metric.Sum("shipping_status_skipped_total", ("provider", c.Prov)));
        Assert.Contains(rig.Log.At(LogLevel.Warning), t => t.Contains("nhiều bước", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Unchanged_hang_cung_trang_thai__Unchanged_0_ETO_dem_ve_0_LastReconciledAtUtc_dat_dong_so_Applied_hoac_IgnoredStale_khong_lech()
    {
        var c = await VanDonAsync(ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1), daDem: 4);
        await BoMappingAsync(c.Prov);
        using var rig = Dung();
        rig.Doc(c.Prov, _ => Tt("transit", DateTime.UtcNow.AddHours(-3)));

        var (dto, err) = await DoiSoatAsync(rig, c);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.Unchanged, dto!.Outcome);
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal((int)ShipmentStatus.InTransit, vd.Status);
        Assert.Equal(0, vd.Dem);
        Assert.NotNull(vd.LastRecon);
        Assert.Equal(0, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        Assert.Empty(await DocLechAsync(c.ShipmentId));
        Assert.Single(await DocDongDoiSoatAsync(c.ShipmentId));
    }

    // ═════════════════════════ TC-08 — COD qua Money.Equals ═════════════════════════

    [Theory]
    [InlineData("250000", "VND", false)]
    [InlineData("250000.00", "VND", false)]
    [InlineData("249999", "VND", true)]
    [InlineData("250000.01", "VND", true)]      // dung sai 0
    [InlineData("250000", "USD", true)]         // khác Currency ⇒ KHÔNG bằng, không quy đổi
    public async Task TC08_BR007_COD_so_qua_Money_Equals_cung_Currency_dung_sai_0__lech_1_dong_AmountMismatch(string codHang, string tien, bool lech)
    {
        var c = await VanDonAsync(ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));
        await BoMappingAsync(c.Prov);
        using var rig = Dung();
        rig.Doc(c.Prov, _ => Tt("transit", DateTime.UtcNow.AddHours(-3), decimal.Parse(codHang, System.Globalization.CultureInfo.InvariantCulture), tien));

        var (dto, err) = await DoiSoatAsync(rig, c);

        Assert.Null(err);
        var rows = await DocLechAsync(c.ShipmentId);
        if (!lech)
        {
            Assert.Equal(ShipmentReconcileOutcome.Unchanged, dto!.Outcome);
            Assert.Empty(rows);
            return;
        }

        Assert.Equal(ShipmentReconcileOutcome.DiscrepancyFound, dto!.Outcome);
        var l = Assert.Single(rows);
        Assert.Equal((int)ShipmentDiscrepancyKind.AmountMismatch, l.Kind);
        Assert.Equal(250000m, l.ExpAmount);
        Assert.Equal(decimal.Parse(codHang, System.Globalization.CultureInfo.InvariantCulture), l.ActAmount);
        Assert.Equal("VND", l.Currency);
        Assert.Equal(tien, l.ActCurrency);
        Assert.Equal(1, await DemOutboxAsync("ShipmentDiscrepancyFound", c.ShipmentId));
    }

    // ═════════════════════════ TC-19 / D-546 (6) / D-546 (1) — lệch, chờ, lý do ═════════════════════════

    /// <summary>TC-19 (BR-004) + D-546 (6): webhook GIẢ báo `Delivered` (đang chờ), hãng nói `OutForDelivery` ⇒ 0 đơn đóng; xoá chờ; `Discrepancy(WebhookOnly, Expected = Delivered, Actual = OutForDelivery)`; 0 ETO Delivered.</summary>
    [Fact]
    public async Task TC19_D546_6_webhook_gia_Delivered_hang_OutForDelivery__WebhookOnly_xoa_cho_0_ETO_Delivered_1_ETO_lech()
    {
        var c = await VanDonAsync(ShipmentStatus.OutForDelivery, dangCho: ShipmentStatus.Delivered, moc: DateTime.UtcNow.AddHours(-1));
        await BoMappingAsync(c.Prov);
        using var rig = Dung();
        rig.Doc(c.Prov, _ => Tt("out", DateTime.UtcNow.AddMinutes(-10)));

        var (dto, err) = await DoiSoatAsync(rig, c);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.DiscrepancyFound, dto!.Outcome);
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal((int)ShipmentStatus.OutForDelivery, vd.Status);
        Assert.Null(vd.Cho);
        Assert.Null(vd.XacNhan);
        var l = Assert.Single(await DocLechAsync(c.ShipmentId));
        Assert.Equal((int)ShipmentDiscrepancyKind.WebhookOnly, l.Kind);
        Assert.Equal((int)ShipmentStatus.Delivered, l.Expected);
        Assert.Equal((int)ShipmentStatus.OutForDelivery, l.Actual);
        Assert.Equal(0, await DemOutboxAsync("ShipmentDelivered", c.ShipmentId));
        Assert.Equal(1, await DemOutboxAsync("ShipmentDiscrepancyFound", c.ShipmentId));
    }

    /// <summary>D-546 (6): hãng `DeliveryFailed` KHÔNG kèm lý do + đang chờ `Delivered` ⇒ sự kiện `Rejected 0205`; 0 `StatusMismatch`; xoá chờ + `WebhookOnly`.</summary>
    [Fact]
    public async Task D546_6_hang_DeliveryFailed_khong_ly_do_dang_cho_Delivered__Rejected_0205_0_StatusMismatch_1_WebhookOnly_xoa_cho()
    {
        var c = await VanDonAsync(ShipmentStatus.OutForDelivery, dangCho: ShipmentStatus.Delivered, moc: DateTime.UtcNow.AddHours(-1));
        await BoMappingAsync(c.Prov);
        using var rig = Dung();
        rig.Doc(c.Prov, _ => Tt("failed", DateTime.UtcNow.AddMinutes(-10)));

        var (dto, err) = await DoiSoatAsync(rig, c);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.DiscrepancyFound, dto!.Outcome);
        var dong = Assert.Single(await DocDongDoiSoatAsync(c.ShipmentId));
        Assert.Equal((int)ShipmentEventStatus.Rejected, dong.Status);
        Assert.Equal(Err0205, dong.FailureCode);
        var rows = await DocLechAsync(c.ShipmentId);
        Assert.DoesNotContain(rows, r => r.Kind == (int)ShipmentDiscrepancyKind.StatusMismatch);
        var l = Assert.Single(rows);
        Assert.Equal((int)ShipmentDiscrepancyKind.WebhookOnly, l.Kind);
        Assert.Equal((int)ShipmentStatus.Delivered, l.Expected);
        Assert.Equal((int)ShipmentStatus.DeliveryFailed, l.Actual);
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Null(vd.Cho);
        Assert.Equal((int)ShipmentStatus.OutForDelivery, vd.Status);
    }

    /// <summary>D-546 (1): `Reason` null ⇒ `Rejected 0205` + 0 lệch + `Unchanged` + đếm 0 + `FailureCode` null (không phải lỗi gọi hãng).</summary>
    [Fact]
    public async Task D546_1_hang_DeliveryFailed_Reason_null_khong_cho__Rejected_0205_0_lech_Unchanged_dem_0_FailureCode_null()
    {
        var c = await VanDonAsync(ShipmentStatus.OutForDelivery, moc: DateTime.UtcNow.AddHours(-1), daDem: 3);
        await BoMappingAsync(c.Prov);
        using var rig = Dung();
        rig.Doc(c.Prov, _ => Tt("failed", DateTime.UtcNow.AddMinutes(-10), lyDo: null));

        var (dto, err) = await DoiSoatAsync(rig, c);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.Unchanged, dto!.Outcome);
        Assert.Null(dto.FailureCode);
        var dong = Assert.Single(await DocDongDoiSoatAsync(c.ShipmentId));
        Assert.Equal((int)ShipmentEventStatus.Rejected, dong.Status);
        Assert.Equal(Err0205, dong.FailureCode);
        Assert.Empty(await DocLechAsync(c.ShipmentId));
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal((int)ShipmentStatus.OutForDelivery, vd.Status);
        Assert.Equal(0, vd.Dem);
        Assert.Equal(0, rig.Metric.Sum("shipping_reconcile_failed_total"));
    }

    /// <summary>D-546 (1): `Reason` CÓ ⇒ `Applied DeliveryFailed`; CHUỖI lý do KHÔNG xuất hiện trong `RawPayloadMasked`, log, ETO (chỉ là cờ).</summary>
    [Fact]
    public async Task D546_1_hang_DeliveryFailed_co_Reason__Applied_DeliveryFailed_chuoi_ly_do_khong_lo_ra_RawPayload_log_outbox()
    {
        var c = await VanDonAsync(ShipmentStatus.OutForDelivery, moc: DateTime.UtcNow.AddHours(-1));
        await BoMappingAsync(c.Prov);
        using var rig = Dung();
        const string lyDo = "KHACH-TU-CHOI-NHAN-HANG-BI-MAT-9317";
        rig.Doc(c.Prov, _ => Tt("failed", DateTime.UtcNow.AddMinutes(-10), lyDo: lyDo));

        var (dto, err) = await DoiSoatAsync(rig, c);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.Applied, dto!.Outcome);
        Assert.Equal((int)ShipmentStatus.DeliveryFailed, (await DocVanDonAsync(c.ShipmentId)).Status);
        var dong = Assert.Single(await DocDongDoiSoatAsync(c.ShipmentId));
        Assert.DoesNotContain(lyDo, dong.Raw, StringComparison.Ordinal);
        Assert.Contains("hasCarrierReason", dong.Raw, StringComparison.Ordinal);
        Assert.DoesNotContain(lyDo, rig.Log.All, StringComparison.Ordinal);
        Assert.Equal(0, await DemAsync("""select count(*) from "AbpEventOutbox" where convert_from("EventData", 'UTF8') ilike $1""", "%" + lyDo + "%"));
    }

    /// <summary>D-546 (6): hãng `PickedUp` (lùi — cạnh không hợp lệ) khi đang chờ `Delivered` ⇒ `Rejected 0205` + `StatusMismatch` + `WebhookOnly`.</summary>
    [Fact]
    public async Task D546_6_hang_PickedUp_khi_cho_Delivered__StatusMismatch_va_WebhookOnly_Rejected_0205_trang_thai_nguyen()
    {
        var c = await VanDonAsync(ShipmentStatus.OutForDelivery, dangCho: ShipmentStatus.Delivered, moc: DateTime.UtcNow.AddHours(-1));
        await BoMappingAsync(c.Prov);
        using var rig = Dung();
        rig.Doc(c.Prov, _ => Tt("picked", DateTime.UtcNow.AddMinutes(-10)));

        var (dto, err) = await DoiSoatAsync(rig, c);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.DiscrepancyFound, dto!.Outcome);
        var dong = Assert.Single(await DocDongDoiSoatAsync(c.ShipmentId));
        Assert.Equal((int)ShipmentEventStatus.Rejected, dong.Status);
        Assert.Equal(Err0205, dong.FailureCode);
        var kinds = (await DocLechAsync(c.ShipmentId)).Select(l => l.Kind).OrderBy(x => x).ToArray();
        Assert.Equal([(int)ShipmentDiscrepancyKind.StatusMismatch, (int)ShipmentDiscrepancyKind.WebhookOnly], kinds);
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal((int)ShipmentStatus.OutForDelivery, vd.Status);
        Assert.Null(vd.Cho);
    }

    /// <summary>D-546 (6): `IgnoredStale` (tin cũ hơn mốc đã áp) ⇒ GIỮ chờ, 0 lệch, `Unchanged`.</summary>
    [Fact]
    public async Task D546_6_IgnoredStale_giu_nguyen_cho_0_lech_Unchanged()
    {
        var c = await VanDonAsync(ShipmentStatus.OutForDelivery, dangCho: ShipmentStatus.Delivered, moc: DateTime.UtcNow.AddMinutes(-10));
        await BoMappingAsync(c.Prov);
        using var rig = Dung();
        rig.Doc(c.Prov, _ => Tt("transit", DateTime.UtcNow.AddHours(-5)));

        var (dto, err) = await DoiSoatAsync(rig, c);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.Unchanged, dto!.Outcome);
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal((int)ShipmentStatus.Delivered, vd.Cho);
        Assert.Equal((int)ShipmentStatus.OutForDelivery, vd.Status);
        Assert.Empty(await DocLechAsync(c.ShipmentId));
        Assert.Equal((int)ShipmentEventStatus.IgnoredStale, Assert.Single(await DocDongDoiSoatAsync(c.ShipmentId)).Status);
    }

    /// <summary>D-541 #9 + D-546 (6): mã hãng KHÔNG ánh xạ ⇒ `Rejected 0210` + CHỈ `UnmappedStatusCode` (ActualStatus NULL); giữ chờ; 0 `WebhookOnly`.</summary>
    [Fact]
    public async Task D541_9_ma_hang_khong_anh_xa__Rejected_0210_chi_UnmappedStatusCode_giu_cho_0_WebhookOnly()
    {
        var c = await VanDonAsync(ShipmentStatus.OutForDelivery, dangCho: ShipmentStatus.Delivered, moc: DateTime.UtcNow.AddHours(-1));
        await BoMappingAsync(c.Prov);
        using var rig = Dung();
        rig.Doc(c.Prov, _ => Tt("ma-la-chua-co", DateTime.UtcNow.AddHours(-3)));

        var (dto, err) = await DoiSoatAsync(rig, c);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.DiscrepancyFound, dto!.Outcome);
        var dong = Assert.Single(await DocDongDoiSoatAsync(c.ShipmentId));
        Assert.Equal((int)ShipmentEventStatus.Rejected, dong.Status);
        Assert.Equal(Err0210, dong.FailureCode);
        var l = Assert.Single(await DocLechAsync(c.ShipmentId));
        Assert.Equal((int)ShipmentDiscrepancyKind.UnmappedStatusCode, l.Kind);
        Assert.Null(l.Actual);
        Assert.Equal((int)ShipmentStatus.Delivered, (await DocVanDonAsync(c.ShipmentId)).Cho);
    }

    // ═════════════════════════ TC-21 / TC-53(e) — chạy lại, 23505 theo TÊN ═════════════════════════

    /// <summary>TC-21 + TC-53 (e) (D-540 (A)(3)): cùng `runId` chạy hai lần ⇒ lần 2 trùng `UX_ShpShipmentEvents_…` (23505 bắt THEO TÊN) ⇒ `Unchanged` + `IsReplay = true`; 1 dòng sổ, 0 lệch/ETO thêm, KHÔNG lỗi DB ra ngoài.</summary>
    [Fact]
    public async Task TC21_TC53e_cung_runId_hai_lan__23505_UX_ShpShipmentEvents_bat_theo_ten_Unchanged_IsReplay_1_dong_so_0_nhan_doi()
    {
        var c = await VanDonAsync(ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));
        await BoMappingAsync(c.Prov);
        using var rig = Dung();
        rig.Doc(c.Prov, _ => Tt("out", DateTime.UtcNow.AddMinutes(-10)));
        var run = RunId();
        var (dto1, err1) = await DoiSoatAsync(rig, c, run);
        Assert.Null(err1);
        Assert.Equal(ShipmentReconcileOutcome.Applied, dto1!.Outcome);

        var (dto2, err2) = await DoiSoatAsync(rig, c, run);

        Assert.Null(err2);
        Assert.Equal(ShipmentReconcileOutcome.Unchanged, dto2!.Outcome);
        Assert.True(dto2.IsReplay);
        Assert.Equal(run, dto2.RunId);
        Assert.Single(await DocDongDoiSoatAsync(c.ShipmentId));
        Assert.Equal(1, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        Assert.Empty(await DocLechAsync(c.ShipmentId));
        Assert.Equal((int)ShipmentStatus.OutForDelivery, (await DocVanDonAsync(c.ShipmentId)).Status);
    }

    /// <summary>TC-53 (e): 23505 mang TÊN KHÁC (không phải `UX_ShpShipmentEvents_…`) ⇒ KHÔNG nuốt — NÉM LẠI nguyên vẹn (không thành `Unchanged` giả).</summary>
    [Fact]
    public async Task TC53e_23505_khac_ten_index__NEM_lai_khong_thanh_Unchanged_gia()
    {
        var c = await VanDonAsync(ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));
        await BoMappingAsync(c.Prov);
        var gia = new PostgresException("duplicate key (qa)", "ERROR", "ERROR", "23505", constraintName: "UX_Khac_Hoan_Toan_Ten");
        using var rig = Dung(boEvents: r => QaHookRepoProxy.Boc(r, () => throw gia));
        rig.Doc(c.Prov, _ => Tt("out", DateTime.UtcNow.AddHours(-3)));

        var (dto, err) = await DoiSoatAsync(rig, c);

        Assert.Null(dto);
        Assert.Same(gia, err);
        Assert.Empty(await DocDongDoiSoatAsync(c.ShipmentId));
        Assert.Equal((int)ShipmentStatus.InTransit, (await DocVanDonAsync(c.ShipmentId)).Status);
    }

    // ═════════════════════════ NotSupported / NotEligible / CarrierFailed ═════════════════════════

    [Fact]
    public async Task NotSupported_hang_khong_co_reader__NotSupported_RunId_co_0_doi_du_lieu_metric_reconcile_failed_1_Warning()
    {
        var c = await VanDonAsync(ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1), daDem: 2);
        using var rig = Dung();                                     // KHÔNG đăng ký reader cho hãng này
        var run = RunId();

        var (dto, err) = await DoiSoatAsync(rig, c, run);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.NotSupported, dto!.Outcome);
        Assert.Equal(run, dto.RunId);
        Assert.Equal((int)ShipmentStatus.InTransit, (await DocVanDonAsync(c.ShipmentId)).Status);
        Assert.Equal(2, (await DocVanDonAsync(c.ShipmentId)).Dem);          // không đếm
        Assert.Empty(await DocDongDoiSoatAsync(c.ShipmentId));
        Assert.Equal(1, rig.Metric.Sum("shipping_reconcile_failed_total", ("provider", c.Prov)));
        Assert.Single(rig.Log.At(LogLevel.Warning), t => t.Contains("NotSupported", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(ShipmentStatus.Draft, false)]
    [InlineData(ShipmentStatus.SubmitFailed, false)]
    [InlineData(ShipmentStatus.Delivered, true)]
    public async Task S25_NotEligible_chua_co_ma_hang_hoac_hap_thu__0_goi_reader_RunId_null_0_doi_dem_0_metric(ShipmentStatus status, bool coMa)
    {
        var c = await VanDonAsync(status, tracking: coMa ? "auto" : null);
        using var rig = Dung();
        var doc = rig.Doc(c.Prov, _ => Tt("transit"));

        var (dto, err) = await DoiSoatAsync(rig, c);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.NotEligible, dto!.Outcome);
        Assert.Null(dto.RunId);
        Assert.Empty(doc.DaGoi);
        Assert.Equal(0, (await DocVanDonAsync(c.ShipmentId)).Dem);
        Assert.Equal(0, rig.Metric.Sum("shipping_reconcile_failed_total"));
        Assert.Empty(await DocDongDoiSoatAsync(c.ShipmentId));
    }

    [Fact]
    public async Task EntityNotFound_vo_van_don_khong_co__NEM_EntityNotFoundException()
    {
        using var rig = Dung();

        using (rig.Tenant.Change(null))
            await Assert.ThrowsAsync<Volo.Abp.Domain.Entities.EntityNotFoundException>(() => rig.Reconciler.ReconcileAsync(Guid.NewGuid(), RunId()));
    }

    /// <summary>CarrierFailed: hãng báo lỗi ⇒ `CarrierFailed` + `FailureCode` đã che, đếm +1, `FailureReason` ghi, `LastReconciledAtUtc` KHÔNG dời, metric +1, 0 lệch (chưa chạm trần).</summary>
    [Fact]
    public async Task CarrierFailed_hang_loi_tam_thoi__dem_tang_1_FailureReason_LastReconciled_khong_doi_metric_1_0_lech()
    {
        var c = await VanDonAsync(ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1), daDem: 1);
        using var rig = Dung();
        rig.Doc(c.Prov, _ => CarrierShipmentStatusResult.Failure(CarrierFailureKind.Transient, Err0113, "timeout"));

        var (dto, err) = await DoiSoatAsync(rig, c);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.CarrierFailed, dto!.Outcome);
        Assert.Equal(Err0113, dto.FailureCode);
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal(2, vd.Dem);
        Assert.NotNull(vd.LyDo);
        Assert.Null(vd.LastRecon);
        Assert.Equal(1, rig.Metric.Sum("shipping_reconcile_failed_total", ("provider", c.Prov)));
        Assert.Empty(await DocLechAsync(c.ShipmentId));
    }

    /// <summary>S20: `Found = false` LẦN ĐẦU ⇒ `CarrierFailed` + `0204`, đếm +1, KHÔNG ghi lệch.</summary>
    [Fact]
    public async Task S20_hang_khong_tim_thay_lan_dau__CarrierFailed_0204_dem_1_khong_ghi_lech()
    {
        var c = await VanDonAsync(ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));
        using var rig = Dung();
        rig.Doc(c.Prov, _ => CarrierShipmentStatusResult.NotFound());

        var (dto, err) = await DoiSoatAsync(rig, c);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.CarrierFailed, dto!.Outcome);
        Assert.Equal(Err0204, dto.FailureCode);
        Assert.Equal(1, (await DocVanDonAsync(c.ShipmentId)).Dem);
        Assert.Empty(await DocLechAsync(c.ShipmentId));
    }

    /// <summary>Reader ném / trả null ⇒ coi là lỗi tạm thời `0113` (fail-closed), đếm +1; chuỗi ngoại lệ không lọt ra DTO.</summary>
    [Theory]
    [InlineData("nem")]
    [InlineData("null")]
    public async Task Reader_nem_hoac_tra_null__CarrierFailed_0113_dem_tang(string kieu)
    {
        var c = await VanDonAsync(ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));
        using var rig = Dung();
        rig.Doc(c.Prov, _ => kieu == "nem" ? throw new InvalidOperationException("ket noi hong") : null);

        var (dto, err) = await DoiSoatAsync(rig, c);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.CarrierFailed, dto!.Outcome);
        Assert.Equal(Err0113, dto.FailureCode);
        Assert.Equal(1, (await DocVanDonAsync(c.ShipmentId)).Dem);
    }

    /// <summary>TC-38 (D-546 (2)): chạm `MaxReconcileAttempts` ⇒ ĐÚNG 1 dòng `StuckInTransit` (`ActualStatus` NULL) + 1 ETO + `CarrierFailed`; nhịp sau (runId khác) ⇒ vẫn 1 dòng mở, `LastSeenAtUtc` dời.</summary>
    [Theory]
    [InlineData("loi")]
    [InlineData("khong_thay")]
    public async Task TC38_cham_MaxReconcileAttempts__1_dong_StuckInTransit_ActualStatus_NULL_CarrierFailed_nhip_sau_chi_doi_LastSeen(string kieu)
    {
        var c = await VanDonAsync(ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1), daDem: 2);
        using var rig = Dung();
        rig.Settings.GiaTri[ShippingHubSettingNames.MaxReconcileAttempts] = "3";
        rig.Doc(c.Prov, _ => kieu == "loi" ? CarrierShipmentStatusResult.Failure(CarrierFailureKind.Transient, Err0113, "x") : CarrierShipmentStatusResult.NotFound());

        var (dto, err) = await DoiSoatAsync(rig, c);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.CarrierFailed, dto!.Outcome);
        Assert.Equal(3, (await DocVanDonAsync(c.ShipmentId)).Dem);
        var l = Assert.Single(await DocLechAsync(c.ShipmentId));
        Assert.Equal((int)ShipmentDiscrepancyKind.StuckInTransit, l.Kind);
        Assert.Equal((int)ShipmentStatus.InTransit, l.Expected);
        Assert.Null(l.Actual);
        Assert.Equal(1, await DemOutboxAsync("ShipmentDiscrepancyFound", c.ShipmentId));
        Assert.Equal(1, rig.Metric.Sum("shipping_reconcile_failed_total", ("provider", c.Prov)));

        var (dto2, err2) = await DoiSoatAsync(rig, c);               // nhịp sau (đếm 4) — dòng mở cũ chỉ "thấy lại"
        Assert.Null(err2);
        Assert.Equal(ShipmentReconcileOutcome.CarrierFailed, dto2!.Outcome);
        var l2 = Assert.Single(await DocLechAsync(c.ShipmentId));
        Assert.True(l2.LastSeen >= l.LastSeen);
        Assert.Equal(1, await DemOutboxAsync("ShipmentDiscrepancyFound", c.ShipmentId));   // KHÔNG thêm ETO
    }

    // ═════════════════════════ E7 (xmin) + TC-42 ═════════════════════════

    /// <summary>E7: webhook ghi vận đơn giữa lúc đối soát (xmin lệch) ⇒ NÉM `0205` `reason = ConcurrencyConflict`, rollback (0 dòng sổ, đếm nguyên), KHÔNG phát `reconcile_failed`/`webhook_missing`.</summary>
    [Fact]
    public async Task E7_xmin_lech__NEM_0205_ConcurrencyConflict_rollback_0_dong_so_dem_nguyen_khong_phat_metric()
    {
        var c = await VanDonAsync(ShipmentStatus.PickedUp, moc: DateTime.UtcNow.AddHours(-1), daDem: 1);
        await BoMappingAsync(c.Prov);
        using var rig = Dung(boEvents: r => QaHookRepoProxy.Boc(r, () => ExecAsync("""update "ShpShipments" set "ProviderStatusCode" = 'race' where "Id" = $1""", c.ShipmentId)));
        rig.Doc(c.Prov, _ => Tt("delivered", DateTime.UtcNow));

        var (dto, err) = await DoiSoatAsync(rig, c);

        Assert.Null(dto);
        var be = Assert.IsType<BusinessException>(err);
        Assert.Equal(Err0205, be.Code);
        Assert.Equal("ConcurrencyConflict", be.Data["reason"]);
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal((int)ShipmentStatus.PickedUp, vd.Status);
        Assert.Equal(1, vd.Dem);
        Assert.Empty(await DocDongDoiSoatAsync(c.ShipmentId));
        Assert.Equal(0, rig.Metric.Sum("shipping_webhook_missing_total"));
        Assert.Equal(0, rig.Metric.Sum("shipping_reconcile_failed_total"));
        Assert.Equal(0, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
    }

    /// <summary>TC-42 (phần B3): người khác chèn dòng MỞ `WebhookOnly` ngay trước `INSERT` lệch ⇒ 23505 `UX_…_Open` ⇒ rollback CẢ trạng thái + outbox (chờ còn nguyên), writer dời `LastSeenAtUtc`, kết cục `DiscrepancyFound` (có dòng mở), 0 ETO.</summary>
    [Fact]
    public async Task TC42_B3_ca_dua_23505_UX_Open__rollback_trang_thai_va_outbox_LastSeen_doi_DiscrepancyFound_0_ETO()
    {
        var c = await VanDonAsync(ShipmentStatus.OutForDelivery, dangCho: ShipmentStatus.Delivered, moc: DateTime.UtcNow.AddHours(-1));
        await BoMappingAsync(c.Prov);
        var luc = DateTime.UtcNow.AddDays(-1);
        using var rig = Dung(boLech: r => QaHookRepoProxy.Boc(r, () => ChenLechAsync(c.Tenant, c.ShipmentId, "doi-thu-1", ShipmentDiscrepancyKind.WebhookOnly, ShipmentStatus.Delivered, luc, ShipmentStatus.OutForDelivery)));
        rig.Doc(c.Prov, _ => Tt("out", DateTime.UtcNow.AddMinutes(-10)));

        var (dto, err) = await DoiSoatAsync(rig, c);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.DiscrepancyFound, dto!.Outcome);
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal((int)ShipmentStatus.Delivered, vd.Cho);        // rollback: trạng thái chờ KHÔNG bị xoá
        Assert.Equal(0, vd.Dem);
        Assert.Null(vd.LastRecon);
        var l = Assert.Single(await DocLechAsync(c.ShipmentId));
        Assert.Equal("doi-thu-1", l.RunId);
        Assert.True(l.LastSeen > luc);
        Assert.Equal(0, await DemOutboxAsync("ShipmentDiscrepancyFound", c.ShipmentId));
        Assert.Empty(await DocDongDoiSoatAsync(c.ShipmentId));
    }

    // ═════════════════════════ ShipmentReconcileJob ═════════════════════════


    /// <summary>Chọn đúng tập đủ điều kiện: `Draft`/`SubmitFailed`/hấp thụ ⇒ 0 gọi reader; chỉ vận đơn đang chạy có mã; bỏ `ReconcileAttemptCount ≥ Max`; thứ tự ưu tiên: chờ xác nhận → SLA quá hạn → chưa từng đối soát → cũ nhất.</summary>
    [Fact]
    public async Task Job_chon_dung_tap_du_dieu_kien_0_goi_Draft_SubmitFailed_hap_thu_bo_vuot_Max_va_thu_tu_uu_tien()
    {
        var prov = MaHang();
        await BoMappingAsync(prov);
        var moc = DateTime.UtcNow.AddHours(-1);
        var khongCho = await VanDonAsync(ShipmentStatus.InTransit, prov: prov, moc: moc, lastRecon: null);
        var cuHon = await VanDonAsync(ShipmentStatus.InTransit, prov: prov, moc: moc, lastRecon: DateTime.UtcNow.AddHours(-10));
        var moiHon = await VanDonAsync(ShipmentStatus.InTransit, prov: prov, moc: moc, lastRecon: DateTime.UtcNow.AddHours(-1));
        var quaSla = await VanDonAsync(ShipmentStatus.InTransit, prov: prov, moc: moc, sla: DateTime.UtcNow.AddHours(-3), lastRecon: DateTime.UtcNow.AddHours(-1));
        var dangCho = await VanDonAsync(ShipmentStatus.OutForDelivery, prov: prov, moc: moc, dangCho: ShipmentStatus.Delivered, lastRecon: DateTime.UtcNow.AddHours(-1));
        await VanDonAsync(ShipmentStatus.Draft, prov: prov, tracking: null);
        await VanDonAsync(ShipmentStatus.SubmitFailed, prov: prov, tracking: null);
        await VanDonAsync(ShipmentStatus.Delivered, prov: prov);
        await VanDonAsync(ShipmentStatus.InTransit, prov: prov, moc: moc, daDem: 3);     // = Max ⇒ bỏ
        using var rig = Dung();
        rig.Settings.GiaTri[ShippingHubSettingNames.MaxReconcileAttempts] = "3";
        var doc = rig.Doc(prov, _ => Tt("transit", DateTime.UtcNow.AddHours(-9)));

        var loi = await rig.Job.ChayAsync();

        KhongLoiNhom(rig, prov);
        Assert.Equal(
            [dangCho.Tracking!, quaSla.Tracking!, khongCho.Tracking!, cuHon.Tracking!, moiHon.Tracking!],
            doc.DaGoi.ToArray());
    }

    /// <summary>`Created` + khoá `shipment-create` bận ⇒ bỏ vận đơn đó (KHÔNG đổi đếm, KHÔNG gọi hãng) + `lock_skipped`; vận đơn khác vẫn xử lý.</summary>
    [Fact]
    public async Task Job_Created_khoa_shipment_create_ban__bo_van_don_khong_doi_dem_lock_skipped_1_van_don_khac_van_xu_ly()
    {
        var prov = MaHang();
        await BoMappingAsync(prov);
        var bi = await VanDonAsync(ShipmentStatus.Created, prov: prov, daDem: 1);
        var khac = await VanDonAsync(ShipmentStatus.InTransit, prov: prov, moc: DateTime.UtcNow.AddHours(-1), daDem: 1);
        var tenKhoaBan = ShippingHubLockKeys.ShipmentCreate(null, bi.OrderId);
        using var rig = Dung(khoaBan: ten => ten == tenKhoaBan);
        var doc = rig.Doc(prov, _ => Tt("transit", DateTime.UtcNow.AddHours(-9)));

        var loi = await rig.Job.ChayAsync();

        KhongLoiNhom(rig, prov);
        Assert.Equal([khac.Tracking!], doc.DaGoi.ToArray());
        Assert.Equal(1, (await DocVanDonAsync(bi.ShipmentId)).Dem);
        Assert.Null((await DocVanDonAsync(bi.ShipmentId)).LastRecon);
        Assert.Equal(0, (await DocVanDonAsync(khac.ShipmentId)).Dem);
        Assert.Equal(1, rig.Metric.SumTen("lock_skipped"));
        Assert.Contains("[SHP-RECON-SKIP]", rig.Log.All, StringComparison.Ordinal);
    }

    /// <summary>TC-20 + TC-53 (a): khoá `ReconcileRun` bận ⇒ bỏ cả nhóm (không lỗi, `lock_skipped` +1, 0 gọi hãng); tên khoá CÓ tenant ⇒ hai tenant cùng hãng KHÔNG đụng nhau (tenant A bận, tenant B vẫn chạy).</summary>
    [Fact]
    public async Task TC20_TC53a_khoa_ReconcileRun_ban__bo_nhom_khong_loi_lock_skipped_khoa_co_tenant_tenant_khac_van_chay()
    {
        var prov = MaHang();
        await BoMappingAsync(prov);
        var a = await VanDonAsync(ShipmentStatus.InTransit, tenant: TenantA, prov: prov, moc: DateTime.UtcNow.AddHours(-1));
        var b = await VanDonAsync(ShipmentStatus.InTransit, tenant: TenantB, prov: prov, moc: DateTime.UtcNow.AddHours(-1));
        var khoaA = ShippingHubLockKeys.ReconcileRun(prov, TenantA);
        var khoaB = ShippingHubLockKeys.ReconcileRun(prov, TenantB);
        using var rig = Dung(khoaBan: ten => ten == khoaA);
        var doc = rig.Doc(prov, _ => Tt("transit", DateTime.UtcNow.AddHours(-9)));

        var loi = await rig.Job.ChayAsync();

        KhongLoiNhom(rig, prov);
        Assert.NotEqual(khoaA, khoaB);
        Assert.Contains(khoaA, rig.Lock.DaXin);
        Assert.Contains(khoaB, rig.Lock.DaXin);
        Assert.Equal([b.Tracking!], doc.DaGoi.ToArray());                  // chỉ tenant B
        Assert.Null((await DocVanDonAsync(a.ShipmentId)).LastRecon);
        Assert.NotNull((await DocVanDonAsync(b.ShipmentId)).LastRecon);
        Assert.Equal(1, rig.Metric.SumTen("lock_skipped"));
        Assert.Contains("[SHP-RECON-SKIP]", rig.Log.All, StringComparison.Ordinal);
    }

    /// <summary>
    /// TC-20 "2 instance" (W21-4, N257) — khoá `ReconcileRun` do MỘT TIẾN TRÌNH KHÁC giữ trên Redis THẬT (`redis-cli SET … NX PX` từ ngoài tiến trình test — cùng khuôn `AddressUnitMappingImportTests.TC14`), KHÔNG phải fake/lock in-process:
    /// job bỏ nhóm (0 gọi hãng, 0 bản ghi guard, `lock_skipped` +1, log `[SHP-RECON-SKIP]`, không lỗi); tên khoá có tenant ⇒ khoá của tenant B (tiến trình khác giữ) KHÔNG chặn nhóm tenant A; nhả khoá ⇒ cùng nhóm chạy thật.
    /// </summary>
    [Fact]
    public async Task TC20_hai_instance__khoa_ReconcileRun_do_TIEN_TRINH_KHAC_giu_tren_Redis_that__bo_nhom_0_goi_hang_lock_skipped_1__nha_khoa_thi_chay_that()
    {
        var prov = MaHang();
        await BoMappingAsync(prov);
        var a = await VanDonAsync(ShipmentStatus.InTransit, tenant: TenantA, prov: prov, moc: DateTime.UtcNow.AddHours(-1));
        var b = await VanDonAsync(ShipmentStatus.InTransit, tenant: TenantB, prov: prov, moc: DateTime.UtcNow.AddHours(-1));
        var khoaB = "ecommerce:" + ShippingHubLockKeys.ReconcileRun(prov, TenantB);   // KeyPrefix "ecommerce:" do AbpDistributedLockOptions thêm
        Assert.Equal("OK", await ha.MoiTruong.RedisCliAsync("set", khoaB, "tien-trinh-khac", "NX", "PX", "120000"));
        try
        {
            using var rig = Dung();                                                    // KHÔNG fake khoá: dùng IAbpDistributedLock THẬT (Redis) của Host
            var doc = rig.Doc(prov, _ => Tt("transit", DateTime.UtcNow.AddHours(-9)));

            await rig.Job.ChayAsync();

            KhongLoiNhom(rig, prov);
            Assert.Equal([a.Tracking!], doc.DaGoi.ToArray());                          // chỉ tenant A (khoá B bị tiến trình khác giữ)
            Assert.NotNull((await DocVanDonAsync(a.ShipmentId)).LastRecon);
            Assert.Null((await DocVanDonAsync(b.ShipmentId)).LastRecon);               // B bị bỏ nhịp: không đổi
            Assert.Equal(0, (await DocVanDonAsync(b.ShipmentId)).Dem);
            Assert.Equal(1, rig.Metric.SumTen("lock_skipped"));
            Assert.Contains("[SHP-RECON-SKIP]", rig.Log.All, StringComparison.Ordinal);
        }
        finally
        {
            await ha.MoiTruong.RedisCliAsync("del", khoaB);
        }

        // Đối chứng: nhả khoá ⇒ chính nhóm B chạy thật ở nhịp sau (sang phút kế — nhịp trước không ghi guard cho B vì khoá đứng trước guard).
        using var rig2 = Dung();
        var doc2 = rig2.Doc(prov, _ => Tt("transit", DateTime.UtcNow.AddHours(-9)));
        await rig2.Job.ChayAsync();
        Assert.Contains(b.Tracking!, doc2.DaGoi.ToArray());
        Assert.NotNull((await DocVanDonAsync(b.ShipmentId)).LastRecon);
        Assert.Equal(0, rig2.Metric.SumTen("lock_skipped"));
    }

    /// <summary>TC-21 (job): cùng kỳ (cùng phút) chạy lại ⇒ guard phát lại — 0 gọi hãng thêm; sang phút kế ⇒ chạy tiếp.</summary>
    [Fact]
    public async Task TC21_job_cung_ky_chay_lai__guard_phat_lai_0_goi_hang_them_ky_sau_chay_tiep()
    {
        var prov = MaHang();
        await BoMappingAsync(prov);
        await VanDonAsync(ShipmentStatus.InTransit, prov: prov, moc: DateTime.UtcNow.AddHours(-1));
        using var rig = Dung();
        var doc = rig.Doc(prov, _ => Tt("transit", DateTime.UtcNow.AddHours(-9)));

        await rig.Job.ChayAsync();
        await rig.Job.ChayAsync();
        Assert.Single(doc.DaGoi);
        Assert.Contains("[SHP-RECON-DAXONG]", rig.Log.All, StringComparison.Ordinal);

        rig.Clock.Moc = rig.Clock.Moc.AddMinutes(1);
        await rig.Job.ChayAsync();
        Assert.Equal(2, doc.DaGoi.Count);
    }

    /// <summary>`0205 ConcurrencyConflict` (xmin) ⇒ BỎ vận đơn, KHÔNG tăng đếm, KHÔNG tính lỗi nhóm; log `[SHP-RECON-XMIN]`.</summary>
    [Fact]
    public async Task Job_xmin_lech__bo_van_don_khong_tang_dem_khong_tinh_loi_nhom_log_SHP_RECON_XMIN()
    {
        var prov = MaHang();
        await BoMappingAsync(prov);
        var c = await VanDonAsync(ShipmentStatus.PickedUp, prov: prov, moc: DateTime.UtcNow.AddHours(-1), daDem: 1);
        using var rig = Dung(boEvents: r => QaHookRepoProxy.Boc(r, () => ExecAsync("""update "ShpShipments" set "ProviderStatusCode" = 'race' where "Id" = $1""", c.ShipmentId)));
        rig.Doc(prov, _ => Tt("delivered", DateTime.UtcNow));

        var loi = await rig.Job.ChayAsync();

        KhongLoiNhom(rig, prov);
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal(1, vd.Dem);
        Assert.Equal((int)ShipmentStatus.PickedUp, vd.Status);
        Assert.Contains("[SHP-RECON-XMIN]", rig.Log.All, StringComparison.Ordinal);
        Assert.Equal(0, rig.Metric.Sum("shipping_webhook_missing_total"));
    }

    /// <summary>Lỗi không lường trước ở MỘT vận đơn ⇒ log Error `[SHP-RECON-LOI]` + vận đơn khác vẫn được xử lý (đúng 1 trong 2 được `Applied`).</summary>
    [Fact]
    public async Task Job_loi_mot_van_don__khong_chan_van_don_khac_log_Error_SHP_RECON_LOI()
    {
        var prov = MaHang();
        await BoMappingAsync(prov);
        var x = await VanDonAsync(ShipmentStatus.InTransit, prov: prov, moc: DateTime.UtcNow.AddHours(-1));
        var y = await VanDonAsync(ShipmentStatus.InTransit, prov: prov, moc: DateTime.UtcNow.AddHours(-1));
        var lanDau = 0;
        using var rig = Dung(boEvents: r => QaHookRepoProxy.Boc(r, () => Interlocked.Increment(ref lanDau) == 1 ? throw new InvalidOperationException("DB hỏng (qa)") : Task.CompletedTask));
        rig.Doc(prov, _ => Tt("out", DateTime.UtcNow.AddMinutes(-10)));

        var loi = await rig.Job.ChayAsync();

        var trangThai = new[] { (await DocVanDonAsync(x.ShipmentId)).Status, (await DocVanDonAsync(y.ShipmentId)).Status }.OrderBy(s => s).ToArray();
        Assert.Equal([(int)ShipmentStatus.InTransit, (int)ShipmentStatus.OutForDelivery], trangThai);
        Assert.Single(rig.Log.At(LogLevel.Error), t => t.Contains("[SHP-RECON-LOI]", StringComparison.Ordinal));
    }

    /// <summary>TC-38 (phần job) + gauge: hãng báo "không đổi" mà vận đơn quá hạn ⇒ `StuckInTransit`; kỳ 2 chỉ dời `LastSeenAtUtc` (1 dòng mở, 1 ETO); sau `ResolvedAtUtc` đặt, kỳ kế mở dòng MỚI. Gauge `shipping_shipments_stuck` = đúng số vận đơn quá hạn trong DB.</summary>
    [Fact]
    public async Task TC38_job_Unchanged_va_qua_han__StuckInTransit_1_dong_mo_ky_2_chi_doi_LastSeen_sau_Resolved_mo_dong_moi_gauge_dung()
    {
        var prov = MaHang();
        await BoMappingAsync(prov);
        var c = await VanDonAsync(ShipmentStatus.InTransit, prov: prov, moc: DateTime.UtcNow.AddHours(-100), taoLuc: DateTime.UtcNow.AddHours(-120));
        var dungHan = await VanDonAsync(ShipmentStatus.InTransit, prov: prov, moc: DateTime.UtcNow.AddHours(-1));
        using var rig = Dung();
        rig.Doc(prov, _ => Tt("transit", DateTime.UtcNow.AddHours(-200)));

        await rig.Job.ChayAsync();

        var l = Assert.Single(await DocLechAsync(c.ShipmentId));
        Assert.Equal((int)ShipmentDiscrepancyKind.StuckInTransit, l.Kind);
        Assert.Null(l.Actual);
        Assert.Equal(1, await DemOutboxAsync("ShipmentDiscrepancyFound", c.ShipmentId));
        Assert.Empty(await DocLechAsync(dungHan.ShipmentId));               // chưa quá hạn ⇒ không lệch
        var kyVong = await DemAsync(
            """select count(*) from "ShpShipments" where "Status" between 0 and 6 and (case when "SlaDueAtUtc" is not null then "SlaDueAtUtc" < $1 else coalesce("LastProviderEventAtUtc","CreatedAtUtc") < $2 end)""",
            rig.Clock.Moc, rig.Clock.Moc.AddHours(-72));
        Assert.True(kyVong >= 1);
        Assert.Equal(kyVong, rig.Metric.DocGauge("shipping_shipments_stuck"));

        rig.Clock.Moc = rig.Clock.Moc.AddMinutes(1);
        await rig.Job.ChayAsync();
        var l2 = Assert.Single(await DocLechAsync(c.ShipmentId));
        Assert.True(l2.LastSeen >= l.LastSeen);
        Assert.Equal(1, await DemOutboxAsync("ShipmentDiscrepancyFound", c.ShipmentId));

        await ExecAsync("""update "ShpDiscrepancies" set "ResolvedAtUtc" = now(), "ResolutionNote" = 'qa' where "ShipmentId" = $1""", c.ShipmentId);
        rig.Clock.Moc = rig.Clock.Moc.AddMinutes(1);
        await rig.Job.ChayAsync();
        var sau = await DocLechAsync(c.ShipmentId);
        Assert.Equal(2, sau.Count);
        Assert.Equal(1, sau.Count(r => r.Resolved is null));
        Assert.Equal(2, await DemOutboxAsync("ShipmentDiscrepancyFound", c.ShipmentId));
    }

    // ═════════════════════════ ShipmentEventRetryJob ═════════════════════════

    /// <summary>TC-40: dòng `Received` quá hạn + khoá job BẬN ⇒ ĐÚNG 1 Warning `[SHP-EVT-TON]` mỗi nhịp, ghi TRƯỚC lúc xin khoá; rồi `[SHP-EVT-SKIP]` + `lock_skipped`; dòng không bị đụng.</summary>
    [Fact]
    public async Task TC40_dong_Received_ton__dung_1_Warning_SHP_EVT_TON_truoc_khoa_khoa_ban_bo_nhip_lock_skipped_dong_khong_doi()
    {
        var tenant = Guid.NewGuid();
        var c = await VanDonAsync(ShipmentStatus.Created, tenant: tenant);
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, "picked", DateTime.UtcNow.AddMinutes(-30));
        var khoa = ShippingHubLockKeys.UnprocessedEventRetry(tenant);
        using var rig = Dung(khoaBan: ten => ten == khoa);

        var loi = await rig.Retry.ChayAsync();

        Assert.Equal(0, loi);
        var ton = rig.Log.Entries.Select((e, i) => (e, i)).Where(x => x.e.Level == LogLevel.Warning && x.e.Text.Contains("[SHP-EVT-TON]", StringComparison.Ordinal)).ToList();
        Assert.Single(ton);
        var skip = rig.Log.Entries.Select((e, i) => (e, i)).Single(x => x.e.Text.Contains("[SHP-EVT-SKIP]", StringComparison.Ordinal) && x.e.Text.Contains(tenant.ToString(), StringComparison.Ordinal));
        Assert.True(ton[0].i < skip.i);                                        // cảnh báo tồn TRƯỚC khi giành khoá
        Assert.Contains(khoa, rig.Lock.DaXin);
        Assert.Equal(1, rig.Metric.SumTen("lock_skipped"));
        Assert.Equal(0, await DemAsync("""select count(*) from "ShpShipmentEvents" where "Id" = $1 and "Status" <> 0""", evId));
    }

    /// <summary>Dựng receiver B1 THẬT (repo/UoW/clock thật) với verifier giả + resolver cố định; log vào <paramref name="log"/>. Receiver KHÔNG có <c>IAbpDistributedLock</c> trong ctor (chỉ ghi PostgreSQL).</summary>
    private static ShipmentWebhookReceiver DungReceiver(IServiceProvider sp, string prov, Guid tenant, DoLoi log)
    {
        var dv = new ServiceCollection();
        dv.AddSingleton(new VerifierQa(prov));
        var factory = new ShipmentWebhookVerifierFactory(dv.BuildServiceProvider(), [new ShipmentWebhookVerifierRegistration(prov, typeof(VerifierQa))]);
        return new ShipmentWebhookReceiver(
            factory, new TenantMot(tenant), sp.GetRequiredService<IRepository<ShipmentEvent, Guid>>(), sp.GetRequiredService<IAsyncQueryableExecuter>(),
            sp.GetRequiredService<IUnitOfWorkManager>(), sp.GetRequiredService<ICurrentTenant>(), sp.GetRequiredService<IGuidGenerator>(), sp.GetRequiredService<IClock>(),
            sp.GetRequiredService<ISettingProvider>(), sp.GetRequiredService<ICorrelationIdProvider>(), new LogGom<ShipmentWebhookReceiver>(log));
    }

    /// <summary>
    /// TC-40 (D-549 (1a), NFR-005/BR-010 — đường code "Redis CHẾT ⇒ <c>TryAcquireAsync</c> NÉM", khác "khoá BẬN ⇒ null"): công tắc <c>KhoaGia.MatKetNoi</c> BẬT (mọi khoá ném <c>RedisConnectionException</c>) ⇒
    /// webhook hợp lệ vẫn <b>200</b> + dòng <c>Received</c> bền vững (B1 không cần Redis); job nhặt lại: ĐÚNG 1 Warning <c>[SHP-EVT-TON]</c> GHI TRƯỚC lúc xin khoá, rồi <c>[SHP-EVT-LOI]</c> MỨC TENANT,
    /// KHÔNG ném ra ngoài job; dòng + vận đơn không đổi (0 AttemptCount, 0 ETO); TẮT công tắc ⇒ nhịp sau dòng thành <c>Applied</c> + vận đơn <c>PickedUp</c>.
    /// </summary>
    [Fact]
    public async Task TC40_Redis_mat_ket_noi__webhook_200_Received_ben_vung_job_Warning_TON_truoc_khoa_roi_LOI_muc_tenant_khong_nem_tat_cong_tac_nhip_sau_Applied()
    {
        var tenant = Guid.NewGuid();
        var c = await VanDonAsync(ShipmentStatus.Created, tenant: tenant);
        await BoMappingAsync(c.Prov);
        var truoc = await DocVanDonAsync(c.ShipmentId);
        var khoaTenant = ShippingHubLockKeys.UnprocessedEventRetry(tenant);
        using var rig = Dung();
        rig.Lock.MatKetNoi = _ => true;                                            // Redis "mất kết nối": MỌI khoá ném

        // (1) webhook hợp lệ trong lúc Redis chết ⇒ 200 + dòng Received bền vững
        var eventId = "EVT-" + Guid.NewGuid().ToString("N");
        var body = "{\"event_id\":\"" + eventId + "\",\"tracking\":\"" + c.Tracking + "\",\"status\":\"picked\"}";
        WebhookReceiveResult kq;
        using (var scope = ha.Di.CreateScope())
        {
            var vao = new WebhookInbound(c.Prov, "tenant-qa", body, Encoding.UTF8.GetByteCount(body), VerifierQa.Ip, VerifierQa.Token, new Dictionary<string, string>());
            kq = await DungReceiver(scope.ServiceProvider, c.Prov, tenant, rig.Log).ReceiveAsync(vao);
        }

        Assert.True(kq.Accepted);
        Assert.Equal(200, kq.HttpStatus);
        Assert.Equal(ShipmentEventStatus.Received, kq.EventStatus);
        var evId = Assert.NotNull(kq.ShipmentEventId);
        Assert.Equal((int)ShipmentEventStatus.Received, await DemAsync("""select "Status" from "ShpShipmentEvents" where "Id" = $1""", evId));

        // (2) job nhặt lại khi Redis chết: Warning TỒN trước khoá → LỖI mức tenant; KHÔNG ném
        rig.Clock.Moc = DateTime.UtcNow.AddMinutes(40);                            // dòng "cũ" quá UnprocessedEventRetryMinutes (mặc định 10)
        int loi = 0;
        var ngoaiLe = await Record.ExceptionAsync(async () => loi = await rig.Retry.ChayAsync());

        Assert.Null(ngoaiLe);                                                      // KHÔNG ném ra ngoài job
        Assert.True(loi >= 1);                                                     // ≥ 1 tenant lỗi (DB dùng chung còn dòng Received của ca khác ⇒ có thể > 1)
        Assert.Contains(khoaTenant, rig.Lock.DaXin);                               // job THỰC SỰ đã xin khoá (và bị ném)
        var ton = rig.Log.Entries.Select((e, i) => (e, i)).Where(x => x.e.Level == LogLevel.Warning && x.e.Text.Contains("[SHP-EVT-TON]", StringComparison.Ordinal)).ToList();
        Assert.Single(ton);                                                        // ĐÚNG 1 Warning tồn mỗi nhịp
        var loiTenant = rig.Log.Entries.Select((e, i) => (e, i))
            .Where(x => x.e.Level == LogLevel.Error && x.e.Text.Contains("[SHP-EVT-LOI]", StringComparison.Ordinal) && x.e.Text.Contains(tenant.ToString(), StringComparison.Ordinal)).ToList();
        var ml = Assert.Single(loiTenant);                                         // mức tenant, ĐÚNG 1 lần cho tenant này
        Assert.Contains("RedisConnectionException", ml.e.Text, StringComparison.Ordinal);
        Assert.True(ton[0].i < ml.i);                                              // cảnh báo tồn GHI TRƯỚC lỗi khoá

        // dòng + vận đơn không đổi
        Assert.Equal(0, await DemAsync("""select count(*) from "ShpShipmentEvents" where "Id" = $1 and ("Status" <> 0 or "AttemptCount" <> 0)""", evId));
        Assert.Equal(truoc, await DocVanDonAsync(c.ShipmentId));
        Assert.Equal(0, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));

        // (3) tắt công tắc ⇒ nhịp sau xử lý dòng
        rig.Lock.MatKetNoi = _ => false;
        var ngoaiLe2 = await Record.ExceptionAsync(() => rig.Retry.ChayAsync());

        Assert.Null(ngoaiLe2);
        Assert.Equal((int)ShipmentEventStatus.Applied, await DemAsync("""select "Status" from "ShpShipmentEvents" where "Id" = $1""", evId));
        Assert.Equal((int)ShipmentStatus.PickedUp, (await DocVanDonAsync(c.ShipmentId)).Status);
        Assert.Equal(1, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        Assert.Single(rig.Log.Entries, e => e.Level == LogLevel.Error && e.Text.Contains("[SHP-EVT-LOI]", StringComparison.Ordinal) && e.Text.Contains(tenant.ToString(), StringComparison.Ordinal));   // nhịp sau KHÔNG thêm lỗi cho tenant này
    }

    /// <summary>
    /// TC-40 (đường B2, D-549): khoá TENANT của job vẫn cấp, nhưng khoá <c>shipment-create</c> trong <c>ProcessAsync</c> NÉM (Redis chết giữa chừng) ⇒ lỗi chỉ ở MỘT dòng: log <c>[SHP-EVT-LOI]</c> theo <c>ShipmentEventId</c>,
    /// dòng giữ <c>Received</c> (AttemptCount 0), dòng cùng tenant không dùng khoá <c>shipment-create</c> (vận đơn <c>InTransit</c>) vẫn <c>Applied</c>, job không ném; tắt công tắc ⇒ nhịp sau dòng lỗi thành <c>Applied</c>.
    /// </summary>
    [Fact]
    public async Task TC40_Redis_mat_ket_noi_giua_chung__khoa_shipment_create_NEM_loi_mot_dong_LOI_theo_ShipmentEventId_dong_khac_van_Applied_tat_cong_tac_nhip_sau_Applied()
    {
        var tenant = Guid.NewGuid();
        var a = await VanDonAsync(ShipmentStatus.Created, tenant: tenant);                  // Created ⇒ ProcessAsync xin khoá shipment-create
        var b = await VanDonAsync(ShipmentStatus.InTransit, tenant: tenant);                // khác Created ⇒ KHÔNG xin khoá (TC-47)
        await BoMappingAsync(a.Prov);
        await BoMappingAsync(b.Prov);
        var evA = await SuKienAsync(a, "picked", DateTime.UtcNow.AddMinutes(-40));
        var evB = await SuKienAsync(b, "out", DateTime.UtcNow.AddMinutes(-39));
        using var rig = Dung();
        rig.Lock.MatKetNoi = ten => ten == ShippingHubLockKeys.ShipmentCreate(tenant, a.OrderId);

        var ngoaiLe = await Record.ExceptionAsync(() => rig.Retry.ChayAsync());

        Assert.Null(ngoaiLe);
        Assert.Equal((int)ShipmentEventStatus.Received, await DemAsync("""select "Status" from "ShpShipmentEvents" where "Id" = $1""", evA));
        Assert.Equal(0, await DemAsync("""select "AttemptCount" from "ShpShipmentEvents" where "Id" = $1""", evA));
        Assert.Equal((int)ShipmentEventStatus.Applied, await DemAsync("""select "Status" from "ShpShipmentEvents" where "Id" = $1""", evB));
        Assert.Equal((int)ShipmentStatus.Created, (await DocVanDonAsync(a.ShipmentId)).Status);
        Assert.Contains(rig.Log.At(LogLevel.Error), t => t.Contains("[SHP-EVT-LOI]", StringComparison.Ordinal) && t.Contains(evA.ToString(), StringComparison.Ordinal) && t.Contains("RedisConnectionException", StringComparison.Ordinal));
        Assert.DoesNotContain(rig.Log.At(LogLevel.Error), t => t.Contains("[SHP-EVT-LOI]", StringComparison.Ordinal) && t.Contains("tenant " + tenant, StringComparison.Ordinal));   // KHÔNG phải lỗi mức tenant

        rig.Lock.MatKetNoi = _ => false;
        await rig.Retry.ChayAsync();
        Assert.Equal((int)ShipmentEventStatus.Applied, await DemAsync("""select "Status" from "ShpShipmentEvents" where "Id" = $1""", evA));
        Assert.Equal((int)ShipmentStatus.PickedUp, (await DocVanDonAsync(a.ShipmentId)).Status);
    }

    /// <summary>Dòng chưa quá `UnprocessedEventRetryMinutes` ⇒ KHÔNG chọn; không cảnh báo tồn.</summary>
    [Fact]
    public async Task Retry_dong_Received_moi_chua_qua_han__khong_chon_khong_canh_bao_ton()
    {
        var tenant = Guid.NewGuid();
        var c = await VanDonAsync(ShipmentStatus.Created, tenant: tenant);
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, "picked", DateTime.UtcNow.AddMinutes(-1));
        using var rig = Dung();

        await rig.Retry.ChayAsync();

        Assert.Equal(0, await DemAsync("""select count(*) from "ShpShipmentEvents" where "Id" = $1 and "Status" <> 0""", evId));
        Assert.DoesNotContain(rig.Log.Entries, e => e.Text.Contains("[SHP-EVT-TON]", StringComparison.Ordinal) && e.Text.Contains(tenant.ToString(), StringComparison.Ordinal));
    }

    /// <summary>TC-50 (a): vận đơn KHÔNG thấy, chưa quá `UnmatchedEventWarnMinutes` ⇒ giữ `Received`, `AttemptCount` không đổi, 0 `Unmatched`.</summary>
    [Fact]
    public async Task TC50a_van_don_khong_thay_chua_qua_nguong_Unmatched__giu_Received_AttemptCount_khong_doi()
    {
        var tenant = Guid.NewGuid();
        var c = await VanDonAsync(ShipmentStatus.Created, tenant: tenant, tracking: "TRK-LA-" + Guid.NewGuid().ToString("N")[..8]);
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, "picked", DateTime.UtcNow.AddMinutes(-30), tracking: "KHONG-CO-VAN-DON-" + Guid.NewGuid().ToString("N")[..8]);
        using var rig = Dung();

        var loi = await rig.Retry.ChayAsync();

        Assert.Equal(0, loi);
        await using var cmd = ha.Nguon.CreateCommand("""select "Status","AttemptCount","FailureCode" from "ShpShipmentEvents" where "Id" = $1""");
        cmd.Parameters.AddWithValue(evId);
        await using var r = await cmd.ExecuteReaderAsync();
        Assert.True(await r.ReadAsync());
        Assert.Equal((int)ShipmentEventStatus.Received, r.GetInt32(0));
        Assert.Equal(0, r.GetInt32(1));
        Assert.True(r.IsDBNull(2));
        Assert.Equal(0, rig.Metric.Sum("shipping_webhook_received_total", ("result", "unmatched")));
    }

    /// <summary>TC-50 (b): quá `UnmatchedEventWarnMinutes` ⇒ `Unmatched` + `0204` + Warning + metric `result="unmatched"` +1; KHÔNG xoá dòng; 0 dòng `ShpDiscrepancies`.</summary>
    [Fact]
    public async Task TC50b_van_don_khong_thay_qua_nguong__Unmatched_0204_metric_unmatched_khong_xoa_0_Discrepancy()
    {
        var tenant = Guid.NewGuid();
        var c = await VanDonAsync(ShipmentStatus.Created, tenant: tenant);
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, "picked", DateTime.UtcNow.AddMinutes(-90), tracking: "KHONG-CO-VAN-DON-" + Guid.NewGuid().ToString("N")[..8]);
        using var rig = Dung();

        var loi = await rig.Retry.ChayAsync();

        Assert.Equal(0, loi);
        await using var cmd = ha.Nguon.CreateCommand("""select "Status","FailureCode","ProcessedAtUtc" from "ShpShipmentEvents" where "Id" = $1""");
        cmd.Parameters.AddWithValue(evId);
        await using (var r = await cmd.ExecuteReaderAsync())
        {
            Assert.True(await r.ReadAsync());                                   // KHÔNG xoá
            Assert.Equal((int)ShipmentEventStatus.Unmatched, r.GetInt32(0));
            Assert.Equal(Err0204, r.GetString(1));
        }

        Assert.Equal(1, rig.Metric.Sum("shipping_webhook_received_total", ("provider", c.Prov), ("result", "unmatched")));
        Assert.Contains(rig.Log.At(LogLevel.Warning), t => t.Contains("Unmatched", StringComparison.Ordinal) && t.Contains(c.Prov, StringComparison.Ordinal));
        Assert.Equal(0, await DemAsync("""select count(*) from "ShpDiscrepancies" where "TenantId" = $1""", tenant));
    }

    /// <summary>Lỗi một dòng không chặn dòng khác: dòng A (guard nổ) giữ `Received` + log `[SHP-EVT-LOI]`; dòng B (cùng tenant) vẫn `Applied`.</summary>
    [Fact]
    public async Task Retry_loi_mot_dong__khong_chan_dong_khac_dong_loi_giu_Received_log_SHP_EVT_LOI()
    {
        var tenant = Guid.NewGuid();
        var dau = "NO-" + Guid.NewGuid().ToString("N")[..10];
        var a = await VanDonAsync(ShipmentStatus.Created, tenant: tenant);
        var b = await VanDonAsync(ShipmentStatus.Created, tenant: tenant);
        await BoMappingAsync(a.Prov);
        await BoMappingAsync(b.Prov);
        var evA = await SuKienAsync(a, "picked", DateTime.UtcNow.AddMinutes(-40), eventId: dau);
        var evB = await SuKienAsync(b, "picked", DateTime.UtcNow.AddMinutes(-39));
        using var rig = Dung(boGuard: g => new GuardNem(g, dau));

        var loi = await rig.Retry.ChayAsync();

        Assert.Equal(0, loi);
        Assert.Equal((int)ShipmentEventStatus.Received, await DemAsync("""select "Status" from "ShpShipmentEvents" where "Id" = $1""", evA));
        Assert.Equal((int)ShipmentEventStatus.Applied, await DemAsync("""select "Status" from "ShpShipmentEvents" where "Id" = $1""", evB));
        Assert.Equal((int)ShipmentStatus.PickedUp, (await DocVanDonAsync(b.ShipmentId)).Status);
        Assert.Contains(rig.Log.At(LogLevel.Error), t => t.Contains("[SHP-EVT-LOI]", StringComparison.Ordinal) && t.Contains(evA.ToString(), StringComparison.Ordinal));
    }

    // ═════════════════════════ N257 lượt 2 — TC-54 (D-550 C1) · TC-55 (D-551 C2) · TC-56 (D-551 A2) · TC-57 mức DB (D-552/D-553) ═════════════════════════

    private const string MaChuaDuyet = "chưa được duyệt là xác nhận cuối";

    /// <summary>
    /// TC-54 (a)(c) / BR-004 / D-550 (2): dòng ánh xạ của mã hãng → <c>Delivered</c>/<c>Returned</c> có cờ <c>IsConfirmedByCarrier = false</c> ⇒ đối soát KHÔNG xác nhận:
    /// <c>Status</c> giữ, <c>PendingConfirmStatus = đích</c>, <c>ConfirmedAtUtc = null</c>, <c>StatusSource</c> không đổi, 0 ETO <c>Delivered</c>/<c>Returned</c>/<c>StatusChanged</c>,
    /// dòng sổ <c>reconcile:*</c> <c>PendingConfirmation</c> + <c>MappedStatus = đích</c>, ĐÚNG 1 log <c>Warning</c> (provider, mã thô, đích), outcome <c>Unchanged</c>.
    /// </summary>
    [Theory]
    [InlineData(ShipmentStatus.OutForDelivery, "delivered", ShipmentStatus.Delivered, "ShipmentDelivered")]
    [InlineData(ShipmentStatus.Returning, "returned", ShipmentStatus.Returned, "ShipmentReturned")]
    public async Task TC54_BR004_D550_a_c_co_false__doi_soat_KHONG_xac_nhan_PendingConfirmation_0_ConfirmedAt_0_ETO_StatusSource_khong_doi_1_Warning(
        ShipmentStatus tu, string ma, ShipmentStatus dich, string tenEto)
    {
        var c = await VanDonAsync(tu, moc: DateTime.UtcNow.AddHours(-1));
        await BoMappingAsync(c.Prov, xacNhanKetThuc: false);
        var truoc = await DocVanDonAsync(c.ShipmentId);
        using var rig = Dung();
        rig.Doc(c.Prov, _ => Tt(ma, DateTime.UtcNow));
        var run = RunId();

        var (dto, err) = await DoiSoatAsync(rig, c, run);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.Unchanged, dto!.Outcome);
        Assert.Equal(tu, dto.Status);
        Assert.Equal(dich, dto.PendingConfirmStatus);
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal((int)tu, vd.Status);
        Assert.Equal(truoc.Nguon, vd.Nguon);                                        // StatusSource KHÔNG đổi (không thành Reconciliation)
        Assert.NotEqual((int)ShipmentStatusSource.Reconciliation, vd.Nguon);
        Assert.Equal((int)dich, vd.Cho);
        Assert.Null(vd.XacNhan);                                                    // BR-004: 0 ConfirmedAtUtc
        Assert.Equal(0, await DemOutboxAsync(tenEto, c.ShipmentId));                // 0 ETO Delivered/Returned
        Assert.Equal(0, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        var dong = Assert.Single(await DocDongDoiSoatAsync(c.ShipmentId, run));
        Assert.Equal((int)ShipmentEventStatus.PendingConfirmation, dong.Status);
        Assert.Equal((int)dich, dong.Mapped);
        var canhBao = Assert.Single(rig.Log.At(LogLevel.Warning), t => t.Contains(MaChuaDuyet, StringComparison.Ordinal));
        Assert.Contains(c.Prov, canhBao, StringComparison.Ordinal);
        Assert.Contains(ma, canhBao, StringComparison.Ordinal);
        Assert.DoesNotContain(c.Tracking!, canhBao, StringComparison.Ordinal);      // không PII/mã vận đơn trong log
    }

    /// <summary>
    /// TC-54 (b)(c) / D-550: CÙNG dòng ánh xạ nhưng cờ <c>true</c> ⇒ <c>Applied</c> + <c>Reconciliation</c> + <c>ConfirmedAtUtc ≠ null</c> + ĐÚNG 1 ETO <c>Delivered</c>/<c>Returned</c> + dòng sổ <c>Applied</c>, 0 cảnh báo "chưa duyệt".
    /// (Cùng một dòng cho cả trạng thái lẫn cờ — mã <c>delivered</c>/<c>returned</c> của (a)(c) là mã này.)
    /// </summary>
    [Theory]
    [InlineData(ShipmentStatus.OutForDelivery, "delivered", ShipmentStatus.Delivered, "ShipmentDelivered")]
    [InlineData(ShipmentStatus.Returning, "returned", ShipmentStatus.Returned, "ShipmentReturned")]
    public async Task TC54_BR004_D550_b_c_co_true__doi_soat_Applied_Reconciliation_ConfirmedAt_1_ETO_0_canh_bao_chua_duyet(
        ShipmentStatus tu, string ma, ShipmentStatus dich, string tenEto)
    {
        var c = await VanDonAsync(tu, moc: DateTime.UtcNow.AddHours(-1));
        await BoMappingAsync(c.Prov, xacNhanKetThuc: true);
        using var rig = Dung();
        rig.Doc(c.Prov, _ => Tt(ma, DateTime.UtcNow));
        var run = RunId();

        var (dto, err) = await DoiSoatAsync(rig, c, run);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.Applied, dto!.Outcome);
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal((int)dich, vd.Status);
        Assert.Equal((int)ShipmentStatusSource.Reconciliation, vd.Nguon);
        Assert.NotNull(vd.XacNhan);
        Assert.Null(vd.Cho);
        Assert.Equal(1, await DemOutboxAsync(tenEto, c.ShipmentId));
        var dong = Assert.Single(await DocDongDoiSoatAsync(c.ShipmentId, run));
        Assert.Equal((int)ShipmentEventStatus.Applied, dong.Status);
        Assert.DoesNotContain(rig.Log.At(LogLevel.Warning), t => t.Contains(MaChuaDuyet, StringComparison.Ordinal));
    }

    /// <summary>TC-54 (a) đường JOB: cùng luật qua <c>ShipmentReconcileJob</c> (không chỉ gọi thẳng <c>ReconcileAsync</c>) — cờ <c>false</c> ⇒ vận đơn giữ <c>OutForDelivery</c>, chờ <c>Delivered</c>, 0 xác nhận, 0 ETO <c>Delivered</c>; cờ <c>true</c> ⇒ <c>Delivered</c> + 1 ETO.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TC54_BR004_D550_a_b_duong_JOB__co_quyet_dinh_xac_nhan_nhu_goi_thang_reconciler(bool coXacNhan)
    {
        var prov = MaHang();
        await BoMappingAsync(prov, xacNhanKetThuc: coXacNhan);
        var c = await VanDonAsync(ShipmentStatus.OutForDelivery, prov: prov, moc: DateTime.UtcNow.AddHours(-1), dangCho: ShipmentStatus.Delivered);
        using var rig = Dung();
        rig.Doc(prov, _ => Tt("delivered", DateTime.UtcNow));

        await rig.Job.ChayAsync();

        KhongLoiNhom(rig, prov);
        var vd = await DocVanDonAsync(c.ShipmentId);
        if (coXacNhan)
        {
            Assert.Equal((int)ShipmentStatus.Delivered, vd.Status);
            Assert.Equal((int)ShipmentStatusSource.Reconciliation, vd.Nguon);
            Assert.NotNull(vd.XacNhan);
            Assert.Equal(1, await DemOutboxAsync("ShipmentDelivered", c.ShipmentId));
        }
        else
        {
            Assert.Equal((int)ShipmentStatus.OutForDelivery, vd.Status);
            Assert.NotEqual((int)ShipmentStatusSource.Reconciliation, vd.Nguon);
            Assert.Equal((int)ShipmentStatus.Delivered, vd.Cho);
            Assert.Null(vd.XacNhan);
            Assert.Equal(0, await DemOutboxAsync("ShipmentDelivered", c.ShipmentId));
            Assert.Single(rig.Log.At(LogLevel.Warning), t => t.Contains(MaChuaDuyet, StringComparison.Ordinal) && t.Contains(prov, StringComparison.Ordinal));
        }
    }

    // ═════════════════════════ TC-58 (D-567, WP-32) — mốc giao qua reconciler: cột DB + log ═════════════════════════

    private const string MocTruocLucTao = "TRƯỚC lúc tạo vận đơn";

    private Task<long> DemMocGiaoAsync(Guid shipmentId, string dieuKien)
        => DemAsync($"""select count(*) from "ShpShipments" where "Id" = $1 and ({dieuKien})""", shipmentId);

    /// <summary>TC-58 (d) / TC-42 ④: mốc hãng trước <c>CreatedAtUtc</c> ⇒ vẫn xác nhận, <c>ProviderDeliveredAtUtc = NULL</c>, ĐÚNG 1 <c>Warning</c> có <c>ShipmentId</c>/<c>RunId</c>/hãng, không mã vận đơn, không payload.</summary>
    [Fact]
    public async Task TC58_d_moc_hang_truoc_CreatedAt__van_xac_nhan_moc_giao_NULL_dung_1_Warning()
    {
        var c = await VanDonAsync(ShipmentStatus.OutForDelivery, dangCho: ShipmentStatus.Delivered);   // CreatedAtUtc = now − 2 h
        await BoMappingAsync(c.Prov, xacNhanKetThuc: true);
        using var rig = Dung();
        rig.Doc(c.Prov, _ => Tt("delivered", DateTime.UtcNow.AddHours(-3)));
        var run = RunId();

        var (dto, err) = await DoiSoatAsync(rig, c, run);

        Assert.Null(err);
        Assert.Equal((ShipmentReconcileOutcome.Applied, ShipmentStatus.Delivered), (dto!.Outcome, dto.Status));
        Assert.Equal(1, await DemMocGiaoAsync(c.ShipmentId, "\"ConfirmedAtUtc\" is not null and \"ProviderDeliveredAtUtc\" is null"));
        Assert.Equal(1, await DemOutboxAsync("ShipmentDelivered", c.ShipmentId));
        var canhBao = Assert.Single(rig.Log.At(LogLevel.Warning), t => t.Contains(MocTruocLucTao, StringComparison.Ordinal));
        Assert.Contains(c.ShipmentId.ToString(), canhBao, StringComparison.Ordinal);
        Assert.Contains(run, canhBao, StringComparison.Ordinal);
        Assert.Contains(c.Prov, canhBao, StringComparison.Ordinal);
        Assert.DoesNotContain(c.Tracking!, canhBao, StringComparison.Ordinal);
        Assert.DoesNotContain("hasCarrierReason", canhBao, StringComparison.Ordinal);
    }

    /// <summary>TC-58 (a)(h) trên DB thật: cột = mốc hãng của lần xác nhận (không phải mốc webhook 10:05 đã áp trước), 0 <c>Warning</c> mốc giao.</summary>
    [Fact]
    public async Task TC58_a_h_moc_hop_le__cot_bang_moc_hang_0_Warning()
    {
        var m1005 = DateTime.UtcNow.AddHours(-1);
        var m1000 = m1005.AddMinutes(-5);
        var c = await VanDonAsync(ShipmentStatus.OutForDelivery, moc: m1005);
        await BoMappingAsync(c.Prov, xacNhanKetThuc: true);
        using var rig = Dung();
        rig.Doc(c.Prov, _ => Tt("delivered", m1000));

        var (dto, err) = await DoiSoatAsync(rig, c);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.Applied, dto!.Outcome);
        await using (var cmd = ha.Nguon.CreateCommand("""select "ProviderDeliveredAtUtc" from "ShpShipments" where "Id" = $1"""))
        {
            cmd.Parameters.AddWithValue(c.ShipmentId);
            var moc = Assert.IsType<DateTime>(await cmd.ExecuteScalarAsync());
            Assert.True(Math.Abs((moc - m1000).TotalMilliseconds) < 5, $"mốc giao {moc:O} ≠ mốc hãng {m1000:O}");
        }

        Assert.DoesNotContain(rig.Log.At(LogLevel.Warning), t => t.Contains(MocTruocLucTao, StringComparison.Ordinal));
    }

    /// <summary>TC-58 (e)(f): <c>Returned</c> và <c>Delivered</c> chưa được duyệt (nguồn <c>Pull</c>) ⇒ không mốc giao, 0 <c>ShipmentDeliveredEto</c>, 0 <c>Warning</c> mốc giao dù mốc hãng trước lúc tạo.</summary>
    [Theory]
    [InlineData(ShipmentStatus.Returning, "returned", true)]
    [InlineData(ShipmentStatus.OutForDelivery, "delivered", false)]
    public async Task TC58_e_f_Returned_va_Pull_Delivered__moc_giao_NULL_0_ETO_0_Warning(ShipmentStatus tu, string ma, bool co)
    {
        var c = await VanDonAsync(tu);
        await BoMappingAsync(c.Prov, xacNhanKetThuc: co);
        using var rig = Dung();
        rig.Doc(c.Prov, _ => Tt(ma, DateTime.UtcNow.AddHours(-3)));

        var (_, err) = await DoiSoatAsync(rig, c);

        Assert.Null(err);
        Assert.Equal(1, await DemMocGiaoAsync(c.ShipmentId, "\"ProviderDeliveredAtUtc\" is null"));
        Assert.Equal(0, await DemOutboxAsync("ShipmentDelivered", c.ShipmentId));
        Assert.DoesNotContain(rig.Log.At(LogLevel.Warning), t => t.Contains(MocTruocLucTao, StringComparison.Ordinal));
    }

    /// <summary>TC-54 (đích khác) / D-550 (2): đích KHÔNG kết thúc không đọc cờ — dòng <c>out</c> → <c>OutForDelivery</c> cờ <c>false</c> (mặc định) vẫn <c>Applied</c> như cũ, 0 cảnh báo "chưa duyệt".</summary>
    [Fact]
    public async Task TC54_D550_dich_khac_Delivered_Returned_khong_doc_co__InTransit_sang_OutForDelivery_van_Applied_0_canh_bao()
    {
        var c = await VanDonAsync(ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));
        await BoMappingAsync(c.Prov, xacNhanKetThuc: false);
        using var rig = Dung();
        rig.Doc(c.Prov, _ => Tt("out", DateTime.UtcNow));

        var (dto, err) = await DoiSoatAsync(rig, c);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.Applied, dto!.Outcome);
        Assert.Equal((int)ShipmentStatus.OutForDelivery, (await DocVanDonAsync(c.ShipmentId)).Status);
        Assert.DoesNotContain(rig.Log.At(LogLevel.Warning), t => t.Contains(MaChuaDuyet, StringComparison.Ordinal));
    }

    /// <summary>
    /// TC-54 (d) / D-550 (1): WEBHOOK không đọc cờ — dòng ánh xạ <c>delivered</c> có cờ <c>true</c> mà webhook <c>Delivered</c> (qua job nhặt lại) VẪN <c>PendingConfirmation</c>:
    /// <c>Status</c> giữ, chờ <c>Delivered</c>, 0 <c>ConfirmedAtUtc</c>, 0 ETO <c>Delivered</c>/<c>StatusChanged</c>.
    /// </summary>
    [Fact]
    public async Task TC54_BR004_D550_d_webhook_Delivered_voi_co_true__van_PendingConfirmation_0_ConfirmedAt_0_ETO()
    {
        var tenant = Guid.NewGuid();
        var c = await VanDonAsync(ShipmentStatus.OutForDelivery, tenant: tenant);
        await BoMappingAsync(c.Prov, xacNhanKetThuc: true);
        var evId = await SuKienAsync(c, "delivered", DateTime.UtcNow.AddMinutes(-30));
        using var rig = Dung();

        await rig.Retry.ChayAsync();

        Assert.Equal((int)ShipmentEventStatus.PendingConfirmation, await DemAsync("""select "Status" from "ShpShipmentEvents" where "Id" = $1""", evId));
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal((int)ShipmentStatus.OutForDelivery, vd.Status);
        Assert.Equal((int)ShipmentStatus.Delivered, vd.Cho);
        Assert.Null(vd.XacNhan);
        Assert.NotEqual((int)ShipmentStatusSource.Reconciliation, vd.Nguon);
        Assert.Equal(0, await DemOutboxAsync("ShipmentDelivered", c.ShipmentId));
        Assert.Equal(0, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
    }

    /// <summary>
    /// TC-55 (a)(b) / BR-004 / D-551 (C2): đối soát (cờ <c>true</c>) xác nhận <c>Delivered</c>/<c>Returned</c> khi mốc hãng 10:00 CŨ HƠN mốc đã áp 10:05 ⇒ KHÔNG bị #14 chặn: <c>Applied</c>,
    /// <c>ConfirmedAtUtc ≠ null</c>, 1 ETO (trước D-551: 0), mốc <c>LastProviderEventAtUtc</c> giữ 10:05 (không lùi).
    /// </summary>
    [Theory]
    [InlineData(ShipmentStatus.OutForDelivery, "delivered", ShipmentStatus.Delivered, "ShipmentDelivered")]
    [InlineData(ShipmentStatus.Returning, "returned", ShipmentStatus.Returned, "ShipmentReturned")]
    public async Task TC55_BR004_D551_C2_doi_soat_moc_hang_cu_hon_moc_da_ap__Applied_ConfirmedAt_1_ETO_moc_khong_lui(
        ShipmentStatus tu, string ma, ShipmentStatus dich, string tenEto)
    {
        var m1005 = DateTime.UtcNow.AddHours(-1);
        var m1000 = m1005.AddMinutes(-5);
        var c = await VanDonAsync(tu, moc: m1005);
        await BoMappingAsync(c.Prov, xacNhanKetThuc: true);
        using var rig = Dung();
        rig.Doc(c.Prov, _ => Tt(ma, m1000));

        var (dto, err) = await DoiSoatAsync(rig, c);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.Applied, dto!.Outcome);
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal((int)dich, vd.Status);
        Assert.Equal((int)ShipmentStatusSource.Reconciliation, vd.Nguon);
        Assert.NotNull(vd.XacNhan);
        Assert.True(vd.Moc is { } moc && Math.Abs((moc - m1005).TotalMilliseconds) < 5, "LastProviderEventAtUtc phải giữ mốc đã áp 10:05");
        Assert.Equal(1, await DemOutboxAsync(tenEto, c.ShipmentId));
    }

    /// <summary>TC-55 (d) (nguồn <c>Pull</c> vẫn chịu #14) ở tầng integration: cờ <c>false</c> + mốc hãng CŨ hơn mốc đã áp ⇒ <c>IgnoredStale</c>: không chờ, không xác nhận, 0 ETO, dòng sổ <c>IgnoredStale</c>.</summary>
    [Fact]
    public async Task TC55_BR004_D551_C2_d_co_false_va_moc_hang_cu__IgnoredStale_0_xac_nhan_0_ETO()
    {
        var m1005 = DateTime.UtcNow.AddHours(-1);
        var c = await VanDonAsync(ShipmentStatus.OutForDelivery, moc: m1005);
        await BoMappingAsync(c.Prov, xacNhanKetThuc: false);
        using var rig = Dung();
        rig.Doc(c.Prov, _ => Tt("delivered", m1005.AddMinutes(-5)));
        var run = RunId();

        var (dto, err) = await DoiSoatAsync(rig, c, run);

        Assert.Null(err);
        Assert.NotEqual(ShipmentReconcileOutcome.Applied, dto!.Outcome);
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal((int)ShipmentStatus.OutForDelivery, vd.Status);
        Assert.Null(vd.XacNhan);
        Assert.Null(vd.Cho);
        Assert.Equal(0, await DemOutboxAsync("ShipmentDelivered", c.ShipmentId));
        var dong = Assert.Single(await DocDongDoiSoatAsync(c.ShipmentId, run));
        Assert.Equal((int)ShipmentEventStatus.IgnoredStale, dong.Status);
    }

    /// <summary>
    /// TC-56 (a) mức DB / D-551 (A2): hãng báo mốc ở TƯƠNG LAI (+7 h, múi giờ VN quy nhầm UTC) ⇒ cột sổ <c>ProviderOccurredAtUtc</c> GIỮ NGUYÊN giá trị hãng (dấu vết append-only),
    /// nhưng mốc #14 bị kẹp ⇒ vận đơn <c>Applied</c> và <c>LastProviderEventAtUtc</c> KHÔNG nhảy sang tương lai (≤ lúc nhận); ĐÚNG 1 <c>Warning</c> "TƯƠNG LAI".
    /// </summary>
    [Fact]
    public async Task TC56_BR003_D551_A2_moc_hang_tuong_lai_7h__cot_so_giu_gia_tri_hang_moc_van_don_bi_kep_Applied_1_Warning()
    {
        var c = await VanDonAsync(ShipmentStatus.InTransit, moc: DateTime.UtcNow.AddHours(-1));
        await BoMappingAsync(c.Prov, xacNhanKetThuc: false);
        using var rig = Dung();
        var mocHang = DateTime.UtcNow.AddHours(7);
        rig.Doc(c.Prov, _ => Tt("out", mocHang));
        var run = RunId();

        var (dto, err) = await DoiSoatAsync(rig, c, run);

        Assert.Null(err);
        Assert.Equal(ShipmentReconcileOutcome.Applied, dto!.Outcome);
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal((int)ShipmentStatus.OutForDelivery, vd.Status);
        Assert.True(vd.Moc is { } moc && moc <= DateTime.UtcNow.AddMinutes(1), "mốc #14 phải bị kẹp về lúc nhận, không ở tương lai");
        var cot = await DemAsync("""select count(*) from "ShpShipmentEvents" where "ProviderEventId" = $1 and abs(extract(epoch from ("ProviderOccurredAtUtc" - $2::timestamptz))) < 0.01""",
            ShipmentEventKeys.Reconcile(run, c.ShipmentId), mocHang);
        Assert.Equal(1, cot);                                                       // cột sổ GIỮ nguyên giá trị hãng
        Assert.Single(rig.Log.At(LogLevel.Warning), t => t.Contains("TƯƠNG LAI", StringComparison.Ordinal));
    }

    /// <summary>
    /// TC-57 mức DB (BR-006, NFR-004, D-552 A1/D-553): webhook thật qua <c>ShipmentWebhookReceiver</c> mang <c>to_address{…}</c>, <c>names[…]</c>, <c>receiver{name,phone}</c> ⇒ cột <c>RawPayloadMasked</c> của <c>ShpShipmentEvents</c>
    /// KHÔNG chứa tên/địa chỉ/SĐT, vẫn là JSON hợp lệ, giữ <c>event_id</c>/<c>tracking</c>/<c>status</c>; sau khi job nhặt lại xử lý (B2) cột KHÔNG đổi (sổ append-only) và dòng <c>Applied</c>.
    /// </summary>
    [Fact]
    public async Task TC57_BR006_NFR004_D552_RawPayloadMasked_o_DB_khong_chua_ten_dia_chi_sdt_JSON_hop_le_giu_khoa_dinh_danh_va_khong_doi_sau_B2()
    {
        var tenant = Guid.NewGuid();
        var c = await VanDonAsync(ShipmentStatus.Created, tenant: tenant);
        await BoMappingAsync(c.Prov);
        var eventId = "EVT-QA-TC57-ABCDEF";                                          // không chuỗi số dài (masker che số dài ⇒ không dùng GUID hex làm khoá nhận dạng ở ca này); duy nhất theo (hãng ngẫu nhiên, mã sự kiện)
        var body = "{\"event_id\":\"" + eventId + "\",\"tracking\":\"" + c.Tracking + "\",\"status\":\"picked\"," +
                   "\"to_address\":{\"address\":\"12 Lê Lợi, Phường Bến Nghé\",\"name\":\"Nguyễn Văn A\"}," +
                   "\"names\":[\"Nguyễn Văn A\",\"Trần Thị B\"]," +
                   "\"receiver\":{\"name\":\"Nguyễn Văn A\",\"phone\":\"0912345678\"},\"cod_amount\":250000}";
        using var rig = Dung();
        WebhookReceiveResult kq;
        using (var scope = ha.Di.CreateScope())
        {
            var vao = new WebhookInbound(c.Prov, "tenant-qa", body, Encoding.UTF8.GetByteCount(body), VerifierQa.Ip, VerifierQa.Token, new Dictionary<string, string>());
            kq = await DungReceiver(scope.ServiceProvider, c.Prov, tenant, rig.Log).ReceiveAsync(vao);
        }

        Assert.True(kq.Accepted);
        var evId = Assert.NotNull(kq.ShipmentEventId);
        var truocB2 = await DocRawMaskedAsync(evId);
        AssertDaChe(truocB2, eventId);

        // B2: job nhặt lại xử lý dòng (quá hạn) ⇒ Applied; cột đã che KHÔNG đổi.
        rig.Clock.Moc = DateTime.UtcNow.AddMinutes(40);
        await rig.Retry.ChayAsync();
        Assert.Equal((int)ShipmentEventStatus.Applied, await DemAsync("""select "Status" from "ShpShipmentEvents" where "Id" = $1""", evId));
        Assert.Equal(truocB2, await DocRawMaskedAsync(evId));
    }

    private async Task<string> DocRawMaskedAsync(Guid evId)
    {
        await using var cmd = ha.Nguon.CreateCommand("""select "RawPayloadMasked" from "ShpShipmentEvents" where "Id" = $1""");
        cmd.Parameters.AddWithValue(evId);
        return (string)(await cmd.ExecuteScalarAsync())!;
    }

    private static void AssertDaChe(string raw, string eventId)
    {
        foreach (var pii in new[] { "Lê Lợi", "Bến Nghé", "Nguyễn Văn A", "Trần Thị B", "0912345678" })
            Assert.DoesNotContain(pii, raw, StringComparison.Ordinal);
        var json = System.Text.Json.Nodes.JsonNode.Parse(raw)!;                      // vẫn là JSON hợp lệ
        Assert.Equal(eventId, json["event_id"]!.GetValue<string>());
        Assert.StartsWith("TRK-", json["tracking"]!.GetValue<string>(), StringComparison.Ordinal);   // khoá nhận dạng còn (giá trị có thể bị che số dài)
        Assert.Equal("picked", json["status"]!.GetValue<string>());
    }
}
