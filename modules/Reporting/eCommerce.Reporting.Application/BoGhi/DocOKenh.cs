using eCommerce.ChannelHub.Directory;
using eCommerce.Kernel.Money;
using eCommerce.Sales.Reporting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;

namespace eCommerce.Reporting;

/// <summary>
/// Đọc nguồn của một ngày rồi đưa vào <see cref="TinhOKenh"/> (`REP-003-arch` §5.5). Bộ ghi gọi sau khi có khoá ô; bộ so và bước
/// tính thử của làn dùng CÙNG lớp này, để không có hai cách tính một ô.
/// </summary>
public class DocOKenh : ITransientDependency
{
    private readonly IRepository<RptFactSalesLine, Guid> _fact;
    private readonly IAsyncQueryableExecuter _chay;
    private readonly IOrderReportReader _don;
    private readonly DocTienHoan _tienHoan;
    private readonly IChannelDirectory _kenh;
    private readonly IUnclassifiedTaxSkuLookup _thue;
    private readonly IOptions<ReportingOptions> _tuyChon;
    private readonly ILogger<DocOKenh> _nhatKy;

    public DocOKenh(
        IRepository<RptFactSalesLine, Guid> fact,
        IAsyncQueryableExecuter chay,
        IOrderReportReader don,
        DocTienHoan tienHoan,
        IChannelDirectory kenh,
        IUnclassifiedTaxSkuLookup thue,
        IOptions<ReportingOptions> tuyChon,
        ILogger<DocOKenh> nhatKy)
    {
        _fact = fact;
        _chay = chay;
        _don = don;
        _tienHoan = tienHoan;
        _kenh = kenh;
        _thue = thue;
        _tuyChon = tuyChon;
        _nhatKy = nhatKy;
    }

    /// <param name="kyChot">Mọi kỳ `DaChot` của tenant; sự kiện của ảnh đã chốt vẫn được đếm.</param>
    public async Task<IReadOnlyList<SoOKenh>> TinhAsync(DateOnly ngay, IReadOnlyList<KyDaChot> kyChot, CancellationToken ct = default)
    {
        var gioLech = _tuyChon.Value.GioLechUtc;
        var dauUtc = NgayKinhDoanh.BatDauUtc(ngay, gioLech);
        var cuoiUtc = NgayKinhDoanh.KetThucUtc(ngay, gioLech);

        var dong = await DocFactAsync(ngay, ct);
        var don = await DocDonAsync(dong.Select(x => x.OrderId).Distinct().ToList(), ct);

        // Cổng trả sự kiện có MỘT TRONG HAI mốc trong ngày; chỉ giữ sự kiện mà ngày đếm đúng là ngày này.
        var suKien = (await DocSuKienAsync(dauUtc, cuoiUtc, ct))
            .Where(x => ThuocNgay(x.OccurredAtUtc, x.RecordedAtUtc))
            .Select(x => new SuKienKenh(x.ChannelCode, x.ChannelShopId, Loai(x.Kind)))
            .ToList();

        var hoan = (await _tienHoan.DocAsync(dauUtc, cuoiUtc, ct))
            .Where(x => ThuocNgay(x.OccurredAtUtc, x.RecordedAtUtc))
            .ToList();

        CanhBaoKhacVnd(ngay, don.Values.Select(x => x.Currency), hoan.Select(x => x.Currency));

        var loaiKenh = (await _kenh.GetChannelsAsync(ct)).ToDictionary(x => x.Code, x => x.Type, StringComparer.Ordinal);
        var chuaPhanLoai = await _thue.GetUnclassifiedAsync(dong.Select(x => x.Sku).Distinct(StringComparer.Ordinal).ToList(), ngay, ct);

        return TinhOKenh.Tinh(
            dong,
            don.Values.ToDictionary(x => x.OrderId, x => new DonKenh(
                x.OrderId, x.ChannelCode, x.ChannelShopId, x.DiscountTotal, x.ShippingTotal, x.ChannelFeeAmount, x.ShippingFeeActual,
                x.CodAmount, x.ReconciliationStatus)),
            suKien,
            hoan.Select(x => new TienHoanKenh(x.ChannelCode, x.ChannelShopId, x.Amount)).ToList(),
            loaiKenh,
            chuaPhanLoai,
            BoGhiTonKhoNgay.LamTron);

        bool ThuocNgay(DateTime mocGoc, DateTime mocHeThong)
            => NgayDemSuKien.Tinh(NgayKinhDoanh.TuUtc(mocGoc, gioLech), mocHeThong, kyChot, gioLech).Ngay == ngay;
    }

    private async Task<List<DongFactKenh>> DocFactAsync(DateOnly ngay, CancellationToken ct)
        => await _chay.ToListAsync(
            (await _fact.GetQueryableAsync())
                .Where(x => x.BusinessDate == ngay && x.Nguon == NguonBaoCao.DonHang)
                .Select(x => new DongFactKenh(x.DocumentId, x.Sku, x.Quantity, x.LineAmount, x.VatAmount, x.CostUnitAmount)),
            ct);

    /// <summary>Đơn không đọc được thì vắng mặt; <see cref="TinhOKenh"/> ném `0005` cho dòng fact của nó.</summary>
    private async Task<Dictionary<Guid, OrderReportDto>> DocDonAsync(IReadOnlyList<Guid> ids, CancellationToken ct)
    {
        var don = new Dictionary<Guid, OrderReportDto>(ids.Count);

        foreach (var lo in ids.Chunk(1000))
        {
            foreach (var x in await _don.GetByIdsAsync(lo, ct))
            {
                don[x.OrderId] = x;
            }
        }

        return don;
    }

    private async Task<List<OrderCountEventDto>> DocSuKienAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct)
    {
        var suKien = new List<OrderCountEventDto>();
        OrderCountEventDto? cuoi = null;

        while (true)
        {
            var trang = await _don.GetCountEventsAsync(
                new GetOrderCountEventsInput
                {
                    FromUtc = fromUtc,
                    ToUtc = toUtc,
                    AfterRecordedAtUtc = cuoi?.RecordedAtUtc,
                    AfterOrderId = cuoi?.OrderId,
                    AfterKind = cuoi?.Kind
                },
                ct);

            suKien.AddRange(trang.Items);

            if (!trang.HasMore)
            {
                return suKien;
            }

            cuoi = trang.Items[^1];
        }
    }

    private static LoaiSuKienKenh Loai(OrderCountKind loai) => loai switch
    {
        OrderCountKind.Created => LoaiSuKienKenh.Tao,
        OrderCountKind.Cancelled => LoaiSuKienKenh.Huy,
        OrderCountKind.Returned => LoaiSuKienKenh.Hoan,
        _ => throw new ArgumentOutOfRangeException(nameof(loai), loai, "Loại sự kiện đơn không khai.")
    };

    /// <summary>Không quy đổi, không tách dòng: cộng như `REP-002` để hai báo cáo bằng nhau.</summary>
    private void CanhBaoKhacVnd(DateOnly ngay, IEnumerable<string> loaiTienDon, IEnumerable<string> loaiTienHoan)
    {
        var khac = loaiTienDon.Concat(loaiTienHoan)
            .Where(x => !string.Equals(x, Currency.Vnd.Code, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (khac.Count > 0)
        {
            _nhatKy.LogWarning(
                "Hiệu suất kênh {Ngay}: {SoChungTu} đơn/khoản hoàn không phải VND ({CurrencyCode}) được cộng nguyên số, không quy đổi.",
                ngay, khac.Count, string.Join(", ", khac.Distinct().Order()));
        }
    }
}
