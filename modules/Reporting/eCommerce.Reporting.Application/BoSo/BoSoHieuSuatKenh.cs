using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Timing;

namespace eCommerce.Reporting;

/// <summary>
/// Bộ so hiệu suất kênh (`REP-003-arch` §5.6): tính lại ô bằng đúng hàm của bộ ghi (<see cref="DocOKenh"/>, kể cả sự kiện của
/// ảnh đã chốt), rồi so bằng <see cref="DoiChieuOKenh"/>. Đối chiếu gọi dưới khoá đối chiếu. Chốt kỳ gọi TRƯỚC khoá
/// (§5.7.4), nên kết nối riêng để đọc tiền hoàn mở khi chưa giữ khoá nào của báo cáo. Khoản hoàn sai dữ liệu thì ném `0005`:
/// kỳ không chốt (`D-749`, `D-750`).
/// </summary>
[ExposeServices(typeof(IBoSoO))]
public class BoSoHieuSuatKenh : IBoSoO, ITransientDependency
{
    private readonly DocOKenh _docO;
    private readonly IReadOnlyRepository<RptChannelDailyPerformance, Guid> _o;
    private readonly IReadOnlyRepository<RptAggDailySales, Guid> _doanhThu;
    private readonly IClock _dongHo;
    private readonly IOptions<ReportingOptions> _tuyChon;

    public BoSoHieuSuatKenh(
        DocOKenh docO,
        IReadOnlyRepository<RptChannelDailyPerformance, Guid> o,
        IReadOnlyRepository<RptAggDailySales, Guid> doanhThu,
        IClock dongHo,
        IOptions<ReportingOptions> tuyChon)
    {
        _docO = docO;
        _o = o;
        _doanhThu = doanhThu;
        _dongHo = dongHo;
        _tuyChon = tuyChon;
    }

    public RepProjection Projection => RepProjection.HieuSuatKenh;

    public async Task<KetQuaSoNgay> SoNgayAsync(
        DateOnly ngay, DateOnly denNgay, IReadOnlyList<KyDaChot> kyChot, CancellationToken ct = default)
    {
        // Hôm nay làn L2 còn ghi mỗi nhịp: so lúc này chỉ sinh lệch giả.
        if (ngay >= NgayKinhDoanh.TuUtc(_dongHo.Now, _tuyChon.Value.GioLechUtc))
        {
            return KetQuaSoNgay.KhongSoDuoc;
        }

        var (nguon, phiShipTra) = await _docO.TinhKemPhiShipAsync(ngay, kyChot, ct);
        var dangLuu = await _o.GetListAsync(x => x.BusinessDate == ngay, cancellationToken: ct);
        var doanhThu = await _doanhThu.GetListAsync(
            x => x.BusinessDate == ngay && x.Nguon == NguonBaoCao.DonHang, cancellationToken: ct);

        return KetQuaSoNgay.DaSo(
            DoiChieuOKenh.So(nguon, phiShipTra, dangLuu, doanhThu.SingleOrDefault()),
            RepMismatchKind.SoChungTu, RepMismatchKind.SoLuong, RepMismatchKind.DoanhThu, RepMismatchKind.GiaTri);
    }
}
