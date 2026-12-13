using System.Text.RegularExpressions;
using eCommerce.ShippingHub.Carriers;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>MỘT</b> hàm thuần, <b>TOÀN PHẦN</b> (không NÉM với mọi tổ hợp adapter trả) ánh xạ <see cref="CarrierCreateShipmentResult"/> → <see cref="ShipmentCreateOutcome"/>
/// cho attempt, ETO và lỗi ném sau commit (<c>D-130</c>, BR-SHP-001-026, <c>SHP-001-arch</c> §3.5, SRS-delta S11/S16/S17, <c>D-517</c>).
/// Kiểm ĐỦ trường ở đây, TRƯỚC khi ghi Pha 3 — để Pha 3 không bao giờ vi phạm CHECK <c>CK_ShpShipments_PhiKhiCoTrangThaiHang</c> rồi kẹt <c>Submitting</c>.
/// <para>Thứ tự xét (đúng thứ tự này): <b>(1)</b> <c>AlreadyExisted</c> (xét TRƯỚC <c>Success</c>/<c>FailureKind</c>; <c>Success = false</c> vẫn theo nhánh này — S17),
/// <b>(2)</b> <c>Success</c>, <b>(3)</b> thất bại theo <c>FailureKind</c>.</para>
/// <list type="bullet">
/// <item>(1)/(2) đủ mã hợp lệ + phí ≥ 0 + tiền tệ <c>^[A-Z]{3}$</c> ⇒ <c>DuplicateIgnored</c> (nếu <c>AlreadyExisted</c>) hoặc <c>Created</c>; có <c>Fee</c>/<c>FeeCurrency</c>.</item>
/// <item>(1)/(2) thiếu/sai bất kỳ ⇒ <c>TransientFailure</c> + <c>0103</c> + <c>EtoKind = Transient</c> (hãng CÓ THỂ đã tạo ⇒ KHÔNG <c>Rejected</c>); mã hợp lệ vẫn giữ ở outcome, mã "không mã" ⇒ <c>null</c>.</item>
/// <item>(3) <c>Business</c>/<c>Configuration</c> ⇒ <c>Rejected</c>, <c>EtoKind</c> nguyên văn; <c>Transient</c> ⇒ <c>TransientFailure</c>; <c>None</c>/giá trị lạ (adapter lỗi lập trình) ⇒ <c>TransientFailure</c> + <c>Transient</c> (fail-closed: không chứng minh được hãng chưa tạo).
/// <c>FailureCode</c> rỗng/không phải mã module ⇒ <c>0103</c>.</item>
/// <item><c>result = null</c> ⇒ <c>TransientFailure</c> + <c>0103</c> (không NÉM — tránh kẹt <c>Submitting</c>).</item>
/// </list>
/// Hàm KHÔNG ghi log và KHÔNG cắt mã: bên gọi tự log <c>Error</c> CHỈ ĐỘ DÀI khi <see cref="IsUsableTrackingCode"/> sai (CẤM log nội dung mã/PII).
/// </summary>
public static class ShipmentFailureMapper
{
    /// <summary>Mã lỗi của module: <c>eCommerce:Shipping:</c> + đúng 4 chữ số (dải <c>01xx</c>…<c>04xx</c> — mỗi SRS khai hằng khi tới lượt).</summary>
    private static readonly Regex ModuleErrorCodeRegex = new("^eCommerce:Shipping:[0-9]{4}\\z", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>Mã hãng "dùng được": khác null/rỗng/khoảng trắng VÀ ≤ 64 ký tự (vượt <c>varchar(64)</c> ⇒ "không mã", CẤM cắt — <c>D-517</c> (1)).</summary>
    public static bool IsUsableTrackingCode(string? providerTrackingCode)
        => !string.IsNullOrWhiteSpace(providerTrackingCode)
           && providerTrackingCode.Length <= ShippingHubConsts.ProviderTrackingCodeMaxLength;

    /// <summary>Mã lỗi thuộc dải mã của module ShippingHub (<c>eCommerce:Shipping:NNNN</c>) — adapter được phép trả mã riêng của hãng (vd <c>04xx</c>), mã lạ ⇒ <c>0103</c>.</summary>
    public static bool IsModuleErrorCode(string? failureCode)
        => failureCode is not null
           && failureCode.Length <= ShippingHubConsts.FailureCodeMaxLength
           && ModuleErrorCodeRegex.IsMatch(failureCode);

    public static ShipmentCreateOutcome Map(CarrierCreateShipmentResult? result)
    {
        if (result is null)
            return KhongRoKetQua(null);

        var tracking = IsUsableTrackingCode(result.ProviderTrackingCode) ? result.ProviderTrackingCode : null;

        // (1) AlreadyExisted xét TRƯỚC Success/FailureKind (S17); (2) Success.
        if (result.AlreadyExisted || result.Success)
        {
            var phiHopLe = result.ActualShippingFee is >= 0m && ShippingHubGuard.IsCurrencyCode(result.CurrencyCode);
            if (tracking is not null && phiHopLe)
            {
                return new ShipmentCreateOutcome(
                    result.AlreadyExisted ? ShipmentAttemptResult.DuplicateIgnored : ShipmentAttemptResult.Created,
                    FailureCode: null,
                    EtoKind: CarrierFailureKind.None,
                    ProviderTrackingCode: tracking,
                    Fee: result.ActualShippingFee,
                    FeeCurrency: result.CurrencyCode);
            }

            // S11/S17 nhánh (b): thiếu/sai mã, phí hoặc tiền tệ ⇒ KHÔNG BAO GIỜ Created thiếu phí.
            return KhongRoKetQua(tracking);
        }

        // (3) Thất bại.
        var failureCode = IsModuleErrorCode(result.FailureCode) ? result.FailureCode : ShippingHubErrorCodes.CarrierRejected;
        return result.FailureKind switch
        {
            CarrierFailureKind.Business or CarrierFailureKind.Configuration => new ShipmentCreateOutcome(
                ShipmentAttemptResult.Rejected, failureCode, result.FailureKind, tracking, null, null),
            _ => new ShipmentCreateOutcome(
                ShipmentAttemptResult.TransientFailure, failureCode, CarrierFailureKind.Transient, tracking, null, null),
        };
    }

    /// <summary>Hãng có thể đã tạo vận đơn mà ta không ghi nhận đủ ⇒ <c>TransientFailure</c> + <c>0103</c> (không bao giờ <c>Rejected</c> — <c>D-109</c> (4)).</summary>
    private static ShipmentCreateOutcome KhongRoKetQua(string? tracking)
        => new(
            ShipmentAttemptResult.TransientFailure,
            ShippingHubErrorCodes.CarrierRejected,
            CarrierFailureKind.Transient,
            tracking,
            null,
            null);
}
