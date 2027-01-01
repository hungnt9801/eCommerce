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

/// <summary>Kết quả đếm một bảng chi tiết ngày của tenant hiện tại.</summary>
/// <param name="SoDongQuaHan">Số dòng cũ hơn mốc lúc đếm.</param>
public sealed record KetQuaDonChiTiet(RepProjection Projection, DateOnly Moc, long SoDongQuaHan, int SoNgayQuaHan);

/// <summary>
/// **DỌN CHI TIẾT NGÀY** của `REP-003` theo retention (`D-182`), cho tenant hiện tại. Mặc định không làm gì (Setting `0`).
/// Có số tháng thì CHỈ ĐẾM dòng quá hạn của hai bảng theo ngày rồi ghi log và metric: không có đường xoá, không cấu hình nào
/// bật được (`D-765`). Làm xoá thật phải đủ điều kiện ở `D-765` (5).
/// </summary>
public class DonChiTietNgayService : ITransientDependency
{
    private readonly ISettingProvider _caiDat;
    private readonly IReadOnlyRepository<RptInventoryDailySnapshot, Guid> _anhTon;
    private readonly IReadOnlyRepository<RptChannelDailyPerformance, Guid> _oKenh;
    private readonly IAsyncQueryableExecuter _chay;
    private readonly IUnitOfWorkManager _uow;
    private readonly IClock _dongHo;
    private readonly IOptions<ReportingOptions> _tuyChon;
    private readonly eCommerceMetrics _metrics;
    private readonly ILogger<DonChiTietNgayService> _nhatKy;

    public DonChiTietNgayService(
        ISettingProvider caiDat,
        IReadOnlyRepository<RptInventoryDailySnapshot, Guid> anhTon,
        IReadOnlyRepository<RptChannelDailyPerformance, Guid> oKenh,
        IAsyncQueryableExecuter chay,
        IUnitOfWorkManager uow,
        IClock dongHo,
        IOptions<ReportingOptions> tuyChon,
        eCommerceMetrics metrics,
        ILogger<DonChiTietNgayService> nhatKy)
    {
        _caiDat = caiDat;
        _anhTon = anhTon;
        _oKenh = oKenh;
        _chay = chay;
        _uow = uow;
        _dongHo = dongHo;
        _tuyChon = tuyChon;
        _metrics = metrics;
        _nhatKy = nhatKy;
    }

    /// <returns>Rỗng khi retention tắt hoặc công tắc `REP-003` tắt; còn lại một phần tử mỗi bảng, kể cả khi 0 dòng.</returns>
    /// <exception cref="InvalidOperationException">Setting âm hoặc không đọc được.</exception>
    public async Task<IReadOnlyList<KetQuaDonChiTiet>> ChayAsync(CancellationToken ct = default)
    {
        var tuyChon = _tuyChon.Value;

        // Công tắc lùi của `REP-003`.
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

        return
        [
            await DemMotBangAsync(RepProjection.TonKhoNgay, moc, ct),
            await DemMotBangAsync(RepProjection.HieuSuatKenh, moc, ct)
        ];
    }

    private async Task<KetQuaDonChiTiet> DemMotBangAsync(RepProjection projection, DateOnly moc, CancellationToken ct)
    {
        long soDong;
        int soNgay;

        using (var doc = _uow.Begin(requiresNew: true))
        {
            var ngayCuaDong = await NgayQuaHanAsync(projection, moc);

            soDong = await _chay.LongCountAsync(ngayCuaDong, ct);
            soNgay = await _chay.CountAsync(ngayCuaDong.Distinct(), ct);
            await doc.CompleteAsync(ct);
        }

        _nhatKy.LogInformation(
            "Dọn chi tiết ngày {Projection} (chỉ đếm): mốc {Moc}, {SoDong} dòng quá hạn ở {SoNgay} ngày.",
            projection.MaChuoi(), moc, soDong, soNgay);

        if (soDong > 0)
        {
            _metrics.ReportingProjectionFailed.Add(
                soDong,
                new KeyValuePair<string, object?>(eCommerceMetricTags.Projection, projection.MaChuoi()),
                new KeyValuePair<string, object?>(eCommerceMetricTags.Reason, "retention_dry_run"));
        }

        return new KetQuaDonChiTiet(projection, moc, soDong, soNgay);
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
