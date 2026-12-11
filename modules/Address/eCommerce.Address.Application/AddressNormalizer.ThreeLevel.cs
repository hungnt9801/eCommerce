using System.Text.Json;
using Volo.Abp;
using Volo.Abp.Uow;

namespace eCommerce.Address;

/// <summary>
/// **2 cấp → 3 cấp** (`ADDR-003` A3, `ADDR-003-arch` §5.2): chỉ **đọc lại** thứ đã lưu — địa chỉ nguồn 3 cấp
/// hoặc mã + tên cũ trong `InputSnapshot` của các dòng sổ `Normalized` ra địa chỉ này. Không suy ra huyện từ
/// danh mục hay ánh xạ, không đọc cột `From*` (dòng soát lại mang mã 2 cấp ở đó).
/// </summary>
public partial class AddressNormalizer
{
    /// <summary>
    /// 0 hoặc hơn 1 bộ mã 3 cấp **đủ** (tỉnh, huyện, xã) khác nhau ⇒ NÉM `0305` (BR-04).
    /// <para>
    /// Kết quả luôn là địa chỉ **được hỏi** (`AddressId`, trạng thái, số nhà), chỉ phần hành chính 3 cấp lấy từ
    /// nguồn (`D-478`): số nhà của bản nguồn có thể đã được sửa lúc xác nhận.
    /// </para>
    /// </summary>
    public async Task<DiaChiSnapshotDto> ToThreeLevelAsync(DiaChiSnapshotDto address, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(address);

        using var uow = _uow.Begin(requiresNew: false, isTransactional: false);

        var dong = (await _soCai.GetListAsync(
                x => x.Outcome == LedgerOutcome.Normalized && x.ResultAddressId == address.AddressId,
                cancellationToken: ct))
            .OrderBy(x => x.OccurredAtUtc)
            .ThenBy(x => x.Id)
            .ToList();
        var nguonIds = dong.Select(x => x.SourceEntityId).Distinct().ToList();
        var nguonBaCap = (await _diaChi.GetListAsync(
                x => nguonIds.Contains(x.Id) && x.SchemaVersion == 1, cancellationToken: ct))
            .ToDictionary(x => x.Id);

        // Một phần tử cho mỗi bộ mã (tỉnh, huyện, xã); tên lấy từ địa chỉ nguồn thắng tên trong snapshot.
        var bo = new Dictionary<(string Tinh, string Huyen, string Xa), (bool TuNguon, DiaChiSnapshotDto DiaChi)>();

        foreach (var d in dong)
        {
            if (nguonBaCap.TryGetValue(d.SourceEntityId, out var nguon)
                && nguon is { TinhCode: { } tinhNguon, HuyenCode: { } huyenNguon, XaCode: { } xaNguon })
            {
                var khoa = (tinhNguon, huyenNguon, xaNguon);

                if (!bo.TryGetValue(khoa, out var daCo) || !daCo.TuNguon)
                {
                    var v1 = (await _directory.TimTheoIdAsync(nguon.Id, ct))!;

                    bo[khoa] = (true, DungTuSnapshot(address, new AddressInputSnapshot(
                        v1.TinhCode, v1.TenTinh, v1.HuyenCode, v1.TenHuyen, v1.XaCode, v1.TenXa)));
                }

                continue;
            }

            var s = JsonSerializer.Deserialize<AddressInputSnapshot>(d.InputSnapshot)!;

            if (s is { LegacyProvinceCode: { } tinh, LegacyDistrictCode: { } huyen, LegacyWardCode: { } xa })
            {
                bo.TryAdd((tinh, huyen, xa), (false, DungTuSnapshot(address, s)));
            }
        }

        if (bo.Count != 1)
        {
            throw new BusinessException(AddressErrorCodes.KhongCoSnapshotBaCap)
                .WithData("addressId", address.AddressId)
                .WithData("soBoBaCap", bo.Count);
        }

        await uow.CompleteAsync(ct);

        return bo.Values.Single().DiaChi;
    }

    private static DiaChiSnapshotDto DungTuSnapshot(DiaChiSnapshotDto address, AddressInputSnapshot s)
        => address with
        {
            SchemaVersion = AdministrativeSchemaVersion.V1.Version,
            TinhCode = s.LegacyProvinceCode,
            TenTinh = s.LegacyProvinceName,
            HuyenCode = s.LegacyDistrictCode,
            TenHuyen = s.LegacyDistrictName,
            XaCode = s.LegacyWardCode,
            TenXa = s.LegacyWardName,
            DiaChiDayDu = AddressDirectory.DungDiaChiDayDu(
                address.SoNhaDuong, s.LegacyWardName, s.LegacyDistrictName, s.LegacyProvinceName)
        };
}
