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
/// Bên gọi giữ khoá <c>shipping:cod-adjust</c> và đã commit yêu cầu ở <c>Requested</c>. Client ngắt kết nối không cắt lời gọi hãng.
/// </summary>
public class ShipmentCodProviderStep : ITransientDependency
{
    private readonly CodAdjustmentWriter _writer;
    private readonly IRepository<Shipment, Guid> _shipments;
    private readonly IRepository<ShipmentCodRecord, Guid> _codRecords;
    private readonly IShipmentCodLedgerRepository _ledger;
    private readonly ShipmentDiscrepancyWriter _discrepancies;
    private readonly IDistributedEventBus _bus;
    private readonly IGuidGenerator _guid;
    private readonly IClock _clock;
    private readonly ILogger<ShipmentCodProviderStep> _logger;

    public ShipmentCodProviderStep(
        CodAdjustmentWriter writer,
        IRepository<Shipment, Guid> shipments,
        IRepository<ShipmentCodRecord, Guid> codRecords,
        IShipmentCodLedgerRepository ledger,
        ShipmentDiscrepancyWriter discrepancies,
        IDistributedEventBus bus,
        IGuidGenerator guid,
        IClock clock,
        ILogger<ShipmentCodProviderStep> logger)
    {
        _writer = writer;
        _shipments = shipments;
        _codRecords = codRecords;
        _ledger = ledger;
        _discrepancies = discrepancies;
        _bus = bus;
        _guid = guid;
        _clock = clock;
        _logger = logger;
    }

    /// <summary>Yêu cầu <c>Requested</c>: hãng cần OTP ⇒ xin OTP; không cần ⇒ đổi thẳng rồi đọc lại.</summary>
    /// <exception cref="BusinessException">Mã theo kết quả của hãng — trạng thái đã ghi trước khi ném.</exception>
    public Task RunAsync(Shipment shipment, ShipmentCodAdjustment adjustment, CodProviderContext provider)
    {
        var request = new CodChangeRequest(
            shipment.ProviderTrackingCode!, ShippingMoney.ToVndMinorUnits(adjustment.NewCodAmount), adjustment.Currency, adjustment.CorrelationId);
        return adjustment.RequiresOtp
            ? RequestOtpAsync(shipment, adjustment, provider, request)
            : ChangeWithoutOtpAsync(shipment, adjustment, provider, request);
    }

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
            a.MarkOtpSent(NowUtc(), provider.Settings.OtpTtlSeconds!.Value, result.ProviderRequestRef);
            expiresAtUtc = a.OtpExpiresAtUtc;
            return Task.CompletedTask;
        });
        _logger.LogInformation(
            "Đổi COD: hãng đã gửi OTP. Provider={Provider} AdjustmentId={AdjustmentId} OtpExpiresAtUtc={OtpExpiresAtUtc} CorrelationId={CorrelationId}",
            shipment.ProviderCode, adjustment.Id, expiresAtUtc, adjustment.CorrelationId);
    }

    private async Task ChangeWithoutOtpAsync(Shipment shipment, ShipmentCodAdjustment adjustment, CodProviderContext provider, CodChangeRequest request)
    {
        CodProviderChangeResult result;
        try
        {
            result = await provider.Client.ChangeCodAsync(request, CancellationToken.None);
        }
        catch (Exception ex)
        {
            LogClientThrew(ex, shipment, adjustment);
            result = new CodProviderChangeResult(CodProviderOutcome.Unknown, ThrewMessage(ex));
        }

        if (result.Outcome != CodProviderOutcome.Success)
            throw await CloseAsync(shipment, adjustment, result.Outcome, result.FailureMessage);

        await ReadBackAndConfirmAsync(shipment, adjustment, provider.Client, request);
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

        var nowUtc = NowUtc();
        var currentCodAmount = 0m;
        var confirmed = await _writer.TryTransitionAsync(adjustment.Id, async a =>
        {
            a.Confirm(snapshot.CodAmountMinorUnits.Value, nowUtc);
            if (!await _ledger.TrySetCodAmountAsync(shipment.Id, a.OldCodAmount, a.NewCodAmount, nowUtc))
            {
                currentCodAmount = (await _shipments.GetAsync(shipment.Id)).CodAmount;
                return false;
            }

            await UpdateCodRecordAsync(shipment, a);
            await _writer.PublishAsync(CodEtoFactory.Confirmed(a, shipment, _guid.Create(), nowUtc));
            return true;
        });

        if (!confirmed)
        {
            // Hãng đã áp số mới nhưng sổ ta bị đường khác đổi: không ghi đè, để đối soát (E17).
            throw await MarkUnknownAsync(
                shipment, adjustment, ShippingHubErrorCodes.CodAmountChangedConcurrently, "CodAmount của vận đơn đã khác số cũ của yêu cầu.",
                ShipmentDiscrepancyKind.AmountMismatch, adjustment.OldCodAmount, currentCodAmount, shipment.CodCurrency);
        }

        _logger.LogInformation(
            "Đổi COD: đã xác nhận bằng đọc lại. Provider={Provider} ShipmentId={ShipmentId} AdjustmentId={AdjustmentId} NewCodAmount={NewCodAmount} ConfirmedAtUtc={ConfirmedAtUtc} CorrelationId={CorrelationId}",
            shipment.ProviderCode, shipment.Id, adjustment.Id, adjustment.NewCodAmount, nowUtc, adjustment.CorrelationId);
    }

    /// <summary>
    /// Sổ COD theo số mới. Chưa có dòng ⇒ không chèn ở đây: cửa tạo dòng duy nhất (<c>D-629</c>, lát <c>W28-2d</c>) đọc <c>ShpShipments.CodAmount</c> — đã là số mới — khi bù dòng thiếu.
    /// </summary>
    private async Task UpdateCodRecordAsync(Shipment shipment, ShipmentCodAdjustment adjustment)
    {
        var record = await _codRecords.FindAsync(r => r.ShipmentId == shipment.Id);
        if (record is null)
            return;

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
            a.Fail(rejectedCode, CarrierFailureMessageMasker.Apply(providerMessage));
            await _writer.PublishAsync(CodEtoFactory.Failed(a, shipment, _guid.Create(), NowUtc()));
        });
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
            a.MarkUnknown(code, masked);
            await WriteDiscrepancyAsync(shipment, a, kind, expectedAmount, actualAmount, actualCurrency);
        });
        _logger.LogError(
            "Đổi COD: chưa xác định kết quả, chờ đối soát. Provider={Provider} AdjustmentId={AdjustmentId} Kind={Kind} ErrorCode={ErrorCode} Reason={Reason} CorrelationId={CorrelationId}",
            shipment.ProviderCode, adjustment.Id, kind, code, masked, adjustment.CorrelationId);
        return Error(code, shipment, adjustment);
    }

    private async Task WriteDiscrepancyAsync(
        Shipment shipment, ShipmentCodAdjustment adjustment, ShipmentDiscrepancyKind kind, decimal? expectedAmount, decimal? actualAmount, string? actualCurrency)
    {
        var written = await _discrepancies.WriteAsync(
            new ShipmentDiscrepancy(
                _guid.Create(), adjustment.TenantId, shipment.Id, $"adj:{adjustment.Id:N}", kind, shipment.Status, actualStatus: null,
                expectedAmount, actualAmount, expectedAmount is null ? null : adjustment.Currency, actualAmount is null ? null : actualCurrency, NowUtc()),
            shipment.ProviderCode);
        if (written.IsNew)
            await _bus.PublishAsync(ShipmentEtoFactory.DiscrepancyFound(written.Row), onUnitOfWorkComplete: true, useOutbox: true);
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
