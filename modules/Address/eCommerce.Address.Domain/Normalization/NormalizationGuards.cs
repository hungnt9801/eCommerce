using Volo.Abp;

namespace eCommerce.Address;

/// <summary>Kiểm đầu vào dùng chung của các factory `ADDR-003` (ném, không cắt/sửa im lặng).</summary>
internal static class NormalizationGuards
{
    public static DateTime Utc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    public static string BatBuoc(string? value, string name, int maxLength)
    {
        var sach = Check.NotNullOrWhiteSpace(value, name).Trim();

        return sach.Length <= maxLength
            ? sach
            : throw new ArgumentException($"Giá trị vượt độ dài tối đa {maxLength} ký tự.", name);
    }

    public static string? TuyChon(string? value, string name, int maxLength)
        => string.IsNullOrWhiteSpace(value) ? null : BatBuoc(value, name, maxLength);

    public static string Sha256Hex(string? value, string name)
        => value is { Length: 64 } && value.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f')
            ? value
            : throw new ArgumentException("Phải là SHA-256 hex thường 64 ký tự.", name);

    public static int PhienBan(int value) => AdministrativeSchemaVersion.TheoSo(value).Version;

    public static Guid KhacRong(Guid value, string name)
        => value != Guid.Empty ? value : throw new ArgumentException("Không được là Guid rỗng.", name);

    public static T DaDinhNghia<T>(T value, string name)
        where T : struct, Enum
        => Enum.IsDefined(value)
            ? value
            : throw new ArgumentOutOfRangeException(name, value, "Giá trị enum không hợp lệ.");
}
