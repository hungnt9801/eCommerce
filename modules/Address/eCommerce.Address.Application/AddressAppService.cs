using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;

namespace eCommerce.Address;

/// <summary>
/// **API miền địa chỉ** (`ADDR-004` §6.1) — tạo/đọc/chuẩn hoá/xác minh `Address`.
///
/// 🔒 `[Authorize]` ở **CẤP CLASS** + permission cụ thể ở từng method (quy ước #6). 🚨 Không lặp lại lỗi
/// `F8` của `AdministrativeUnitAppService` (`[Authorize]` trần ⇒ **mọi** user đã đăng nhập gọi được).
///
/// ⚠️ **TÊN METHOD QUYẾT ĐỊNH HTTP VERB:** ABP chỉ sinh `GET` cho method có tên bắt đầu bằng `Get…`.
/// 📌 Đây đúng là bài học `CUS-001` §16.2 (`TimTheoIdAsync` bị sinh thành **`POST`** — sai ngữ nghĩa HTTP).
/// ⇒ `GetAsync` / `GetHangDoiChuanHoaAsync` **cố ý** đặt tên như vậy; route thật phải in bằng
/// `tools/route-check.ps1` trước khi tin.
/// </summary>
[Authorize(eCommerceConsts.Permissions.Addresses.Default)]
public class AddressAppService : ApplicationService, IAddressAppService
{
    private readonly AddressDirectory _directory;
    private readonly IRepository<Address, Guid> _diaChiRepository;

    public AddressAppService(
        AddressDirectory directory,
        IRepository<Address, Guid> diaChiRepository)
    {
        _directory = directory;
        _diaChiRepository = diaChiRepository;
    }

    /// <summary>
    /// Tạo **hoặc** lấy `Address` theo nội dung (`ADR-04`) — **idempotent**: gửi lại **không** tạo bản thứ hai.
    /// 🔑 Phát `AddressChangedEto` **chỉ khi** vừa tạo thật (không phát lại mỗi lần gọi).
    /// </summary>
    [Authorize(eCommerceConsts.Permissions.Addresses.Manage)]
    public async Task<DiaChiDto> TaoHoacLayDiaChiAsync(TaoDiaChiInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var (snapshot, vuaTao) = await _directory.TaoHoacLayVaBietAsync(input);

        var thucThe = await _diaChiRepository.FindAsync(snapshot.AddressId);

        if (vuaTao && thucThe is not null)
        {
            await _directory.PhatSuKienThayDoiAsync(thucThe);
        }

        return ChuyenDto(snapshot, thucThe);
    }

    /// <summary>
    /// Đọc một địa chỉ. ⚠️ Tên `Get…` ⇒ ABP sinh **`GET`** (xem chú thích ở đầu lớp).
    /// 🔒 Không tìm thấy / khác tenant ⇒ **`0101`** (`404`) — **không** tiết lộ sự tồn tại (`XC-004` BR-008).
    /// </summary>
    public async Task<DiaChiDto> GetAsync(Guid addressId)
    {
        var snapshot = await _directory.TimTheoIdAsync(addressId)
            ?? throw new BusinessException(AddressErrorCodes.KhongTimThayDiaChi)
                .WithData("addressId", addressId);

        var thucThe = await _diaChiRepository.FindAsync(addressId);

        return ChuyenDto(snapshot, thucThe);
    }

    /// <summary>
    /// Chuẩn hoá địa chỉ **thô** ⇒ `DaChuanHoa`. 🔒 Chỉ chạy **MỘT lần** (`ADR-05`): gọi lần hai ⇒ `0102`.
    /// </summary>
    [Authorize(eCommerceConsts.Permissions.Addresses.Manage)]
    public async Task<DiaChiDto> ChuanHoaLaiAsync(Guid addressId, ChuanHoaInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        // 🔒 **Một cửa ghi** (`D-99`): kiểm ĐVHC, guard `0102`, lưu và phát ETO nằm ở `AddressDirectory`.
        var snapshot = await _directory.ApplyNormalizationAsync(addressId, input);

        return ChuyenDto(snapshot, await _diaChiRepository.FindAsync(addressId));
    }

