namespace eCommerce.Loyalty;

/// <summary>
/// **MÃ LỖI CỦA MIỀN ĐIỂM THƯỞNG** (`LOY-001` §6.2, dải `eCommerce:Loyalty:0001…0017`).
///
/// 📌 Module **tự sở hữu** hằng số (mẫu `PromotionErrorCodes`): KHÔNG thêm vào `eCommerceConsts.ErrorCodes`.
/// Map HTTP ở khối map của Host (lát `W31-2c`) — mã không map ⇒ ABP trả `403` bị hiểu thành "không có quyền".
///
/// 🚫 `0007` là **mã giữ chỗ — KHÔNG phát** (đảo điểm kẹp `0`, không nợ điểm, `D-45` ④) nên **không có hằng**
/// (`TC` kiến trúc ở lát sau khẳng định không có giá trị `…:0007` trong code).
/// 🚫 Mã trùng khoá idempotency khác payload là `eCommerce:Messaging:0001` lấy từ `IdempotencyOutcome.ErrorCode`
/// — **không** định nghĩa lại ở đây (arch §3.6, `D-493` (2)(a)); riêng nhánh lỗi **ngoài** guard (adjust trùng ticket khác nội dung) lấy từ
/// `LoyaltyConsts.MaXungDotPayloadMessaging` (`D-504`).
/// </summary>
public static class LoyaltyErrorCodes
{
    /// <summary>Số điểm yêu cầu &gt; số dư khả dụng (Σ lô chưa hết hạn). HTTP `409`.</summary>
    public const string InsufficientPoints = "eCommerce:Loyalty:0001";

    /// <summary>Không có `LoyaltyProgramRule` hiệu lực tại thời điểm cần. HTTP `500` (fail-closed).</summary>
    public const string NoEffectiveRule = "eCommerce:Loyalty:0002";

    /// <summary>Số điểm `&lt;= 0` hoặc vượt `MaxRedeemPercentOfOrder`. HTTP `400`.</summary>
    public const string InvalidRedeemAmount = "eCommerce:Loyalty:0003";

    /// <summary>Không có tài khoản điểm cho khách. HTTP `404`.</summary>
    public const string AccountNotFound = "eCommerce:Loyalty:0004";

    /// <summary>Không giành được khoá / `UPDATE` 0 dòng (optimistic concurrency). HTTP `409`.</summary>
    public const string ConcurrencyConflict = "eCommerce:Loyalty:0005";

    /// <summary>Thiếu header `Idempotency-Key`. HTTP `400`.</summary>
    public const string MissingIdempotencyKey = "eCommerce:Loyalty:0006";

    /// <summary>Thiếu `CustomerId`/`OrderId`/`returnId`/lý do — chỉ log/metric (không lộ HTTP).</summary>
    public const string MissingReference = "eCommerce:Loyalty:0008";

    /// <summary>Tài khoản `Suspended`/`Closed` nhưng có thao tác cộng/tiêu. HTTP `409`.</summary>
    public const string AccountNotActive = "eCommerce:Loyalty:0009";

    /// <summary>Chuyển trạng thái `LoyaltyRedemption` sai. HTTP `409`.</summary>
    public const string InvalidRedemptionTransition = "eCommerce:Loyalty:0010";

    /// <summary>Chuyển trạng thái `LoyaltyAccount` sai. HTTP `409`.</summary>
    public const string InvalidAccountTransition = "eCommerce:Loyalty:0011";

    /// <summary>Đóng tài khoản khi còn điểm chưa dùng (hoặc còn yêu cầu điều chỉnh chờ). HTTP `409`.</summary>
    public const string AccountHasUnusedPoints = "eCommerce:Loyalty:0012";

    /// <summary>Dấu `AmountDelta` sai với `EntryType` — lỗi lập trình (không lộ HTTP).</summary>
    public const string InvalidLedgerSign = "eCommerce:Loyalty:0013";

    /// <summary>`BalanceAfter` không khớp `Customer.Points` đọc lại — lỗi lập trình nghiêm trọng (không lộ HTTP).</summary>
    public const string BalanceMismatch = "eCommerce:Loyalty:0014";

    /// <summary>Trả hàng vi phạm `T &lt; 0` ∨ `V &lt; V_trước` ∨ `V &gt; T` (`BR-021`, `D-165`). HTTP `409`.</summary>
    public const string InvalidReturnParameters = "eCommerce:Loyalty:0015";

    /// <summary>Chuyển trạng thái `LoyaltyAdjustmentRequest` sai. HTTP `409`.</summary>
    public const string InvalidAdjustmentTransition = "eCommerce:Loyalty:0016";

    /// <summary>Điều chỉnh điểm thiếu `reason` hoặc `ticketId` (fail-closed). HTTP `400`.</summary>
    public const string AdjustmentMissingReason = "eCommerce:Loyalty:0017";

    /// <summary>Mọi mã **được phát** (không gồm `0007`) — dùng cho test bất biến.</summary>
    public static readonly IReadOnlyList<string> All = new[]
    {
        InsufficientPoints, NoEffectiveRule, InvalidRedeemAmount, AccountNotFound, ConcurrencyConflict,
        MissingIdempotencyKey, MissingReference, AccountNotActive, InvalidRedemptionTransition,
        InvalidAccountTransition, AccountHasUnusedPoints, InvalidLedgerSign, BalanceMismatch,
        InvalidReturnParameters, InvalidAdjustmentTransition, AdjustmentMissingReason
    };
}
