using eCommerce.Kernel.Observability;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.Reporting;

/// <summary>Phần chung của các làn tổng hợp `REP-003` (L1, L2): mốc, cửa sổ đọc lại, dòng lỗi và gauge (`REP-003-arch` §5.2).</summary>
internal static class LanTongHop
{
    /// <summary>Cửa sổ chồng so với mốc đọc trước: giờ ghi của nguồn được gán trước lúc commit (`D-577` (2)).</summary>
    private static readonly TimeSpan BienDocLai = TimeSpan.FromMinutes(15);

    /// <summary>`[min(bây giờ − lookback, mốc − 15 phút), bây giờ]`; chưa có mốc ⇒ 30 ngày gần nhất.</summary>
    public static DateTime DauCuaSo(DateTime batDau, DateTime? docToiUtc, int lookbackNgay)
    {
        if (docToiUtc is not { } docToi)
        {
            return batDau.AddDays(-KhoangTongHop.SoNgayLanDau);
        }

        var theoLookback = batDau.AddDays(-lookbackNgay);
        var theoMoc = Utc(docToi) - BienDocLai;

        return theoMoc < theoLookback ? theoMoc : theoLookback;
    }

    public static Task<RptLaneMark?> TimMocAsync(IRepository<RptLaneMark, Guid> repo, Guid? tenantId, RepProjection phepChieu)
        => repo.FindAsync(x => x.TenantId == tenantId && x.Projection == phepChieu);

    /// <summary>Đọc mốc; chưa có thì tạo ở UoW riêng, hai mốc trống. Gọi khi đang giữ khoá của làn.</summary>
    public static async Task<RptLaneMark> LayHoacTaoMocAsync(
        IRepository<RptLaneMark, Guid> repo,
        IUnitOfWorkManager uowManager,
        IGuidGenerator sinhId,
        IClock dongHo,
        Guid? tenantId,
        RepProjection phepChieu)
    {
        if (await TimMocAsync(repo, tenantId, phepChieu) is { } daCo)
        {
            return daCo;
        }

        using var uow = uowManager.Begin(requiresNew: true, isTransactional: true);

        var moc = new RptLaneMark(sinhId.Create(), tenantId, phepChieu, BayGio(dongHo));
        await repo.InsertAsync(moc);
        await uow.CompleteAsync();

        return moc;
    }

    public static async Task GhiNhanThanhCongAsync(
        IRepository<RptLaneMark, Guid> repo, IUnitOfWorkManager uowManager, IClock dongHo, Guid mocId, DateTime batDau)
    {
        using var uow = uowManager.Begin(requiresNew: true, isTransactional: true);

        var dong = await repo.GetAsync(mocId);
        dong.GhiNhanThanhCong(batDau, BayGio(dongHo));
        await repo.UpdateAsync(dong);
        await uow.CompleteAsync();
    }

    /// <summary>Theo ngày của giờ BẮT ĐẦU: lượt xong sau nửa đêm không được làm mất đêm kế tiếp (`D-740` (4)).</summary>
    public static bool DaXong(RptLaneMark? moc, DateOnly ngayNhip, int gioLech)
        => moc?.ReadThroughUtc is { } docToi && NgayKinhDoanh.TuUtc(docToi, gioLech) == ngayNhip;

    public static RepRunLog TaoRun(Guid runId, Guid? tenantId, RepProjection phepChieu, DateOnly tu, DateOnly den, int soNgay)
        => new(
            runId, RepRunLog.TenJob.Aggregate, phepChieu, tu, den, soNgay, RepRunLog.LyDoHeThong.TongHopDinhKy, null,
            RepIdempotency.AggregateRun(tenantId, phepChieu, runId));

