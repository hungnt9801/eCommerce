using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Timing;

namespace eCommerce.Loyalty.Seed;

/// <summary>
/// **SEED `LoyProgramRules` THEO CẤU HÌNH** (`D-492` (2), `LOY-001-arch` §6.5; khuôn `TaxRateScheduleDataSeedContributor`/
/// `PromotionRuleCostSeedContributor`).
///
/// 🚨 VÌ SAO KHÔNG HARD-CODE GIÁ TRỊ: tỉ lệ tích điểm là **chính sách kinh doanh** (`D7`, `BR-015`) — người điền giá trị production
/// trước release (`P13`, `D-492`). Cổng không có rule ⇒ ném `0002` (fail-closed), nên seed **không bao giờ** tự bịa số.
///
/// Thứ tự (mỗi tenant — `IDataSeeder` đã `CurrentTenant.Change(context.TenantId)` ⇒ filter tenant/xoá mềm của ABP tự áp):
/// <list type="number">
///   <item>Đã có rule `IsActive` **phủ hôm nay hoặc về sau** (`EffectiveTo IS NULL ∨ > hôm nay`) ⇒ **không làm gì** (idempotent; tôn trọng
///     `EXCLUDE EX_LoyProgramRules_Tenant_Window` — rule mới `[hôm nay, ∞)` sẽ chồng khung với rule như vậy);</item>
///   <item>Thiếu/không hợp lệ **bất kỳ** khoá `Loyalty:SeedRule:EarningRate` · `:MinRedeemAmount` · `:MaxRedeemPercentOfOrder` ⇒ **không seed** + log
///     `Warning` (POS có khách sẽ ném `0002`);</item>
///   <item>Đủ khoá ⇒ chèn **một** rule `[hôm nay VN, ∞)`, `PointExpiryDays = NULL` (**luôn** — mặc định không hết hạn, `P13`).</item>
/// </list>
/// 📌 `appsettings.json` production **không** có khoá; giá trị fixture chỉ ở `appsettings.Development.json` của DbMigrator
/// ("fixture, không phải giá trị kinh doanh").
/// </summary>
public class LoyaltyProgramRuleDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    public const string KhoaEarningRate = "Loyalty:SeedRule:EarningRate";
    public const string KhoaMinRedeemAmount = "Loyalty:SeedRule:MinRedeemAmount";
    public const string KhoaMaxRedeemPercentOfOrder = "Loyalty:SeedRule:MaxRedeemPercentOfOrder";

    private readonly IRepository<LoyaltyProgramRule, Guid> _rules;
    private readonly IConfiguration _configuration;
    private readonly IGuidGenerator _guid;
    private readonly IClock _clock;
    private readonly ILogger<LoyaltyProgramRuleDataSeedContributor> _logger;

    public LoyaltyProgramRuleDataSeedContributor(
        IRepository<LoyaltyProgramRule, Guid> rules,
        IConfiguration configuration,
        IGuidGenerator guid,
        IClock clock,
        ILogger<LoyaltyProgramRuleDataSeedContributor> logger)
    {
        _rules = rules;
        _configuration = configuration;
        _guid = guid;
        _clock = clock;
        _logger = logger;
    }

    public async Task SeedAsync(DataSeedContext context)
    {
        var homNay = LoyaltyProgramRule.BusinessDateVn(_clock.Now.ToUniversalTime());

        if (await _rules.AnyAsync(r => r.IsActive && (r.EffectiveTo == null || r.EffectiveTo > homNay)))
        {
            _logger.LogInformation(
                "Loyalty seed: tenant {TenantId} đã có rule hiệu lực từ {HomNay:yyyy-MM-dd} trở đi — bỏ qua.",
                context.TenantId, homNay);
            return;
        }

        if (!TryDocCauHinh(out var earningRate, out var minRedeem, out var maxPercent))
        {
            _logger.LogWarning(
                "Loyalty seed: tenant {TenantId} chưa có rule Loyalty hiệu lực — POS có khách sẽ ném 0002. " +
                "Thiếu hoặc không hợp lệ khoá {K1} / {K2} / {K3} nên KHÔNG seed.",
                context.TenantId, KhoaEarningRate, KhoaMinRedeemAmount, KhoaMaxRedeemPercentOfOrder);
            return;
        }

        var rule = new LoyaltyProgramRule(
            _guid.Create(),
            name: "Mặc định (seed theo cấu hình)",
            earningRate: earningRate,
            minRedeemAmount: minRedeem,
            maxRedeemPercentOfOrder: maxPercent,
            pointExpiryDays: null,
            effectiveFrom: homNay,
            effectiveTo: null,
            tenantId: context.TenantId);

        await _rules.InsertAsync(rule, autoSave: true);

        _logger.LogInformation(
            "Loyalty seed: tenant {TenantId} đã seed rule mặc định từ {HomNay:yyyy-MM-dd} (EarningRate={Rate}, Min={Min}, MaxPercent={Max}).",
            context.TenantId, homNay, earningRate, minRedeem, maxPercent);
    }

    /// <summary>Đọc + kiểm 3 khoá (số — **không** `AllowThousands`: "0,0001" không được thành 1 —, `InvariantCulture`, đúng miền của `CK_LoyProgramRules_Values`). Sai/thiếu ⇒ <c>false</c>, không ném.</summary>
    private bool TryDocCauHinh(out decimal earningRate, out decimal minRedeem, out int maxPercent)
    {
        earningRate = 0m;
        minRedeem = 0m;
        maxPercent = 0;

        return TryDocDecimal(KhoaEarningRate, out earningRate) && earningRate >= 0m
            && TryDocDecimal(KhoaMinRedeemAmount, out minRedeem) && minRedeem >= 0m
            && int.TryParse(_configuration[KhoaMaxRedeemPercentOfOrder], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out maxPercent)
            && maxPercent is >= 0 and <= 100;
    }

    private bool TryDocDecimal(string khoa, out decimal giaTri)
        => decimal.TryParse(_configuration[khoa], NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out giaTri);
}
