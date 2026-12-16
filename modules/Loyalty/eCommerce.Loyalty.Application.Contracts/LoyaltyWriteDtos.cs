using System.ComponentModel.DataAnnotations;

namespace eCommerce.Loyalty;

// ══════════════════════════════════════════════════════════════════════════════════════════════════
// DTO của `ILoyaltyAppService` — lượt ② (GHI): `redeem`/`void`/`adjust`/`approve`/`reject` (SRS §6.1).
// Điểm là `decimal` (`numeric(18,2)`, BR-001); thời điểm UTC (`…Utc`); enum lộ dạng CHUỖI TÊN (Contracts không tham chiếu Domain).
// 🔒 `Reason`/`TicketId` **không** gắn `[Required]`: thiếu phải ra mã nghiệp vụ `0017`/`0008` (fail-closed, SRS §6.2), không phải
// `AbpValidationException` chung — kiểm tường minh ở app service.
// ══════════════════════════════════════════════════════════════════════════════════════════════════

/// <summary>
/// Đầu vào `POST redeem` (SRS §6.1; `D-500`): `Amount` là **điểm** (không phải tiền), **không** có `orderAmount`/trần % (nợ có chủ `ACC-001`).
/// Khoá chống trùng đi ở **header** `Idempotency-Key` (BR-013), không nằm trong body.
/// </summary>
public class RedeemPointsDto
{
    public Guid CustomerId { get; set; }

    /// <summary>Đơn Sales sở hữu lần tiêu này (`LoyRedemptions.OrderId` — worker mồ côi `D-164` (3) dùng để chứng minh đơn tồn tại).</summary>
    public Guid OrderId { get; set; }

    /// <summary>Số **điểm** tiêu (`&gt; 0`, bội của 0,01). `&lt;= 0` ⇒ `0003`; `&gt;` số dư khả dụng ⇒ `0001`.</summary>
    public decimal Amount { get; set; }

    /// <summary>Mã tiền tệ; hiện chỉ `VND` (khác ⇒ `eCommerce:Kernel:Money:0001`/400, không tự quy đổi — T2).</summary>
    [Required]
    [StringLength(3, MinimumLength = 3)]
    public string Currency { get; set; } = "VND";
}

/// <summary>Một lô tiêu điểm (`LoyRedemptions`). `Amount` là **snapshot** để `ACC-001` dựng dòng giảm riêng (`D-166`).</summary>
public sealed class LoyaltyRedemptionDto
{
    public Guid Id { get; set; }
    public Guid AccountId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid? OrderId { get; set; }
    public Guid? RetailBillId { get; set; }

    /// <summary>Số điểm đã tiêu (snapshot, `&gt; 0`).</summary>
    public decimal Amount { get; set; }

    /// <summary>Tên `LoyaltyRedemptionStatus` (`Pending`/`Applied`/`Rejected`/`Voided`).</summary>
    public string Status { get; set; } = default!;

    /// <summary>Khoá chống trùng do bên gọi truyền (header `Idempotency-Key`), unique theo tenant.</summary>
    public string IdempotencyKey { get; set; } = default!;

    public DateTime AppliedAtUtc { get; set; }
    public DateTime? VoidedAtUtc { get; set; }
    public string? VoidReason { get; set; }

    /// <summary>`Customer.Points` sau chứng từ (ảnh chụp, không phải số dư chạy — `D-499` Q2).</summary>
    public decimal BalanceAfter { get; set; }
}

/// <summary>Đầu vào `POST …/void`. `Reason` bắt buộc (`Void`/`OrphanReconcile` — SRS §3 hàng 4); thiếu ⇒ `0008`.</summary>
public class VoidRedeemDto
{
    [StringLength(512)]
    public string? Reason { get; set; }
}

/// <summary>Đầu vào `POST adjust` (SRS §6.1). `Amount` có dấu, `&lt;&gt; 0`. Thiếu `Reason` hoặc `TicketId` ⇒ `0017` (fail-closed).</summary>
public class AdjustPointsDto
{
    public Guid CustomerId { get; set; }

    /// <summary>`+` cộng / `−` trừ; `0` hoặc không phải bội của 0,01 ⇒ `0003`.</summary>
    public decimal Amount { get; set; }

    [StringLength(512)]
    public string? Reason { get; set; }

    /// <summary>Mã phiếu hỗ trợ — khoá idempotency `LoyaltyAdjustment:{tenantId}:{customerId}:{ticketId}` (BR-024).</summary>
    [StringLength(64)]
    public string? TicketId { get; set; }
}

/// <summary>Đầu vào `POST adjustments/{id}/reject`. `Reason` bắt buộc; thiếu ⇒ `0017`. (Chưa có cột lưu — chỉ vào log/audit.)</summary>
public class RejectAdjustmentDto
{
    [StringLength(512)]
    public string? Reason { get; set; }
}
