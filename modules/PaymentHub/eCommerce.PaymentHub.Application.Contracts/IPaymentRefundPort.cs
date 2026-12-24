using Volo.Abp;

namespace eCommerce.PaymentHub;

/// <summary>
/// Cổng hoàn tiền cho module `Sales` (`SAL-006-arch` §3.1). Không kiểm quyền: bên gọi đã kiểm. Mọi method chạy trong UoW của
/// bên gọi; NÉM thì cả UoW phải rollback.
/// </summary>
[RemoteService(IsEnabled = false)]
public interface IPaymentRefundPort
{
    /// <summary>
    /// Giao dịch **đã thu tiền** của đơn; `null` khi đơn không có (thường là COD). Đơn có nhiều hơn một giao dịch đã thu ⇒ NÉM,
    /// không đoán hoàn vào giao dịch nào.
    /// </summary>
    Task<RefundableBalanceDto?> GetRefundableAsync(Guid orderId);

    /// <summary>
    /// Ghi một lần hoàn **đã trả ngoài cổng** vào sổ của giao dịch: dòng `PayRefunds` `DaHoan`, `RefundedAmount`,
    /// `PaymentRefundedEto`. Không gọi cổng. NÉM `eCommerce:Payment:0011` khi giao dịch còn lần hoàn chưa rõ kết quả,
    /// `eCommerce:Money:0001` khi khác tiền tệ, `eCommerce:Payment:0002` khi vượt số còn hoàn được. Trả về nghĩa là đã ghi.
    /// </summary>
    Task<PaymentRefundOutcomeDto> RecordManualAsync(ManualRefundRequest request);
}

public class RefundableBalanceDto
{
    public Guid PaymentTransactionId { get; set; }
    public string ProviderCode { get; set; } = default!;
    public string Currency { get; set; } = default!;
    public decimal CollectedAmount { get; set; }
    public decimal RefundedAmount { get; set; }

    /// <summary>**Không** trừ các lần hoàn chưa rõ kết quả: chúng do `eCommerce:Payment:0011` chặn.</summary>
    public decimal RefundableAmount => Math.Max(0m, CollectedAmount - RefundedAmount);
}

public class ManualRefundRequest
{
    public Guid PaymentTransactionId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = default!;

    /// <summary>Bên gọi ghép sẵn, gồm số chứng từ.</summary>
    public string Reason { get; set; } = default!;

    public string PerformedBy { get; set; } = default!;

    /// <summary>Chỉ vào log; `PayRefunds` không có cột này.</summary>
    public string CorrelationId { get; set; } = string.Empty;
}

public enum PaymentRefundOutcomeStatus
{
    Succeeded,
    Failed,
    Unknown
}

public class PaymentRefundOutcomeDto
{
    public Guid PaymentRefundId { get; set; }
    public PaymentRefundOutcomeStatus Status { get; set; }
    public string? ProviderRefundId { get; set; }
    public string? FailureCode { get; set; }
}
