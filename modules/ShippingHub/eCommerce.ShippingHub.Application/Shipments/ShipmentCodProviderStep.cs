using eCommerce.Kernel.Observability;
using eCommerce.ShippingHub.Carriers;
using eCommerce.ShippingHub.Carriers.Cod;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.Timing;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// Bước gọi hãng của một yêu cầu đổi COD (<c>SHP-003-arch</c> §5.2–§5.3): gọi NGOÀI transaction, rồi ghi kết quả ở UoW riêng.
/// Lời gọi đổi đúng một lần, không thử lại. Hãng từ chối ⇒ <c>Failed</c>; không biết kết quả ⇒ <c>Unknown</c> + dòng lệch; cả hai ghi xong RỒI mới ném mã.
/// "Thành công" của hãng chưa đủ: phải đọc lại đúng số mới thì <c>CodAmount</c> mới đổi (BR-10).
/// Bên gọi giữ khoá <c>shipping:cod-adjust</c> và đã commit yêu cầu ở <c>Requested</c> (hoặc <c>OtpSent</c> khi xác thực OTP). Client ngắt kết nối không cắt lời gọi hãng.
/// </summary>
public class ShipmentCodProviderStep : ITransientDependency
{
    private readonly CodAdjustmentWriter _writer;
    private readonly IRepository<Shipment, Guid> _shipments;
    private readonly IRepository<ShipmentCodRecord, Guid> _codRecords;
    private readonly ShipmentCodRecordProvisioner _provisioner;
    private readonly IShipmentCodLedgerRepository _ledger;
    private readonly ShipmentDiscrepancyWriter _discrepancies;
    private readonly IDistributedEventBus _bus;
    private readonly IGuidGenerator _guid;
    private readonly IClock _clock;
    private readonly ILogger<ShipmentCodProviderStep> _logger;
    private readonly eCommerceMetrics? _metrics;

    public ShipmentCodProviderStep(
        CodAdjustmentWriter writer,
        IRepository<Shipment, Guid> shipments,
        IRepository<ShipmentCodRecord, Guid> codRecords,
        ShipmentCodRecordProvisioner provisioner,
        IShipmentCodLedgerRepository ledger,
        ShipmentDiscrepancyWriter discrepancies,
        IDistributedEventBus bus,
        IGuidGenerator guid,
        IClock clock,
        ILogger<ShipmentCodProviderStep> logger,
        eCommerceMetrics? metrics = null)
    {
        _writer = writer;
        _shipments = shipments;
        _codRecords = codRecords;
        _provisioner = provisioner;
        _ledger = ledger;
        _discrepancies = discrepancies;
        _bus = bus;
        _guid = guid;
        _clock = clock;
        _logger = logger;
        _metrics = metrics;
    }

    /// <summary>Yêu cầu <c>Requested</c>: hãng cần OTP ⇒ xin OTP; không cần ⇒ đổi thẳng rồi đọc lại.</summary>
    /// <exception cref="BusinessException">Mã theo kết quả của hãng — trạng thái đã ghi trước khi ném.</exception>
    public Task RunAsync(Shipment shipment, ShipmentCodAdjustment adjustment, CodProviderContext provider)
    {
        var request = BuildRequest(shipment, adjustment);
        return adjustment.RequiresOtp
            ? RequestOtpAsync(shipment, adjustment, provider, request)
            : ChangeAsync(shipment, adjustment, provider, request, otp: null);
    }

    /// <summary>Yêu cầu <c>OtpSent</c>: đổi COD kèm OTP rồi đọc lại. 🚨 <paramref name="otp"/> chỉ sống trong lời gọi này (BR-04).</summary>
    /// <exception cref="BusinessException"><c>0303</c>/<c>0306</c> khi hãng báo OTP sai; mã khác theo kết quả của hãng — trạng thái đã ghi trước khi ném.</exception>
    public Task ChangeWithOtpAsync(Shipment shipment, ShipmentCodAdjustment adjustment, CodProviderContext provider, string otp)
        => ChangeAsync(shipment, adjustment, provider, BuildRequest(shipment, adjustment), otp);

