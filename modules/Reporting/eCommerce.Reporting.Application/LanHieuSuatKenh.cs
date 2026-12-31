using System.Diagnostics;
using eCommerce.Kernel.Observability;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.Reporting;

/// <summary>
/// Làn L2 của `REP-003` (`REP-003-arch` §5.5): tính lại các ô hiệu suất kênh bị chạm của một tenant. Chạy trong ngày sau lượt
/// `REP-002` (<see cref="ReportingAggregationWorker"/>); khi công tắc tắt hoặc nhịp job quá thưa thì chạy cùng làn đêm
/// (<see cref="ReportInventoryDailyWorker"/>). Bên gọi mở một scope DI riêng và đổi `ICurrentTenant` TRƯỚC khi lấy dịch vụ này.
/// </summary>
public class LanHieuSuatKenh : ITransientDependency
{
    private const RepProjection PhepChieu = RepProjection.HieuSuatKenh;

    private const int ChoKhoaLanGiay = 2;

    private readonly IAbpDistributedLock _khoa;
    private readonly DonLuotChet _donLuot;
    private readonly KhungLuotChay _khung;
    private readonly DocTapNgayKenh _docTap;
    private readonly DocOKenh _docO;
    private readonly ICongKyChot _congKyChot;
    private readonly IRepository<RptChannelDailyPerformance, Guid> _o;
    private readonly IRepository<RptLaneMark, Guid> _moc;
    private readonly IRepository<RepRunLog, Guid> _luot;
    private readonly IUnitOfWorkManager _uow;
    private readonly ISettingProvider _caiDat;
    private readonly IClock _dongHo;
    private readonly IGuidGenerator _sinhId;
    private readonly IOptions<ReportingOptions> _tuyChon;
    private readonly eCommerceMetrics _metrics;

    public LanHieuSuatKenh(
        IAbpDistributedLock khoa,
        DonLuotChet donLuot,
        KhungLuotChay khung,
        DocTapNgayKenh docTap,
        DocOKenh docO,
        ICongKyChot congKyChot,
        IRepository<RptChannelDailyPerformance, Guid> o,
        IRepository<RptLaneMark, Guid> moc,
        IRepository<RepRunLog, Guid> luot,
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
        _docTap = docTap;
        _docO = docO;
        _congKyChot = congKyChot;
        _o = o;
        _moc = moc;
        _luot = luot;
        _uow = uow;
        _caiDat = caiDat;
        _dongHo = dongHo;
        _sinhId = sinhId;
        _tuyChon = tuyChon;
        _metrics = metrics;
    }

    /// <summary>Tenant hiện tại có chạy làn kênh trong ngày không. Sai ⇒ làn thuộc nhịp đêm, báo cáo ghi T+1.</summary>
    public static async Task<bool> LaTrongNgayAsync(ISettingProvider caiDat)
        => ReportingSettingNames.DocKenhTrongNgay(
            await caiDat.GetOrNullAsync(ReportingSettingNames.KenhTrongNgay),
            await caiDat.GetOrNullAsync(ReportingSettingNames.NhipJobPhut));

    /// <summary>Nhịp trong ngày. Công tắc `REP-003` tắt, hoặc làn thuộc nhịp đêm ⇒ không làm gì.</summary>
    public async Task ChayTrongNgayAsync(Guid? tenantId, string tenJob, ILogger nhatKy)
    {
        if (!_tuyChon.Value.BaoCaoTonKhoKenh || !await LaTrongNgayAsync(_caiDat))
        {
            return;
        }

        await ChayAsync(tenantId, null, tenJob, nhatKy);
    }

    /// <summary>Một lần mỗi đêm, chỉ BẮT ĐẦU trước <paramref name="hanKhung"/> (`D-740`). Bên gọi đã xét công tắc và chế độ.</summary>
    public Task ChayBanDemAsync(Guid? tenantId, DateOnly ngayNhip, DateTime hanKhung, string tenJob, ILogger nhatKy)
        => ChayAsync(tenantId, (ngayNhip, hanKhung), tenJob, nhatKy);

    private async Task ChayAsync(Guid? tenantId, (DateOnly NgayNhip, DateTime HanKhung)? dem, string tenJob, ILogger nhatKy)
    {
        var gioLech = _tuyChon.Value.GioLechUtc;

        if (dem is { } truocKhoa)
        {
            if (LanTongHop.DaXong(await LanTongHop.TimMocAsync(_moc, tenantId, PhepChieu), truocKhoa.NgayNhip, gioLech))
            {
                return;
            }

            if (HetKhung(tenantId, truocKhoa.HanKhung, tenJob, nhatKy))
            {
                return;
            }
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
            await ChayDuoiKhoaAsync(tenantId, runId, dem, gioLech, tenJob, nhatKy);
        }
        catch (Exception ex)
        {
            await LanTongHop.GhiDongLoiAsync(
                _luot, _uow, _dongHo, _metrics, nhatKy, tenJob, tenantId, PhepChieu, runId,
                NgayKinhDoanh.TuUtc(LanTongHop.BayGio(_dongHo), gioLech), ex);
        }
    }

