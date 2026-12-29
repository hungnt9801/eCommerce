using eCommerce.Kernel.Observability;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Data;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;

namespace eCommerce.Reporting;

/// <summary>
/// **WORKER XỬ LÝ HÀNG ĐỢI REBUILD** (`WP-26`, `REP-001` §6.1).
///
/// 🔑 **VÌ SAO QUÉT DB (không `IBackgroundJobManager`):** hàng đợi = `RepRunLogs.Status = Queued` ⇒ bền qua
/// restart, không thêm `[DependsOn]`. Ba pha chạy trong <see cref="KhungLuotChay"/>: mỗi ngày **một UoW**, `GhiCuaSo`
/// ghi **cùng** UoW với dữ liệu ⇒ đứt giữa chừng thì cả hai rollback ⇒ `WindowsDone` **không tiến** ⇒ chạy tiếp
/// từ `CheckpointDate + 1` **không** chạy lại cửa sổ cũ (`TC-10`/NFR-009).
///
/// 🚨 **BẮT BUỘC `ICurrentTenant.Change(run.TenantId)` TRƯỚC UoW** — background worker chạy ở host; không đổi
/// tenant thì query filter `IMultiTenant` chỉ thấy `TenantId = NULL` ⇒ rebuild **rỗng im lặng** (`NC-5`).
/// </summary>
public class ReportRebuildWorker : AsyncPeriodicBackgroundWorkerBase
{
    public const int NhipMacDinhGiay = 60;

    public ReportRebuildWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = NhipMacDinhGiay * 1000;
        Timer.RunOnStart = true;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        // 📌 LOG VÔ ĐIỀU KIỆN ở đầu mỗi lượt (`inv-001` §27.3 + `BackgroundWorkerCoCheTests`).
        Logger.LogInformation("JOB ReportRebuildWorker: bắt đầu quét hàng đợi rebuild ({JobName}, {CorrelationId}).",
            nameof(ReportRebuildWorker), PhamViNhip.MaMoi(out var maNhip));

        using var phamVi = PhamViNhip.Mo(Logger, workerContext.ServiceProvider, nameof(ReportRebuildWorker), maNhip);

