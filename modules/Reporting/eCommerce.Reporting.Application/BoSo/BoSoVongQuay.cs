using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.Timing;

namespace eCommerce.Reporting;

/// <summary>
/// Bộ so vòng quay (`REP-003-arch` §5.6): mọi kỳ có `PeriodEnd` = ngày đang so, tính lại bằng đúng hàm của bộ ghi
/// (<see cref="DocVongQuay"/>). Cặp phải có mà chưa có dòng là lệch `SoDong`, một dòng mỗi kỳ (`D-723` (3)); ngày không phải
/// cuối kỳ nào là khớp.
/// </summary>
[ExposeServices(typeof(IBoSoO))]
public class BoSoVongQuay : IBoSoO, ITransientDependency
{
    private readonly DocVongQuay _nguon;
    private readonly IRepository<RptInventoryTurnover, Guid> _bang;
    private readonly IAsyncQueryableExecuter _chay;
    private readonly IClock _dongHo;
    private readonly IOptions<ReportingOptions> _tuyChon;

    public BoSoVongQuay(
        DocVongQuay nguon,
        IRepository<RptInventoryTurnover, Guid> bang,
        IAsyncQueryableExecuter chay,
        IClock dongHo,
        IOptions<ReportingOptions> tuyChon)
    {
        _nguon = nguon;
        _bang = bang;
        _chay = chay;
        _dongHo = dongHo;
        _tuyChon = tuyChon;
    }

    public RepProjection Projection => RepProjection.VongQuay;

    public async Task<KetQuaSoNgay> SoNgayAsync(
        DateOnly ngay, DateOnly denNgay, IReadOnlyList<KyDaChot> kyChot, CancellationToken ct = default)
    {
        // Ngày chưa hết thì kỳ kết thúc ở ngày đó chưa có dòng (`D-723` (4)).
        if (ngay >= NgayKinhDoanh.TuUtc(_dongHo.Now, _tuyChon.Value.GioLechUtc))
        {
            return KetQuaSoNgay.KhongSoDuoc;
        }

        var lech = new List<LechSo>();
        var cacKy = await _nguon.TinhAsync(ngay, ct);

        if (cacKy.Count > 0)
        {
            // Chiếu ra bản ghi, không theo dõi entity: một kỳ có hàng chục nghìn dòng.
            var q = await _bang.GetQueryableAsync();
            var daLuu = await _chay.ToListAsync(
                q.Where(x => x.PeriodEnd == ngay).Select(x => new
                {
                    x.PeriodStart,
                    Dong = new DongVongQuay(
                        x.WarehouseId, x.Sku, x.OpeningQty, x.ClosingQty, x.AverageQty, x.CogsAmount, x.OpeningValueAmount,
                        x.ClosingValueAmount, x.TurnoverRatio, x.DaysOfInventory, x.MovementClass, x.CoveredDays)
                }),
                ct);
            var theoKy = daLuu.ToLookup(x => x.PeriodStart, x => x.Dong);

            foreach (var ky in cacKy)
            {
                So(lech, ky, theoKy[ky.Ky.Tu].ToDictionary(x => (x.KhoId, x.Sku)));
            }
        }

        return KetQuaSoNgay.DaSo(lech, RepMismatchKind.SoDong, RepMismatchKind.SoLuong, RepMismatchKind.GiaTri);
    }

    private void So(List<LechSo> lech, KyDaTinh ky, Dictionary<(Guid, string), DongVongQuay> daLuu)
    {
        var soCo = 0;

        foreach (var x in ky.Dong)
        {
            if (!daLuu.Remove((x.KhoId, x.Sku), out var co))
            {
                continue;
            }

            soCo++;
            SoDong(ky.Ky, x.KhoId, x.Sku, x, co);
        }

        if (soCo != ky.Dong.Count)
        {
            lech.Add(new LechSo(Projection, RepMismatchKind.SoDong, ky.Ky.TienTo, ky.Dong.Count, soCo));
        }

        // Dòng đang lưu mà nguồn không còn cặp đó.
        foreach (var x in daLuu.Values.OrderBy(x => x.KhoId).ThenBy(x => x.Sku, StringComparer.Ordinal))
        {
            SoDong(ky.Ky, x.KhoId, x.Sku, null, x);
        }

        void SoDong(KyVongQuay k, Guid kho, string sku, DongVongQuay? nguon, DongVongQuay co)
        {
            Cot(RepMismatchKind.SoLuong, nameof(DongVongQuay.OpeningQty), nguon?.OpeningQty, co.OpeningQty);
            Cot(RepMismatchKind.SoLuong, nameof(DongVongQuay.ClosingQty), nguon?.ClosingQty, co.ClosingQty);
            Cot(RepMismatchKind.SoLuong, nameof(DongVongQuay.AverageQty), nguon?.AverageQty, co.AverageQty);
            Cot(RepMismatchKind.SoLuong, nameof(DongVongQuay.CoveredDays), nguon?.CoveredDays, co.CoveredDays);
            Cot(RepMismatchKind.GiaTri, nameof(DongVongQuay.CogsAmount), nguon?.CogsAmount, co.CogsAmount);
            Cot(RepMismatchKind.GiaTri, nameof(DongVongQuay.OpeningValueAmount), nguon?.OpeningValueAmount, co.OpeningValueAmount);
            Cot(RepMismatchKind.GiaTri, nameof(DongVongQuay.ClosingValueAmount), nguon?.ClosingValueAmount, co.ClosingValueAmount);
            Cot(RepMismatchKind.GiaTri, nameof(DongVongQuay.TurnoverRatio), nguon?.TurnoverRatio, co.TurnoverRatio);
            Cot(RepMismatchKind.GiaTri, nameof(DongVongQuay.DaysOfInventory), nguon?.DaysOfInventory, co.DaysOfInventory);

            // D-752: chỉ so lớp khi số ngày tồn tính lại trống; có số thì lớp phụ thuộc Setting ngưỡng, không so.
            if (nguon is { DaysOfInventory: null })
            {
                Cot(RepMismatchKind.GiaTri, nameof(DongVongQuay.MovementClass), (int)nguon.MovementClass, (int)co.MovementClass);
            }

            // Hai vế cùng trống ⇒ khớp; đúng một vế trống ⇒ lệch, không đổi vế trống thành `0`.
            void Cot(RepMismatchKind loai, string cot, decimal? a, decimal? b)
            {
                var khop = a is { } x && b is { } y ? decimal.Compare(x, y) == 0 : a is null && b is null;

                if (!khop)
                {
                    lech.Add(new LechSo(Projection, loai, $"{k.TienTo}:{kho:N}:{sku}:{cot}", a, b));
                }
            }
        }
    }
}
