using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Text.Json;
using eCommerce.Kernel.Data;
using eCommerce.Kernel.Locking;
using eCommerce.Messaging.Idempotency;
using eCommerce.Sales;
using eCommerce.ShippingHub.Carriers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.DistributedLocking;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;
using Volo.Abp.Validation;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>App service vận đơn</b> (<c>SHP-001</c> §6.1; lát <c>W20-2f-1</c>): tạo (3 pha, <c>SHP-001-arch</c> §5.1) · huỷ (§5.2) · đọc. Lớp MỎNG: bất biến ở <see cref="Shipment"/> + <see cref="ShipmentStateMachine"/>,
/// ánh xạ kết quả hãng ở <see cref="ShipmentFailureMapper"/>, dựng request ở <see cref="ShipmentRequestBuilder"/>, dựng ETO ở <see cref="ShipmentEtoFactory"/>, quyết định tạo <c>Generation</c> mới ở
/// <see cref="ShipmentAttempts"/> (<c>D-511</c> — CẤM viết lại điều kiện ở đây).
///
/// 🔐 <c>[Authorize]</c> CẤP CLASS + <c>[Authorize(&lt;hằng&gt;)]</c> từng method; 0 <c>[AllowAnonymous]</c>. <c>[RemoteService(IsEnabled = false)]</c>: route do <c>ShipmentController</c> tường minh (lát <c>2f-2</c>, SRS §6.2).
/// 🚨 <c>[UnitOfWork(isTransactional: false)]</c> ở <c>CreateShipmentAsync</c>/<c>CancelShipmentAsync</c> (BR-002): lời gọi hãng nằm NGOÀI transaction; MỖI pha ghi tự mở UoW <c>requiresNew</c>.
/// Controller PHẢI mang thuộc tính tương đương (bộ lọc MVC mở UoW có transaction trước interceptor — <c>D-503</c> Q3).
/// 📌 Từ sau khi <c>Submitting</c> đã commit, KHÔNG NÉM trước khi commit Pha 3 (<c>D-131</c>): lỗi adapter lạ ⇒ quy về <c>TransientFailure</c> + <c>0103</c>; huỷ của client không cắt lời gọi hãng.
/// </summary>
[Authorize]
[RemoteService(IsEnabled = false)]
public class ShipmentAppService : ApplicationService, IShipmentAppService
{
    /// <summary>Tên phạm vi khoá idempotency của lời gọi hãng tạo vận đơn: khoá = <c>shipping:create</c> + <c>{tenantId|host}:{orderId:N}:{generation}:{attemptNo}</c> (SRS §7.3, arch §5.1 bước 6).</summary>
    public const string IdempotencyScopeCreate = "shipping:create";

    /// <summary>Độ dài tối đa lý do huỷ (đi vào ETO + lời gọi hãng).</summary>
    public const int CancelReasonMaxLength = 500;

    private readonly IRepository<Shipment, Guid> _shipments;
    private readonly IRepository<ShipmentCreateAttempt, Guid> _attempts;
    private readonly IRepository<ShpCarrier, Guid> _carriers;
    private readonly IOrderShippingDirectory _orders;
    private readonly ShipmentRequestBuilder _builder;
    private readonly IShippingCarrierProviderFactory _factory;
    private readonly IOptionsMonitor<ShippingHubOptions> _options;
    private readonly IAbpDistributedLock _lock;
    private readonly IIdempotencyGuard _guard;
    private readonly IDistributedEventBus _bus;
    private readonly ICorrelationIdProvider _correlation;

    public ShipmentAppService(
        IRepository<Shipment, Guid> shipments,
        IRepository<ShipmentCreateAttempt, Guid> attempts,
        IRepository<ShpCarrier, Guid> carriers,
        IOrderShippingDirectory orders,
        ShipmentRequestBuilder builder,
        IShippingCarrierProviderFactory factory,
        IOptionsMonitor<ShippingHubOptions> options,
        IAbpDistributedLock distributedLock,
        IIdempotencyGuard guard,
        IDistributedEventBus bus,
        ICorrelationIdProvider correlation)
    {
        _shipments = shipments;
        _attempts = attempts;
        _carriers = carriers;
        _orders = orders;
        _builder = builder;
        _factory = factory;
        _options = options;
        _lock = distributedLock;
        _guard = guard;
        _bus = bus;
        _correlation = correlation;
    }

