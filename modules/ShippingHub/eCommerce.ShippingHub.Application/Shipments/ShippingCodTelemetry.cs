using eCommerce.Kernel.Observability;
using eCommerce.ShippingHub.Carriers.Cod;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// Điểm phát metric đổi COD (<c>shp-003</c> §13); gọi SAU khi trạng thái đã commit. Tập nhãn đóng, nằm trọn trong lớp này; CẤM mã vận đơn/yêu cầu/OTP làm nhãn (BR-20).
/// Lỗi của lớp metric không được làm hỏng nghiệp vụ: lúc này hãng đã nhận lệnh và kết quả đã ghi.
/// </summary>
public static class ShippingCodTelemetry
{
    public const string ResultOtpSent = "otp_sent";
    public const string ResultNoOtp = "no_otp";
    public const string ResultPendingApproval = "pending_approval";

    public const string ReasonOtpInvalid = "otp_invalid";
    public const string ReasonOtpExpired = "otp_expired";
    public const string ReasonPermissionDenied = "permission_denied";
    public const string ReasonStatusNotAllowed = "status_not_allowed";
    public const string ReasonAmountInvalid = "amount_invalid";
    public const string ReasonNotFound = "not_found";
    public const string ReasonUnknown = "unknown";

    /// <summary>Một yêu cầu vừa ghi, đếm đúng một lần. <c>result</c> là nhánh xử lý của yêu cầu; gọi hãng thất bại sau đó đếm ở <see cref="Failed"/>, duyệt sau đó không đếm lại.</summary>
    public static void Requested(eCommerceMetrics? metrics, string provider, ShipmentCodAdjustment adjustment)
    {
        var result = adjustment.Status == CodAdjustmentStatus.PendingApproval ? ResultPendingApproval : adjustment.RequiresOtp ? ResultOtpSent : ResultNoOtp;
        Emit(() => metrics?.ShippingCodAdjustRequested.Add(1, Provider(provider), new KeyValuePair<string, object?>(eCommerceMetricTags.Result, result)));
    }

    public static void Confirmed(eCommerceMetrics? metrics, string provider)
        => Emit(() => metrics?.ShippingCodAdjustConfirmed.Add(1, Provider(provider)));

    /// <param name="metrics">Bộ metric; <c>null</c> ⇒ không phát.</param>
    /// <param name="provider">Mã hãng.</param>
    /// <param name="reason">Một trong các hằng <c>Reason*</c> của lớp này.</param>
    public static void Failed(eCommerceMetrics? metrics, string provider, string reason)
        => Emit(() => metrics?.ShippingCodAdjustFailed.Add(1, Provider(provider), new KeyValuePair<string, object?>(eCommerceMetricTags.Reason, reason)));

    public static void AmountMismatch(eCommerceMetrics? metrics, string provider)
        => Emit(() => metrics?.ShippingCodAmountMismatch.Add(1, Provider(provider)));

    /// <summary>Một dòng sổ vừa sang <c>Collected</c>; đơn vị đồng. Gọi ở MỌI nơi chuyển <c>Collected</c>, sau commit.</summary>
    public static void Collected(eCommerceMetrics? metrics, string provider, decimal amount)
        => Emit(() => metrics?.ShippingCodCollectedAmount.Add(ShippingMoney.ToVndMinorUnits(amount), Provider(provider)));

    /// <summary>Nhãn của kết quả hãng từ chối dứt khoát; mọi kết quả khác là chưa biết hãng đã áp chưa.</summary>
    public static string Reason(CodProviderOutcome outcome) => outcome switch
    {
        CodProviderOutcome.PermissionDenied => ReasonPermissionDenied,
        CodProviderOutcome.StatusNotAllowed => ReasonStatusNotAllowed,
        CodProviderOutcome.AmountInvalid => ReasonAmountInvalid,
        CodProviderOutcome.NotFound => ReasonNotFound,
        _ => ReasonUnknown,
    };

    private static KeyValuePair<string, object?> Provider(string provider) => new(eCommerceMetricTags.Provider, provider.ToLowerInvariant());

    private static void Emit(Action emit)
    {
        try
        {
            emit();
        }
        catch (Exception)
        {
            // Nuốt có chủ đích: metric là quan sát, không phải nguồn sự thật.
        }
    }
}
