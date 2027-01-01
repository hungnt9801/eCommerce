using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.Reporting;

/// <summary>
/// **JOB DỌN CHI TIẾT NGÀY** của `REP-003` (`D-182`): mỗi tháng một lần cho mỗi tenant, trong khung đêm. Luật ở
/// <see cref="DonChiTietNgayService"/> (chỉ đếm, `D-765`); mặc định tắt. Tenant đã chạy tháng này chỉ nhớ trong bộ nhớ: khởi
/// động lại thì đếm thêm một lần, metric cộng lặp. Tenant đang tắt hoặc lỗi thì nhịp sau xét lại.
/// </summary>
public class ReportDetailRetentionWorker : AsyncPeriodicBackgroundWorkerBase
{
    public const int NhipPhut = 60;

    private readonly HashSet<(Guid? TenantId, int Nam, int Thang)> _daDon = [];

    public ReportDetailRetentionWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = NhipPhut * 60 * 1000;
        Timer.RunOnStart = true;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        Logger.LogInformation("JOB ReportDetailRetentionWorker: bắt đầu một nhịp ({JobName}, {CorrelationId}).",
            nameof(ReportDetailRetentionWorker), PhamViNhip.MaMoi(out var maNhip));

        var goc = workerContext.ServiceProvider;
        using var phamVi = PhamViNhip.Mo(Logger, goc, nameof(ReportDetailRetentionWorker), maNhip);

        var tuyChon = goc.GetRequiredService<IOptions<ReportingOptions>>().Value;
        var luc = goc.GetRequiredService<IClock>().Now.ToUniversalTime();

        // Lượt nặng chỉ bắt đầu trong khung đêm (NFR-005), như làn L1.
        if (!tuyChon.BaoCaoTonKhoKenh || !KhungGioDem.TrongKhung(luc, tuyChon.GioLechUtc))
        {
            return;
        }

        var ngay = NgayKinhDoanh.TuUtc(luc, tuyChon.GioLechUtc);
        IReadOnlyList<Guid?> cacTenant;

        try
        {
            using var scope = goc.CreateScope();

            cacTenant = await scope.ServiceProvider.GetRequiredService<TongHopBaoCaoService>().LietKeTenantAsync();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "JOB ReportDetailRetentionWorker: KHÔNG liệt kê được tenant — bỏ nhịp này.");
            return;
        }

        foreach (var tenantId in cacTenant)
        {
            if (_daDon.Contains((tenantId, ngay.Year, ngay.Month)))
            {
                continue;
            }

            try
            {
                if (await DonMotTenantAsync(goc, tenantId))
                {
                    _daDon.Add((tenantId, ngay.Year, ngay.Month));
                }
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "JOB ReportDetailRetentionWorker: dọn của tenant {TenantId} hỏng.", tenantId);
            }
        }
    }

    /// <returns>`true` ⇔ retention đang bật và lượt chạy xong.</returns>
    private static async Task<bool> DonMotTenantAsync(IServiceProvider goc, Guid? tenantId)
    {
        using var scope = goc.CreateScope();
        var sp = scope.ServiceProvider;

        // Đổi tenant TRƯỚC khi lấy dịch vụ và mở UoW.
        using var doiTenant = sp.GetRequiredService<ICurrentTenant>().Change(tenantId);
        using var uow = sp.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);

        var ketQua = await sp.GetRequiredService<DonChiTietNgayService>().ChayAsync();

        await uow.CompleteAsync();

        return ketQua.Count > 0;
    }
}
