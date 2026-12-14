using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text;
using eCommerce.Kernel.Observability;
using eCommerce.Messaging.Idempotency;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Shipments;
using eCommerce.ShippingHub.Webhooks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using Volo.Abp;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>Repo bọc: chạy một hành động ngay TRƯỚC <c>InsertAsync</c> (mô phỏng người khác chèn dòng mở SAU bước đọc của <c>ShipmentDiscrepancyWriter</c> — ca đua TC-42/TC-38).</summary>
public class QaHookRepoProxy : DispatchProxy
{
    public object Inner { get; set; } = default!;
    public Func<Task>? TruocInsert { get; set; }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        if (targetMethod is null)
            return null;
        if (targetMethod.Name == "InsertAsync" && TruocInsert is { } hook)
            hook().GetAwaiter().GetResult();
        try
        {
            return targetMethod.Invoke(Inner, args);
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
            throw;
        }
    }

    public static T Boc<T>(T inner, Func<Task> truocInsert)
        where T : class
    {
        var p = Create<T, QaHookRepoProxy>();
        var proxy = (QaHookRepoProxy)(object)p;
        proxy.Inner = inner;
        proxy.TruocInsert = truocInsert;
        return p;
    }
}

/// <summary>
/// `SHP-002` lát `W21-2c2` (phiên `N251`, vai `qa`, lượt 1) — <b>B2 (<c>ShipmentEventProcessor.ProcessAsync</c>) trên hạ tầng THẬT</b>: Host ABP trong tiến trình + PostgreSQL 17 + Redis 7 của Testcontainers
/// (`LoyaltyHostFixture`; KHÔNG đụng DB dev), DB sinh bằng `DbMigrator` thật (trigger append-only, CHECK BR-004, unique index). Processor, mapper, writer, repo, UoW, `IIdempotencyGuard`, khoá Redis, outbox, Setting đều THẬT;
/// chỉ thêm các lớp BỌC ghi nhận (log/metric/tên khoá xin) và hai cái bọc cố ý để dựng ca đua (guard chèn đối thủ trước khi áp ⇒ `xmin` lệch; repo chèn dòng mở trước `INSERT` lệch).
/// Mỗi ca dùng mã hãng NGẪU NHIÊN ⇒ mapping/vận đơn/khoá guard không đụng ca khác. Phủ: TC-01, 04, 09, 10, 11, 12, 17, 22, 26, 34, 35, 36, 44, 47, 52 + phần B2 của TC-42.
/// </summary>
[Collection("loyalty-host")]
public class ShippingHubWebhookB2HostTests(LoyaltyHostFixture ha)
{
    private const string Err0205 = "eCommerce:Shipping:0205";
    private const string Err0210 = "eCommerce:Shipping:0210";
    private static readonly Guid TenantA = Guid.Parse("a1a1a1a1-0000-4000-8000-0000000000a1");
    private static readonly Guid TenantB = Guid.Parse("b1b1b1b1-0000-4000-8000-0000000000b1");

    // ═════════════════════════ hạ tầng ghi nhận ═════════════════════════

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
        private readonly Meter _meter = new("qa-shp002-b2-" + Guid.NewGuid().ToString("N"));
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

    /// <summary>Bọc khoá Redis THẬT, ghi tên khoá được xin (TC-44/TC-47). Không đổi hành vi khoá.</summary>
    private sealed class KhoaGhi(IAbpDistributedLock inner) : IAbpDistributedLock
    {
        public ConcurrentQueue<(string Ten, TimeSpan ChoToiDa)> DaXin { get; } = new();

        public Task<IAbpDistributedLockHandle?> TryAcquireAsync(string name, TimeSpan timeout = default, CancellationToken cancellationToken = default)
        {
            DaXin.Enqueue((name, timeout));
            return inner.TryAcquireAsync(name, timeout, cancellationToken);
        }
    }

    /// <summary>Bọc guard THẬT: chạy <paramref name="truocXuLy"/> NGAY TRƯỚC thân <c>xuLy</c> (sau khi processor đã đọc vận đơn) — dựng đối thủ ghi vận đơn ⇒ <c>xmin</c> lệch (E7).</summary>
    private sealed class GuardChen(IIdempotencyGuard inner, Func<Task> truocXuLy) : IIdempotencyGuard
    {
        public Task<IdempotencyOutcome> ThucThiAsync(IdempotencyKey key, string? payloadJson, Func<CancellationToken, Task<string?>> xuLy, CancellationToken cancellationToken = default)
            => inner.ThucThiAsync(key, payloadJson, async t =>
            {
                await truocXuLy();
                return await xuLy(t);
            }, cancellationToken);
    }

    private sealed class VerifierLyDo(string prov, string? reason, bool nem = false) : IShipmentWebhookVerifier
    {
        public string ProviderCode => prov;

        public Task<WebhookVerificationResult> VerifyAsync(WebhookVerificationContext context, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ProviderShipmentEvent> ParseAsync(string rawBody, CancellationToken cancellationToken = default)
            => nem ? throw new InvalidOperationException("parse hỏng (qa)") : Task.FromResult(new ProviderShipmentEvent(null, null, null, null, null, null, reason));
    }

    private sealed class FactoryGia(IShipmentWebhookVerifier? v) : IShipmentWebhookVerifierFactory
    {
        public IShipmentWebhookVerifier? TryGet(string providerCode) => v;
    }

    private sealed class Tuy
    {
        public IAbpDistributedLock? Lock { get; init; }
        public Func<IIdempotencyGuard, IIdempotencyGuard>? Guard { get; init; }
        public IShipmentWebhookVerifierFactory? Verifiers { get; init; }
        public Func<IRepository<ShipmentDiscrepancy, Guid>, IRepository<ShipmentDiscrepancy, Guid>>? DiscRepo { get; init; }
    }

    private sealed class Chay : IDisposable
    {
        public DoLoi Log { get; } = new();
        public DoMetric Metric { get; } = new();
        public KhoaGhi Lock { get; set; } = default!;
        public ShipmentEventProcessOutcome? Outcome { get; set; }
        public Exception? Error { get; set; }

        public void Dispose() => Metric.Dispose();
    }

    /// <summary>Chạy <c>ProcessAsync</c> THẬT dưới <c>CurrentTenant.Change(tenant)</c> (bên gọi tự đổi tenant — arch §2.3); bắt ngoại lệ vào <see cref="Chay.Error"/>.</summary>
    private async Task<Chay> ChayAsync(Guid? tenant, Guid eventId, Tuy? tuy = null)
    {
        using var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        var cur = sp.GetRequiredService<ICurrentTenant>();
        var kq = new Chay();
        kq.Lock = new KhoaGhi(tuy?.Lock ?? sp.GetRequiredService<IAbpDistributedLock>());
        var exec = sp.GetRequiredService<IAsyncQueryableExecuter>();
        var uow = sp.GetRequiredService<IUnitOfWorkManager>();
        var discRepo = sp.GetRequiredService<IRepository<ShipmentDiscrepancy, Guid>>();
        if (tuy?.DiscRepo is { } fr)
            discRepo = fr(discRepo);
        var guard = sp.GetRequiredService<IIdempotencyGuard>();
        if (tuy?.Guard is { } fg)
            guard = fg(guard);

        var mapper = new CarrierStatusMapper(sp.GetRequiredService<IRepository<CarrierStatusMapping, Guid>>(), exec, cur);
        var writer = new ShipmentDiscrepancyWriter(discRepo, exec, uow, new LogGom<ShipmentDiscrepancyWriter>(kq.Log), kq.Metric.Metrics);
        var processor = new ShipmentEventProcessor(
            sp.GetRequiredService<IRepository<ShipmentEvent, Guid>>(),
            sp.GetRequiredService<IRepository<Shipment, Guid>>(),
            exec,
            uow,
            kq.Lock,
            guard,
            mapper,
            writer,
            tuy?.Verifiers ?? sp.GetRequiredService<IShipmentWebhookVerifierFactory>(),
            sp.GetRequiredService<IDistributedEventBus>(),
            sp.GetRequiredService<IGuidGenerator>(),
            sp.GetRequiredService<IClock>(),
            sp.GetRequiredService<ISettingProvider>(),
            new LogGom<ShipmentEventProcessor>(kq.Log),
            kq.Metric.Metrics);

        using (cur.Change(tenant))
        {
            try
            {
                kq.Outcome = await processor.ProcessAsync(eventId);
            }
            catch (Exception ex)
            {
                kq.Error = ex;
            }
        }

        return kq;
    }

    // ═════════════════════════ gieo dữ liệu (SQL thô cho vận đơn/mapping; entity cho sự kiện) ═════════════════════════

    private sealed record Ctx(string Prov, Guid? Tenant, Guid OrderId, Guid ShipmentId, string Tracking);

    private static string MaHang() => "q" + Guid.NewGuid().ToString("N")[..10];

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

    private async Task<Ctx> VanDonAsync(ShipmentStatus status, Guid? tenant = null, string? prov = null, DateTime? mocCuoi = null, ShipmentStatus? dangCho = null, string? tracking = null)
    {
        var c = new Ctx(prov ?? MaHang(), tenant, Guid.NewGuid(), Guid.NewGuid(), tracking ?? "TRK-" + Guid.NewGuid().ToString("N")[..12]);
        var laCuoi = status is ShipmentStatus.Delivered or ShipmentStatus.Returned;
        var nguon = laCuoi ? ShipmentStatusSource.Reconciliation : status is ShipmentStatus.Created or ShipmentStatus.Cancelled ? ShipmentStatusSource.Command : ShipmentStatusSource.Webhook;
        await ExecAsync("""
            insert into "ShpShipments"
              ("Id","TenantId","OrderId","Generation","ProviderCode","ClientOrderCode","ProviderTrackingCode","Status","StatusSource","ConfirmedAtUtc","ReconcileAttemptCount",
               "CodAmount","CodCurrency","ShippingFee","ShippingFeeCurrency","SubmitAttemptCount","CreatedAtUtc","LastProviderEventAtUtc","PendingConfirmStatus")
            values ($1,$2::uuid,$3,1,$4,$5,$6,$7,$8,$9::timestamptz,0,250000,'VND',25000,'VND',1,now(),$10::timestamptz,$11::int)
            """,
            c.ShipmentId, tenant, c.OrderId, c.Prov, "C-" + c.ShipmentId.ToString("N"), c.Tracking, (int)status, (int)nguon,
            laCuoi ? DateTime.UtcNow.AddHours(-1) : null, mocCuoi, dangCho is null ? null : (int)dangCho.Value);
        return c;
    }

