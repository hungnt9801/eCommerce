using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using eCommerce.Kernel.Locking;
using eCommerce.Kernel.Observability;
using eCommerce.Messaging.Idempotency;
using eCommerce.ShippingHub.Carriers.Cod;
using eCommerce.ShippingHub.Webhooks;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Auditing;
using Volo.Abp.Authorization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.Settings;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;
using Volo.Abp.Users;
using Volo.Abp.Validation;

namespace eCommerce.ShippingHub.Shipments;

/// <summary><b>Một cửa đổi COD</b> (<c>shp-003</c> D9): không đường nào khác được đổi <c>CodAmount</c> của vận đơn đã gửi hãng.</summary>
public interface IShipmentCodAdjuster
{
    Task<CodAdjustmentDto> RequestAsync(Guid shipmentId, RequestCodAdjustmentDto input);
    Task<CodAdjustmentDto> VerifyAsync(Guid adjustmentId, string otp);
    Task<CodAdjustmentDto> ApproveAsync(Guid adjustmentId);
    Task<CodAdjustmentDto> RejectAsync(Guid adjustmentId, string? reason);

    /// <summary>Đóng tay yêu cầu <c>Unknown</c>: đối soát một lần bằng <paramref name="reconciler"/>, chưa kết luận được thì <c>Failed</c>. Chỉ đường này cần bộ đối soát.</summary>
    Task<CodAdjustmentDto> CloseUnknownAsync(Guid adjustmentId, string? reason, IShipmentCodReconciler reconciler);
}

/// <summary>
/// Yêu cầu / xác thực OTP / duyệt / từ chối / đóng tay đổi COD (<c>SHP-003-arch</c> §5.1, §5.4). Thứ tự kiểm là hợp đồng: chỉ điều kiện <b>không</b> phụ thuộc dữ liệu đã ghi được kiểm trước khoá; trạng thái vận đơn, trần/ngày
/// và "số không đổi" kiểm SAU bước tra phát lại — nếu không, gửi lại một yêu cầu đã thành công sẽ nhận lỗi giả (BR-012).
/// Bên gọi phải ở <c>[UnitOfWork(isTransactional: false)]</c>: lời gọi hãng nằm ngoài transaction, mỗi pha ghi tự mở UoW <c>requiresNew</c> (BR-18).
/// Khoá: <c>shipping:cod-adjust</c> (chờ <c>LockWaitSeconds</c>) → khoá của guard idempotency.
/// Từ khi giành được khoá, client ngắt kết nối không còn cắt được việc gì: repository/UoW/guard của ABP tự lấy token của request, bị huỷ sau khi hãng đã nhận lệnh thì kết quả sẽ không được ghi.
/// </summary>
public class ShipmentCodAdjuster : IShipmentCodAdjuster, ITransientDependency
{
    /// <summary>Phạm vi khoá idempotency; khoá đầy đủ <c>CodAdjust:{tenant|host}:{shipmentId}:{requestKey}</c>, trùng cột <c>IdempotencyKey</c>.</summary>
    public const string IdempotencyScope = "CodAdjust";

    /// <summary>Phạm vi khoá của một lần nhập OTP; khoá đầy đủ <c>CodAdjustVerify:{adjustmentId}:{OtpAttemptCount}</c>. 🚨 Không bao giờ chứa OTP: khoá có thể ra log (SRS §7).</summary>
    public const string VerifyIdempotencyScope = "CodAdjustVerify";

    private readonly IRepository<Shipment, Guid> _shipments;
    private readonly IRepository<ShipmentCodAdjustment, Guid> _adjustments;
    private readonly CodProviderGate _gate;
    private readonly CodAdjustmentWriter _writer;
    private readonly ShipmentCodProviderStep _providerStep;
    private readonly IAsyncQueryableExecuter _exec;
    private readonly IUnitOfWorkManager _uow;
    private readonly IAbpDistributedLock _lock;
    private readonly IIdempotencyGuard _guard;
    private readonly ISettingProvider _settings;
    private readonly IGuidGenerator _guid;
    private readonly IClock _clock;
    private readonly ICurrentUser _user;
    private readonly ICorrelationIdProvider _correlation;
    private readonly ILogger<ShipmentCodAdjuster> _logger;
    private readonly IAuditingManager? _auditing;
    private readonly ICancellationTokenProvider _cancellation;
    private readonly eCommerceMetrics? _metrics;

