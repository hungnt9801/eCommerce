using System.Diagnostics;
using System.Text.Json;
using eCommerce.Kernel.Data;
using eCommerce.Messaging.Idempotency;
using eCommerce.ShippingHub.Carriers;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>Kết quả Pha 3 đã commit: DTO + phí ước tính (để bên gọi đối chiếu lệch phí — E8).</summary>
public sealed record ShipmentPha3Result(ShipmentDto Dto, decimal? EstimatedShippingFee);

/// <summary>
/// Kết quả "gọi hãng + Pha 3". <see cref="BiChanIdempotency"/> = <c>true</c> ⇒ guard trả <c>DangXuLy</c>/<c>XungDotPayload</c>: KHÔNG gọi hãng, KHÔNG ghi, giữ <c>Submitting</c> (S14);
/// khi đó <see cref="Map"/>/<see cref="Pha3"/> = <c>null</c>.
/// </summary>
public sealed record ShipmentCallOutcome(
    bool BiChanIdempotency,
    IdempotencyOutcomeKind IdempotencyKind,
    string? IdempotencyErrorCode,
    ShipmentCreateOutcome? Map,
    string? ThongDiep,
    ShipmentPha3Result? Pha3);

/// <summary>
/// <b>Pha 2 + gọi hãng + Pha 3 — MỘT chỗ</b> (<c>SHP-001-arch</c> §5.1/§5.4, lát <c>W20-2h</c>): <c>ShipmentAppService.CreateShipmentAsync</c> (đường HTTP, <c>@expected = Draft</c>) và
/// <c>ShipmentSubmitRetryJob</c> (job, <c>@expected = SubmitFailed</c>) dùng CHUNG lớp này — KHÔNG nhân đôi logic. Lớp thường (không DI): bên gọi dựng từ các dịch vụ đã có
/// ⇒ không đổi constructor <c>ShipmentAppService</c>. Mỗi pha ghi tự mở UoW <c>requiresNew</c>; lời gọi hãng nằm NGOÀI mọi transaction (BR-002). Quyết định "có được nhặt/được tạo generation mới"
/// KHÔNG nằm ở đây (<see cref="ShipmentAttempts"/>, D-511).
/// </summary>
public sealed class ShipmentSubmitPipeline
{
    private readonly IRepository<Shipment, Guid> _shipments;
    private readonly IRepository<ShipmentCreateAttempt, Guid> _attempts;
    private readonly IIdempotencyGuard _guard;
    private readonly IDistributedEventBus _bus;
    private readonly IUnitOfWorkManager _uowManager;
    private readonly IGuidGenerator _guid;
    private readonly IClock _clock;
    private readonly ICurrentTenant _tenant;
    private readonly ILogger _logger;

    public ShipmentSubmitPipeline(
        IRepository<Shipment, Guid> shipments,
        IRepository<ShipmentCreateAttempt, Guid> attempts,
        IIdempotencyGuard guard,
        IDistributedEventBus bus,
        IUnitOfWorkManager uowManager,
        IGuidGenerator guid,
        IClock clock,
        ICurrentTenant tenant,
        ILogger logger)
    {
        _shipments = shipments;
        _attempts = attempts;
        _guard = guard;
        _bus = bus;
        _uowManager = uowManager;
        _guid = guid;
        _clock = clock;
        _tenant = tenant;
        _logger = logger;
    }

    public string TenantKey() => _tenant.Id?.ToString("N") ?? "host";

    /// <summary>Pha 2 — <c>UPDATE Status = Submitting … WHERE Status = @expected</c>: 0 dòng (đã có người khác ghi) ⇒ <c>0105</c>. Trả <c>SubmitAttemptCount</c> sau tăng (= <c>attemptNo</c>).</summary>
    public async Task<int> MarkSubmittingAsync(Guid shipmentId, ShipmentStatus expected, int maxSubmit)
    {
        try
        {
            using var uow = _uowManager.Begin(requiresNew: true, isTransactional: true);
            var s = await _shipments.GetAsync(shipmentId);
            s.ApplyCreateSubmitting(expected, maxSubmit);
            await _shipments.UpdateAsync(s, autoSave: true);
            await uow.CompleteAsync();
            return s.SubmitAttemptCount;
        }
        catch (Exception ex) when (ViPhamRangBuocDb.LaXungDotDuLieu(ex))
        {
            throw KhongChuyenDuoc(shipmentId, expected, ShipmentStatus.Submitting, ex);
        }
    }

