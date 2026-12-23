using System.Globalization;
using eCommerce.Kernel.Locking;
using eCommerce.Kernel.Observability;
using eCommerce.ShippingHub.Carriers.Cod;
using eCommerce.ShippingHub.Webhooks;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Settings;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>Đối soát yêu cầu đổi COD <c>Unknown</c> với hãng — MỘT đường cho job, đối soát tay và đóng tay.</summary>
public interface IShipmentCodReconciler
{
    /// <summary>Đối soát tay: tự giành khoá <c>shipping:cod-adjust</c> của vận đơn.</summary>
    Task<CodReconcileResultDto> ReconcileAsync(Guid shipmentId);

    /// <summary>Bên gọi ĐÃ giữ khoá <c>shipping:cod-adjust</c> của vận đơn; hàm này không giành khoá.</summary>
    /// <param name="shipmentId">Vận đơn (trong tenant hiện hành).</param>
    /// <param name="runId">Kỳ đối soát ghi vào dòng lệch.</param>
    Task<CodReconcileResultDto> ReconcileCoreAsync(Guid shipmentId, string runId);
}

/// <summary>
/// <c>SHP-003-arch</c> §5.5 (SRS §3.2 #12, #13, #17): đọc số hãng đang giữ rồi: số mới ⇒ <c>Confirmed</c>; số cũ ⇒ <c>Failed</c>; khác cả hai / sổ ta đã bị đổi ⇒ giữ <c>Unknown</c> + dòng lệch;
/// không đọc được ⇒ giữ <c>Unknown</c>, KHÔNG ném (không có số để ghi dòng lệch). Không bao giờ gửi lại lệnh đổi cho hãng.
/// </summary>
public class ShipmentCodReconciler : IShipmentCodReconciler, ITransientDependency
{
    private readonly IRepository<Shipment, Guid> _shipments;
    private readonly IRepository<ShipmentCodAdjustment, Guid> _adjustments;
    private readonly CodProviderGate _gate;
    private readonly CodAdjustmentWriter _writer;
    private readonly ShipmentCodProviderStep _providerStep;
    private readonly IUnitOfWorkManager _uow;
    private readonly IAbpDistributedLock _lock;
    private readonly ISettingProvider _settings;
    private readonly IGuidGenerator _guid;
    private readonly IClock _clock;
    private readonly ILogger<ShipmentCodReconciler> _logger;
    private readonly ICancellationTokenProvider _cancellation;
    private readonly eCommerceMetrics? _metrics;

    public ShipmentCodReconciler(
        IRepository<Shipment, Guid> shipments,
        IRepository<ShipmentCodAdjustment, Guid> adjustments,
        CodProviderGate gate,
        CodAdjustmentWriter writer,
        ShipmentCodProviderStep providerStep,
        IUnitOfWorkManager uow,
        IAbpDistributedLock distributedLock,
        ISettingProvider settings,
        IGuidGenerator guid,
        IClock clock,
        ILogger<ShipmentCodReconciler> logger,
        ICancellationTokenProvider? cancellation = null,
        eCommerceMetrics? metrics = null)
    {
        _shipments = shipments;
        _adjustments = adjustments;
        _gate = gate;
        _writer = writer;
        _providerStep = providerStep;
        _uow = uow;
        _lock = distributedLock;
        _settings = settings;
        _guid = guid;
        _clock = clock;
        _logger = logger;
        _cancellation = cancellation ?? NullCancellationTokenProvider.Instance;
        _metrics = metrics;
    }

    public async Task<CodReconcileResultDto> ReconcileAsync(Guid shipmentId)
    {
        var shipment = await ReadShipmentAsync(shipmentId);
        if (shipment?.ProviderTrackingCode is null)
            throw new BusinessException(ShippingHubErrorCodes.CodShipmentNotFound).WithData("shipmentId", shipmentId);

        var name = ShippingHubLockKeys.CodAdjustment(shipment.TenantId, shipment.Id);
        var raw = await _settings.GetOrNullAsync(ShippingHubSettingNames.LockWaitSeconds);
        var seconds = int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) && v >= 1 ? v : ShippingHubSettingNames.Defaults.LockWaitSeconds;
        await using var handle = await _lock.TryAcquireAsync(name, TimeSpan.FromSeconds(seconds))
                                 ?? throw new BusinessException(LockErrorCodes.KhongGianhDuocKhoa).WithData("khoa", name);
        using var uninterrupted = _cancellation.Use(CancellationToken.None);

