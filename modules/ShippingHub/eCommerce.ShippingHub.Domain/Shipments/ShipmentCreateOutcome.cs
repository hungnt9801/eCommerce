using eCommerce.ShippingHub.Carriers;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// Kết cục MỘT lần gọi hãng tạo vận đơn — đầu ra của <see cref="ShipmentFailureMapper.Map"/>, nguồn cho attempt, ETO và lỗi ném SAU commit Pha 3.
/// </summary>
/// <param name="Result">Kết cục ghi vào <c>ShpShipmentCreateAttempts.Result</c>. <c>Created</c>/<c>DuplicateIgnored</c> ⇒ Pha 3 đặt <c>Shipment</c> = <c>Created</c>; <c>Rejected</c>/<c>TransientFailure</c> ⇒ <c>SubmitFailed</c>.</param>
/// <param name="FailureCode"><c>null</c> khi thành công; ngược lại mã <c>eCommerce:Shipping:…</c> (nguyên văn adapter, hoặc <c>0103</c>).</param>
/// <param name="EtoKind"><c>FailureKind</c> của <c>ShipmentCreationFailedEto</c>: <c>None</c> khi thành công; ca "thành công thiếu mã/phí" mang <c>Transient</c> (không <c>None</c> của adapter).</param>
/// <param name="ProviderTrackingCode">Mã hãng GIỮ ở mọi nhánh có mã hợp lệ (<c>D-517</c> (1)); <c>null</c> khi "không mã" (rỗng/khoảng trắng/&gt; 64 — không cắt).</param>
/// <param name="Fee">Phí hãng báo — CHỈ có khi thành công (<c>Created</c>/<c>DuplicateIgnored</c>).</param>
/// <param name="FeeCurrency">Tiền tệ ISO-4217 — CHỈ có khi thành công.</param>
public sealed record ShipmentCreateOutcome(
    ShipmentAttemptResult Result,
    string? FailureCode,
    CarrierFailureKind EtoKind,
    string? ProviderTrackingCode,
    decimal? Fee,
    string? FeeCurrency)
{
    /// <summary><c>true</c> ⇒ Pha 3 đặt <c>Shipment</c> = <c>Created</c> (kết cục <c>Created</c> hoặc <c>DuplicateIgnored</c>).</summary>
    public bool LaThanhCong => Result is ShipmentAttemptResult.Created or ShipmentAttemptResult.DuplicateIgnored;
}