    public ShipmentCodAdjuster(
        IRepository<Shipment, Guid> shipments,
        IRepository<ShipmentCodAdjustment, Guid> adjustments,
        CodProviderGate gate,
        CodAdjustmentWriter writer,
        ShipmentCodProviderStep providerStep,
        IAsyncQueryableExecuter exec,
        IUnitOfWorkManager uow,
        IAbpDistributedLock distributedLock,
        IIdempotencyGuard guard,
        ISettingProvider settings,
        IGuidGenerator guid,
        IClock clock,
        ICurrentUser user,
        ICorrelationIdProvider correlation,
        ILogger<ShipmentCodAdjuster> logger,
        IAuditingManager? auditing = null,
        ICancellationTokenProvider? cancellation = null,
        eCommerceMetrics? metrics = null)
    {
        _shipments = shipments;
        _adjustments = adjustments;
        _gate = gate;
        _writer = writer;
        _providerStep = providerStep;
        _exec = exec;
        _uow = uow;
        _lock = distributedLock;
        _guard = guard;
        _settings = settings;
        _guid = guid;
        _clock = clock;
        _user = user;
        _correlation = correlation;
        _logger = logger;
        _auditing = auditing;
        _cancellation = cancellation ?? NullCancellationTokenProvider.Instance;
        _metrics = metrics;
    }

    // ═════════════════════════ Yêu cầu (§5.1) ═════════════════════════

    /// <summary>Đầu vào đã kiểm của một yêu cầu; <see cref="Reason"/> là bản đã che.</summary>
    private sealed record ValidRequest(Guid ShipmentId, long NewMinorUnits, string Currency, string Reason, string IdempotencyKey, string PayloadHash, Guid RequestedBy);

    public async Task<CodAdjustmentDto> RequestAsync(Guid shipmentId, RequestCodAdjustmentDto input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var userId = CurrentUserId();

        var requestKey = EnsureRequestKey(input);
        var shipment = await ReadShipmentAsync(shipmentId);
        if (shipment?.ProviderTrackingCode is null)
            throw new BusinessException(ShippingHubErrorCodes.CodShipmentNotFound).WithData("shipmentId", shipmentId);
        var provider = await _gate.EnsureReadyAsync(shipment.ProviderCode);
        var newMinorUnits = EnsureAmount(input, shipment, provider);
        var reason = MaskReason(input.Reason);

        var key = IdempotencyKey.Cua(IdempotencyScope, $"{shipment.TenantId?.ToString() ?? ShippingHubConsts.HostTenantKey}:{shipment.Id}:{requestKey}");
        var payload = JsonSerializer.Serialize(new { shipmentId = shipment.Id, newMinor = newMinorUnits, currency = shipment.CodCurrency, reason = input.Reason!.Trim() });
        var request = new ValidRequest(shipment.Id, newMinorUnits, shipment.CodCurrency, reason, key.ToString(), CanonicalJsonHasher.Bam(payload), userId);

        await using var handle = await AcquireAsync(shipment);
        using var uninterrupted = _cancellation.Use(CancellationToken.None);

        // Tra theo DÒNG trước guard: guard giữ mã băm của lần thử đầu, kể cả khi lần đó bị từ chối rồi client sửa số và gửi lại cùng khoá.
        if (await ReadReplayAsync(request) is { } replayId)
            return await ReadDtoAsync(replayId);

        return await ReadDtoAsync(await RunOnceAsync(key, payload, shipmentId, () => HandleRequestAsync(request, provider)));
    }

    /// <summary>Chạy <paramref name="handle"/> qua guard idempotency; đã chạy xong với cùng khoá + nội dung ⇒ trả <c>AdjustmentId</c> của lần đó.</summary>
    private async Task<Guid> RunOnceAsync(IdempotencyKey key, string payload, Guid shipmentId, Func<Task<Guid>> handle)
    {
        IdempotencyOutcome outcome;
        using (var uow = _uow.Begin(requiresNew: true, isTransactional: false)) // bản ghi guard phải commit sớm, không nằm trong transaction của pha ghi
        {
            outcome = await _guard.ThucThiAsync(key, payload, async _ => (await handle()).ToString("D"), CancellationToken.None);
            await uow.CompleteAsync();
        }

        if (outcome.LaLoi)
            throw new BusinessException(outcome.ErrorCode!).WithData("shipmentId", shipmentId);
        return Guid.ParseExact(outcome.Result!, "D");
    }

