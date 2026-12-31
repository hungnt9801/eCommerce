using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;

namespace eCommerce.Reporting;

/// <summary>
/// Bộ ghi ô vòng quay của `REP-003` (`REP-003-arch` §4.4, §5.4). Ô của ngày D là mọi kỳ có `PeriodEnd = D` (`D-723` (2)):
/// khoá ô, cổng `0011`, đọc nguồn, xoá theo `PeriodEnd`, chèn lại. Ngày không phải cuối kỳ nào ghi 0 dòng.
/// </summary>
[ExposeServices(typeof(IBoGhiO))]
public class BoGhiVongQuay : IBoGhiO, ITransientDependency
{
    private readonly DocVongQuay _nguon;
    private readonly IRepository<RptInventoryTurnover, Guid> _bang;
    private readonly ICongGhiVongQuay _chen;
    private readonly IKhoaBaoCao _khoa;
    private readonly IGuidGenerator _sinhId;
    private readonly ICurrentTenant _tenant;

    public BoGhiVongQuay(
        DocVongQuay nguon,
        IRepository<RptInventoryTurnover, Guid> bang,
        ICongGhiVongQuay chen,
        IKhoaBaoCao khoa,
        IGuidGenerator sinhId,
        ICurrentTenant tenant)
    {
        _nguon = nguon;
        _bang = bang;
        _chen = chen;
        _khoa = khoa;
        _sinhId = sinhId;
        _tenant = tenant;
    }

    public RepProjection Projection => RepProjection.VongQuay;

    public async Task<long> GhiNgayAsync(DateOnly ngay, IReadOnlyList<KyDaChot> kyChot, Guid runId, CancellationToken ct)
    {
        await _khoa.GiuOAsync(Projection, ngay, ct);

        // Chỉ xét ngày cuối kỳ: ngày đầu hay giữa kỳ đã chốt thì vẫn ghi (`D-723` (1)).
        LuatKyChot.ChanNeuDaChot(kyChot, ngay);

        // Đọc nguồn SAU khi giữ khoá ô (`D-579` (2)).
        var cacKy = await _nguon.TinhAsync(ngay, ct);
        var dong = cacKy
            .SelectMany(k => k.Dong.Select(x => new RptInventoryTurnover(_sinhId.Create(), _tenant.Id, k.Ky, x, runId)))
            .ToList();

        await _bang.DeleteDirectAsync(x => x.PeriodEnd == ngay, ct);
        await _chen.ChenAsync(dong, ct);

        return dong.Count;
    }
}
