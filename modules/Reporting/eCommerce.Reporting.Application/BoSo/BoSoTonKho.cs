using eCommerce.Inventory;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.Timing;

namespace eCommerce.Reporting;

/// <summary>Bộ so ảnh tồn kho: ảnh là trạng thái HIỆN TẠI nên chỉ so được hôm nay (`D-47` ⑦).</summary>
[ExposeServices(typeof(IBoSoO))]
public class BoSoTonKho : IBoSoO, ITransientDependency
{
    private readonly IRepository<RptFactInventorySnapshot, Guid> _anhTonKho;
    private readonly IRepository<InventoryItem, Guid> _tonKho;
    private readonly IClock _dongHo;
    private readonly IOptions<ReportingOptions> _tuyChon;
    private readonly IAsyncQueryableExecuter _chay;

    public BoSoTonKho(
        IRepository<RptFactInventorySnapshot, Guid> anhTonKho,
        IRepository<InventoryItem, Guid> tonKho,
        IClock dongHo,
        IOptions<ReportingOptions> tuyChon,
        IAsyncQueryableExecuter chay)
    {
        _anhTonKho = anhTonKho;
        _tonKho = tonKho;
        _dongHo = dongHo;
        _tuyChon = tuyChon;
        _chay = chay;
    }

    public RepProjection Projection => RepProjection.TonKho;

    public async Task<KetQuaSoNgay> SoNgayAsync(
        DateOnly ngay, DateOnly denNgay, IReadOnlyList<KyDaChot> kyChot, CancellationToken ct = default)
    {
        if (ngay != NgayKinhDoanh.TuUtc(_dongHo.Now, _tuyChon.Value.GioLechUtc))
        {
            return KetQuaSoNgay.KhongSoDuoc;
        }

        var anhQ = await _anhTonKho.GetQueryableAsync();
        var soAnhReadModel = await _chay.CountAsync(anhQ.Where(x => x.SnapshotDate == ngay), ct);

        var tonQ = await _tonKho.GetQueryableAsync();
        var soAnhNguon = await _chay.CountAsync(tonQ, ct);

        // 🚨 Ảnh tồn kho là phép ĐẾM ⇒ truyền qua `anhTonKhoNguon/anhTonKhoReadModel` để phát đúng
        // `MismatchKind.AnhTonKho` (3, §5.2.5) và `Delta` = read-model − nguồn. Nhét vào `soDong*` thì
        // kind là `SoDong` (0) và `Expected/Actual` bị ghi 0 ⇒ loại 3 KHÔNG BAO GIỜ xuất hiện.
        var lech = SoDoiChieu.KiemNgay(Projection, ngay, 0m, 0m, 0, 0, 0, 0, soAnhNguon, soAnhReadModel);

        return KetQuaSoNgay.DaSo(lech, RepMismatchKind.AnhTonKho);
    }
}
