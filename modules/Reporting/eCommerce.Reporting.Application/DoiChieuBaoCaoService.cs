using System.Data;
using System.Data.Common;
using System.Diagnostics;
using eCommerce.Inventory.Reporting;
using eCommerce.Kernel.Data;
using eCommerce.Kernel.Observability;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.Reporting;

/// <summary>Kết quả đối chiếu một khoảng: số tổng và số dòng đã đóng theo phép chiếu.</summary>
public sealed record KetQuaDoiChieuKhoang(KetQuaDoiChieuDto KetQua, IReadOnlyDictionary<RepProjection, int> DaDong);

/// <summary>
/// Kết quả lượt so TRƯỚC khoá của chốt kỳ (`REP-003-arch` §5.7.4) cùng mọi thứ phải còn nguyên dưới khoá.
/// </summary>
/// <param name="BatDauUtc">Giờ bắt đầu so: bút toán kho ghi từ khoảng này trở đi có thể chưa được so.</param>
/// <param name="DauVan">Dấu vân đọc trước vòng so cuối, đã xác nhận không đổi khi vòng đó xong.</param>
/// <param name="ThoiGianSo">Mọi vòng so, gồm cả đọc dấu vân.</param>
/// <param name="SoNgaySoLai">Số ngày khác nhau trong kỳ được so lại ở vòng 2 hoặc 3.</param>
/// <param name="DocLaiSoDu">Có vòng so lại `TonKhoNgay`, tức là quét lại số dư.</param>
public sealed record KetQuaSoTruoc(
    DateTime BatDauUtc,
    IReadOnlyList<KyDaChot> KyChot,
    PhamViDauVan PhamVi,
    IReadOnlyList<DauVanO> DauVan,
    IReadOnlyDictionary<(RepProjection Projection, DateOnly Ngay), KetQuaNgayGon> KetQua,
    ThoiGianSoTon ThoiGianSoTon,
    TimeSpan ThoiGianSo,
    int SoVong,
    int SoNgaySoLai,
    bool DocLaiSoDu)
{
    /// <summary>Lệch của kết quả CUỐI CÙNG: vòng trước lệch mà so lại đã khớp thì không tính.</summary>
    public int TongSoLech => KetQua.Values.Sum(x => x.SoLech);
}

/// <summary>
/// **LÕI ĐỐI CHIẾU** (`REP-003-arch` §5.6). Không `[Authorize]`: quyền kiểm ở bên gọi (app service; worker đêm không có
/// principal). Bên gọi mở UoW transactional. Mọi đường GHI dòng lệch chạy sau <see cref="ICongKyChot.GiuDeDoiChieuAsync"/> và
/// trước <see cref="LuuDoiChieuAsync"/>.
/// </summary>
public class DoiChieuBaoCaoService : DomainService
{
    /// <summary>Số dòng lệch MỚI tối đa ghi cho một (phép chiếu, ngày, loại) trong một lượt.</summary>
    public const int TranDongLechMoi = 200;

    /// <summary>Số vòng so tối đa trước khoá của một lần chốt kỳ, tính cả vòng đầu (`D-755` (2)).</summary>
    private const int SoVongSoToiDa = 3;

    /// <summary>Mỗi câu chỉ hỏi chừng này `Id`: PostgreSQL giới hạn số tham số của một câu lệnh.</summary>
    private const int SoIdMotCau = 1000;

    /// <summary>Biên bút toán commit trễ khi hỏi sổ cái dưới khoá (`D-577` (2)); rộng hơn 5 phút của bộ ghi.</summary>
    private static readonly TimeSpan BienButToanTre = TimeSpan.FromMinutes(15);

    private readonly IRepository<RepRunLog, Guid> _lanChay;
    private readonly IRepository<RepConsistencyCheck, Guid> _lech;
    private readonly ICongKyChot _congKyChot;
    private readonly ICongDauVan _congDauVan;
    private readonly IStockLedgerReportReader _soCai;
    private readonly IAsyncQueryableExecuter _chay;
    private readonly IUnitOfWorkManager _uow;
    private readonly ICurrentTenant _tenant;
    private readonly IClock _dongHo;
    private readonly IGuidGenerator _guid;
    private readonly IOptions<ReportingOptions> _tuyChon;
    private readonly eCommerceMetrics _metrics;
    private readonly IServiceProvider _dichVu;
    private readonly ILogger<DoiChieuBaoCaoService> _nhatKy;

