using System.ComponentModel.DataAnnotations;
using eCommerce.ShippingHub.Webhooks;
using eCommerce.Kernel.Locking;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Auditing;
using Volo.Abp.Authorization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Settings;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;
using Volo.Abp.Users;
using Volo.Abp.Validation;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>Đọc + quản trị dữ liệu giao vận của SHP-002</b> (lát <c>W21-2e</c>, <c>SHP-002-arch</c> §3.1): <c>GetEventsAsync</c> · <c>GetDiscrepanciesAsync</c> · <c>ResolveDiscrepancyAsync</c> ·
/// <c>GetStatusMappingsAsync</c> · <c>UpsertStatusMappingAsync</c> · <c>ApproveStatusMappingAsync</c>. Quyền kiểm ở <c>ShipmentAppService</c> (class <c>[Authorize]</c> + từng method). Lớp MỎNG: bất biến ở entity
/// (<see cref="ShipmentDiscrepancy.Resolve"/>, <see cref="CarrierStatusMapping.CloseWindow"/>/<see cref="CarrierStatusMapping.Approve"/>).
/// 🔒 <c>ShipmentEventDto</c> KHÔNG mang <c>RawPayloadMasked</c>/<c>SourceIp</c> (BR-006); mọi truy vấn đi qua filter tenant của ABP (0 <c>IgnoreQueryFilters</c>).
/// </summary>
public class ShipmentDeliveryAdminService : ITransientDependency
{
    private readonly IRepository<Shipment, Guid> _shipments;
    private readonly IRepository<ShipmentEvent, Guid> _events;
    private readonly IRepository<ShipmentDiscrepancy, Guid> _discrepancies;
    private readonly IRepository<CarrierStatusMapping, Guid> _mappings;
    private readonly IAsyncQueryableExecuter _exec;
    private readonly IUnitOfWorkManager _uow;
    private readonly ICurrentTenant _tenant;
    private readonly ICurrentUser _user;
    private readonly IGuidGenerator _guid;
    private readonly IClock _clock;
    private readonly ILogger<ShipmentDeliveryAdminService> _logger;
    private readonly IAuditingManager? _auditing;
    private readonly IAbpDistributedLock _lock;
    private readonly ISettingProvider _settings;

    public ShipmentDeliveryAdminService(
        IRepository<Shipment, Guid> shipments,
        IRepository<ShipmentEvent, Guid> events,
        IRepository<ShipmentDiscrepancy, Guid> discrepancies,
        IRepository<CarrierStatusMapping, Guid> mappings,
        IAsyncQueryableExecuter exec,
        IUnitOfWorkManager uow,
        ICurrentTenant tenant,
        ICurrentUser user,
        IGuidGenerator guid,
        IClock clock,
        ILogger<ShipmentDeliveryAdminService> logger,
        IAbpDistributedLock distributedLock,
        ISettingProvider settings,
        IAuditingManager? auditing = null)
    {
        _shipments = shipments;
        _events = events;
        _discrepancies = discrepancies;
        _mappings = mappings;
        _exec = exec;
        _uow = uow;
        _tenant = tenant;
        _user = user;
        _guid = guid;
        _clock = clock;
        _logger = logger;
        _auditing = auditing;
        _lock = distributedLock;
        _settings = settings;
    }

    // ═══════════════════════════════════════════ SỰ KIỆN (chỉ đọc) ═══════════════════════════════════════════

    /// <summary>Lọc theo <c>(ProviderCode, ProviderTrackingCode)</c> của vận đơn (S13); chưa có mã hãng ⇒ rỗng. Không thấy vận đơn ⇒ <see cref="EntityNotFoundException"/>.</summary>
    public async Task<PagedResultDto<ShipmentEventDto>> GetEventsAsync(GetShipmentEventsInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var shipment = await _shipments.FindAsync(input.ShipmentId)
                       ?? throw new EntityNotFoundException(typeof(Shipment), input.ShipmentId);

        if (string.IsNullOrWhiteSpace(shipment.ProviderTrackingCode))
            return new PagedResultDto<ShipmentEventDto>(0, new List<ShipmentEventDto>());

        var provider = shipment.ProviderCode;
        var tracking = shipment.ProviderTrackingCode;
        var q = (await _events.GetQueryableAsync())
            .Where(e => e.ProviderCode == provider && e.ProviderTrackingCode == tracking);

        var total = await _exec.CountAsync(q);
        var page = q
            .OrderBy(e => e.ProviderOccurredAtUtc ?? e.ReceivedAtUtc)
            .ThenBy(e => e.ReceivedAtUtc)
            .ThenBy(e => e.Id)
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount);
        var items = await _exec.ToListAsync(page);

