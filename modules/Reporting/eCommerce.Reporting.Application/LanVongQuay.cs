using System.Diagnostics;
using eCommerce.Kernel.Observability;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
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
/// Làn vòng quay của `REP-003` (`REP-003-arch` §5.3, §5.4): chạy trong nhịp đêm, sau khi ảnh tồn của tenant đã xong đêm nay,
/// tính lại các ô ngày cuối kỳ bị chạm. Bên gọi mở một scope DI riêng và đổi `ICurrentTenant` TRƯỚC khi lấy dịch vụ này.
/// </summary>
public class LanVongQuay : ITransientDependency
{
    private const RepProjection PhepChieu = RepProjection.VongQuay;

    private const int ChoKhoaLanGiay = 2;

    private readonly IAbpDistributedLock _khoa;
    private readonly DonLuotChet _donLuot;
    private readonly KhungLuotChay _khung;
    private readonly ICongKyChot _congKyChot;
    private readonly IRepository<RptInventoryTurnover, Guid> _bang;
    private readonly IRepository<RptInventoryDailySnapshot, Guid> _anh;
    private readonly IRepository<RptAggDailySales, Guid> _doanhThu;
    private readonly IRepository<RptLaneMark, Guid> _moc;
    private readonly IRepository<RepRunLog, Guid> _luot;
    private readonly IAsyncQueryableExecuter _chay;
    private readonly IUnitOfWorkManager _uow;
    private readonly ISettingProvider _caiDat;
    private readonly IClock _dongHo;
    private readonly IGuidGenerator _sinhId;
    private readonly IOptions<ReportingOptions> _tuyChon;
    private readonly eCommerceMetrics _metrics;

    public LanVongQuay(
        IAbpDistributedLock khoa,
        DonLuotChet donLuot,
        KhungLuotChay khung,
        ICongKyChot congKyChot,
        IRepository<RptInventoryTurnover, Guid> bang,
        IRepository<RptInventoryDailySnapshot, Guid> anh,
        IRepository<RptAggDailySales, Guid> doanhThu,
        IRepository<RptLaneMark, Guid> moc,
        IRepository<RepRunLog, Guid> luot,
        IAsyncQueryableExecuter chay,
        IUnitOfWorkManager uow,
        ISettingProvider caiDat,
        IClock dongHo,
        IGuidGenerator sinhId,
        IOptions<ReportingOptions> tuyChon,
        eCommerceMetrics metrics)
    {
        _khoa = khoa;
        _donLuot = donLuot;
        _khung = khung;
        _congKyChot = congKyChot;
        _bang = bang;
        _anh = anh;
        _doanhThu = doanhThu;
        _moc = moc;
        _luot = luot;
        _chay = chay;
        _uow = uow;
        _caiDat = caiDat;
        _dongHo = dongHo;
        _sinhId = sinhId;
        _tuyChon = tuyChon;
        _metrics = metrics;
    }

    /// <summary>
    /// Một lần mỗi đêm, chỉ BẮT ĐẦU trước <paramref name="hanKhung"/> (`D-740`). Ảnh tồn chưa xong đêm nay thì chờ nhịp sau.
    /// Bên gọi đã xét công tắc.
    /// </summary>
    public async Task ChayBanDemAsync(Guid? tenantId, DateOnly ngayNhip, DateTime hanKhung, string tenJob, ILogger nhatKy)
    {
        var gioLech = _tuyChon.Value.GioLechUtc;

        if (LanTongHop.DaXong(await LanTongHop.TimMocAsync(_moc, tenantId, PhepChieu), ngayNhip, gioLech)
            || !LanTongHop.DaXong(
                await LanTongHop.TimMocAsync(_moc, tenantId, RepProjection.TonKhoNgay), ngayNhip, gioLech)
            || HetKhung(tenantId, hanKhung, tenJob, nhatKy))
        {
            return;
        }

        var khoa = ReportingLockKeys.Aggregate(tenantId, PhepChieu);
        await using var giu = await _khoa.TryAcquireAsync(khoa, TimeSpan.FromSeconds(ChoKhoaLanGiay));

        if (giu is null)
        {
            nhatKy.LogWarning("JOB {Job}: bỏ nhịp tenant {TenantId} — khoá {LockKey} đang bận.", tenJob, tenantId, khoa);
            _metrics.LockSkipped.Add(1, LanTongHop.TagModule());
            return;
        }

        var runId = _sinhId.Create();

        try
        {
            await ChayDuoiKhoaAsync(tenantId, runId, ngayNhip, hanKhung, gioLech, tenJob, nhatKy);
        }
        catch (Exception ex)
        {
            await LanTongHop.GhiDongLoiAsync(
                _luot, _uow, _dongHo, _metrics, nhatKy, tenJob, tenantId, PhepChieu, runId, ngayNhip, ex);
        }
    }