    public DoiChieuBaoCaoService(
        IRepository<RepRunLog, Guid> lanChay,
        IRepository<RepConsistencyCheck, Guid> lech,
        ICongKyChot congKyChot,
        ICongDauVan congDauVan,
        IStockLedgerReportReader soCai,
        IAsyncQueryableExecuter chay,
        IUnitOfWorkManager uow,
        ICurrentTenant tenant,
        IClock dongHo,
        IGuidGenerator guid,
        IOptions<ReportingOptions> tuyChon,
        eCommerceMetrics metrics,
        IServiceProvider dichVu,
        ILogger<DoiChieuBaoCaoService> nhatKy)
    {
        _lanChay = lanChay;
        _lech = lech;
        _congKyChot = congKyChot;
        _congDauVan = congDauVan;
        _soCai = soCai;
        _chay = chay;
        _uow = uow;
        _tenant = tenant;
        _dongHo = dongHo;
        _guid = guid;
        _tuyChon = tuyChon;
        _metrics = metrics;
        _dichVu = dichVu;
        _nhatKy = nhatKy;
    }

    /// <summary>
    /// CHỐT KỲ, TRƯỚC KHOÁ (`REP-003-arch` §5.7.4, `D-755`): so đủ mọi phép chiếu và mọi ngày của kỳ, giữ kết quả trong bộ nhớ.
    /// Không khoá, không ghi. Ngày có dấu vân đổi trong lúc so thì so lại; đổi liên tục sau <see cref="SoVongSoToiDa"/> vòng ⇒
    /// `Lock:0001`.
    ///
    /// 🚨 CẤM nạp entity ở đây: EF trả lại bản đang theo dõi, nên câu đọc dưới khoá sẽ thấy số cũ mà không báo.
    /// </summary>
    public async Task<KetQuaSoTruoc> SoTruocKhoaAsync(DateOnly tu, DateOnly den)
    {
        var moc = Stopwatch.GetTimestamp();

        // Lấy giờ TRƯỚC câu đọc đầu tiên: bút toán commit trong lúc so cũng phải bị câu hỏi sổ cái dưới khoá bắt.
        var batDauUtc = _dongHo.Now.ToUniversalTime();

        // Đọc MỘT lần, trước dấu vân, dùng cho mọi vòng: điều kiện để dưới khoá so danh sách này là đủ (`D-769`).
        var kyChot = await _congKyChot.DocKyDaChotAsync();
        var dangMo = (await DocDongMoAsync(tu, den)).ToLookup(x => (x.Projection, x.Ngay));

        var phamVi = PhamViDauVan.Tinh(tu, den, _tuyChon.Value.BaoCaoTonKhoKenh);
        var dsProjection = DanhSachCanSo(null);
        var ketQua = new Dictionary<(RepProjection Projection, DateOnly Ngay), KetQuaNgayGon>();
        var thoiGianTon = new ThoiGianSoTon();
        var daSoLai = new HashSet<DateOnly>();
        var docLaiSoDu = false;
        var soVong = 1;

        IReadOnlyList<DateOnly> moiPhepChieu =
            Enumerable.Range(0, den.DayNumber - tu.DayNumber + 1).Select(tu.AddDays).ToList();
        IReadOnlyList<DateOnly> chiVongQuay = [];
        var dauVan = await _congDauVan.DocAsync(phamVi);

        while (true)
        {
            foreach (var p in dsProjection)
            {
                IReadOnlyList<DateOnly> cacNgay =
                    p == RepProjection.VongQuay ? moiPhepChieu.Concat(chiVongQuay).Order().ToList() : moiPhepChieu;

                // Mỗi đoạn một bộ so MỚI: bộ so giữ số dư và giá vốn theo khoảng ngày liền nhau.
                foreach (var doan in TapNgayDoiChieu.ChiaDoanLien(cacNgay))
                {
                    var boSo = TaoBoSo(p);

                    foreach (var ngay in doan)
                    {
                        // Rút gọn ngay: kỳ lệch hết có thể tới hàng triệu dòng lệch.
                        ketQua[(p, ngay)] = SoDoiChieu.Gon(
                            await boSo.SoNgayAsync(ngay, doan[^1], kyChot), dangMo[(p, ngay)].ToList(), TranDongLechMoi);
                    }

                    thoiGianTon.Cong(boSo.ThoiGian);
                }
            }

            var docLai = await _congDauVan.DocAsync(phamVi);
            (moiPhepChieu, chiVongQuay) = phamVi.NgaySoLai(dauVan, docLai);

            if (moiPhepChieu.Count == 0 && chiVongQuay.Count == 0)
            {
                break;
            }

            if (soVong == SoVongSoToiDa)
            {
                throw KhongChotDuoc(
                    $"Số báo cáo của kỳ đổi liên tục, đã đối chiếu {SoVongSoToiDa} lượt vẫn còn đổi — chờ lượt tổng hợp xong rồi chốt lại.");
            }

            soVong++;
            dauVan = docLai;
            daSoLai.UnionWith(moiPhepChieu);
            daSoLai.UnionWith(chiVongQuay);
            docLaiSoDu |= moiPhepChieu.Count > 0 && dsProjection.Contains(RepProjection.TonKhoNgay);
        }

        return new KetQuaSoTruoc(
            batDauUtc, kyChot, phamVi, dauVan, ketQua, thoiGianTon, Stopwatch.GetElapsedTime(moc), soVong, daSoLai.Count, docLaiSoDu);
    }

