using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using eCommerce.Kernel.Observability;
using eCommerce.Messaging.Idempotency;
using eCommerce.ShippingHub.Shipments;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;

namespace eCommerce.ShippingHub.Webhooks;

/// <summary>
/// <b>B1 — GHI VẾT WEBHOOK</b> (<c>SHP-002-arch</c> §5.1, <c>shp-002</c> §12 "B1 — ghi vết"): xác thực (BR-001) rồi chèn <b>đúng một</b> dòng <see cref="ShipmentEvent"/> ở <c>Received</c>, bền vững TRƯỚC khi ACK.
/// Thứ tự cố định: kích thước → hãng (có verifier) → tenant → IP → token (+ chữ ký riêng của hãng) → <b>rồi mới</b> <see cref="IShipmentWebhookVerifier.ParseAsync"/>. Từ chối ⇒ 0 dòng, log <c>Warning</c> KHÔNG payload,
/// metric <c>shipping_webhook_rejected_total{provider,reason}</c>, trả <see cref="WebhookReceiveResult"/> (không ném).
///
/// 🔒 Idempotency tầng transport: unique <c>UxShipmentEventProviderEventId</c> (NULLS NOT DISTINCT). INSERT trong UoW <c>requiresNew</c> có transaction; <c>23505</c> nhận THEO TÊN index (tên/SqlState khác ⇒ ném lại) —
/// giao dịch đó đã bị PostgreSQL huỷ (<c>25P02</c> nếu đọc tiếp) ⇒ để UoW dispose rồi đọc <c>PayloadHash</c> dòng gốc ở UoW MỚI (<c>requiresNew</c>, không transaction): bằng ⇒ A1 (<c>Information</c>, <c>result="duplicate"</c>);
/// khác ⇒ E8 (<c>Error</c>, <see cref="PayloadConflictErrorCode"/>, <c>result="payload_conflict"</c>). Cả hai: 0 dòng mới, <c>Accepted = true</c> (200 — D4: không để hãng retry vô hạn). Khuôn <c>ShipmentAppService.InsertDraftOrFindExistingAsync</c>.
///
/// 🚫 P10: class public, DI transient, KHÔNG <c>IApplicationService</c>, KHÔNG <c>[RemoteService]</c>, KHÔNG <c>[AllowAnonymous]</c> ⇒ không sinh route. Bên gọi WP-21: test + (lát sau) job nhặt lại gọi B2.
/// 📌 Xác thực chạy TRONG <c>CurrentTenant.Change(tenantId)</c> để Setting (allowlist/ngưỡng) theo đúng tenant; kiểm kích thước đầu tiên chạy ở phạm vi host (chưa biết tenant).
/// </summary>
public class ShipmentWebhookReceiver : ITransientDependency
{
    /// <summary>
    /// <c>eCommerce:Messaging:0001</c> (<c>PayloadConflict</c>, XC-002) — mã <c>ErrorCode</c> của log E8. Lấy từ hằng bản sao của module: <c>ShippingHub.Application</c> chỉ được dùng kiểu <c>Messaging</c> trong
    /// namespace <c>Idempotency</c> và KHÔNG dùng <c>MessagingErrorCodes</c> (<c>D-515</c> (1), test B2 quét <c>using</c>).
    /// </summary>
    public const string PayloadConflictErrorCode = ShippingHubConsts.MaXungDotPayloadMessaging;

    private readonly IShipmentWebhookVerifierFactory _factory;
    private readonly IWebhookTenantResolver _tenants;
    private readonly IRepository<ShipmentEvent, Guid> _events;
    private readonly IAsyncQueryableExecuter _exec;
    private readonly IUnitOfWorkManager _uow;
    private readonly ICurrentTenant _currentTenant;
    private readonly IGuidGenerator _guid;
    private readonly IClock _clock;
    private readonly ISettingProvider _settings;
    private readonly ICorrelationIdProvider _correlation;
    private readonly ILogger<ShipmentWebhookReceiver> _logger;
    private readonly eCommerceMetrics? _metrics;

