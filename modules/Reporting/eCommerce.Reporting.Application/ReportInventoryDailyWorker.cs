using System.Diagnostics;
using eCommerce.Inventory.Reporting;
using eCommerce.Kernel.Observability;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;

namespace eCommerce.Reporting;

/// <summary>
/// Làn L1 của `REP-003` (`REP-003-arch` §5.3): mỗi đêm tính ảnh tồn cuối ngày cho từng tenant, rồi vòng quay
/// (<see cref="LanVongQuay"/>), rồi đối chiếu đêm L3 (§5.6, <see cref="DoiChieuDem"/>). Chỉ BẮT ĐẦU việc trong khung
/// <see cref="KhungGioDem"/>; việc đã bắt đầu thì chạy hết (`D-740`). Mốc của làn ở <see cref="RptLaneMark"/>, chỉ làn cập nhật.
/// Làn kênh (<see cref="LanHieuSuatKenh"/>) chạy ở đây khi tenant không chạy nó trong ngày (`REP-003-arch` §5.5).
/// </summary>
public class ReportInventoryDailyWorker : AsyncPeriodicBackgroundWorkerBase
{
    public const int NhipPhut = 5;

    private const int ChoKhoaLanGiay = 2;

    private const RepProjection PhepChieu = RepProjection.TonKhoNgay;

    public ReportInventoryDailyWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = NhipPhut * 60 * 1000;
        Timer.RunOnStart = true;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        Logger.LogInformation("JOB ReportInventoryDailyWorker: bắt đầu một nhịp ({JobName}, {CorrelationId}).",
            nameof(ReportInventoryDailyWorker), PhamViNhip.MaMoi(out var maNhip));

        var goc = workerContext.ServiceProvider;
        using var phamVi = PhamViNhip.Mo(Logger, goc, nameof(ReportInventoryDailyWorker), maNhip);
        var tuyChon = goc.GetRequiredService<IOptions<ReportingOptions>>().Value;

        if (!tuyChon.BaoCaoTonKhoKenh)
        {
            Logger.LogInformation("JOB ReportInventoryDailyWorker: công tắc Reporting:BaoCaoTonKhoKenh đang tắt.");
            return;
        }

