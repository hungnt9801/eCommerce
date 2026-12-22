using Microsoft.Extensions.Logging;
using Volo.Abp;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// Máy trạng thái <b>yêu cầu đổi COD</b> (<c>shp-003</c> §3.1/§3.2) — MỘT nguồn cạnh; chuyển sai ⇒ NÉM, không trả <c>false</c> im lặng (BR-13).
/// <list type="bullet">
/// <item>duyệt/từ chối (đích <c>Requested</c>/<c>Rejected</c>) khi không ở <c>PendingApproval</c> ⇒ <c>0305</c>;</item>
/// <item>xác thực OTP trên <c>OtpExpired</c> ⇒ <c>0303</c> (<see cref="EnsureCanVerify"/>);</item>
/// <item>mọi chuyển sai còn lại ⇒ <c>0302</c>; rời <c>Confirmed</c> ghi log mức <c>Error</c> (#14).</item>
/// </list>
/// Tập "chưa hấp thụ" của partial UNIQUE <c>…_Open</c> (BR-22) <b>suy ra</b> từ danh sách cạnh này, không gõ tay nơi thứ hai.
/// Cạnh INSERT (<c>[*] → Requested/PendingApproval</c>) do hàm khởi tạo <see cref="ShipmentCodAdjustment"/> giữ.
/// </summary>
public static class CodAdjustmentStateMachine
{
    private static readonly (CodAdjustmentStatus From, CodAdjustmentStatus To)[] Edges =
    [
        (CodAdjustmentStatus.PendingApproval, CodAdjustmentStatus.Requested), // #2
        (CodAdjustmentStatus.PendingApproval, CodAdjustmentStatus.Rejected),  // #3
        (CodAdjustmentStatus.Requested, CodAdjustmentStatus.OtpSent),         // #4
        (CodAdjustmentStatus.Requested, CodAdjustmentStatus.Confirmed),       // #5 — hãng không cần OTP
        (CodAdjustmentStatus.OtpSent, CodAdjustmentStatus.Confirmed),         // #6
        (CodAdjustmentStatus.OtpSent, CodAdjustmentStatus.OtpFailed),         // #7
        (CodAdjustmentStatus.OtpFailed, CodAdjustmentStatus.OtpSent),         // #8
        (CodAdjustmentStatus.OtpSent, CodAdjustmentStatus.OtpExpired),        // #9
        (CodAdjustmentStatus.OtpFailed, CodAdjustmentStatus.OtpExpired),      // #9 (a)
        (CodAdjustmentStatus.Requested, CodAdjustmentStatus.Unknown),         // #10, #11
        (CodAdjustmentStatus.OtpSent, CodAdjustmentStatus.Unknown),           // #10, #11
        (CodAdjustmentStatus.Unknown, CodAdjustmentStatus.Confirmed),         // #12
        (CodAdjustmentStatus.Unknown, CodAdjustmentStatus.Failed),            // #13, #18
        (CodAdjustmentStatus.Requested, CodAdjustmentStatus.Failed),          // #19
        (CodAdjustmentStatus.OtpSent, CodAdjustmentStatus.Failed),            // #19
    ];

    /// <summary>Các cạnh hợp lệ (chỉ đọc — test bảng 9 × 9 đối chiếu với bảng SRS viết tay).</summary>
    public static IReadOnlyList<(CodAdjustmentStatus From, CodAdjustmentStatus To)> AllowedEdges => Edges;

    /// <summary>Trạng thái <b>chưa hấp thụ</b> (còn cạnh đi ra), xếp theo số enum — nguồn của bộ lọc partial UNIQUE <c>…_Open</c>.</summary>
    public static IReadOnlyList<CodAdjustmentStatus> OpenStatuses { get; } = [.. Edges.Select(e => e.From).Distinct().Order()];

    public static bool IsAbsorbing(CodAdjustmentStatus status) => !OpenStatuses.Contains(status);

    /// <summary>Cạnh có trong bảng không (thuần, KHÔNG ném); chuyển thật phải đi qua <see cref="EnsureAllowed"/>.</summary>
    public static bool IsAllowed(CodAdjustmentStatus from, CodAdjustmentStatus to) => Edges.Contains((from, to));

    /// <exception cref="BusinessException"><c>0305</c> khi duyệt/từ chối sai trạng thái; <c>0302</c> cho mọi chuyển sai khác.</exception>
    public static void EnsureAllowed(CodAdjustmentStatus from, CodAdjustmentStatus to)
    {
        if (!IsAllowed(from, to))
            throw Invalid(from, to);
    }

    /// <summary>Điều kiện trạng thái để nhập OTP: chỉ <c>OtpSent</c>/<c>OtpFailed</c>.</summary>
    /// <exception cref="BusinessException"><c>0303</c> khi <c>OtpExpired</c> (ngoại lệ có chủ ý của #15); <c>0302</c> ở trạng thái khác.</exception>
    public static void EnsureCanVerify(CodAdjustmentStatus from)
    {
        if (from is CodAdjustmentStatus.OtpSent or CodAdjustmentStatus.OtpFailed)
            return;
        if (from == CodAdjustmentStatus.OtpExpired)
            throw new BusinessException(ShippingHubErrorCodes.CodOtpInvalidOrExpired).WithData("from", from.ToString());

        throw Invalid(from, CodAdjustmentStatus.Confirmed);
    }

    /// <summary>Lỗi "chuyển sai" — dùng chung cho cạnh sai và cho guard phụ của entity.</summary>
    internal static BusinessException Invalid(CodAdjustmentStatus from, CodAdjustmentStatus to)
    {
        var code = to is CodAdjustmentStatus.Requested or CodAdjustmentStatus.Rejected
            ? ShippingHubErrorCodes.CodAdjustNotPendingApproval
            : ShippingHubErrorCodes.CodChangeNotPermitted;
        var ex = new BusinessException(code, logLevel: from == CodAdjustmentStatus.Confirmed ? LogLevel.Error : LogLevel.Warning);
        ex.WithData("from", from.ToString()).WithData("to", to.ToString());
        return ex;
    }
}
