using System.Globalization;

namespace eCommerce.Loyalty;

/// <summary>
/// Hằng của module (`LOY-001` §5.2/§6.2, `LOY-001-arch` §4/§6.2). Cột DB dùng các độ dài này.
/// </summary>
public static class LoyaltyConsts
{
    /// <summary>Tiền tố bảng `Loy*` (SRS §5.2).</summary>
    public const string DbTablePrefix = "Loy";

    public const int RuleNameToiDa = 128;
    public const int ReferenceTypeToiDa = 64;
    public const int ReferenceIdToiDa = 128;
    public const int NoteToiDa = 512;
    public const int IdempotencyKeyToiDa = 256;
    public const int ReasonToiDa = 512;
    public const int TicketIdToiDa = 64;

    /// <summary>Số chữ số thập phân của điểm — `numeric(18,2)` (`D2`).</summary>
    public const int PointScale = 2;

    /// <summary>`ReferenceType` của bút toán nhật ký. `ReferenceType + ReferenceId + EntryType` là unique (BR-008 lớp 2).</summary>
    public static class ReferenceTypes
    {
        public const string Order = "Order";
        public const string RetailBill = "RetailBill";
        /// <summary>Phiếu trả (`D-167`): `ReferenceId = returnId`, `EntryType = Reversal`.</summary>
        public const string Return = "Return";
        public const string Redemption = "Redemption";
        public const string Adjustment = "Adjustment";
        public const string Expiry = "Expiry";
    }

    /// <summary>
    /// **KHOÁ PHÂN TÁN CỦA ĐIỂM THƯỞNG** (`LOY-001-arch` §6.2) — một chỗ duy nhất, một khuôn
    /// `loyalty:&lt;loại&gt;:{t}:…` (`{t}` = `TenantId` hoặc `"host"`, `{kỳ}` = `yyyy-MM-dd`).
    ///
    /// 🚨 **CẤM tự thêm tiền tố `ecommerce:`** — `AbpDistributedLockOptions.KeyPrefix` đã thêm (bài học C11/C13).
    /// Mọi đường **giảm lô** (tiêu, void, reversal, expire, adjust −) giữ **cùng** khoá <see cref="Redeem"/>;
    /// `Earn` (chỉ chèn lô mới) không khoá.
    /// </summary>
    public static class LockKeys
    {
        /// <summary>TTL 15 s / chờ 10 s — bận ⇒ `0005`.</summary>
        public static string Redeem(Guid? tenantId, Guid customerId)
            => $"loyalty:redeem:{Host(tenantId)}:{customerId}";

        /// <summary>TTL 30 s / chờ 10 s — bận ⇒ `0005`.</summary>
        public static string Account(Guid? tenantId, Guid customerId)
            => $"loyalty:account:{Host(tenantId)}:{customerId}";

        /// <summary>TTL 30 s / chờ 10 s — bận ⇒ `0005`.</summary>
        public static string Void(Guid? tenantId, Guid customerId, Guid redemptionId)
            => $"loyalty:void:{Host(tenantId)}:{customerId}:{redemptionId}";

        /// <summary>TTL 30 s / chờ 10 s — bận ⇒ `0005`.</summary>
        public static string Reverse(Guid? tenantId, Guid customerId, Guid documentId, Guid returnId)
            => $"loyalty:reverse:{Host(tenantId)}:{customerId}:{documentId}:{returnId}";

        /// <summary>TTL 300 s / chờ 5 s — bận ⇒ `SkipIfBusy`.</summary>
        public static string ExpireJob(Guid? tenantId, DateOnly period)
            => $"loyalty:expire-job:{Host(tenantId)}:{Period(period)}";

        /// <summary>TTL 300 s / chờ 5 s — bận ⇒ `SkipIfBusy`.</summary>
        public static string OrphanReconcile(Guid? tenantId, DateOnly period)
            => $"loyalty:orphan-reconcile:{Host(tenantId)}:{Period(period)}";

        /// <summary>Thời gian giữ/chờ (giây) theo bảng arch §6.2 — dùng ở cổng khi lấy khoá.</summary>
        public static class Timings
        {
            public static readonly TimeSpan RedeemTtl = TimeSpan.FromSeconds(15);
            public static readonly TimeSpan RedeemWait = TimeSpan.FromSeconds(10);
            public static readonly TimeSpan DefaultTtl = TimeSpan.FromSeconds(30);
            public static readonly TimeSpan DefaultWait = TimeSpan.FromSeconds(10);
            public static readonly TimeSpan JobTtl = TimeSpan.FromSeconds(300);
            public static readonly TimeSpan JobWait = TimeSpan.FromSeconds(5);
        }

        /// <summary>Host dùng `"host"` — KHÔNG nối `null` thành chuỗi rỗng gây va khoá giữa host và tenant.</summary>
        private static string Host(Guid? tenantId) => tenantId?.ToString() ?? "host";

        private static string Period(DateOnly period) => period.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