    /// <summary>
    /// **Xác minh** địa chỉ — 🔒 **bắt buộc căn cứ** (`0106`): *"vì sao tin địa chỉ này đúng"* là một phần
    /// của bằng chứng, không phải tuỳ chọn. Quyền **riêng** (`Verify`): người xác minh ≠ người nhập.
    /// </summary>
    [Authorize(eCommerceConsts.Permissions.Addresses.Verify)]
    public async Task<DiaChiDto> DanhDauDaXacMinhAsync(Guid addressId, string canCu)
    {
        var diaChi = await _diaChiRepository.FindAsync(addressId)
            ?? throw new BusinessException(AddressErrorCodes.KhongTimThayDiaChi).WithData("addressId", addressId);

        // Guard `0106` nằm trong entity (`XacMinh`) — không kiểm lại ở đây để khỏi **hai nguồn sự thật**.
        diaChi.XacMinh(canCu, DateTime.UtcNow);

        await _diaChiRepository.UpdateAsync(diaChi, autoSave: true);

        await _directory.PhatSuKienThayDoiAsync(diaChi);

        return ChuyenDto(await _directory.TimTheoIdAsync(addressId)!, diaChi);
    }

    /// <summary>Hàng đợi vận hành: địa chỉ **thô** + **nghi ngờ**, cũ nhất trước. ⚠️ Tên `Get…` ⇒ **`GET`**.</summary>
    [Authorize(eCommerceConsts.Permissions.Addresses.Manage)]
    public async Task<List<DiaChiChoDuyetDto>> GetHangDoiChuanHoaAsync(int toiDa = 50)
    {
        var tran = Math.Clamp(toiDa, 1, 200);

        var truyVan = await _diaChiRepository.GetQueryableAsync();

        // ⚠️ Lấy ENTITY rồi map trong bộ nhớ: `TrangThai.ToString()` **không** dịch được sang SQL
        // (nếu để trong `Select` thì EF ném lúc chạy, không phải lúc build).
        var dong = await AsyncExecuter.ToListAsync(
            truyVan
                .Where(x => x.TrangThai == TrangThaiDiaChi.ChuaChuanHoa || x.TrangThai == TrangThaiDiaChi.NghiNgo)
                .OrderBy(x => x.CreationTime)
                .Take(tran));

        return dong
            .Select(x => new DiaChiChoDuyetDto(
                x.Id, x.TrangThai.ToString(), x.SchemaVersion, x.DiaChiDayDu, x.CreationTime))
            .ToList();
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════
    // NỘI BỘ
    // ══════════════════════════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Ghép DTO đầy đủ từ **snapshot** (đã có tên ĐVHC) + **entity** (các trường kỹ thuật).
    /// 📌 Tách khỏi snapshot để **một chỗ** quyết định trường nào ra API — thêm trường là thêm **một** chỗ.
    /// </summary>
    private static DiaChiDto ChuyenDto(DiaChiSnapshotDto s, Address? thucThe) => new()
    {
        AddressId = s.AddressId,
        TrangThai = s.TrangThai,
        SchemaVersion = s.SchemaVersion,
        TinhCode = s.TinhCode,
        TenTinh = s.TenTinh,
        HuyenCode = s.HuyenCode,
        TenHuyen = s.TenHuyen,
        XaCode = s.XaCode,
        TenXa = s.TenXa,
        SoNhaDuong = s.SoNhaDuong,
        DiaChiDayDu = s.DiaChiDayDu,
        ContentHash = thucThe?.ContentHash ?? "(không đọc được)",
        NguonTao = thucThe?.NguonTao.ToString() ?? "(không đọc được)",
        NormalizedAtUtc = s.NormalizedAtUtc,
        XacMinhLucUtc = thucThe?.XacMinhLucUtc,
        CreationTime = thucThe?.CreationTime ?? default,
        CoDungDuoc = s.CoDungDuoc
    };
}
