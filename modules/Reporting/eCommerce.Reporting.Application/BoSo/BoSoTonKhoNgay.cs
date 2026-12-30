using System.Diagnostics;
using eCommerce.Inventory.Reporting;
using eCommerce.Kernel.Money;
using eCommerce.Pricing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.Reporting;

/// <summary>
/// **BỘ SO TỒN CUỐI NGÀY** (`REP-003-arch` §5.6, `D-728`): tính lại từ sổ cái bằng đúng hàm thuần của
/// <see cref="BoGhiTonKhoNgay"/>, rồi so số dòng, ba cột số lượng và giá trị tồn. Hôm nay chưa hết nên không so được.
/// Số dư đầu quét một lần cho cả khoảng: ngày sau dùng số cuối ngày của ngày trước. Chốt kỳ quét số đó trước khi giữ khoá
/// (<see cref="QuetTruocAsync"/>), rồi kiểm lại dưới khoá, và đọc trước đúng một ngày kế song song với phần tính
/// (<see cref="BatDocTruoc"/>). Không có <see cref="IServiceScopeFactory"/> hoặc <see cref="ICurrentTenant"/> thì mọi lượt
/// đọc tuần tự.
/// </summary>
[ExposeServices(typeof(IBoSoO))]
public class BoSoTonKhoNgay : IBoSoO, ITransientDependency
{
    /// <summary>Biên bút toán commit trễ khi kiểm lại số quét trước khoá (`D-577` (2)); rộng hơn 5 phút của bộ ghi.</summary>
    private static readonly TimeSpan BienKiemLai = TimeSpan.FromMinutes(15);

    private readonly IStockLedgerReportReader _soCai;
    private readonly ICongDocAnhTon _anh;
    private readonly IClock _dongHo;
    private readonly IOptions<ReportingOptions> _tuyChon;
    private readonly GiaVonTheoKhoang _giaVon;
    private readonly IServiceScopeFactory? _phamVi;
    private readonly ICurrentTenant? _tenant;
    private readonly ThoiGianSoTon _thoiGian = new();

    private DateOnly _ngayVuaTinh;
    private IReadOnlyList<SoDuKho>? _soDuCuoiNgay;
    private (DateOnly Ngay, IReadOnlyList<SoDuKho> SoDu, DateTime LucQuetUtc)? _quetTruoc;
    private DateOnly? _docTruocDen;
    private TacVuDocTruoc? _docTruoc;

    public BoSoTonKhoNgay(
        IStockLedgerReportReader soCai,
        ICostPriceLookup giaVon,
        ICongDocAnhTon anh,
        IClock dongHo,
        IOptions<ReportingOptions> tuyChon,
        IServiceScopeFactory? phamVi = null,
        ICurrentTenant? tenant = null)
    {
        _soCai = soCai;
        _giaVon = new GiaVonTheoKhoang(giaVon);
        _anh = anh;
        _dongHo = dongHo;
        _tuyChon = tuyChon;
        _phamVi = phamVi;
        _tenant = tenant;
    }

    public RepProjection Projection => RepProjection.TonKhoNgay;

    public ThoiGianSoTon? ThoiGian => _thoiGian;

