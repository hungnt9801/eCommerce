namespace eCommerce.Address;

/// <summary>Việc phải làm của một lô nạp (thuần, chưa ghi gì).</summary>
public sealed record KeHoachNapAnhXa(
    IReadOnlyList<UnitMapping> CanTat,
    IReadOnlyList<DongFileAnhXa> CanChen,
    IReadOnlyList<int> FromSchemaVersionDoi,
    IReadOnlyList<int> ToSchemaVersionDoi,
    int SoNhomMoi,
    int SoNhomThayThe,
    int SoNhomGiuNguyen);

/// <summary>
/// **Thay thế theo nhóm** `(FromSchemaVersion, ToSchemaVersion, FromLevel, FromCode)` (`D-100`, `D-106` Q18):
/// chỉ nhóm **được khai trong file** bị xét. Nội dung y hệt ⇒ giữ; khác ⇒ tắt **mọi** dòng hiệu lực của nhóm
/// rồi chèn dòng mới; `Withdrawn` ⇒ chỉ tắt (nhóm chưa có dòng hiệu lực ⇒ giữ nguyên).
/// </summary>
public static class UnitMappingImportPlanner
{
    public static KeHoachNapAnhXa LapKeHoach(
        IReadOnlyCollection<DongFileAnhXa> dongFile,
        IReadOnlyCollection<UnitMapping> dongHieuLuc)
    {
        ArgumentNullException.ThrowIfNull(dongFile);
        ArgumentNullException.ThrowIfNull(dongHieuLuc);

        var hienCo = dongHieuLuc
            .Where(x => x.IsActive)
            .ToLookup(x => (x.FromSchemaVersion, x.ToSchemaVersion, x.FromLevel, x.FromCode));

        var canTat = new List<UnitMapping>();
        var canChen = new List<DongFileAnhXa>();
        var tuPhienBan = new SortedSet<int>();
        var denPhienBan = new SortedSet<int>();
        var soMoi = 0;
        var soThayThe = 0;
        var soGiu = 0;

        foreach (var nhom in dongFile.GroupBy(x => x.Nhom))
        {
            var cu = hienCo[nhom.Key].ToList();
            var moi = nhom.Where(x => x.MappingKind != MappingKind.Withdrawn).ToList();

            if (YHet(cu, moi))
            {
                soGiu++;
                continue;
            }

            if (cu.Count == 0)
            {
                soMoi++;
            }
            else
            {
                soThayThe++;
            }

            canTat.AddRange(cu);
            canChen.AddRange(moi);
            tuPhienBan.Add(nhom.Key.FromSchemaVersion);
            denPhienBan.Add(nhom.Key.ToSchemaVersion);
        }

        return new KeHoachNapAnhXa(
            canTat, canChen, [.. tuPhienBan], [.. denPhienBan], soMoi, soThayThe, soGiu);
    }

    private static bool YHet(IReadOnlyList<UnitMapping> cu, IReadOnlyList<DongFileAnhXa> moi)
    {
        if (cu.Count != moi.Count)
        {
            return false;
        }

        var noiDungCu = cu
            .Select(x => ((AdministrativeLevel?)x.ToLevel, (string?)x.ToCode, x.MappingKind, x.CoverageNote, x.LegalBasis))
            .ToHashSet();

        return moi.All(x => noiDungCu.Contains((x.ToLevel, x.ToCode, x.MappingKind, x.CoverageNote, x.LegalBasis)));
    }
}