    /// <summary>
    /// CHỐT KỲ, DƯỚI KHOÁ kỳ chốt và khoá đối chiếu: những gì <paramref name="so"/> dựa vào có còn nguyên không. Có gì đổi ⇒
    /// `Lock:0001`, KHÔNG so lại: thời gian giữ khoá không được phụ thuộc số ngày đổi.
    /// </summary>
    /// <returns>Thời gian đọc dấu vân.</returns>
    public async Task<TimeSpan> KiemConNguyenAsync(KetQuaSoTruoc so)
    {
        ArgumentNullException.ThrowIfNull(so);

        // `BoNapDon` tra ngày fact của đơn ở MỌI ngày, nhưng ngày ngoài khoảng của dấu vân chỉ đổi kết quả khi thuộc kỳ đã chốt,
        // mà fact của kỳ đã chốt không ai ghi được. Vì vậy so danh sách kỳ thay cho lấy dấu vân mọi ngày (`D-769`). Phải so cả
        // `ChotLucUtc`: kỳ mở rồi chốt lại vẫn giữ `Id`.
        var kyChot = await _congKyChot.DocKyDaChotAsync();

        if (!kyChot.ToHashSet().SetEquals(so.KyChot))
        {
            throw KhongChotDuoc("Danh sách kỳ đã chốt vừa đổi trong lúc đối chiếu — chốt lại.");
        }

        var moc = Stopwatch.GetTimestamp();
        var dauVan = await _congDauVan.DocAsync(so.PhamVi);
        var thoiGian = Stopwatch.GetElapsedTime(moc);

        if (!dauVan.ToHashSet().SetEquals(so.DauVan))
        {
            throw KhongChotDuoc("Số báo cáo của kỳ vừa đổi sau khi đối chiếu — chốt lại.");
        }

        // Hỏi SAU CÙNG: khoá kỳ chốt không chặn sổ cái, hỏi muộn thì thấy được nhiều bút toán hơn. Luôn hỏi, kể cả khi công tắc
        // `REP-003` tắt (`D-755` (2)).
        var hetKyUtc = NgayKinhDoanh.KetThucUtc(so.PhamVi.Den, _tuyChon.Value.GioLechUtc);

        if (await _soCai.GetEarliestOccurredAsync(so.BatDauUtc - BienButToanTre, hetKyUtc) is not null)
        {
            throw KhongChotDuoc(
                $"Có bút toán kho mới ghi vào kỳ, kể cả bút toán ghi trong {BienButToanTre.TotalMinutes:0} phút trước lúc bắt đầu đối chiếu"
                + $" — chờ {BienButToanTre.TotalMinutes:0} phút sau bút toán cuối rồi chốt lại.");
        }

        return thoiGian;
    }

