using Volo.Abp;

namespace eCommerce.PaymentHub;

/// <summary>
/// Cổng hoàn tiền cho module `Sales` (`SAL-006-arch` §3.1). Không kiểm quyền: bên gọi đã kiểm. `GetRefundableAsync`,
/// `RecordManualAsync`, `PrepareAsync` chạy trong UoW của bên gọi, NÉM thì cả UoW phải rollback. `ExecuteAsync`, `QueryAsync` gọi ra
/// mạng nên phải đứng **ngoài** transaction và tự mở UoW riêng.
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

    /// <summary>
    /// Bước 1 của hoàn **qua cổng**: thêm dòng `PayRefunds` `ChoXacNhan` và trả `PaymentRefundId`. Không gọi cổng, không đổi số đã
    /// hoàn. NÉM cùng các mã của <see cref="RecordManualAsync"/>.
    /// </summary>
    Task<Guid> PrepareAsync(GatewayRefundRequest request);

    /// <summary>
    /// Bước 2: gửi lệnh hoàn tới cổng **một** lần, không thử lại, rồi ghi kết quả. Chỉ gọi **một** lần cho mỗi dòng, ngay sau khi UoW
    /// chứa <see cref="PrepareAsync"/> đã commit: dòng chưa gửi và dòng cổng đã nhận mà chưa trả lời trông như nhau, gọi lần hai có
    /// thể trả tiền hai lần. Từ lúc đã gửi lệnh thì không NÉM nữa; không chắc kết quả ⇒ `Unknown`.
    /// </summary>
    Task<PaymentRefundOutcomeDto> ExecuteAsync(Guid paymentRefundId);

    /// <summary>
    /// Kết quả của một lần hoàn, **không** gửi lệnh hoàn. Dòng đã có kết luận ⇒ trả ngay từ `PayRefunds`, 0 lời gọi cổng. Dòng chưa rõ
    /// ⇒ hỏi cổng, nhưng hôm nay luôn trả `Unknown`: chưa xác minh được cổng báo "đã trả tiền hoàn" bằng trường nào.
    /// </summary>
    Task<PaymentRefundOutcomeDto> QueryAsync(Guid paymentRefundId);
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

public abstract class PaymentRefundRequest
{
    public Guid PaymentTransactionId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = default!;

    /// <summary>Bên gọi ghép sẵn: hoàn tay gồm số chứng từ; qua cổng thì chuỗi này cũng là nội dung gửi cổng.</summary>
    public string Reason { get; set; } = default!;

    public string PerformedBy { get; set; } = default!;

    /// <summary>Chỉ vào log; `PayRefunds` không có cột này.</summary>
    public string CorrelationId { get; set; } = string.Empty;
}

public class ManualRefundRequest : PaymentRefundRequest;

public class GatewayRefundRequest : PaymentRefundRequest;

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
