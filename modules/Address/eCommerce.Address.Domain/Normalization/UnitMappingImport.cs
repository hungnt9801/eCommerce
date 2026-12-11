using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace eCommerce.Address;

/// <summary>
/// **Bản ghi lô nạp ánh xạ** (`ADDR-003` §5.2, bảng `AddrUnitMappingImports`) — dữ liệu **host**
/// (`TenantId` luôn `NULL`, `D-92`), **append-only**: 0 setter public, 0 method đổi, chỉ factory <see cref="Ghi"/>.
/// </summary>
public class UnitMappingImport : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public const int DoDaiSourceName = 128;
    public const int DoDaiSourceHash = 64;
    public const int DoDaiLegalBasis = 512;
    public const int DoDaiImportedBy = 128;
    public const int DoDaiErrorCode = 64;

    /// <summary>Tên unique partial `(TenantId, SourceHash) WHERE Outcome = Applied` — app service bắt `23505` theo tên.</summary>
    public const string TenIndexUniqueLoDaAp = "UX_AddrUnitMappingImports_Tenant_SourceHash_Applied";

    public Guid? TenantId { get; private set; }

    public string SourceName { get; private set; } = default!;

    public string SourceHash { get; private set; } = default!;

    public string LegalBasis { get; private set; } = default!;

    public DateOnly EffectiveFrom { get; private set; }

    public DateTime ImportedAtUtc { get; private set; }

    public string ImportedBy { get; private set; } = default!;

    public ImportOutcome Outcome { get; private set; }

    /// <summary>Chỉ mã lỗi (không message); `null` khi `Applied`.</summary>
    public string? ErrorCode { get; private set; }

    public int SoNhomMoi { get; private set; }

    public int SoNhomThayThe { get; private set; }

    public int SoNhomGiuNguyen { get; private set; }

    public int SoDongThem { get; private set; }

    public int SoDongNgungHieuLuc { get; private set; }

    protected UnitMappingImport()
    {
    }

    public static UnitMappingImport Ghi(
        Guid id,
        string sourceName,
        string sourceHash,
        string legalBasis,
        DateOnly effectiveFrom,
        DateTime importedAtUtc,
        string importedBy,
        ImportOutcome outcome,
        string? errorCode,
        int soNhomMoi,
        int soNhomThayThe,
        int soNhomGiuNguyen,
        int soDongThem,
        int soDongNgungHieuLuc)
    {
        NormalizationGuards.DaDinhNghia(outcome, nameof(outcome));
        var maLoi = NormalizationGuards.TuyChon(errorCode, nameof(errorCode), DoDaiErrorCode);

        if ((outcome == ImportOutcome.Applied) != (maLoi is null))
        {
            throw new ArgumentException(
                "Lô Applied không có mã lỗi; lô bị từ chối bắt buộc có mã.", nameof(errorCode));
        }

        int[] soDem = [soNhomMoi, soNhomThayThe, soNhomGiuNguyen, soDongThem, soDongNgungHieuLuc];

        if (soDem.Any(x => x < 0) || (outcome != ImportOutcome.Applied && soDem.Any(x => x != 0)))
        {
            throw new ArgumentOutOfRangeException(
                nameof(soNhomMoi), "Số đếm không được âm; lô bị từ chối có số đếm 0.");
        }

        return new UnitMappingImport
        {
            Id = NormalizationGuards.KhacRong(id, nameof(id)),
            TenantId = null,
            SourceName = NormalizationGuards.BatBuoc(sourceName, nameof(sourceName), DoDaiSourceName),
            SourceHash = NormalizationGuards.Sha256Hex(sourceHash, nameof(sourceHash)),
            LegalBasis = NormalizationGuards.BatBuoc(legalBasis, nameof(legalBasis), DoDaiLegalBasis),
            EffectiveFrom = effectiveFrom,
            ImportedAtUtc = NormalizationGuards.Utc(importedAtUtc),
            ImportedBy = NormalizationGuards.BatBuoc(importedBy, nameof(importedBy), DoDaiImportedBy),
            Outcome = outcome,
            ErrorCode = maLoi,
            SoNhomMoi = soNhomMoi,
            SoNhomThayThe = soNhomThayThe,
            SoNhomGiuNguyen = soNhomGiuNguyen,
            SoDongThem = soDongThem,
            SoDongNgungHieuLuc = soDongNgungHieuLuc
        };
    }
}