    // ═══════════════════════════════════════════ TẠO (arch §5.1) ═══════════════════════════════════════════

    [Authorize(eCommerceConsts.Permissions.Shipping.ShipmentsCreate)]
    [UnitOfWork(isTransactional: false)]
    public virtual async Task<ShipmentDto> CreateShipmentAsync(Guid orderId, CreateShipmentDto input)
    {
        Check.NotNull(input, nameof(input));
        if (orderId == Guid.Empty)
            throw new AbpValidationException(new List<ValidationResult> { new("orderId bắt buộc.", new[] { nameof(orderId) }) });

        var providerCode = ShippingHubConsts.GhnProviderCode; // WP-20: MỘT hãng cấu hình mặc định (SRS CreateShipmentDto chỉ có `note`).

        // ── Pha 0 — không ghi, không UoW transaction ──────────────────────────────────────────────────────────
        var order = await _orders.GetAsync(orderId)
                    ?? throw new EntityNotFoundException(typeof(OrderShippingSourceDto), orderId);

        var delivery = order.Delivery;
        if (delivery is null
            || string.IsNullOrWhiteSpace(delivery.RecipientName) || string.IsNullOrWhiteSpace(delivery.RecipientPhone)
            || string.IsNullOrWhiteSpace(delivery.XaCode) || string.IsNullOrWhiteSpace(delivery.DiaChiDayDu))
        {
            ShippingTelemetry.InvalidAddress(Metrics, providerCode); // D-529
            throw new BusinessException(ShippingHubErrorCodes.DonChuaCoDiaChiGiao).WithData("orderId", orderId);
        }

        var cod = order.CodAmount ?? throw new BusinessException(ShippingHubErrorCodes.DonChuaChotCod).WithData("orderId", orderId);
        _ = ShippingMoney.ToVndMinorUnits(cod); // 0111 — kiểm sớm, hàm thuần (không đổi giá trị lưu: CodAmount giữ decimal).
        var totalWeight = ShipmentWeight.Tinh(
            order.OrderWeightGram,
            order.Lines.Select(l => new ShipmentWeightLine(l.Quantity, l.UnitWeightGram))); // 0110/0112

        var carrier = await _carriers.FindAsync(c => c.ProviderCode == providerCode);
        var opts = _options.CurrentValue.GetProvider(providerCode);
        if (carrier is null || !carrier.IsEnabled || opts is null || !opts.Enabled || !_factory.IsSupported(providerCode))
            throw new BusinessException(ShippingHubErrorCodes.CarrierNotConfigured).WithData("provider", providerCode);
        ShipmentRequestBuilder.EnsureFromAddressConfigured(providerCode, opts, carrier.AddressModel);
        CarrierAddressModels.EnsureTuongThich(providerCode, carrier.AddressModel, opts.AddressModel); // D-521 (6): lệch ⇒ 0101, 0 Shipment, 0 HTTP.

        var maxSubmit = await ReadIntSettingAsync(ShippingHubSettingNames.MaxSubmitAttempts, ShippingHubSettingNames.Defaults.MaxSubmitAttempts);

        // ── Pha 1 — UoW #1 (requiresNew, transactional) ───────────────────────────────────────────────────────
        var snapshot = new ShipmentDeliverySnapshot(
            delivery.RecipientName, delivery.RecipientPhone, delivery.SchemaVersion, delivery.TinhCode, delivery.HuyenCode, delivery.XaCode,
            delivery.TenTinh, delivery.TenHuyen, delivery.TenXa, delivery.SoNhaDuong, delivery.DiaChiDayDu);

        var pha1 = await InsertDraftOrFindExistingAsync(order, providerCode, cod, totalWeight, snapshot, maxSubmit);
        if (pha1.Existing is { } dangCo)
            return dangCo; // A5: đã có vận đơn hiệu lực (hoặc bị đua ở Pha 1 ⇒ trả hiện có).

        var shipmentId = pha1.DraftId!.Value;

        // ── Khoá phân tán — bao ngoài Pha 2 → Pha 3 ───────────────────────────────────────────────────────────
        var lockName = ShippingHubLockKeys.ShipmentCreate(CurrentTenant.Id, orderId);
        var waitSeconds = await ReadIntSettingAsync(ShippingHubSettingNames.LockWaitSeconds, ShippingHubSettingNames.Defaults.LockWaitSeconds);
        await using var handle = await _lock.TryAcquireAsync(lockName, TimeSpan.FromSeconds(waitSeconds));
        if (handle is null)
            throw new BusinessException(LockErrorCodes.KhongGianhDuocKhoa).WithData("khoa", lockName);

        // ── Double-check (đọc MỚI) ────────────────────────────────────────────────────────────────────────────
        Shipment shipment;
        using (var doc = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: false))
        {
            shipment = await _shipments.GetAsync(shipmentId);
            if (shipment.Status != ShipmentStatus.Draft)
                return ShipmentDtoMapper.ToDto(shipment); // đã được luồng khác xử lý (Created/SubmitFailed/…).

            await doc.CompleteAsync();
        }

