using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Auditing;

namespace eCommerce.Address;

/// <summary>Chế độ chuẩn hoá in-process (`D-98`). Mặc định `Strict` ⇒ quên truyền thì NÉM.</summary>
public enum AddressNormalizationMode
{
    /// <summary>Mọi ca cần người xác nhận ⇒ NÉM `0302`; không tạo/đổi gì.</summary>
    Strict = 0,

    /// <summary>Ca mơ hồ ⇒ trả `NeedsReview` và vào hàng đợi.</summary>
    CreateReview = 1
}

public enum AddressNormalizationStatus
{
    Normalized = 0,
    NeedsReview = 1,
    InvalidInput = 2,
    Unresolvable = 3
}

/// <summary>Đầu vào chuẩn hoá in-process (`ADDR-003` §6.1).</summary>
/// <param name="IdempotencyKey">Khoá **ổn định** (BR-10).</param>
public sealed record AddressInput(
    string? RawText,
    string? LegacyProvinceCode,
    string? LegacyDistrictCode,
    string? LegacyWardCode,
    string? StreetLine,
    string IdempotencyKey,
    string SourceEntityType,
    Guid SourceEntityId);

/// <summary>
/// Thứ **duy nhất** được serialize vào `InputSnapshot` của ledger (`D-101`, `D-105`): mã + tên cũ,
/// **không** chuỗi tự do.
/// </summary>
public sealed record AddressInputSnapshot(
    string? LegacyProvinceCode,
    string? LegacyProvinceName,
    string? LegacyDistrictCode,
    string? LegacyDistrictName,
    string? LegacyWardCode,
    string? LegacyWardName);

/// <summary>
/// Ứng viên 2 cấp (`D-461`, `D-462`): `Level = 1` ⇔ `WardCode`/`WardName` đều `null`;
/// `Level = 2` ⇔ cả hai khác rỗng. `MappingKind = null` ⇔ `LegalBasis = null` (ứng viên gợi ý theo tên, không
/// có dòng ánh xạ ⇒ `CoverageNote` cũng `null`, `D-465`). Vi phạm ⇒ NÉM khi dựng (lỗi lập trình).
/// </summary>
public sealed record AddressCandidateDto
{
    public AddressCandidateDto(
        string provinceCode,
        string provinceName,
        string? wardCode,
        string? wardName,
        string? mappingKind,
        string? coverageNote,
        string? legalBasis,
        int level)
    {
        var hopLe = level switch
        {
            1 => wardCode is null && wardName is null,
            2 => !string.IsNullOrWhiteSpace(wardCode) && !string.IsNullOrWhiteSpace(wardName),
            _ => false
        };

        if (!hopLe)
        {
            throw new ArgumentException(
                "Level = 1 thì không có xã (null); Level = 2 thì bắt buộc có mã và tên xã.", nameof(level));
        }

        if (mappingKind is null
                ? legalBasis is not null || coverageNote is not null
                : string.IsNullOrWhiteSpace(legalBasis))
        {
            throw new ArgumentException(
                "Không có ánh xạ thì không có căn cứ/ghi chú (null); có ánh xạ thì bắt buộc có căn cứ.",
                nameof(legalBasis));
        }

        ProvinceCode = provinceCode;
        ProvinceName = provinceName;
        WardCode = wardCode;
        WardName = wardName;
        MappingKind = mappingKind;
        CoverageNote = coverageNote;
        LegalBasis = legalBasis;
        Level = level;
    }

    public string ProvinceCode { get; }

    public string ProvinceName { get; }

    public string? WardCode { get; }

    public string? WardName { get; }

    public string? MappingKind { get; }

    public string? CoverageNote { get; }

    public string? LegalBasis { get; }

    public int Level { get; }
}

public sealed record AddressNormalizationResult(
    AddressNormalizationStatus Status,
    DiaChiSnapshotDto? Normalized,
    IReadOnlyList<AddressCandidateDto> Candidates,
    string? ReasonCode,
    int? SchemaVersion,
    Guid? MappingImportId);

/// <summary>Cổng in-process cho module khác — không phụ thuộc EF/HTTP.</summary>
public interface IAddressNormalizer
{
    Task<AddressNormalizationResult> NormalizeAsync(
        AddressInput input, AddressNormalizationMode mode, CancellationToken ct = default);

