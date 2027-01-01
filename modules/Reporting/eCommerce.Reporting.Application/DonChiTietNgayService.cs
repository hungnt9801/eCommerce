using eCommerce.Kernel.Observability;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.Reporting;

/// <summary>Kết quả dọn một bảng chi tiết ngày của tenant hiện tại.</summary>
/// <param name="SoDongQuaHan">Số dòng cũ hơn mốc lúc đếm.</param>
/// <param name="DaXoa">`false` ⇒ chỉ đếm.</param>
public sealed record KetQuaDonChiTiet(RepProjection Projection, DateOnly Moc, long SoDongQuaHan, int SoNgayQuaHan, bool DaXoa);

/// <summary>
/// **DỌN CHI TIẾT NGÀY** của `REP-003` theo retention (`D-182`), cho tenant hiện tại. Mặc định không làm gì (Setting `0`); có
/// số tháng thì mặc định vẫn chỉ đếm (<see cref="ReportingOptions.DonChiTietChiDem"/>). Chỉ chạm hai bảng theo ngày; bảng theo
/// kỳ, bảng doanh thu và chứng từ nguồn không đụng.
///
/// Xoá từng ngày, mỗi ngày một UoW giữ khoá kỳ chốt shared rồi khoá ô như đường ghi. KHÔNG áp cổng `0011`: dữ liệu quá hạn
/// gần như toàn thuộc kỳ đã chốt.
/// </summary>
public class DonChiTietNgayService : ITransientDependency
{
    private readonly ISettingProvider _caiDat;
    private readonly IEnumerable<IXoaChiTietNgay> _boXoa;
    private readonly IReadOnlyRepository<RptInventoryDailySnapshot, Guid> _anhTon;
    private readonly IReadOnlyRepository<RptChannelDailyPerformance, Guid> _oKenh;
    private readonly IAsyncQueryableExecuter _chay;
    private readonly ICongKyChot _congKyChot;
    private readonly IKhoaBaoCao _khoa;
    private readonly IUnitOfWorkManager _uow;
    private readonly IClock _dongHo;
    private readonly IOptions<ReportingOptions> _tuyChon;
    private readonly eCommerceMetrics _metrics;
    private readonly ILogger<DonChiTietNgayService> _nhatKy;

    public DonChiTietNgayService(
        ISettingProvider caiDat,
        IEnumerable<IXoaChiTietNgay> boXoa,
        IReadOnlyRepository<RptInventoryDailySnapshot, Guid> anhTon,
        IReadOnlyRepository<RptChannelDailyPerformance, Guid> oKenh,
        IAsyncQueryableExecuter chay,
        ICongKyChot congKyChot,
        IKhoaBaoCao khoa,
        IUnitOfWorkManager uow,
        IClock dongHo,
        IOptions<ReportingOptions> tuyChon,
        eCommerceMetrics metrics,
        ILogger<DonChiTietNgayService> nhatKy)
    {
        _caiDat = caiDat;
        _boXoa = boXoa;
        _anhTon = anhTon;
        _oKenh = oKenh;
        _chay = chay;
        _congKyChot = congKyChot;
        _khoa = khoa;
        _uow = uow;
        _dongHo = dongHo;
        _tuyChon = tuyChon;
        _metrics = metrics;
        _nhatKy = nhatKy;
    }

    /// <returns>Rỗng khi retention tắt hoặc công tắc `REP-003` tắt; còn lại một phần tử mỗi bảng, kể cả khi 0 dòng.</returns>
    /// <exception cref="InvalidOperationException">Setting âm hoặc không đọc được: không dòng nào bị xoá.</exception>
    public async Task<IReadOnlyList<KetQuaDonChiTiet>> ChayAsync(CancellationToken ct = default)
    {
        var tuyChon = _tuyChon.Value;

        // Công tắc lùi của `REP-003`: dữ liệu đã ghi để nguyên.
        if (!tuyChon.BaoCaoTonKhoKenh)
        {
            return [];
        }

        var soThang = ReportingSettingNames.DocThangLuuChiTiet(
            await _caiDat.GetOrNullAsync(ReportingSettingNames.DetailRetentionMonths));

        if (MocLuuChiTiet.Tinh(NgayKinhDoanh.TuUtc(_dongHo.Now, tuyChon.GioLechUtc), soThang) is not { } moc)
        {
            return [];
        }

        var ketQua = new List<KetQuaDonChiTiet>();

        foreach (var boXoa in _boXoa.OrderBy(x => x.Projection))
        {
            ketQua.Add(await DonMotBangAsync(boXoa, moc, tuyChon.DonChiTietChiDem, ct));
        }

        return ketQua;
    }

    private async Task<KetQuaDonChiTiet> DonMotBangAsync(
        IXoaChiTietNgay boXoa, DateOnly moc, bool chiDem, CancellationToken ct)
    {
        var projection = boXoa.Projection;
        List<DateOnly> cacNgay;
        long soDong;

        using (var doc = _uow.Begin(requiresNew: true))
        {
            var ngayCuaDong = await NgayQuaHanAsync(projection, moc);

            soDong = await _chay.LongCountAsync(ngayCuaDong, ct);
            cacNgay = await _chay.ToListAsync(ngayCuaDong.Distinct().OrderBy(x => x), ct);
            await doc.CompleteAsync(ct);
        }

        if (!chiDem)
        {
            foreach (var ngay in cacNgay)
            {
                using var uow = _uow.Begin(requiresNew: true, isTransactional: true);

                // Thứ tự khoá của đường ghi: kỳ chốt shared rồi tới ô.
                await _congKyChot.GiuDeGhiAsync(ct);
                await _khoa.GiuOAsync(projection, ngay, ct);
                await boXoa.XoaNgayAsync(ngay, ct);
                await uow.CompleteAsync(ct);
            }
        }

        _nhatKy.LogInformation(
            "Dọn chi tiết ngày {Projection}: mốc {Moc}, {SoDong} dòng quá hạn ở {SoNgay} ngày, chỉ đếm {ChiDem}.",
            projection.MaChuoi(), moc, soDong, cacNgay.Count, chiDem);

        if (soDong > 0)
        {
            _metrics.ReportingProjectionFailed.Add(
                soDong,
                new KeyValuePair<string, object?>(eCommerceMetricTags.Projection, projection.MaChuoi()),
                new KeyValuePair<string, object?>(
                    eCommerceMetricTags.Reason, chiDem ? "retention_dry_run" : "retention_deleted"));
        }

        return new KetQuaDonChiTiet(projection, moc, soDong, cacNgay.Count, !chiDem);
    }

    /// <summary>`BusinessDate` của từng dòng quá hạn. Đúng mốc thì giữ.</summary>
    private async Task<IQueryable<DateOnly>> NgayQuaHanAsync(RepProjection projection, DateOnly moc)
        => projection switch
        {
            RepProjection.TonKhoNgay => (await _anhTon.GetQueryableAsync())
                .Where(x => x.BusinessDate < moc).Select(x => x.BusinessDate),
            RepProjection.HieuSuatKenh => (await _oKenh.GetQueryableAsync())
                .Where(x => x.BusinessDate < moc).Select(x => x.BusinessDate),
            _ => throw new ArgumentOutOfRangeException(nameof(projection), projection, "Không có bảng chi tiết ngày để dọn.")
        };
}
