using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Auditing;

namespace eCommerce.ShippingHub.Shipments;

// ═══════════════════════════════════════════════════════════════════════════════════════════════════════════════════
// DTO của lát W21-2e (SHP-002 §6.1 — 8 method thêm vào IShipmentAppService). Additive; `ReconcileResultDto` đã có ở ShipmentReconcileDtos.cs (W21-2d).
// 🔒 Mọi DTO ĐỌC không mang payload thô / IP nguồn / snapshot giao (BR-006).
// ═══════════════════════════════════════════════════════════════════════════════════════════════════════════════════

/// <summary>
/// Lọc/phân trang lịch sử sự kiện của MỘT vận đơn (<c>GetEventsAsync</c>). Tra theo <c>(ProviderCode, ProviderTrackingCode)</c> của vận đơn (SRS §5.2 S13); vận đơn chưa có mã hãng ⇒ danh sách rỗng.
/// Thứ tự CỐ ĐỊNH theo thời gian (cũ → mới: <c>ProviderOccurredAtUtc ?? ReceivedAtUtc</c>, rồi <c>ReceivedAtUtc</c>, <c>Id</c>) — timeline; không có <c>Sorting</c>.
/// </summary>
public class GetShipmentEventsInput : PagedResultRequestDto
{
    [Required]
    public Guid ShipmentId { get; set; }
}

/// <summary>
/// Một dòng sổ sự kiện (<c>D-537</c> (1), SRS §6.1). Bắt buộc 6 trường <see cref="Status"/>, <see cref="MappedStatus"/>, <see cref="ProviderStatusCode"/>, <see cref="ProviderOccurredAtUtc"/>,
/// <see cref="ReceivedAtUtc"/>, <see cref="FailureCode"/> (+ <c>Id</c>, <see cref="ProcessedAtUtc"/> do <c>be</c> thêm). 🚫 <b>CẤM</b> <c>RawPayloadMasked</c>, <c>SourceIp</c> (BR-006) — TC-48 (b).
/// </summary>
public class ShipmentEventDto : EntityDto<Guid>
{
    public ShipmentEventStatus Status { get; set; }

    /// <summary>Trạng thái nội bộ sau ánh xạ; <c>null</c> = chưa xử lý hoặc không ánh xạ được.</summary>
    public ShipmentStatus? MappedStatus { get; set; }

    public string? ProviderStatusCode { get; set; }
    public DateTime? ProviderOccurredAtUtc { get; set; }
    public DateTime ReceivedAtUtc { get; set; }
    public DateTime? ProcessedAtUtc { get; set; }

    /// <summary>Mã lỗi module (vd <c>eCommerce:Shipping:0205</c>) khi dòng bị từ chối/không khớp.</summary>
    public string? FailureCode { get; set; }
}

/// <summary>
/// Sửa tay trạng thái (<c>OverrideStatusAsync</c>; A5): <b>chỉ</b> đích KHÔNG ảnh hưởng tiền — {<c>PickedUp</c>, <c>InTransit</c>, <c>OutForDelivery</c>, <c>DeliveryFailed</c>, <c>Redelivery</c>, <c>Returning</c>};
/// đích <c>Delivered</c>/<c>Returned</c>/<c>Cancelled</c> ⇒ <c>0206</c> (400). <see cref="Reason"/> bắt buộc (≤ 500), ghi audit ABP.
/// </summary>
public class OverrideShipmentStatusDto
{
    [Required]
    public Guid ShipmentId { get; set; }

    [Required]
    public ShipmentStatus TargetStatus { get; set; }

    /// <summary>🔒 <c>[DisableAuditing]</c> (<c>D-548</c> (1), khuôn <c>D-475</c> (1)): bản THÔ không vào <c>AbpAuditLogActions.Parameters</c>; bản đã che nằm ở <c>Comments</c>.</summary>
    [Required]
    [StringLength(500)]
    [DisableAuditing]
    public string Reason { get; set; } = default!;
}

/// <summary>Lọc danh sách lệch (<c>GetDiscrepanciesAsync</c>); thứ tự CỐ ĐỊNH mới nhất trước (<c>DetectedAtUtc</c> ↓, <c>Id</c> ↓).</summary>
public class GetDiscrepanciesInput : PagedResultRequestDto
{
    public Guid? ShipmentId { get; set; }
    public ShipmentDiscrepancyKind? Kind { get; set; }

    /// <summary><c>false</c> = chỉ lệch CHƯA xử lý; <c>true</c> = chỉ đã xử lý; <c>null</c> = tất cả.</summary>
    public bool? Resolved { get; set; }
}