        return new PagedResultDto<ShipmentEventDto>(total, items.Select(ToDto).ToList());
    }

    private static ShipmentEventDto ToDto(ShipmentEvent e) => new()
    {
        Id = e.Id,
        Status = e.Status,
        MappedStatus = e.MappedStatus,
        ProviderStatusCode = e.ProviderStatusCode,
        ProviderOccurredAtUtc = e.ProviderOccurredAtUtc,
        ReceivedAtUtc = e.ReceivedAtUtc,
        ProcessedAtUtc = e.ProcessedAtUtc,
        FailureCode = e.FailureCode,
    };

    // ═══════════════════════════════════════════ LỆCH ═══════════════════════════════════════════

    public async Task<PagedResultDto<DiscrepancyDto>> GetDiscrepanciesAsync(GetDiscrepanciesInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var q = (await _discrepancies.GetQueryableAsync())
            .WhereIf(input.ShipmentId.HasValue, d => d.ShipmentId == input.ShipmentId!.Value)
            .WhereIf(input.Kind.HasValue, d => d.Kind == input.Kind!.Value)
            .WhereIf(input.Resolved == true, d => d.ResolvedAtUtc != null)
            .WhereIf(input.Resolved == false, d => d.ResolvedAtUtc == null);

        var total = await _exec.CountAsync(q);
        var page = q.OrderByDescending(d => d.DetectedAtUtc).ThenByDescending(d => d.Id).Skip(input.SkipCount).Take(input.MaxResultCount);
        var items = await _exec.ToListAsync(page);

        return new PagedResultDto<DiscrepancyDto>(total, items.Select(ToDto).ToList());
    }

    /// <summary>
    /// Đã xử lý ⇒ trả dòng hiện có, KHÔNG ghi đè ghi chú/thời điểm cũ (idempotent). Ghi chú được che dữ liệu nhạy cảm (SĐT/email/…) trước khi lưu (BR-006) rồi cắt về trần cột.
    /// </summary>
    public async Task<DiscrepancyDto> ResolveAsync(ResolveDiscrepancyDto input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var note = input.ResolutionNote?.Trim();
        if (input.Id == Guid.Empty)
            throw new AbpValidationException(new List<ValidationResult> { new("id bắt buộc.", new[] { nameof(input.Id) }) });
        if (string.IsNullOrEmpty(note) || note.Length > ShippingHubConsts.ResolutionNoteMaxLength)
        {
            throw new AbpValidationException(new List<ValidationResult>
            {
                new($"Ghi chú xử lý bắt buộc (tối đa {ShippingHubConsts.ResolutionNoteMaxLength} ký tự).", new[] { nameof(input.ResolutionNote) }),
            });
        }

        var masked = ShipmentWebhookPayloadMasker.Apply(note) ?? note;
        if (masked.Length > ShippingHubConsts.ResolutionNoteMaxLength)
            masked = masked[..ShippingHubConsts.ResolutionNoteMaxLength];

        // D-548 (5): khoá phân tán THEO LỆCH (khuôn ShipmentOverride) — đọc lại + commit TRONG khoá ⇒ hai người resolve đồng thời không ghi đè nhau im lặng. Bận ⇒ eCommerce:Lock:0001 (409), 0 ghi.
        var lockName = ShippingHubLockKeys.DiscrepancyResolve(_tenant.Id, input.Id);
        await using var handle = await _lock.TryAcquireAsync(lockName, TimeSpan.FromSeconds(await ReadLockWaitSecondsAsync()));
        if (handle is null)
            throw new BusinessException(LockErrorCodes.KhongGianhDuocKhoa).WithData("khoa", lockName);

        using var uow = _uow.Begin(requiresNew: true, isTransactional: true);
        var d = await _discrepancies.GetAsync(input.Id);
        if (d.ResolvedAtUtc is not null)
        {
            await uow.CompleteAsync();
            _logger.LogInformation("Lệch đã xử lý trước đó — trả dòng hiện có, không ghi đè. DiscrepancyId={DiscrepancyId}", d.Id);
            return ToDto(d);
        }

        d.Resolve(masked, _clock.Now.ToUniversalTime());
        await _discrepancies.UpdateAsync(d, autoSave: true);
        await uow.CompleteAsync();

        // Audit: ai · lệch · khi nào (ghi chú đã che nằm ở chính dòng lệch).
        var ghiChu = $"ShipmentDiscrepancy {d.Id} (shipment {d.ShipmentId}, kind {d.Kind}): resolved; by {(_user.Id?.ToString("N") ?? "system")}.";
        _auditing?.Current?.Log.Comments.Add(ghiChu);
        _logger.LogWarning("[SHP-AUDIT] {Audit}", ghiChu);

        return ToDto(d);
    }

    private async Task<int> ReadLockWaitSecondsAsync()
    {
        var raw = await _settings.GetOrNullAsync(ShippingHubSettingNames.LockWaitSeconds);
        return int.TryParse(raw, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var v) && v >= 1
            ? v
            : ShippingHubSettingNames.Defaults.LockWaitSeconds;
    }

    private static DiscrepancyDto ToDto(ShipmentDiscrepancy d) => new()
    {
        Id = d.Id,
        ShipmentId = d.ShipmentId,
        RunId = d.RunId,
        Kind = d.Kind,
        ExpectedStatus = d.ExpectedStatus,
        ActualStatus = d.ActualStatus,
        ExpectedAmount = d.ExpectedAmount,
        ActualAmount = d.ActualAmount,
        Currency = d.Currency,
        ActualCurrency = d.ActualCurrency,
        DetectedAtUtc = d.DetectedAtUtc,
        LastSeenAtUtc = d.LastSeenAtUtc,
        ResolvedAtUtc = d.ResolvedAtUtc,
        ResolutionNote = d.ResolutionNote,
    };

    // ═══════════════════════════════════════════ ÁNH XẠ MÃ TRẠNG THÁI (D6/BR-009) ═══════════════════════════════════════════

    /// <summary>Phạm vi tenant hiện tại (filter ABP; host ⇒ dòng dùng chung). Thứ tự cố định: hãng, mã thô, <c>EffectiveFrom</c> ↓.</summary>
    public async Task<PagedResultDto<CarrierStatusMappingDto>> GetMappingsAsync(GetStatusMappingsInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var provider = string.IsNullOrWhiteSpace(input.ProviderCode) ? null : input.ProviderCode.Trim().ToLowerInvariant();
        var code = string.IsNullOrWhiteSpace(input.ProviderStatusCode) ? null : input.ProviderStatusCode.Trim();

        var q = (await _mappings.GetQueryableAsync())
            .WhereIf(provider is not null, m => m.ProviderCode == provider)
            .WhereIf(code is not null, m => m.ProviderStatusCode == code)
            .WhereIf(input.IsConfirmedByCarrier.HasValue, m => m.IsConfirmedByCarrier == input.IsConfirmedByCarrier!.Value);

        var total = await _exec.CountAsync(q);
        var page = q.OrderBy(m => m.ProviderCode).ThenBy(m => m.ProviderStatusCode).ThenByDescending(m => m.EffectiveFrom).ThenBy(m => m.Id)
            .Skip(input.SkipCount).Take(input.MaxResultCount);
        var items = await _exec.ToListAsync(page);

        return new PagedResultDto<CarrierStatusMappingDto>(total, items.Select(ToDto).ToList());
    }

    /// <summary>
    /// Khoá nghiệp vụ <c>(ProviderCode, ProviderStatusCode, EffectiveFrom)</c> trong tenant hiện tại. Cùng khoá + cùng nội dung ⇒ trả dòng cũ (idempotent); cùng khoá + KHÁC nội dung ⇒ <c>400</c> (cấm sửa đè);
    /// khung của cùng mã đang bao <c>EffectiveFrom</c> mới bị ĐÓNG tại <c>EffectiveFrom</c> (nếu khung đó đã "xác nhận cuối" ⇒ cần <paramref name="canApprove"/>). <c>IsConfirmedByCarrier = true</c> ⇒ cần <paramref name="canApprove"/>
    /// (bên gọi đã <c>CheckAsync(Approve)</c>) và đặt <c>ApprovedBy/ApprovedAtUtc</c> = người gọi.
    /// </summary>
    public async Task<CarrierStatusMappingDto> UpsertMappingAsync(UpsertStatusMappingDto input, bool canApprove)
    {
        ArgumentNullException.ThrowIfNull(input);

        var provider = input.ProviderCode?.Trim().ToLowerInvariant();
        var code = input.ProviderStatusCode?.Trim();
        var note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();
        var errors = new List<ValidationResult>();
        if (string.IsNullOrEmpty(provider) || provider.Length > ShippingHubConsts.ProviderCodeMaxLength)
            errors.Add(new($"providerCode bắt buộc (tối đa {ShippingHubConsts.ProviderCodeMaxLength} ký tự).", new[] { nameof(input.ProviderCode) }));
        if (string.IsNullOrEmpty(code) || code.Length > ShippingHubConsts.ProviderStatusCodeMaxLength)
            errors.Add(new($"providerStatusCode bắt buộc (tối đa {ShippingHubConsts.ProviderStatusCodeMaxLength} ký tự).", new[] { nameof(input.ProviderStatusCode) }));
        if (!Enum.IsDefined(input.InternalStatus) || input.InternalStatus is ShipmentStatus.Draft or ShipmentStatus.Submitting or ShipmentStatus.SubmitFailed)
            errors.Add(new("internalStatus không hợp lệ (hãng không thể báo trạng thái nội bộ của giai đoạn tạo).", new[] { nameof(input.InternalStatus) }));
        if (input.EffectiveTo is { } den && den <= input.EffectiveFrom)
            errors.Add(new("effectiveTo phải sau effectiveFrom.", new[] { nameof(input.EffectiveTo) }));
        if (note is { Length: > ShippingHubConsts.StatusMappingNoteMaxLength })
            errors.Add(new($"note tối đa {ShippingHubConsts.StatusMappingNoteMaxLength} ký tự.", new[] { nameof(input.Note) }));
        if (errors.Count > 0)
            throw new AbpValidationException(errors);

        if (input.IsConfirmedByCarrier && !canApprove)
            throw new AbpAuthorizationException("Bật \"xác nhận cuối\" cần quyền StatusMappings.Approve.");

        var tenantId = _tenant.Id;
        var now = _clock.Now.ToUniversalTime();

        for (var lan = 0; ; lan++)
        {
            try
            {
                using var uow = _uow.Begin(requiresNew: true, isTransactional: true);

                var cungMa = await _exec.ToListAsync(
                    (await _mappings.GetQueryableAsync()).Where(m => m.ProviderCode == provider && m.ProviderStatusCode == code));

                var trungKhoa = cungMa.FirstOrDefault(m => m.EffectiveFrom == input.EffectiveFrom);
                if (trungKhoa is not null)
                {
                    if (GiongNoiDung(trungKhoa, input, note))
                    {
                        await uow.CompleteAsync();
                        return ToDto(trungKhoa); // idempotent — không ghi, không audit.
                    }

                    throw new AbpValidationException(new List<ValidationResult>
                    {
                        new("Khung hiệu lực này đã tồn tại với nội dung khác — cấm sửa đè; hãy dùng effectiveFrom mới (đóng khung + dòng mới).", new[] { nameof(input.EffectiveFrom) }),
                    });
                }

                // Khung đang bao `EffectiveFrom` mới (bắt đầu TRƯỚC, chưa hết hạn tại đó) ⇒ đóng tại `EffectiveFrom`.
                var canDong = cungMa.Where(m => m.EffectiveFrom < input.EffectiveFrom && (m.EffectiveTo is null || m.EffectiveTo > input.EffectiveFrom)).ToList();
                if (!canApprove && canDong.Any(m => m.IsConfirmedByCarrier))
                    throw new AbpAuthorizationException("Thay khung đã \"xác nhận cuối\" cần quyền StatusMappings.Approve.");

                // D-548 (3) — hai chặn 400 theo khuôn XC-006 (BR-009/BR-011), TRƯỚC khi đóng khung (0 ghi).
                var chong = cungMa.Any(m => m.EffectiveFrom > input.EffectiveFrom && (input.EffectiveTo is null || m.EffectiveFrom < input.EffectiveTo));
                if (chong)
                {
                    throw new AbpValidationException(new List<ValidationResult>
                    {
                        new("Khung mới chồng lên khung đã có của cùng mã (có khung bắt đầu trong khoảng effectiveFrom..effectiveTo) — hãy đặt effectiveTo trước khung đó.", new[] { nameof(input.EffectiveTo) }),
                    });
                }

                if (canDong.Count > 0 && input.EffectiveFrom < DateOnly.FromDateTime(now))
                {
                    throw new AbpValidationException(new List<ValidationResult>
                    {
                        new("Không đóng khung lùi về quá khứ — effectiveFrom phải từ hôm nay (UTC) trở đi khi mã đã có khung đang hiệu lực.", new[] { nameof(input.EffectiveFrom) }),
                    });
                }

                foreach (var m in canDong)
                {
                    m.CloseWindow(input.EffectiveFrom);
                    await _mappings.UpdateAsync(m);
                }

                var userId = _user.Id;
                var duyet = input.IsConfirmedByCarrier;
                if (duyet && userId is null)
                    throw new AbpAuthorizationException("Không xác định được người duyệt.");

                var moi = new CarrierStatusMapping(
                    _guid.Create(),
                    tenantId,
                    provider!,
                    code!,
                    input.InternalStatus,
                    input.EffectiveFrom,
                    input.EffectiveTo,
                    note,
                    isConfirmedByCarrier: duyet,
                    approvedBy: duyet ? userId : null,
                    approvedAtUtc: duyet ? now : null);
                await _mappings.InsertAsync(moi, autoSave: true);
                await uow.CompleteAsync();

                // Audit: ai · cũ → mới · khi nào (ABP entity history KHÔNG bật cho bảng này ⇒ ghi tường minh — khuôn UpsertCarrier).
                var cu = canDong.Count == 0
                    ? "none"
                    : string.Join("|", canDong.Select(m => $"{m.InternalStatus}[confirmed={m.IsConfirmedByCarrier}] closed@{input.EffectiveFrom:yyyy-MM-dd}"));
                var ghiChu = $"ShippingStatusMapping {provider}/{code} from {input.EffectiveFrom:yyyy-MM-dd}: old={cu}; new={moi.InternalStatus}[confirmed={moi.IsConfirmedByCarrier}]; by {(userId?.ToString("N") ?? "system")} at {now:O}.";
                _auditing?.Current?.Log.Comments.Add(ghiChu);
                _logger.LogWarning("[SHP-AUDIT] {Audit}", ghiChu);
                return ToDto(moi);
            }
            catch (Exception ex) when (lan == 0 && ShippingHubViPhamRangBuoc.LaTrungTheoTen(ex, ShippingHubConsts.IndexNames.UxCarrierStatusMappingWindow))
            {
                // Hai người cùng tạo một khung: UoW đã rollback ⇒ thử LẠI một lần (lần sau thấy dòng đã có ⇒ idempotent hoặc 400 "cấm sửa đè").
                _logger.LogInformation("Ánh xạ trạng thái: trùng khoá khung hiệu lực (23505) — đọc lại và xử lý theo nội dung. Provider={Provider} Code={Code}", provider, code);
            }
        }
    }

    private static bool GiongNoiDung(CarrierStatusMapping m, UpsertStatusMappingDto input, string? note)
        => m.InternalStatus == input.InternalStatus
           && m.EffectiveTo == input.EffectiveTo
           && string.Equals(m.Note, note, StringComparison.Ordinal)
           && m.IsConfirmedByCarrier == input.IsConfirmedByCarrier;

    /// <summary>Duyệt "xác nhận cuối" (ảnh hưởng tiền). Đã duyệt ⇒ trả dòng hiện có (không đổi <c>ApprovedBy</c>/<c>ApprovedAtUtc</c>). Audit: ai · cũ → mới · khi nào.</summary>
    public async Task<CarrierStatusMappingDto> ApproveMappingAsync(Guid id)
    {
        if (id == Guid.Empty)
            throw new AbpValidationException(new List<ValidationResult> { new("id bắt buộc.", new[] { nameof(id) }) });

        var userId = _user.Id ?? throw new AbpAuthorizationException("Không xác định được người duyệt.");
        var now = _clock.Now.ToUniversalTime();

        using var uow = _uow.Begin(requiresNew: true, isTransactional: true);
        var m = await _mappings.GetAsync(id);
        var truoc = m.IsConfirmedByCarrier;
        if (!m.Approve(userId, now))
        {
            await uow.CompleteAsync();
            return ToDto(m);
        }

        await _mappings.UpdateAsync(m, autoSave: true);
        await uow.CompleteAsync();

        var ghiChu = $"ShippingStatusMapping {m.ProviderCode}/{m.ProviderStatusCode} from {m.EffectiveFrom:yyyy-MM-dd} ({m.Id}): confirmed {truoc}->{m.IsConfirmedByCarrier}; by {userId:N} at {now:O}.";
        _auditing?.Current?.Log.Comments.Add(ghiChu);
        _logger.LogWarning("[SHP-AUDIT] {Audit}", ghiChu);
        return ToDto(m);
    }

    private static CarrierStatusMappingDto ToDto(CarrierStatusMapping m) => new()
    {
        Id = m.Id,
        IsShared = m.TenantId is null,
        ProviderCode = m.ProviderCode,
        ProviderStatusCode = m.ProviderStatusCode,
        InternalStatus = m.InternalStatus,
        IsConfirmedByCarrier = m.IsConfirmedByCarrier,
        Note = m.Note,
        EffectiveFrom = m.EffectiveFrom,
        EffectiveTo = m.EffectiveTo,
        ApprovedBy = m.ApprovedBy,
        ApprovedAtUtc = m.ApprovedAtUtc,
    };
}
