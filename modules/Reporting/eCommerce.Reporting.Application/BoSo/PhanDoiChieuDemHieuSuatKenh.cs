using eCommerce.Kernel.Observability;
using eCommerce.Sales.Reporting;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Timing;

namespace eCommerce.Reporting;

/// <summary>
/// Hiệu suất kênh (`REP-003-arch` §5.6): so thêm tập <see cref="TapKenh.ChiSo"/>, là ngày làn không ghi vì kỳ chốt mà sự kiện
/// mới đọc có chạm tới; và đếm đơn huỷ/hoàn thiếu dòng lịch sử (`D-751`), chỉ để log và metric.
/// </summary>
[ExposeServices(typeof(IPhanDoiChieuDem))]
public class PhanDoiChieuDemHieuSuatKenh : IPhanDoiChieuDem, ITransientDependency
{
    private readonly DocTapNgayKenh _docTap;
    private readonly IOrderReportReader _don;
    private readonly IClock _dongHo;
    private readonly eCommerceMetrics _metrics;
    private readonly ILogger<PhanDoiChieuDemHieuSuatKenh> _nhatKy;

    public PhanDoiChieuDemHieuSuatKenh(
        DocTapNgayKenh docTap,
        IOrderReportReader don,
        IClock dongHo,
        eCommerceMetrics metrics,
        ILogger<PhanDoiChieuDemHieuSuatKenh> nhatKy)
    {
        _docTap = docTap;
        _don = don;
        _dongHo = dongHo;
        _metrics = metrics;
        _nhatKy = nhatKy;
    }

    public RepProjection Projection => RepProjection.HieuSuatKenh;

    public async Task<IReadOnlyList<DateOnly>> NgayThemAsync(BoiCanhDoiChieuDem boiCanh)
    {
        ArgumentNullException.ThrowIfNull(boiCanh);

        var tap = await _docTap.LapAsync(boiCanh.DauCuaSoUtc, _dongHo.Now.ToUniversalTime(), boiCanh.KyChot);

        return tap.ChiSo;
    }

    public async Task<Action?> KiemCuoiLuotAsync(BoiCanhKetLuot boiCanh)
    {
        ArgumentNullException.ThrowIfNull(boiCanh);

        // Theo giờ TẠO đơn, ít nhất 30 ngày: cửa sổ đọc thường chỉ vài ngày, đơn hoàn muộn sẽ lọt.
        var itNhat = boiCanh.BatDauUtc.AddDays(-KhoangTongHop.SoNgayLanDau);
        var tu = boiCanh.DauCuaSoUtc < itNhat ? boiCanh.DauCuaSoUtc : itNhat;
        var soDon = await _don.CountEndedWithoutHistoryAsync(tu, boiCanh.BatDauUtc);

        if (soDon == 0)
        {
            return null;
        }

        return () =>
        {
            _nhatKy.LogWarning(
                "Đối chiếu đêm: lượt {RunId} {Projection} tenant {TenantId} thấy {SoDon} đơn huỷ/hoàn thiếu dòng lịch sử, "
                + "tạo trong {FromUtc:O}..{ToUtc:O}.",
                boiCanh.RunId, Projection.MaChuoi(), boiCanh.TenantId, soDon, tu, boiCanh.BatDauUtc);

            _metrics.ReportingProjectionFailed.Add(
                soDon,
                new KeyValuePair<string, object?>(eCommerceMetricTags.Projection, Projection.MaChuoi()),
                new KeyValuePair<string, object?>(eCommerceMetricTags.Reason, "missing_history"));
        };
    }
}