        try
        {
            await ChayNhipAsync(goc, tuyChon.GioLechUtc);
        }
        finally
        {
            await DatGaugeAsync(goc);
        }
    }

    /// <summary>Host rồi từng tenant, cùng danh sách với job tổng hợp `REP-002`.</summary>
    protected virtual async Task<IReadOnlyList<Guid?>> LietKeTenantAsync(IServiceProvider goc)
    {
        using var scope = goc.CreateScope();

        return await scope.ServiceProvider.GetRequiredService<TongHopBaoCaoService>().LietKeTenantAsync();
    }

    private async Task ChayNhipAsync(IServiceProvider goc, int gioLech)
    {
        var luc = BayGio(goc.GetRequiredService<IClock>());

        if (!KhungGioDem.TrongKhung(luc, gioLech))
        {
            return;
        }

        // Tính một lần cho cả nhịp: tenant trước chạy quá 24 giờ thì giờ hiện tại lại rơi vào khung của đêm sau.
        var ngayNhip = NgayKinhDoanh.TuUtc(luc, gioLech);
        var hanKhung = KhungGioDem.HanUtc(ngayNhip, gioLech);
        IReadOnlyList<Guid?> cacTenant;

        try
        {
            cacTenant = await LietKeTenantAsync(goc);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "JOB ReportInventoryDailyWorker: KHÔNG liệt kê được tenant — bỏ nhịp này.");
            return;
        }

        for (var i = 0; i < cacTenant.Count; i++)
        {
            try
            {
                if (!await ChayMotTenantAsync(goc, cacTenant[i], ngayNhip, hanKhung, gioLech))
                {
                    await CanhBaoHetKhungAsync(goc, cacTenant.Skip(i).ToList(), ngayNhip, gioLech);
                    return;
                }
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "JOB ReportInventoryDailyWorker: nhịp của tenant {TenantId} hỏng.", cacTenant[i]);
            }
        }
    }

    /// <returns>`false` ⇔ hết khung giờ nên chưa chạy L1: bên gọi thôi cả nhịp.</returns>
    private async Task<bool> ChayMotTenantAsync(
        IServiceProvider goc, Guid? tenantId, DateOnly ngayNhip, DateTime hanKhung, int gioLech)
    {
        if (!await ChayLanTonNgayAsync(goc, tenantId, ngayNhip, hanKhung, gioLech))
        {
            return false;
        }

        await ChayLanVongQuayAsync(goc, tenantId, ngayNhip, hanKhung);
        await ChayLanKenhBanDemAsync(goc, tenantId, ngayNhip, hanKhung);
        await ChayDoiChieuDemAsync(goc, tenantId, ngayNhip, hanKhung, gioLech);
        return true;
    }

    /// <summary>Sau ảnh tồn. Lỗi không chặn làn kênh và đối chiếu đêm.</summary>
    private async Task ChayLanVongQuayAsync(IServiceProvider goc, Guid? tenantId, DateOnly ngayNhip, DateTime hanKhung)
    {
        try
        {
            using var scope = goc.CreateScope();
            var sp = scope.ServiceProvider;

            using var doiTenant = sp.GetRequiredService<ICurrentTenant>().Change(tenantId);

            await sp.GetRequiredService<LanVongQuay>()
                .ChayBanDemAsync(tenantId, ngayNhip, hanKhung, nameof(ReportInventoryDailyWorker), Logger);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "JOB ReportInventoryDailyWorker: làn vòng quay của tenant {TenantId} hỏng.", tenantId);
        }
    }

    /// <summary>Chỉ khi công tắc L2 tắt hoặc nhịp job quá thưa. Lỗi không chặn đối chiếu đêm.</summary>
    private async Task ChayLanKenhBanDemAsync(IServiceProvider goc, Guid? tenantId, DateOnly ngayNhip, DateTime hanKhung)
    {
        try
        {
            using var scope = goc.CreateScope();
            var sp = scope.ServiceProvider;

            using var doiTenant = sp.GetRequiredService<ICurrentTenant>().Change(tenantId);

            if (await LanHieuSuatKenh.LaTrongNgayAsync(sp.GetRequiredService<ISettingProvider>()))
            {
                return;
            }

            await sp.GetRequiredService<LanHieuSuatKenh>()
                .ChayBanDemAsync(tenantId, ngayNhip, hanKhung, nameof(ReportInventoryDailyWorker), Logger);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "JOB ReportInventoryDailyWorker: làn kênh của tenant {TenantId} hỏng.", tenantId);
        }
    }

    /// <summary>L3 sau các làn của tenant. Một phép chiếu hỏng không chặn phép chiếu kế tiếp.</summary>
    private async Task ChayDoiChieuDemAsync(
        IServiceProvider goc, Guid? tenantId, DateOnly ngayNhip, DateTime hanKhung, int gioLech)
    {
        using var scope = goc.CreateScope();
        var sp = scope.ServiceProvider;

        using var doiTenant = sp.GetRequiredService<ICurrentTenant>().Change(tenantId);

        foreach (var phan in sp.GetServices<IPhanDoiChieuDem>().OrderBy(x => x.Projection))
        {
            try
            {
                await sp.GetRequiredService<DoiChieuDem>().ChayAsync(phan, tenantId, ngayNhip, hanKhung, gioLech);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "JOB ReportInventoryDailyWorker: đối chiếu đêm {Projection} của tenant {TenantId} hỏng.",
                    phan.Projection.MaChuoi(), tenantId);
            }
        }
    }

    /// <returns>`false` ⇔ hết khung giờ nên chưa chạy.</returns>
    private async Task<bool> ChayLanTonNgayAsync(
        IServiceProvider goc, Guid? tenantId, DateOnly ngayNhip, DateTime hanKhung, int gioLech)
    {
        using var scope = goc.CreateScope();
        var sp = scope.ServiceProvider;

        // Đổi tenant TRƯỚC mọi UoW.
        using var doiTenant = sp.GetRequiredService<ICurrentTenant>().Change(tenantId);

        if (BayGio(sp.GetRequiredService<IClock>()) >= hanKhung)
        {
            return false;
        }

        var mocRepo = sp.GetRequiredService<IRepository<RptLaneMark, Guid>>();

        if (LanTongHop.DaXong(await LanTongHop.TimMocAsync(mocRepo, tenantId, PhepChieu), ngayNhip, gioLech))
        {
            return true;
        }

        var khoa = ReportingLockKeys.Aggregate(tenantId, PhepChieu);
        await using var giu = await sp.GetRequiredService<IAbpDistributedLock>()
            .TryAcquireAsync(khoa, TimeSpan.FromSeconds(ChoKhoaLanGiay));

        if (giu is null)
        {
            Logger.LogWarning("JOB ReportInventoryDailyWorker: bỏ nhịp tenant {TenantId} — khoá {LockKey} đang bận.", tenantId, khoa);
            sp.GetRequiredService<eCommerceMetrics>().LockSkipped.Add(1, TagModule());
            return true;
        }

        var runId = sp.GetRequiredService<IGuidGenerator>().Create();

        try
        {
            return await ChayDuoiKhoaAsync(sp, tenantId, runId, ngayNhip, hanKhung, gioLech);
        }
        catch (Exception ex)
        {
            await LanTongHop.GhiDongLoiAsync(
                sp.GetRequiredService<IRepository<RepRunLog, Guid>>(), sp.GetRequiredService<IUnitOfWorkManager>(),
                sp.GetRequiredService<IClock>(), sp.GetRequiredService<eCommerceMetrics>(), Logger,
                nameof(ReportInventoryDailyWorker), tenantId, PhepChieu, runId, ngayNhip, ex);
            return true;
        }
    }

    private async Task<bool> ChayDuoiKhoaAsync(
        IServiceProvider sp, Guid? tenantId, Guid runId, DateOnly ngayNhip, DateTime hanKhung, int gioLech)
    {
        // `false` ⇒ còn lượt kẹt chưa dọn được; bước dọn đã đếm và log.
        if (!await sp.GetRequiredService<DonLuotChet>().DonCuaLanAsync(PhepChieu))
        {
            return true;
        }

        var dongHo = sp.GetRequiredService<IClock>();
        var uowManager = sp.GetRequiredService<IUnitOfWorkManager>();
        var mocRepo = sp.GetRequiredService<IRepository<RptLaneMark, Guid>>();
        var moc = await LanTongHop.LayHoacTaoMocAsync(
            mocRepo, uowManager, sp.GetRequiredService<IGuidGenerator>(), dongHo, tenantId, PhepChieu);

        // Kiểm lại DƯỚI khoá: Host khác có thể vừa chạy xong.
        if (LanTongHop.DaXong(moc, ngayNhip, gioLech))
        {
            return true;
        }

        var batDau = BayGio(dongHo);
        var tap = await LapTapNgayAsync(sp, tenantId, moc.ReadThroughUtc, batDau, ngayNhip, gioLech);

        if (tap is null)
        {
            return true;
        }

        if (tap.CacNgay.Count > 0)
        {
            // Kiểm khung lần hai, ngay trước pha 1: từ lần đầu tới đây có thể đã chờ hai khoá.
            if (BayGio(dongHo) >= hanKhung)
            {
                return false;
            }

            var run = LanTongHop.TaoRun(
                runId, tenantId, PhepChieu, tap.CacNgay[0], tap.CacNgay[^1], tap.CacNgay.Count);
            var batDauDo = Stopwatch.GetTimestamp();
            var ketThuc = await sp.GetRequiredService<KhungLuotChay>()
                .ChayAsync(run, tap.CacNgay, nameof(ReportInventoryDailyWorker), Logger, luotMoi: true);

            if (ketThuc is not { } xongLuc)
            {
                return true;
            }

            if (xongLuc >= hanKhung)
            {
                Logger.LogWarning(
                    "JOB ReportInventoryDailyWorker: lượt {RunId} tenant {TenantId} xong sau 05:00 — bắt đầu {BatDau:O}, " +
                    "xong {Xong:O}, {SoNgay} ngày.",
                    runId, tenantId, batDau, xongLuc, tap.CacNgay.Count);
            }

            var ketQua = await sp.GetRequiredService<IRepository<RepRunLog, Guid>>().GetAsync(runId);

            Logger.LogInformation(
                "JOB ReportInventoryDailyWorker: lượt {RunId} {Projection} tenant {TenantId} {FromDate}..{ToDate} ⇒ {Status} " +
                "trong {DurationMs} ms.",
                runId, PhepChieu.MaChuoi(), tenantId, ketQua.FromDate, ketQua.ToDate, ketQua.Status,
                (long)Stopwatch.GetElapsedTime(batDauDo).TotalMilliseconds);

            // `MotPhan`/`ThatBai` không đổi hai mốc, nên nhịp sau đọc lại đủ cửa sổ.
            if (ketQua.Status != RepRunStatus.Succeeded)
            {
                return true;
            }
        }

        await LanTongHop.GhiNhanThanhCongAsync(mocRepo, uowManager, dongHo, moc.Id, batDau);

        return true;
    }

    /// <summary>
    /// Một UoW ngắn, đóng trước khi vào khung. `null` ⇒ bỏ nhịp vì không giành được khoá kỳ chốt.
    /// </summary>
    private async Task<TapNgay?> LapTapNgayAsync(
        IServiceProvider sp, Guid? tenantId, DateTime? docToiUtc, DateTime batDau, DateOnly ngayNhip, int gioLech)
    {
        var caiDat = sp.GetRequiredService<ISettingProvider>();
        var lookback = ReportingSettingNames.DocLookbackNgay(await caiDat.GetOrNullAsync(ReportingSettingNames.LookbackNgay));
        var dauCuaSo = LanTongHop.DauCuaSo(batDau, docToiUtc, lookback);

        try
        {
            using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);

            var kyChot = await sp.GetRequiredService<ICongKyChot>().GiuDeGhiAsync();
            var som = await sp.GetRequiredService<IStockLedgerReportReader>().GetEarliestOccurredAsync(dauCuaSo);

            var anh = await sp.GetRequiredService<IRepository<RptInventoryDailySnapshot, Guid>>().GetQueryableAsync();
            var cuaTenant = anh.Where(x => x.TenantId == tenantId);
            var chay = sp.GetRequiredService<IAsyncQueryableExecuter>();

            // Hai câu `ORDER BY … LIMIT 1` đi theo index; `min()`/`max()` gộp phải quét mọi ô của tenant.
            var nhoNhat = await chay.FirstOrDefaultAsync(
                cuaTenant.OrderBy(x => x.BusinessDate).Select(x => (DateOnly?)x.BusinessDate));
            var lonNhat = await chay.FirstOrDefaultAsync(
                cuaTenant.OrderByDescending(x => x.BusinessDate).Select(x => (DateOnly?)x.BusinessDate));

            var tap = TapNgayTonKho.Tinh(
                ngayNhip, som is { } s ? NgayKinhDoanh.TuUtc(s, gioLech) : null, nhoNhat, lonNhat, kyChot);

            await uow.CompleteAsync();

            if (tap.SoNgayDaChot > 0)
            {
                Logger.LogInformation(
                    "JOB ReportInventoryDailyWorker: tenant {TenantId} bỏ {SoNgay} ngày thuộc kỳ đã chốt.",
                    tenantId, tap.SoNgayDaChot);
            }

            return tap;
        }
        catch (BusinessException ex) when (ex.Code == eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa)
        {
            Logger.LogWarning(ex,
                "JOB ReportInventoryDailyWorker: bỏ nhịp tenant {TenantId} — hết hạn chờ khoá {LockKey} lúc lập tập ngày.",
                tenantId, ex.Data["khoa"]);
            sp.GetRequiredService<eCommerceMetrics>().LockTimeout.Add(1, TagModule());
            return null;
        }
    }

    /// <summary>
    /// Một dòng gộp mỗi nhịp: tenant bị khung chặn và các tenant đứng sau nó, trừ tenant đã xong đêm nay (`D-740` (3)).
    /// </summary>
    private async Task CanhBaoHetKhungAsync(IServiceProvider goc, IReadOnlyList<Guid?> conLai, DateOnly ngayNhip, int gioLech)
    {
        int soTenant;

        try
        {
            using var scope = goc.CreateScope();
            var daXong = (await LanTongHop.DocMocMoiTenantAsync(scope.ServiceProvider, PhepChieu))
                .Where(x => LanTongHop.DaXong(x, ngayNhip, gioLech))
                .Select(x => x.TenantId)
                .ToHashSet();

            soTenant = conLai.Count(x => !daXong.Contains(x));
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "JOB ReportInventoryDailyWorker: hết khung 01:00–05:00, không đếm được tenant chưa chạy.");
            return;
        }

        if (soTenant > 0)
        {
            Logger.LogWarning("JOB ReportInventoryDailyWorker: hết khung 01:00–05:00, còn {SoTenant} tenant chưa chạy.", soTenant);
        }
    }

    /// <summary>Gauge của ba làn worker này chạy; làn chưa có mốc thì không đặt.</summary>
    private async Task DatGaugeAsync(IServiceProvider goc)
    {
        await LanTongHop.DatGaugeAsync(goc, Logger, nameof(ReportInventoryDailyWorker), PhepChieu);
        await LanTongHop.DatGaugeAsync(goc, Logger, nameof(ReportInventoryDailyWorker), RepProjection.VongQuay);
        await LanTongHop.DatGaugeAsync(goc, Logger, nameof(ReportInventoryDailyWorker), RepProjection.HieuSuatKenh);
    }

    private static DateTime BayGio(IClock dongHo) => LanTongHop.BayGio(dongHo);

    private static KeyValuePair<string, object?> TagModule() => LanTongHop.TagModule();
}
