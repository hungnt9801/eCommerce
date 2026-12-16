using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace eCommerce.Loyalty;

/// <summary>
/// **Chính sách điểm là DỮ LIỆU** (`D7`, `LoyProgramRules`) — **đúng 10 cột**, KHÔNG `ChannelCode` (`D-114` P13, `TC-42`).
/// `PointExpiryDays` NULL = không hết hạn (`BR-020`). Mọi tham số chính sách đọc từ đây, **không hard-code** (`BR-015`).
/// </summary>
public class LoyaltyProgramRule : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public string Name { get; private set; } = default!;

    /// <summary>**Điểm trên mỗi 1 đơn vị tiền** (VND) — `0,0001` = 1 điểm / 10.000 ₫. `numeric(18,6)`.</summary>
    public decimal EarningRate { get; private set; }

    /// <summary>Số điểm tối thiểu cho một lần tiêu.</summary>
    public decimal MinRedeemAmount { get; private set; }

    /// <summary>Phần trăm tối đa của đơn được trả bằng điểm, `0…100`.</summary>
    public int MaxRedeemPercentOfOrder { get; private set; }

    /// <summary>Số ngày hiệu lực của lô điểm; <c>null</c> = không hết hạn.</summary>
    public int? PointExpiryDays { get; private set; }

    public DateOnly EffectiveFrom { get; private set; }

    /// <summary>Hết hiệu lực **loại trừ** (`[EffectiveFrom, EffectiveTo)` — khớp `daterange '[)'` của `EXCLUDE`).</summary>
    public DateOnly? EffectiveTo { get; private set; }

    public bool IsActive { get; private set; }

    protected LoyaltyProgramRule()
    {
    }

    public LoyaltyProgramRule(
        Guid id,
        string name,
        decimal earningRate,
        decimal minRedeemAmount,
        int maxRedeemPercentOfOrder,
        int? pointExpiryDays,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo = null,
        Guid? tenantId = null,
        bool isActive = true) : base(id)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > LoyaltyConsts.RuleNameToiDa)
            throw new ArgumentException("Tên rule bắt buộc, tối đa 128 ký tự.", nameof(name));
        if (earningRate < 0m)
            throw new ArgumentOutOfRangeException(nameof(earningRate), "EarningRate phải >= 0.");
        if (minRedeemAmount < 0m)
            throw new ArgumentOutOfRangeException(nameof(minRedeemAmount), "MinRedeemAmount phải >= 0.");
        if (maxRedeemPercentOfOrder < 0 || maxRedeemPercentOfOrder > 100)
            throw new ArgumentOutOfRangeException(nameof(maxRedeemPercentOfOrder), "MaxRedeemPercentOfOrder phải trong 0…100.");
        if (pointExpiryDays is <= 0)
            throw new ArgumentOutOfRangeException(nameof(pointExpiryDays), "PointExpiryDays phải > 0 hoặc null.");
        if (effectiveTo is { } to && to <= effectiveFrom)
            throw new ArgumentException("EffectiveTo phải > EffectiveFrom.", nameof(effectiveTo));

        TenantId = tenantId;
        Name = name;
        EarningRate = earningRate;
        MinRedeemAmount = minRedeemAmount;
        MaxRedeemPercentOfOrder = maxRedeemPercentOfOrder;
        PointExpiryDays = pointExpiryDays;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        IsActive = isActive;
    }

    /// <summary>Lệch giờ VN so với UTC (giờ) — hằng cục bộ như `Inventory/CostFeedLookupAdapter`, `Pricing/CostEngineWorker` (`D-499`).</summary>
    public const int LechGioVnSoVoiUtc = 7;

    /// <summary>
    /// **Ngày kinh doanh VN (UTC+7)** của một thời điểm UTC (`D-499` Q1, `D-47`, `D-177` ③). **MỘT hàm** cho mọi đường cần rule
    /// hiệu lực (A1/A2/A3, `preview`, seed, worker) — không đường nào so `EffectiveFrom` với ngày UTC.
    /// </summary>
    public static DateOnly BusinessDateVn(DateTime utc)
        => DateOnly.FromDateTime(utc.AddHours(LechGioVnSoVoiUtc));

    /// <summary>Rule có hiệu lực vào ngày <paramref name="date"/> (`IsActive` ∧ `From &lt;= date &lt; To`).</summary>
    public bool IsEffectiveOn(DateOnly date)
        => IsActive && date >= EffectiveFrom && (EffectiveTo is null || date < EffectiveTo.Value);

    /// <summary>Hạn của lô điểm cộng lúc <paramref name="earnedAtUtc"/>; <c>null</c> = không hết hạn (`BR-020`).</summary>
    public DateTime? ComputeExpiry(DateTime earnedAtUtc)
        => PointExpiryDays is { } days ? earnedAtUtc.AddDays(days) : null;

    /// <summary>
    /// Chọn **duy nhất** rule hiệu lực tại <paramref name="date"/>. Không có ⇒ **NÉM** `0002` (fail-closed, **không**
    /// nhánh "0 điểm" — arch §6.5). Hai rule cùng hiệu lực là vi phạm `EXCLUDE` ⇒ lỗi lập trình/dữ liệu.
    /// </summary>
    public static LoyaltyProgramRule Resolve(IEnumerable<LoyaltyProgramRule> rules, DateOnly date)
    {
        var khop = rules.Where(r => r.IsEffectiveOn(date)).Take(2).ToList();
        if (khop.Count == 0)
            throw new BusinessException(LoyaltyErrorCodes.NoEffectiveRule)
                .WithData("date", date.ToString("yyyy-MM-dd"));
        if (khop.Count > 1)
            throw new InvalidOperationException("Hai LoyaltyProgramRule cùng hiệu lực (vi phạm EXCLUDE khung hiệu lực).");
        return khop[0];
    }
}