    private static CodChangeRequest BuildRequest(Shipment shipment, ShipmentCodAdjustment adjustment)
        => new(shipment.ProviderTrackingCode!, ShippingMoney.ToVndMinorUnits(adjustment.NewCodAmount), adjustment.Currency, adjustment.CorrelationId);

    private async Task RequestOtpAsync(Shipment shipment, ShipmentCodAdjustment adjustment, CodProviderContext provider, CodChangeRequest request)
    {
        CodProviderOtpRequestResult result;
        try
        {
            result = await provider.Client.RequestOtpAsync(request, CancellationToken.None);
        }
        catch (Exception ex)
        {
            LogClientThrew(ex, shipment, adjustment);
            result = new CodProviderOtpRequestResult(CodProviderOutcome.Unknown, otpSent: false, failureMessage: ThrewMessage(ex));
        }

        if (result.Outcome != CodProviderOutcome.Success)
            throw await CloseAsync(shipment, adjustment, result.Outcome, result.FailureMessage);
        if (!result.OtpSent)
            throw await MarkUnknownAsync(shipment, adjustment, ShippingHubErrorCodes.CodOtpNotSent, result.FailureMessage, ShipmentDiscrepancyKind.CodAdjustUnknown);

        var expiresAtUtc = default(DateTime?);
        await _writer.TransitionAsync(adjustment.Id, a =>
        {
            EnsureInFlight(a);
            a.MarkOtpSent(NowUtc(), provider.Settings.OtpTtlSeconds!.Value, result.ProviderRequestRef);
            expiresAtUtc = a.OtpExpiresAtUtc;
            return Task.CompletedTask;
        });
        _logger.LogInformation(
            "Đổi COD: hãng đã gửi OTP. Provider={Provider} AdjustmentId={AdjustmentId} OtpExpiresAtUtc={OtpExpiresAtUtc} CorrelationId={CorrelationId}",
            shipment.ProviderCode, adjustment.Id, expiresAtUtc, adjustment.CorrelationId);
    }

    /// <param name="shipment">Vận đơn đọc trong khoá.</param>
    /// <param name="adjustment">Yêu cầu đang xử lý.</param>
    /// <param name="provider">Hãng đã qua <see cref="CodProviderGate"/>.</param>
    /// <param name="request">Nội dung gửi hãng.</param>
    /// <param name="otp"><c>null</c> ⇒ hãng không cần OTP.</param>
    private async Task ChangeAsync(Shipment shipment, ShipmentCodAdjustment adjustment, CodProviderContext provider, CodChangeRequest request, string? otp)
    {
        CodProviderChangeResult result;
        try
        {
            result = otp is null
                ? await provider.Client.ChangeCodAsync(request, CancellationToken.None)
                : await provider.Client.ChangeCodWithOtpAsync(request, otp, CancellationToken.None);
        }
        catch (Exception ex)
        {
            LogClientThrew(ex, shipment, adjustment);
            result = new CodProviderChangeResult(CodProviderOutcome.Unknown, ThrewMessage(ex));
        }

        // Hãng có thể lặp lại OTP trong thông điệp lỗi: che đúng chuỗi đã gửi ngay tại đây, mọi bước sau (DB, log, ETO) chỉ thấy bản đã che.
        var failureMessage = CarrierFailureMessageMasker.Apply(result.FailureMessage, otp);
        try
        {
            if (otp is not null && result.Outcome == CodProviderOutcome.OtpInvalid)
                throw await RecordOtpInvalidAsync(shipment, adjustment, provider.Settings.OtpMaxAttempts!.Value, failureMessage);
            if (result.Outcome != CodProviderOutcome.Success)
                throw await CloseAsync(shipment, adjustment, result.Outcome, failureMessage);

            await ReadBackAndConfirmAsync(shipment, adjustment, provider.Client, request);
        }
        // Xung đột ghi cũng vào lưới (D-645): dòng bị tranh có thể là ShpCodRecords, không suy ra được "luồng kia đã ghi yêu cầu".
        catch (Exception ex) when (ex is not BusinessException || IsWriteConflict(ex))
        {
            if (await TryMarkUnknownAfterWriteFailureAsync(shipment, adjustment, ex) is { } unknown)
                throw unknown;
            throw;
        }
    }

