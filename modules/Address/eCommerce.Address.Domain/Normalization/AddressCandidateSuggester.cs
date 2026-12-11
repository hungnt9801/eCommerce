namespace eCommerce.Address;

/// <summary>
/// Gợi ý ứng viên **theo tên** cho đầu vào chỉ có chuỗi (`D-456`): so trong bộ nhớ trên đơn vị đang hiệu lực
/// của schema hiện hành, bỏ dấu bằng <see cref="AddressInputNormalizer.BoDau"/>. Chỉ gợi ý — không tự chọn.
/// </summary>
public static class AddressCandidateSuggester
{
    public const int SoUngVienToiDa = 10;

    private static readonly string[] TienTo = ["thanh pho ", "thi tran ", "dac khu ", "phuong ", "tinh ", "xa "];

    public static IReadOnlyList<UngVienDiaChi> GoiYTheoTen(
        string? chuoi,
        IReadOnlyCollection<AdministrativeUnit> donVi)
    {
        ArgumentNullException.ThrowIfNull(donVi);

        var van = Bao(chuoi);

        if (string.IsNullOrWhiteSpace(van))
        {
            return [];
        }

        var hieuLuc = donVi
            .Where(x => x.IsActive && x.SchemaVersion == AdministrativeSchemaVersion.HienHanh.Version)
            .ToList();
        var tinhTheoMa = hieuLuc
            .Where(x => x.Level == AdministrativeLevel.Tinh)
            .ToDictionary(x => x.Code, StringComparer.Ordinal);
        var tinhKhop = tinhTheoMa.Values.Where(x => Khop(van, x.Name)).ToList();

        var xaKhop = hieuLuc
            .Where(x => x.Level == AdministrativeLevel.Xa
                && x.ParentCode is not null
                && tinhTheoMa.ContainsKey(x.ParentCode)
                && Khop(van, x.Name))
            .ToList();

        // Đã khớp được tỉnh ⇒ chỉ giữ xã thuộc tỉnh đó.
        if (tinhKhop.Count > 0)
        {
            var maTinh = tinhKhop.Select(x => x.Code).ToHashSet(StringComparer.Ordinal);
            xaKhop = xaKhop.Where(x => maTinh.Contains(x.ParentCode!)).ToList();
        }

        var ungVien = xaKhop.Count > 0
            ? xaKhop.Select(x => new UngVienDiaChi(
                x.ParentCode!, tinhTheoMa[x.ParentCode!].Name, x.Code, x.Name,
                null, null, x.LegalBasis ?? string.Empty, 2))
            : tinhKhop.Select(x => new UngVienDiaChi(
                x.Code, x.Name, null, null, null, null, x.LegalBasis ?? string.Empty, 1));

        return UnitMappingResolver.SapXep(ungVien).Take(SoUngVienToiDa).ToList();
    }

    /// <summary>Bỏ dấu, đổi dấu câu thành khoảng trắng, bao hai đầu để so **nguyên từ**.</summary>
    private static string Bao(string? chuoi)
    {
        var chu = AddressInputNormalizer.BoDau(chuoi)
            .Select(c => char.IsLetterOrDigit(c) ? c : ' ')
            .ToArray();

        return $" {string.Join(' ', new string(chu).Split(' ', StringSplitOptions.RemoveEmptyEntries))} ";
    }

    private static bool Khop(string van, string ten)
    {
        var dayDu = Bao(ten).Trim();
        var tienTo = TienTo.FirstOrDefault(p => dayDu.StartsWith(p, StringComparison.Ordinal));
        var loi = tienTo is null ? dayDu : dayDu[tienTo.Length..];

        // Tên chỉ còn số (vd "Phường 1") ⇒ phải khớp cả tiền tố, nếu không số nhà nào cũng khớp.
        if (loi.All(char.IsAsciiDigit))
        {
            loi = dayDu;
        }

        return van.Contains($" {loi} ", StringComparison.Ordinal);
    }
}
