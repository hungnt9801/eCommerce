using eCommerce.Kernel.Observability;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.Reporting;

/// <summary>
/// Kết thúc lượt `Running` không còn ai chạy (`D-719`, `REP-003-arch` §4.1). Một lượt chỉ bị coi là chết khi giành được đúng khoá
/// phân tán mà chủ của nó phải giữ; không có ngưỡng thời gian nào. Không tự chạy tiếp.
/// </summary>
public class DonLuotChet : ITransientDependency
{
    /// <summary>Hạn chờ khoá dòng lượt của bước dọn: hết hạn nghĩa là chủ còn đang ghi một ngày.</summary>
    public const int HanKhoaDongGiay = 2;

    private readonly IRepository<RepRunLog, Guid> _luot;
    private readonly IUnitOfWorkManager _uow;
    private readonly IClock _dongHo;
    private readonly ICurrentTenant _tenant;
    private readonly IDataFilter _boLoc;
    private readonly IAbpDistributedLock _khoaPhanTan;
    private readonly IKhoaBaoCao _khoa;
    private readonly eCommerceMetrics _metrics;
    private readonly ILogger<DonLuotChet> _nhatKy;

    public DonLuotChet(
        IRepository<RepRunLog, Guid> luot,
        IUnitOfWorkManager uow,
        IClock dongHo,
        ICurrentTenant tenant,
        IDataFilter boLoc,
        IAbpDistributedLock khoaPhanTan,
        IKhoaBaoCao khoa,
        eCommerceMetrics metrics,
        ILogger<DonLuotChet> nhatKy)
    {
        _luot = luot;
        _uow = uow;
        _dongHo = dongHo;
        _tenant = tenant;
        _boLoc = boLoc;
        _khoaPhanTan = khoaPhanTan;
        _khoa = khoa;
        _metrics = metrics;
        _nhatKy = nhatKy;
    }

    /// <summary>Mọi lượt `Rebuild`/`Aggregate` đang `Running` của mọi tenant. Khoá của lượt đang có người giữ ⇒ để nguyên.</summary>
    public async Task DonTatCaAsync(CancellationToken ct = default)
    {
        List<RepRunLog> dangChay;

        using (_boLoc.Disable<IMultiTenant>())
        {
            dangChay = await _luot.GetListAsync(x => x.Status == RepRunStatus.Running
                && (x.JobName == RepRunLog.TenJob.Rebuild || x.JobName == RepRunLog.TenJob.Aggregate));
        }

        foreach (var luot in dangChay)
        {
            try
            {
                using var doi = _tenant.Change(luot.TenantId);
                await using var giu = await _khoaPhanTan.TryAcquireAsync(
                    ReportingLockKeys.CuaLuot(luot.JobName, luot.TenantId, luot.Projection), TimeSpan.Zero, ct);

                if (giu is not null)
                {
                    await KetThucAsync(luot.Id, ct);
                }
            }
            catch (Exception ex)
            {
                // Kể cả Redis lỗi lúc thử khoá: không có bằng chứng thì không kết luận.
                _nhatKy.LogError(ex, "Không xét được lượt {RunId} đang Running — giữ nguyên.", luot.Id);
            }
        }
    }

    /// <summary>
    /// Cửa của làn L1/L2, gọi trước pha 1 khi ĐANG GIỮ khoá của làn: dọn lượt `Aggregate` kẹt của đúng (tenant hiện tại, phép
    /// chiếu). `false` ⇒ còn một lượt chưa dọn được, làn phải bỏ nhịp (pha 1 sẽ gặp `23505`).
    /// </summary>
    public async Task<bool> DonCuaLanAsync(RepProjection projection, CancellationToken ct = default)
    {
        var ket = await _luot.GetListAsync(x => x.Status == RepRunStatus.Running
            && x.JobName == RepRunLog.TenJob.Aggregate && x.Projection == projection);

        foreach (var luot in ket)
        {
            if (await KetThucAsync(luot.Id, ct) is { } ban)
            {
                _metrics.LockSkipped.Add(1, new KeyValuePair<string, object?>(eCommerceMetricTags.Module, "reporting"));
                _nhatKy.LogWarning(
                    "Bỏ nhịp {Projection}: lượt {RunId} còn Running và khoá dòng {LockKey} của nó đang bận.",
                    projection.MaChuoi(), luot.Id, ban.Data["khoa"]);

                return false;
            }
        }

        return true;
    }

    /// <summary>Gọi khi đã giữ khoá phân tán của lượt. Khác `null` ⇔ hết hạn chờ khoá dòng lượt, trả lỗi khoá đó.</summary>
    private async Task<BusinessException?> KetThucAsync(Guid runId, CancellationToken ct)
    {
        try
        {
            using var uow = _uow.Begin(requiresNew: true, isTransactional: true);

            await _khoa.GiuDongLuotAsync(runId, HanKhoaDongGiay, ct);
            var luot = await _luot.GetAsync(runId);

            if (luot.Status != RepRunStatus.Running)
            {
                return null;
            }

            luot.KetThucVangChu(_dongHo.Now.ToUniversalTime());
            await _luot.UpdateAsync(luot);
            await uow.CompleteAsync();

            _nhatKy.LogWarning(
                "Kết thúc lượt không còn ai chạy: {RunId} {JobName} {Projection} tenant {TenantId} máy {HostName} " +
                "{WindowsDone}/{WindowsTotal} checkpoint {CheckpointDate} ⇒ {Status}.",
                luot.Id, luot.JobName, luot.Projection.MaChuoi(), luot.TenantId, luot.HostName,
                luot.WindowsDone, luot.WindowsTotal, luot.CheckpointDate, luot.Status);

            return null;
        }
        catch (BusinessException ex) when (ex.Code == eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa)
        {
            return ex;
        }
    }
}