    public ShipmentWebhookReceiver(
        IShipmentWebhookVerifierFactory factory,
        IWebhookTenantResolver tenants,
        IRepository<ShipmentEvent, Guid> events,
        IAsyncQueryableExecuter exec,
        IUnitOfWorkManager uow,
        ICurrentTenant currentTenant,
        IGuidGenerator guid,
        IClock clock,
        ISettingProvider settings,
        ICorrelationIdProvider correlation,
        ILogger<ShipmentWebhookReceiver> logger,
        eCommerceMetrics? metrics = null)
    {
        _factory = factory;
        _tenants = tenants;
        _events = events;
        _exec = exec;
        _uow = uow;
        _currentTenant = currentTenant;
        _guid = guid;
        _clock = clock;
        _settings = settings;
        _correlation = correlation;
        _logger = logger;
        _metrics = metrics;
    }

    public async Task<WebhookReceiveResult> ReceiveAsync(WebhookInbound inbound, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(inbound);
        var correlationId = _correlation.Get() ?? Guid.NewGuid().ToString("N");

        // Tra verifier TRƯỚC chỉ để có nhãn `provider` hữu hạn (tra bộ nhớ, không đổi thứ tự lớp kiểm).
        var verifier = _factory.TryGet(inbound.ProviderCode);
        var provider = verifier is null ? ShippingWebhookTelemetry.UnknownProvider : verifier.ProviderCode.ToLowerInvariant();

        // ── 1. Kích thước (BodyLength do bên gọi đo trước khi đọc thân — không đọc thân vào bộ nhớ) ──
        var maxBytes = await ReadMaxBodyBytesAsync();
        if (inbound.BodyLength > maxBytes
            || (inbound.RawBody is { Length: > 0 } body && Encoding.UTF8.GetByteCount(body) > maxBytes))
        {
            return Reject(inbound, provider, WebhookFailureReasons.TooLarge, correlationId);
        }

        // ── 2. Hãng có verifier ──
        if (verifier is null)
            return Reject(inbound, provider, WebhookFailureReasons.NotConfigured, correlationId);

        // ── 3. Tenant ──
        var tenant = await _tenants.ResolveAsync(inbound.TenantCode, cancellationToken);
        if (!tenant.Resolved)
            return Reject(inbound, provider, WebhookFailureReasons.UnknownTenant, correlationId);

        using (_currentTenant.Change(tenant.TenantId))
        {
            // ── 4–5. IP → token → chữ ký riêng (verifier) ──
            var verification = await verifier.VerifyAsync(
                new WebhookVerificationContext(inbound.RawBody, inbound.SourceIp, inbound.HashToken, inbound.TenantCode, inbound.Headers),
                cancellationToken);

            if (!verification.Accepted)
            {
                // Nhãn lạ từ verifier ⇒ quy về not_configured (fail-closed + giữ cardinality metric hữu hạn).
                var reason = verification.FailureReason is { } r && WebhookFailureReasons.CodeOf(r) is not null
                    ? r
                    : WebhookFailureReasons.NotConfigured;
                return Reject(inbound, provider, reason, correlationId);
            }

            // ── 6. Chỉ SAU khi qua mọi lớp mới parse ──
            ProviderShipmentEvent parsed;
            try
            {
                parsed = await verifier.ParseAsync(inbound.RawBody, cancellationToken);
            }
            catch (Exception ex) when (ex is JsonException or FormatException
                                       || (ex is BusinessException be && be.Code == ShippingHubErrorCodes.WebhookMalformed))
            {
                return Reject(inbound, provider, WebhookFailureReasons.Malformed, correlationId);
            }

            if (!TryBuildEvent(parsed, inbound, out var tracking, out var statusCode, out var occurredAtUtc, out var payloadHash, out var providerEventId))
                return Reject(inbound, provider, WebhookFailureReasons.Malformed, correlationId);

            var entity = new ShipmentEvent(
                _guid.Create(),
                tenant.TenantId,
                provider,
                providerEventId,
                tracking,
                statusCode,
                occurredAtUtc,
                _clock.Now.ToUniversalTime(),
                payloadHash,
                CanonicalJsonHasher.PhienBanHienHanh,
                ShipmentWebhookPayloadMasker.Apply(inbound.RawBody) ?? string.Empty,
                Truncate(inbound.SourceIp, ShippingHubConsts.SourceIpMaxLength),
                Truncate(correlationId, ShippingHubConsts.CorrelationIdMaxLength));

            // ── 7. INSERT trong UoW riêng, bền vững TRƯỚC khi ACK ──
            try
            {
                using var uow = _uow.Begin(requiresNew: true, isTransactional: true);
                await _events.InsertAsync(entity, autoSave: true, cancellationToken: cancellationToken);
                await uow.CompleteAsync(cancellationToken);

                _logger.LogInformation(
                    "Webhook vận đơn đã ghi vết (Received). CorrelationId={CorrelationId} Provider={Provider} ShipmentEventId={ShipmentEventId}",
                    correlationId, provider, entity.Id);
                return new WebhookReceiveResult(true, 200, null, ShipmentEventStatus.Received, entity.Id, correlationId);
            }
            catch (Exception ex) when (ShippingHubViPhamRangBuoc.LaTrungTheoTen(ex, ShippingHubConsts.IndexNames.UxShipmentEventProviderEventId))
            {
                // 23505 ở UX_…_ProviderEventId: giao dịch trên ĐÃ BỊ HUỶ — KHÔNG đọc tiếp trong đó (25P02); đọc hash dòng gốc ở UoW MỚI (A1/E8).
                return await HandleDuplicateAsync(provider, providerEventId, payloadHash, correlationId, ex, cancellationToken);
            }
        }
    }

