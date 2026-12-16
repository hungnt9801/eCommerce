using Volo.Abp.Settings;

namespace eCommerce.Loyalty;

/// <summary>
/// **TÊN KHOÁ SETTING** của điểm thưởng (`LOY-001` §9, `LOY-001-arch` §6.4, `D-114` P1). Một chỗ duy nhất — app service/worker
/// (lát `W31-2c` lượt ②/③) đọc qua <c>ISettingProvider</c> bằng các hằng này, **không** gõ chuỗi tay.
/// </summary>
public static class LoyaltySettingNames
{
    /// <summary>
    /// Ngưỡng tự duyệt điều chỉnh điểm (decimal, theo tenant). **TRỐNG** (mặc định) ⇒ mọi điều chỉnh phải duyệt (fail-closed,
    /// `TC-40`); `|amount| &lt;= ngưỡng` ⇒ `Applied` ngay. 🔒 **Không seed** ngưỡng (kế toán điền — `LOY-001-Q6`).
    /// </summary>
    public const string AdjustApprovalThreshold = "Loyalty:AdjustApprovalThreshold";

    /// <summary>`true` ⇒ người duyệt ≠ người tạo (`LoyaltyAdjustmentRequest.Approve`). Mặc định `false`.</summary>
    public const string AdjustApprovalRequireDifferentUser = "Loyalty:AdjustApprovalRequireDifferentUser";

    /// <summary>`true` ⇒ worker lô tiêu mồ côi được phép `void` (khi **chứng minh** đơn không tồn tại). Mặc định `false` (TẮT, `D-164`).</summary>
    public const string OrphanAutoVoidEnabled = "Loyalty:OrphanAutoVoidEnabled";

    /// <summary>Số giờ ân hạn trước khi coi lô tiêu gắn `orderId` là ứng viên mồ côi. Mặc định `24`.</summary>
    public const string OrphanRedemptionGraceHours = "Loyalty:OrphanRedemptionGraceHours";

    /// <summary>Mặc định của <see cref="OrphanRedemptionGraceHours"/> (chuỗi — ABP lưu setting dạng chuỗi).</summary>
    public const string OrphanRedemptionGraceHoursMacDinh = "24";
}

/// <summary>
/// Khai báo **4 Setting** của module `Loyalty` (`LOY-001-arch` §6.4). ABP **tự đăng ký** mọi `SettingDefinitionProvider` theo quy ước
/// (tiền lệ `PromotionSettingDefinitionProvider`/`PricingSettingDefinitionProvider`) — không cần migration (bảng `AbpSettings` đã có).
///
/// 📌 Dùng **ctor 2 tham số** `(name, defaultValue)` (ABP 10.7 đòi `LocalizableString` ở tham số 3 — khuôn `ChinhSachSettingDefinitionProvider`).
/// 📌 Phạm vi **Default | Configuration | Global | Tenant** (loại trừ user) — chính sách không bị ghi đè theo từng người dùng (`D-218`).
/// 🚨 Thiếu định nghĩa ⇒ `ISettingProvider` trả `null` ⇒ bên đọc phải coi là "trống". `AdjustApprovalThreshold` mặc định **null** (trống).
/// </summary>
public class LoyaltySettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        var phamVi = new[]
        {
            DefaultValueSettingValueProvider.ProviderName,
            ConfigurationSettingValueProvider.ProviderName,
            GlobalSettingValueProvider.ProviderName,
            TenantSettingValueProvider.ProviderName
        };

        context.Add(
            // Ngưỡng tự duyệt (TRỐNG = luôn cần duyệt) — KHÔNG seed giá trị.
            new SettingDefinition(LoyaltySettingNames.AdjustApprovalThreshold, defaultValue: null).WithProviders(phamVi),
            // Người duyệt ≠ người tạo
            new SettingDefinition(LoyaltySettingNames.AdjustApprovalRequireDifferentUser, "false").WithProviders(phamVi),
            // Auto-void lô tiêu mồ côi (TẮT)
            new SettingDefinition(LoyaltySettingNames.OrphanAutoVoidEnabled, "false").WithProviders(phamVi),
            // Ân hạn mồ côi (giờ)
            new SettingDefinition(LoyaltySettingNames.OrphanRedemptionGraceHours, LoyaltySettingNames.OrphanRedemptionGraceHoursMacDinh).WithProviders(phamVi));
    }
}