    private Task MappingAsync(string prov, string code, ShipmentStatus dich, Guid? tenant = null, DateOnly? tu = null, DateOnly? den = null)
        => ExecAsync("""
            insert into "ShpCarrierStatusMappings"
              ("Id","TenantId","ProviderCode","ProviderStatusCode","InternalStatus","IsConfirmedByCarrier","Note","EffectiveFrom","EffectiveTo","ApprovedBy","ApprovedAtUtc")
            values ($1,$2::uuid,$3,$4,$5,false,null,$6,$7::date,null,null)
            """,
            Guid.NewGuid(), tenant, prov, code, (int)dich, tu ?? new DateOnly(2020, 1, 1), den);

    /// <summary>Bộ mapping dùng chung (TenantId NULL) của hãng — mã thô tiếng giả để không đụng seed thật.</summary>
    private async Task BoMappingAsync(string prov)
    {
        foreach (var (ma, dich) in new (string, ShipmentStatus)[]
                 {
                     ("picked", ShipmentStatus.PickedUp), ("transit", ShipmentStatus.InTransit), ("out", ShipmentStatus.OutForDelivery), ("failed", ShipmentStatus.DeliveryFailed),
                     ("redeliver", ShipmentStatus.Redelivery), ("returning", ShipmentStatus.Returning), ("delivered", ShipmentStatus.Delivered), ("returned", ShipmentStatus.Returned),
                     ("cancel", ShipmentStatus.Cancelled),
                 })
            await MappingAsync(prov, ma, dich);
    }

    private async Task<Guid> SuKienAsync(Ctx c, string maThoCuaHang, DateTime? xayRa = null, string? correlation = null, string? tracking = null, string? eventId = null)
    {
        using var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        var cur = sp.GetRequiredService<ICurrentTenant>();
        var raw = "{\"event_id\":\"" + (eventId ?? "x") + "\",\"status\":\"" + maThoCuaHang + "\"}";
        var ev = new ShipmentEvent(
            Guid.NewGuid(), c.Tenant, c.Prov, eventId ?? "EVT-" + Guid.NewGuid().ToString("N"), tracking ?? c.Tracking, maThoCuaHang,
            xayRa ?? DateTime.UtcNow.AddSeconds(-30), DateTime.UtcNow.AddSeconds(-20), CanonicalJsonHasher.Bam(raw), CanonicalJsonHasher.PhienBanHienHanh, raw, "198.51.100.7", correlation);
        using (cur.Change(c.Tenant))
        {
            using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
            await sp.GetRequiredService<IRepository<ShipmentEvent, Guid>>().InsertAsync(ev, autoSave: true);
            await uow.CompleteAsync();
        }

        return ev.Id;
    }

    // ═════════════════════════ đọc trạng thái ═════════════════════════

    private sealed record VD(int Status, int Nguon, int? Cho, DateTime? XacNhan, DateTime? Moc, string? MaThoHang, int ReconcileAttempts);

    private async Task<VD> DocVanDonAsync(Guid id)
    {
        await using var cmd = ha.Nguon.CreateCommand("""select "Status","StatusSource","PendingConfirmStatus","ConfirmedAtUtc","LastProviderEventAtUtc","ProviderStatusCode","ReconcileAttemptCount" from "ShpShipments" where "Id" = $1""");
        cmd.Parameters.AddWithValue(id);
        await using var r = await cmd.ExecuteReaderAsync();
        Assert.True(await r.ReadAsync());
        return new VD(r.GetInt32(0), r.GetInt32(1), r.IsDBNull(2) ? null : r.GetInt32(2), r.IsDBNull(3) ? null : r.GetDateTime(3), r.IsDBNull(4) ? null : r.GetDateTime(4), r.IsDBNull(5) ? null : r.GetString(5), r.GetInt32(6));
    }

    private sealed record ED(int Status, int Attempts, string? FailureCode, int? Mapped, DateTime? ProcessedAtUtc);

    private async Task<ED> DocSuKienAsync(Guid id)
    {
        await using var cmd = ha.Nguon.CreateCommand("""select "Status","AttemptCount","FailureCode","MappedStatus","ProcessedAtUtc" from "ShpShipmentEvents" where "Id" = $1""");
        cmd.Parameters.AddWithValue(id);
        await using var r = await cmd.ExecuteReaderAsync();
        Assert.True(await r.ReadAsync());
        return new ED(r.GetInt32(0), r.GetInt32(1), r.IsDBNull(2) ? null : r.GetString(2), r.IsDBNull(3) ? null : r.GetInt32(3), r.IsDBNull(4) ? null : r.GetDateTime(4));
    }

    private sealed record LD(int Kind, int Expected, int? Actual, string RunId, DateTime LastSeen, DateTime? Resolved);

    private async Task<List<LD>> DocLechAsync(Guid shipmentId)
    {
        var kq = new List<LD>();
        await using var cmd = ha.Nguon.CreateCommand("""select "Kind","ExpectedStatus","ActualStatus","RunId","LastSeenAtUtc","ResolvedAtUtc" from "ShpDiscrepancies" where "ShipmentId" = $1 order by "DetectedAtUtc","Id" """);
        cmd.Parameters.AddWithValue(shipmentId);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            kq.Add(new LD(r.GetInt32(0), r.GetInt32(1), r.IsDBNull(2) ? null : r.GetInt32(2), r.GetString(3), r.GetDateTime(4), r.IsDBNull(5) ? null : r.GetDateTime(5)));
        return kq;
    }

    private Task<long> DemOutboxAsync(string tenEto, Guid shipmentId)
        => DemAsync("""select count(*) from "AbpEventOutbox" where "EventName" ilike $1 and convert_from("EventData", 'UTF8') ilike $2""", "%" + tenEto + "%", "%" + shipmentId + "%");

    private Task<long> DemGuardAsync(string prov, string eventId)
        => DemAsync("""select count(*) from "MsgIdempotencyRecords" where "Scope" = $1 and "KeyValue" = $2""", "shipping:webhook:" + prov, eventId);

    private async Task<string> EventIdAsync(Guid id)
    {
        await using var cmd = ha.Nguon.CreateCommand("""select "ProviderEventId" from "ShpShipmentEvents" where "Id" = $1""");
        cmd.Parameters.AddWithValue(id);
        return (string)(await cmd.ExecuteScalarAsync())!;
    }

    private static PostgresException? TimPg(Exception? ex)
    {
        for (var e = ex; e is not null; e = e.InnerException)
        {
            if (e is PostgresException pg)
                return pg;
        }

        return null;
    }

    // ═════════════════════════ TC-01 — webhook hợp lệ áp dụng được trạng thái ═════════════════════════

    /// <summary>
    /// TC-01 (BR-001, BR-002; trên PostgreSQL thật): vận đơn `Created` + sự kiện `picked` ⇒ `Applied`; `Status = PickedUp`, `StatusSource = Webhook`, dòng sự kiện `Applied` (+ `MappedStatus`, `ProcessedAtUtc`),
    /// ĐÚNG 1 ETO `ShipmentStatusChanged` trong outbox (0 Delivered/Returned), 1 bản ghi guard, metric `applied`; vận đơn `Created` ⇒ xin ĐÚNG 1 khoá `shipment-create` của (tenant, đơn), chờ 0.
    /// </summary>
    [Fact]
    public async Task TC01_BR001_BR002_Created_picked__Applied_PickedUp_dong_Applied_1_ETO_outbox_1_guard_xin_dung_khoa_shipment_create()
    {
        var c = await VanDonAsync(ShipmentStatus.Created);
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, "picked", correlation: "corr-tc01");

        using var kq = await ChayAsync(c.Tenant, evId);

        Assert.Null(kq.Error);
        Assert.Equal(ShipmentEventProcessOutcome.Applied, kq.Outcome);
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal((int)ShipmentStatus.PickedUp, vd.Status);
        Assert.Equal((int)ShipmentStatusSource.Webhook, vd.Nguon);
        Assert.Equal("picked", vd.MaThoHang);
        Assert.NotNull(vd.Moc);
        Assert.Null(vd.Cho);
        var ed = await DocSuKienAsync(evId);
        Assert.Equal((int)ShipmentEventStatus.Applied, ed.Status);
        Assert.Equal((int)ShipmentStatus.PickedUp, ed.Mapped);
        Assert.NotNull(ed.ProcessedAtUtc);
        Assert.Null(ed.FailureCode);
        Assert.Equal(0, ed.Attempts);
        Assert.Equal(1, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        Assert.Equal(0, await DemOutboxAsync("ShipmentDelivered", c.ShipmentId));
        Assert.Equal(0, await DemOutboxAsync("ShipmentReturned", c.ShipmentId));
        Assert.Equal(1, await DemGuardAsync(c.Prov, await EventIdAsync(evId)));
        Assert.Equal(1, kq.Metric.Sum("shipping_webhook_received_total", ("provider", c.Prov), ("result", "applied")));
        var xin = Assert.Single(kq.Lock.DaXin);
        Assert.Equal(ShippingHubLockKeys.ShipmentCreate(c.Tenant, c.OrderId), xin.Ten);
        Assert.Equal(TimeSpan.Zero, xin.ChoToiDa);
        Assert.Empty(kq.Log.At(LogLevel.Error));
    }

    /// <summary>Dòng đã hấp thụ (≠ Received) ⇒ `AlreadyProcessed`, 0 ghi thêm (không xin khoá, không ETO thêm, không guard thêm).</summary>
    [Fact]
    public async Task TC01_BR002_chay_lai_dong_da_Applied__AlreadyProcessed_0_ghi_them()
    {
        var c = await VanDonAsync(ShipmentStatus.Created);
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, "picked");
        using var lan1 = await ChayAsync(c.Tenant, evId);
        Assert.Equal(ShipmentEventProcessOutcome.Applied, lan1.Outcome);

        using var lan2 = await ChayAsync(c.Tenant, evId);

        Assert.Equal(ShipmentEventProcessOutcome.AlreadyProcessed, lan2.Outcome);
        Assert.Empty(lan2.Lock.DaXin);
        Assert.Equal(1, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        Assert.Equal(1, await DemGuardAsync(c.Prov, await EventIdAsync(evId)));
        Assert.Equal(0, lan2.Metric.Sum("shipping_webhook_received_total"));
    }

    // ═════════════════════════ TC-04 — webhook Delivered KHÔNG đóng đơn (BR-004) ═════════════════════════

