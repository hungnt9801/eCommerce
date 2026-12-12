using eCommerce.Kernel.Money;

namespace eCommerce.Loyalty.Tests;

/// <summary>Dựng đối tượng test cho domain `Loyalty` (không host ABP, không DB — khuôn `D-229`).</summary>
internal static class LoyaltyTestKit
{
    public static readonly DateTime Now = new(2026, 12, 12, 3, 0, 0, DateTimeKind.Utc);

    /// <summary>1 điểm / 10.000 ₫ — **fixture**, không phải giá trị kinh doanh (arch §6.5).</summary>
    public static LoyaltyProgramRule Rule(
        decimal rate = 0.0001m,
        int? expiryDays = null,
        DateOnly? from = null,
        DateOnly? to = null,
        bool active = true)
        => new(Guid.NewGuid(), "fixture", rate, 10m, 50, expiryDays, from ?? new DateOnly(2026, 1, 1), to, null, active);

    public static LoyaltyAccount Account() => new(Guid.NewGuid(), null, Guid.NewGuid());

    public static LoyaltyPointCreditLot Lot(
        decimal amount,
        DateTime? expires = null,
        DateTime? earned = null,
        Guid? source = null,
        Guid? accountId = null)
        => new(Guid.NewGuid(), null, accountId ?? Guid.NewGuid(), source ?? Guid.NewGuid(), amount,
            earned ?? Now.AddDays(-30), expires);

    public static Money Vnd(decimal amount) => Money.Vnd(amount);
}