    private async Task ChayDuoiKhoaAsync(
        Guid? tenantId, Guid runId, DateOnly ngayNhip, DateTime hanKhung, int gioLech, string tenJob, ILogger nhatKy)
    {
        // `false` ⇒ còn lượt kẹt chưa dọn được; bước dọn đã đếm và log.
        if (!await _donLuot.DonCuaLanAsync(PhepChieu))
        {
            return;
        }

        var moc = await LanTongHop.LayHoacTaoMocAsync(_moc, _uow, _sinhId, _dongHo, tenantId, PhepChieu);

        // Kiểm lại DƯỚI khoá: Host khác có thể vừa chạy xong.
        if (LanTongHop.DaXong(moc, ngayNhip, gioLech))
        {
            return;
        }

        var batDau = LanTongHop.BayGio(_dongHo);
        var tap = await LapTapNgayAsync(tenantId, moc.ReadThroughUtc, batDau, ngayNhip, gioLech);

        if (tap.SoNgayDaChot > 0)
        {
            nhatKy.LogInformation(
                "JOB {Job}: tenant {TenantId} bỏ {SoNgay} ô vòng quay có ngày cuối kỳ đã chốt.",
                tenJob, tenantId, tap.SoNgayDaChot);
        }

        // Không còn ô nào: không tạo lượt, mốc vẫn tiến.
        if (tap.CacNgay.Count > 0)
        {
            // Kiểm khung lần hai, ngay trước pha 1.
            if (HetKhung(tenantId, hanKhung, tenJob, nhatKy))
            {
                return;
            }

            var run = LanTongHop.TaoRun(runId, tenantId, PhepChieu, tap.CacNgay[0], tap.CacNgay[^1], tap.CacNgay.Count);
            var batDauDo = Stopwatch.GetTimestamp();

            if (await _khung.ChayAsync(run, tap.CacNgay, tenJob, nhatKy, luotMoi: true) is not { } xongLuc)
            {
                return;
            }

            var ketQua = await _luot.GetAsync(runId);

            nhatKy.LogInformation(
                "JOB {Job}: lượt {RunId} {Projection} tenant {TenantId} {FromDate}..{ToDate} ⇒ {Status} trong {DurationMs} ms.",
                tenJob, runId, PhepChieu.MaChuoi(), tenantId, ketQua.FromDate, ketQua.ToDate, ketQua.Status,
                (long)Stopwatch.GetElapsedTime(batDauDo).TotalMilliseconds);

            if (xongLuc >= hanKhung)
            {
                nhatKy.LogWarning(
                    "JOB {Job}: lượt {RunId} tenant {TenantId} xong sau 05:00 — bắt đầu {BatDau:O}, xong {Xong:O}, {SoNgay} ngày.",
                    tenJob, runId, tenantId, batDau, xongLuc, tap.CacNgay.Count);
            }

            // `MotPhan`/`ThatBai` không đổi hai mốc, nên nhịp sau đọc lại đủ cửa sổ.
            if (ketQua.Status != RepRunStatus.Succeeded)
            {
                return;
            }
        }

        await LanTongHop.GhiNhanThanhCongAsync(_moc, _uow, _dongHo, moc.Id, batDau);
    }

    /// <summary>
    /// Ô phải tính lại (`REP-003-arch` §5.4): kỳ kết thúc trong cửa sổ đọc lại mà chưa có dòng; kỳ chạm ngày ảnh tồn vừa ghi;
    /// kỳ chạm ngày có ô doanh thu vừa tổng hợp. Một UoW chỉ đọc; cổng `0011` vẫn kiểm lại dưới khoá ở bộ ghi.
    /// </summary>
    private async Task<TapNgay> LapTapNgayAsync(
        Guid? tenantId, DateTime? docToiUtc, DateTime batDau, DateOnly ngayNhip, int gioLech)
    {
        var lookback = ReportingSettingNames.DocLookbackNgay(await _caiDat.GetOrNullAsync(ReportingSettingNames.LookbackNgay));
        var dauCuaSo = LanTongHop.DauCuaSo(batDau, docToiUtc, lookback);

        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);

