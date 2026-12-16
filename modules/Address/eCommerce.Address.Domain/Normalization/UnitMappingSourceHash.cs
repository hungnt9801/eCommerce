using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace eCommerce.Address;

/// <summary>
/// `SourceHash` của lô ánh xạ (`ADDR-003` §5.2, `D-100` (5)): SHA-256 của **tập** dòng chuẩn hoá — mọi cột
/// nội dung, kể cả dòng `Withdrawn`, sắp theo khoá ⇒ không phụ thuộc thứ tự dòng, BOM, kiểu xuống dòng hay
/// cách trích dẫn. Không dùng `Guid`. Mỗi dòng mã hoá bằng JSON để ký tự phân cách trong chữ tự do không gây va.
/// </summary>
public static class UnitMappingSourceHash
{
    public static string Tinh(IEnumerable<DongFileAnhXa> dong)
    {
        ArgumentNullException.ThrowIfNull(dong);

        var noiDung = string.Join(
            '\n',
            dong.OrderBy(x => x.FromSchemaVersion)
                .ThenBy(x => x.ToSchemaVersion)
                .ThenBy(x => (int)x.FromLevel)
                .ThenBy(x => x.FromCode, StringComparer.Ordinal)
                .ThenBy(x => (int)(x.ToLevel ?? 0))
                .ThenBy(x => x.ToCode, StringComparer.Ordinal)
                .ThenBy(x => (int)x.MappingKind)
                .ThenBy(x => x.CoverageNote, StringComparer.Ordinal)
                .ThenBy(x => x.LegalBasis, StringComparer.Ordinal)
                .Select(x => JsonSerializer.Serialize(new[]
                {
                    So(x.FromSchemaVersion),
                    So(x.ToSchemaVersion),
                    So((int)x.FromLevel),
                    x.FromCode,
                    So((int)(x.ToLevel ?? 0)),
                    x.ToCode ?? string.Empty,
                    So((int)x.MappingKind),
                    x.CoverageNote ?? string.Empty,
                    x.LegalBasis
                })));

        return Bam(Encoding.UTF8.GetBytes(noiDung));
    }

    /// <summary>SHA-256 hex thường của bytes thô (kiểm `FileSha256`; hash lô từ chối không đọc được).</summary>
    public static string Bam(byte[] noiDung)
        => Convert.ToHexString(SHA256.HashData(noiDung)).ToLowerInvariant();

    private static string So(int giaTri) => giaTri.ToString(CultureInfo.InvariantCulture);
}
