using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace eCommerce.ShippingHub.Carriers;

/// <summary>
/// <b>Bảng giá nội bộ để ƯỚC TÍNH</b> (<c>ShpShippingRates</c>, SRS §5.2, ADR-04) — 🚨 KHÔNG phải nguồn sự thật (phí thật do hãng báo).
/// Tiền <c>decimal</c> <c>numeric(18,4)</c> + <c>char(3)</c> (không <c>double</c>). <c>ShippingServiceId</c> là FK <b>trong</b> module (Restrict).
/// </summary>
public class ShpShippingRate : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid ShippingServiceId { get; private set; }
    public string FromProvinceCode { get; private set; } = default!;

    /// <summary><c>null</c> = mọi tỉnh.</summary>
    public string? ToProvinceCode { get; private set; }

    public int WeightFromGrams { get; private set; }

    /// <summary><c>null</c> = không giới hạn trên.</summary>
    public int? WeightToGrams { get; private set; }

    public decimal BaseFee { get; private set; }
    public string BaseFeeCurrency { get; private set; } = default!;
    public decimal? ExtraFeePerKg { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public DateOnly? EffectiveTo { get; private set; }
    public ShippingRateSource Source { get; private set; }
    public DateTime? SyncedAtUtc { get; private set; }

    protected ShpShippingRate()
    {
    }

    public ShpShippingRate(
        Guid id,
        Guid? tenantId,
        Guid shippingServiceId,
        string fromProvinceCode,
        string? toProvinceCode,
        int weightFromGrams,
        int? weightToGrams,
        decimal baseFee,
        string baseFeeCurrency,
        decimal? extraFeePerKg,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo,
        ShippingRateSource source,
        DateTime? syncedAtUtc = null) : base(id)
    {
        if (shippingServiceId == Guid.Empty)
            throw new ArgumentException("ShippingServiceId bắt buộc.", nameof(shippingServiceId));
        if (weightFromGrams < 0)
            throw new ArgumentOutOfRangeException(nameof(weightFromGrams), "Cân nặng bắt đầu không được âm.");
        if (weightToGrams is { } den && den < weightFromGrams)
            throw new ArgumentException("WeightToGrams không được nhỏ hơn WeightFromGrams.", nameof(weightToGrams));
        if (baseFee < 0m)
            throw new ArgumentOutOfRangeException(nameof(baseFee), "Phí cơ bản không được âm.");
        if (extraFeePerKg is < 0m)
            throw new ArgumentOutOfRangeException(nameof(extraFeePerKg), "Phụ phí không được âm.");
        ShippingHubGuard.EffectiveWindow(effectiveFrom, effectiveTo);

        TenantId = tenantId;
        ShippingServiceId = shippingServiceId;
        FromProvinceCode = ShippingHubGuard.Required(fromProvinceCode, nameof(fromProvinceCode), ShippingHubConsts.ProvinceCodeMaxLength);
        ToProvinceCode = ShippingHubGuard.Optional(toProvinceCode, nameof(toProvinceCode), ShippingHubConsts.ProvinceCodeMaxLength);
        WeightFromGrams = weightFromGrams;
        WeightToGrams = weightToGrams;
        BaseFee = baseFee;
        BaseFeeCurrency = ShippingHubGuard.CurrencyCode(baseFeeCurrency, nameof(baseFeeCurrency));
        ExtraFeePerKg = extraFeePerKg;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        Source = ShippingHubGuard.DefinedEnum(source, nameof(source));
        SyncedAtUtc = syncedAtUtc;
    }
}
