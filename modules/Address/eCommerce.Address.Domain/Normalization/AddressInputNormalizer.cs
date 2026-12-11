using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Volo.Abp;

namespace eCommerce.Address;

/// <summary>
/// Chuẩn hoá đầu vào của `ADDR-003` — hàm thuần, **một cửa** (`ADDR-003-arch` §4.4, `D-456`).
/// </summary>
public static class AddressInputNormalizer
{
    /// <summary>
    /// Rỗng/toàn khoảng trắng ⇒ `null`; còn lại `Trim` + gộp khoảng trắng + kiểm độ dài (vượt ⇒ `0105`).
    /// </summary>
    public static (string? RawText, string? StreetLine) ChuanHoaChuoiTuDo(string? rawText, string? streetLine)
        => (
            ChuanHoaMot(rawText, Address.DoDaiDiaChiDayDu, "RawText"),
            ChuanHoaMot(streetLine, Address.DoDaiSoNhaDuong, "StreetLine"));

    /// <summary>
    /// SHA-256 hex thường của JSON canonical (thứ tự khoá cố định) **sau** chuẩn hoá
    /// ⇒ `""`, `"  "` và `null` cho cùng hash.
    /// </summary>
    public static string TinhInputHash(
        string? legacyProvinceCode,
        string? legacyDistrictCode,
        string? legacyWardCode,
        string? rawText,
        string? streetLine)
    {
        var (raw, street) = ChuanHoaChuoiTuDo(rawText, streetLine);

        var json = JsonSerializer.SerializeToUtf8Bytes(new
        {
            LegacyProvinceCode = Ma(legacyProvinceCode),
            LegacyDistrictCode = Ma(legacyDistrictCode),
            LegacyWardCode = Ma(legacyWardCode),
            RawText = raw,
            StreetLine = street
        });

        return Convert.ToHexStringLower(SHA256.HashData(json));
    }

    /// <summary>
    /// Bỏ dấu tiếng Việt để **so khớp gợi ý** (`D-456`): NFD, bỏ dấu kết hợp, `đ/Đ → d`, chữ thường,
    /// gộp khoảng trắng. `FormD` **không** tách `đ` nên phải map riêng.
    /// </summary>
    public static string BoDau(string? chuoi)
    {
        if (string.IsNullOrWhiteSpace(chuoi))
        {
            return string.Empty;
        }

        var tach = chuoi.Normalize(NormalizationForm.FormD);
        var ketQua = new StringBuilder(tach.Length);

        foreach (var c in tach)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            ketQua.Append(c is 'đ' or 'Đ' ? 'd' : c);
        }

        return GopKhoangTrang(ketQua.ToString().ToLowerInvariant());
    }

    private static string? Ma(string? ma) => string.IsNullOrWhiteSpace(ma) ? null : ma.Trim();

    private static string GopKhoangTrang(string chuoi)
        => string.Join(' ', chuoi.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string? ChuanHoaMot(string? chuoi, int doDaiToiDa, string truong)
    {
        if (string.IsNullOrWhiteSpace(chuoi))
        {
            return null;
        }

        var sach = GopKhoangTrang(chuoi);

        if (sach.Length > doDaiToiDa)
        {
            throw new BusinessException(AddressErrorCodes.ThieuNoiDung)
                .WithData("lyDo", $"{truong} quá dài")
                .WithData("doDaiToiDa", doDaiToiDa);
        }

        return sach;
    }
}