    public async Task QuetTruocAsync(DateOnly tuNgay, CancellationToken ct = default)
    {
        var dauNgayUtc = NgayKinhDoanh.BatDauUtc(tuNgay, _tuyChon.Value.GioLechUtc);

        // Lấy giờ TRƯỚC khi gửi câu lệnh: bút toán commit trong lúc câu quét chạy cũng phải bị câu kiểm lại bắt.
        var lucQuetUtc = _dongHo.Now.ToUniversalTime();
        var moc = Stopwatch.GetTimestamp();
        var soDu = AnhXaSoCai.SoDu(await _soCai.GetBalancesAsync(dauNgayUtc, ct));
        _thoiGian.SoDuTruocKhoa += Stopwatch.GetElapsedTime(moc);
        _quetTruoc = (tuNgay, soDu, lucQuetUtc);
    }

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
            soDuDau = await SoDuDauNgayAsync(ngay, dauNgayUtc, ct);
            _thoiGian.SoDu += Stopwatch.GetElapsedTime(moc);
        }

        // Lấy kết quả đọc trước của CHÍNH ngày này rồi mới cho chạy tác vụ kế: không bao giờ có hai tác vụ cùng lúc. Lỗi của
        // tác vụ ném ra tại đây.
        var docTruoc = _docTruoc is { } t && t.Ngay == ngay ? t : null;

        var batDau = Stopwatch.GetTimestamp();
        var phatSinh = docTruoc is null
            ? await _soCai.GetMovementTotalsAsync(dauNgayUtc, NgayKinhDoanh.KetThucUtc(ngay, gioLech), ct)
            : await docTruoc.PhatSinh.WaitAsync(ct);
        _thoiGian.PhatSinh += Stopwatch.GetElapsedTime(batDau);

        IReadOnlyList<DongAnhTon>? daLuu = null;

        if (docTruoc is not null)
        {
            batDau = Stopwatch.GetTimestamp();
            daLuu = await docTruoc.Anh.WaitAsync(ct);
            _thoiGian.ReadModel += Stopwatch.GetElapsedTime(batDau);
        }

        await BoDocTruocAsync();

        var ke = ngay.AddDays(1);

        if (_docTruocDen is { } cuoi && ke <= cuoi && ke <= denNgay && ke < homNay)
        {
            _docTruoc = BatTacVuDocTruoc(ke);
        }

        var ton = TinhTonNgay.Tinh(ngay, soDuDau, AnhXaSoCai.PhatSinh(phatSinh));
        _ngayVuaTinh = ngay;
        _soDuCuoiNgay = ton.Select(x => x.CuoiNgay).ToList();

        batDau = Stopwatch.GetTimestamp();
        var den = denNgay < homNay ? denNgay : homNay.AddDays(-1);
        await _giaVon.NapAsync(ton.Select(x => x.CuoiNgay.Sku.Trim()), ngay, den);
        _thoiGian.GiaVon += Stopwatch.GetElapsedTime(batDau);

        if (daLuu is null)
        {
            batDau = Stopwatch.GetTimestamp();
            daLuu = await _anh.DocNgayAsync(ngay, ct);
            _thoiGian.ReadModel += Stopwatch.GetElapsedTime(batDau);
        }

        return KetQuaSoNgay.DaSo(
            So(ngay, ton, daLuu), RepMismatchKind.SoDong, RepMismatchKind.SoLuong, RepMismatchKind.GiaTri);
    }

    public void BatDocTruoc(DateOnly denNgay)
    {
        if (_phamVi is not null && _tenant is not null)
        {
            _docTruocDen = denNgay;
        }
    }

    public async ValueTask DungDocTruocAsync()
    {
        _docTruocDen = null;
        await BoDocTruocAsync();
    }

    /// <summary>Huỷ tác vụ đang giữ (đã xong thì không có tác dụng) và chờ nó dừng hẳn. Không ném.</summary>
    private async Task BoDocTruocAsync()
    {
        if (_docTruoc is not { } t)
        {
            return;
        }

        _docTruoc = null;

        await t.Huy.CancelAsync().ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await ((Task)t.Anh).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        _ = t.PhatSinh.Exception; // đánh dấu đã xem khi bên gọi không còn chờ kết quả
        t.Huy.Dispose();
    }

    private TacVuDocTruoc BatTacVuDocTruoc(DateOnly ngay)
    {
        var tenantId = _tenant!.Id;
        var huy = new CancellationTokenSource();
        var token = huy.Token;
        var phatSinh = new TaskCompletionSource<IReadOnlyList<StockMovementTotalDto>>(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<IReadOnlyList<DongAnhTon>> anh;

        // Không cho AsyncLocal của lượt chốt (UoW và DbContext đang mở, HttpContext) đi theo: hai luồng chung một DbContext là
        // lỗi. Token KHÔNG đưa vào Task.Run: tác vụ luôn phải chạy để hoàn tất `phatSinh`.
        using (ExecutionContext.SuppressFlow())
        {
            anh = Task.Run(() => DocMotNgayAsync(ngay, tenantId, phatSinh, token));
        }

        return new TacVuDocTruoc(ngay, phatSinh.Task, anh, huy);
    }

    /// <summary>Đọc phát sinh rồi ảnh tồn trong phạm vi DI và UoW riêng, không giao dịch, không xin khoá, không ghi.</summary>
    private async Task<IReadOnlyList<DongAnhTon>> DocMotNgayAsync(
        DateOnly ngay,
        Guid? tenantId,
        TaskCompletionSource<IReadOnlyList<StockMovementTotalDto>> phatSinh,
        CancellationToken ct)
    {
        try
        {
            var gioLech = _tuyChon.Value.GioLechUtc;

            await using var phamVi = _phamVi!.CreateAsyncScope();
            var dichVu = phamVi.ServiceProvider;

            using var doiTenant = dichVu.GetRequiredService<ICurrentTenant>().Change(tenantId);
            using var uow = dichVu.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: false);

            phatSinh.SetResult(await dichVu.GetRequiredService<IStockLedgerReportReader>().GetMovementTotalsAsync(
                NgayKinhDoanh.BatDauUtc(ngay, gioLech), NgayKinhDoanh.KetThucUtc(ngay, gioLech), ct));

            var anh = await dichVu.GetRequiredService<ICongDocAnhTon>().DocNgayAsync(ngay, ct);
            await uow.CompleteAsync(ct);

            return anh;
        }
        catch (Exception ex)
        {
            phatSinh.TrySetException(ex);
            throw;
        }
    }

    /// <summary>
    /// Số quét trước khoá dùng MỘT lần, và chỉ khi từ lúc quét không có bút toán nào ghi lùi về trước đầu ngày; còn lại quét
    /// sổ cái tại đây.
    /// </summary>
    private async Task<IReadOnlyList<SoDuKho>> SoDuDauNgayAsync(DateOnly ngay, DateTime dauNgayUtc, CancellationToken ct)
    {
        var quetTruoc = _quetTruoc;
        _quetTruoc = null;

        if (quetTruoc is { } q && q.Ngay == ngay)
        {
            if (await _soCai.GetEarliestOccurredAsync(q.LucQuetUtc - BienKiemLai, dauNgayUtc, ct) is null)
            {
                return q.SoDu;
            }

            _thoiGian.QuetLaiDuoiKhoa = true;
        }

        return AnhXaSoCai.SoDu(await _soCai.GetBalancesAsync(dauNgayUtc, ct));
    }

    private List<LechSo> So(DateOnly ngay, IReadOnlyList<TonNgay> ton, IReadOnlyList<DongAnhTon> daLuu)
    {
        var lech = new List<LechSo>();

        if (ton.Count != daLuu.Count)
        {
            lech.Add(new LechSo(
                Projection, RepMismatchKind.SoDong, $"{Projection.MaChuoi()}:{ngay:yyyy-MM-dd}", ton.Count, daLuu.Count));
        }

        // Ô do bộ ghi chèn theo đúng thứ tự của `ton`: khi khoá hai bên trùng theo vị trí thì ghép thẳng, khỏi dựng từ điển
        // hàng chục nghìn khoá mỗi ngày. Lệch một vị trí là quay về ghép theo khoá.
        var theoKhoa = TrungViTri(ton, daLuu) ? null : daLuu.ToDictionary(x => (x.KhoId, x.Sku));

        for (var i = 0; i < ton.Count; i++)
        {
            var x = ton[i];
            var (kho, sku) = (x.CuoiNgay.KhoId, x.CuoiNgay.Sku);
            DongAnhTon? co = null;

            if (theoKhoa is null)
            {
                co = daLuu[i];
            }
            else
            {
                theoKhoa.Remove((kho, sku), out co);
            }

            var (donGia, loaiTien) = _giaVon.Lay(sku.Trim(), ngay);
            var giaTri = GiaTriTon.Tinh(x.CuoiNgay.OnHand, donGia, loaiTien, BoGhiTonKhoNgay.LamTron)?.Amount;

            SoCot(kho, sku, RepMismatchKind.SoLuong, nameof(DongAnhTon.ClosingOnHand), x.CuoiNgay.OnHand, co?.ClosingOnHand);
            SoCot(kho, sku, RepMismatchKind.SoLuong, nameof(DongAnhTon.ClosingReserved), x.CuoiNgay.Reserved, co?.ClosingReserved);
            SoCot(kho, sku, RepMismatchKind.SoLuong, nameof(DongAnhTon.ClosingAvailable), x.ClosingAvailable, co?.ClosingAvailable);
            SoCot(kho, sku, RepMismatchKind.GiaTri, nameof(DongAnhTon.InventoryValueAmount), giaTri, TheoDonViNhoNhat(co?.InventoryValueAmount));
        }

        // Dòng read-model mà sổ cái không có: số dòng có thể vẫn bằng nhau khi đồng thời thiếu một dòng khác.
        var conLai = theoKhoa?.Values.OrderBy(x => x.KhoId).ThenBy(x => x.Sku, StringComparer.Ordinal)
            ?? Enumerable.Empty<DongAnhTon>();

        foreach (var x in conLai)
        {
            SoCot(x.KhoId, x.Sku, RepMismatchKind.SoLuong, nameof(DongAnhTon.ClosingOnHand), null, x.ClosingOnHand);
            SoCot(x.KhoId, x.Sku, RepMismatchKind.SoLuong, nameof(DongAnhTon.ClosingReserved), null, x.ClosingReserved);
            SoCot(x.KhoId, x.Sku, RepMismatchKind.SoLuong, nameof(DongAnhTon.ClosingAvailable), null, x.ClosingAvailable);
            SoCot(x.KhoId, x.Sku, RepMismatchKind.GiaTri, nameof(DongAnhTon.InventoryValueAmount), null, TheoDonViNhoNhat(x.InventoryValueAmount));
        }

        return lech;

        // Hai vế cùng trống ⇒ khớp; đúng một vế trống ⇒ lệch, không đổi vế trống thành `0` (`D-728`).
        void SoCot(Guid kho, string sku, RepMismatchKind loai, string cot, decimal? nguon, decimal? readModel)
        {
            var khop = nguon is { } a && readModel is { } b
                ? decimal.Compare(a, b) == 0
                : nguon is null && readModel is null;

            if (!khop)
            {
                lech.Add(new LechSo(Projection, loai, $"{kho:N}:{sku}:{cot}", nguon, readModel));
            }
        }
    }

    private static bool TrungViTri(IReadOnlyList<TonNgay> ton, IReadOnlyList<DongAnhTon> daLuu)
    {
        if (ton.Count != daLuu.Count)
        {
            return false;
        }

        for (var i = 0; i < ton.Count; i++)
        {
            if (ton[i].CuoiNgay.KhoId != daLuu[i].KhoId || !string.Equals(ton[i].CuoiNgay.Sku, daLuu[i].Sku, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private static decimal? TheoDonViNhoNhat(decimal? tien)
    {
        if (tien is not { } x)
        {
            return null;
        }

        // Số đã nguyên thì làm tròn không đổi gì; giá trị bộ ghi lưu luôn là số nguyên nên gần như mọi dòng đi nhánh này.
        var nguyen = decimal.Truncate(x);

        return decimal.Compare(nguyen, x) == 0 ? nguyen : BoGhiTonKhoNgay.LamTron.Round(Money.Vnd(x)).Amount;
    }

    private sealed record TacVuDocTruoc(
        DateOnly Ngay,
        Task<IReadOnlyList<StockMovementTotalDto>> PhatSinh,
        Task<IReadOnlyList<DongAnhTon>> Anh,
        CancellationTokenSource Huy);
}
