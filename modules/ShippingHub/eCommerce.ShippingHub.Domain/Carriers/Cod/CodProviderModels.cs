namespace eCommerce.ShippingHub.Carriers.Cod;

/// <summary>Kết quả hãng trả cho một lời gọi COD (<c>shp-003</c> §6.1) — tách "hãng từ chối" khỏi "không biết". Không lưu DB.</summary>
public enum CodProviderOutcome
{
    /// <summary>Hãng báo thành công — CHƯA đủ để kết luận, phải đọc lại (BR-10).</summary>
    Success = 0,
    OtpInvalid = 1,

    // 2–5: hãng từ chối dứt khoát ⇒ Failed, không thử lại.
    PermissionDenied = 2,
    StatusNotAllowed = 3,
    AmountInvalid = 4,
    NotFound = 5,

    /// <summary>Timeout / 5xx / không đọc được phản hồi ⇒ không biết hãng đã áp chưa, chờ đối soát.</summary>
    Unknown = 6,
    QuotaExceeded = 7
}

/// <summary>Nội dung một lần đổi COD gửi hãng. Không mang OTP (OTP là tham số riêng, chỉ sống trong lời gọi — BR-04).</summary>
public sealed record CodChangeRequest
{
    public string ProviderTrackingCode { get; }

    /// <summary>Số COD mới, đồng nguyên (đã qua <see cref="ShippingMoney.ToVndMinorUnits"/>); <c>0</c> = bỏ thu hộ.</summary>
    public long NewCodAmountMinorUnits { get; }

    public string Currency { get; }
    public string? CorrelationId { get; }

    public CodChangeRequest(string providerTrackingCode, long newCodAmountMinorUnits, string currency, string? correlationId = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(newCodAmountMinorUnits);

        ProviderTrackingCode = ShippingHubGuard.Required(providerTrackingCode, nameof(providerTrackingCode), ShippingHubConsts.ProviderTrackingCodeMaxLength);
        NewCodAmountMinorUnits = newCodAmountMinorUnits;
        Currency = ShippingHubGuard.CurrencyCode(currency, nameof(currency));
        CorrelationId = ShippingHubGuard.Optional(correlationId, nameof(correlationId), ShippingHubConsts.CorrelationIdMaxLength);
    }
}

/// <summary>
/// Kết quả bước xin OTP. <see cref="CodProviderOutcome.Success"/> mà <see cref="OtpSent"/> là <c>false</c> là tình huống có thật (bên gọi ra <c>0307</c>);
/// <see cref="OtpSent"/> chỉ <c>true</c> khi <c>Success</c>. <see cref="FailureMessage"/> ĐÃ CHE.
/// </summary>
public sealed record CodProviderOtpRequestResult
{
    public CodProviderOutcome Outcome { get; }
    public bool OtpSent { get; }

    /// <summary>Mã tham chiếu yêu cầu của hãng — KHÔNG phải OTP.</summary>
    public string? ProviderRequestRef { get; }

    public string? FailureMessage { get; }

    public CodProviderOtpRequestResult(CodProviderOutcome outcome, bool otpSent, string? providerRequestRef = null, string? failureMessage = null)
    {
        ShippingHubGuard.DefinedEnum(outcome, nameof(outcome));
        if (outcome == CodProviderOutcome.OtpInvalid)
            throw new ArgumentException("Bước xin OTP chưa có OTP nào để sai.", nameof(outcome));
        if (otpSent && outcome != CodProviderOutcome.Success)
            throw new ArgumentException("OtpSent = true chỉ đi với Success.", nameof(otpSent));

        Outcome = outcome;
        OtpSent = otpSent;
        ProviderRequestRef = ShippingHubGuard.Optional(providerRequestRef, nameof(providerRequestRef), ShippingHubConsts.ProviderRequestRefMaxLength);
        FailureMessage = failureMessage;
    }
}

/// <summary>Kết quả lời gọi đổi COD. <see cref="FailureMessage"/> ĐÃ CHE và không chứa OTP.</summary>
public sealed record CodProviderChangeResult
{
    public CodProviderOutcome Outcome { get; }
    public string? FailureMessage { get; }

    public CodProviderChangeResult(CodProviderOutcome outcome, string? failureMessage = null)
    {
        Outcome = ShippingHubGuard.DefinedEnum(outcome, nameof(outcome));
        FailureMessage = failureMessage;
    }
}

/// <summary>COD hãng đang giữ. Không đọc được ⇒ <see cref="Unreadable"/> (cả hai trường <c>null</c>); có số ⇒ bắt buộc loại tiền do hãng báo, không mượn của ta (khuôn <c>D-544</c> Q5).</summary>
public sealed record CodProviderSnapshot
{
    public long? CodAmountMinorUnits { get; }
    public string? Currency { get; }

    private CodProviderSnapshot(long? codAmountMinorUnits, string? currency)
    {
        CodAmountMinorUnits = codAmountMinorUnits;
        Currency = currency;
    }

    public static CodProviderSnapshot Unreadable { get; } = new(null, null);

    public static CodProviderSnapshot Read(long codAmountMinorUnits, string currency)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(codAmountMinorUnits);
        return new CodProviderSnapshot(codAmountMinorUnits, ShippingHubGuard.CurrencyCode(currency, nameof(currency)));
    }
}
