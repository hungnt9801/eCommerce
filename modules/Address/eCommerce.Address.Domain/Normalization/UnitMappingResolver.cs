using Volo.Abp;

namespace eCommerce.Address;

/// <summary>
/// Một ứng viên ở tầng domain. `Level` = 1 (cấp tỉnh, không có xã) hoặc 2 (cấp xã) — `D-461`/`D-462`.
/// `MappingKind` = `LegalBasis` = `null` khi ứng viên đến từ gợi ý theo tên (không có dòng ánh xạ, `D-465`).
/// </summary>
public sealed record UngVienDiaChi(
    string ProvinceCode,
    string ProvinceName,
    string? WardCode,
    string? WardName,
    MappingKind? MappingKind,
    string? CoverageNote,
    string? LegalBasis,
    int Level);

/// <summary>Kết quả phân giải một địa chỉ cũ. `LyDo` = `null` ⇔ tự động được (`DongTuDong` khác `null`).</summary>
public sealed record KetQuaPhanGiai(
    ReasonCode? LyDo,
    UnitMapping? DongTuDong,
    IReadOnlyList<UngVienDiaChi> UngVien,
    Guid? MappingImportId)
{
    public bool TuDong => LyDo is null;

    /// <summary>Chế độ `Strict`: ca cần người xác nhận ⇒ NÉM `0302` + `reasonCode` (`D-98`).</summary>
    public KetQuaPhanGiai BatBuocTuDong()
        => LyDo is null
            ? this
            : throw new BusinessException(AddressErrorCodes.KhongTuChuanHoaDuoc)
                .WithData("reasonCode", LyDo.Value.ToString());
}

/// <summary>
/// **Resolver một bước** (`D-97`): tra đúng một lần trên các dòng đang hiệu lực, **không** đi tiếp theo
/// `ToCode`, **không** đoán (BR-06). Hàm thuần — bên gọi nạp dữ liệu.
/// </summary>
public static class UnitMappingResolver
{
    /// <summary>
    /// Phân giải theo các nhóm xếp **từ cấp cụ thể nhất** (xã → huyện → tỉnh) của những mã có trong đầu vào.
    /// Dùng nhóm đầu tiên có dòng hiệu lực. Phải lùi về cấp rộng hơn ⇒ chỉ gợi ý ứng viên, **không** tự động
    /// (mã cụ thể hơn chưa có ánh xạ).
    /// </summary>
    public static KetQuaPhanGiai PhanGiai(
        IReadOnlyList<IReadOnlyCollection<UnitMapping>> nhomTuCuThe,
        IReadOnlyCollection<AdministrativeUnit> donViDich)
    {
        ArgumentNullException.ThrowIfNull(nhomTuCuThe);

        var i = ViTriNhomDuocChon(nhomTuCuThe);

        if (i < 0)
        {
            return new KetQuaPhanGiai(ReasonCode.NoMapping, null, [], null);
        }

        var ketQua = PhanGiaiMotBuoc(nhomTuCuThe[i], donViDich);

        return i > 0 && ketQua.TuDong
            ? ketQua with { LyDo = ReasonCode.NoMapping, DongTuDong = null }
            : ketQua;
    }

