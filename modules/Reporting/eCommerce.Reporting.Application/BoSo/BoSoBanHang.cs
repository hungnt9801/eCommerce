using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;

namespace eCommerce.Reporting;

/// <summary>Bộ so doanh thu: số dòng, số chứng từ, doanh thu.</summary>
[ExposeServices(typeof(IBoSoO))]
public class BoSoBanHang : IBoSoO, ITransientDependency
{
    private readonly TongHopBaoCaoService _tongHop;
    private readonly IReadOnlyRepository<RptAggDailySales, Guid> _agg;
    private readonly IRepository<RptFactSalesLine, Guid> _fact;
    private readonly IAsyncQueryableExecuter _chay;

    public BoSoBanHang(
        TongHopBaoCaoService tongHop,
        IReadOnlyRepository<RptAggDailySales, Guid> agg,
        IRepository<RptFactSalesLine, Guid> fact,
        IAsyncQueryableExecuter chay)
    {
        _tongHop = tongHop;
        _agg = agg;
        _fact = fact;
        _chay = chay;
    }

    public RepProjection Projection => RepProjection.BanHang;

    public async Task<KetQuaSoNgay> SoNgayAsync(
        DateOnly ngay, DateOnly denNgay, IReadOnlyList<KyDaChot> kyChot, CancellationToken ct = default)
    {
        var nguon = await _tongHop.TinhNgayNguonAsync(ngay, kyChot);

        var agg = await _agg.GetListAsync(x => x.BusinessDate == ngay, cancellationToken: ct);

        var factQ = await _fact.GetQueryableAsync();
        var soDongReadModel = await _chay.CountAsync(factQ.Where(x => x.BusinessDate == ngay), ct);

        var lech = SoDoiChieu.KiemNgay(
            Projection,
            ngay,
            nguon.TongHop.Sum(x => x.DoanhThu),
            agg.Sum(x => x.Revenue),
            nguon.Dong.Count,
            soDongReadModel,
            nguon.TongHop.Sum(x => x.SoChungTu),
            agg.Sum(x => x.DocumentCount));

        return KetQuaSoNgay.DaSo(lech, RepMismatchKind.SoDong, RepMismatchKind.SoChungTu, RepMismatchKind.DoanhThu);
    }
}
