using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// Ánh xạ <b>mã trạng thái thô của hãng → trạng thái nội bộ</b> (<c>ShpCarrierStatusMappings</c> — <c>shp-002</c> §5.2; D6/BR-009: DỮ LIỆU, không hard-code).
/// <c>TenantId = null</c> = dòng dùng chung của hãng (đọc trong <c>ICurrentTenant.Change(null)</c> — S11). Khung hiệu lực <c>[EffectiveFrom, EffectiveTo)</c> theo
/// <b>ngày UTC</b> (TC-52); kế thừa khuôn <c>XC-006</c>: cấm sửa đè bản ghi đang hiệu lực (đổi = đóng khung + dòng mới — method ở lát <c>W21-2e</c>).
/// 🔒 <see cref="IsConfirmedByCarrier"/> mặc định <c>false</c>; bật cần quyền <c>.Approve</c> (kế toán + kiến trúc trưởng).
/// </summary>
public class CarrierStatusMapping : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public string ProviderCode { get; private set; } = default!;
    public string ProviderStatusCode { get; private set; } = default!;
    public ShipmentStatus InternalStatus { get; private set; }
    public bool IsConfirmedByCarrier { get; private set; }
    public string? Note { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }

    /// <summary><c>null</c> = không hạn.</summary>
    public DateOnly? EffectiveTo { get; private set; }

    public Guid? ApprovedBy { get; private set; }
    public DateTime? ApprovedAtUtc { get; private set; }

    protected CarrierStatusMapping()
    {
    }

    /// <exception cref="ArgumentException">Độ dài/khung hiệu lực sai; <paramref name="internalStatus"/> là trạng thái nội bộ của <c>SHP-001</c> (<c>Draft</c>/<c>Submitting</c>/<c>SubmitFailed</c> —
    /// hãng không thể báo); <paramref name="approvedBy"/>/<paramref name="approvedAtUtc"/> chỉ có một.</exception>
    public CarrierStatusMapping(
        Guid id,
        Guid? tenantId,
        string providerCode,
        string providerStatusCode,
        ShipmentStatus internalStatus,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo,
        string? note = null,
        bool isConfirmedByCarrier = false,
        Guid? approvedBy = null,
        DateTime? approvedAtUtc = null) : base(id)
    {
        ShippingHubGuard.DefinedEnum(internalStatus, nameof(internalStatus));
        if (internalStatus is ShipmentStatus.Draft or ShipmentStatus.Submitting or ShipmentStatus.SubmitFailed)
            throw new ArgumentOutOfRangeException(nameof(internalStatus), internalStatus, "Mã hãng không ánh xạ được sang trạng thái nội bộ của giai đoạn tạo (SHP-001).");
        ShippingHubGuard.EffectiveWindow(effectiveFrom, effectiveTo);
        if ((approvedBy is null) != (approvedAtUtc is null))
            throw new ArgumentException("ApprovedBy và ApprovedAtUtc phải cùng có hoặc cùng không.", nameof(approvedBy));

        TenantId = tenantId;
        ProviderCode = ShippingHubGuard.Required(providerCode, nameof(providerCode), ShippingHubConsts.ProviderCodeMaxLength);
        ProviderStatusCode = ShippingHubGuard.Required(providerStatusCode, nameof(providerStatusCode), ShippingHubConsts.ProviderStatusCodeMaxLength);
        InternalStatus = internalStatus;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        Note = ShippingHubGuard.Optional(note, nameof(note), ShippingHubConsts.StatusMappingNoteMaxLength);
        IsConfirmedByCarrier = isConfirmedByCarrier;
        ApprovedBy = approvedBy;
        ApprovedAtUtc = approvedAtUtc;
    }

    /// <summary>
    /// <b>Đóng khung hiệu lực</b> (<c>UpsertStatusMappingAsync</c> — SRS §6.1, lát <c>W21-2e</c>; khuôn <c>XC-006</c>: "đổi = đóng khung + dòng mới", cấm sửa đè): đặt <see cref="EffectiveTo"/>
    /// = <paramref name="effectiveTo"/> (đầu ngày UTC, loại trừ). Chỉ được RÚT NGẮN khung (không mở rộng, không đổi <see cref="InternalStatus"/>/<see cref="IsConfirmedByCarrier"/>).
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="effectiveTo"/> không sau <see cref="EffectiveFrom"/>, hoặc làm khung dài thêm.</exception>
    public void CloseWindow(DateOnly effectiveTo)
    {
        if (effectiveTo <= EffectiveFrom)
            throw new ArgumentException("EffectiveTo phải sau EffectiveFrom.", nameof(effectiveTo));
        if (EffectiveTo is { } hienTai && effectiveTo > hienTai)
            throw new ArgumentException("Đóng khung chỉ được rút ngắn, không mở rộng.", nameof(effectiveTo));
        EffectiveTo = effectiveTo;
    }

    /// <summary>
    /// <b>Duyệt "xác nhận cuối"</b> (<c>ApproveStatusMappingAsync</c> — ảnh hưởng tiền, BR-004): <see cref="IsConfirmedByCarrier"/> = <c>true</c>, <see cref="ApprovedBy"/>/<see cref="ApprovedAtUtc"/>.
    /// Đã duyệt ⇒ <c>false</c> (không đổi gì — idempotent); duyệt mới ⇒ <c>true</c>.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="approvedBy"/> rỗng.</exception>
    public bool Approve(Guid approvedBy, DateTime approvedAtUtc)
    {
        if (approvedBy == Guid.Empty)
            throw new ArgumentException("ApprovedBy bắt buộc.", nameof(approvedBy));
        if (IsConfirmedByCarrier)
            return false;

        IsConfirmedByCarrier = true;
        ApprovedBy = approvedBy;
        ApprovedAtUtc = approvedAtUtc;
        return true;
    }

    /// <summary>
    /// Dòng có hiệu lực tại <paramref name="atUtc"/> không: <c>EffectiveFrom ≤ ngày(atUtc) &lt; EffectiveTo</c> (<c>EffectiveTo = null</c> ⇒ không hạn), ngày = lịch <b>UTC</b>
    /// của <c>ProviderOccurredAtUtc ?? ReceivedAtUtc</c> (S11, TC-52: <c>2026-12-14T23:30Z</c> là ngày 14, chưa hiệu lực với <c>EffectiveFrom = 2026-12-15</c>).
    /// Hàm thuần — bên gọi truyền thời điểm UTC; <see cref="DateTimeKind.Local"/> ⇒ <see cref="ArgumentException"/> (tránh lệch ngày theo múi giờ máy).
    /// </summary>
    public bool IsEffectiveOn(DateTime atUtc)
    {
        if (atUtc.Kind == DateTimeKind.Local)
            throw new ArgumentException("Thời điểm phải là UTC (không Local).", nameof(atUtc));

        var ngay = DateOnly.FromDateTime(atUtc);
        return EffectiveFrom <= ngay && (EffectiveTo is null || ngay < EffectiveTo.Value);
    }
}