    /// <summary>
    /// Vị trí nhóm cụ thể nhất còn dòng hiệu lực (`D-464`); `-1` = không nhóm nào. **Một** hàm cho cả lúc phân
    /// giải lẫn lúc kiểm ánh xạ đã đổi khi xác nhận review.
    /// </summary>
    public static int ViTriNhomDuocChon(IReadOnlyList<IReadOnlyCollection<UnitMapping>> nhomTuCuThe)
    {
        ArgumentNullException.ThrowIfNull(nhomTuCuThe);

        for (var i = 0; i < nhomTuCuThe.Count; i++)
        {
            if (nhomTuCuThe[i].Any(x => x.IsActive))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// Một nhóm `(FromSchemaVersion, ToSchemaVersion, FromLevel, FromCode)`. Tự động **chỉ** khi đúng 1 dòng,
    /// không `Partial`, đích là xã đang hiệu lực. Ưu tiên lý do: `PartialMapping` &gt; `TargetClosed` &gt;
    /// `MultipleCandidates` &gt; `NoMapping`. Ứng viên chỉ gồm đích đang hiệu lực của chính bước này.
    /// </summary>
    public static KetQuaPhanGiai PhanGiaiMotBuoc(
        IReadOnlyCollection<UnitMapping> dongNhom,
        IReadOnlyCollection<AdministrativeUnit> donViDich)
    {
        ArgumentNullException.ThrowIfNull(dongNhom);
        ArgumentNullException.ThrowIfNull(donViDich);

        var dong = dongNhom.Where(x => x.IsActive).ToList();

        if (dong.Count == 0)
        {
            return new KetQuaPhanGiai(ReasonCode.NoMapping, null, [], null);
        }

        if (dong.Select(x => (x.FromSchemaVersion, x.ToSchemaVersion, x.FromLevel, x.FromCode)).Distinct().Count() > 1)
        {
            throw new ArgumentException("Resolver chỉ nhận dòng của MỘT nhóm ánh xạ.", nameof(dongNhom));
        }

        // Bất biến §5.2 / NFR-03: mọi dòng hiệu lực của một nhóm cùng một lô.
        var loIds = dong.Select(x => x.ImportId).Distinct().ToList();

        if (loIds.Count > 1)
        {
            throw new InvalidOperationException("Nhóm ánh xạ có dòng hiệu lực thuộc nhiều lô — vi phạm bất biến.");
        }

        var ungVien = new List<UngVienDiaChi>();
        var coDichDong = false;

        foreach (var d in dong)
        {
            var uv = DungUngVien(d, donViDich);

            if (uv is null)
            {
                coDichDong = true;
            }
            else
            {
                ungVien.Add(uv);
            }
        }

        ReasonCode? lyDo =
            dong.Any(x => x.MappingKind == MappingKind.Partial) ? ReasonCode.PartialMapping
            : coDichDong ? ReasonCode.TargetClosed
            : dong.Count > 1 ? ReasonCode.MultipleCandidates
            : dong[0].ToLevel != AdministrativeLevel.Xa ? ReasonCode.NoMapping
            : null;

        return new KetQuaPhanGiai(lyDo, lyDo is null ? dong[0] : null, SapXep(ungVien), loIds[0]);
    }

    /// <summary>Đầu vào chỉ có chuỗi: gợi ý theo tên, **luôn** cần người xác nhận (`D-456`).</summary>
    public static KetQuaPhanGiai PhanGiaiTheoTen(string? chuoi, IReadOnlyCollection<AdministrativeUnit> donVi)
        => new(ReasonCode.NameOnlyInput, null, AddressCandidateSuggester.GoiYTheoTen(chuoi, donVi), null);

    internal static IReadOnlyList<UngVienDiaChi> SapXep(IEnumerable<UngVienDiaChi> ungVien)
        => ungVien
            .OrderBy(x => x.ProvinceCode, StringComparer.Ordinal)
            .ThenBy(x => x.WardCode, StringComparer.Ordinal)
            .ToList();

    /// <summary>`null` = đích không dùng được (đã đóng, không có trong danh mục, hoặc tỉnh chứa nó đã đóng).</summary>
    private static UngVienDiaChi? DungUngVien(UnitMapping dong, IReadOnlyCollection<AdministrativeUnit> donVi)
    {
        var dich = AdministrativeUnitResolver.ThuTra(donVi, dong.ToSchemaVersion, dong.ToLevel, dong.ToCode);

        if (dich is not { IsActive: true })
        {
            return null;
        }

        if (dong.ToLevel == AdministrativeLevel.Tinh)
        {
            return new UngVienDiaChi(
                dich.Code, dich.Name, null, null, dong.MappingKind, dong.CoverageNote, dong.LegalBasis, 1);
        }

        var tinh = AdministrativeUnitResolver.ThuTra(
            donVi, dong.ToSchemaVersion, AdministrativeLevel.Tinh, dich.ParentCode!);

        return tinh is not { IsActive: true }
            ? null
            : new UngVienDiaChi(
                tinh.Code, tinh.Name, dich.Code, dich.Name, dong.MappingKind, dong.CoverageNote, dong.LegalBasis, 2);
    }
}