    private async Task<WebhookReceiveResult> HandleDuplicateAsync(
        string provider, string providerEventId, string newHash, string correlationId, Exception cause, CancellationToken ct)
    {
        string? originalHash;
        using (var uow = _uow.Begin(requiresNew: true, isTransactional: false))
        {
            var query = (await _events.GetQueryableAsync())
                .Where(e => e.ProviderCode == provider && e.ProviderEventId == providerEventId)
                .Select(e => e.PayloadHash);
            originalHash = await _exec.FirstOrDefaultAsync(query, ct);
            await uow.CompleteAsync(ct);
        }

        if (originalHash is null)
        {
            // Dòng append-only đã khiến 23505 phải đọc thấy được ở giao dịch mới ⇒ không thấy là bất thường (fail-closed: 500 ⇒ hãng gửi lại).
            throw new InvalidOperationException("Đụng unique index ProviderEventId của sổ sự kiện nhưng không đọc lại được dòng gốc.", cause);
        }

        if (string.Equals(originalHash, newHash, StringComparison.Ordinal))
        {
            _logger.LogInformation(
                "Webhook vận đơn trùng ProviderEventId — giữ dòng gốc, trả 200. CorrelationId={CorrelationId} Provider={Provider} result={Result}",
                correlationId, provider, ShippingWebhookTelemetry.ResultDuplicate);
            ShippingWebhookTelemetry.Received(_metrics, provider, ShippingWebhookTelemetry.ResultDuplicate);
        }
        else
        {
            // E8: xung đột khoá — phải điều tra thủ công; CẤM ghi đè dòng gốc; log KHÔNG kèm payload (BR-006), chỉ hash.
            _logger.LogError(
                "Webhook vận đơn xung đột payload: cùng ProviderEventId nhưng PayloadHash khác — giữ dòng gốc, trả 200. CorrelationId={CorrelationId} Provider={Provider} ErrorCode={ErrorCode} OldHash={OldHash} NewHash={NewHash} result={Result}",
                correlationId, provider, PayloadConflictErrorCode, originalHash, newHash, ShippingWebhookTelemetry.ResultPayloadConflict);
            ShippingWebhookTelemetry.Received(_metrics, provider, ShippingWebhookTelemetry.ResultPayloadConflict);
        }

        return new WebhookReceiveResult(true, 200, null, null, null, correlationId);
    }

