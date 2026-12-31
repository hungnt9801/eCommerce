using System.Diagnostics;
using eCommerce.Kernel.Observability;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.Reporting;

/// <summary>
/// **ĐỐI CHIẾU ĐÊM L3** (`REP-003-arch` §5.6) cho một (tenant, phép chiếu). Gọi từ worker đêm, trong một scope DI đã đổi tenant.
/// Mỗi ngày một UoW; dòng lượt `Reconcile` tạo và kết thúc trong một UoW cuối nên không bao giờ kẹt `Running`.
/// </summary>
public class DoiChieuDem : ITransientDependency
{
    public const int SoLuotToiDaMotDem = 3;

    private const int ChoKhoaLanGiay = 2;

    private const int SoGioLanVuaGhi = 24;

    private static readonly TimeSpan BienDocLai = TimeSpan.FromMinutes(15);

    private readonly DoiChieuBaoCaoService _doiChieu;
    private readonly IRepository<RepRunLog, Guid> _lanChay;
    private readonly IRepository<RptLaneMark, Guid> _moc;
    private readonly ICongKyChot _congKyChot;
    private readonly IUnitOfWorkManager _uow;
    private readonly IAbpDistributedLock _khoa;
    private readonly ISettingProvider _caiDat;
    private readonly IAsyncQueryableExecuter _chay;
    private readonly IClock _dongHo;
    private readonly IGuidGenerator _guid;
    private readonly eCommerceMetrics _metrics;
    private readonly ILogger<DoiChieuDem> _nhatKy;

    public DoiChieuDem(
        DoiChieuBaoCaoService doiChieu,
        IRepository<RepRunLog, Guid> lanChay,
        IRepository<RptLaneMark, Guid> moc,
        ICongKyChot congKyChot,
        IUnitOfWorkManager uow,
        IAbpDistributedLock khoa,
        ISettingProvider caiDat,
        IAsyncQueryableExecuter chay,
        IClock dongHo,
        IGuidGenerator guid,
        eCommerceMetrics metrics,
        ILogger<DoiChieuDem> nhatKy)
    {
        _doiChieu = doiChieu;
        _lanChay = lanChay;
        _moc = moc;
        _congKyChot = congKyChot;
        _uow = uow;
        _khoa = khoa;
        _caiDat = caiDat;
        _chay = chay;
        _dongHo = dongHo;
        _guid = guid;
        _metrics = metrics;
        _nhatKy = nhatKy;
    }

    /// <param name="hanKhung">05:00 của <paramref name="ngayNhip"/>: chỉ BẮT ĐẦU trước hạn, đã bắt đầu thì chạy hết.</param>
    public async Task ChayAsync(IPhanDoiChieuDem phan, Guid? tenantId, DateOnly ngayNhip, DateTime hanKhung, int gioLech)
    {
        ArgumentNullException.ThrowIfNull(phan);

        var projection = phan.Projection;

        if (BayGio() >= hanKhung || !await DenLuotAsync(projection, tenantId, ngayNhip, gioLech))
        {
            return;
        }

        // Cùng khoá với làn của phép chiếu, để không so giữa lúc làn đang ghi.
        var khoa = ReportingLockKeys.Aggregate(tenantId, projection);
        await using var giu = await _khoa.TryAcquireAsync(khoa, TimeSpan.FromSeconds(ChoKhoaLanGiay));

        if (giu is null)
        {
            _nhatKy.LogWarning("Đối chiếu đêm: bỏ nhịp tenant {TenantId} — khoá {LockKey} đang bận.", tenantId, khoa);
            _metrics.LockSkipped.Add(1, TagModule());
            return;
        }

        // Kiểm lại DƯỚI khoá: Host khác có thể vừa so xong.
        if (!await DenLuotAsync(projection, tenantId, ngayNhip, gioLech))
        {
            return;
        }

        // Giờ bắt đầu lấy trước khi so: lượt thuộc đêm nào và trần 3 lượt đều tính theo giờ này.
        var batDau = BayGio();

        if (batDau < hanKhung)
        {
            await ChayLuotAsync(phan, tenantId, batDau, ngayNhip, gioLech);
        }
    }