    /// <summary>2 cấp → 3 cấp: **chỉ** đọc lại snapshot; thiếu ⇒ NÉM `0305` (BR-04).</summary>
    Task<DiaChiSnapshotDto> ToThreeLevelAsync(DiaChiSnapshotDto address, CancellationToken ct = default);
}

/// <summary>Mặt HTTP của chuẩn hoá địa chỉ (`ADDR-003` §6.2).</summary>
public interface IAddressNormalizationAppService : IApplicationService
{
    Task<AddressNormalizationResultDto> NormalizeAsync(NormalizeAddressDto input);

    Task<PagedResultDto<AddressReviewDto>> GetReviewQueueAsync(GetAddressReviewQueueInput input);

    Task<IReadOnlyList<AddressCandidateDto>> GetCandidatesAsync(Guid reviewLedgerId);

    /// <summary>Xã chọn được khi xác nhận ứng viên cấp tỉnh (`D-458`, `D-482`).</summary>
    Task<IReadOnlyList<ReviewWardDto>> GetReviewWardsAsync(string provinceCode);

    Task<AddressReviewDto> ConfirmAsync(ConfirmAddressReviewDto input);

    Task<AddressReviewDto> RejectAsync(RejectAddressReviewDto input);

    Task<UnitMappingImportDto> ImportUnitMappingsAsync(ImportUnitMappingsDto input);

    Task<PagedResultDto<AddressMappingDto>> GetMappingsAsync(GetAddressMappingsDto input);

    Task<PagedResultDto<UnitMappingImportDto>> GetUnitMappingImportsAsync(GetUnitMappingImportsInput input);
}

/// <summary>Body của `POST normalize` — **không** có `mode` (`D-98`); khoá nằm ở header `Idempotency-Key`.</summary>
public class NormalizeAddressDto
{
    /// <summary>Chuỗi tự do — không vào `Parameters` của audit log (`D-467`).</summary>
    [DisableAuditing]
    public string? RawText { get; set; }

    public string? LegacyProvinceCode { get; set; }

    public string? LegacyDistrictCode { get; set; }

    public string? LegacyWardCode { get; set; }

    [DisableAuditing]
    public string? StreetLine { get; set; }

    [Required]
    [StringLength(32)]
    public string SourceEntityType { get; set; } = default!;

    public Guid SourceEntityId { get; set; }
}

/// <summary>Kết quả trả qua HTTP — enum ở biên trả dạng chuỗi tên.</summary>
public class AddressNormalizationResultDto
{
    public string Status { get; set; } = default!;

    public DiaChiSnapshotDto? Normalized { get; set; }

    public List<AddressCandidateDto> Candidates { get; set; } = [];

    public string? ReasonCode { get; set; }

    public int? SchemaVersion { get; set; }

    public Guid? MappingImportId { get; set; }
}

public class GetAddressReviewQueueInput : PagedAndSortedResultRequestDto
{
    /// <summary>`Pending` (mặc định) / `Confirmed` / `Rejected` / `Expired` — suy ra từ ledger.</summary>
    public string? Status { get; set; }

    public string? ReasonCode { get; set; }

    public DateTime? TuNgayUtc { get; set; }

    public DateTime? DenNgayUtc { get; set; }

    public string? SourceEntityType { get; set; }
}

public class AddressReviewDto
{
    public Guid ReviewLedgerId { get; set; }

    public string SourceEntityType { get; set; } = default!;

    public Guid SourceEntityId { get; set; }

    public string Status { get; set; } = default!;

    public string? ReasonCode { get; set; }

    public DateTime OccurredAtUtc { get; set; }

    public DateTime? ReviewDeadlineUtc { get; set; }

    public AddressInputSnapshot InputSnapshot { get; set; } = default!;

    public string? RawText { get; set; }

    public string? StreetLine { get; set; }

    /// <summary>`CoChuoi` / `DaXoa` / `KhongCo` — chỉ ở DTO, không lưu (`D-453`).</summary>
    public string TrangThaiChuoiTuDo { get; set; } = default!;

