using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace eCommerce.Orders;

/// <summary>Trạng thái **một lần** hoàn tiền (`OrdRefunds`). Lưu DB: chỉ thêm ở cuối.</summary>
public enum OrderRefundStatus
{
    Processing = 0,
    Succeeded = 1,
    Failed = 2,
    Unknown = 3
}

/// <summary>
/// `SAL-006` — chứng từ **một lần hoàn tiền** của phiếu trả, gồm cả hoàn tay cho đơn COD. Khác `PayRefunds`
/// (một lần hoàn trên một giao dịch cổng); `PaymentTransactionId`/`PaymentRefundId` là tham chiếu mềm.
/// Chưa có nơi ghi ở lát `W30-2a` (nút hoàn tay sinh dòng từ lát `W30-2e`).
/// </summary>
public class OrderRefund : CreationAuditedEntity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid ReturnId { get; protected set; }

    public int AttemptNo { get; protected set; }

    public decimal Amount { get; protected set; }

    public string Currency { get; protected set; } = default!;

    public OrderRefundStatus Status { get; protected set; }

    /// <summary>Theo **thao tác**: hoàn tay = `Manual`, qua cổng = `Original` (không copy từ phiếu).</summary>
    public ReturnRefundMethod Method { get; protected set; }

    public string? ProviderCode { get; protected set; }

    public string MerchantReference { get; protected set; } = default!;

    public string? ProviderRefundId { get; protected set; }

    public Guid? PaymentTransactionId { get; protected set; }

    public Guid? PaymentRefundId { get; protected set; }

    public string IdempotencyKey { get; protected set; } = default!;

    public string? EvidenceReference { get; protected set; }

    public string? FailureCode { get; protected set; }

    public string? FailureReason { get; protected set; }

    public DateTime OccurredAtUtc { get; protected set; }

    public string CorrelationId { get; protected set; } = string.Empty;

    public uint RowVersion { get; private set; }

    protected OrderRefund() { }
}