    /// <summary>
    /// Gọi hãng NGOÀI transaction, bọc <see cref="IIdempotencyGuard"/> (khoá <c>shipping:create</c> + <c>{tenant}:{orderId:N}:{generation}:{attemptNo}</c>), rồi Pha 3.
    /// TỪ ĐÂY KHÔNG NÉM trước Pha 3 (D-131): adapter lạ ⇒ quy về <c>TransientFailure</c> + <c>0103</c>. Pha 3 có thể NÉM <c>0105</c> (đã có người khác ghi).
    /// </summary>
    public async Task<ShipmentCallOutcome> CallCarrierAndCommitAsync(
        IShippingCarrierProvider provider,
        string providerCode,
        Guid shipmentId,
        Guid orderId,
        int generation,
        int attemptNo,
        CarrierCreateShipmentRequest request,
        string canonical,
        string payloadHash,
        string correlationId)
    {
        var key = IdempotencyKey.Cua(ShipmentAppService.IdempotencyScopeCreate, $"{TenantKey()}:{orderId:N}:{generation}:{attemptNo}");
        var durationMs = 0;
        var outcome = await _guard.ThucThiAsync(
            key,
            canonical,
            async _ =>
            {
                var sw = Stopwatch.StartNew();
                CarrierCreateShipmentResult ketQua;
                try
                {
                    // Không truyền token của request: client huỷ HTTP không được cắt lời gọi hãng sau khi Submitting đã commit.
                    ketQua = await provider.CreateShipmentAsync(request, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    // Adapter không được NÉM (D-129); nếu vẫn NÉM ⇒ lỗi lập trình ⇒ fail-closed như Transient (hãng có thể đã tạo) + 0103; không để kẹt Submitting.
                    _logger.LogError(ex, "Adapter {Provider} NÉM khi tạo vận đơn shipment={ShipmentId} attempt={AttemptNo} — quy về TransientFailure.", providerCode, shipmentId, attemptNo);
                    ketQua = new CarrierCreateShipmentResult(
                        false, false, null, null, null, null, null,
                        ShippingHubErrorCodes.CarrierRejected, CarrierFailureKind.Transient, $"Adapter lỗi không lường trước ({ex.GetType().Name}).");
                }

                sw.Stop();
                durationMs = (int)Math.Min(int.MaxValue, sw.ElapsedMilliseconds);
                return JsonSerializer.Serialize(ketQua);
            },
            CancellationToken.None);

        if (outcome.Kind is IdempotencyOutcomeKind.DangXuLy or IdempotencyOutcomeKind.XungDotPayload)
        {
            // Không gọi hãng, không ghi, giữ Submitting cho job/A2 (SRS-delta S14); log Warning. KHÔNG NÉM.
            _logger.LogWarning(
                "Tạo vận đơn shipment={ShipmentId} attempt={AttemptNo}: idempotency {Kind} ({ErrorCode}) — giữ Submitting, trả trạng thái hiện tại.",
                shipmentId, attemptNo, outcome.Kind, outcome.ErrorCode);
            return new ShipmentCallOutcome(true, outcome.Kind, outcome.ErrorCode, null, null, null);
        }

        var ketQuaHang = DocKetQua(outcome.Result);
        return await CommitMappedAsync(shipmentId, attemptNo, ketQuaHang, payloadHash, durationMs, correlationId, outcome.Kind);
    }

    /// <summary>
    /// Pha 3 từ một kết quả hãng ĐÃ CÓ (đường tra <c>IShippingCarrierLookup</c> của <c>Submitting</c> mồ côi — không gọi tạo hãng lần nữa): map → commit.
    /// </summary>
    public async Task<ShipmentCallOutcome> CommitMappedAsync(
        Guid shipmentId, int attemptNo, CarrierCreateShipmentResult ketQuaHang, string payloadHash, int durationMs, string correlationId,
        IdempotencyOutcomeKind kind = IdempotencyOutcomeKind.DaThucThi)
    {
        var map = ShipmentFailureMapper.Map(ketQuaHang);
        var thongDiep = CarrierFailureMessageMasker.Apply(ketQuaHang.FailureMessage);
        var pha3 = await CommitCreateOutcomeAsync(shipmentId, attemptNo, map, thongDiep, ketQuaHang.SlaDueAtUtc, payloadHash, durationMs, correlationId);
        return new ShipmentCallOutcome(false, kind, null, map, thongDiep, pha3);
    }

    /// <summary>Pha 3 — UoW #3 (requiresNew, transactional): <c>Submitting → Created|SubmitFailed</c> + attempt + outbox ETO.</summary>
    public async Task<ShipmentPha3Result> CommitCreateOutcomeAsync(
        Guid shipmentId, int attemptNo, ShipmentCreateOutcome map, string? thongDiep, DateTime? slaDueAtUtc, string payloadHash, int durationMs, string correlationId)
    {
        try
        {
            using var uow = _uowManager.Begin(requiresNew: true, isTransactional: true);
            var s = await _shipments.GetAsync(shipmentId);
            var bay = _clock.Now.ToUniversalTime();

            // Đổi trạng thái TRƯỚC (NÉM 0105 nếu đã có người khác ghi — không mất dấu vết: attempt chưa insert thì cả UoW rollback).
            if (map.LaThanhCong)
                s.ApplyCreateSucceeded(map.ProviderTrackingCode!, map.Fee!.Value, map.FeeCurrency!, slaDueAtUtc);
            else
                s.ApplyCreateFailed(map.FailureCode!, thongDiep);

            await _attempts.InsertAsync(new ShipmentCreateAttempt(
                _guid.Create(), s.TenantId, s.Id, attemptNo, s.ClientOrderCode, map.Result,
                map.ProviderTrackingCode, map.FailureCode, thongDiep, payloadHash, durationMs, correlationId, bay));

            await _shipments.UpdateAsync(s);
            if (map.LaThanhCong)
                await _bus.PublishAsync(ShipmentEtoFactory.Created(s, correlationId), onUnitOfWorkComplete: true, useOutbox: true);
            else
                await _bus.PublishAsync(ShipmentEtoFactory.Failed(s, map, correlationId), onUnitOfWorkComplete: true, useOutbox: true);

            await uow.CompleteAsync(); // cổng: SaveChanges + outbox cùng transaction
            return new ShipmentPha3Result(ShipmentDtoMapper.ToDto(s), s.EstimatedShippingFee);
        }
        catch (Exception ex) when (ViPhamRangBuocDb.LaXungDotDuLieu(ex))
        {
            throw KhongChuyenDuoc(shipmentId, ShipmentStatus.Submitting, map.LaThanhCong ? ShipmentStatus.Created : ShipmentStatus.SubmitFailed, ex);
        }
    }

    /// <summary>Kết quả hãng đã lưu/vừa chạy ⇒ đối tượng; không đọc được ⇒ fail-closed <c>TransientFailure</c> + <c>0103</c> (không bịa thành công).</summary>
    private CarrierCreateShipmentResult DocKetQua(string? json)
    {
        try
        {
            var kq = string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<CarrierCreateShipmentResult>(json);
            if (kq is not null)
                return kq;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Kết quả hãng đã lưu (idempotency) không đọc được — fail-closed.");
        }

        return new CarrierCreateShipmentResult(
            false, false, null, null, null, null, null,
            ShippingHubErrorCodes.CarrierRejected, CarrierFailureKind.Transient, "Kết quả lời gọi hãng đã lưu không đọc được.");
    }

    public static BusinessException KhongChuyenDuoc(Guid shipmentId, ShipmentStatus from, ShipmentStatus to, Exception? inner, string? reason = null)
    {
        var e = new BusinessException(ShippingHubErrorCodes.InvalidStatusTransition, innerException: inner)
            .WithData("shipmentId", shipmentId)
            .WithData("from", from.ToString())
            .WithData("to", to.ToString());
        return reason is null ? e : e.WithData("reason", reason);
    }
}