    /// <summary>Kiểm sự kiện đã parse + dựng khoá/hash. Sai ⇒ <c>false</c> (⇒ <c>0203</c>, không ném <see cref="ArgumentException"/> từ entity — sẽ thành 500 và hãng retry vô hạn).</summary>
    private static bool TryBuildEvent(
        ProviderShipmentEvent? parsed,
        WebhookInbound inbound,
        out string tracking,
        out string statusCode,
        out DateTime? occurredAtUtc,
        out string payloadHash,
        out string providerEventId)
    {
        tracking = statusCode = payloadHash = providerEventId = string.Empty;
        occurredAtUtc = null;

        if (parsed is null
            || string.IsNullOrWhiteSpace(parsed.ProviderTrackingCode) || parsed.ProviderTrackingCode.Length > ShippingHubConsts.ProviderTrackingCodeMaxLength
            || string.IsNullOrWhiteSpace(parsed.ProviderStatusCode) || parsed.ProviderStatusCode.Length > ShippingHubConsts.ProviderStatusCodeMaxLength
            || (!string.IsNullOrWhiteSpace(parsed.ProviderEventId) && parsed.ProviderEventId.Length > ShippingHubConsts.ProviderEventIdMaxLength))
        {
            return false;
        }

        try
        {
            // Bam NÉM BusinessException khi thân không phải JSON hợp lệ (hãng gửi form/XML) ⇒ không băm/không lưu ⇒ 0203.
            payloadHash = CanonicalJsonHasher.Bam(inbound.RawBody);
        }
        catch (BusinessException)
        {
            return false;
        }

        tracking = parsed.ProviderTrackingCode;
        statusCode = parsed.ProviderStatusCode;
        providerEventId = ShipmentEventKeys.ProviderEventId(parsed.ProviderEventId, payloadHash);
        occurredAtUtc = parsed.ProviderOccurredAtUtc switch
        {
            null => null,
            { Kind: DateTimeKind.Local } local => local.ToUniversalTime(),
            { Kind: DateTimeKind.Unspecified } unspecified => DateTime.SpecifyKind(unspecified, DateTimeKind.Utc),
            var utc => utc,
        };
        return true;
    }

    /// <summary>Từ chối: 0 dòng, log <c>Warning</c> KHÔNG payload (BR-006) + metric. <c>malformed</c> kèm độ dài body + SHA-256 body (SRS-delta S8).</summary>
    private WebhookReceiveResult Reject(WebhookInbound inbound, string provider, string reason, string correlationId)
    {
        var code = WebhookFailureReasons.CodeOf(reason)!;
        var http = HttpStatusOf(reason);

        if (reason == WebhookFailureReasons.Malformed)
        {
            var bodyBytes = Encoding.UTF8.GetBytes(inbound.RawBody ?? string.Empty);
            _logger.LogWarning(
                "Webhook vận đơn bị từ chối. CorrelationId={CorrelationId} Provider={Provider} SourceIp={SourceIp} reason={Reason} ErrorCode={ErrorCode} BodyLength={BodyLength} BodyHash={BodyHash}",
                correlationId, provider, Truncate(inbound.SourceIp, ShippingHubConsts.SourceIpMaxLength), reason, code,
                bodyBytes.Length, Convert.ToHexStringLower(SHA256.HashData(bodyBytes)));
        }
        else
        {
            _logger.LogWarning(
                "Webhook vận đơn bị từ chối. CorrelationId={CorrelationId} Provider={Provider} SourceIp={SourceIp} reason={Reason} ErrorCode={ErrorCode}",
                correlationId, provider, Truncate(inbound.SourceIp, ShippingHubConsts.SourceIpMaxLength), reason, code);
        }

        ShippingWebhookTelemetry.Rejected(_metrics, provider, reason);
        return new WebhookReceiveResult(false, http, code, null, null, correlationId);
    }

    /// <summary>HTTP của từng nhãn (SRS §6.2; <c>unknown_tenant</c> = 404 do receiver mang — arch §3.5 mã <c>0207</c>).</summary>
    public static int HttpStatusOf(string reason) => reason switch
    {
        WebhookFailureReasons.Malformed => 400,
        WebhookFailureReasons.IpNotAllowed => 403,
        WebhookFailureReasons.BadToken => 403,
        WebhookFailureReasons.NotConfigured => 403,
        WebhookFailureReasons.UnknownTenant => 404,
        WebhookFailureReasons.TooLarge => 413,
        _ => 403,
    };

    private async Task<int> ReadMaxBodyBytesAsync()
    {
        var raw = await _settings.GetOrNullAsync(ShippingHubSettingNames.MaxWebhookBodyBytes);
        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) && v >= 1
            ? v
            : ShippingHubSettingNames.Defaults.MaxWebhookBodyBytes;
    }

    private static string? Truncate(string? value, int max)
        => value is null || value.Length <= max ? value : value[..max];
}
