namespace eCommerce.Loyalty;

// 🔒 Enum lưu DB dạng `int` — CHỈ THÊM Ở CUỐI dải, không đổi giá trị đã dùng (B2, `D-17`). SRS §5.2.

/// <summary>Trạng thái tài khoản điểm (SRS §3 bảng guard tài khoản).</summary>
public enum LoyaltyAccountStatus
{
    Active = 0,
    Suspended = 1,
    Closed = 2
}

/// <summary>
/// Loại bút toán nhật ký điểm. **Không** có `AdjustDebt`/`DebtSettle` (`D-45` ④, `Q9`).
/// </summary>
public enum LoyaltyLedgerEntryType
{
    Earn = 0,
    Redeem = 1,
    VoidRedeem = 2,
    Reversal = 3,
    Expire = 4,
    Adjust = 5
}

/// <summary>Trạng thái lô tiêu điểm. **Không** có `DebtAdjusted`; `Expired` là trạng thái **bị cấm** (SRS §3).</summary>
public enum LoyaltyRedemptionStatus
{
    Pending = 0,
    Applied = 1,
    Rejected = 2,
    Voided = 3
}

/// <summary>Trạng thái yêu cầu điều chỉnh điểm (`D-114` P1). Chỉ `Applied` ghi đúng một bút toán `Adjust`.</summary>
public enum LoyaltyAdjustmentStatus
{
    PendingApproval = 0,
    Approved = 1,
    Rejected = 2,
    Applied = 3,
    Cancelled = 4
}