    /// <summary>
    /// CHỐT KỲ, DƯỚI KHOÁ, sau <see cref="KiemConNguyenAsync"/>: ghi kết quả so trước khoá. Chỉ đóng dòng đã mở TRƯỚC vòng so và
    /// nay còn mở; dòng lượt khác mở sau đó giữ nguyên, để câu đếm của bên gọi thấy nó (`D-755` (5)). Bên gọi lưu.
    /// </summary>
    /// <returns>Số dòng đã đóng theo phép chiếu, cho <see cref="GhiNhanDaDong"/>.</returns>
    public async Task<IReadOnlyDictionary<RepProjection, int>> GhiKetQuaAsync(KetQuaSoTruoc so)
    {
        ArgumentNullException.ThrowIfNull(so);

        var dangMo = (await DocDongMoAsync(so.PhamVi.Tu, so.PhamVi.Den)).ToLookup(x => (x.Projection, x.Ngay));
        var duocDong = new List<RepConsistencyCheck>();

        foreach (var lo in so.KetQua.Values.SelectMany(x => x.IdDuocDong).Chunk(SoIdMotCau))
        {
            duocDong.AddRange(await _lech.GetListAsync(x => lo.Contains(x.Id) && x.ResolvedAtUtc == null));
        }

        var dongTheoNgay = duocDong.ToLookup(x => (x.Projection, x.FactDate));
        var daDong = new Dictionary<RepProjection, int>();

        foreach (var (khoa, gon) in so.KetQua.OrderBy(x => x.Key.Projection).ThenBy(x => x.Key.Ngay))
        {
            var (_, _, soDong) = await GhiDongLechAsync(
                khoa.Projection, khoa.Ngay, BoDongDaMo(gon, dangMo[khoa]), dongTheoNgay[khoa].ToList(), runId: null);

            daDong[khoa.Projection] = daDong.GetValueOrDefault(khoa.Projection) + soDong;
        }

        return daDong;
    }

    /// <summary>
    /// Bỏ các lệch mà lượt đối chiếu khác vừa mở dòng trong lúc chốt kỳ so: chèn nữa là trùng unique dòng mở. Phần vượt trần
    /// không được giữ nên không trừ được; <see cref="LechMoi.TongThat"/> khi đó là cận trên.
    /// </summary>
    private static KetQuaNgayGon BoDongDaMo(KetQuaNgayGon gon, IEnumerable<DongMo> dangMo)
    {
        if (gon.Moi.Count == 0)
        {
            return gon;
        }

        var daCo = dangMo.Select(x => (x.Kind, x.FactKey)).ToHashSet();

        return gon with
        {
            Moi = gon.Moi
                .Select(nhom =>
                {
                    var conLai = nhom.Dong.Where(x => !daCo.Contains((x.Kind, x.FactKey))).ToList();
                    return nhom with { TongThat = nhom.TongThat - (nhom.Dong.Count - conLai.Count), Dong = conLai };
                })
                .Where(nhom => nhom.Dong.Count > 0)
                .ToList()
        };
    }

    /// <summary>Các dòng lệch đang mở của khoảng, chiếu cột nên không entity nào bị theo dõi.</summary>
    private async Task<List<DongMo>> DocDongMoAsync(DateOnly tu, DateOnly den)
    {
        var q = await _lech.GetQueryableAsync();

        return await _chay.ToListAsync(q
            .Where(x => x.ResolvedAtUtc == null && x.FactDate >= tu && x.FactDate <= den)
            .Select(x => new DongMo(x.Id, x.Projection, x.FactDate, x.MismatchKind, x.FactKey)));
    }

    /// <summary>Kỳ không chốt được vì có gì đó vừa đổi: `409`, không ghi gì, người dùng bấm lại.</summary>
    internal static BusinessException KhongChotDuoc(string lyDo)
        => new BusinessException(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa)
            .WithData("khoa", ReportingLockKeys.TenKhongGian(ReportingLockKeys.KhongGianKyChot))
            .WithData("lyDo", lyDo);

