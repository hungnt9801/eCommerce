using Volo.Abp.Auditing;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace eCommerce.Reporting;

/// <summary>
/// **MỐC CỦA MỘT LÀN TỔNG HỢP `REP-003`**, một dòng cho mỗi (tenant, phép chiếu) — `REP-003-arch` §5.2. Tách khỏi
/// `RptWatermarks` vì cột nguồn ở đó lộ ra bộ lọc doanh thu của `REP-002`.
/// </summary>
public class RptLaneMark : Entity<Guid>, IMultiTenant, IHasCreationTime
{
    public Guid? TenantId { get; protected set; }

    public RepProjection Projection { get; protected set; }

    /// <summary>Giờ BẮT ĐẦU của nhịp thành công gần nhất, lấy trước khi đọc nguồn.</summary>
    public DateTime? ReadThroughUtc { get; protected set; }

    /// <summary>Giờ KẾT THÚC của nhịp thành công gần nhất.</summary>
    public DateTime? LastSuccessAtUtc { get; protected set; }

    public DateTime CreationTime { get; protected set; }

    protected RptLaneMark() { }

    public RptLaneMark(Guid id, Guid? tenantId, RepProjection projection, DateTime taoLucUtc) : base(id)
    {
        TenantId = tenantId;
        Projection = projection;
        CreationTime = taoLucUtc;
    }

    /// <summary>Ghi hai mốc của một nhịp thành công (kể cả nhịp không có ngày nào phải tính).</summary>
    public void GhiNhanThanhCong(DateTime batDauUtc, DateTime ketThucUtc)
    {
        ReadThroughUtc = batDauUtc;
        LastSuccessAtUtc = ketThucUtc;
    }
}
