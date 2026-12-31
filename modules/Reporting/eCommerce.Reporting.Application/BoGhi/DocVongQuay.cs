using eCommerce.Inventory.Reporting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.Settings;

namespace eCommerce.Reporting;

/// <summary>Số của một kỳ vừa tính từ ảnh tồn và fact.</summary>
public sealed record KyDaTinh(KyVongQuay Ky, IReadOnlyList<DongVongQuay> Dong);

/// <summary>
/// Đọc nguồn của một ô vòng quay (mọi kỳ cùng ngày cuối) rồi tính bằng <see cref="TinhVongQuay"/>. Bộ ghi và bộ so dùng chung
/// đúng lớp này, nên tập dòng của hai bên trùng nhau (`REP-003-arch` §5.4). Gộp ở DB, không dựng entity; tenant theo bộ lọc của
/// ABP.
/// </summary>
public class DocVongQuay : ITransientDependency
{
    private const int SoSkuMoiLo = 2000;

    private readonly IRepository<RptInventoryDailySnapshot, Guid> _anh;
    private readonly IRepository<RptFactSalesLine, Guid> _fact;
    private readonly IAsyncQueryableExecuter _chay;
    private readonly ISettingProvider _caiDat;
    private readonly IStockLedgerReportReader _soCai;
    private readonly IOptions<ReportingOptions> _tuyChon;
    private readonly ILogger<DocVongQuay> _nhatKy;

    private NguongLuanChuyen? _nguong;

    public DocVongQuay(
        IRepository<RptInventoryDailySnapshot, Guid> anh,
        IRepository<RptFactSalesLine, Guid> fact,
        IAsyncQueryableExecuter chay,
        ISettingProvider caiDat,
        IStockLedgerReportReader soCai,
        IOptions<ReportingOptions> tuyChon,
        ILogger<DocVongQuay> nhatKy)
    {
        _anh = anh;
        _fact = fact;
        _chay = chay;
        _caiDat = caiDat;
        _soCai = soCai;
        _tuyChon = tuyChon;
        _nhatKy = nhatKy;
    }

    /// <summary>Các kỳ kết thúc ở <paramref name="ngayCuoi"/>; ngày không phải cuối kỳ nào ⇒ rỗng.</summary>
    public async Task<IReadOnlyList<KyDaTinh>> TinhAsync(DateOnly ngayCuoi, CancellationToken ct = default)
    {
        var cacKy = KyVongQuay.KetThucTai(ngayCuoi);

        if (cacKy.Count == 0)
        {
            return [];
        }

        var nguong = await NguongAsync();

        // Ảnh ngày cuối kỳ dùng chung cho cả ba kỳ.
        var cuoiKy = await DocCuoiNgayAsync(ngayCuoi, ct);
        var ketQua = new List<KyDaTinh>(cacKy.Count);

        foreach (var ky in cacKy)
        {
            var ton = await DocTonAsync(ky, cuoiKy, ct);
            var ban = ton.Count == 0 ? [] : await DocBanAsync(ky, ct);

            ketQua.Add(new KyDaTinh(ky, TinhVongQuay.Tinh(ky, ton, ban, nguong, BoGhiTonKhoNgay.LamTron)));
        }

        return ketQua;
    }

    private async Task<List<TonTrongKy>> DocTonAsync(
        KyVongQuay ky, IReadOnlyDictionary<(Guid, string), SoCuoiNgayKy> cuoiKy, CancellationToken ct)
    {
        var q = await _anh.GetQueryableAsync();

        var gop = await _chay.ToListAsync(
            q.Where(x => x.BusinessDate >= ky.Tu && x.BusinessDate <= ky.Den)
                .GroupBy(x => new { x.WarehouseId, x.Sku })
                .Select(g => new
                {
                    g.Key.WarehouseId,
                    g.Key.Sku,
                    SoNgay = g.Count(),
                    Ban = g.Sum(x => x.SaleQty),
                    NgayDau = g.Min(x => x.BusinessDate),
                    NgayCuoi = g.Max(x => x.BusinessDate)
                }),
            ct);

        if (gop.Count == 0)
        {
            return [];
        }

        var truocKy = await DocCuoiNgayAsync(ky.Tu.AddDays(-1), ct);

        // Cặp thiếu ảnh ở đầu nào thì lấy số của ngày đầu (cuối) có ảnh trong kỳ.
        var tonDau = await DocTonTheoNgayAsync(
            gop.Where(x => !truocKy.ContainsKey((x.WarehouseId, x.Sku))).Select(x => (x.NgayDau, x.Sku)),
            dauNgay: true, ct);
        var tonCuoi = await DocTonTheoNgayAsync(
            gop.Where(x => !cuoiKy.ContainsKey((x.WarehouseId, x.Sku))).Select(x => (x.NgayCuoi, x.Sku)),
            dauNgay: false, ct);

        // `D-753`: ảnh tồn bắt đầu giữa kỳ thì cặp có ảnh từ đúng ngày bắt đầu chưa biết giá trị đầu kỳ.
        var ngayBatDau = gop.Min(x => x.NgayDau);
        var anhBatDauGiuaKy = truocKy.Count == 0 && ngayBatDau > ky.Tu
            && await CoHangTruocNgayAsync(
                ngayBatDau,
                gop.Where(x => x.NgayDau == ngayBatDau).Select(x => tonDau[(x.NgayDau, x.WarehouseId, x.Sku)]),
                ct);

        return gop
            .Select(x =>
            {
                var khoa = (x.WarehouseId, x.Sku);
                var truoc = truocKy.GetValueOrDefault(khoa);
                var cuoi = cuoiKy.GetValueOrDefault(khoa);

                return new TonTrongKy(
                    x.WarehouseId, x.Sku, x.SoNgay, x.Ban, truoc, cuoi,
                    truoc is null ? tonDau[(x.NgayDau, x.WarehouseId, x.Sku)] : null,
                    cuoi is null ? tonCuoi[(x.NgayCuoi, x.WarehouseId, x.Sku)] : null,
                    anhBatDauGiuaKy && x.NgayDau == ngayBatDau);
            })
            .ToList();
    }