    /// <summary><c>0309</c> do <see cref="CodAdjustmentWriter.Conflict"/> (xung đột ghi), khác <c>0309</c> báo <c>Unknown</c> đã ghi xong (không có <c>reason</c>).</summary>
    private static bool IsWriteConflict(Exception ex)
        => ex is BusinessException { Code: ShippingHubErrorCodes.CodAdjustStateUnknown } && Equals(ex.Data["reason"], CodAdjustmentWriter.ConcurrencyConflict);

    /// <summary>
    /// Hãng đã trả lời mà ta không ghi được kết quả (<c>D-637</c> (2), BR-011): thử ghi <c>Unknown</c> đúng một lần, KHÔNG gọi lại hãng.
    /// </summary>
    /// <returns><c>0309</c> để ném; <c>null</c> khi lần ghi này cũng lỗi hoặc yêu cầu đã ở trạng thái khác (commit trước thật ra đã xong) ⇒ bên gọi ném lại lỗi gốc.</returns>
    private async Task<BusinessException?> TryMarkUnknownAfterWriteFailureAsync(Shipment shipment, ShipmentCodAdjustment adjustment, Exception original)
    {
        // Chỉ ghi tên kiểu ngoại lệ, như LogClientThrew.
        _logger.LogError(
            "Đổi COD: hãng đã trả lời nhưng ghi kết quả lỗi {ExceptionType} ({RootExceptionType}). Provider={Provider} AdjustmentId={AdjustmentId} CorrelationId={CorrelationId}",
            original.GetType().FullName, original.GetBaseException().GetType().FullName, shipment.ProviderCode, adjustment.Id, adjustment.CorrelationId);
        try
        {
            return await MarkUnknownAsync(
                shipment, adjustment, ShippingHubErrorCodes.CodAdjustStateUnknown, $"Ghi kết quả lỗi {original.GetType().Name}.", ShipmentDiscrepancyKind.CodAdjustUnknown);
        }
        catch (BusinessException ex) when (IsWriteConflict(ex))
        {
            // Yêu cầu đã rời Requested/OtpSent (commit trước thật ra đã xong, hoặc đường khác ghi): đã có kết quả, không ghi đè.
            _logger.LogWarning(
                "Đổi COD: yêu cầu đã có kết quả do lần ghi khác, không ghi Unknown. Provider={Provider} AdjustmentId={AdjustmentId} CorrelationId={CorrelationId}",
                shipment.ProviderCode, adjustment.Id, adjustment.CorrelationId);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                "Đổi COD: không ghi được Unknown sau khi ghi kết quả lỗi {ExceptionType}, cần đối soát tay. Provider={Provider} AdjustmentId={AdjustmentId} CorrelationId={CorrelationId}",
                ex.GetType().FullName, shipment.ProviderCode, adjustment.Id, adjustment.CorrelationId);
            return null;
        }
    }

    /// <summary>Hãng báo OTP sai: chưa chạm trần ⇒ <c>OtpFailed</c> (<c>0303</c>, nhập lại được); lần chạm trần ⇒ <c>OtpExpired</c> (<c>0306</c>).</summary>
    private async Task<BusinessException> RecordOtpInvalidAsync(Shipment shipment, ShipmentCodAdjustment adjustment, int maxAttempts, string? maskedMessage)
    {
        var locked = false;
        var attemptCount = 0;
        await _writer.TransitionAsync(adjustment.Id, async a =>
        {
            EnsureInFlight(a);
            locked = a.RecordOtpInvalid(maxAttempts, maskedMessage);
            attemptCount = a.OtpAttemptCount;
            if (locked)
                await _writer.PublishAsync(CodEtoFactory.Failed(a, shipment, _guid.Create(), NowUtc()));
        });

        var code = locked ? ShippingHubErrorCodes.CodOtpAttemptsExceeded : ShippingHubErrorCodes.CodOtpInvalidOrExpired;
        ShippingCodTelemetry.Failed(_metrics, shipment.ProviderCode, ShippingCodTelemetry.ReasonOtpInvalid);
        _logger.LogWarning(
            "Đổi COD: hãng báo OTP sai. Provider={Provider} AdjustmentId={AdjustmentId} OtpAttemptCount={OtpAttemptCount} ErrorCode={ErrorCode} CorrelationId={CorrelationId}",
            shipment.ProviderCode, adjustment.Id, attemptCount, code, adjustment.CorrelationId);
        return Error(code, shipment, adjustment);
    }

    /// <summary>Đọc lại rồi mới xác nhận. Không đọc được/không khớp ⇒ <c>Unknown</c>, KHÔNG ném (§12: <c>200</c> + <c>status = Unknown</c>).</summary>
    private async Task ReadBackAndConfirmAsync(Shipment shipment, ShipmentCodAdjustment adjustment, ICodProviderClient client, CodChangeRequest request)
    {
        CodProviderSnapshot snapshot;
        try
        {
            snapshot = await client.ReadCodAsync(request.ProviderTrackingCode, CancellationToken.None);
        }
        catch (Exception ex)
        {
            LogClientThrew(ex, shipment, adjustment);
            snapshot = CodProviderSnapshot.Unreadable;
        }

        if (snapshot.CodAmountMinorUnits != request.NewCodAmountMinorUnits || !string.Equals(snapshot.Currency, request.Currency, StringComparison.Ordinal))
        {
            await MarkUnknownAsync(
                shipment, adjustment, ShippingHubErrorCodes.CodAdjustStateUnknown, "Đọc lại từ hãng chưa thấy số mới.", ShipmentDiscrepancyKind.CodAdjustNotApplied,
                adjustment.NewCodAmount, snapshot.CodAmountMinorUnits, snapshot.Currency);
            return;
        }

        var (confirmed, currentCodAmount, confirmedAtUtc) = await TryConfirmAsync(shipment, adjustment, snapshot.CodAmountMinorUnits.Value, EnsureInFlight);
        if (!confirmed)
        {
            // Hãng đã áp số mới nhưng sổ ta bị đường khác đổi: không ghi đè, để đối soát (E17).
            throw await MarkUnknownAsync(
                shipment, adjustment, ShippingHubErrorCodes.CodAmountChangedConcurrently, "CodAmount của vận đơn đã khác số cũ của yêu cầu.",
                ShipmentDiscrepancyKind.AmountMismatch, adjustment.OldCodAmount, currentCodAmount, shipment.CodCurrency);
        }

        _logger.LogInformation(
            "Đổi COD: đã xác nhận bằng đọc lại. Provider={Provider} ShipmentId={ShipmentId} AdjustmentId={AdjustmentId} NewCodAmount={NewCodAmount} ConfirmedAtUtc={ConfirmedAtUtc} CorrelationId={CorrelationId}",
            shipment.ProviderCode, shipment.Id, adjustment.Id, adjustment.NewCodAmount, confirmedAtUtc, adjustment.CorrelationId);
    }

    /// <summary>
    /// MỘT chỗ ghi <c>Confirmed</c> (§5.3 B3), dùng chung cho đường gọi hãng và đối soát: máy trạng thái + so-và-đặt <c>CodAmount</c> + sổ COD + ETO trong một UoW.
    /// </summary>
    /// <param name="shipment">Vận đơn của yêu cầu.</param>
    /// <param name="adjustment">Yêu cầu vừa được hãng xác nhận bằng đọc lại.</param>
    /// <param name="readBackMinorUnits">Số hãng đang giữ, đơn vị đồng.</param>
    /// <param name="ensureStillOpen">Chốt trạng thái bên gọi đang xử lý, kiểm trên bản vừa nạp; khác ⇒ NÉM.</param>
    /// <returns><c>Confirmed = false</c> khi <c>CodAmount</c> đang lưu đã khác số cũ: 0 thay đổi, kèm số đang lưu. <c>ConfirmedAtUtc</c> là giờ đã ghi, chỉ có nghĩa khi <c>Confirmed = true</c>.</returns>
    public async Task<(bool Confirmed, decimal CurrentCodAmount, DateTime ConfirmedAtUtc)> TryConfirmAsync(
        Shipment shipment, ShipmentCodAdjustment adjustment, long readBackMinorUnits, Action<ShipmentCodAdjustment> ensureStillOpen)
    {
        var nowUtc = NowUtc();
        var currentCodAmount = 0m;
        var confirmed = await _provisioner.RetryOnInsertRaceAsync(() => _writer.TryTransitionAsync(adjustment.Id, async a =>
        {
            ensureStillOpen(a);
            a.Confirm(readBackMinorUnits, nowUtc);
            if (!await _ledger.TrySetCodAmountAsync(shipment.Id, a.OldCodAmount, a.NewCodAmount, nowUtc))
            {
                currentCodAmount = (await _shipments.GetAsync(shipment.Id)).CodAmount;
                return false;
            }

            await UpdateCodRecordAsync(shipment, a);
            await _writer.PublishAsync(CodEtoFactory.Confirmed(a, shipment, _guid.Create(), nowUtc));
            return true;
        }));

        if (confirmed)
            ShippingCodTelemetry.Confirmed(_metrics, shipment.ProviderCode);
        return (confirmed, currentCodAmount, nowUtc);
    }

    /// <summary>Sổ COD theo số mới, cùng UoW với lần đổi <c>ShpShipments.CodAmount</c>. Phải gọi SAU lần đổi đó: dòng chèn bù đọc số từ vận đơn (<c>D-629</c>).</summary>
    private async Task UpdateCodRecordAsync(Shipment shipment, ShipmentCodAdjustment adjustment)
    {
        var record = await _codRecords.FindAsync(r => r.ShipmentId == shipment.Id);
        if (record is null)
        {
            await _provisioner.DamBaoDongAsync(shipment.Id); // dòng mới đã mang số mới
            return;
        }

        if (record.CapNhatAmountKhiDoiCod(adjustment.NewCodAmount))
            await _codRecords.UpdateAsync(record);
        else
            await WriteDiscrepancyAsync(shipment, adjustment, ShipmentDiscrepancyKind.AmountMismatch, record.Amount, adjustment.NewCodAmount, adjustment.Currency);
    }

    /// <summary>Ghi kết cục không thành công theo bảng §5.2 và trả ngoại lệ để bên gọi ném.</summary>
    private async Task<BusinessException> CloseAsync(Shipment shipment, ShipmentCodAdjustment adjustment, CodProviderOutcome outcome, string? providerMessage)
    {
        var rejectedCode = outcome switch
        {
            CodProviderOutcome.PermissionDenied or CodProviderOutcome.StatusNotAllowed => ShippingHubErrorCodes.CodChangeNotPermitted,
            CodProviderOutcome.AmountInvalid => ShippingHubErrorCodes.CodAmountInvalid,
            CodProviderOutcome.NotFound => ShippingHubErrorCodes.CodShipmentNotFound,
            _ => null,
        };
        if (rejectedCode is null)
        {
            // OtpInvalid ở bước không gửi OTP là phản hồi vô nghĩa ⇒ cũng không biết kết quả.
            var code = outcome == CodProviderOutcome.QuotaExceeded ? ShippingHubErrorCodes.CodProviderQuotaExceeded : ShippingHubErrorCodes.CodAdjustStateUnknown;
            return await MarkUnknownAsync(shipment, adjustment, code, providerMessage, ShipmentDiscrepancyKind.CodAdjustUnknown);
        }

        await _writer.TransitionAsync(adjustment.Id, async a =>
        {
            EnsureInFlight(a);
            a.Fail(rejectedCode, CarrierFailureMessageMasker.Apply(providerMessage));
            await _writer.PublishAsync(CodEtoFactory.Failed(a, shipment, _guid.Create(), NowUtc()));
        });
        ShippingCodTelemetry.Failed(_metrics, shipment.ProviderCode, ShippingCodTelemetry.Reason(outcome));
        _logger.LogWarning(
            "Đổi COD: hãng từ chối. Provider={Provider} AdjustmentId={AdjustmentId} Outcome={Outcome} ErrorCode={ErrorCode} CorrelationId={CorrelationId}",
            shipment.ProviderCode, adjustment.Id, outcome, rejectedCode, adjustment.CorrelationId);
        return Error(rejectedCode, shipment, adjustment);
    }

    private async Task<BusinessException> MarkUnknownAsync(
        Shipment shipment, ShipmentCodAdjustment adjustment, string code, string? message, ShipmentDiscrepancyKind kind,
        decimal? expectedAmount = null, decimal? actualAmount = null, string? actualCurrency = null)
    {
        var masked = CarrierFailureMessageMasker.Apply(message);
        await _writer.TransitionAsync(adjustment.Id, async a =>
        {
            EnsureInFlight(a);
            a.MarkUnknown(code, masked);
            await WriteDiscrepancyAsync(shipment, a, kind, expectedAmount, actualAmount, actualCurrency);
        });
        ShippingCodTelemetry.Failed(_metrics, shipment.ProviderCode, ShippingCodTelemetry.ReasonUnknown);
        _logger.LogError(
            "Đổi COD: chưa xác định kết quả, chờ đối soát. Provider={Provider} AdjustmentId={AdjustmentId} Kind={Kind} ErrorCode={ErrorCode} Reason={Reason} CorrelationId={CorrelationId}",
            shipment.ProviderCode, adjustment.Id, kind, code, masked, adjustment.CorrelationId);
        return Error(code, shipment, adjustment);
    }

    /// <summary>Ghi dòng lệch của một yêu cầu đổi COD trong UoW của bên gọi; ETO chỉ phát khi là dòng MỚI.</summary>
    /// <param name="shipment">Vận đơn của yêu cầu.</param>
    /// <param name="adjustment">Yêu cầu liên quan.</param>
    /// <param name="kind">Loại lệch.</param>
    /// <param name="expectedAmount">Số ta giữ.</param>
    /// <param name="actualAmount">Số hãng báo.</param>
    /// <param name="actualCurrency">Loại tiền hãng báo.</param>
    /// <param name="runId">Kỳ đối soát; <c>null</c> ⇒ <c>adj:{adjustmentId}</c>.</param>
    public async Task WriteDiscrepancyAsync(
        Shipment shipment, ShipmentCodAdjustment adjustment, ShipmentDiscrepancyKind kind, decimal? expectedAmount, decimal? actualAmount, string? actualCurrency,
        string? runId = null)
    {
        var written = await _discrepancies.WriteAsync(
            new ShipmentDiscrepancy(
                _guid.Create(), adjustment.TenantId, shipment.Id, runId ?? $"adj:{adjustment.Id:N}", kind, shipment.Status, actualStatus: null,
                expectedAmount, actualAmount, expectedAmount is null ? null : adjustment.Currency, actualAmount is null ? null : actualCurrency, NowUtc()),
            shipment.ProviderCode);
        if (written.IsNew)
            await _bus.PublishAsync(ShipmentEtoFactory.DiscrepancyFound(written.Row), onUnitOfWorkComplete: true, useOutbox: true);
    }

    /// <summary>
    /// Yêu cầu đã rời <c>Requested</c>/<c>OtpSent</c> trong lúc ta gọi hãng ⇒ luồng khác đã ghi kết quả (khoá phân tán mất hiệu lực giữa chừng). Không ghi đè; ra <c>0309</c> như xung đột <c>xmin</c>,
    /// không phải <c>0302</c> ("không cho đổi") — người dùng cần tải lại yêu cầu.
    /// </summary>
    private static void EnsureInFlight(ShipmentCodAdjustment adjustment)
    {
        if (adjustment.Status is not (CodAdjustmentStatus.Requested or CodAdjustmentStatus.OtpSent))
            throw CodAdjustmentWriter.Conflict(adjustment.Id);
    }

    private static BusinessException Error(string code, Shipment shipment, ShipmentCodAdjustment adjustment)
        => new BusinessException(code).WithData("provider", shipment.ProviderCode).WithData("trackingCode", shipment.ProviderTrackingCode!).WithData("adjustmentId", adjustment.Id);

    /// <summary>Chỉ ghi tên kiểu ngoại lệ vào DB: thông điệp của thư viện HTTP có thể mang URL/thân yêu cầu.</summary>
    private static string ThrewMessage(Exception ex) => $"Client hãng ném {ex.GetType().Name}.";

    private void LogClientThrew(Exception ex, Shipment shipment, ShipmentCodAdjustment adjustment)
        => _logger.LogError(
            "Đổi COD: client hãng ném {ExceptionType} — coi như không biết kết quả. Provider={Provider} AdjustmentId={AdjustmentId} CorrelationId={CorrelationId}",
            ex.GetType().FullName, shipment.ProviderCode, adjustment.Id, adjustment.CorrelationId);

    private DateTime NowUtc() => _clock.Now.ToUniversalTime();
}
