using Volo.Abp.DependencyInjection;

namespace eCommerce.Reporting;

/// <summary>
/// Bộ ghi ô doanh thu: bọc <see cref="TongHopBaoCaoService.ChayKhoangAsync"/>. Hàm đó tự xin khoá kỳ chốt, khoá ghi đơn hàng và tự
/// kiểm `0011`.
/// </summary>
[ExposeServices(typeof(IBoGhiO))]
public class BoGhiBanHang : IBoGhiO, ITransientDependency
{
    private readonly TongHopBaoCaoService _tongHop;

    public BoGhiBanHang(TongHopBaoCaoService tongHop)
    {
        _tongHop = tongHop;
    }

    public RepProjection Projection => RepProjection.BanHang;

    public async Task<long> GhiNgayAsync(DateOnly ngay, IReadOnlyList<KyDaChot> kyChot, Guid runId, CancellationToken ct)
        => await _tongHop.ChayKhoangAsync(ngay);
}
