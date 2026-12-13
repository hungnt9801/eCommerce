using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;

namespace eCommerce.Address.Carrier;

/// <summary>
/// **HIỆN THỰC CỬA MÃ `D-110`** (`SHP-001-arch.md` §3.2, lát `W20-2a`).
///
/// 🔒 **Lớp `ITransientDependency`, KHÔNG phải `IApplicationService`** ⇒ **0** endpoint sinh ra (khuôn
/// <see cref="CarrierAddressResolver"/> / `AddressDirectory`).
///
/// 🎯 **MỘT logic:** luật tra nằm ở hàm thuần <see cref="AdministrativeUnitResolver.TraTheoMa"/> +
/// <see cref="CarrierAddressMappingResolver.TraNguoc"/> + mapper `CarrierAddressResolver.ChuyenMapping`/`ChuyenDonVi`.
/// Lớp này chỉ: chuẩn hoá đầu vào → đọc repo **lọc theo khoá** → gọi hàm thuần → map DTO.
///
/// 🚨 **Ngữ cảnh host (`D-110` (6) / `D-472`):** danh mục ĐVHC và ánh xạ hãng là dữ liệu **host** ⇒ mọi lần đọc
/// nằm trong `ICurrentTenant.Change(null)` (khuôn `AddressDirectory.DocDanhMucAsync`, **không** theo khuôn
/// `CarrierAddressResolver` vốn không đổi ngữ cảnh).
/// </summary>
public class CarrierAddressCodeDirectory : ICarrierAddressCodeDirectory, ITransientDependency
{
    private readonly IRepository<AdministrativeUnit, Guid> _donVi;
    private readonly IRepository<CarrierAddressMapping, Guid> _anhXa;
    private readonly ICurrentTenant _tenantHienTai;

    public CarrierAddressCodeDirectory(
        IRepository<AdministrativeUnit, Guid> donVi,
        IRepository<CarrierAddressMapping, Guid> anhXa,
        ICurrentTenant tenantHienTai)
    {
        _donVi = donVi;
        _anhXa = anhXa;
        _tenantHienTai = tenantHienTai;
    }

    public async Task<CarrierAddressCodeResultDto> ResolveCarrierAddressCodeByCodeAsync(
        ResolveCarrierAddressCodeByCodeRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // ① Chuẩn hoá TRƯỚC khi lọc truy vấn (docreview #5): mã hãng lưu `ToUpperInvariant()` (`TaoMoi`), còn
        //   `ShpCarriers.ProviderCode` là `ghn` chữ thường ⇒ lọc thô bằng giá trị chưa chuẩn hoá sẽ không thấy gì.
        var hang = request.CarrierCode?.Trim().ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(hang))
        {
            throw new BusinessException(CarrierAddressErrorCodes.ThieuThongTinBatBuoc)
                .WithData("carrierCode", request.CarrierCode ?? string.Empty);
        }

        // Thứ tự lỗi khớp `TraTheoMa`: phiên bản (`0005`) → cấp/mã (`0002`) → không thấy (`0001`).
        AdministrativeSchemaVersion.TheoSo(request.SchemaVersion);

        if (!Enum.IsDefined(typeof(AdministrativeLevel), request.Level))
        {
            throw new BusinessException(AddressErrorCodes.MaKhongHopLe)
                .WithData("lyDo", "cấp ngoài miền AdministrativeLevel")
                .WithData("level", request.Level);
        }

        var capDo = (AdministrativeLevel)request.Level;
        var ma = AdministrativeUnit.ChuanHoaMa(capDo, request.Code);
        var phienBan = request.SchemaVersion;

        AdministrativeUnit donVi;
        List<CarrierAddressMapping> ungVienAnhXa;

        // ② Danh mục + ánh xạ là dữ liệu host ⇒ đọc với tenant tắt (D-110 (6)).
        using (_tenantHienTai.Change(null))
        {
            var ungVienDonVi = await _donVi.GetListAsync(
                u => u.SchemaVersion == phienBan && u.Level == capDo && u.Code == ma,
                cancellationToken: ct);

            donVi = AdministrativeUnitResolver.TraTheoMa(ungVienDonVi, phienBan, capDo, ma);

            var idDonVi = donVi.Id;
            ungVienAnhXa = await _anhXa.GetListAsync(
                x => x.CarrierCode == hang && x.OurAdministrativeUnitId == idDonVi,
                cancellationToken: ct);
        }

        // ③ Quyết định cuối do hàm thuần `TraNguoc` (D-89) — cùng logic với cửa Guid.
        var kq = CarrierAddressMappingResolver.TraNguoc(ungVienAnhXa, [donVi], hang, donVi.Id);

        return new CarrierAddressCodeResultDto(
            CarrierAddressResolver.ChuyenMapping(kq.AnhXa),
            CarrierAddressResolver.ChuyenDonVi(kq.DonVi));
    }
}
