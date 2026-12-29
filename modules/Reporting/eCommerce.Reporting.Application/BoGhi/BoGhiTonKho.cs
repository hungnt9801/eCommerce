using Volo.Abp.DependencyInjection;

namespace eCommerce.Reporting;

/// <summary>
/// Bộ ghi ảnh tồn kho: bọc <see cref="TongHopBaoCaoService.ChupTonKhoAsync"/>. Hàm đó tự xin khoá kỳ chốt và tự kiểm `0011`.
/// </summary>
[ExposeServices(typeof(IBoGhiO))]
public class BoGhiTonKho : IBoGhiO, ITransientDependency
{
    private readonly TongHopBaoCaoService _tongHop;

    public BoGhiTonKho(TongHopBaoCaoService tongHop)
    {
        _tongHop = tongHop;
    }

    public RepProjection Projection => RepProjection.TonKho;

    public async Task<long> GhiNgayAsync(DateOnly ngay, IReadOnlyList<KyDaChot> kyChot, Guid runId, CancellationToken ct)
        => await _tongHop.ChupTonKhoAsync(ngay);
}
