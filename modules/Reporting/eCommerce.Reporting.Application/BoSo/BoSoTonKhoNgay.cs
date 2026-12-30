using System.Diagnostics;
using eCommerce.Inventory.Reporting;
using eCommerce.Kernel.Money;
using eCommerce.Pricing;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.Timing;

namespace eCommerce.Reporting;

/// <summary>
/// **BỘ SO TỒN CUỐI NGÀY** (`REP-003-arch` §5.6, `D-728`): tính lại từ sổ cái bằng đúng hàm thuần của
/// <see cref="BoGhiTonKhoNgay"/>, rồi so số dòng, ba cột số lượng và giá trị tồn. Hôm nay chưa hết nên không so được.
/// Số dư đầu quét một lần cho cả khoảng: ngày sau dùng số cuối ngày của ngày trước.
/// </summary>
[ExposeServices(typeof(IBoSoO))]
public class BoSoTonKhoNgay : IBoSoO, ITransientDependency
{
    private readonly IStockLedgerReportReader _soCai;
    private readonly IRepository<RptInventoryDailySnapshot, Guid> _anh;
    private readonly IClock _dongHo;
    private readonly IOptions<ReportingOptions> _tuyChon;
    private readonly IAsyncQueryableExecuter _chay;
    private readonly GiaVonTheoKhoang _giaVon;
    private readonly ThoiGianSoTon _thoiGian = new();

    private DateOnly _ngayVuaTinh;
    private IReadOnlyList<SoDuKho>? _soDuCuoiNgay;

    public BoSoTonKhoNgay(
        IStockLedgerReportReader soCai,
        ICostPriceLookup giaVon,
        IRepository<RptInventoryDailySnapshot, Guid> anh,
        IClock dongHo,
        IOptions<ReportingOptions> tuyChon,
        IAsyncQueryableExecuter chay)
    {
        _soCai = soCai;
        _giaVon = new GiaVonTheoKhoang(giaVon);
        _anh = anh;
        _dongHo = dongHo;
        _tuyChon = tuyChon;
        _chay = chay;
    }

    public RepProjection Projection => RepProjection.TonKhoNgay;

    public ThoiGianSoTon? ThoiGian => _thoiGian;

    public async Task<KetQuaSoNgay> SoNgayAsync(
        DateOnly ngay, DateOnly denNgay, IReadOnlyList<KyDaChot> kyChot, CancellationToken ct = default)
    {
        var gioLech = _tuyChon.Value.GioLechUtc;
        var homNay = NgayKinhDoanh.TuUtc(_dongHo.Now, gioLech);

        if (ngay >= homNay)
        {
            return KetQuaSoNgay.KhongSoDuoc;
        }

        var dauNgayUtc = NgayKinhDoanh.BatDauUtc(ngay, gioLech);
        var soDuDau = _ngayVuaTinh == ngay.AddDays(-1) ? _soDuCuoiNgay : null;

        if (soDuDau is null)
        {
            var moc = Stopwatch.GetTimestamp();
            soDuDau = AnhXaSoCai.SoDu(await _soCai.GetBalancesAsync(dauNgayUtc, ct));
            _thoiGian.SoDu += Stopwatch.GetElapsedTime(moc);
        }

        var batDau = Stopwatch.GetTimestamp();
        var phatSinh = await _soCai.GetMovementTotalsAsync(dauNgayUtc, NgayKinhDoanh.KetThucUtc(ngay, gioLech), ct);
        _thoiGian.PhatSinh += Stopwatch.GetElapsedTime(batDau);

        var ton = TinhTonNgay.Tinh(ngay, soDuDau, AnhXaSoCai.PhatSinh(phatSinh));
        _ngayVuaTinh = ngay;
        _soDuCuoiNgay = ton.Select(x => x.CuoiNgay).ToList();

        batDau = Stopwatch.GetTimestamp();
        var den = denNgay < homNay ? denNgay : homNay.AddDays(-1);
        await _giaVon.NapAsync(ton.Select(x => x.CuoiNgay.Sku.Trim()), ngay, den);
        _thoiGian.GiaVon += Stopwatch.GetElapsedTime(batDau);

        batDau = Stopwatch.GetTimestamp();
        var q = await _anh.GetQueryableAsync();

        // Chiếu ra bản ghi phẳng: nạp entity thì 31 ngày × 50.000 dòng nằm hết trong change tracker của giao dịch chốt kỳ.
        var daLuu = await _chay.ToListAsync(
            q.Where(x => x.BusinessDate == ngay)
                .Select(x => new DongAnh(
                    x.WarehouseId, x.Sku, x.ClosingOnHand, x.ClosingReserved, x.ClosingAvailable, x.InventoryValueAmount)),
            ct);
        _thoiGian.ReadModel += Stopwatch.GetElapsedTime(batDau);

        return KetQuaSoNgay.DaSo(
            So(ngay, ton, daLuu), RepMismatchKind.SoDong, RepMismatchKind.SoLuong, RepMismatchKind.GiaTri);
    }

