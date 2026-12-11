using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace eCommerce.Address;

/// <summary>
/// **Một dòng ánh xạ ĐVHC cũ → mới** (`ADDR-003` §5.2, bảng `AddrUnitMappings`) — dữ liệu **host**.
/// Cột nội dung bất biến; `IsActive` **một chiều** `true → false` qua <see cref="NgungHieuLuc"/> (`D-100`).
/// Ánh xạ theo **mã**, không theo tên (BR-03).
/// </summary>
public class UnitMapping : Entity<Guid>, IMultiTenant
{
    public const int DoDaiMaToiDa = 5;
    public const int DoDaiCoverageNote = 512;
    public const int DoDaiLegalBasis = 512;

    public Guid? TenantId { get; private set; }

    /// <summary>Lô <see cref="UnitMappingImport"/> đã nạp dòng này.</summary>
    public Guid ImportId { get; private set; }

    public int FromSchemaVersion { get; private set; }

    public int ToSchemaVersion { get; private set; }

    public AdministrativeLevel FromLevel { get; private set; }

    public AdministrativeLevel ToLevel { get; private set; }

    public string FromCode { get; private set; } = default!;

    public string ToCode { get; private set; } = default!;

    public MappingKind MappingKind { get; private set; }

    public string? CoverageNote { get; private set; }

    public string LegalBasis { get; private set; } = default!;

    public bool IsActive { get; private set; }

    public Guid? SupersededByImportId { get; private set; }

    protected UnitMapping()
    {
    }

    public static UnitMapping Tao(
        Guid id,
        Guid importId,
        int fromSchemaVersion,
        int toSchemaVersion,
        AdministrativeLevel fromLevel,
        string fromCode,
        AdministrativeLevel toLevel,
        string toCode,
        MappingKind mappingKind,
        string? coverageNote,
        string legalBasis)
    {
        NormalizationGuards.DaDinhNghia(fromLevel, nameof(fromLevel));
        NormalizationGuards.DaDinhNghia(toLevel, nameof(toLevel));
        NormalizationGuards.DaDinhNghia(mappingKind, nameof(mappingKind));

        // Đích không bao giờ là cấp huyện (BR-04); `Withdrawn` chỉ khai báo trong file (`D-106` Q18).
        if (toLevel == AdministrativeLevel.QuanHuyen || mappingKind == MappingKind.Withdrawn)
        {
            throw Loi("Đích không được là cấp huyện; `Withdrawn` không lưu thành dòng ánh xạ.");
        }

        var ghiChu = NormalizationGuards.TuyChon(coverageNote, nameof(coverageNote), DoDaiCoverageNote);

        if (mappingKind == MappingKind.Partial && ghiChu is null)
        {
            throw Loi("`Partial` bắt buộc có mô tả phần bị tách (CoverageNote).");
        }

        if (string.IsNullOrWhiteSpace(legalBasis))
        {
            throw Loi("Thiếu căn cứ pháp lý (BR-05).");
        }

        return new UnitMapping
        {
            Id = NormalizationGuards.KhacRong(id, nameof(id)),
            TenantId = null,
            ImportId = NormalizationGuards.KhacRong(importId, nameof(importId)),
            FromSchemaVersion = NormalizationGuards.PhienBan(fromSchemaVersion),
            ToSchemaVersion = NormalizationGuards.PhienBan(toSchemaVersion),
            FromLevel = fromLevel,
            FromCode = AdministrativeUnit.ChuanHoaMa(fromLevel, fromCode),
            ToLevel = toLevel,
            ToCode = AdministrativeUnit.ChuanHoaMa(toLevel, toCode),
            MappingKind = mappingKind,
            CoverageNote = ghiChu,
            LegalBasis = NormalizationGuards.BatBuoc(legalBasis, nameof(legalBasis), DoDaiLegalBasis),
            IsActive = true
        };
    }

    /// <summary>Tắt dòng do lô mới thay/rút. Gọi lần hai ⇒ NÉM `0313` (lỗi lập trình, `D-461`).</summary>
    public void NgungHieuLuc(Guid importIdThayThe)
    {
        if (!IsActive)
        {
            throw new BusinessException(AddressErrorCodes.DongAnhXaDaNgungHieuLuc).WithData("mappingId", Id);
        }

        SupersededByImportId = NormalizationGuards.KhacRong(importIdThayThe, nameof(importIdThayThe));
        IsActive = false;
    }

    private static BusinessException Loi(string lyDo)
    {
        var loi = new BusinessException(AddressErrorCodes.FileAnhXaKhongHopLe);
        loi.WithData("lyDo", lyDo);
        return loi;
    }
}