    [Fact]
    public async Task TC04_BR004_webhook_Delivered_khong_doi_Status__PendingConfirmStatus_Delivered_dong_PendingConfirmation_0_ETO_Delivered()
    {
        var c = await VanDonAsync(ShipmentStatus.OutForDelivery);
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, "delivered");

        using var kq = await ChayAsync(c.Tenant, evId);

        Assert.Null(kq.Error);
        Assert.Equal(ShipmentEventProcessOutcome.PendingConfirmation, kq.Outcome);
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal((int)ShipmentStatus.OutForDelivery, vd.Status);          // GIỮ NGUYÊN
        Assert.Equal((int)ShipmentStatus.Delivered, vd.Cho);
        Assert.Null(vd.XacNhan);
        Assert.Equal((int)ShipmentStatusSource.Webhook, vd.Nguon);
        var ed = await DocSuKienAsync(evId);
        Assert.Equal((int)ShipmentEventStatus.PendingConfirmation, ed.Status);
        Assert.Equal((int)ShipmentStatus.Delivered, ed.Mapped);
        Assert.Equal(0, await DemOutboxAsync("ShipmentDelivered", c.ShipmentId));
        Assert.Equal(0, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));      // Status không đổi ⇒ 0 ETO nào
        Assert.Equal(0, await DemOutboxAsync("ShipmentReturned", c.ShipmentId));
        Assert.Equal(1, kq.Metric.Sum("shipping_webhook_received_total", ("provider", c.Prov), ("result", "pending_confirmation")));
        Assert.Empty(kq.Lock.DaXin);                                                       // OutForDelivery ≠ Created ⇒ không xin khoá
    }

    // ═════════════════════════ TC-09 / TC-11 — chuyển sai, hấp thụ ═════════════════════════

    /// <summary>
    /// TC-09 (BR-003): `Returned` + webhook `InTransit` ⇒ dòng `Rejected` + `0205` + log `Error` (có ghi vết) + `Discrepancy(StatusMismatch)`; vận đơn KHÔNG đổi.
    /// 📌 docDeviation chờ `ba`: SRS ghi "BusinessException 0205"; as-built `ProcessAsync` BẮT lỗi domain TRONG `xuLy` và TRẢ `Rejected` (dòng `Rejected` phải commit) — KHÔNG ném ra ngoài. Khoá hành vi as-built.
    /// </summary>
    [Fact]
    public async Task TC09_BR003_Returned_va_webhook_InTransit__dong_Rejected_0205_log_Error_Discrepancy_StatusMismatch_van_don_nguyen()
    {
        var c = await VanDonAsync(ShipmentStatus.Returned);
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, "transit", correlation: "corr-tc09");
        var truoc = await DocVanDonAsync(c.ShipmentId);

        using var kq = await ChayAsync(c.Tenant, evId);

        Assert.Null(kq.Error);
        Assert.Equal(ShipmentEventProcessOutcome.Rejected, kq.Outcome);
        Assert.Equal(truoc, await DocVanDonAsync(c.ShipmentId));
        var ed = await DocSuKienAsync(evId);
        Assert.Equal((int)ShipmentEventStatus.Rejected, ed.Status);
        Assert.Equal(Err0205, ed.FailureCode);
        Assert.Equal((int)ShipmentStatus.InTransit, ed.Mapped);
        Assert.Equal(0, ed.Attempts);
        var lech = Assert.Single(await DocLechAsync(c.ShipmentId));
        Assert.Equal((int)ShipmentDiscrepancyKind.StatusMismatch, lech.Kind);
        Assert.Equal((int)ShipmentStatus.Returned, lech.Expected);
        Assert.Equal((int)ShipmentStatus.InTransit, lech.Actual);
        Assert.Equal("evt:" + evId, lech.RunId);
        Assert.Null(lech.Resolved);
        var loi = Assert.Single(kq.Log.At(LogLevel.Error));
        Assert.Contains(Err0205, loi, StringComparison.Ordinal);
        Assert.Contains("CorrelationId=corr-tc09", loi, StringComparison.Ordinal);
        Assert.Equal(1, await DemOutboxAsync("ShipmentDiscrepancyFound", c.ShipmentId));
        Assert.Equal(0, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        Assert.Equal(1, kq.Metric.Sum("shipping_webhook_received_total", ("provider", c.Prov), ("result", "rejected")));
        Assert.Equal(1, kq.Metric.Sum("shipping_reconcile_discrepancy_total", ("provider", c.Prov)));
    }

    /// <summary>
    /// TC-11 (BR-003, BR-013): `Delivered` (hấp thụ) + webhook `InTransit` ⇒ `0205` + `Discrepancy` (1 ETO); sự kiện thứ HAI cùng loại lệch ⇒ writer THẤY LẠI dòng mở (`LastSeenAtUtc` dời, KHÔNG dòng mới, KHÔNG ETO thứ hai).
    /// </summary>
    [Fact]
    public async Task TC11_BR003_BR013_Delivered_hap_thu__0205_va_Discrepancy__su_kien_thu_hai_chi_MarkSeen_khong_dong_moi_khong_ETO()
    {
        var c = await VanDonAsync(ShipmentStatus.Delivered);
        await BoMappingAsync(c.Prov);
        var ev1 = await SuKienAsync(c, "transit");
        using var k1 = await ChayAsync(c.Tenant, ev1);
        Assert.Equal(ShipmentEventProcessOutcome.Rejected, k1.Outcome);
        var lech1 = Assert.Single(await DocLechAsync(c.ShipmentId));
        Assert.Equal((int)ShipmentStatus.Delivered, lech1.Expected);
        Assert.Equal((int)ShipmentStatus.InTransit, lech1.Actual);
        Assert.Equal(1, await DemOutboxAsync("ShipmentDiscrepancyFound", c.ShipmentId));

        await Task.Delay(50);
        var ev2 = await SuKienAsync(c, "transit");
        using var k2 = await ChayAsync(c.Tenant, ev2);

        Assert.Equal(ShipmentEventProcessOutcome.Rejected, k2.Outcome);
        var lech2 = Assert.Single(await DocLechAsync(c.ShipmentId));            // vẫn 1 dòng
        Assert.Equal(lech1.RunId, lech2.RunId);                                   // dòng gốc (RunId của sự kiện 1)
        Assert.True(lech2.LastSeen > lech1.LastSeen, "LastSeenAtUtc phải dời khi thấy lại lệch đang mở");
        Assert.Equal(1, await DemOutboxAsync("ShipmentDiscrepancyFound", c.ShipmentId));   // KHÔNG phát lại (BR-013)
        Assert.Equal(0, k2.Metric.Sum("shipping_reconcile_discrepancy_total"));            // metric chỉ cho lệch MỚI
        Assert.Equal((int)ShipmentEventStatus.Rejected, (await DocSuKienAsync(ev2)).Status);
        Assert.Equal((int)ShipmentStatus.Delivered, (await DocVanDonAsync(c.ShipmentId)).Status);
    }

    // ═════════════════════════ TC-10 — đến muộn ═════════════════════════

    [Fact]
    public async Task TC10_BR003_su_kien_den_muon__IgnoredStale_khong_nem_log_Information_metric_0_ETO_van_don_nguyen()
    {
        var moc = DateTime.UtcNow.AddMinutes(-1);
        var c = await VanDonAsync(ShipmentStatus.InTransit, mocCuoi: moc);
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, "picked", xayRa: DateTime.UtcNow.AddMinutes(-10));
        var truoc = await DocVanDonAsync(c.ShipmentId);

        using var kq = await ChayAsync(c.Tenant, evId);

        Assert.Null(kq.Error);
        Assert.Equal(ShipmentEventProcessOutcome.IgnoredStale, kq.Outcome);
        Assert.Equal(truoc, await DocVanDonAsync(c.ShipmentId));
        var ed = await DocSuKienAsync(evId);
        Assert.Equal((int)ShipmentEventStatus.IgnoredStale, ed.Status);
        Assert.Null(ed.FailureCode);
        Assert.Contains(kq.Log.At(LogLevel.Information), t => t.Contains("IgnoredStale", StringComparison.Ordinal));
        Assert.Empty(kq.Log.At(LogLevel.Error));
        Assert.Equal(1, kq.Metric.Sum("shipping_webhook_received_total", ("provider", c.Prov), ("result", "stale")));
        Assert.Equal(0, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        Assert.Empty(await DocLechAsync(c.ShipmentId));
    }

    // ═════════════════════════ Unchanged (#17 — cùng trạng thái) ═════════════════════════

    [Fact]
    public async Task BR003_hang_bao_cung_trang_thai__Unchanged_dong_Applied_0_ETO_0_Discrepancy_khong_nem()
    {
        var c = await VanDonAsync(ShipmentStatus.InTransit, mocCuoi: DateTime.UtcNow.AddMinutes(-5));
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, "transit");

        using var kq = await ChayAsync(c.Tenant, evId);

        Assert.Null(kq.Error);
        Assert.Equal(ShipmentEventProcessOutcome.Unchanged, kq.Outcome);
        Assert.Equal((int)ShipmentEventStatus.Applied, (await DocSuKienAsync(evId)).Status);
        Assert.Equal((int)ShipmentStatus.InTransit, (await DocVanDonAsync(c.ShipmentId)).Status);
        Assert.Equal(0, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        Assert.Empty(await DocLechAsync(c.ShipmentId));
        Assert.Contains(kq.Log.At(LogLevel.Information), t => t.Contains("cùng trạng thái", StringComparison.Ordinal));
        Assert.Equal(1, kq.Metric.Sum("shipping_webhook_received_total", ("result", "applied")));
    }

    // ═════════════════════════ TC-12 — E7 (xmin lệch) ═════════════════════════

    private Task DoiThuAsync(Guid shipmentId, ShipmentStatus status, DateTime moc)
        => ExecAsync("""update "ShpShipments" set "Status" = $2, "LastProviderEventAtUtc" = $3, "ProviderStatusCode" = 'rival' where "Id" = $1""", shipmentId, (int)status, moc);

    private Task ChamVanDonAsync(Guid shipmentId)
        => ExecAsync("""update "ShpShipments" set "ReconcileAttemptCount" = "ReconcileAttemptCount" + 1 where "Id" = $1""", shipmentId);

    /// <summary>
    /// TC-12 (BR-003, E7), ca 1 — "PickedUp thắng": vận đơn `Created`, sự kiện `transit`; ĐỐI THỦ ghi `PickedUp` sau khi processor đã đọc ⇒ `xmin` lệch ⇒ NÉM `0205` (rollback), dòng GIỮ `Received`, `AttemptCount = 1`
    /// (KHÔNG `Rejected`), 0 ETO, 0 guard còn lại; nhặt lại (gọi thẳng `ProcessAsync`) đọc trạng thái mới ⇒ `Applied`, `Status = InTransit`.
    /// </summary>
    [Fact]
    public async Task TC12_BR003_E7_doi_thu_ghi_PickedUp_giua_chung__NEM_0205_giu_Received_AttemptCount_1__nhat_lai_Applied_InTransit()
    {
        var c = await VanDonAsync(ShipmentStatus.Created);
        await BoMappingAsync(c.Prov);
        var t1 = DateTime.UtcNow.AddMinutes(-5);
        var evB = await SuKienAsync(c, "transit", xayRa: DateTime.UtcNow.AddMinutes(-1));
        var tuy = new Tuy { Guard = g => new GuardChen(g, () => DoiThuAsync(c.ShipmentId, ShipmentStatus.PickedUp, t1)) };

        using var lan1 = await ChayAsync(c.Tenant, evB, tuy);

        var bex = Assert.IsType<BusinessException>(lan1.Error);
        Assert.Equal(Err0205, bex.Code);
        Assert.Null(lan1.Outcome);
        var ed1 = await DocSuKienAsync(evB);
        Assert.Equal((int)ShipmentEventStatus.Received, ed1.Status);              // KHÔNG Rejected
        Assert.Equal(1, ed1.Attempts);
        Assert.Null(ed1.ProcessedAtUtc);
        var vd1 = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal((int)ShipmentStatus.PickedUp, vd1.Status);                   // đối thủ thắng, ta rollback
        Assert.Equal("rival", vd1.MaThoHang);
        Assert.Equal(0, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        Assert.Equal(0, await DemGuardAsync(c.Prov, await EventIdAsync(evB)));    // guard rollback cùng giao dịch

        using var lan2 = await ChayAsync(c.Tenant, evB);

        Assert.Null(lan2.Error);
        Assert.Equal(ShipmentEventProcessOutcome.Applied, lan2.Outcome);
        Assert.Equal((int)ShipmentStatus.InTransit, (await DocVanDonAsync(c.ShipmentId)).Status);
        var ed2 = await DocSuKienAsync(evB);
        Assert.Equal((int)ShipmentEventStatus.Applied, ed2.Status);
        Assert.Equal(1, ed2.Attempts);                                            // lịch sử lần lỗi giữ lại
        Assert.Equal(1, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
    }

    /// <summary>TC-12 ca 2 — "InTransit thắng (nhảy #16)": sự kiện `picked` (cũ hơn) thua ⇒ nhặt lại ⇒ `IgnoredStale`; `Status` cuối `InTransit`.</summary>
    [Fact]
    public async Task TC12_BR003_E7_doi_thu_nhay_InTransit__NEM_0205_giu_Received__nhat_lai_IgnoredStale_Status_cuoi_InTransit()
    {
        var c = await VanDonAsync(ShipmentStatus.Created);
        await BoMappingAsync(c.Prov);
        var evA = await SuKienAsync(c, "picked", xayRa: DateTime.UtcNow.AddMinutes(-5));
        var tuy = new Tuy { Guard = g => new GuardChen(g, () => DoiThuAsync(c.ShipmentId, ShipmentStatus.InTransit, DateTime.UtcNow.AddMinutes(-1))) };

        using var lan1 = await ChayAsync(c.Tenant, evA, tuy);

        Assert.Equal(Err0205, Assert.IsType<BusinessException>(lan1.Error).Code);
        var ed1 = await DocSuKienAsync(evA);
        Assert.Equal((int)ShipmentEventStatus.Received, ed1.Status);
        Assert.Equal(1, ed1.Attempts);

        using var lan2 = await ChayAsync(c.Tenant, evA);

        Assert.Equal(ShipmentEventProcessOutcome.IgnoredStale, lan2.Outcome);
        Assert.Equal((int)ShipmentEventStatus.IgnoredStale, (await DocSuKienAsync(evA)).Status);
        Assert.Equal((int)ShipmentStatus.InTransit, (await DocVanDonAsync(c.ShipmentId)).Status);
        Assert.Equal(0, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
    }

    /// <summary>
    /// TC-12 ca 3 — chạm trần `MaxEventProcessAttempts` (mặc định 5; so `>=`): 4 lần đầu NÉM `0205` + `Received` + đếm 1..4; lần 5 ⇒ `RejectedExhausted`: dòng `Rejected` + `0205`, `AttemptCount = 5`, log `Error`, metric `rejected`;
    /// sau đó nhặt lại ⇒ `AlreadyProcessed` (không lặp mãi).
    /// </summary>
    [Fact]
    public async Task TC12_BR003_E7_cham_tran_MaxEventProcessAttempts_5__4_lan_NEM_giu_Received_lan_5_Rejected_0205_AttemptCount_5()
    {
        var c = await VanDonAsync(ShipmentStatus.PickedUp);
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, "transit");
        var tuy = new Tuy { Guard = g => new GuardChen(g, () => ChamVanDonAsync(c.ShipmentId)) };

        for (var i = 1; i <= 4; i++)
        {
            using var kq = await ChayAsync(c.Tenant, evId, tuy);
            Assert.Equal(Err0205, Assert.IsType<BusinessException>(kq.Error).Code);
            var ed = await DocSuKienAsync(evId);
            Assert.Equal((int)ShipmentEventStatus.Received, ed.Status);
            Assert.Equal(i, ed.Attempts);
        }

        using var cuoi = await ChayAsync(c.Tenant, evId, tuy);

        Assert.Null(cuoi.Error);
        Assert.Equal(ShipmentEventProcessOutcome.RejectedExhausted, cuoi.Outcome);
        var edc = await DocSuKienAsync(evId);
        Assert.Equal((int)ShipmentEventStatus.Rejected, edc.Status);
        Assert.Equal(Err0205, edc.FailureCode);
        Assert.Equal(5, edc.Attempts);
        Assert.NotNull(edc.ProcessedAtUtc);
        Assert.Contains(cuoi.Log.At(LogLevel.Error), t => t.Contains("MaxEventProcessAttempts", StringComparison.Ordinal) && t.Contains("AttemptCount=5", StringComparison.Ordinal));
        Assert.Equal(1, cuoi.Metric.Sum("shipping_webhook_received_total", ("provider", c.Prov), ("result", "rejected")));
        Assert.Equal((int)ShipmentStatus.PickedUp, (await DocVanDonAsync(c.ShipmentId)).Status);

        using var sau = await ChayAsync(c.Tenant, evId);
        Assert.Equal(ShipmentEventProcessOutcome.AlreadyProcessed, sau.Outcome);
    }

    // ═════════════════════════ TC-17 — mã trạng thái lạ ═════════════════════════

    [Fact]
    public async Task TC17_NFR010_ma_lạ_XYZ__dong_Rejected_0210_MappedStatus_null_Discrepancy_UnmappedStatusCode_ActualStatus_null_khong_doan()
    {
        var c = await VanDonAsync(ShipmentStatus.InTransit, mocCuoi: DateTime.UtcNow.AddMinutes(-5));
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, "XYZ", correlation: "corr-tc17");
        var truoc = await DocVanDonAsync(c.ShipmentId);

        using var kq = await ChayAsync(c.Tenant, evId);

        Assert.Null(kq.Error);
        Assert.Equal(ShipmentEventProcessOutcome.Rejected, kq.Outcome);
        Assert.Equal(truoc, await DocVanDonAsync(c.ShipmentId));
        var ed = await DocSuKienAsync(evId);
        Assert.Equal((int)ShipmentEventStatus.Rejected, ed.Status);
        Assert.Equal(Err0210, ed.FailureCode);
        Assert.Null(ed.Mapped);
        var lech = Assert.Single(await DocLechAsync(c.ShipmentId));
        Assert.Equal((int)ShipmentDiscrepancyKind.UnmappedStatusCode, lech.Kind);
        Assert.Equal((int)ShipmentStatus.InTransit, lech.Expected);
        Assert.Null(lech.Actual);                                                  // D-544 Q4: cấm giá trị giả
        Assert.Equal("evt:" + evId, lech.RunId);
        Assert.Equal(1, await DemOutboxAsync("ShipmentDiscrepancyFound", c.ShipmentId));
        Assert.Equal(0, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        var canhBao = Assert.Single(kq.Log.At(LogLevel.Warning));
        Assert.Contains(Err0210, canhBao, StringComparison.Ordinal);
        Assert.Contains("CorrelationId=corr-tc17", canhBao, StringComparison.Ordinal);
        Assert.Equal(1, kq.Metric.Sum("shipping_reconcile_discrepancy_total", ("provider", c.Prov)));
        Assert.Equal(1, kq.Metric.Sum("shipping_webhook_received_total", ("provider", c.Prov), ("result", "rejected")));
    }

    // ═════════════════════════ TC-22 — cách ly tenant ═════════════════════════

    /// <summary>
    /// TC-22 (BR-011, NFR-008): sự kiện của tenant A mang mã vận đơn CỦA B (cùng hãng) ⇒ dưới `Change(A)` KHÔNG thấy vận đơn ⇒ `DeferredNoShipment`, dòng giữ `Received`, `AttemptCount` 0, 0 guard, 0 ETO,
    /// vận đơn B NGUYÊN VẸN; sự kiện của B xử lý dưới `Change(A)` ⇒ `EntityNotFoundException` (fail-closed, 0 `IgnoreQueryFilters`); xử lý đúng tenant B ⇒ `Applied`.
    /// </summary>
    [Fact]
    public async Task TC22_BR011_NFR008_su_kien_tenant_A_cho_ma_van_don_cua_B__khong_cham_du_lieu_B__khac_tenant_NEM_NotFound__dung_tenant_Applied()
    {
        var prov = MaHang();
        var b = await VanDonAsync(ShipmentStatus.PickedUp, TenantB, prov);
        await BoMappingAsync(prov);   // dòng dùng chung
        var a = new Ctx(prov, TenantA, Guid.NewGuid(), Guid.NewGuid(), b.Tracking);
        var evA = await SuKienAsync(a, "transit");
        var evB = await SuKienAsync(b, "transit");
        var truocB = await DocVanDonAsync(b.ShipmentId);

        using var kqA = await ChayAsync(TenantA, evA);

        Assert.Null(kqA.Error);
        Assert.Equal(ShipmentEventProcessOutcome.DeferredNoShipment, kqA.Outcome);
        var edA = await DocSuKienAsync(evA);
        Assert.Equal((int)ShipmentEventStatus.Received, edA.Status);
        Assert.Equal(0, edA.Attempts);
        Assert.Equal(truocB, await DocVanDonAsync(b.ShipmentId));
        Assert.Equal(0, await DemGuardAsync(prov, await EventIdAsync(evA)));
        Assert.Equal(0, await DemOutboxAsync("ShipmentStatusChanged", b.ShipmentId));
        Assert.Empty(await DocLechAsync(b.ShipmentId));

        using var sai = await ChayAsync(TenantA, evB);                             // dòng sự kiện của B, tenant hiện tại = A
        Assert.IsType<EntityNotFoundException>(sai.Error);
        Assert.Equal(truocB, await DocVanDonAsync(b.ShipmentId));
        Assert.Equal((int)ShipmentEventStatus.Received, (await DocSuKienAsync(evB)).Status);

        using var dung = await ChayAsync(TenantB, evB);
        Assert.Equal(ShipmentEventProcessOutcome.Applied, dung.Outcome);
        Assert.Equal((int)ShipmentStatus.InTransit, (await DocVanDonAsync(b.ShipmentId)).Status);
    }

    /// <summary>A4: không có vận đơn (mã lạ / thiếu mã) ⇒ `DeferredNoShipment`, giữ `Received`, `AttemptCount` KHÔNG đổi, 0 guard, log Information (không Error).</summary>
    [Fact]
    public async Task TC22_A4_khong_co_van_don__DeferredNoShipment_giu_Received_AttemptCount_0_0_guard()
    {
        var c = await VanDonAsync(ShipmentStatus.PickedUp);
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, "transit", tracking: "TRK-KHONG-CO-" + Guid.NewGuid().ToString("N")[..8]);

        using var kq = await ChayAsync(c.Tenant, evId);

        Assert.Equal(ShipmentEventProcessOutcome.DeferredNoShipment, kq.Outcome);
        var ed = await DocSuKienAsync(evId);
        Assert.Equal((int)ShipmentEventStatus.Received, ed.Status);
        Assert.Equal(0, ed.Attempts);
        Assert.Equal(0, await DemGuardAsync(c.Prov, await EventIdAsync(evId)));
        Assert.Empty(kq.Log.At(LogLevel.Error));
        Assert.Equal((int)ShipmentStatus.PickedUp, (await DocVanDonAsync(c.ShipmentId)).Status);
    }

    // ═════════════════════════ TC-26 — CorrelationId trong MỌI dòng log ═════════════════════════

    /// <summary>TC-26 (NFR-006): ở 4 đường (Applied có nhảy bước, IgnoredStale, Rejected 0205, Rejected 0210) mọi dòng log của processor đều mang `CorrelationId=` của dòng sự kiện; mỗi đường có ≥ 1 dòng log.</summary>
    [Fact]
    public async Task TC26_NFR006_moi_dong_log_B2_mang_CorrelationId_o_4_duong()
    {
        var kich = new List<(string Ten, ShipmentStatus Tu, string Ma, DateTime? Moc, DateTime XayRa)>
        {
            ("applied-nhay-buoc", ShipmentStatus.Created, "transit", null, DateTime.UtcNow.AddMinutes(-2)),
            ("stale", ShipmentStatus.InTransit, "picked", DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(-9)),
            ("rejected-0205", ShipmentStatus.Returned, "transit", null, DateTime.UtcNow.AddMinutes(-2)),
            ("rejected-0210", ShipmentStatus.InTransit, "KHONG-AI-BIET", DateTime.UtcNow.AddMinutes(-9), DateTime.UtcNow.AddMinutes(-2)),
        };

        foreach (var k in kich)
        {
            var c = await VanDonAsync(k.Tu, mocCuoi: k.Moc);
            await BoMappingAsync(c.Prov);
            var corr = "corr-tc26-" + k.Ten;
            var evId = await SuKienAsync(c, k.Ma, xayRa: k.XayRa, correlation: corr);

            using var kq = await ChayAsync(c.Tenant, evId);

            Assert.Null(kq.Error);
            Assert.NotEmpty(kq.Log.Entries);
            Assert.All(kq.Log.Entries, e => Assert.Contains("CorrelationId=" + corr, e.Text, StringComparison.Ordinal));
        }
    }

    // ═════════════════════════ TC-34 / TC-35 — D-119 chuyển tiến nhiều bước ═════════════════════════

    [Fact]
    public async Task TC34_BR003_D119_Created_va_webhook_InTransit__Applied_log_Warning_from_to_metric_status_skipped_ETO_FromStatus_Created()
    {
        var c = await VanDonAsync(ShipmentStatus.Created);
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, "transit", correlation: "corr-tc34");

        using var kq = await ChayAsync(c.Tenant, evId);

        Assert.Null(kq.Error);
        Assert.Equal(ShipmentEventProcessOutcome.Applied, kq.Outcome);
        Assert.Equal((int)ShipmentStatus.InTransit, (await DocVanDonAsync(c.ShipmentId)).Status);
        Assert.Equal((int)ShipmentEventStatus.Applied, (await DocSuKienAsync(evId)).Status);          // KHÔNG Rejected
        var canhBao = Assert.Single(kq.Log.At(LogLevel.Warning));
        Assert.Contains("tiến nhiều bước", canhBao, StringComparison.Ordinal);
        Assert.Contains("From=Created", canhBao, StringComparison.Ordinal);
        Assert.Contains("To=InTransit", canhBao, StringComparison.Ordinal);
        Assert.Equal(1, kq.Metric.Sum("shipping_status_skipped_total", ("provider", c.Prov), ("from", ((int)ShipmentStatus.Created).ToString()), ("to", ((int)ShipmentStatus.InTransit).ToString())));
        Assert.Equal(1, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        Assert.Equal(0, await DemOutboxAsync("ShipmentDelivered", c.ShipmentId));
    }

    [Fact]
    public async Task TC35_BR003_BR004_D119_PickedUp_va_webhook_Delivered__PendingConfirmation_Status_giu_PickedUp_Pending_Delivered_0_ETO()
    {
        var c = await VanDonAsync(ShipmentStatus.PickedUp, mocCuoi: DateTime.UtcNow.AddMinutes(-10));
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, "delivered");

        using var kq = await ChayAsync(c.Tenant, evId);

        Assert.Null(kq.Error);
        Assert.Equal(ShipmentEventProcessOutcome.PendingConfirmation, kq.Outcome);
        var vd = await DocVanDonAsync(c.ShipmentId);
        Assert.Equal((int)ShipmentStatus.PickedUp, vd.Status);
        Assert.Equal((int)ShipmentStatus.Delivered, vd.Cho);
        Assert.Null(vd.XacNhan);
        Assert.Equal((int)ShipmentEventStatus.PendingConfirmation, (await DocSuKienAsync(evId)).Status);
        Assert.Equal(0, await DemOutboxAsync("ShipmentDelivered", c.ShipmentId));
        Assert.Equal(0, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
    }

    // ═════════════════════════ TC-36 — đích không đến được vẫn NÉM (B2: Rejected + 0205 + Discrepancy) ═════════════════════════

    [Theory]
    [InlineData(ShipmentStatus.InTransit, "cancel", ShipmentStatus.Cancelled)]
    [InlineData(ShipmentStatus.Returning, "delivered", ShipmentStatus.Delivered)]
    [InlineData(ShipmentStatus.InTransit, "picked", ShipmentStatus.PickedUp)]
    [InlineData(ShipmentStatus.DeliveryFailed, "transit", ShipmentStatus.InTransit)]
    public async Task TC36_BR003_dich_khong_den_duoc__Rejected_0205_Discrepancy_StatusMismatch_van_don_nguyen_0_ETO_trang_thai(ShipmentStatus tu, string ma, ShipmentStatus dich)
    {
        // mốc cuối CŨ hơn sự kiện (không dính IgnoredStale) để chạm đúng nhánh máy trạng thái
        var c = await VanDonAsync(tu, mocCuoi: DateTime.UtcNow.AddMinutes(-20));
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, ma, xayRa: DateTime.UtcNow.AddMinutes(-2));
        var truoc = await DocVanDonAsync(c.ShipmentId);

        using var kq = await ChayAsync(c.Tenant, evId);

        Assert.Null(kq.Error);
        Assert.Equal(ShipmentEventProcessOutcome.Rejected, kq.Outcome);
        Assert.Equal(truoc, await DocVanDonAsync(c.ShipmentId));
        var ed = await DocSuKienAsync(evId);
        Assert.Equal((int)ShipmentEventStatus.Rejected, ed.Status);
        Assert.Equal(Err0205, ed.FailureCode);
        Assert.Equal((int)dich, ed.Mapped);
        var lech = Assert.Single(await DocLechAsync(c.ShipmentId));
        Assert.Equal((int)ShipmentDiscrepancyKind.StatusMismatch, lech.Kind);
        Assert.Equal((int)tu, lech.Expected);
        Assert.Equal((int)dich, lech.Actual);
        Assert.Equal(0, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        Assert.Equal(0, await DemOutboxAsync("ShipmentDelivered", c.ShipmentId));
    }

    /// <summary>TC-36 (D-541 #3): `Created` + webhook `cancel` ⇒ cạnh #2 ÁP ĐƯỢC cho nguồn hãng ⇒ `Applied`, `Status = Cancelled`, ETO CHỈ `ShipmentStatusChanged` (0 Delivered/Returned).</summary>
    [Fact]
    public async Task TC36_BR003_D541_Created_va_webhook_Cancelled__Applied_Cancelled_ETO_chi_StatusChanged()
    {
        var c = await VanDonAsync(ShipmentStatus.Created);
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, "cancel");

        using var kq = await ChayAsync(c.Tenant, evId);

        Assert.Null(kq.Error);
        Assert.Equal(ShipmentEventProcessOutcome.Applied, kq.Outcome);
        Assert.Equal((int)ShipmentStatus.Cancelled, (await DocVanDonAsync(c.ShipmentId)).Status);
        Assert.Equal(1, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        Assert.Equal(0, await DemOutboxAsync("ShipmentDelivered", c.ShipmentId));
        Assert.Equal(0, await DemOutboxAsync("ShipmentReturned", c.ShipmentId));
        Assert.Empty(await DocLechAsync(c.ShipmentId));
    }

    // ═════════════════════════ DeliveryFailed — ca KHOÁ HÀNH VI AS-BUILT (docDeviation chờ ba) ═════════════════════════

    /// <summary>
    /// 📌 KHOÁ HÀNH VI AS-BUILT (chờ `ba` chốt): guard #4 `DeliveryFailed` cần "hãng có gửi lý do"; B1 không lưu cột này, B2 đọc qua `ParseAsync` trên THÂN ĐÃ CHE; WP-21 có 0 verifier hãng thật
    /// ⇒ không có lý do ⇒ webhook `DeliveryFailed` bị `0205` (Rejected, `reason = MissingCarrierReason`) và — vì là lỗi dữ liệu chứ không phải lệch trạng thái — KHÔNG ghi `Discrepancy`.
    /// </summary>
    [Fact]
    public async Task DocDeviation_DeliveryFailed_khong_co_verifier__Rejected_0205_MissingCarrierReason_KHONG_ghi_Discrepancy()
    {
        var c = await VanDonAsync(ShipmentStatus.OutForDelivery, mocCuoi: DateTime.UtcNow.AddMinutes(-20));
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, "failed", xayRa: DateTime.UtcNow.AddMinutes(-2));

        using var kq = await ChayAsync(c.Tenant, evId, new Tuy { Verifiers = new FactoryGia(null) });

        Assert.Equal(ShipmentEventProcessOutcome.Rejected, kq.Outcome);
        var ed = await DocSuKienAsync(evId);
        Assert.Equal((int)ShipmentEventStatus.Rejected, ed.Status);
        Assert.Equal(Err0205, ed.FailureCode);
        Assert.Equal((int)ShipmentStatus.DeliveryFailed, ed.Mapped);
        Assert.Empty(await DocLechAsync(c.ShipmentId));                         // 0 Discrepancy cho MissingCarrierReason
        Assert.Equal((int)ShipmentStatus.OutForDelivery, (await DocVanDonAsync(c.ShipmentId)).Status);
    }

    [Fact]
    public async Task DocDeviation_DeliveryFailed_verifier_tra_ly_do__Applied_DeliveryFailed()
    {
        var c = await VanDonAsync(ShipmentStatus.OutForDelivery, mocCuoi: DateTime.UtcNow.AddMinutes(-20));
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, "failed", xayRa: DateTime.UtcNow.AddMinutes(-2));

        using var kq = await ChayAsync(c.Tenant, evId, new Tuy { Verifiers = new FactoryGia(new VerifierLyDo(c.Prov, "Khách không nghe máy")) });

        Assert.Equal(ShipmentEventProcessOutcome.Applied, kq.Outcome);
        Assert.Equal((int)ShipmentStatus.DeliveryFailed, (await DocVanDonAsync(c.ShipmentId)).Status);
        Assert.Equal(1, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
    }

    /// <summary>Fail-closed: verifier NÉM khi parse (hoặc trả lý do rỗng) ⇒ coi như KHÔNG có lý do ⇒ `0205`, không nuốt thành Applied, không ném ra ngoài.</summary>
    [Theory]
    [InlineData(true, null)]
    [InlineData(false, "   ")]
    [InlineData(false, null)]
    public async Task DocDeviation_DeliveryFailed_verifier_ne_loi_hoac_ly_do_rong__fail_closed_Rejected_0205(bool nem, string? lyDo)
    {
        var c = await VanDonAsync(ShipmentStatus.OutForDelivery, mocCuoi: DateTime.UtcNow.AddMinutes(-20));
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, "failed", xayRa: DateTime.UtcNow.AddMinutes(-2));

        using var kq = await ChayAsync(c.Tenant, evId, new Tuy { Verifiers = new FactoryGia(new VerifierLyDo(c.Prov, lyDo, nem)) });

        Assert.Null(kq.Error);
        Assert.Equal(ShipmentEventProcessOutcome.Rejected, kq.Outcome);
        Assert.Equal(Err0205, (await DocSuKienAsync(evId)).FailureCode);
        Assert.Equal((int)ShipmentStatus.OutForDelivery, (await DocVanDonAsync(c.ShipmentId)).Status);
    }

    // ═════════════════════════ TC-44 — khoá shipment-create bận khi Created ═════════════════════════

    /// <summary>
    /// TC-44 (BR-010, BR-003, BR-014; D-536 AQ1 (i)): vận đơn `Created` + khoá `shipment-create` của (tenant, đơn) ĐANG BỊ GIỮ (Redis THẬT) ⇒ `DeferredLockBusy`: dòng giữ `Received`, `AttemptCount` KHÔNG đổi,
    /// vận đơn không đổi, 0 ETO, 0 BẢN GHI GUARD, `lock_skipped_total{module="shipping"}` +1, log `Information`; xin khoá với chờ 0. Nhả khoá, chạy lại ⇒ `Applied`, `Status = PickedUp`.
    /// </summary>
    [Fact]
    public async Task TC44_BR010_BR003_BR014_Created_khoa_shipment_create_ban__DeferredLockBusy_giu_Received_AttemptCount_0_0_guard_lock_skipped_1__nha_khoa_chay_lai_Applied()
    {
        var c = await VanDonAsync(ShipmentStatus.Created);
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, "picked");
        var truoc = await DocVanDonAsync(c.ShipmentId);

        Chay lan1;
        await using (var giu = await ha.Di.GetRequiredService<IAbpDistributedLock>().TryAcquireAsync(ShippingHubLockKeys.ShipmentCreate(c.Tenant, c.OrderId), TimeSpan.FromSeconds(5)))
        {
            Assert.NotNull(giu);
            lan1 = await ChayAsync(c.Tenant, evId);
        }

        using (lan1)
        {
            Assert.Null(lan1.Error);
            Assert.Equal(ShipmentEventProcessOutcome.DeferredLockBusy, lan1.Outcome);
            var ed = await DocSuKienAsync(evId);
            Assert.Equal((int)ShipmentEventStatus.Received, ed.Status);
            Assert.Equal(0, ed.Attempts);                                                        // KHÔNG tăng đếm
            Assert.Equal(truoc, await DocVanDonAsync(c.ShipmentId));
            Assert.Equal(0, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
            Assert.Equal(0, await DemGuardAsync(c.Prov, await EventIdAsync(evId)));              // 0 bản ghi guard
            Assert.Equal(1, lan1.Metric.Sum("lock_skipped_total", ("module", "shipping")));
            Assert.Contains(lan1.Log.At(LogLevel.Information), t => t.Contains("khoá shipment-create đang bận", StringComparison.Ordinal));
            Assert.Empty(lan1.Log.At(LogLevel.Error));
            var xin = Assert.Single(lan1.Lock.DaXin);
            Assert.Equal(ShippingHubLockKeys.ShipmentCreate(c.Tenant, c.OrderId), xin.Ten);
            Assert.Equal(TimeSpan.Zero, xin.ChoToiDa);
            Assert.Equal(0, lan1.Metric.Sum("shipping_webhook_received_total"));
        }

        using var lan2 = await ChayAsync(c.Tenant, evId);
        Assert.Equal(ShipmentEventProcessOutcome.Applied, lan2.Outcome);
        Assert.Equal((int)ShipmentStatus.PickedUp, (await DocVanDonAsync(c.ShipmentId)).Status);
        Assert.Equal(0, (await DocSuKienAsync(evId)).Attempts);
        Assert.Equal(1, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        Assert.Equal(0, lan2.Metric.Sum("lock_skipped_total"));
    }

    /// <summary>Khoá theo (tenant, đơn): giữ khoá của HOST cho cùng OrderId KHÔNG chặn vận đơn của tenant A (cách ly khoá — khuôn BR-011).</summary>
    [Fact]
    public async Task TC44_BR011_khoa_host_cua_cung_don_khong_chan_van_don_tenant_A()
    {
        var c = await VanDonAsync(ShipmentStatus.Created, TenantA);
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, "picked");

        Chay kq;
        await using (var giu = await ha.Di.GetRequiredService<IAbpDistributedLock>().TryAcquireAsync(ShippingHubLockKeys.ShipmentCreate(null, c.OrderId), TimeSpan.FromSeconds(5)))
        {
            Assert.NotNull(giu);
            kq = await ChayAsync(TenantA, evId);
        }

        using (kq)
        {
            Assert.Equal(ShipmentEventProcessOutcome.Applied, kq.Outcome);
            Assert.Equal(0, kq.Metric.Sum("lock_skipped_total"));
        }
    }

    // ═════════════════════════ TC-47 — chỉ khoá khi Created ═════════════════════════

    [Fact]
    public async Task TC47_BR003_BR010_PickedUp_khoa_shipment_create_ban_van_Applied_InTransit__khoa_ghi_0_lan_xin()
    {
        var c = await VanDonAsync(ShipmentStatus.PickedUp, mocCuoi: DateTime.UtcNow.AddMinutes(-10));
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, "transit");

        Chay kq;
        await using (var giu = await ha.Di.GetRequiredService<IAbpDistributedLock>().TryAcquireAsync(ShippingHubLockKeys.ShipmentCreate(c.Tenant, c.OrderId), TimeSpan.FromSeconds(5)))
        {
            Assert.NotNull(giu);
            kq = await ChayAsync(c.Tenant, evId);
        }

        using (kq)
        {
            Assert.Null(kq.Error);
            Assert.Equal(ShipmentEventProcessOutcome.Applied, kq.Outcome);
            Assert.Equal((int)ShipmentStatus.InTransit, (await DocVanDonAsync(c.ShipmentId)).Status);
            Assert.Equal((int)ShipmentEventStatus.Applied, (await DocSuKienAsync(evId)).Status);
            Assert.Empty(kq.Lock.DaXin);                                                       // 0 lần xin BẤT KỲ khoá nào
            Assert.Equal(0, kq.Metric.Sum("lock_skipped_total"));
            Assert.Equal(1, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        }
    }

    // ═════════════════════════ TC-52 — ánh xạ mã: ngày UTC + dòng dùng chung ═════════════════════════

    private async Task<ShipmentStatus?> TraAsync(Guid? tenant, string prov, string ma, DateTime atUtc)
    {
        using var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        var cur = sp.GetRequiredService<ICurrentTenant>();
        var mapper = new CarrierStatusMapper(sp.GetRequiredService<IRepository<CarrierStatusMapping, Guid>>(), sp.GetRequiredService<IAsyncQueryableExecuter>(), cur);
        using (cur.Change(tenant))
        {
            using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: false);
            var kq = await mapper.ResolveAsync(prov, ma, atUtc);
            await uow.CompleteAsync();
            return kq?.InternalStatus;   // D-550: ResolveAsync trả CarrierStatusResolution? (InternalStatus + cờ); TC-52 chỉ kiểm trạng thái nội bộ
        }
    }

    private static DateTime Utc(string s) => DateTime.SpecifyKind(DateTime.Parse(s, null, System.Globalization.DateTimeStyles.RoundtripKind), DateTimeKind.Utc);

    /// <summary>
    /// TC-52 (BR-009, NFR-010; SRS-delta S11) trên DB thật: dòng dùng chung (`TenantId NULL`) `EffectiveFrom = 2026-12-15`; dòng tenant A cùng mã khác `InternalStatus`.
    /// Đang ở tenant A: dòng tenant THẮNG; xoá dòng tenant ⇒ đọc được dòng dùng chung (qua `Change(null)`); `23:30Z` ngày 14 ⇒ dòng dùng chung CHƯA hiệu lực ⇒ `null`; `00:10Z` ngày 15 ⇒ có hiệu lực.
    /// </summary>
    [Fact]
    public async Task TC52_BR009_NFR010_dong_tenant_thang__xoa_thi_doc_dong_dung_chung_qua_Change_null__23h30Z_ngay_14_chua_hieu_luc_00h10Z_ngay_15_co()
    {
        var prov = MaHang();
        await MappingAsync(prov, "c52", ShipmentStatus.InTransit, tenant: null, tu: new DateOnly(2026, 12, 15));          // dùng chung, hiệu lực từ 15/12
        await MappingAsync(prov, "c52", ShipmentStatus.OutForDelivery, tenant: TenantA, tu: new DateOnly(2020, 1, 1));    // dòng tenant A

        // tenant có dòng riêng ⇒ thắng (kể cả ngày 14 — dòng tenant đã hiệu lực từ 2020)
        Assert.Equal(ShipmentStatus.OutForDelivery, await TraAsync(TenantA, prov, "c52", Utc("2026-12-14T23:30:00Z")));
        Assert.Equal(ShipmentStatus.OutForDelivery, await TraAsync(TenantA, prov, "c52", Utc("2026-12-15T00:10:00Z")));
        // tenant B không thấy dòng của A; dòng dùng chung chưa hiệu lực ngày 14 ⇒ null; ngày 15 ⇒ dòng dùng chung
        Assert.Null(await TraAsync(TenantB, prov, "c52", Utc("2026-12-14T23:30:00Z")));
        Assert.Equal(ShipmentStatus.InTransit, await TraAsync(TenantB, prov, "c52", Utc("2026-12-15T00:10:00Z")));
        // host đọc thẳng dòng dùng chung
        Assert.Null(await TraAsync(null, prov, "c52", Utc("2026-12-14T23:30:00Z")));
        Assert.Equal(ShipmentStatus.InTransit, await TraAsync(null, prov, "c52", Utc("2026-12-15T00:10:00Z")));

        // xoá dòng tenant A ⇒ A rơi về dòng dùng chung, vẫn theo NGÀY UTC
        await ExecAsync("""delete from "ShpCarrierStatusMappings" where "ProviderCode" = $1 and "TenantId" = $2""", prov, TenantA);
        Assert.Null(await TraAsync(TenantA, prov, "c52", Utc("2026-12-14T23:30:00Z")));
        Assert.Equal(ShipmentStatus.InTransit, await TraAsync(TenantA, prov, "c52", Utc("2026-12-15T00:10:00Z")));
    }

    /// <summary>TC-52: biên `EffectiveFrom ≤ ngày < EffectiveTo` (loại trừ ngày `EffectiveTo`); khung chồng ⇒ dòng `EffectiveFrom` MUỘN NHẤT; mã khác/hãng khác không lẫn; phân biệt hoa/thường theo cột.</summary>
    [Fact]
    public async Task TC52_BR009_bien_EffectiveFrom_EffectiveTo__khung_chong_lay_EffectiveFrom_muon_nhat__ma_va_hang_khac_khong_lan()
    {
        var prov = MaHang();
        var khac = MaHang();
        await MappingAsync(prov, "gioihan", ShipmentStatus.PickedUp, tu: new DateOnly(2026, 12, 15), den: new DateOnly(2026, 12, 20));
        await MappingAsync(prov, "chong", ShipmentStatus.PickedUp, tu: new DateOnly(2026, 1, 1));
        await MappingAsync(prov, "chong", ShipmentStatus.OutForDelivery, tu: new DateOnly(2026, 6, 1));
        await MappingAsync(khac, "gioihan", ShipmentStatus.Returning);

        Assert.Null(await TraAsync(null, prov, "gioihan", Utc("2026-12-14T23:59:59Z")));
        Assert.Equal(ShipmentStatus.PickedUp, await TraAsync(null, prov, "gioihan", Utc("2026-12-15T00:00:00Z")));      // = EffectiveFrom ⇒ có
        Assert.Equal(ShipmentStatus.PickedUp, await TraAsync(null, prov, "gioihan", Utc("2026-12-19T23:59:59Z")));
        Assert.Null(await TraAsync(null, prov, "gioihan", Utc("2026-12-20T00:00:00Z")));                                // = EffectiveTo ⇒ loại trừ
        Assert.Equal(ShipmentStatus.OutForDelivery, await TraAsync(null, prov, "chong", Utc("2026-12-01T00:00:00Z")));  // muộn nhất
        Assert.Equal(ShipmentStatus.PickedUp, await TraAsync(null, prov, "chong", Utc("2026-03-01T00:00:00Z")));        // chỉ khung đầu hiệu lực
        Assert.Equal(ShipmentStatus.Returning, await TraAsync(null, khac, "gioihan", Utc("2026-12-15T00:00:00Z")));
        Assert.Null(await TraAsync(null, prov, "GIOIHAN", Utc("2026-12-15T00:00:00Z")));                                // khớp CHÍNH XÁC
    }

    /// <summary>TC-52 đầu-cuối qua `ProcessAsync`: sự kiện `23:30Z` ngày 14 ⇒ `Rejected` 0210 + `Discrepancy(UnmappedStatusCode)`; `00:10Z` ngày 15 ⇒ có hiệu lực ⇒ `Applied` (mốc ngày lấy từ `ProviderOccurredAtUtc`).</summary>
    [Fact]
    public async Task TC52_BR009_NFR010_qua_ProcessAsync__23h30Z_ngay_14_Rejected_0210_Unmapped__00h10Z_ngay_15_Applied()
    {
        var prov = MaHang();
        await MappingAsync(prov, "ship", ShipmentStatus.PickedUp, tu: new DateOnly(2026, 12, 15));
        var c14 = await VanDonAsync(ShipmentStatus.Created, prov: prov);
        var c15 = await VanDonAsync(ShipmentStatus.Created, prov: prov);
        var ev14 = await SuKienAsync(c14, "ship", xayRa: Utc("2026-12-14T23:30:00Z"));
        var ev15 = await SuKienAsync(c15, "ship", xayRa: Utc("2026-12-15T00:10:00Z"));

        using var k14 = await ChayAsync(null, ev14);
        using var k15 = await ChayAsync(null, ev15);

        Assert.Equal(ShipmentEventProcessOutcome.Rejected, k14.Outcome);
        var ed14 = await DocSuKienAsync(ev14);
        Assert.Equal(Err0210, ed14.FailureCode);
        Assert.Null(ed14.Mapped);
        Assert.Equal((int)ShipmentDiscrepancyKind.UnmappedStatusCode, Assert.Single(await DocLechAsync(c14.ShipmentId)).Kind);
        Assert.Equal((int)ShipmentStatus.Created, (await DocVanDonAsync(c14.ShipmentId)).Status);

        Assert.Equal(ShipmentEventProcessOutcome.Applied, k15.Outcome);
        Assert.Equal((int)ShipmentStatus.PickedUp, (await DocVanDonAsync(c15.ShipmentId)).Status);
        Assert.Empty(await DocLechAsync(c15.ShipmentId));
    }

    // ═════════════════════════ TC-42 (phần B2) — 23505 của ShpDiscrepancies ═════════════════════════

    private Task ChenLechAsync(Guid? tenant, Guid shipmentId, string runId, ShipmentDiscrepancyKind kind, ShipmentStatus expected, DateTime lastSeen, DateTime? resolved)
        => ExecAsync("""
            insert into "ShpDiscrepancies"
              ("Id","TenantId","ShipmentId","RunId","Kind","ExpectedStatus","ActualStatus","ExpectedAmount","ActualAmount","Currency","ActualCurrency","DetectedAtUtc","LastSeenAtUtc","ResolvedAtUtc","ResolutionNote")
            values ($1,$2::uuid,$3,$4,$5,$6,null,null,null,null,null,$7,$7,$8::timestamptz,$9)
            """,
            Guid.NewGuid(), tenant, shipmentId, runId, (int)kind, (int)expected, lastSeen, resolved, resolved is null ? null : "da xu ly (qa)");

    /// <summary>
    /// TC-42 phần B2 (BR-013, BR-003): người khác chèn dòng MỞ cùng `(Tenant, Shipment, Kind)` SAU bước đọc của writer, TRƯỚC `INSERT` ⇒ `23505` theo tên `UX_…_Kind_Open` ⇒ writer cập nhật `LastSeenAtUtc` ở UoW riêng và NÉM LẠI
    /// ⇒ processor rollback cả phần trạng thái + outbox, TĂNG `AttemptCount` (UoW riêng) rồi NÉM LẠI CHÍNH `23505` (không phải `25P02` do guard che). Dòng giữ `Received`; vận đơn nguyên; 0 ETO; chỉ 1 dòng lệch.
    /// </summary>
    [Fact]
    public async Task TC42_BR013_BR003_B2_ca_dua_23505_UX_Open__LastSeenAtUtc_doi_NEM_lai_23505_AttemptCount_1_giu_Received_0_ETO_1_dong_lech()
    {
        var c = await VanDonAsync(ShipmentStatus.InTransit, mocCuoi: DateTime.UtcNow.AddMinutes(-5));
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, "KHONG-AI-BIET");                     // ⇒ Discrepancy(UnmappedStatusCode)
        var luc = DateTime.UtcNow.AddDays(-1);
        var truoc = await DocVanDonAsync(c.ShipmentId);
        var tuy = new Tuy
        {
            DiscRepo = r => QaHookRepoProxy.Boc(r, () => ChenLechAsync(c.Tenant, c.ShipmentId, "doi-thu-1", ShipmentDiscrepancyKind.UnmappedStatusCode, ShipmentStatus.InTransit, luc, null)),
        };

        using var kq = await ChayAsync(c.Tenant, evId, tuy);

        var pg = TimPg(kq.Error);
        Assert.NotNull(pg);
        Assert.Equal("23505", pg!.SqlState);                                       // CHÍNH 23505, không phải 25P02
        Assert.Equal(ShippingHubConsts.IndexNames.UxDiscrepancyOpen, pg.ConstraintName);
        Assert.Null(kq.Outcome);
        var ed = await DocSuKienAsync(evId);
        Assert.Equal((int)ShipmentEventStatus.Received, ed.Status);
        Assert.Equal(1, ed.Attempts);                                              // bước 8: TĂNG đếm
        Assert.Equal(truoc, await DocVanDonAsync(c.ShipmentId));
        var lech = Assert.Single(await DocLechAsync(c.ShipmentId));                // đúng 1 dòng (của đối thủ)
        Assert.Equal("doi-thu-1", lech.RunId);
        Assert.True(lech.LastSeen > luc.AddHours(12), "LastSeenAtUtc phải được dời bởi UoW riêng của writer");
        Assert.Equal(0, await DemOutboxAsync("ShipmentDiscrepancyFound", c.ShipmentId));
        Assert.Equal(0, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        Assert.Equal(0, kq.Metric.Sum("shipping_reconcile_discrepancy_total"));    // không đếm giao dịch rollback
        Assert.Equal(0, kq.Metric.Sum("shipping_webhook_received_total"));
    }

    /// <summary>TC-42/TC-38 phần B2 — KHÔNG thấy dòng mở: dòng ĐÃ XỬ LÝ cùng `(Tenant, Shipment, Kind, RunId = evt:{id})` ⇒ `23505` theo tên `UX_…_Kind_RunId` ⇒ 1 log `Information` của writer, dòng đã xử lý KHÔNG đổi, `AttemptCount` +1, ném lại 23505.</summary>
    [Fact]
    public async Task TC42_BR013_B2_23505_UX_RunId_khong_thay_dong_mo__log_Information_dong_da_xu_ly_nguyen_AttemptCount_1_NEM_lai()
    {
        var c = await VanDonAsync(ShipmentStatus.InTransit, mocCuoi: DateTime.UtcNow.AddMinutes(-5));
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, "KHONG-AI-BIET");
        var luc = DateTime.UtcNow.AddDays(-2);
        await ChenLechAsync(c.Tenant, c.ShipmentId, "evt:" + evId, ShipmentDiscrepancyKind.UnmappedStatusCode, ShipmentStatus.InTransit, luc, DateTime.UtcNow.AddDays(-1));

        using var kq = await ChayAsync(c.Tenant, evId);

        var pg = TimPg(kq.Error);
        Assert.NotNull(pg);
        Assert.Equal("23505", pg!.SqlState);
        Assert.Equal(ShippingHubConsts.IndexNames.UxDiscrepancyRun, pg.ConstraintName);
        var ed = await DocSuKienAsync(evId);
        Assert.Equal((int)ShipmentEventStatus.Received, ed.Status);
        Assert.Equal(1, ed.Attempts);
        var lech = Assert.Single(await DocLechAsync(c.ShipmentId));
        Assert.NotNull(lech.Resolved);
        Assert.True(Math.Abs((lech.LastSeen - luc).TotalSeconds) < 1, "dòng đã xử lý KHÔNG được đổi LastSeenAtUtc");
        Assert.Contains(kq.Log.At(LogLevel.Information), t => t.Contains("không có dòng mở", StringComparison.Ordinal));
        Assert.Equal(0, await DemOutboxAsync("ShipmentDiscrepancyFound", c.ShipmentId));
    }

    /// <summary>Lỗi DB KHÁC hai unique của `ShpDiscrepancies` KHÔNG bị nuốt thành "thấy lại": ném thẳng (và vẫn tăng đếm nếu xảy ra trong xuLy? — ở đây: lỗi lạ từ repo ⇒ ném nguyên, `AttemptCount` KHÔNG đổi vì không thuộc E7/23505).</summary>
    [Fact]
    public async Task TC42_B2_loi_la_tu_repo_Discrepancy_khong_phai_23505_ten__NEM_nguyen_khong_MarkSeen()
    {
        var c = await VanDonAsync(ShipmentStatus.InTransit, mocCuoi: DateTime.UtcNow.AddMinutes(-5));
        await BoMappingAsync(c.Prov);
        var evId = await SuKienAsync(c, "KHONG-AI-BIET");
        var tuy = new Tuy { DiscRepo = r => QaHookRepoProxy.Boc(r, () => throw new InvalidOperationException("loi-la-qa")) };

        using var kq = await ChayAsync(c.Tenant, evId, tuy);

        Assert.NotNull(kq.Error);
        Assert.Contains("loi-la-qa", kq.Error!.ToString(), StringComparison.Ordinal);
        Assert.Null(TimPg(kq.Error));
        Assert.Empty(await DocLechAsync(c.ShipmentId));
        Assert.Equal((int)ShipmentEventStatus.Received, (await DocSuKienAsync(evId)).Status);
        Assert.Equal(0, await DemOutboxAsync("ShipmentDiscrepancyFound", c.ShipmentId));
    }

    // ═════════════════════════ Guard idempotency — TraVeKetQuaCu ⇒ Duplicate, XungDotPayload ⇒ Rejected ═════════════════════════

    /// <summary>Gieo bản ghi guard `HoanThanh` THẬT (qua chính `IIdempotencyGuard`) với khoá `shipping:webhook:{hãng}` + `ProviderEventId` và payload tuỳ ý, dưới tenant của ca.</summary>
    private async Task GieoGuardHoanThanhAsync(Guid? tenant, string prov, string eventId, string payload)
    {
        using var scope = ha.Di.CreateScope();
        var sp = scope.ServiceProvider;
        var cur = sp.GetRequiredService<ICurrentTenant>();
        using (cur.Change(tenant))
        {
            using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
            var kq = await sp.GetRequiredService<IIdempotencyGuard>().ThucThiAsync(IdempotencyKey.Cua("shipping:webhook:" + prov, eventId), payload, _ => Task.FromResult<string?>("Applied"));
            Assert.Equal(IdempotencyOutcomeKind.DaThucThi, kq.Kind);
            await uow.CompleteAsync();
        }
    }

    /// <summary>
    /// Guard báo `TraVeKetQuaCu` (cùng khoá + cùng payload đã `HoanThanh` ở nơi khác) ⇒ `Duplicate`: thoát, dòng GIỮ `Received`, `AttemptCount` KHÔNG đổi, vận đơn nguyên, 0 ETO, metric `duplicate` +1, log Information (không Error).
    /// </summary>
    [Fact]
    public async Task BR002_guard_TraVeKetQuaCu__Duplicate_giu_Received_AttemptCount_0_van_don_nguyen_0_ETO_metric_duplicate_1()
    {
        var c = await VanDonAsync(ShipmentStatus.PickedUp, mocCuoi: DateTime.UtcNow.AddMinutes(-10));
        await BoMappingAsync(c.Prov);
        var eventId = "EVT-" + Guid.NewGuid().ToString("N");
        var evId = await SuKienAsync(c, "transit", eventId: eventId, correlation: "corr-dup");
        await GieoGuardHoanThanhAsync(c.Tenant, c.Prov, eventId, "{\"event_id\":\"" + eventId + "\",\"status\":\"transit\"}");
        var truoc = await DocVanDonAsync(c.ShipmentId);

        using var kq = await ChayAsync(c.Tenant, evId);

        Assert.Null(kq.Error);
        Assert.Equal(ShipmentEventProcessOutcome.Duplicate, kq.Outcome);
        var ed = await DocSuKienAsync(evId);
        Assert.Equal((int)ShipmentEventStatus.Received, ed.Status);
        Assert.Equal(0, ed.Attempts);
        Assert.Equal(truoc, await DocVanDonAsync(c.ShipmentId));
        Assert.Equal(0, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        Assert.Equal(1, kq.Metric.Sum("shipping_webhook_received_total", ("provider", c.Prov), ("result", "duplicate")));
        Assert.Contains(kq.Log.At(LogLevel.Information), t => t.Contains("CorrelationId=corr-dup", StringComparison.Ordinal) && t.Contains("TraVeKetQuaCu", StringComparison.Ordinal));
        Assert.Empty(kq.Log.At(LogLevel.Error));
    }

    /// <summary>
    /// E8 ở B2: cùng khoá guard nhưng KHÁC payload (`XungDotPayload`) ⇒ dòng `Rejected` + `eCommerce:Messaging:0001` (CHỈ mã, không payload), log `Error`, metric `payload_conflict`; vận đơn nguyên, 0 ETO, 0 `Discrepancy`.
    /// </summary>
    [Fact]
    public async Task BR002_E8_guard_XungDotPayload__dong_Rejected_Messaging_0001_log_Error_metric_payload_conflict_van_don_nguyen()
    {
        var c = await VanDonAsync(ShipmentStatus.PickedUp, mocCuoi: DateTime.UtcNow.AddMinutes(-10));
        await BoMappingAsync(c.Prov);
        var eventId = "EVT-" + Guid.NewGuid().ToString("N");
        var evId = await SuKienAsync(c, "transit", eventId: eventId, correlation: "corr-conflict");
        await GieoGuardHoanThanhAsync(c.Tenant, c.Prov, eventId, "{\"event_id\":\"" + eventId + "\",\"status\":\"KHAC-NOI-DUNG\"}");
        var truoc = await DocVanDonAsync(c.ShipmentId);

        using var kq = await ChayAsync(c.Tenant, evId);

        Assert.Null(kq.Error);
        Assert.Equal(ShipmentEventProcessOutcome.Rejected, kq.Outcome);
        var ed = await DocSuKienAsync(evId);
        Assert.Equal((int)ShipmentEventStatus.Rejected, ed.Status);
        Assert.Equal("eCommerce:Messaging:0001", ed.FailureCode);
        Assert.Null(ed.Mapped);
        Assert.Equal(truoc, await DocVanDonAsync(c.ShipmentId));
        Assert.Empty(await DocLechAsync(c.ShipmentId));
        Assert.Equal(0, await DemOutboxAsync("ShipmentStatusChanged", c.ShipmentId));
        Assert.Equal(1, kq.Metric.Sum("shipping_webhook_received_total", ("provider", c.Prov), ("result", "payload_conflict")));
        var loi = Assert.Single(kq.Log.At(LogLevel.Error));
        Assert.Contains("eCommerce:Messaging:0001", loi, StringComparison.Ordinal);
        Assert.Contains("CorrelationId=corr-conflict", loi, StringComparison.Ordinal);
        Assert.DoesNotContain("KHAC-NOI-DUNG", kq.Log.All, StringComparison.Ordinal);
    }
}