    /// <summary>Phần chạy trong khoá + guard: tra phát lại, ghi yêu cầu, rồi gọi hãng nếu không phải chờ duyệt. Trả <c>AdjustmentId</c>.</summary>
    private async Task<Guid> HandleRequestAsync(ValidRequest request, CodProviderContext provider)
    {
        ShipmentCodAdjustment recorded;
        Shipment shipment;
        CodApprovalDecision decision;
        try
        {
            using var uow = _uow.Begin(requiresNew: true, isTransactional: true);
            if (await FindReplayAsync(request) is { } replayId) // tra lại trong transaction: khoá phân tán có thể đã mất hiệu lực sau lần tra đầu
                return replayId;

            (recorded, shipment, decision) = await RecordAsync(request, provider);
            await uow.CompleteAsync();
        }
        catch (Exception ex) when (ShippingHubViPhamRangBuoc.LaTrungYeuCauDoiCod(ex))
        {
            // UoW trên đã hỏng vì 23505 ⇒ đọc ở UoW mới: cùng khoá thì là bản gửi lại, khác khoá thì vận đơn đang có yêu cầu khác.
            return await ReadReplayAsync(request) ?? throw InProgress(request.ShipmentId, ex);
        }

        ShippingCodTelemetry.Requested(_metrics, shipment.ProviderCode, recorded);
        _logger.LogInformation(
            "Đổi COD: đã ghi yêu cầu. Provider={Provider} ShipmentId={ShipmentId} AdjustmentId={AdjustmentId} OldCodAmount={OldCodAmount} NewCodAmount={NewCodAmount} Status={Status} PendingReason={PendingReason} Threshold={Threshold} RequestedBy={RequestedBy} CorrelationId={CorrelationId}",
            shipment.ProviderCode, shipment.Id, recorded.Id, recorded.OldCodAmount, recorded.NewCodAmount, recorded.Status, decision,
            provider.Settings.ApprovalThresholdMinorUnits, recorded.RequestedBy, recorded.CorrelationId);

        if (recorded.Status == CodAdjustmentStatus.Requested)
            await _providerStep.RunAsync(shipment, recorded, provider);
        return recorded.Id;
    }

    /// <summary>Yêu cầu đã ghi với cùng khoá, ở MỌI trạng thái (kể cả đã đóng). Guard không so nội dung khi lần trước lỗi ⇒ so ở đây.</summary>
    /// <exception cref="BusinessException"><c>eCommerce:Messaging:0001</c> khi cùng khoá mà khác nội dung.</exception>
    private async Task<Guid?> FindReplayAsync(ValidRequest request)
    {
        var existing = await _adjustments.FindAsync(a => a.IdempotencyKey == request.IdempotencyKey);
        if (existing is not null && !string.Equals(existing.PayloadHash, request.PayloadHash, StringComparison.Ordinal))
            throw new BusinessException(ShippingHubConsts.MaXungDotPayloadMessaging).WithData("adjustmentId", existing.Id);
        return existing?.Id;
    }