    /// <param name="projection">`null` ⇒ danh sách mặc định, cũng là danh sách chốt kỳ đối chiếu lại.</param>
    public async Task<KetQuaDoiChieuKhoang> DoiChieuKhoangAsync(
        DateOnly from,
        DateOnly to,
        RepProjection? projection,
        bool ghiRunLog,
        Guid? requestedBy)
    {
        var dsProjection = DanhSachCanSo(projection);

        var boSo = BoSoMoi();

        var luc = _dongHo.Now.ToUniversalTime();
        var soNgayKhoang = to.DayNumber - from.DayNumber + 1;

        // Đọc sau khoá đối chiếu của bên gọi: không lượt chốt kỳ nào commit được nên danh sách không đổi giữa lượt.
        var kyChot = await _congKyChot.DocKyDaChotAsync();

        var soNgayDaSo = 0;
        var soDongLech = 0;
        var soDongLechMoi = 0;
        var daDong = new Dictionary<RepProjection, int>();

        foreach (var p in dsProjection)
        {
            RepRunLog? run = null;

            if (ghiRunLog)
            {
                var runId = _guid.Create();

                run = new RepRunLog(
                    runId,
                    RepRunLog.TenJob.Reconcile,
                    p,
                    from,
                    to,
                    soNgayKhoang,
                    RepRunLog.LyDoHeThong.DoiChieu,
                    requestedBy,
                    RepIdempotency.Reconcile(_tenant.Id, p, runId));

                run.BatDau(luc, null);
                await _lanChay.InsertAsync(run);
            }

            for (var ngay = from; ngay <= to; ngay = ngay.AddDays(1))
            {
                var (soLech, soMoi, soDong) = await DoiChieuMotNgayAsync(Chon(boSo, p), ngay, to, kyChot, run?.Id);

                soNgayDaSo++;
                soDongLech += soLech;
                soDongLechMoi += soMoi;
                daDong[p] = daDong.GetValueOrDefault(p) + soDong;

                if (run is not null)
                {
                    run.GhiCuaSo(ngay, soLech);
                }
            }

            if (run is not null)
            {
                run.HoanTat(luc);
                await _lanChay.UpdateAsync(run);
            }
        }

        var ketQua = new KetQuaDoiChieuDto
        {
            SoNgayDaSo = soNgayDaSo,
            SoDongLech = soDongLech,
            SoDongLechMoi = soDongLechMoi,
            SoDongDaDong = daDong.Values.Sum()
        };

        return new KetQuaDoiChieuKhoang(ketQua, daDong);
    }

    /// <summary>Phép chiếu mà một lượt đối chiếu hay một lượt so chỉ đọc đi qua.</summary>
    public IReadOnlyList<RepProjection> DanhSachCanSo(RepProjection? projection)
        => projection is { } mot ? [mot] : DanhSachMacDinh();

    /// <summary>
    /// SO CHỈ ĐỌC một khoảng của một phép chiếu (`D-184`): cùng bộ so với đối chiếu, không khoá đối chiếu, không dòng lệch,
    /// không dòng lượt. Mỗi ngày một UoW `RepeatableRead` riêng để nguồn và read-model đọc cùng một ảnh; UoW đó KHÔNG bao
    /// giờ commit nên đường này không ghi được gì.
    /// </summary>
    public async Task<IReadOnlyList<(DateOnly Ngay, KetQuaSoNgay KetQua)>> SoKhongGhiAsync(
        RepProjection projection, DateOnly from, DateOnly to)
    {
        var boSo = TaoBoSo(projection);
        var ket = new List<(DateOnly, KetQuaSoNgay)>();

        for (var ngay = from; ngay <= to; ngay = ngay.AddDays(1))
        {
            using var uow = _uow.Begin(requiresNew: true, isTransactional: true, isolationLevel: IsolationLevel.RepeatableRead);

            var kyChot = await _congKyChot.DocKyDaChotAsync();

            ket.Add((ngay, await boSo.SoNgayAsync(ngay, to, kyChot)));
        }

        return ket;
    }

    /// <summary>Một bộ so MỚI của phép chiếu, cho bên tự đi từng đoạn ngày liền nhau (L3, chốt kỳ).</summary>
    public IBoSoO TaoBoSo(RepProjection projection) => Chon(BoSoMoi(), projection);