    /// <summary>
    /// Tên trạng thái hiện hành của địa chỉ nguồn lúc dựng DTO; `null` khi không đọc được địa chỉ nguồn. Chỉ ở DTO,
    /// không lưu (`D-483`).
    /// </summary>
    public string? TrangThaiDiaChiNguon { get; set; }

    /// <summary>
    /// `true` ⇔ xác nhận mà không gửi `streetLine` sẽ bị `0105` (địa chỉ nguồn thô, không có sẵn số nhà). Chỉ ở DTO
    /// (`D-483`).
    /// </summary>
    public bool CanNhapSoNhaDuong { get; set; }

    public List<AddressCandidateDto> Candidates { get; set; } = [];

    public Guid? ResultAddressId { get; set; }
}

/// <summary>
/// `ChosenProvinceCode` bắt buộc khi xác nhận ứng viên cấp tỉnh (`D-458`). `StreetLine` = số nhà, đường người xác
/// nhận nhập; bắt buộc khi địa chỉ nguồn còn thô và đầu vào không có (`D-469`); không vào audit log (`D-467`).
/// </summary>
public sealed record ConfirmAddressReviewDto(
    Guid ReviewLedgerId,
    string ChosenWardCode,
    string? ChosenProvinceCode,
    [property: DisableAuditing] string? StreetLine = null);

public class RejectAddressReviewDto
{
    public Guid ReviewLedgerId { get; set; }

    [Required]
    [StringLength(2048)]
    public string Reason { get; set; } = default!;
}

public class ImportUnitMappingsDto
{
    [Required]
    [StringLength(128)]
    public string SourceName { get; set; } = default!;

    [Required]
    [StringLength(512)]
    public string LegalBasis { get; set; } = default!;

    public DateOnly EffectiveFrom { get; set; }

    [Required]
    [StringLength(64, MinimumLength = 64)]
    public string FileSha256 { get; set; } = default!;

    /// <summary>Nội dung tệp — không vào `Parameters` của audit log; vết tệp là `FileSha256` (`D-475`).</summary>
    [Required]
    [DisableAuditing]
    public string ContentBase64 { get; set; } = default!;
}

public class UnitMappingImportDto
{
    public Guid Id { get; set; }

    public string SourceName { get; set; } = default!;

    public string SourceHash { get; set; } = default!;

    public string LegalBasis { get; set; } = default!;

    public DateOnly EffectiveFrom { get; set; }

    public DateTime ImportedAtUtc { get; set; }

    public string ImportedBy { get; set; } = default!;

    public string Outcome { get; set; } = default!;

    public string? ErrorCode { get; set; }

    public int SoNhomMoi { get; set; }

    public int SoNhomThayThe { get; set; }

    public int SoNhomGiuNguyen { get; set; }

    public int SoDongThem { get; set; }

    public int SoDongNgungHieuLuc { get; set; }

    /// <summary>Số dòng của lô trả lại đã không còn hiệu lực (UI cảnh báo, `D-100`).</summary>
    public int SoDongKhongConHieuLuc { get; set; }
}

public class GetAddressMappingsDto : PagedAndSortedResultRequestDto
{
    public int? FromSchemaVersion { get; set; }

    public int? ToSchemaVersion { get; set; }

    public int? FromLevel { get; set; }

    public string? FromCode { get; set; }

    /// <summary>`true` = kèm dòng đã ngưng hiệu lực (lịch sử).</summary>
    public bool IncludeInactive { get; set; }
}

public class AddressMappingDto
{
    public Guid Id { get; set; }

    public Guid ImportId { get; set; }

    public int FromSchemaVersion { get; set; }

    public int ToSchemaVersion { get; set; }

    public int FromLevel { get; set; }

    public int ToLevel { get; set; }

    public string FromCode { get; set; } = default!;

    public string ToCode { get; set; } = default!;

    public string MappingKind { get; set; } = default!;

    public string? CoverageNote { get; set; }

    public string LegalBasis { get; set; } = default!;

    public bool IsActive { get; set; }

    public Guid? SupersededByImportId { get; set; }
}

/// <summary>Một xã chọn được cho review; `ParentCode` = mã tỉnh.</summary>
public sealed record ReviewWardDto(string Code, string Name, string ParentCode);

public class GetUnitMappingImportsInput : PagedAndSortedResultRequestDto
{
}