    private async Task ChayDuoiKhoaAsync(
        Guid? tenantId, Guid runId, (DateOnly NgayNhip, DateTime HanKhung)? dem, int gioLech, string tenJob, ILogger nhatKy)
    {
        // `false` ⇒ còn lượt kẹt chưa dọn được; bước dọn đã đếm và log.
        if (!await _donLuot.DonCuaLanAsync(PhepChieu))
        {
            return;
        }

        var moc = await LanTongHop.LayHoacTaoMocAsync(_moc, _uow, _sinhId, _dongHo, tenantId, PhepChieu);

        // Kiểm lại DƯỚI khoá: Host khác có thể vừa chạy xong.
        if (dem is { } duoiKhoa && LanTongHop.DaXong(moc, duoiKhoa.NgayNhip, gioLech))
        {
            return;
        }

        var batDau = LanTongHop.BayGio(_dongHo);
        var cacNgay = await LapTapNgayAsync(tenantId, moc.ReadThroughUtc, batDau, tenJob, nhatKy);

        // Không còn ngày nào: không tạo lượt, mốc vẫn tiến.
        if (cacNgay.Count > 0)
        {
            // Kiểm khung lần hai, ngay trước pha 1.
            if (dem is { } truocPha1 && HetKhung(tenantId, truocPha1.HanKhung, tenJob, nhatKy))
            {
                return;
            }

            var run = LanTongHop.TaoRun(runId, tenantId, PhepChieu, cacNgay[0], cacNgay[^1], cacNgay.Count);
            var batDauDo = Stopwatch.GetTimestamp();

            if (await _khung.ChayAsync(run, cacNgay, tenJob, nhatKy, luotMoi: true) is not { } xongLuc)
            {
                return;
            }

            var ketQua = await _luot.GetAsync(runId);

            nhatKy.LogInformation(
                "JOB {Job}: lượt {RunId} {Projection} tenant {TenantId} {FromDate}..{ToDate} ⇒ {Status} trong {DurationMs} ms.",
                tenJob, runId, PhepChieu.MaChuoi(), tenantId, ketQua.FromDate, ketQua.ToDate, ketQua.Status,
                (long)Stopwatch.GetElapsedTime(batDauDo).TotalMilliseconds);

            if (dem is { } sauLuot && xongLuc >= sauLuot.HanKhung)
            {
                nhatKy.LogWarning(
                    "JOB {Job}: lượt {RunId} tenant {TenantId} xong sau 05:00 — bắt đầu {BatDau:O}, xong {Xong:O}, {SoNgay} ngày.",
                    tenJob, runId, tenantId, batDau, xongLuc, cacNgay.Count);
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
    /// Tập ngày của lượt ghi, đã bỏ ngày giống hệt (`D-686` (1)). Ngày `DaChot` giữ nguyên để cổng `0011` gặp nó.
    /// </summary>
    private async Task<IReadOnlyList<DateOnly>> LapTapNgayAsync(
        Guid? tenantId, DateTime? docToiUtc, DateTime batDau, string tenJob, ILogger nhatKy)
    {
        var lookback = ReportingSettingNames.DocLookbackNgay(await _caiDat.GetOrNullAsync(ReportingSettingNames.LookbackNgay));
        IReadOnlyList<KyDaChot> kyChot;
        TapKenh tap;

        using (var uow = _uow.Begin(requiresNew: true, isTransactional: false))
        {
            kyChot = await _congKyChot.DocKyDaChotAsync();
            tap = await _docTap.LapAsync(LanTongHop.DauCuaSo(batDau, docToiUtc, lookback), batDau, kyChot);
            await uow.CompleteAsync();
        }

        foreach (var (ky, soSuKien) in tap.AnhChot)
        {
            nhatKy.LogInformation(
                "JOB {Job}: tenant {TenantId} bỏ {SoSuKien} sự kiện thuộc ảnh chốt của kỳ {FromDate}..{ToDate}.",
                tenJob, tenantId, soSuKien, ky.Tu, ky.Den);
        }

        var cacNgay = new List<DateOnly>();

        foreach (var ngay in tap.Ghi)
        {
            if (LuatKyChot.TimKy(kyChot, ngay) is null)
            {
                try
                {
                    if (await GiongHetAsync(ngay, kyChot))
                    {
                        continue;
                    }
                }
                catch (BusinessException)
                {
                    // Lỗi dữ liệu của riêng ngày này: giữ ngày trong tập. Khung ba pha gặp lại dưới khoá, nên ngày đứng trước vẫn
                    // được ghi. Lỗi loại khác (huỷ, hết hạn chờ, hạ tầng, lỗi lập trình) ném ngay (§5.5).
                }
            }

            cacNgay.Add(ngay);
        }

        return cacNgay;
    }

    /// <summary>Tính thử ngoài khoá, chỉ đọc, bằng đúng hàm của bộ ghi. Ngày còn lại vẫn được tính lại sau khi có khoá.</summary>
    private async Task<bool> GiongHetAsync(DateOnly ngay, IReadOnlyList<KyDaChot> kyChot)
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);

        var moi = await _docO.TinhAsync(ngay, kyChot);
        var dangLuu = await _o.GetListAsync(x => x.BusinessDate == ngay);
        await uow.CompleteAsync();

        return SoSanhOKenh.GiongHet(dangLuu, moi);
    }

    private bool HetKhung(Guid? tenantId, DateTime hanKhung, string tenJob, ILogger nhatKy)
    {
        if (LanTongHop.BayGio(_dongHo) < hanKhung)
        {
            return false;
        }

        nhatKy.LogWarning("JOB {Job}: hết khung 01:00–05:00, làn kênh của tenant {TenantId} chưa chạy.", tenJob, tenantId);
        return true;
    }
}
