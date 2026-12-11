using eCommerce.Address;
using eCommerce.HttpApi.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc;

namespace eCommerce.HttpApi.Controllers;

/// <summary>
/// **`ADDR-003`** — bề mặt `/api/v1/address-normalization/**` (**đúng 8 route**) cho màn xác nhận địa chỉ và màn
/// nạp ánh xạ (`D-482`). `normalize` **không** mở ở v1 (không màn nào gọi).
/// <para>
/// Quyền mỗi action bằng đúng quyền của method app service cùng tên. Class chỉ đòi đăng nhập vì CSKH chỉ có
/// `Normalization.Review` (`D-471`). Controller không đụng repository; lỗi nghiệp vụ do Host map HTTP.
/// </para>
/// </summary>
[ApiController]
[Route("api/v1/address-normalization")]
[Authorize]
public class AddressNormalizationController : AbpControllerBase
{
    private readonly IAddressNormalizationAppService _chuanHoa;

    public AddressNormalizationController(IAddressNormalizationAppService chuanHoa)
        => _chuanHoa = chuanHoa;

    [HttpGet("review-queue")]
    [Authorize(eCommerceConsts.Permissions.Addresses.NormalizationReview)]
    public async Task<ApiPage<AddressReviewDto>> GetReviewQueueAsync([FromQuery] AddressReviewQueueQuery input)
    {
        var (page, pageSize, skipCount, maxResultCount) =
            AddressApiPaging.ChuanHoa(input.Page, input.PageSize);

        var result = await _chuanHoa.GetReviewQueueAsync(new GetAddressReviewQueueInput
        {
            Status = input.Status,
            ReasonCode = input.ReasonCode,
            TuNgayUtc = input.TuNgayUtc,
            DenNgayUtc = input.DenNgayUtc,
            SourceEntityType = input.SourceEntityType,
            SkipCount = skipCount,
            MaxResultCount = maxResultCount
        });

        return new ApiPage<AddressReviewDto>(result.Items, result.TotalCount, page, pageSize);
    }

    [HttpGet("candidates")]
    [Authorize(eCommerceConsts.Permissions.Addresses.NormalizationReview)]
    public Task<IReadOnlyList<AddressCandidateDto>> GetCandidatesAsync([FromQuery] Guid reviewLedgerId)
        => _chuanHoa.GetCandidatesAsync(reviewLedgerId);

    [HttpGet("review-wards")]
    [Authorize(eCommerceConsts.Permissions.Addresses.NormalizationReview)]
    public Task<IReadOnlyList<ReviewWardDto>> GetReviewWardsAsync([FromQuery] string provinceCode)
        => _chuanHoa.GetReviewWardsAsync(provinceCode);

    [HttpPost("confirm")]
    [Authorize(eCommerceConsts.Permissions.Addresses.NormalizationReview)]
    public Task<AddressReviewDto> ConfirmAsync([FromBody] ConfirmAddressReviewDto input)
        => _chuanHoa.ConfirmAsync(input);

    [HttpPost("reject")]
    [Authorize(eCommerceConsts.Permissions.Addresses.NormalizationReview)]
    public Task<AddressReviewDto> RejectAsync([FromBody] RejectAddressReviewDto input)
        => _chuanHoa.RejectAsync(input);

    [HttpPost("import-unit-mappings")]
    [Authorize(eCommerceConsts.Permissions.Addresses.UnitMappingImport)]
    public Task<UnitMappingImportDto> ImportUnitMappingsAsync([FromBody] ImportUnitMappingsDto input)
        => _chuanHoa.ImportUnitMappingsAsync(input);

    [HttpGet("unit-mapping-imports")]
    [Authorize(eCommerceConsts.Permissions.Addresses.MappingView)]
    public async Task<ApiPage<UnitMappingImportDto>> GetUnitMappingImportsAsync(
        [FromQuery] UnitMappingImportListQuery input)
    {
        var (page, pageSize, skipCount, maxResultCount) =
            AddressApiPaging.ChuanHoa(input.Page, input.PageSize);

        var result = await _chuanHoa.GetUnitMappingImportsAsync(new GetUnitMappingImportsInput
        {
            SkipCount = skipCount,
            MaxResultCount = maxResultCount
        });

        return new ApiPage<UnitMappingImportDto>(result.Items, result.TotalCount, page, pageSize);
    }

    [HttpGet("mappings")]
    [Authorize(eCommerceConsts.Permissions.Addresses.MappingView)]
    public async Task<ApiPage<AddressMappingDto>> GetMappingsAsync([FromQuery] AddressMappingListQuery input)
    {
        var (page, pageSize, skipCount, maxResultCount) =
            AddressApiPaging.ChuanHoa(input.Page, input.PageSize);

        var result = await _chuanHoa.GetMappingsAsync(new GetAddressMappingsDto
        {
            FromSchemaVersion = input.FromSchemaVersion,
            ToSchemaVersion = input.ToSchemaVersion,
            FromLevel = input.FromLevel,
            FromCode = input.FromCode,
            IncludeInactive = input.IncludeInactive,
            SkipCount = skipCount,
            MaxResultCount = maxResultCount
        });

        return new ApiPage<AddressMappingDto>(result.Items, result.TotalCount, page, pageSize);
    }
}

/// <summary>Lọc + phân trang của `GET …/review-queue`. Thứ tự cố định: mới nhất trước.</summary>
public sealed class AddressReviewQueueQuery
{
    /// <summary>`Pending` (mặc định) | `Confirmed` | `Rejected` | `Expired`.</summary>
    public string? Status { get; set; }

    public string? ReasonCode { get; set; }

    public DateTime? TuNgayUtc { get; set; }

    public DateTime? DenNgayUtc { get; set; }

    public string? SourceEntityType { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = AddressApiPaging.PageSizeMacDinh;
}

/// <summary>Phân trang của `GET …/unit-mapping-imports`. Thứ tự cố định: mới nhất trước.</summary>
public sealed class UnitMappingImportListQuery
{
    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = AddressApiPaging.PageSizeMacDinh;
}

/// <summary>Lọc + phân trang của `GET …/mappings`.</summary>
public sealed class AddressMappingListQuery
{
    public int? FromSchemaVersion { get; set; }

    public int? ToSchemaVersion { get; set; }

    public int? FromLevel { get; set; }

    public string? FromCode { get; set; }

    public bool IncludeInactive { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = AddressApiPaging.PageSizeMacDinh;
}

/// <summary>Chuẩn hoá phân trang — cùng mặc định/trần với các controller `/api/v1` khác.</summary>
internal static class AddressApiPaging
{
    internal const int PageSizeMacDinh = 50;
    internal const int PageSizeToiDa = 200;

    internal static (int Page, int PageSize, int SkipCount, int MaxResultCount) ChuanHoa(int page, int pageSize)
    {
        var trang = page < 1 ? 1 : page;
        var coTrang = pageSize is < 1 or > PageSizeToiDa ? PageSizeMacDinh : pageSize;
        return (trang, coTrang, (trang - 1) * coTrang, coTrang);
    }
}