        // Dọn lượt không còn ai chạy TRƯỚC khi nhận việc: dòng kẹt chặn mọi lượt cùng phép chiếu (`D-719`).
        try
        {
            using var scopeDon = workerContext.ServiceProvider.CreateScope();
            await scopeDon.ServiceProvider.GetRequiredService<DonLuotChet>().DonTatCaAsync();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "JOB ReportRebuildWorker: KHÔNG dọn được lượt đang Running — vẫn xử lý hàng đợi.");
        }

        List<Guid> hangDoi;

        using (var scope = workerContext.ServiceProvider.CreateScope())
        {
            var dataFilter = scope.ServiceProvider.GetRequiredService<IDataFilter>();
            var repo = scope.ServiceProvider.GetRequiredService<IRepository<RepRunLog, Guid>>();

            // 🚨 Worker chạy ở HOST ⇒ phải TẮT filter tenant để thấy hàng đợi của MỌI tenant.
            using (dataFilter.Disable<IMultiTenant>())
            {
                var cho = await repo.GetListAsync(x => x.Status == RepRunStatus.Queued);

                // Chỉ lượt `Rebuild` chạy từng ngày liền nhau được; loại khác ở `Queued` là dữ liệu sai, không đụng vào.
                foreach (var la in cho.Where(x => x.JobName != RepRunLog.TenJob.Rebuild))
                {
                    Logger.LogError("JOB ReportRebuildWorker: lượt {RunId} loại {JobName} ở Queued — không chạy, không đổi dòng.",
                        la.Id, la.JobName);
                }

                hangDoi = cho.Where(x => x.JobName == RepRunLog.TenJob.Rebuild).Select(x => x.Id).ToList();
            }
        }

        if (hangDoi.Count == 0)
        {
            Logger.LogInformation("JOB ReportRebuildWorker: không có lượt nào đang Queued.");
            return;
        }

        foreach (var runId in hangDoi)
        {
            try
            {
                await XuLyMotLuotAsync(workerContext, runId);
            }
            catch (Exception ex)
            {
                // 🚨 Không nuốt: nếu rebuild hỏng, read-model đứng ở mốc cũ mà không ai biết.
                Logger.LogError(ex, "JOB ReportRebuildWorker: THẤT BẠI khi xử lý lượt {RunId}.", runId);
            }
        }
    }

    private async Task XuLyMotLuotAsync(PeriodicBackgroundWorkerContext workerContext, Guid runId)
    {
        using var scope = workerContext.ServiceProvider.CreateScope();
        var sp = scope.ServiceProvider;

        var dataFilter = sp.GetRequiredService<IDataFilter>();
        var repo = sp.GetRequiredService<IRepository<RepRunLog, Guid>>();
        var tenant = sp.GetRequiredService<ICurrentTenant>();
        var dongHo = sp.GetRequiredService<IClock>();
        var metrics = sp.GetRequiredService<eCommerceMetrics>();
        var khoa = sp.GetRequiredService<IAbpDistributedLock>();

        RepRunLog run;

        using (dataFilter.Disable<IMultiTenant>())
        {
            run = await repo.GetAsync(runId);
        }

        // 🚨 ĐỔI TENANT TRƯỚC MỌI UoW — nếu không, mọi query filter lọc nhầm ⇒ rebuild rỗng im lặng.
        using (tenant.Change(run.TenantId))
        {
            var tenKhoa = ReportingLockKeys.Rebuild(run.TenantId, run.Projection);
            await using var giuKhoa = await khoa.TryAcquireAsync(tenKhoa, TimeSpan.FromSeconds(30));

            if (giuKhoa is null)
            {
                // 📌 Lượt khác đang chạy ⇒ GIỮ NGUYÊN Queued, thử lại nhịp sau (Skipped dự trữ).
                Logger.LogWarning("JOB ReportRebuildWorker: bỏ lượt {RunId} — khoá rebuild {LockKey} đang bận.", runId, tenKhoa);
                DemBoNhip(metrics);
                return;
            }

            // Công tắc tắt (`REP-003-arch` §10): lượt `REP-003` xếp hàng từ trước được kết thúc, không để `Queued` (`D-738`).
            if (run.Projection.LaRep003() && !sp.GetRequiredService<IOptions<ReportingOptions>>().Value.BaoCaoTonKhoKenh)
            {
                await KetThucDoCongTacTatAsync(sp, runId);
                return;
            }

            // Đọc lại DƯỚI khoá: checkpoint đọc trước đó có thể đã cũ nếu instance khác vừa chạy lượt này.
            run = await repo.GetAsync(runId);

            var cacNgay = new List<DateOnly>();

            for (var ngay = run.CheckpointDate?.AddDays(1) ?? run.FromDate; ngay <= run.ToDate; ngay = ngay.AddDays(1))
            {
                cacNgay.Add(ngay);
            }

            var khung = sp.GetRequiredService<KhungLuotChay>();

            if (await khung.ChayAsync(run, cacNgay, nameof(ReportRebuildWorker), Logger) is not { } now)
            {
                return;
            }

            // Gauge độ trễ của `REP-003` do làn của nó đặt; mốc `RptWatermarks` là của `REP-002` (`rep-003` §3 R9).
            if (run.Projection.LaRep003())
            {
                return;
            }

            var mocRepo = sp.GetRequiredService<IRepository<RptWatermark, Guid>>();
            var mocs = await mocRepo.GetListAsync();
            var mocMoiNhat = mocs
                .Where(x => x.LastRunAtUtc is not null)
                .Select(x => x.LastRunAtUtc!.Value)
                .DefaultIfEmpty(now)
                .Max();

            var lag = (long)Math.Max(0, (now - mocMoiNhat).TotalSeconds);
            metrics.SetReportingWatermarkLagSeconds(lag, run.Projection.MaChuoi());
        }
    }

    /// <summary>
    /// Gọi khi đã giữ khoá rebuild của lượt. Một UoW dưới khoá dòng lượt: còn `Queued` thì `BatDau` rồi kết thúc ngay với mã
    /// `0013`, không gọi bộ ghi; đã có ngày commit ⇒ giữ `CheckpointDate` để `resume` khi bật lại.
    /// </summary>
    private async Task KetThucDoCongTacTatAsync(IServiceProvider sp, Guid runId)
    {
        var repo = sp.GetRequiredService<IRepository<RepRunLog, Guid>>();
        var hanGiay = sp.GetRequiredService<IOptions<ReportingOptions>>().Value.ChoKhoaGhiGiay;

        try
        {
            using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);

            await sp.GetRequiredService<IKhoaBaoCao>().GiuDongLuotAsync(runId, hanGiay);
            var run = await repo.GetAsync(runId);

            if (run.Status != RepRunStatus.Queued)
            {
                return;
            }

            var luc = sp.GetRequiredService<IClock>().Now.ToUniversalTime();
            run.BatDau(luc, Environment.MachineName);

            if (run.WindowsDone > 0)
            {
                run.MotPhan(ReportingErrorCodes.KhongHoTroRebuild);
            }
            else
            {
                run.ThatBai(ReportingErrorCodes.KhongHoTroRebuild, luc);
            }

            await repo.UpdateAsync(run);
            await uow.CompleteAsync();

            Logger.LogWarning(
                "JOB ReportRebuildWorker: kết thúc lượt {RunId} ⇒ {Status} — công tắc Reporting:BaoCaoTonKhoKenh đang tắt.",
                runId, run.Status);
        }
        catch (BusinessException ex) when (ex.Code == eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa)
        {
            // Giao dịch đã hỏng nên bắt ngoài UoW: không ghi gì, nhịp sau thử lại.
            Logger.LogWarning(ex, "JOB ReportRebuildWorker: lượt {RunId} đang bận khoá dòng {LockKey} — giữ Queued.",
                runId, ex.Data["khoa"]);
            DemBoNhip(sp.GetRequiredService<eCommerceMetrics>());
        }
    }

    private static void DemBoNhip(eCommerceMetrics metrics)
        => metrics.LockSkipped.Add(1, new KeyValuePair<string, object?>(eCommerceMetricTags.Module, "reporting"));
}
