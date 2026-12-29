using eCommerce.Inventory.Reporting;
using eCommerce.Kernel.Money;
using eCommerce.Pricing;
using eCommerce.Pricing.Dtos;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;

namespace eCommerce.Reporting;

/// <summary>
/// Bộ ghi ảnh tồn cuối ngày của `REP-003` (`REP-003-arch` §4.4, §5.3): khoá ô, cổng `0011`, đọc sổ cái, thay cả ô ngày.
/// Một thể hiện cho MỘT lượt: số dư cuối ngày vừa tính được giữ lại làm số dư đầu của ngày liền sau.
/// </summary>
[ExposeServices(typeof(IBoGhiO))]
public class BoGhiTonKhoNgay : IBoGhiO, ITransientDependency
{
    /// <summary>Cửa sổ chồng khi hỏi bút toán mới ghi: giờ ghi được gán trước lúc commit.</summary>
    private static readonly TimeSpan BienQuetLai = TimeSpan.FromMinutes(5);

    private static readonly IRoundingPolicy LamTron = new RoundHalfAwayFromZeroPolicy();

    private readonly IStockLedgerReportReader _soCai;
    private readonly ICostPriceLookup _giaVon;
    private readonly IRepository<RptInventoryDailySnapshot, Guid> _anh;
    private readonly IKhoaBaoCao _khoa;
    private readonly IGuidGenerator _sinhId;
    private readonly ICurrentTenant _tenant;
    private readonly IClock _dongHo;
    private readonly IOptions<ReportingOptions> _tuyChon;
    private readonly ILogger<BoGhiTonKhoNgay> _nhatKy;

    private DateOnly _ngayVuaTinh;
    private IReadOnlyList<SoDuKho>? _soDuCuoiNgay;
    private DateTime _lucQuetUtc;

    public BoGhiTonKhoNgay(
        IStockLedgerReportReader soCai,
        ICostPriceLookup giaVon,
        IRepository<RptInventoryDailySnapshot, Guid> anh,
        IKhoaBaoCao khoa,
        IGuidGenerator sinhId,
        ICurrentTenant tenant,
        IClock dongHo,
        IOptions<ReportingOptions> tuyChon,
        ILogger<BoGhiTonKhoNgay> nhatKy)
    {
        _soCai = soCai;
        _giaVon = giaVon;
        _anh = anh;
        _khoa = khoa;
        _sinhId = sinhId;
        _tenant = tenant;
        _dongHo = dongHo;
        _tuyChon = tuyChon;
        _nhatKy = nhatKy;
    }

    public RepProjection Projection => RepProjection.TonKhoNgay;

    public async Task<long> GhiNgayAsync(DateOnly ngay, IReadOnlyList<KyDaChot> kyChot, Guid runId, CancellationToken ct)
    {
        await _khoa.GiuOAsync(Projection, ngay, ct);
        LuatKyChot.ChanNeuDaChot(kyChot, ngay);

        var gioLech = _tuyChon.Value.GioLechUtc;
        var dauNgayUtc = NgayKinhDoanh.BatDauUtc(ngay, gioLech);

        // Đọc nguồn SAU khi giữ khoá ô (`D-579` (2)).
        var soDuDau = await SoDuDauNgayAsync(ngay, dauNgayUtc, ct);
        var phatSinh = await _soCai.GetMovementTotalsAsync(dauNgayUtc, NgayKinhDoanh.KetThucUtc(ngay, gioLech), ct);
        var ton = Tinh(ngay, soDuDau, phatSinh);
        var giaVon = await TraGiaVonAsync(ngay, ton);
        var lucUtc = _dongHo.Now.ToUniversalTime();

        var dong = ton
            .Select(x =>
            {
                var gia = giaVon[x.CuoiNgay.Sku.Trim()];

                return new RptInventoryDailySnapshot(
                    _sinhId.Create(), _tenant.Id, ngay, x,
                    GiaTriTon.Tinh(x.CuoiNgay.OnHand, gia.AmountValue, gia.CurrencyCode, LamTron), lucUtc, runId);
            })
            .ToList();

        await _anh.DeleteDirectAsync(x => x.BusinessDate == ngay, ct);
        await _anh.InsertManyAsync(dong, autoSave: true, cancellationToken: ct);

        _ngayVuaTinh = ngay;
        _soDuCuoiNgay = ton.Select(x => x.CuoiNgay).ToList();

        return dong.Count;
    }