        var kyChot = await _congKyChot.DocKyDaChotAsync();
        var thieuDong = await KetThucThieuDongAsync(tenantId, NgayKinhDoanh.TuUtc(dauCuaSo, gioLech), ngayNhip);
        var ngayTon = await NgayTonVuaGhiAsync(tenantId, dauCuaSo);

        var doanhThu = await _doanhThu.GetQueryableAsync();
        var ngayGiaVon = await _chay.ToListAsync(
            doanhThu.Where(x => x.TenantId == tenantId && x.Nguon != NguonBaoCao.TonKho && x.AggregatedAtUtc >= dauCuaSo)
                .Select(x => x.BusinessDate)
                .Distinct());

        await uow.CompleteAsync();

        return TapNgayVongQuay.Tinh(ngayNhip, thieuDong, ngayTon, ngayGiaVon, kyChot);
    }

    /// <summary>Kỳ đã kết thúc từ <paramref name="tuNgay"/>, có ảnh tồn trong kỳ mà chưa có dòng vòng quay.</summary>
    private async Task<List<DateOnly>> KetThucThieuDongAsync(Guid? tenantId, DateOnly tuNgay, DateOnly homNay)
    {
        var ketQua = new List<DateOnly>();
        var bang = await _bang.GetQueryableAsync();
        var anh = await _anh.GetQueryableAsync();

        for (var ngay = tuNgay; ngay < homNay; ngay = ngay.AddDays(1))
        {
            foreach (var ky in KyVongQuay.KetThucTai(ngay))
            {
                var daCo = await _chay.AnyAsync(
                    bang.Where(x => x.TenantId == tenantId && x.PeriodStart == ky.Tu && x.PeriodEnd == ky.Den));

                if (!daCo && await _chay.AnyAsync(
                        anh.Where(x => x.TenantId == tenantId && x.BusinessDate >= ky.Tu && x.BusinessDate <= ky.Den)))
                {
                    ketQua.Add(ngay);
                    break;
                }
            }
        }

        return ketQua;
    }

    /// <summary>
    /// Ngày các lượt ghi ảnh tồn (làn hoặc rebuild) đã commit trong cửa sổ. Không bỏ ngày nay đã `DaChot`: ngày đó có thể
    /// được ghi trước lúc chốt và còn chạm kỳ đang mở. Ô có ngày cuối kỳ đã chốt do <see cref="TapNgayVongQuay"/> bỏ.
    /// </summary>
    private async Task<HashSet<DateOnly>> NgayTonVuaGhiAsync(Guid? tenantId, DateTime dauCuaSo)
    {
        var luot = await _luot.GetQueryableAsync();
        var khoang = await _chay.ToListAsync(
            luot.Where(x => x.TenantId == tenantId && x.Projection == RepProjection.TonKhoNgay
                    && (x.JobName == RepRunLog.TenJob.Aggregate || x.JobName == RepRunLog.TenJob.Rebuild)
                    && x.CheckpointDate != null && (x.StartedAtUtc >= dauCuaSo || x.FinishedAtUtc >= dauCuaSo))
                .Select(x => new { x.FromDate, x.CheckpointDate }));

        var ngayTon = new HashSet<DateOnly>();

        foreach (var x in khoang)
        {
            for (var ngay = x.FromDate; ngay <= x.CheckpointDate!.Value; ngay = ngay.AddDays(1))
            {
                ngayTon.Add(ngay);
            }
        }

        return ngayTon;
    }

    private bool HetKhung(Guid? tenantId, DateTime hanKhung, string tenJob, ILogger nhatKy)
    {
        if (LanTongHop.BayGio(_dongHo) < hanKhung)
        {
            return false;
        }

        nhatKy.LogWarning("JOB {Job}: hết khung 01:00–05:00, làn vòng quay của tenant {TenantId} chưa chạy.", tenJob, tenantId);
        return true;
    }
}
