using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Guids;

namespace eCommerce.Address;

/// <summary>Metadata của một lượt nạp (cùng dùng cho lô áp được và lô bị từ chối).</summary>
public sealed record ThongTinLoNap(
    string SourceName,
    string SourceHash,
    string LegalBasis,
    DateOnly EffectiveFrom,
    DateTime ImportedAtUtc,
    string ImportedBy);

/// <summary>Lô vừa áp + phiên bản schema của các nhóm **đổi** (rỗng ⇔ không nhóm nào đổi).</summary>
public sealed record KetQuaNapAnhXa(
    UnitMappingImport Lo,
    IReadOnlyList<int> FromSchemaVersionDoi,
    IReadOnlyList<int> ToSchemaVersionDoi)
{
    public bool CoThayDoi => Lo.SoNhomMoi + Lo.SoNhomThayThe > 0;
}

/// <summary>
/// **Cửa ghi DUY NHẤT** của `AddrUnitMappings` và `AddrUnitMappingImports` (`ADDR-003` §5.2, `D-100`).
/// 🔒 Bên gọi **phải** giữ khoá <see cref="AddressLockKeys.CatalogImport"/> và bao mọi lời gọi trong **một**
/// Unit of Work transactional, ở ngữ cảnh host.
/// </summary>
public class UnitMappingImporter : DomainService
{
    public const int CoLoChen = 1000;

    private readonly IRepository<UnitMapping, Guid> _anhXa;
    private readonly IRepository<UnitMappingImport, Guid> _lo;
    private readonly IRepository<AdministrativeUnit, Guid> _donVi;
    private readonly IGuidGenerator _guid;

    public UnitMappingImporter(
        IRepository<UnitMapping, Guid> anhXa,
        IRepository<UnitMappingImport, Guid> lo,
        IRepository<AdministrativeUnit, Guid> donVi,
        IGuidGenerator guid)
    {
        _anhXa = anhXa;
        _lo = lo;
        _donVi = donVi;
        _guid = guid;
    }

    /// <summary>Lô `Applied` cùng hash (nhiều nhất một — unique partial). Lô bị từ chối **không** tính.</summary>
    public Task<UnitMappingImport?> TimLoDaApAsync(string sourceHash, CancellationToken ct = default)
        => _lo.FindAsync(
            x => x.SourceHash == sourceHash && x.Outcome == ImportOutcome.Applied, cancellationToken: ct);

    public static bool CungThongTin(UnitMappingImport lo, ThongTinLoNap thongTin)
        => lo.SourceName == thongTin.SourceName.Trim()
           && lo.LegalBasis == thongTin.LegalBasis.Trim()
           && lo.EffectiveFrom == thongTin.EffectiveFrom;

    /// <summary>Số dòng của một lô đã bị lô sau thay/rút.</summary>
    public async Task<int> DemDongKhongConHieuLucAsync(Guid importId, CancellationToken ct = default)
        => (await _anhXa.GetListAsync(x => x.ImportId == importId && !x.IsActive, cancellationToken: ct)).Count;

    /// <summary>
    /// Ghi theo đúng thứ tự: **lô** (unique hash chặn lượt đua trước khi đụng dòng) → **tắt** dòng cũ và LƯU →
    /// **chèn** dòng mới. 🚨 Không gộp một `SaveChanges`: `UX_AddrUnitMappings_Tenant_FromTo_Active` là SQL thô,
    /// EF không biết phải đẩy UPDATE trước INSERT ⇒ `23505`.
    /// </summary>
    public async Task<KetQuaNapAnhXa> ApDungAsync(
        ThongTinLoNap thongTin,
        IReadOnlyCollection<DongFileAnhXa> dong,
        CancellationToken ct = default)
    {
        await KiemDichAsync(dong, ct);

        var maNguon = dong.Select(x => x.FromCode).Distinct(StringComparer.Ordinal).ToList();

        var hienCo = await _anhXa.GetListAsync(
            x => x.IsActive && maNguon.Contains(x.FromCode), cancellationToken: ct);

        var keHoach = UnitMappingImportPlanner.LapKeHoach(dong, hienCo);

        var lo = Dung(
            thongTin, ImportOutcome.Applied, null,
            keHoach.SoNhomMoi, keHoach.SoNhomThayThe, keHoach.SoNhomGiuNguyen,
            keHoach.CanChen.Count, keHoach.CanTat.Count);

        await _lo.InsertAsync(lo, autoSave: true, cancellationToken: ct);

        if (keHoach.CanTat.Count > 0)
        {
            foreach (var cu in keHoach.CanTat)
            {
                cu.NgungHieuLuc(lo.Id);
            }

            await _anhXa.UpdateManyAsync(keHoach.CanTat, autoSave: true, cancellationToken: ct);
        }

        foreach (var khoi in keHoach.CanChen.Chunk(CoLoChen))
        {
            var moi = khoi
                .Select(x => UnitMapping.Tao(
                    _guid.Create(),
                    lo.Id,
                    x.FromSchemaVersion,
                    x.ToSchemaVersion,
                    x.FromLevel,
                    x.FromCode,
                    x.ToLevel!.Value,
                    x.ToCode!,
                    x.MappingKind,
                    x.CoverageNote,
                    x.LegalBasis))
                .ToList();

            await _anhXa.InsertManyAsync(moi, autoSave: true, cancellationToken: ct);
        }

        return new KetQuaNapAnhXa(lo, keHoach.FromSchemaVersionDoi, keHoach.ToSchemaVersionDoi);
    }