    /// <summary>
    /// Nhịp của một tenant hỏng ngoài khung ba pha: đúng một dòng `Failed` ở UoW riêng (`D-271`, `D-275`). Lượt đã qua pha 1 thì
    /// đã có dòng mang <paramref name="runId"/>, chỉ log.
    /// </summary>
    public static async Task GhiDongLoiAsync(
        IRepository<RepRunLog, Guid> repo,
        IUnitOfWorkManager uowManager,
        IClock dongHo,
        eCommerceMetrics metrics,
        ILogger nhatKy,
        string tenJob,
        Guid? tenantId,
        RepProjection phepChieu,
        Guid runId,
        DateOnly ngay,
        Exception loi)
    {
        nhatKy.LogError(loi, "JOB {Job}: lượt {RunId} của tenant {TenantId} hỏng.", tenJob, runId, tenantId);

        var daCoDong = false;

        try
        {
            using var uow = uowManager.Begin(requiresNew: true, isTransactional: true);

            daCoDong = await repo.FindAsync(runId) is not null;

            if (!daCoDong)
            {
                var luc = BayGio(dongHo);
                var run = TaoRun(runId, tenantId, phepChieu, ngay, ngay, 1);

                run.BatDau(luc, Environment.MachineName);
                run.ThatBai(NhatKyAggregate.MaLoi(loi), luc);
                await repo.InsertAsync(run);
            }

            await uow.CompleteAsync();
        }
        catch (Exception loiGhi)
        {
            nhatKy.LogError(loiGhi,
                "JOB {Job}: KHÔNG ghi được dòng RepRunLog lỗi của lượt {RunId} (xem lỗi gốc ở trên).", tenJob, runId);
        }

        if (!daCoDong)
        {
            metrics.ReportingProjectionFailed.Add(
                1,
                new KeyValuePair<string, object?>(eCommerceMetricTags.Projection, phepChieu.MaChuoi()),
                new KeyValuePair<string, object?>(eCommerceMetricTags.Reason, "error"));
        }
    }

    /// <summary>
    /// Gauge đặt ở cuối mọi nhịp, đọc từ mốc đã lưu nên sống qua khởi động lại Host. Nhãn chỉ có phép chiếu ⇒ lấy tenant trễ
    /// nhất. Chưa có mốc nào ⇒ không đặt. Lỗi đọc chỉ log, không ném.
    /// </summary>
    public static async Task DatGaugeAsync(IServiceProvider goc, ILogger nhatKy, string tenJob, RepProjection phepChieu)
    {
        try
        {
            using var scope = goc.CreateScope();
            var sp = scope.ServiceProvider;
            var mocs = await DocMocMoiTenantAsync(sp, phepChieu);

            if (mocs.Count == 0)
            {
                return;
            }

            var cuNhat = mocs.Min(x => Utc(x.LastSuccessAtUtc ?? x.CreationTime));
            var tre = (long)Math.Max(0, (BayGio(sp.GetRequiredService<IClock>()) - cuNhat).TotalSeconds);

            sp.GetRequiredService<eCommerceMetrics>().SetReportingWatermarkLagSeconds(tre, phepChieu.MaChuoi());
        }
        catch (Exception ex)
        {
            nhatKy.LogWarning(ex, "JOB {Job}: không đặt được gauge độ trễ.", tenJob);
        }
    }

    public static async Task<List<RptLaneMark>> DocMocMoiTenantAsync(IServiceProvider sp, RepProjection phepChieu)
    {
        // Worker chạy ở host: tắt filter tenant để thấy mốc của mọi tenant.
        using var tatLoc = sp.GetRequiredService<IDataFilter>().Disable<IMultiTenant>();

        return await sp.GetRequiredService<IRepository<RptLaneMark, Guid>>().GetListAsync(x => x.Projection == phepChieu);
    }

    public static DateTime BayGio(IClock dongHo) => dongHo.Now.ToUniversalTime();

    /// <summary>Mốc đọc từ DB luôn là UTC; cổng đọc nguồn đòi `Kind = Utc`.</summary>
    public static DateTime Utc(DateTime luc)
        => luc.Kind == DateTimeKind.Local ? luc.ToUniversalTime() : DateTime.SpecifyKind(luc, DateTimeKind.Utc);

    public static KeyValuePair<string, object?> TagModule() => new(eCommerceMetricTags.Module, "reporting");
}
