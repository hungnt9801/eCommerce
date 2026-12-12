namespace eCommerce.HttpApi.Controllers;

/// <summary>Tham số `GET /api/v1/loyalty/ledger` — phân trang kiểu `/api/v1` (`page`/`pageSize`) + `customerId` (admin/CSKH).</summary>
public sealed class LoyaltyLedgerQuery
{
    public Guid CustomerId { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = LoyaltyApiPaging.PageSizeMacDinh;

    /// <summary>`OccurredAtUtc asc` | `OccurredAtUtc desc` (mặc định giảm dần) — chuyển nguyên văn cho app service (whitelist ở đó).</summary>
    public string? Sort { get; set; }
}

/// <summary>Tham số `GET /api/v1/loyalty/adjustments`.</summary>
public sealed class LoyaltyAdjustmentsQuery
{
    /// <summary>Tên `LoyaltyAdjustmentStatus` (`PendingApproval`/`Approved`/`Rejected`/`Applied`/`Cancelled`); bỏ trống = tất cả.</summary>
    public string? Status { get; set; }

    public Guid? CustomerId { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = LoyaltyApiPaging.PageSizeMacDinh;

    /// <summary>`CreationTime asc` | `CreationTime desc` (mặc định giảm dần).</summary>
    public string? Sort { get; set; }
}

/// <summary>Chuẩn hoá phân trang của lớp `/api/v1` — cùng mặc định/trần với `PromotionApiPaging`/`NotificationApiPaging`.</summary>
internal static class LoyaltyApiPaging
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
