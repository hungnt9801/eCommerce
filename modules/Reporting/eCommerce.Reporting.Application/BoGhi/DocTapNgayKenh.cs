using eCommerce.Sales.Reporting;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;

namespace eCommerce.Reporting;

/// <summary>
/// Đọc năm phần của <see cref="TapNgayKenh"/> cho một cửa sổ (`REP-003-arch` §5.5). Làn dùng <see cref="TapKenh.Ghi"/>, đối chiếu
/// đêm dùng <see cref="TapKenh.ChiSo"/> với cửa sổ của nó. Chỉ đọc, không khoá; bên gọi mở UoW.
/// </summary>
public class DocTapNgayKenh : ITransientDependency
{
    private readonly IRepository<RptAggDailySales, Guid> _gop;
    private readonly IRepository<RptChannelDailyPerformance, Guid> _o;
    private readonly IRepository<RptFactSalesLine, Guid> _fact;
    private readonly IRepository<RepPeriodClose, Guid> _ky;
    private readonly IAsyncQueryableExecuter _chay;
    private readonly IOrderReportReader _don;
    private readonly DocTienHoan _tienHoan;
    private readonly IOptions<ReportingOptions> _tuyChon;

    public DocTapNgayKenh(
        IRepository<RptAggDailySales, Guid> gop,
        IRepository<RptChannelDailyPerformance, Guid> o,
        IRepository<RptFactSalesLine, Guid> fact,
        IRepository<RepPeriodClose, Guid> ky,
        IAsyncQueryableExecuter chay,
        IOrderReportReader don,
        DocTienHoan tienHoan,
        IOptions<ReportingOptions> tuyChon)
    {
        _gop = gop;
        _o = o;
        _fact = fact;
        _ky = ky;
        _chay = chay;
        _don = don;
        _tienHoan = tienHoan;
        _tuyChon = tuyChon;
    }

    /// <param name="dauUtc">Đầu cửa sổ đọc lại theo giờ ghi của nguồn (§5.2), `Kind = Utc`.</param>
    /// <param name="cuoiUtc">Cuối cửa sổ, không gồm; `Kind = Utc`.</param>
    /// <param name="kyChot">Mọi kỳ `DaChot` của tenant.</param>
    /// <exception cref="Volo.Abp.BusinessException">`0005` có khoản hoàn sai dữ liệu liên quan tới cửa sổ hoặc kỳ vừa đổi.</exception>
    public async Task<TapKenh> LapAsync(
        DateTime dauUtc, DateTime cuoiUtc, IReadOnlyList<KyDaChot> kyChot, CancellationToken ct = default)
    {
        var kyDoi = await DocKyDoiAsync(dauUtc, ct);

        return TapNgayKenh.Tinh(
            new NguonTapNgayKenh(
                await DocNgayOGopAsync(dauUtc, ct),
                await DocNgayMatOGopAsync(ct),
                (await DocSuKienAsync(dauUtc, cuoiUtc, ct))
                    .Where(x => x.MocHeThongUtc >= dauUtc && x.MocHeThongUtc < cuoiUtc)
                    .ToList(),
                await DocNgayDoiSoatAsync(dauUtc, cuoiUtc, ct),
                kyDoi,
                await DocSuKienKyDoiAsync(kyDoi, ct)),
            kyChot,
            _tuyChon.Value.GioLechUtc);
    }

    private async Task<List<DateOnly>> DocNgayOGopAsync(DateTime dauUtc, CancellationToken ct)
        => await _chay.ToListAsync(
            (await _gop.GetQueryableAsync())
                .Where(x => x.Nguon == NguonBaoCao.DonHang && x.AggregatedAtUtc >= dauUtc)
                .Select(x => x.BusinessDate),
            ct);

    /// <summary>Không theo cửa sổ: ô doanh thu mất thì ô kênh còn mang tiền tới khi được tính lại (`D-720` (3)).</summary>
    private async Task<List<DateOnly>> DocNgayMatOGopAsync(CancellationToken ct)
    {
        var gop = (await _gop.GetQueryableAsync()).Where(x => x.Nguon == NguonBaoCao.DonHang);

        return await _chay.ToListAsync(
            (await _o.GetQueryableAsync())
                .Where(x => x.RevenueOrderCount > 0 && !gop.Any(g => g.BusinessDate == x.BusinessDate))
                .Select(x => x.BusinessDate)
                .Distinct(),
            ct);
    }

    /// <summary>Đơn tạo, huỷ, hoàn và tiền hoàn có một trong hai mốc trong nửa khoảng.</summary>
    private async Task<List<MocSuKien>> DocSuKienAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct)
    {
        var suKien = (await _don.DocHetSuKienAsync(fromUtc, toUtc, ct))
            .Select(x => new MocSuKien(x.OccurredAtUtc, x.RecordedAtUtc))
            .ToList();

        suKien.AddRange((await _tienHoan.DocAsync(fromUtc, toUtc, ct))
            .Select(x => new MocSuKien(x.OccurredAtUtc, x.RecordedAtUtc)));

        return suKien;
    }

    private async Task<List<DateOnly>> DocNgayDoiSoatAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct)
    {
        var ids = await _don.GetReconciliationChangedOrderIdsAsync(fromUtc, toUtc, ct);
        var ngay = new List<DateOnly>();

        foreach (var lo in ids.Chunk(1000))
        {
            ngay.AddRange(await _chay.ToListAsync(
                (await _fact.GetQueryableAsync())
                    .Where(x => x.Nguon == NguonBaoCao.DonHang && lo.Contains(x.DocumentId))
                    .Select(x => x.BusinessDate)
                    .Distinct(),
                ct));
        }

        return ngay;
    }

    /// <summary>Kỳ đã mở lại vẫn giữ `ClosedAtUtc`, nên một câu thấy cả chốt lẫn mở lại.</summary>
    private async Task<List<KhoangKy>> DocKyDoiAsync(DateTime dauUtc, CancellationToken ct)
        => (await _chay.ToListAsync(
                (await _ky.GetQueryableAsync())
                    .Where(x => x.ClosedAtUtc >= dauUtc || x.ReopenedAtUtc >= dauUtc)
                    .Select(x => new { x.FromDate, x.ToDate }),
                ct))
            .Select(x => new KhoangKy(x.FromDate, x.ToDate))
            .Distinct()
            .ToList();

    /// <summary>Đọc theo giờ của cả kỳ: sự kiện có ngày gốc trong kỳ luôn nằm trong đó.</summary>
    private async Task<List<MocSuKien>> DocSuKienKyDoiAsync(IReadOnlyList<KhoangKy> kyDoi, CancellationToken ct)
    {
        var gioLech = _tuyChon.Value.GioLechUtc;
        var suKien = new List<MocSuKien>();

        foreach (var ky in kyDoi)
        {
            suKien.AddRange(await DocSuKienAsync(
                NgayKinhDoanh.BatDauUtc(ky.Tu, gioLech), NgayKinhDoanh.KetThucUtc(ky.Den, gioLech), ct));
        }

        return suKien;
    }
}
