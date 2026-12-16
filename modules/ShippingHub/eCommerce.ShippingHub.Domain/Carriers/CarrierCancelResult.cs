namespace eCommerce.ShippingHub.Carriers;

/// <summary>
/// Kết quả HUỶ vận đơn (<c>D-129</c>) — <b>nguyên văn</b> <c>SHP-001</c> §6.1. <c>Success</c> chỉ <c>true</c> khi HÃNG xác nhận huỷ (chưa xác nhận ⇒ <c>Shipment</c> giữ <c>Created</c>, §7.3).
/// Bất biến ở ctor (dựng sai ⇒ NÉM): <c>Success = true</c> ⇒ <c>FailureKind = None</c> ∧ <c>FailureCode = null</c>;
/// <c>Success = false</c> ⇒ <c>FailureKind ≠ None</c> ∧ <c>FailureCode</c> khác rỗng. <c>FailureMessage</c> ĐÃ CHE.
/// </summary>
public sealed record CarrierCancelResult
{
    public bool Success { get; }
    public string? FailureCode { get; }
    public CarrierFailureKind FailureKind { get; }
    public string? FailureMessage { get; }

    public CarrierCancelResult(bool success, string? failureCode, CarrierFailureKind failureKind, string? failureMessage)
    {
        ShippingHubGuard.DefinedEnum(failureKind, nameof(failureKind));
        if (success)
        {
            if (failureKind != CarrierFailureKind.None || failureCode is not null)
                throw new ArgumentException("Success = true ⇒ FailureKind = None và FailureCode = null (D-129).", nameof(success));
        }
        else
        {
            if (failureKind == CarrierFailureKind.None)
                throw new ArgumentException("Success = false ⇒ FailureKind ≠ None (D-129).", nameof(failureKind));
            if (string.IsNullOrWhiteSpace(failureCode))
                throw new ArgumentException("Success = false ⇒ FailureCode khác rỗng (D-129).", nameof(failureCode));
        }

        Success = success;
        FailureCode = failureCode;
        FailureKind = failureKind;
        FailureMessage = failureMessage;
    }

    public static CarrierCancelResult Ok() => new(true, null, CarrierFailureKind.None, null);

    public static CarrierCancelResult Failure(CarrierFailureKind kind, string failureCode, string? failureMessage)
        => new(false, failureCode, kind, failureMessage);
}
