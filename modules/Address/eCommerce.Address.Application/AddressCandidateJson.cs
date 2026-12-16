using System.Text.Json;

namespace eCommerce.Address;

/// <summary>
/// **Một** định dạng cho cột jsonb `Candidates` của ledger — đường ghi và đường đọc dùng chung.
/// Khoá camelCase, `null` được ghi ra (không bỏ khoá — `D-462`, `D-465`).
/// </summary>
internal static class AddressCandidateJson
{
    private static readonly JsonSerializerOptions TuyChon = new(JsonSerializerDefaults.Web);

    public static AddressCandidateDto Chuyen(UngVienDiaChi x) => new(
        x.ProvinceCode,
        x.ProvinceName,
        x.WardCode,
        x.WardName,
        x.MappingKind?.ToString(),
        x.CoverageNote,
        x.LegalBasis,
        x.Level);

    public static string Ghi(IReadOnlyList<AddressCandidateDto> ungVien)
        => JsonSerializer.Serialize(ungVien, TuyChon);

    public static IReadOnlyList<AddressCandidateDto> Doc(string? json)
        => string.IsNullOrWhiteSpace(json)
            ? []
            : JsonSerializer.Deserialize<List<AddressCandidateDto>>(json, TuyChon) ?? [];
}