/// <summary>Lệch (<c>ShpDiscrepancies</c>). Tiền là <c>decimal</c> + loại tiền RIÊNG cho mỗi số (<c>D-544</c> Q5) — UI không gán <see cref="Currency"/> cho <see cref="ActualAmount"/>.</summary>
public class DiscrepancyDto : EntityDto<Guid>
{
    public Guid ShipmentId { get; set; }
    public string RunId { get; set; } = default!;
    public ShipmentDiscrepancyKind Kind { get; set; }
    public ShipmentStatus ExpectedStatus { get; set; }

    /// <summary><c>null</c> = không biết trạng thái hãng (<c>StuckInTransit</c>, <c>UnmappedStatusCode</c>, …).</summary>
    public ShipmentStatus? ActualStatus { get; set; }

    public decimal? ExpectedAmount { get; set; }
    public decimal? ActualAmount { get; set; }

    /// <summary>Loại tiền của <see cref="ExpectedAmount"/> (ta).</summary>
    public string? Currency { get; set; }

    /// <summary>Loại tiền của <see cref="ActualAmount"/> (hãng).</summary>
    public string? ActualCurrency { get; set; }

    public DateTime DetectedAtUtc { get; set; }
    public DateTime LastSeenAtUtc { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }
    public string? ResolutionNote { get; set; }
}

/// <summary>Đánh dấu lệch đã xử lý (<c>ResolveDiscrepancyAsync</c>); <see cref="ResolutionNote"/> bắt buộc (≤ 2048), được che dữ liệu nhạy cảm trước khi lưu.</summary>
public class ResolveDiscrepancyDto
{
    [Required]
    public Guid Id { get; set; }

    /// <summary>🔒 <c>[DisableAuditing]</c> (<c>D-548</c> (1)): bản thô không vào <c>AbpAuditLogActions.Parameters</c>; cột lưu bản đã che.</summary>
    [Required]
    [StringLength(2048)]
    [DisableAuditing]
    public string ResolutionNote { get; set; } = default!;
}

/// <summary>Lọc ánh xạ mã trạng thái (<c>GetStatusMappingsAsync</c>) trong phạm vi tenant hiện tại; thứ tự CỐ ĐỊNH: hãng, mã thô, <c>EffectiveFrom</c> ↓.</summary>
public class GetStatusMappingsInput : PagedResultRequestDto
{
    [StringLength(32)]
    public string? ProviderCode { get; set; }

    [StringLength(64)]
    public string? ProviderStatusCode { get; set; }

    public bool? IsConfirmedByCarrier { get; set; }
}

/// <summary>Ánh xạ mã trạng thái hãng → nội bộ (D6/BR-009 — DỮ LIỆU). Khung hiệu lực <c>[EffectiveFrom, EffectiveTo)</c> theo ngày UTC.</summary>
public class CarrierStatusMappingDto : EntityDto<Guid>
{
    /// <summary><c>true</c> ⇒ dòng dùng chung của hãng (<c>TenantId = NULL</c>).</summary>
    public bool IsShared { get; set; }

    public string ProviderCode { get; set; } = default!;
    public string ProviderStatusCode { get; set; } = default!;
    public ShipmentStatus InternalStatus { get; set; }

    /// <summary>Mã này có được coi là "xác nhận cuối" không — ⚠️ ảnh hưởng ghi nhận doanh thu (BR-004); bật cần quyền <c>.Approve</c>.</summary>
    public bool IsConfirmedByCarrier { get; set; }

    public string? Note { get; set; }
    public DateOnly EffectiveFrom { get; set; }

    /// <summary><c>null</c> = không hạn.</summary>
    public DateOnly? EffectiveTo { get; set; }

    public Guid? ApprovedBy { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
}

/// <summary>
/// Tạo / đóng-khung-và-thay ánh xạ (<c>UpsertStatusMappingAsync</c>). Khoá nghiệp vụ <c>(ProviderCode, ProviderStatusCode, EffectiveFrom)</c> trong tenant hiện tại.
/// Cùng khoá + cùng nội dung ⇒ trả dòng cũ (idempotent); cùng khoá + KHÁC nội dung ⇒ <c>400</c> (cấm sửa đè — dùng <see cref="EffectiveFrom"/> mới); khung đang hiệu lực của cùng mã bị ĐÓNG tại <see cref="EffectiveFrom"/>.
/// <see cref="IsConfirmedByCarrier"/> = <c>true</c> yêu cầu THÊM quyền <c>StatusMappings.Approve</c>.
/// </summary>
public class UpsertStatusMappingDto
{
    [Required]
    [StringLength(32)]
    public string ProviderCode { get; set; } = default!;

    [Required]
    [StringLength(64)]
    public string ProviderStatusCode { get; set; } = default!;

    [Required]
    public ShipmentStatus InternalStatus { get; set; }

    [Required]
    public DateOnly EffectiveFrom { get; set; }

    public DateOnly? EffectiveTo { get; set; }

    [StringLength(512)]
    public string? Note { get; set; }

    public bool IsConfirmedByCarrier { get; set; }
}