    /// <summary>
    /// Đêm nay còn phải so không: làn đã xong (theo giờ BẮT ĐẦU của nhịp làn) hoặc đã từ 04:30; chưa có lượt hệ thống
    /// `Succeeded` và chưa đủ 3 lượt. Lượt do người gọi không tính.
    /// </summary>
    private async Task<bool> DenLuotAsync(RepProjection projection, Guid? tenantId, DateOnly ngayNhip, int gioLech)
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);

        var trangThai = await LuotDemNayAsync(projection, tenantId, ngayNhip, gioLech);
        var den = trangThai.Count < SoLuotToiDaMotDem && !trangThai.Contains(RepRunStatus.Succeeded);

        if (den && BayGio() < KhungGioDem.MocKhongChoLanUtc(ngayNhip, gioLech))
        {
            var moc = await _moc.FindAsync(x => x.TenantId == tenantId && x.Projection == projection);
            den = moc?.ReadThroughUtc is { } docToi && NgayKinhDoanh.TuUtc(docToi, gioLech) == ngayNhip;
        }

        await uow.CompleteAsync();
        return den;
    }

    private async Task<List<RepRunStatus>> LuotDemNayAsync(
        RepProjection projection, Guid? tenantId, DateOnly ngayNhip, int gioLech)
    {
        var tu = NgayKinhDoanh.BatDauUtc(ngayNhip, gioLech);
        var den = NgayKinhDoanh.KetThucUtc(ngayNhip, gioLech);
        var q = await LuotHeThongAsync(projection, tenantId);

        return await _chay.ToListAsync(q.Where(x => x.StartedAtUtc >= tu && x.StartedAtUtc < den).Select(x => x.Status));
    }

    private async Task<IQueryable<RepRunLog>> LuotHeThongAsync(RepProjection projection, Guid? tenantId)
        => (await _lanChay.GetQueryableAsync()).Where(x =>
            x.TenantId == tenantId && x.JobName == RepRunLog.TenJob.Reconcile && x.Projection == projection
            && x.RequestedBy == null);

    private async Task ChayLuotAsync(
        IPhanDoiChieuDem phan, Guid? tenantId, DateTime batDau, DateOnly ngayNhip, int gioLech)
    {
        var projection = phan.Projection;
        var runId = _guid.Create();
        var moc = Stopwatch.GetTimestamp();
        IReadOnlyList<DateOnly> cacNgay = [];
        var daSo = new List<(DateOnly Ngay, int SoLech)>();
        var thoiGian = new ThoiGianSoTon();
        Action? sauKhiGhi;

        try
        {
            (cacNgay, var dauCuaSo) = await LapTapNgayAsync(phan, tenantId, batDau, ngayNhip, gioLech);

            foreach (var doan in TapNgayDoiChieu.ChiaDoanLien(cacNgay))
            {
                var boSo = _doiChieu.TaoBoSo(projection);

                foreach (var ngay in doan)
                {
                    int soLech, soDong;

                    using (var uow = _uow.Begin(requiresNew: true, isTransactional: true))
                    {
                        (soLech, soDong) = await _doiChieu.DoiChieuNgayAsync(boSo, ngay, doan[^1], runId);
                        await uow.CompleteAsync();
                    }

                    _doiChieu.GhiNhanDaDong(ngay, ngay, new Dictionary<RepProjection, int> { [projection] = soDong });
                    daSo.Add((ngay, soLech));
                }

                Cong(thoiGian, boSo.ThoiGian);
            }

            using (var uow = _uow.Begin(requiresNew: true, isTransactional: false))
            {
                sauKhiGhi = await phan.KiemCuoiLuotAsync(new BoiCanhKetLuot(runId, tenantId, batDau, dauCuaSo));
                await uow.CompleteAsync();
            }

            await GhiDongLuotAsync(runId, tenantId, projection, cacNgay, daSo, batDau, maLoi: null);
        }
        catch (BusinessException ex) when (ex.Code == eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa && daSo.Count == 0)
        {
            // Chưa so được ngày nào: là bỏ nhịp, không tính vào 3 lượt.
            _nhatKy.LogWarning(ex,
                "Đối chiếu đêm: bỏ nhịp tenant {TenantId} — hết hạn chờ khoá {LockKey}.", tenantId, ex.Data["khoa"]);
            _metrics.LockTimeout.Add(1, TagModule());
            return;
        }
        catch (Exception ex)
        {
            await GhiLuotLoiAsync(runId, tenantId, projection, cacNgay, daSo, batDau, ngayNhip, gioLech, ex);
            return;
        }

        _nhatKy.LogInformation(
            "Đối chiếu đêm: lượt {RunId} {JobName} {Projection} tenant {TenantId} {FromDate}..{ToDate}, {SoNgay} ngày, "
            + "{SoDongLech} dòng lệch: DurationMs {DurationMs}, BalanceMs {BalanceMs}, MovementMs {MovementMs}, "
            + "CostMs {CostMs}, ReadModelMs {ReadModelMs}.",
            runId, RepRunLog.TenJob.Reconcile, projection.MaChuoi(), tenantId, cacNgay[0], cacNgay[^1], cacNgay.Count,
            daSo.Sum(x => x.SoLech),
            (long)Stopwatch.GetElapsedTime(moc).TotalMilliseconds,
            (long)thoiGian.SoDu.TotalMilliseconds,
            (long)thoiGian.PhatSinh.TotalMilliseconds,
            (long)thoiGian.GiaVon.TotalMilliseconds,
            (long)thoiGian.ReadModel.TotalMilliseconds);

        sauKhiGhi?.Invoke();
    }

    private static void Cong(ThoiGianSoTon tong, ThoiGianSoTon? them)
    {
        if (them is null)
        {
            return;
        }

        tong.SoDu += them.SoDu;
        tong.PhatSinh += them.PhatSinh;
        tong.GiaVon += them.GiaVon;
        tong.ReadModel += them.ReadModel;
    }

    private async Task<(IReadOnlyList<DateOnly> CacNgay, DateTime DauCuaSoUtc)> LapTapNgayAsync(
        IPhanDoiChieuDem phan, Guid? tenantId, DateTime batDau, DateOnly ngayNhip, int gioLech)
    {
        var projection = phan.Projection;
        var lookback = ReportingSettingNames.DocLookbackNgay(await _caiDat.GetOrNullAsync(ReportingSettingNames.LookbackNgay));

        using var uow = _uow.Begin(requiresNew: true, isTransactional: true);

        var kyChot = await _congKyChot.DocKyDaChotAsync();
        var tu24Gio = batDau.AddHours(-SoGioLanVuaGhi);
        var lan = (await _lanChay.GetQueryableAsync()).Where(x =>
            x.TenantId == tenantId && x.JobName == RepRunLog.TenJob.Aggregate && x.Projection == projection
            && x.CheckpointDate != null && (x.StartedAtUtc >= tu24Gio || x.FinishedAtUtc >= tu24Gio));
        var lanVuaGhi = await _chay.ToListAsync(lan.Select(x => new { x.FromDate, x.CheckpointDate }));

        // Cửa sổ đọc lại (§5.2) theo mốc của lượt đối chiếu đêm thành công trước, để Host nghỉ dài không sót bút toán.
        var xong = (await LuotHeThongAsync(projection, tenantId)).Where(x => x.Status == RepRunStatus.Succeeded);
        var truoc = await _chay.FirstOrDefaultAsync(
            xong.OrderByDescending(x => x.StartedAtUtc).Select(x => x.StartedAtUtc));
        var dauCuaSo = batDau.AddDays(-KhoangTongHop.SoNgayLanDau);

        if (truoc is { } lanTruoc)
        {
            var theoLookback = batDau.AddDays(-lookback);
            var theoMoc = DateTime.SpecifyKind(lanTruoc, DateTimeKind.Utc) - BienDocLai;
            dauCuaSo = theoMoc < theoLookback ? theoMoc : theoLookback;
        }

        var them = await phan.NgayThemAsync(new BoiCanhDoiChieuDem(ngayNhip, dauCuaSo, gioLech, kyChot));

        await uow.CompleteAsync();

        var cacNgay = TapNgayDoiChieu.Tinh(
            ngayNhip, lookback, lanVuaGhi.Select(x => (x.FromDate, x.CheckpointDate!.Value)), them, kyChot);

        return (cacNgay, dauCuaSo);
    }

    /// <summary>Một dòng `Reconcile` đã kết thúc, ở UoW riêng. Đã có dòng <paramref name="runId"/> ⇒ thôi.</summary>
    private async Task GhiDongLuotAsync(
        Guid runId, Guid? tenantId, RepProjection projection, IReadOnlyList<DateOnly> cacNgay,
        IReadOnlyList<(DateOnly Ngay, int SoLech)> daSo, DateTime batDau, string? maLoi)
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: true);

        if (await _lanChay.FindAsync(runId) is null)
        {
            var run = new RepRunLog(
                runId, RepRunLog.TenJob.Reconcile, projection, cacNgay[0], cacNgay[^1], cacNgay.Count,
                RepRunLog.LyDoHeThong.DoiChieuDem, null, RepIdempotency.Reconcile(tenantId, projection, runId));

            run.BatDau(batDau, Environment.MachineName);

            foreach (var (ngay, soLech) in daSo)
            {
                run.GhiCuaSo(ngay, soLech);
            }

            if (maLoi is null)
            {
                run.HoanTat(BayGio());
            }
            else if (run.WindowsDone > 0 && run.WindowsDone < run.WindowsTotal)
            {
                run.MotPhan(maLoi);
            }
            else
            {
                run.ThatBai(maLoi, BayGio());
            }

            await _lanChay.InsertAsync(run);
        }

        await uow.CompleteAsync();
    }

    private async Task GhiLuotLoiAsync(
        Guid runId, Guid? tenantId, RepProjection projection, IReadOnlyList<DateOnly> cacNgay,
        IReadOnlyList<(DateOnly Ngay, int SoLech)> daSo, DateTime batDau, DateOnly ngayNhip, int gioLech, Exception loi)
    {
        var maLoi = NhatKyAggregate.MaLoi(loi);
        var khoa = loi is BusinessException { Code: eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa } ? loi.Data["khoa"] : null;

        if (khoa is null)
        {
            _nhatKy.LogError(loi,
                "Đối chiếu đêm: lượt {RunId} {Projection} tenant {TenantId} hỏng ({LastErrorCode}).",
                runId, projection.MaChuoi(), tenantId, maLoi);
        }
        else
        {
            _nhatKy.LogWarning(loi,
                "Đối chiếu đêm: lượt {RunId} {Projection} tenant {TenantId} dừng — hết hạn chờ khoá {LockKey}.",
                runId, projection.MaChuoi(), tenantId, khoa);
            _metrics.LockTimeout.Add(1, TagModule());
        }

        try
        {
            // Hỏng ngay lúc lập tập ngày thì chưa có ngày nào: ghi hôm qua, đối chiếu không bao giờ quá ngày đó.
            var ngayCuaLuot = cacNgay.Count > 0 ? cacNgay : [ngayNhip.AddDays(-1)];
            await GhiDongLuotAsync(runId, tenantId, projection, ngayCuaLuot, daSo, batDau, maLoi);

            _metrics.ReportingProjectionFailed.Add(
                1,
                new KeyValuePair<string, object?>(eCommerceMetricTags.Projection, projection.MaChuoi()),
                new KeyValuePair<string, object?>(eCommerceMetricTags.Reason, "error"));

            using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
            var trangThai = await LuotDemNayAsync(projection, tenantId, ngayNhip, gioLech);
            await uow.CompleteAsync();

            if (trangThai.Count >= SoLuotToiDaMotDem)
            {
                _nhatKy.LogError(
                    "Đối chiếu đêm: {Projection} tenant {TenantId} đã lỗi đủ 3 lượt, thôi tới đêm sau ({LastErrorCode}).",
                    projection.MaChuoi(), tenantId, maLoi);
            }
        }
        catch (Exception loiGhi)
        {
            _nhatKy.LogError(loiGhi,
                "Đối chiếu đêm: KHÔNG ghi được dòng RepRunLog lỗi của lượt {RunId} (xem lỗi gốc ở trên).", runId);
        }
    }

    private DateTime BayGio() => _dongHo.Now.ToUniversalTime();

    private static KeyValuePair<string, object?> TagModule() => new(eCommerceMetricTags.Module, "reporting");
}
