using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace eCommerce.ShippingHub;

/// <summary>
/// Bất biến KHỞI TẠO dùng chung cho entity (lát <c>W20-2c</c>) — phản chiếu CHECK/độ dài ở DB để dựng sai thì lỗi lập trình
/// (<see cref="ArgumentException"/>) ngay tại chỗ, không đợi tới <c>23514</c>. KHÔNG phải luật nghiệp vụ (máy trạng thái ở <c>W20-2d</c>).
/// </summary>
internal static class ShippingHubGuard
{
    private static readonly Regex CurrencyRegex = new("^[A-Z]{3}$", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex Sha256HexRegex = new("^[0-9a-f]{64}$", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static string Required(string? value, string name, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"{name} bắt buộc.", name);
        if (value.Length > maxLength)
            throw new ArgumentException($"{name} vượt {maxLength} ký tự.", name);
        return value;
    }

    public static string? Optional(string? value, string name, int maxLength)
    {
        if (value is null)
            return null;
        if (value.Length > maxLength)
            throw new ArgumentException($"{name} vượt {maxLength} ký tự.", name);
        return value;
    }

    public static string CurrencyCode(string? value, string name)
    {
        if (!IsCurrencyCode(value))
            throw new ArgumentException($"{name} phải là ISO-4217 viết hoa 3 chữ cái.", name);
        return value;
    }

    /// <summary>Không ném — dùng cho hàm toàn phần (<c>ShipmentFailureMapper</c>) cần phân loại giá trị bên ngoài.</summary>
    public static bool IsCurrencyCode([NotNullWhen(true)] string? value) => value is { Length: ShippingHubConsts.CurrencyCodeLength } && CurrencyRegex.IsMatch(value);

    public static string Sha256Hex(string? value, string name)
    {
        if (value is null || !Sha256HexRegex.IsMatch(value))
            throw new ArgumentException($"{name} phải là SHA-256 hex thường (64 ký tự).", name);
        return value;
    }

    public static TEnum DefinedEnum<TEnum>(TEnum value, string name) where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value))
            throw new ArgumentOutOfRangeException(name, value, "Giá trị enum không hợp lệ.");
        return value;
    }

    public static void EffectiveWindow(DateOnly from, DateOnly? to)
    {
        if (to is { } den && den < from)
            throw new ArgumentException("EffectiveTo không được trước EffectiveFrom.", nameof(to));
    }
}
