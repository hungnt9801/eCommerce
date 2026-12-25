using eCommerce.PaymentHub.Payments;

namespace eCommerce.IntegrationTests;

/// <summary>Kịch bản cho lệnh hoàn tiền: cổng giả chỉ thay **một** việc là `RefundAsync`.</summary>
public sealed class KichBanCongHoan
{
    private int _soLanHoan;

    public Func<Task<RefundResult>>? KhiHoan { get; set; }

    /// <summary>Số lệnh hoàn đã tới cổng.</summary>
    public int SoLanHoan => _soLanHoan;

    public void Dat(Func<Task<RefundResult>>? khiHoan)
    {
        _soLanHoan = 0;
        KhiHoan = khiHoan;
    }

    public void Dem() => Interlocked.Increment(ref _soLanHoan);
}

/// <summary>Bọc cổng thật của Host; mọi việc khác đi thẳng xuống cổng thật.</summary>
internal sealed class CongHoanCoKichBan(KichBanCongHoan kichBan, VnPayPaymentProvider that) : IPaymentProvider
{
    public string ProviderCode => that.ProviderCode;

    public bool SupportsRedirectCheckout => that.SupportsRedirectCheckout;

    public Task<CreatePaymentResult> CreatePaymentAsync(CreatePaymentRequest request, CancellationToken cancellationToken = default)
        => that.CreatePaymentAsync(request, cancellationToken);

    public Task<WebhookVerificationResult> VerifyWebhookAsync(
        string rawBody, IDictionary<string, string> headers, CancellationToken cancellationToken = default)
        => that.VerifyWebhookAsync(rawBody, headers, cancellationToken);

    public Task<RefundResult> RefundAsync(
        string merchantReference, decimal amount, string reason, string? providerTransactionId = null,
        CancellationToken cancellationToken = default)
    {
        if (kichBan.KhiHoan is not { } khiHoan)
        {
            return that.RefundAsync(merchantReference, amount, reason, providerTransactionId, cancellationToken);
        }

        kichBan.Dem();
        return khiHoan();
    }

    public Task<PaymentTransactionStatus> QueryStatusAsync(string merchantReference, CancellationToken cancellationToken = default)
        => that.QueryStatusAsync(merchantReference, cancellationToken);

    public Task<PaymentStatusQueryResult> QueryStatusDetailAsync(string merchantReference, CancellationToken cancellationToken = default)
        => ((IPaymentProvider)that).QueryStatusDetailAsync(merchantReference, cancellationToken);
}
