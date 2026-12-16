using Volo.Abp.Domain.Repositories;

namespace eCommerce.Address;

/// <summary>
/// Đọc các nhóm ánh xạ của một bộ mã nguồn — **một** cửa cho chuẩn hoá và cho guard "ánh xạ đã đổi" lúc xác
/// nhận review (`D-464`). Bảng ánh xạ là dữ liệu host: bên gọi phải tắt ngữ cảnh tenant.
/// </summary>
internal static class AddressMappingGroups
{
    /// <summary>Mã có trong đầu vào, xếp **cụ thể → rộng** (xã, huyện, tỉnh).</summary>
    public static IEnumerable<(AdministrativeLevel Cap, string Ma)> CacMa(string? maXa, string? maHuyen, string? maTinh)
    {
        if (maXa is not null)
        {
            yield return (AdministrativeLevel.Xa, maXa);
        }

        if (maHuyen is not null)
        {
            yield return (AdministrativeLevel.QuanHuyen, maHuyen);
        }

        if (maTinh is not null)
        {
            yield return (AdministrativeLevel.Tinh, maTinh);
        }
    }

    /// <summary>
    /// Tra ánh xạ một bước (`D-97`) cho bộ mã nguồn của phiên bản <paramref name="tuPhienBan"/> sang phiên bản
    /// hiện hành — **một** cửa cho chuẩn hoá và soát lại. Bên gọi phải tắt ngữ cảnh tenant.
    /// </summary>
    public static async Task<(KetQuaPhanGiai PhanGiai, IReadOnlyList<AdministrativeUnit> DonViDich)> PhanGiaiAsync(
        IRepository<UnitMapping, Guid> anhXa,
        IRepository<AdministrativeUnit, Guid> donVi,
        int tuPhienBan,
        string? maXa,
        string? maHuyen,
        string? maTinh,
        CancellationToken ct)
    {
        var hienHanh = AdministrativeSchemaVersion.HienHanh.Version;
        var nhom = await DocAsync(anhXa, tuPhienBan, hienHanh, maXa, maHuyen, maTinh, ct);
        var maDich = nhom.SelectMany(x => x).Select(x => x.ToCode).Distinct(StringComparer.Ordinal).ToList();

        var donViDich = await donVi.GetListAsync(
            x => x.SchemaVersion == hienHanh
                 && (maDich.Contains(x.Code) || x.Level == AdministrativeLevel.Tinh),
            cancellationToken: ct);

        return (UnitMappingResolver.PhanGiai(nhom, donViDich), donViDich);
    }

    /// <summary>Một truy vấn cho mọi nhóm đang hiệu lực; trả theo đúng thứ tự của <see cref="CacMa"/>.</summary>
    public static async Task<IReadOnlyList<IReadOnlyCollection<UnitMapping>>> DocAsync(
        IRepository<UnitMapping, Guid> anhXa,
        int tuPhienBan,
        int denPhienBan,
        string? maXa,
        string? maHuyen,
        string? maTinh,
        CancellationToken ct)
    {
        var dong = await anhXa.GetListAsync(
            x => x.IsActive
                 && x.FromSchemaVersion == tuPhienBan
                 && x.ToSchemaVersion == denPhienBan
                 && ((x.FromLevel == AdministrativeLevel.Xa && x.FromCode == maXa)
                     || (x.FromLevel == AdministrativeLevel.QuanHuyen && x.FromCode == maHuyen)
                     || (x.FromLevel == AdministrativeLevel.Tinh && x.FromCode == maTinh)),
            cancellationToken: ct);

        return CacMa(maXa, maHuyen, maTinh)
            .Select(m => (IReadOnlyCollection<UnitMapping>)dong.Where(x => x.FromLevel == m.Cap).ToList())
            .ToList();
    }
}