    /// <summary>
    /// Tenant đã có hàng trước <paramref name="ngay"/>: có cặp mang tồn đầu ngày khác `0`, hoặc sổ cái có bút toán trước đầu
    /// ngày đó. Xét vế rẻ trước.
    /// </summary>
    private async Task<bool> CoHangTruocNgayAsync(DateOnly ngay, IEnumerable<decimal> tonDauNgay, CancellationToken ct)
    {
        if (tonDauNgay.Any(x => decimal.Compare(x, 0m) != 0))
        {
            return true;
        }

        var dauNgayUtc = NgayKinhDoanh.BatDauUtc(ngay, _tuyChon.Value.GioLechUtc);

        return await _soCai.GetEarliestOccurredAsync(DateTime.UnixEpoch, dauNgayUtc, ct) is not null;
    }

    private async Task<Dictionary<(Guid, string), SoCuoiNgayKy>> DocCuoiNgayAsync(DateOnly ngay, CancellationToken ct)
    {
        var q = await _anh.GetQueryableAsync();
        var dong = await _chay.ToListAsync(
            q.Where(x => x.BusinessDate == ngay)
                .Select(x => new { x.WarehouseId, x.Sku, x.ClosingOnHand, x.InventoryValueAmount }),
            ct);

        return dong.ToDictionary(x => (x.WarehouseId, x.Sku), x => new SoCuoiNgayKy(x.ClosingOnHand, x.InventoryValueAmount));
    }

    /// <summary>`OpeningQty` (đầu ngày) hoặc `ClosingOnHand` (cuối ngày) của các SKU tại đúng ngày của chúng.</summary>
    private async Task<Dictionary<(DateOnly, Guid, string), decimal>> DocTonTheoNgayAsync(
        IEnumerable<(DateOnly Ngay, string Sku)> can, bool dauNgay, CancellationToken ct)
    {
        var ketQua = new Dictionary<(DateOnly, Guid, string), decimal>();

        foreach (var nhom in can.GroupBy(x => x.Ngay))
        {
            var ngay = nhom.Key;

            foreach (var lo in nhom.Select(x => x.Sku).Distinct(StringComparer.Ordinal).Chunk(SoSkuMoiLo))
            {
                var cacSku = lo.ToList();
                var q = await _anh.GetQueryableAsync();
                var dong = await _chay.ToListAsync(
                    q.Where(x => x.BusinessDate == ngay && cacSku.Contains(x.Sku))
                        .Select(x => new { x.WarehouseId, x.Sku, x.OpeningQty, x.ClosingOnHand }),
                    ct);

                foreach (var x in dong)
                {
                    ketQua[(ngay, x.WarehouseId, x.Sku)] = dauNgay ? x.OpeningQty : x.ClosingOnHand;
                }
            }
        }

        return ketQua;
    }

    /// <summary>Dòng bán của kỳ, gộp ở DB theo kho, SKU, số lượng và đơn giá vốn (khuôn `REP-002-arch` §6.4).</summary>
    private async Task<List<NhomBanKy>> DocBanAsync(KyVongQuay ky, CancellationToken ct)
    {
        var q = await _fact.GetQueryableAsync();
        var nhom = await _chay.ToListAsync(
            q.Where(x => x.BusinessDate >= ky.Tu && x.BusinessDate <= ky.Den)
                .GroupBy(x => new { x.WarehouseId, x.Sku, x.Quantity, x.CostUnitAmount })
                .Select(g => new { g.Key, SoDong = g.Count() }),
            ct);

        return nhom
            .Select(x => new NhomBanKy(x.Key.WarehouseId, x.Key.Sku, x.Key.Quantity, x.Key.CostUnitAmount, x.SoDong))
            .ToList();
    }

    private async Task<NguongLuanChuyen> NguongAsync()
    {
        if (_nguong is { } daDoc)
        {
            return daDoc;
        }

        var giaTri = await _caiDat.GetOrNullAsync(ReportingSettingNames.MovementClassThresholds);
        var nguong = ReportingSettingNames.DocNguongLuanChuyen(giaTri, out var sai);

        if (sai)
        {
            _nhatKy.LogWarning(
                "Setting {Setting} = '{GiaTri}' sai định dạng (ba số nguyên dương tăng dần) — dùng mặc định {MacDinh}.",
                ReportingSettingNames.MovementClassThresholds, giaTri, ReportingSettingNames.MovementClassThresholdsMacDinh);
        }

        _nguong = nguong;
        return nguong;
    }
}