    private List<LechSo> So(DateOnly ngay, IReadOnlyList<TonNgay> ton, List<DongAnh> daLuu)
    {
        var lech = new List<LechSo>();

        if (ton.Count != daLuu.Count)
        {
            lech.Add(new LechSo(
                Projection, RepMismatchKind.SoDong, $"{Projection.MaChuoi()}:{ngay:yyyy-MM-dd}", ton.Count, daLuu.Count));
        }

        var conLai = daLuu.ToDictionary(x => (x.KhoId, x.Sku));

        foreach (var x in ton)
        {
            var (kho, sku) = (x.CuoiNgay.KhoId, x.CuoiNgay.Sku);
            conLai.Remove((kho, sku), out var co);

            var (donGia, loaiTien) = _giaVon.Lay(sku.Trim(), ngay);
            var giaTri = GiaTriTon.Tinh(x.CuoiNgay.OnHand, donGia, loaiTien, BoGhiTonKhoNgay.LamTron)?.Amount;

            SoCot(kho, sku, RepMismatchKind.SoLuong, nameof(DongAnh.ClosingOnHand), x.CuoiNgay.OnHand, co?.ClosingOnHand);
            SoCot(kho, sku, RepMismatchKind.SoLuong, nameof(DongAnh.ClosingReserved), x.CuoiNgay.Reserved, co?.ClosingReserved);
            SoCot(kho, sku, RepMismatchKind.SoLuong, nameof(DongAnh.ClosingAvailable), x.ClosingAvailable, co?.ClosingAvailable);
            SoCot(kho, sku, RepMismatchKind.GiaTri, nameof(DongAnh.InventoryValueAmount), giaTri, TheoDonViNhoNhat(co?.InventoryValueAmount));
        }

        // Dòng read-model mà sổ cái không có: số dòng có thể vẫn bằng nhau khi đồng thời thiếu một dòng khác.
        foreach (var x in conLai.Values.OrderBy(x => x.KhoId).ThenBy(x => x.Sku, StringComparer.Ordinal))
        {
            SoCot(x.KhoId, x.Sku, RepMismatchKind.SoLuong, nameof(DongAnh.ClosingOnHand), null, x.ClosingOnHand);
            SoCot(x.KhoId, x.Sku, RepMismatchKind.SoLuong, nameof(DongAnh.ClosingReserved), null, x.ClosingReserved);
            SoCot(x.KhoId, x.Sku, RepMismatchKind.SoLuong, nameof(DongAnh.ClosingAvailable), null, x.ClosingAvailable);
            SoCot(x.KhoId, x.Sku, RepMismatchKind.GiaTri, nameof(DongAnh.InventoryValueAmount), null, TheoDonViNhoNhat(x.InventoryValueAmount));
        }

        return lech;

        // Hai vế cùng trống ⇒ khớp; đúng một vế trống ⇒ lệch, không đổi vế trống thành `0` (`D-728`).
        void SoCot(Guid kho, string sku, RepMismatchKind loai, string cot, decimal? nguon, decimal? readModel)
        {
            var khop = nguon is { } a && readModel is { } b
                ? decimal.Compare(b - a, 0m) == 0
                : nguon is null && readModel is null;

            if (!khop)
            {
                lech.Add(new LechSo(Projection, loai, $"{kho:N}:{sku}:{cot}", nguon, readModel));
            }
        }
    }

    private static decimal? TheoDonViNhoNhat(decimal? tien)
        => tien is { } x ? BoGhiTonKhoNgay.LamTron.Round(Money.Vnd(x)).Amount : null;

    private sealed record DongAnh(
        Guid KhoId, string Sku, decimal ClosingOnHand, decimal ClosingReserved, decimal ClosingAvailable,
        decimal? InventoryValueAmount);
}
