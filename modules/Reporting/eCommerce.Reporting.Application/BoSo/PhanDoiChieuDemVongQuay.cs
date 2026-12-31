using Volo.Abp.DependencyInjection;

namespace eCommerce.Reporting;

/// <summary>
/// Vòng quay trong L3 (`REP-003-arch` §5.6): chỉ ngày làn vừa ghi và ngày lookback, không có tập ngày riêng. Đăng ký lớp này là
/// đủ để phép chiếu vào nhịp đối chiếu đêm.
/// </summary>
[ExposeServices(typeof(IPhanDoiChieuDem))]
public class PhanDoiChieuDemVongQuay : IPhanDoiChieuDem, ITransientDependency
{
    public RepProjection Projection => RepProjection.VongQuay;

    public Task<IReadOnlyList<DateOnly>> NgayThemAsync(BoiCanhDoiChieuDem boiCanh)
        => Task.FromResult<IReadOnlyList<DateOnly>>([]);
}