    /// <summary>
    /// **Fail-closed trên ĐÍCH** của mọi dòng trong file (`D-95` ⑥(5), BR-16), trước mọi lượt ghi: danh mục
    /// phiên bản đích chưa nạp ⇒ `0311`; đích không có ⇒ `0001`; đích đã đóng ⇒ `0006`. Mã **nguồn** và dòng
    /// `Withdrawn` không kiểm. Khoá nạp danh mục (bên gọi giữ) chặn danh mục đổi giữa lúc kiểm và lúc ghi.
    /// </summary>
    private async Task KiemDichAsync(IReadOnlyCollection<DongFileAnhXa> dong, CancellationToken ct)
    {
        var coDich = dong.Where(x => x.MappingKind != MappingKind.Withdrawn);

        foreach (var nhom in coDich.GroupBy(x => x.ToSchemaVersion))
        {
            var phienBan = nhom.Key;
            var donVi = await _donVi.GetListAsync(x => x.SchemaVersion == phienBan, cancellationToken: ct);

            if (!donVi.Any(x => x.IsActive))
            {
                throw new BusinessException(AddressErrorCodes.DanhMucChuaNap)
                    .WithData("schemaVersion", phienBan);
            }

            var theoMa = donVi.ToLookup(x => (x.Level, x.Code));

            foreach (var x in nhom)
            {
                var cap = x.ToLevel!.Value;
                var ma = AdministrativeUnit.ChuanHoaMa(cap, x.ToCode);
                var dich = AdministrativeUnitResolver.TraTheoMa(theoMa[(cap, ma)], phienBan, cap, ma);

                if (!dich.IsActive)
                {
                    throw new BusinessException(AddressErrorCodes.MaDaDong)
                        .WithData("schemaVersion", phienBan)
                        .WithData("code", ma);
                }
            }
        }
    }

    /// <summary>Lô bị chặn (`0306`/`0307`/đích không dùng được): số đếm 0, **0** dòng bị đụng.</summary>
    public Task<UnitMappingImport> GhiLoTuChoiAsync(
        ThongTinLoNap thongTin,
        ImportOutcome outcome,
        string errorCode,
        CancellationToken ct = default)
        => _lo.InsertAsync(
            Dung(thongTin, outcome, errorCode, 0, 0, 0, 0, 0), autoSave: true, cancellationToken: ct);

    private UnitMappingImport Dung(
        ThongTinLoNap thongTin,
        ImportOutcome outcome,
        string? errorCode,
        int soNhomMoi,
        int soNhomThayThe,
        int soNhomGiuNguyen,
        int soDongThem,
        int soDongNgungHieuLuc)
        => UnitMappingImport.Ghi(
            _guid.Create(),
            thongTin.SourceName,
            thongTin.SourceHash,
            thongTin.LegalBasis,
            thongTin.EffectiveFrom,
            thongTin.ImportedAtUtc,
            thongTin.ImportedBy,
            outcome,
            errorCode,
            soNhomMoi,
            soNhomThayThe,
            soNhomGiuNguyen,
            soDongThem,
            soDongNgungHieuLuc);
}
