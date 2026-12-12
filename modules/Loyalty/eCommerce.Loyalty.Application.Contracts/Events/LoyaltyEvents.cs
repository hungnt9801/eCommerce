using eCommerce.Kernel.Events;

namespace eCommerce.Loyalty.Events;

// ═══════════════════════════════════════════════════════════════════════════════════════════════════════
// ETO ĐIỂM THƯỞNG (`LOY-001` §7.1, `LOY-001-arch` §3.7, `W31-2c` lượt ③b).
//
// 📌 **LUẬT E1 — CẢ BỐN LÀ SỰ KIỆN *THÔNG BÁO*** (gắn `INotificationEvent`): hỏi *"mất sự kiện này có mất thông tin DB
// không có không?"* ⇒ **KHÔNG** — bút toán `LoyLedgerEntries` (append-only, CÙNG transaction) mới là nguồn. Vì vậy:
//   • 0 consumer hôm nay ⇒ KHÔNG fail-closed; lúc boot chỉ log **Warning** (độ phủ sự kiện đọc marker theo TÊN interface);
//   • 🚨 **KHÔNG BAO GIỜ dùng ETO để đổi số dư** (`D-45` ①, `D-168`) — số dư là `Customer.Points`, đổi qua cổng đồng bộ cùng UoW;
//   • mất ETO (lỗi publish) **không** được làm hỏng bút toán (bên phát nuốt lỗi + log `Warning`).
// 🔒 CẤM `double`/`float` ở trường điểm (BR-001): `decimal`. CẤM PII (tên/SĐT/email) — chỉ `CustomerId`.
// 🔑 `AggregateVersion` = **số bút toán của tài khoản** tại lúc phát (`XC-002` BR-014/D6: consumer gặp bản **cũ hơn** bản đã áp ⇒ bỏ qua có log).
// ═══════════════════════════════════════════════════════════════════════════════════════════════════════

/// <summary>
/// Sự kiện: **đã cộng điểm** — sau khi bút toán `Earn` (cổng POS bán lẻ) hoặc `Adjust (+)` (CSKH điều chỉnh) commit (`§7.1`).
/// Consumer dự kiến: `Notifications` (báo khách), `Reporting`.
/// </summary>
[Serializable]
public class LoyaltyPointsEarnedEto : INotificationEvent
{
    public Guid EventId { get; set; } = Guid.NewGuid();

    /// <summary>Thời điểm nghiệp vụ của bút toán (UTC).</summary>
    public DateTime OccurredOn { get; set; } = DateTime.UtcNow;

    /// <summary>`LoyAccounts.Id`.</summary>
    public Guid AggregateId { get; set; }

    /// <summary>Số bút toán của tài khoản (gồm bút toán vừa ghi) — chống áp bản cũ (`XC-002` D6).</summary>
    public long AggregateVersion { get; set; }

    public Guid? TenantId { get; set; }

    public Guid CustomerId { get; set; }

    /// <summary>Chứng từ gốc: hoá đơn bán lẻ POS (`RetailBillId`) — không có đơn Sales ở đường này; `null` khi `Adjust (+)`.</summary>
    public Guid? OrderId { get; set; }

    /// <summary>Số điểm cộng (`&gt; 0`, `decimal`, 2 chữ số).</summary>
    public decimal Points { get; set; }

    /// <summary>Mã tiền tệ của chứng từ gốc (`VND`); điểm không có tiền tệ, trường này giữ theo `§7.1`.</summary>
    public string Currency { get; set; } = "VND";

    /// <summary>Hạn của lô vừa tạo; `null` = không hết hạn (`BR-020`).</summary>
    public DateTime? ExpiresAtUtc { get; set; }

    public Guid? RuleId { get; set; }
}

/// <summary>
/// Sự kiện: **đã tiêu điểm** — sau khi `LoyaltyRedemption` = `Applied` (HTTP `redeem` hoặc POS A1) (`§7.1`).
/// Consumer dự kiến: `Sales` (đối soát giảm giá), `Reporting`.
/// </summary>
[Serializable]
public class LoyaltyPointsRedeemedEto : INotificationEvent
{
    public Guid EventId { get; set; } = Guid.NewGuid();