        var result = await ReconcileCoreAsync(shipmentId, ShipmentEventKeys.ManualRunId(NowUtc()));
        _logger.LogInformation(
            "Đối soát COD tay. Provider={Provider} ShipmentId={ShipmentId} Outcome={Outcome} AdjustmentId={AdjustmentId}",
            shipment.ProviderCode, shipment.Id, result.Outcome, result.Adjustment?.Id);
        return result;
    }

    public async Task<CodReconcileResultDto> ReconcileCoreAsync(Guid shipmentId, string runId)
    {
        Shipment shipment;
        ShipmentCodAdjustment? adjustment;
        using (var uow = _uow.Begin(requiresNew: true, isTransactional: false))
        {
            shipment = await _shipments.GetAsync(shipmentId);
            adjustment = await _adjustments.FindAsync(a => a.ShipmentId == shipmentId && a.Status == CodAdjustmentStatus.Unknown);
            await uow.CompleteAsync();
        }

        if (adjustment is null)
            return new CodReconcileResultDto { ShipmentId = shipmentId, Outcome = CodReconcileOutcome.NothingToReconcile };

        var outcome = await ResolveAsync(shipment, adjustment, runId);

        using var read = _uow.Begin(requiresNew: true, isTransactional: false);
        var current = await _adjustments.GetAsync(adjustment.Id);
        await read.CompleteAsync();
        return new CodReconcileResultDto { ShipmentId = shipmentId, Outcome = outcome, Adjustment = CodAdjustmentMapper.ToDto(current) };
    }

    private async Task<CodReconcileOutcome> ResolveAsync(Shipment shipment, ShipmentCodAdjustment adjustment, string runId)
    {
        var snapshot = await ReadProviderAsync(shipment, adjustment);
        if (snapshot.CodAmountMinorUnits is not { } heldMinorUnits)
        {
            ShippingWebhookTelemetry.ReconcileFailed(_metrics, shipment.ProviderCode.ToLowerInvariant());
            _logger.LogWarning(
                "Đối soát COD: không đọc được số của hãng, giữ Unknown. Provider={Provider} ShipmentId={ShipmentId} AdjustmentId={AdjustmentId} RunId={RunId} CorrelationId={CorrelationId}",
                shipment.ProviderCode, shipment.Id, adjustment.Id, runId, adjustment.CorrelationId);
            return CodReconcileOutcome.NotReadable;
        }

        var sameCurrency = string.Equals(snapshot.Currency, adjustment.Currency, StringComparison.Ordinal);
        if (sameCurrency && heldMinorUnits == ShippingMoney.ToVndMinorUnits(adjustment.NewCodAmount))
        {
            var (confirmed, currentCodAmount, confirmedAtUtc) = await _providerStep.TryConfirmAsync(shipment, adjustment, heldMinorUnits, EnsureUnknown);
            if (!confirmed)
            {
                await WriteMismatchAsync(shipment, adjustment, runId, adjustment.OldCodAmount, currentCodAmount, shipment.CodCurrency);
                return CodReconcileOutcome.LedgerChanged;
            }

            _logger.LogDebug("Đối soát COD: hãng giữ số mới, đã xác nhận. AdjustmentId={AdjustmentId} ConfirmedAtUtc={ConfirmedAtUtc} CorrelationId={CorrelationId}", adjustment.Id, confirmedAtUtc, adjustment.CorrelationId);
            return CodReconcileOutcome.Confirmed;
        }

        if (sameCurrency && heldMinorUnits == ShippingMoney.ToVndMinorUnits(adjustment.OldCodAmount))
        {
            await _writer.TransitionAsync(adjustment.Id, async a =>
            {
                EnsureUnknown(a);
                a.Fail(a.FailureCode, "Đối soát: hãng vẫn giữ số cũ.");
                await _writer.PublishAsync(CodEtoFactory.Failed(a, shipment, _guid.Create(), NowUtc()));
            });
            _logger.LogWarning(
                "Đối soát COD: hãng vẫn giữ số cũ, yêu cầu Failed. Provider={Provider} ShipmentId={ShipmentId} AdjustmentId={AdjustmentId} CorrelationId={CorrelationId}",
                shipment.ProviderCode, shipment.Id, adjustment.Id, adjustment.CorrelationId);
            return CodReconcileOutcome.Failed;
        }

        await WriteMismatchAsync(shipment, adjustment, runId, shipment.CodAmount, heldMinorUnits, snapshot.Currency!);
        return CodReconcileOutcome.AmountMismatch;
    }

    /// <summary>Hãng chưa cấu hình đủ (<c>0101</c>, gồm <c>SupportsReadBackCod != true</c>) hay lời đọc lỗi ⇒ <see cref="CodProviderSnapshot.Unreadable"/>. Chỉ ghi tên kiểu ngoại lệ.</summary>
    private async Task<CodProviderSnapshot> ReadProviderAsync(Shipment shipment, ShipmentCodAdjustment adjustment)
    {
        CodProviderContext provider;
        try
        {
            provider = await _gate.EnsureReadyAsync(shipment.ProviderCode);
        }
        catch (BusinessException ex) when (ex.Code == ShippingHubErrorCodes.CarrierNotConfigured)
        {
            _logger.LogWarning(
                "Đối soát COD: hãng chưa cấu hình đủ. Provider={Provider} Missing={Missing} CorrelationId={CorrelationId}",
                shipment.ProviderCode, ex.Data["missing"], adjustment.CorrelationId);
            return CodProviderSnapshot.Unreadable;
        }

        try
        {
            return await provider.Client.ReadCodAsync(shipment.ProviderTrackingCode!, CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                "Đối soát COD: client hãng ném {ExceptionType} khi đọc. Provider={Provider} AdjustmentId={AdjustmentId} CorrelationId={CorrelationId}",
                ex.GetType().FullName, shipment.ProviderCode, adjustment.Id, adjustment.CorrelationId);
            return CodProviderSnapshot.Unreadable;
        }
    }

    /// <summary>Lệch đang mở được "thấy lại" (không thêm dòng, không phát ETO lần hai — BR-013).</summary>
    private async Task WriteMismatchAsync(
        Shipment shipment, ShipmentCodAdjustment adjustment, string runId, decimal expectedAmount, decimal actualAmount, string actualCurrency)
    {
        try
        {
            using var uow = _uow.Begin(requiresNew: true, isTransactional: true);
            await _providerStep.WriteDiscrepancyAsync(shipment, adjustment, ShipmentDiscrepancyKind.AmountMismatch, expectedAmount, actualAmount, actualCurrency, runId);
            await uow.CompleteAsync();
        }
        catch (Exception ex) when (ShippingHubViPhamRangBuoc.LaTrungTheoTen(ex, ShippingHubConsts.IndexNames.UxDiscrepancyOpen)
                                   || ShippingHubViPhamRangBuoc.LaTrungTheoTen(ex, ShippingHubConsts.IndexNames.UxDiscrepancyRun))
        {
            _logger.LogDebug("Đối soát COD: dòng lệch đã có (23505). ShipmentId={ShipmentId} RunId={RunId}", shipment.Id, runId);
        }

        _logger.LogWarning(
            "Đối soát COD: lệch tiền, giữ Unknown. Provider={Provider} ShipmentId={ShipmentId} Kind={Kind} Expected={Expected} Actual={Actual} CorrelationId={CorrelationId}",
            shipment.ProviderCode, shipment.Id, ShipmentDiscrepancyKind.AmountMismatch, expectedAmount, actualAmount, adjustment.CorrelationId);
    }

    private static void EnsureUnknown(ShipmentCodAdjustment adjustment)
    {
        if (adjustment.Status != CodAdjustmentStatus.Unknown)
            throw CodAdjustmentWriter.Conflict(adjustment.Id);
    }

    private async Task<Shipment?> ReadShipmentAsync(Guid shipmentId)
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        var shipment = await _shipments.FindAsync(shipmentId);
        await uow.CompleteAsync();
        return shipment;
    }

    private DateTime NowUtc() => _clock.Now.ToUniversalTime();
}