    /// <summary>Lấy mới mỗi lượt: bộ so giữ trạng thái giữa các ngày.</summary>
    private Dictionary<RepProjection, IBoSoO> BoSoMoi() => _dichVu.GetServices<IBoSoO>().ToDictionary(x => x.Projection);

    /// <summary>
    /// Đối chiếu MỘT ngày trong UoW transactional của bên gọi: giữ khoá đối chiếu, đọc kỳ chốt, so, lưu. KHÔNG commit; bên gọi
    /// gọi <see cref="GhiNhanDaDong"/> sau khi commit.
    /// </summary>
    public async Task<(int SoDongLech, int SoDongDaDong)> DoiChieuNgayAsync(
        IBoSoO boSo, DateOnly ngay, DateOnly denNgay, Guid runId)
    {
        await _congKyChot.GiuDeDoiChieuAsync();

        var kyChot = await _congKyChot.DocKyDaChotAsync();
        var (soLech, _, soDong) = await DoiChieuMotNgayAsync(boSo, ngay, denNgay, kyChot, runId);

        await LuuDoiChieuAsync();

        return (soLech, soDong);
    }

    /// <summary>
    /// Lưu dòng lệch vừa chèn/đóng, KHÔNG commit. Không có UoW ⇒ để ném: bỏ qua im lặng thì chốt kỳ lại không đếm lệch vừa thấy.
    /// </summary>
    public async Task LuuDoiChieuAsync()
    {
        try
        {
            await _uow.Current!.SaveChangesAsync();
        }
        catch (Exception ex) when (LaTrungDuyNhat(ex))
        {
            // Có khoá đối chiếu rồi thì chỉ gặp khi ai đó ghi ngoài hai đường gọi. Giao dịch đã hỏng ⇒ không thử lại ở đây.
            throw new BusinessException(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa, innerException: ex)
                .WithData("khoa", ReportingLockKeys.TenKhongGian(ReportingLockKeys.KhongGianDoiChieu))
                .WithData("lyDo", "Một lượt đối chiếu KHÁC vừa ghi cùng dòng lệch — thử lại.");
        }
    }

    /// <summary>Gọi SAU khi lưu (chốt kỳ: sau khi qua `0014`), để không báo số dòng đóng của giao dịch đã lùi.</summary>
    public void GhiNhanDaDong(DateOnly from, DateOnly to, IReadOnlyDictionary<RepProjection, int> daDong)
    {
        foreach (var (projection, soDong) in daDong.Where(x => x.Value > 0))
        {
            _nhatKy.LogInformation(
                "Đối chiếu {Projection} {From}..{To}: đóng {SoDong} dòng lệch đã khớp.",
                projection.MaChuoi(), from, to, soDong);

            _metrics.ReportingProjectionFailed.Add(
                soDong,
                new KeyValuePair<string, object?>(eCommerceMetricTags.Projection, projection.MaChuoi()),
                new KeyValuePair<string, object?>(eCommerceMetricTags.Reason, "resolved"));
        }
    }