    public DateTime OccurredOn { get; set; } = DateTime.UtcNow;

    public Guid AggregateId { get; set; }

    public long AggregateVersion { get; set; }

    public Guid? TenantId { get; set; }

    public Guid CustomerId { get; set; }

    public Guid RedemptionId { get; set; }

    /// <summary>Đơn Sales (HTTP `redeem`) hoặc hoá đơn bán lẻ POS (A1) mà lô tiêu gắn vào.</summary>
    public Guid? OrderId { get; set; }

    /// <summary>Số điểm đã tiêu (**dương** — độ lớn; bút toán `Redeem` mang dấu âm).</summary>
    public decimal Points { get; set; }

    public string Currency { get; set; } = "VND";

    /// <summary>`Customer.Points` đọc lại sau khi ghi (= `BalanceAfter` của bút toán).</summary>
    public decimal BalanceAfter { get; set; }

    public Guid? RuleId { get; set; }
}

/// <summary>
/// Sự kiện: **đã đảo/hoàn điểm** — sau khi bút toán `Reversal` (POS huỷ/trả), `VoidRedeem` (huỷ lô tiêu) hoặc `Adjust (−)` commit (`§7.1`).
/// Consumer dự kiến: `Sales`, `Notifications`.
/// </summary>
[Serializable]
public class LoyaltyPointsReversedEto : INotificationEvent
{
    public Guid EventId { get; set; } = Guid.NewGuid();

    public DateTime OccurredOn { get; set; } = DateTime.UtcNow;

    public Guid AggregateId { get; set; }

    public long AggregateVersion { get; set; }

    public Guid? TenantId { get; set; }

    public Guid CustomerId { get; set; }

    /// <summary>Chứng từ liên quan (hoá đơn bán lẻ POS / đơn Sales của lô tiêu); `null` khi `Adjust (−)`.</summary>
    public Guid? OrderId { get; set; }

    /// <summary>
    /// Số điểm **có dấu theo bút toán**: `Reversal`/`Adjust (−)` `&lt;= 0` (điểm bị thu hồi); `VoidRedeem` `&gt; 0` (điểm trả lại khách).
    /// Phân biệt qua <see cref="Reason"/>.
    /// </summary>
    public decimal Points { get; set; }

    public string Currency { get; set; } = "VND";

    public decimal BalanceAfter { get; set; }

    public Guid? RuleId { get; set; }

    /// <summary>`Reversal` / `VoidRedeem` / `Adjust` — loại bút toán đã ghi (tập hữu hạn).</summary>
    public string Reason { get; set; } = default!;

    /// <summary>Lô tiêu bị `void` (chỉ khi <see cref="Reason"/> = `VoidRedeem`).</summary>
    public Guid? OriginRedemptionId { get; set; }
}

/// <summary>
/// Sự kiện: **điểm sắp hết hạn** (nhắc khách) — `§7.1` ghi **"đề xuất"**: job hằng ngày, lô hết hạn trong `N` ngày tới.
/// ⚠️ **CHƯA CÓ NƠI PHÁT**: SRS chưa định job phát và số `N` (xem `openQuestions` của lượt ③b, `eCommerceMetricNames.ChuaCoNoiPhat`).
/// Khai hợp đồng trước để `Notifications` bám; **không** idempotent-cần (làm lại được, mất cũng không sai dữ liệu).
/// </summary>
[Serializable]
public class LoyaltyPointsExpiringSoonEto : INotificationEvent
{
    public Guid EventId { get; set; } = Guid.NewGuid();

    public DateTime OccurredOn { get; set; } = DateTime.UtcNow;

    public Guid? TenantId { get; set; }

    public Guid CustomerId { get; set; }

    /// <summary>Số điểm trong các lô sắp hết hạn.</summary>
    public decimal Points { get; set; }

    public DateTime ExpiresAtUtc { get; set; }
}