    /// <summary>
    /// Số cuối ngày D−1 đang giữ chỉ dùng được khi từ lúc quét không có bút toán nào ghi lùi về trước đầu ngày D; còn lại
    /// quét lại sổ cái (câu đắt nhất của lượt).
    /// </summary>
    private async Task<IReadOnlyList<SoDuKho>> SoDuDauNgayAsync(DateOnly ngay, DateTime dauNgayUtc, CancellationToken ct)
    {
        if (_soDuCuoiNgay is { } dangGiu && _ngayVuaTinh == ngay.AddDays(-1)
            && await _soCai.GetEarliestOccurredAsync(_lucQuetUtc - BienQuetLai, dauNgayUtc, ct) is null)
        {
            return dangGiu;
        }

        _lucQuetUtc = _dongHo.Now.ToUniversalTime();

        return (await _soCai.GetBalancesAsync(dauNgayUtc, ct))
            .Select(x => new SoDuKho(x.WarehouseId, x.Sku, x.OnHand, x.Reserved, x.Holding, x.Damaged))
            .ToList();
    }

    private IReadOnlyList<TonNgay> Tinh(DateOnly ngay, IReadOnlyList<SoDuKho> soDuDau, IReadOnlyList<StockMovementTotalDto> phatSinh)
    {
        try
        {
            return TinhTonNgay.Tinh(ngay, soDuDau, phatSinh
                .Select(x => new PhatSinhKho(
                    x.WarehouseId, x.Sku, x.MovementType, x.Quantity,
                    x.OnHandDelta, x.ReservedDelta, x.HoldingDelta, x.DamagedDelta))
                .ToList());
        }
        catch (BusinessException ex) when (ex.Code == ReportingErrorCodes.TonKhoAm)
        {
            _nhatKy.LogError(ex, "Tồn ngày {Ngay}: sổ cái cộng ra số âm ở kho {KhoId}, SKU {Sku} — không ghi ô này.",
                ngay, ex.Data["kho"], ex.Data["sku"]);
            throw;
        }
    }

    /// <summary>Giá vốn đã duyệt tại <paramref name="ngay"/>, MỘT lời gọi lô cho các SKU phân biệt.</summary>
    private async Task<IReadOnlyDictionary<string, CostPriceLookupDto>> TraGiaVonAsync(DateOnly ngay, IReadOnlyList<TonNgay> ton)
    {
        var cacSku = ton.Select(x => x.CuoiNgay.Sku.Trim()).Distinct(StringComparer.Ordinal).ToList();

        if (cacSku.Count == 0)
        {
            return new Dictionary<string, CostPriceLookupDto>();
        }

        var traVe = await _giaVon.GetApprovedCostManyAsync(new GetApprovedCostManyInput
        {
            Items = cacSku.Select(x => new CostLookupItemDto { Sku = x, At = ngay }).ToList()
        });

        // Lệch thứ tự hoặc thiếu dòng là SKU này nhận giá vốn của SKU khác.
        if (!traVe.Select(x => x.Sku).SequenceEqual(cacSku, StringComparer.Ordinal))
        {
            throw new InvalidOperationException(
                $"`ICostPriceLookup` trả {traVe.Count} kết quả không khớp thứ tự {cacSku.Count} SKU đã hỏi.");
        }

        return traVe.ToDictionary(x => x.Sku, StringComparer.Ordinal);
    }
}