    internal static bool LaTrungDuyNhat(Exception ex)
    {
        for (var e = (Exception?)ex; e is not null; e = e.InnerException)
        {
            if (e is DbException db && ViPhamRangBuocDb.LaViPhamDuyNhat(db.SqlState))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Công tắc `REP-003` tắt ⇒ chỉ còn hai phép chiếu có trước (`REP-003-arch` §10).</summary>
    private RepProjection[] DanhSachMacDinh()
        => _tuyChon.Value.BaoCaoTonKhoKenh
            ?
            [
                RepProjection.BanHang, RepProjection.TonKho, RepProjection.TonKhoNgay, RepProjection.VongQuay,
                RepProjection.HieuSuatKenh
            ]
            : [RepProjection.BanHang, RepProjection.TonKho];

    /// <summary>Chưa có bộ so thì ném: trả "không so được" sẽ cho một lượt `Succeeded` báo "0 lệch" giả (`rep-003` §3 R3).</summary>
    private static IBoSoO Chon(IReadOnlyDictionary<RepProjection, IBoSoO> boSo, RepProjection projection)
        => boSo.GetValueOrDefault(projection)
           ?? throw new BusinessException(ReportingErrorCodes.NguonKhongHopLe)
               .WithData("projection", projection.ToString())
               .WithData("lyDo", "Phép chiếu này chưa có bộ so nên chưa đối chiếu được.");

    private async Task<(int SoLech, int SoMoi, int SoDong)> DoiChieuMotNgayAsync(
        IBoSoO boSo, DateOnly ngay, DateOnly denNgay, IReadOnlyList<KyDaChot> kyChot, Guid? runId)
    {
        // Bước SO (chỉ đọc) tách khỏi bước GHI: <see cref="SoKhongGhiAsync"/> chỉ đi bước đầu.
        var ketQua = await boSo.SoNgayAsync(ngay, denNgay, kyChot);
        var projection = boSo.Projection;

        if (ketQua.TrangThai == TrangThaiSo.KhongSoDuoc)
        {
            return (0, 0, 0);
        }

        var dangMo = await _lech.GetListAsync(x =>
            x.FactDate == ngay && x.Projection == projection && x.ResolvedAtUtc == null);

        var gon = SoDoiChieu.Gon(
            ketQua,
            dangMo.Select(x => new DongMo(x.Id, x.Projection, x.FactDate, x.MismatchKind, x.FactKey)).ToList(),
            TranDongLechMoi);

        return await GhiDongLechAsync(projection, ngay, gon, dangMo, runId);
    }

    /// <summary>
    /// Ghi dòng lệch mới và đóng dòng đã khớp theo kết quả so của một (phép chiếu, ngày). <paramref name="dangMo"/> là các dòng
    /// còn mở, đọc dưới khoá đối chiếu.
    /// </summary>
    private async Task<(int SoLech, int SoMoi, int SoDong)> GhiDongLechAsync(
        RepProjection projection, DateOnly ngay, KetQuaNgayGon gon, IReadOnlyList<RepConsistencyCheck> dangMo, Guid? runId)
    {
        var luc = _dongHo.Now.ToUniversalTime();
        var idDuocDong = gon.IdDuocDong.ToHashSet();
        var soDong = 0;

        foreach (var dong in dangMo.Where(x => idDuocDong.Contains(x.Id)))
        {
            soDong++;
            dong.DongDoDoiChieuKhop(luc);
            await _lech.UpdateAsync(dong);
        }

        var soMoi = 0;

        foreach (var nhom in gon.Moi)
        {
            if (nhom.TongThat > TranDongLechMoi)
            {
                _nhatKy.LogWarning(
                    "Đối chiếu {Projection} ngày {FactDate}: loại {MismatchKind} có {TongThat} dòng lệch mới, chỉ ghi {SoGhi}.",
                    projection.MaChuoi(), ngay, nhom.Kind, nhom.TongThat, TranDongLechMoi);
            }

            RepConsistencyCheck? dongDau = null;

            foreach (var l in nhom.Dong)
            {
                soMoi++;

                var dong = RepConsistencyCheck.GhiNhan(
                    _guid.Create(), ngay, projection, l.Kind, l.FactKey, l.ExpectedValue, l.ActualValue, luc, runId);
                dongDau ??= dong;

                await _lech.InsertAsync(dong);

                _metrics.ReportingProjectionFailed.Add(
                    1,
                    new KeyValuePair<string, object?>(eCommerceMetricTags.Projection, projection.MaChuoi()),
                    new KeyValuePair<string, object?>(eCommerceMetricTags.Reason, "mismatch"));
            }

            // `D-742`: một dòng gộp mỗi loại, không đợi commit — chốt kỳ bị `0014` huỷ dòng lệch, log là dấu vết còn lại.
            if (dongDau is not null)
            {
                _nhatKy.LogError(
                    "Đối chiếu {Projection} ngày {FactDate}, lượt {RunId}: loại {MismatchKind} có {TongThat} dòng lệch mới; dòng đầu {FactKey}, Delta {Delta}.",
                    projection.MaChuoi(), ngay, runId, nhom.Kind, nhom.TongThat, dongDau.FactKey, dongDau.Delta);
            }
        }

        return (gon.SoLech, soMoi, soDong);
    }
}
