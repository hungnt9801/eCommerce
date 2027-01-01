using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;

namespace eCommerce.Reporting;

/// <summary>
/// Bộ ghi ô hiệu suất kênh của `REP-003` (`REP-003-arch` §4.4, §5.5): khoá ô, cổng `0011`, đọc nguồn, thay cả ô ngày. Ngày không
/// còn gì ở cả hai nhóm thì ô bị xoá và không chèn lại (`D-720` (3)).
/// </summary>
[ExposeServices(typeof(IBoGhiO), typeof(IXoaChiTietNgay))]
public class BoGhiHieuSuatKenh : IBoGhiO, IXoaChiTietNgay, ITransientDependency
{
    private readonly DocOKenh _nguon;
    private readonly IRepository<RptChannelDailyPerformance, Guid> _o;
    private readonly IKhoaBaoCao _khoa;
    private readonly IGuidGenerator _sinhId;
    private readonly ICurrentTenant _tenant;
    private readonly IClock _dongHo;

    public BoGhiHieuSuatKenh(
        DocOKenh nguon,
        IRepository<RptChannelDailyPerformance, Guid> o,
        IKhoaBaoCao khoa,
        IGuidGenerator sinhId,
        ICurrentTenant tenant,
        IClock dongHo)
    {
        _nguon = nguon;
        _o = o;
        _khoa = khoa;
        _sinhId = sinhId;
        _tenant = tenant;
        _dongHo = dongHo;
    }

    public RepProjection Projection => RepProjection.HieuSuatKenh;

    public async Task<long> GhiNgayAsync(DateOnly ngay, IReadOnlyList<KyDaChot> kyChot, Guid runId, CancellationToken ct)
    {
        await _khoa.GiuOAsync(Projection, ngay, ct);
        LuatKyChot.ChanNeuDaChot(kyChot, ngay);

        // Đọc nguồn SAU khi giữ khoá ô (`D-579` (2)).
        var so = await _nguon.TinhAsync(ngay, kyChot, ct);
        var lucUtc = _dongHo.Now.ToUniversalTime();
        var dong = so.Select(x => new RptChannelDailyPerformance(_sinhId.Create(), _tenant.Id, ngay, x, lucUtc, runId)).ToList();

        await XoaNgayAsync(ngay, ct);

        if (dong.Count > 0)
        {
            await _o.InsertManyAsync(dong, cancellationToken: ct);
        }

        return dong.Count;
    }

    public Task XoaNgayAsync(DateOnly ngay, CancellationToken ct) => _o.DeleteDirectAsync(x => x.BusinessDate == ngay, ct);
}
