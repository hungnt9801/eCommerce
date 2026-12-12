namespace eCommerce.Loyalty;

/// <summary>
/// **TUỲ CHỌN WORKER ĐIỂM THƯỞNG** (`LOY-001-arch` §5.4/§6.4; khuôn `PromotionOptions`) — section cấu hình **`Loyalty:Workers`**.
///
/// 🔒 `Enabled` mặc định **`false`**: `LoyaltyApplicationModule` **không đăng ký** hai worker khi tắt ⇒ production không tự chạy job hết hạn/đối soát
/// cho tới khi vận hành bật có chủ ý. (Auto-void mồ côi còn một cờ **riêng** theo tenant: Setting `Loyalty:OrphanAutoVoidEnabled`, mặc định `false`.)
/// </summary>
public class LoyaltyWorkersOptions
{
    /// <summary>Tên section trong cấu hình (`appsettings`).</summary>
    public const string Section = "Loyalty:Workers";

    /// <summary>`true` ⇒ đăng ký `LoyaltyExpiryWorker` + `LoyaltyOrphanRedemptionWorker`. Mặc định `false` (TẮT).</summary>
    public bool Enabled { get; set; }
}