    private async Task<Guid?> ReadReplayAsync(ValidRequest request)
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        var replayId = await FindReplayAsync(request);
        await uow.CompleteAsync();
        return replayId;
    }

    /// <summary>Các kiểm phụ thuộc trạng thái (chỉ cho yêu cầu MỚI, đúng thứ tự §5.1 9 (b)–(f)) rồi INSERT + outbox. Ném ⇒ UoW của bên gọi huỷ, 0 dòng.</summary>
    private async Task<(ShipmentCodAdjustment, Shipment, CodApprovalDecision)> RecordAsync(ValidRequest request, CodProviderContext provider)
    {
        var history = (await _adjustments.GetQueryableAsync()).Where(a => a.ShipmentId == request.ShipmentId);
        if (await _exec.AnyAsync(history.Where(a => CodAdjustmentStateMachine.OpenStatuses.Contains(a.Status))))
            throw InProgress(request.ShipmentId, null);

        var shipment = await _shipments.GetAsync(request.ShipmentId);
        EnsureShipmentAllowsChange(shipment, provider);

        var nowUtc = NowUtc();
        if (provider.Settings.MaxAdjustmentsPerShipmentPerDay is { } cap)
        {
            var (startUtc, endUtc) = CodApprovalPolicy.DailyCapWindow(nowUtc);
            var today = await _exec.CountAsync(history.Where(a => a.RequestedAtUtc >= startUtc && a.RequestedAtUtc < endUtc));
            if (today >= cap)
                throw new BusinessException(ShippingHubErrorCodes.CodAdjustDailyLimitExceeded).WithData("shipmentId", shipment.Id).WithData("limit", cap);
        }

        var oldMinorUnits = ShippingMoney.ToVndMinorUnits(shipment.CodAmount);
        if (oldMinorUnits == request.NewMinorUnits)
            throw AmountInvalid("Unchanged");

        var decision = CodApprovalPolicy.Decide(
            request.NewMinorUnits, oldMinorUnits, provider.Settings.ApprovalThresholdMinorUnits, provider.Settings.MaxAdjustmentsPerShipmentPerDay);
        var lastAttemptNo = await _exec.MaxAsync(history.Select(a => (int?)a.AttemptNo)) ?? 0;
        var adjustment = new ShipmentCodAdjustment(
            _guid.Create(), shipment.TenantId, shipment.Id, lastAttemptNo + 1, shipment.CodAmount, request.NewMinorUnits, request.Currency, request.Reason,
            requiresApproval: decision != CodApprovalDecision.NotRequired, provider.RequiresOtp, request.IdempotencyKey, request.PayloadHash, request.RequestedBy, nowUtc, CorrelationId());

        await _adjustments.InsertAsync(adjustment, autoSave: true);
        await _writer.PublishAsync(CodEtoFactory.Requested(adjustment, shipment, _guid.Create(), nowUtc));
        return (adjustment, shipment, decision);
    }

    // ═════════════════════════ Xác thực OTP (§5.4) ═════════════════════════

    /// <param name="adjustmentId">Yêu cầu đang chờ OTP.</param>
    /// <param name="otp">🚨 Chỉ đi thẳng tới lời gọi hãng: CẤM log, lưu, đưa vào khoá/nội dung chống trùng hay dữ liệu ngoại lệ (BR-04).</param>
    public async Task<CodAdjustmentDto> VerifyAsync(Guid adjustmentId, string otp)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(otp);
        otp = otp.Trim();

        var (adjustment, shipment) = await ReadWithShipmentAsync(adjustmentId);
        var provider = await _gate.EnsureReadyAsync(shipment.ProviderCode);
        if (adjustment.RequiresOtp && !provider.RequiresOtp) // cấu hình đổi trong lúc chờ OTP: không đoán hãng còn nhận OTP này không
            throw CodProviderGate.NotConfigured(shipment.ProviderCode, "Cod.RequiresOtpToChangeCod");

        await using var handle = await AcquireAsync(shipment);
        using var uninterrupted = _cancellation.Use(CancellationToken.None);

        (adjustment, shipment) = await ReadWithShipmentAsync(adjustmentId); // cả hai có thể đã đổi trong lúc chờ khoá
        var key = IdempotencyKey.Cua(VerifyIdempotencyScope, $"{adjustment.Id}:{adjustment.OtpAttemptCount}");
        var payload = JsonSerializer.Serialize(new { adjustmentId = adjustment.Id, otpAttemptNo = adjustment.OtpAttemptCount });
        return await ReadDtoAsync(await RunOnceAsync(key, payload, shipment.Id, () => HandleVerifyAsync(adjustment, shipment, provider, otp)));
    }

    /// <summary>Phần chạy trong khoá + guard. Mọi nhánh chặn trước <see cref="ShipmentCodProviderStep.ChangeWithOtpAsync"/> đều 0 lời gọi hãng.</summary>
    private async Task<Guid> HandleVerifyAsync(ShipmentCodAdjustment adjustment, Shipment shipment, CodProviderContext provider, string otp)
    {
        CodAdjustmentStateMachine.EnsureCanVerify(adjustment.Status);

        var maxAttempts = provider.Settings.OtpMaxAttempts!.Value;
        var nowUtc = NowUtc();
        if (adjustment.IsOtpOverdue(nowUtc) || adjustment.OtpAttemptCount >= maxAttempts) // vế sau: trần bị hạ trong lúc chờ nhập lại (§3.2 #8)
            throw await ExpireOtpAsync(adjustment, shipment, maxAttempts, nowUtc);
        EnsureShipmentAllowsChange(shipment, provider); // vận đơn có thể đã giao/huỷ trong lúc chờ OTP (D-119)

        await _writer.TransitionAsync(adjustment.Id, a =>
        {
            a.BeginOtpAttempt(nowUtc, maxAttempts);
            return Task.CompletedTask;
        });
        await _providerStep.ChangeWithOtpAsync(shipment, adjustment, provider, otp);
        return adjustment.Id;
    }

    /// <summary>Đóng yêu cầu có OTP hết hiệu lực rồi trả <c>0303</c> để bên gọi ném; muốn tiếp thì tạo yêu cầu mới.</summary>
    private async Task<BusinessException> ExpireOtpAsync(ShipmentCodAdjustment adjustment, Shipment shipment, int maxAttempts, DateTime nowUtc)
    {
        await _writer.TransitionAsync(adjustment.Id, a =>
        {
            a.ExpireOtp(nowUtc, maxAttempts);
            return _writer.PublishAsync(CodEtoFactory.Failed(a, shipment, _guid.Create(), nowUtc));
        });
        ShippingCodTelemetry.Failed(_metrics, shipment.ProviderCode, ShippingCodTelemetry.ReasonOtpExpired);
        _logger.LogWarning(
            "Đổi COD: OTP hết hiệu lực, đóng yêu cầu. Provider={Provider} AdjustmentId={AdjustmentId} OtpAttemptCount={OtpAttemptCount} ErrorCode={ErrorCode} CorrelationId={CorrelationId}",
            shipment.ProviderCode, adjustment.Id, adjustment.OtpAttemptCount, ShippingHubErrorCodes.CodOtpInvalidOrExpired, adjustment.CorrelationId);
        return new BusinessException(ShippingHubErrorCodes.CodOtpInvalidOrExpired).WithData("adjustmentId", adjustment.Id);
    }

    // ═════════════════════════ Duyệt / từ chối (§5.4) ═════════════════════════

    public async Task<CodAdjustmentDto> ApproveAsync(Guid adjustmentId)
    {
        var userId = CurrentUserId();
        var (adjustment, shipment) = await ReadWithShipmentAsync(adjustmentId);
        CodAdjustmentStateMachine.EnsureAllowed(adjustment.Status, CodAdjustmentStatus.Requested); // 0305 trước khi đọc cấu hình/giành khoá; entity kiểm lại lúc ghi

        var provider = await _gate.EnsureReadyAsync(shipment.ProviderCode);
        if (provider.RequiresOtp != adjustment.RequiresOtp) // cấu hình đổi trong lúc chờ duyệt: không đoán luồng 1 bước hay 2 bước — từ chối rồi tạo yêu cầu mới
            throw CodProviderGate.NotConfigured(shipment.ProviderCode, "Cod.RequiresOtpToChangeCod");
        if (provider.Settings.RequireDistinctApprover && adjustment.RequestedBy == userId)
        {
            Audit(adjustment.Id, "PendingApproval->Requested DENIED (self-approval)", userId);
            throw new BusinessException(ShippingHubErrorCodes.CodChangeNotPermitted).WithData("adjustmentId", adjustmentId).WithData("reason", "SelfApproval");
        }

        await using var handle = await AcquireAsync(shipment);
        using var uninterrupted = _cancellation.Use(CancellationToken.None);

        shipment = await ReadShipmentAsync(shipment.Id) ?? throw new EntityNotFoundException(typeof(Shipment), shipment.Id);
        EnsureShipmentAllowsChange(shipment, provider); // vận đơn có thể đã giao trong lúc chờ duyệt

        await _writer.TransitionAsync(adjustmentId, a =>
        {
            a.Approve(userId, NowUtc());
            return Task.CompletedTask;
        });
        Audit(adjustmentId, "PendingApproval->Requested", userId);

        await _providerStep.RunAsync(shipment, adjustment, provider);
        return await ReadDtoAsync(adjustmentId);
    }

    /// <remarks>Không giành khoá: 0 lời gọi hãng, và <c>xmin</c> chặn ca duyệt/từ chối cùng lúc (<c>0309</c>).</remarks>
    public async Task<CodAdjustmentDto> RejectAsync(Guid adjustmentId, string? reason)
    {
        var userId = CurrentUserId();
        var masked = MaskReason(reason);
        var (_, shipment) = await ReadWithShipmentAsync(adjustmentId);

        await _writer.TransitionAsync(adjustmentId, a =>
        {
            a.Reject(masked);
            return _writer.PublishAsync(CodEtoFactory.Failed(a, shipment, _guid.Create(), NowUtc()));
        });
        Audit(adjustmentId, "PendingApproval->Rejected", userId);
        return await ReadDtoAsync(adjustmentId);
    }

    // ═════════════════════════ Đóng tay (§5.4, §3.2 #18) ═════════════════════════

    public async Task<CodAdjustmentDto> CloseUnknownAsync(Guid adjustmentId, string? reason, IShipmentCodReconciler reconciler)
    {
        var userId = CurrentUserId();
        var masked = MaskReason(reason);
        var (adjustment, shipment) = await ReadWithShipmentAsync(adjustmentId);
        EnsureUnknown(adjustment);

        await using var handle = await AcquireAsync(shipment);
        using var uninterrupted = _cancellation.Use(CancellationToken.None);

        (adjustment, shipment) = await ReadWithShipmentAsync(adjustmentId); // job có thể đã kết luận trong lúc chờ khoá
        EnsureUnknown(adjustment);
        await reconciler.ReconcileCoreAsync(shipment.Id, ShipmentEventKeys.ManualRunId(NowUtc()));

        var closed = await _writer.TryTransitionAsync(adjustmentId, async a =>
        {
            if (a.Status != CodAdjustmentStatus.Unknown)
                return false; // đối soát vừa kết luận được ⇒ giữ kết quả đó, không đóng

            a.CloseUnknown(userId, masked, NowUtc());
            await _writer.PublishAsync(CodEtoFactory.Failed(a, shipment, _guid.Create(), NowUtc()));
            return true;
        });
        Audit(adjustmentId, closed ? "Unknown->Failed (closed)" : "CloseUnknown resolved by reconcile", userId);
        return await ReadDtoAsync(adjustmentId);
    }

    private static void EnsureUnknown(ShipmentCodAdjustment adjustment)
    {
        if (adjustment.Status != CodAdjustmentStatus.Unknown)
            throw new BusinessException(ShippingHubErrorCodes.CodChangeNotPermitted).WithData("adjustmentId", adjustment.Id).WithData("from", adjustment.Status.ToString());
    }

    // ═════════════════════════ Kiểm đầu vào ═════════════════════════

    private static string EnsureRequestKey(RequestCodAdjustmentDto input)
    {
        var key = input.RequestKey?.Trim();
        if (string.IsNullOrEmpty(key) || input.RequestKey!.Length > ShippingHubConsts.RequestKeyMaxLength
            || (input.IdempotencyKeyHeader is { } header && !string.Equals(header.Trim(), key, StringComparison.Ordinal)))
        {
            throw new BusinessException(ShippingHubErrorCodes.CodRequestKeyInvalid);
        }

        return key;
    }

    /// <summary>Số âm phải bị chặn TRƯỚC <see cref="ShippingMoney.ToVndMinorUnits"/> (hàm đó coi âm là lỗi lập trình ⇒ HTTP 500).</summary>
    private static long EnsureAmount(RequestCodAdjustmentDto input, Shipment shipment, CodProviderContext provider)
    {
        if (input.NewCodAmount < 0m)
            throw AmountInvalid("Negative");
        var minorUnits = ShippingMoney.ToVndMinorUnits(input.NewCodAmount); // 0111 khi có phần lẻ
        if (minorUnits > provider.MaxCodAmountMinorUnits)
            throw AmountInvalid("AboveProviderMax");
        if (!string.Equals(input.Currency, shipment.CodCurrency, StringComparison.Ordinal))
            throw AmountInvalid("CurrencyMismatch");
        return minorUnits;
    }

    /// <summary>Lý do đã che, còn đủ độ dài tối thiểu SAU khi che (CHECK của DB áp trên bản lưu).</summary>
    private static string MaskReason(string? reason)
    {
        var masked = ShipmentCodAdjustment.EnsureReason(ShipmentWebhookPayloadMasker.Apply(ShipmentCodAdjustment.EnsureReason(reason)));
        if (masked.Length <= ShippingHubConsts.ReasonMaxLength)
            return masked;
        throw new AbpValidationException(new List<ValidationResult>
        {
            new($"Lý do tối đa {ShippingHubConsts.ReasonMaxLength} ký tự.", ["reason"]),
        });
    }

    private static void EnsureShipmentAllowsChange(Shipment shipment, CodProviderContext provider)
    {
        if (!provider.Client.CanChangeCodInStatus(shipment.Status))
            throw new BusinessException(ShippingHubErrorCodes.CodChangeNotPermitted).WithData("shipmentId", shipment.Id).WithData("status", shipment.Status.ToString());
    }

    private static BusinessException AmountInvalid(string reason) => new BusinessException(ShippingHubErrorCodes.CodAmountInvalid).WithData("reason", reason);

    private static BusinessException InProgress(Guid shipmentId, Exception? inner)
        => new BusinessException(ShippingHubErrorCodes.CodAdjustInProgress, innerException: inner).WithData("shipmentId", shipmentId);

    // ═════════════════════════ Hỗ trợ ═════════════════════════

    private async Task<IAbpDistributedLockHandle> AcquireAsync(Shipment shipment)
    {
        var name = ShippingHubLockKeys.CodAdjustment(shipment.TenantId, shipment.Id);
        var raw = await _settings.GetOrNullAsync(ShippingHubSettingNames.LockWaitSeconds);
        var seconds = int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) && v >= 1 ? v : ShippingHubSettingNames.Defaults.LockWaitSeconds;
        return await _lock.TryAcquireAsync(name, TimeSpan.FromSeconds(seconds))
               ?? throw new BusinessException(LockErrorCodes.KhongGianhDuocKhoa).WithData("khoa", name);
    }

    private async Task<Shipment?> ReadShipmentAsync(Guid shipmentId)
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        var shipment = await _shipments.FindAsync(shipmentId);
        await uow.CompleteAsync();
        return shipment;
    }

    private async Task<(ShipmentCodAdjustment, Shipment)> ReadWithShipmentAsync(Guid adjustmentId)
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        var adjustment = await _adjustments.GetAsync(adjustmentId);
        var shipment = await _shipments.GetAsync(adjustment.ShipmentId);
        await uow.CompleteAsync();
        return (adjustment, shipment);
    }

    private async Task<CodAdjustmentDto> ReadDtoAsync(Guid adjustmentId)
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        var adjustment = await _adjustments.GetAsync(adjustmentId);
        await uow.CompleteAsync();
        return CodAdjustmentMapper.ToDto(adjustment);
    }

    /// <summary>Dấu vết người duyệt/từ chối (<c>D-635</c>): sổ audit ABP + log; không kèm lý do.</summary>
    private void Audit(Guid adjustmentId, string transition, Guid userId)
    {
        _auditing?.Current?.Log.Comments.Add($"CodAdjustment {adjustmentId}: {transition}; by {userId:N}.");
        _logger.LogWarning(
            "[SHP-AUDIT] CodAdjustment {AdjustmentId}: {Transition}; by {UserId}. CorrelationId={CorrelationId}", adjustmentId, transition, userId.ToString("N"), CorrelationId());
    }

    private Guid CurrentUserId() => _user.Id ?? throw new AbpAuthorizationException("Đổi COD bắt buộc có người dùng đăng nhập (audit).");

    private string CorrelationId()
    {
        var id = _correlation.Get() ?? Guid.NewGuid().ToString("N");
        return id.Length <= ShippingHubConsts.CorrelationIdMaxLength ? id : id[..ShippingHubConsts.CorrelationIdMaxLength];
    }

    private DateTime NowUtc() => _clock.Now.ToUniversalTime();
}
