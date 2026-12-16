using Volo.Abp.Domain.Repositories;

namespace eCommerce.Loyalty;

/// <summary>
/// **MỘT hàm chọn rule hiệu lực** (`D-499` Q1) cho mọi đường cần rule của tầng Application: cổng `ILoyaltyEarnGateway` (A1/A2/A3),
/// `preview`, (sau này) `redeem`/worker. Ngày hiệu lực = **ngày kinh doanh VN (UTC+7)** của thời điểm UTC truyền vào, khung
/// `[EffectiveFrom, EffectiveTo)`; không có ⇒ **NÉM** `0002` (fail-closed, **không** nhánh "0 điểm" — arch §6.5).
/// 📌 Tách khỏi cổng để `LoyaltyAppService` dùng chung **không** phải đổi ctor của cổng.
/// </summary>
internal static class LoyaltyRuleLookup
{
    public static async Task<LoyaltyProgramRule> TimAsync(IRepository<LoyaltyProgramRule, Guid> rules, DateTime lucUtc)
    {
        var ngay = LoyaltyProgramRule.BusinessDateVn(lucUtc);
        var ds = await rules.GetListAsync(r =>
            r.IsActive && r.EffectiveFrom <= ngay && (r.EffectiveTo == null || r.EffectiveTo > ngay));
        return LoyaltyProgramRule.Resolve(ds, ngay);
    }
}