        // ── Dựng request — không UoW, từ dữ liệu đã lưu; lỗi ⇒ NÉM 0102/0101/0107, Shipment giữ Draft, 0 dòng ghi ──
        var correlationId = _correlation.Get() ?? Guid.NewGuid().ToString("N");
        CarrierCreateShipmentRequest request;
        try
        {
            request = await _builder.BuildAsync(shipment, opts, carrier.AddressModel, order.Lines, input.Note, correlationId);
        }
        catch (BusinessException ex) when (ShippingTelemetry.IsInvalidAddressCode(ex.Code))
        {
            ShippingTelemetry.InvalidAddress(Metrics, providerCode); // D-529 (bước 4b: cửa mã/snapshot); vẫn NÉM như cũ.
            throw;
        }

        var canonical = ShipmentRequestBuilder.CanonicalPayloadJson(request);
        var payloadHash = ShipmentRequestBuilder.PayloadHash(canonical);

        // ── Pha 2 — UoW #2: Draft → Submitting ────────────────────────────────────────────────────────────────
        var attemptNo = await MarkSubmittingAsync(shipmentId, ShipmentStatus.Draft, maxSubmit);

        // ── Gọi hãng NGOÀI transaction, bọc IIdempotencyGuard. TỪ ĐÂY KHÔNG NÉM trước Pha 3 (D-131). ───────────────────
        var provider = _factory.Get(providerCode);
        var key = IdempotencyKey.Cua(IdempotencyScopeCreate, $"{TenantKey()}:{orderId:N}:{shipment.Generation}:{attemptNo}");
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
                    Logger.LogError(ex, "Adapter {Provider} NÉM khi tạo vận đơn shipment={ShipmentId} attempt={AttemptNo} — quy về TransientFailure.", providerCode, shipmentId, attemptNo);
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
            // Không gọi hãng, không ghi, giữ Submitting cho job/A2 (SRS-delta S14); log Warning (metric ở lát 2h). KHÔNG NÉM.
            Logger.LogWarning(
                "Tạo vận đơn shipment={ShipmentId} attempt={AttemptNo}: idempotency {Kind} ({ErrorCode}) — giữ Submitting, trả trạng thái hiện tại.",
                shipmentId, attemptNo, outcome.Kind, outcome.ErrorCode);
            return await ReadDtoAsync(shipmentId);
        }

        var ketQuaHang = DocKetQua(outcome.Result);

        // ── Pha 3 — UoW #3 (requiresNew, transactional): Submitting → Created|SubmitFailed + attempt + outbox ETO ────────
        var map = ShipmentFailureMapper.Map(ketQuaHang);
        var thongDiep = CarrierFailureMessageMasker.Apply(ketQuaHang.FailureMessage);
        var pha3 = await CommitCreateOutcomeAsync(shipmentId, attemptNo, map, thongDiep, ketQuaHang.SlaDueAtUtc, payloadHash, durationMs, correlationId);

        if (map.LaThanhCong)
        {
            if (map.Result == ShipmentAttemptResult.DuplicateIgnored)
            {
                Logger.LogInformation("Hãng báo trùng ClientOrderCode — coi như thành công shipment={ShipmentId}.", shipmentId);
                ShippingTelemetry.DuplicateIgnored(Metrics, providerCode); // sau commit Pha 3 (map.LaThanhCong ⇒ đã commit).
            }

            if (pha3.EstimatedShippingFee is { } uocTinh && map.Fee is { } phiThat && uocTinh != phiThat)
            {
                Logger.LogWarning("Lệch phí so ước tính shipment={ShipmentId} provider={Provider}.", shipmentId, providerCode);
                ShippingTelemetry.FeeDiscrepancy(Metrics, providerCode);
            }

            return pha3.Dto;
        }

        // Commit RỒI NÉM mã đã ghi (D-130): 0103/0113/…
        Logger.LogWarning("Tạo vận đơn thất bại shipment={ShipmentId} attempt={AttemptNo} code={FailureCode} kind={Kind}.", shipmentId, attemptNo, map.FailureCode, map.EtoKind);
        ShippingTelemetry.CarrierCallFailed(Metrics, providerCode, map.EtoKind);
        throw new BusinessException(map.FailureCode!)
            .WithData("provider", providerCode)
            .WithData("reason", thongDiep ?? string.Empty)
            .WithData("shipmentId", shipmentId);
    }

    private sealed record Pha1Result(ShipmentDto? Existing, Guid? DraftId);

    /// <summary>Pha 1 — tìm vận đơn mới nhất của đơn; còn hiệu lực ⇒ trả hiện có; hấp thụ ⇒ guard D-511; ngược lại <c>INSERT Draft</c>. <c>23505</c> ⇒ UoW MỚI đọc lại.</summary>
    private async Task<Pha1Result> InsertDraftOrFindExistingAsync(
        OrderShippingSourceDto order, string providerCode, decimal cod, int totalWeight, ShipmentDeliverySnapshot snapshot, int maxSubmit)
    {
        try
        {
            using var uow = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
            var latest = await LatestAsync(order.OrderId);

            if (latest is not null)
            {
                var quyetDinh = await QuyetDinhVoiVanDonMoiNhatAsync(latest, maxSubmit);
                if (!quyetDinh.TaoMoi)
                {
                    await uow.CompleteAsync();
                    return quyetDinh.TraHienCo;
                }
            }

            var generation = (latest?.Generation ?? 0) + 1;
            var draft = new Shipment(
                GuidGenerator.Create(),
                CurrentTenant.Id,
                order.OrderId,
                order.OrderNumber,
                generation,
                order.ChannelCode,
                providerCode,
                ShipmentCodes.TaoClientOrderCode(order.OrderId, generation),
                cod,
                order.Currency,
                Clock.Now.ToUniversalTime(),
                totalWeight,
                estimatedShippingFee: null,
                snapshot);

            await _shipments.InsertAsync(draft, autoSave: true);
            await uow.CompleteAsync();
            return new Pha1Result(null, draft.Id);
        }
        catch (Exception ex) when (ShippingHubViPhamRangBuoc.LaTrungVanDonCuaDon(ex))
        {
            // 23505 ở UX_…_OrderId_Generation / UX_…_ClientOrderCode: luồng khác vừa tạo — KHÔNG dùng lại UoW đã abort; đọc lại trong UoW MỚI (A5).
            Logger.LogInformation("Pha 1: đụng unique index vận đơn của đơn {OrderId} — đọc lại và trả hiện có.", order.OrderId);
            using var uow = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: false);
            var latest = await LatestAsync(order.OrderId)
                         ?? throw new InvalidOperationException("Đụng unique index vận đơn nhưng không đọc lại được dòng nào.");
            var quyetDinh = await QuyetDinhVoiVanDonMoiNhatAsync(latest, maxSubmit);
            await uow.CompleteAsync();
            if (quyetDinh.TaoMoi)
                throw new InvalidOperationException("Đụng unique index vận đơn của đơn nhưng quyết định lại là tạo Generation mới (dữ liệu không nhất quán).", ex);

            return quyetDinh.TraHienCo;
        }
    }

    private sealed record QuyetDinhGeneration(bool TaoMoi, Pha1Result TraHienCo);

    /// <summary>
    /// Với <see cref="Shipment"/> mới nhất của đơn: <c>Draft</c> ⇒ đi tiếp (dùng lại Draft); trạng thái "hấp thụ" theo <see cref="ShipmentAttempts.ChoPhepTaoGenerationMoi"/> (D-511 — MỘT chỗ) ⇒ tạo
    /// <c>Generation + 1</c>; <c>SubmitFailed</c> vượt trần mà không hấp thụ ⇒ <c>0108</c>; còn lại ⇒ trả hiện có.
    /// </summary>
    private async Task<QuyetDinhGeneration> QuyetDinhVoiVanDonMoiNhatAsync(Shipment latest, int maxSubmit)
    {
        if (latest.Status == ShipmentStatus.Draft)
            return new QuyetDinhGeneration(false, new Pha1Result(null, latest.Id));

        var ketQuaAttempts = await AttemptResultsAsync(latest.Id);
        // `traHangXacNhanKhongCo = false`: GHN không có IShippingCarrierLookup (R3-2) ⇒ không tra được ở hãng (arch §5.5).
        if (ShipmentAttempts.ChoPhepTaoGenerationMoi(latest.Status, latest.SubmitAttemptCount, maxSubmit, ketQuaAttempts, traHangXacNhanKhongCo: false))
            return new QuyetDinhGeneration(true, new Pha1Result(null, null));

        if (latest.Status == ShipmentStatus.SubmitFailed && latest.SubmitAttemptCount >= maxSubmit)
        {
            throw new BusinessException(ShippingHubErrorCodes.VanDonCuChuaRoKetQua)
                .WithData("shipmentId", latest.Id)
                .WithData("submitAttemptCount", latest.SubmitAttemptCount);
        }

        return new QuyetDinhGeneration(false, new Pha1Result(ShipmentDtoMapper.ToDto(latest), null));
    }

    private async Task<Shipment?> LatestAsync(Guid orderId)
    {
        var q = (await _shipments.GetQueryableAsync()).Where(s => s.OrderId == orderId).OrderByDescending(s => s.Generation);
        return await AsyncExecuter.FirstOrDefaultAsync(q);
    }

    private async Task<IReadOnlyCollection<ShipmentAttemptResult>> AttemptResultsAsync(Guid shipmentId)
    {
        var q = (await _attempts.GetQueryableAsync()).Where(a => a.ShipmentId == shipmentId).Select(a => a.Result);
        return await AsyncExecuter.ToListAsync(q);
    }

    /// <summary>Pha 2 — <c>UPDATE Status = Submitting … WHERE Status = @expected</c>: 0 dòng (đã có người khác ghi) ⇒ <c>0105</c>. Trả <c>SubmitAttemptCount</c> sau tăng (= <c>attemptNo</c>).</summary>
    private async Task<int> MarkSubmittingAsync(Guid shipmentId, ShipmentStatus expected, int maxSubmit)
    {
        try
        {
            using var uow = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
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

    private sealed record Pha3Result(ShipmentDto Dto, decimal? EstimatedShippingFee);

    private async Task<Pha3Result> CommitCreateOutcomeAsync(
        Guid shipmentId, int attemptNo, ShipmentCreateOutcome map, string? thongDiep, DateTime? slaDueAtUtc, string payloadHash, int durationMs, string correlationId)
    {
        try
        {
            using var uow = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
            var s = await _shipments.GetAsync(shipmentId);
            var bay = Clock.Now.ToUniversalTime();

            // Đổi trạng thái TRƯỚC (NÉM 0105 nếu đã có người khác ghi — không mất dấu vết: attempt chưa insert thì cả UoW rollback).
            if (map.LaThanhCong)
                s.ApplyCreateSucceeded(map.ProviderTrackingCode!, map.Fee!.Value, map.FeeCurrency!, slaDueAtUtc);
            else
                s.ApplyCreateFailed(map.FailureCode!, thongDiep);

            await _attempts.InsertAsync(new ShipmentCreateAttempt(
                GuidGenerator.Create(), s.TenantId, s.Id, attemptNo, s.ClientOrderCode, map.Result,
                map.ProviderTrackingCode, map.FailureCode, thongDiep, payloadHash, durationMs, correlationId, bay));

            await _shipments.UpdateAsync(s);
            if (map.LaThanhCong)
                await _bus.PublishAsync(ShipmentEtoFactory.Created(s, correlationId), onUnitOfWorkComplete: true, useOutbox: true);
            else
                await _bus.PublishAsync(ShipmentEtoFactory.Failed(s, map, correlationId), onUnitOfWorkComplete: true, useOutbox: true);

            await uow.CompleteAsync(); // cổng: SaveChanges + outbox cùng transaction
            return new Pha3Result(ShipmentDtoMapper.ToDto(s), s.EstimatedShippingFee);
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
            Logger.LogError(ex, "Kết quả hãng đã lưu (idempotency) không đọc được — fail-closed.");
        }

        return new CarrierCreateShipmentResult(
            false, false, null, null, null, null, null,
            ShippingHubErrorCodes.CarrierRejected, CarrierFailureKind.Transient, "Kết quả lời gọi hãng đã lưu không đọc được.");
    }

    // ═══════════════════════════════════════════ HUỶ (arch §5.2) ═══════════════════════════════════════════

    [Authorize(eCommerceConsts.Permissions.Shipping.ShipmentsCancel)]
    [UnitOfWork(isTransactional: false)]
    public virtual async Task<ShipmentDto> CancelShipmentAsync(Guid shipmentId, string reason)
    {
        var ly = reason?.Trim();
        if (string.IsNullOrEmpty(ly) || ly.Length > CancelReasonMaxLength)
        {
            throw new AbpValidationException(new List<ValidationResult>
            {
                new($"Lý do huỷ bắt buộc (tối đa {CancelReasonMaxLength} ký tự).", new[] { nameof(reason) }),
            });
        }

        Shipment s;
        using (var doc = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: false))
        {
            s = await _shipments.FindAsync(shipmentId) ?? throw new EntityNotFoundException(typeof(Shipment), shipmentId);
            await doc.CompleteAsync();
        }

        var correlationId = _correlation.Get() ?? Guid.NewGuid().ToString("N");

        switch (s.Status)
        {
            case ShipmentStatus.Draft:
                // 0 lời gọi hãng, 0 attempt, không ETO (chưa từng rời ta).
                return await CommitCancelAsync(shipmentId, ShipmentStatus.Draft, null, correlationId, publishEto: false);

            case ShipmentStatus.Created:
                // Kiểm TRƯỚC lời gọi hãng (fail-closed): hãng đã có sự kiện / đang chờ đối soát ⇒ 0105 (D-518).
                if (!s.CoTheHuy())
                    throw KhongChuyenDuoc(shipmentId, ShipmentStatus.Created, ShipmentStatus.Cancelled, null, "ProviderEventRecorded");
                break;

            default:
                // Submitting/SubmitFailed/Cancelled/trạng thái SHP-002 ⇒ 0105 (TC-51).
                throw KhongChuyenDuoc(shipmentId, s.Status, ShipmentStatus.Cancelled, null);
        }

        var provider = _factory.Get(s.ProviderCode);
        var cancelRequest = new CarrierCancelRequest(s.ProviderTrackingCode!, s.ClientOrderCode, ly, correlationId);
        var sw = Stopwatch.StartNew();
        CarrierCancelResult ketQua;
        try
        {
            ketQua = await provider.CancelShipmentAsync(cancelRequest, CancellationToken.None);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Adapter {Provider} NÉM khi huỷ vận đơn shipment={ShipmentId} — giữ Created.", s.ProviderCode, shipmentId);
            ketQua = CarrierCancelResult.Failure(CarrierFailureKind.Transient, ShippingHubErrorCodes.CarrierRejected, $"Adapter lỗi không lường trước ({ex.GetType().Name}).");
        }

        sw.Stop();

        if (!ketQua.Success)
        {
            // Hãng không xác nhận huỷ ⇒ GIỮ Created (0 ghi) và NÉM mã hãng trả (mã lạ ⇒ 0103) — arch §5.2.
            var ma = ShipmentFailureMapper.IsModuleErrorCode(ketQua.FailureCode) ? ketQua.FailureCode! : ShippingHubErrorCodes.CarrierRejected;
            var thongDiep = CarrierFailureMessageMasker.Apply(ketQua.FailureMessage);
            Logger.LogWarning("Hãng không xác nhận huỷ shipment={ShipmentId} code={FailureCode} kind={Kind} — giữ Created.", shipmentId, ma, ketQua.FailureKind);
            ShippingTelemetry.CarrierCallFailed(Metrics, s.ProviderCode, ketQua.FailureKind);
            throw new BusinessException(ma)
                .WithData("provider", s.ProviderCode)
                .WithData("reason", thongDiep ?? string.Empty)
                .WithData("shipmentId", shipmentId);
        }

        var hash = ShipmentRequestBuilder.PayloadHash($"cancel|{s.ClientOrderCode}|{s.ProviderTrackingCode}|{ly}");
        var attempt = new ShipmentCreateAttempt(
            GuidGenerator.Create(), s.TenantId, s.Id, 0, s.ClientOrderCode, ShipmentAttemptResult.Cancelled,
            s.ProviderTrackingCode, null, null, hash, (int)Math.Min(int.MaxValue, sw.ElapsedMilliseconds), correlationId, Clock.Now.ToUniversalTime());

        return await CommitCancelAsync(shipmentId, ShipmentStatus.Created, attempt, correlationId, publishEto: true);
    }

    private async Task<ShipmentDto> CommitCancelAsync(
        Guid shipmentId, ShipmentStatus expected, ShipmentCreateAttempt? attempt, string correlationId, bool publishEto)
    {
        try
        {
            using var uow = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
            var s = await _shipments.GetAsync(shipmentId);
            s.ApplyCancel(expected); // NÉM 0105 nếu đã có người khác ghi / hãng đã có sự kiện giữa chừng.
            if (attempt is not null)
                await _attempts.InsertAsync(attempt);

            await _shipments.UpdateAsync(s);
            if (publishEto)
                await _bus.PublishAsync(ShipmentEtoFactory.Cancelled(s, attempt!, correlationId), onUnitOfWorkComplete: true, useOutbox: true);

            await uow.CompleteAsync();
            return ShipmentDtoMapper.ToDto(s);
        }
        catch (Exception ex) when (ViPhamRangBuocDb.LaXungDotDuLieu(ex))
        {
            throw KhongChuyenDuoc(shipmentId, expected, ShipmentStatus.Cancelled, ex);
        }
    }

    // ═══════════════════════════════════════════ ĐỌC ═══════════════════════════════════════════

    [Authorize(eCommerceConsts.Permissions.Shipping.ShipmentsView)]
    public virtual async Task<ShipmentDto> GetAsync(Guid id)
    {
        var s = await _shipments.FindAsync(id) ?? throw new EntityNotFoundException(typeof(Shipment), id);
        return ShipmentDtoMapper.ToDto(s);
    }

    [Authorize(eCommerceConsts.Permissions.Shipping.ShipmentsView)]
    public virtual async Task<PagedResultDto<ShipmentDto>> GetListAsync(GetShipmentsInput input)
    {
        Check.NotNull(input, nameof(input));

        var q = (await _shipments.GetQueryableAsync())
            .WhereIf(input.OrderId.HasValue, s => s.OrderId == input.OrderId!.Value)
            .WhereIf(input.Status.HasValue, s => s.Status == input.Status!.Value)
            .WhereIf(!string.IsNullOrWhiteSpace(input.ProviderCode), s => s.ProviderCode == input.ProviderCode)
            .WhereIf(input.CreatedFromUtc.HasValue, s => s.CreatedAtUtc >= input.CreatedFromUtc!.Value)
            .WhereIf(input.CreatedToUtc.HasValue, s => s.CreatedAtUtc <= input.CreatedToUtc!.Value);

        var total = await AsyncExecuter.CountAsync(q);
        var page = q.OrderByDescending(s => s.CreatedAtUtc).ThenByDescending(s => s.Generation).ThenByDescending(s => s.Id)
            .Skip(input.SkipCount).Take(input.MaxResultCount);
        var items = await AsyncExecuter.ToListAsync(page);

        return new PagedResultDto<ShipmentDto>(total, items.Select(ShipmentDtoMapper.ToDto).ToList());
    }

    [Authorize(eCommerceConsts.Permissions.Shipping.ShipmentsView)]
    public virtual async Task<PagedResultDto<ShipmentCreateAttemptDto>> GetCreateAttemptsAsync(Guid shipmentId)
    {
        if (await _shipments.FindAsync(shipmentId) is null)
            throw new EntityNotFoundException(typeof(Shipment), shipmentId);

        var q = (await _attempts.GetQueryableAsync()).Where(a => a.ShipmentId == shipmentId);
        var total = await AsyncExecuter.CountAsync(q);
        var items = await AsyncExecuter.ToListAsync(q.OrderBy(a => a.OccurredAtUtc).ThenBy(a => a.AttemptNo));
        return new PagedResultDto<ShipmentCreateAttemptDto>(total, items.Select(ShipmentDtoMapper.ToDto).ToList());
    }

    // ═══════════════════════════════════════════ ƯỚC TÍNH PHÍ (arch §5.3, lát W20-2g) ═══════════════════════════════════════════
    // Logic ở `ShipmentFeeEstimator`/`ShippingCatalogService` (resolve lười qua LazyServiceProvider ⇒ ctor 11 tham số của lát 2f-1 giữ nguyên). Không UoW ghi, không khoá (SRS §8.2 #9).

    [Authorize(eCommerceConsts.Permissions.Shipping.ShipmentsEstimate)]
    public virtual Task<ShippingFeeEstimateDto> EstimateOrderFeeAsync(EstimateOrderShippingFeeDto input)
    {
        Check.NotNull(input, nameof(input));
        return LazyServiceProvider.LazyGetRequiredService<ShipmentFeeEstimator>().EstimateOrderAsync(input.OrderId);
    }

    [Authorize(eCommerceConsts.Permissions.Shipping.ShipmentsEstimate)]
    public virtual Task<ShippingFeeEstimateDto> EstimateCartFeeAsync(EstimateCartShippingFeeDto input)
    {
        Check.NotNull(input, nameof(input));
        return LazyServiceProvider.LazyGetRequiredService<ShipmentFeeEstimator>().EstimateCartAsync(input.AddressId, input.TotalWeightGrams);
    }

    // ═══════════════════════════════════════════ HÃNG + BẢNG GIÁ (lát W20-2g) ═══════════════════════════════════════════

    [Authorize(eCommerceConsts.Permissions.Shipping.CarriersView)]
    public virtual Task<ListResultDto<CarrierDto>> GetCarriersAsync()
        => LazyServiceProvider.LazyGetRequiredService<ShippingCatalogService>().GetCarriersAsync();

    [Authorize(eCommerceConsts.Permissions.Shipping.CarriersManage)]
    public virtual Task<CarrierDto> UpsertCarrierAsync(UpsertCarrierDto input)
        => LazyServiceProvider.LazyGetRequiredService<ShippingCatalogService>().UpsertCarrierAsync(input);

    [Authorize(eCommerceConsts.Permissions.Shipping.RatesView)]
    public virtual Task<PagedResultDto<ShippingRateDto>> GetRatesAsync(GetShippingRatesInput input)
        => LazyServiceProvider.LazyGetRequiredService<ShippingCatalogService>().GetRatesAsync(input);

    [Authorize(eCommerceConsts.Permissions.Shipping.RatesManage)]
    public virtual Task<ImportShippingRatesResultDto> ImportRatesAsync(ImportShippingRatesDto input)
        => LazyServiceProvider.LazyGetRequiredService<ShippingCatalogService>().ImportRatesAsync(input);

    // ═══════════════════════════════════════════ Hỗ trợ ═══════════════════════════════════════════

    /// <summary>Metric vận chuyển (SRS §13). Thiếu đăng ký DI (test) ⇒ <c>null</c> ⇒ im lặng — mất metric không được làm hỏng nghiệp vụ.</summary>
    private eCommerce.Kernel.Observability.eCommerceMetrics? Metrics
        => LazyServiceProvider?.LazyGetService<eCommerce.Kernel.Observability.eCommerceMetrics>();

    private async Task<ShipmentDto> ReadDtoAsync(Guid shipmentId)
    {
        using var uow = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: false);
        var s = await _shipments.GetAsync(shipmentId);
        await uow.CompleteAsync();
        return ShipmentDtoMapper.ToDto(s);
    }

    private string TenantKey() => CurrentTenant.Id?.ToString("N") ?? "host";

    /// <summary>Đọc Setting số nguyên dương; thiếu / không phải số / &lt; 1 ⇒ mặc định (khuôn adapter GHN).</summary>
    private async Task<int> ReadIntSettingAsync(string name, int fallback)
    {
        var raw = await SettingProvider.GetOrNullAsync(name);
        return int.TryParse(raw, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var v) && v >= 1 ? v : fallback;
    }

    private static BusinessException KhongChuyenDuoc(Guid shipmentId, ShipmentStatus from, ShipmentStatus to, Exception? inner, string? reason = null)
    {
        var e = new BusinessException(ShippingHubErrorCodes.InvalidStatusTransition, innerException: inner)
            .WithData("shipmentId", shipmentId)
            .WithData("from", from.ToString())
            .WithData("to", to.ToString());
        return reason is null ? e : e.WithData("reason", reason);
    }
}
