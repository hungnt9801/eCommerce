using System.Text.Json;
using eCommerce.Kernel.Observability;
using eCommerce.Messaging.Idempotency;
using eCommerce.Orders;
using Microsoft.Extensions.Logging;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;

namespace eCommerce.Application.Sales;

/// <summary>
/// Đánh dấu `NotReturned` cho phiếu đã duyệt mà quá hạn khách vẫn chưa gửi hàng (`SAL-006-arch` §5.8, `D-656`). Job chỉ đổi trục hàng:
/// không huỷ, không đóng, không đụng tiền. Huỷ phiếu là việc của người.
/// </summary>
public class ReturnOverdueJob : ITransientDependency
{
    public const string TenJob = "return-expire";

    /// <summary>Phạm vi idempotency; khoá = `{tenant}:{ngày UTC}` (`SAL-006` §7.3) ⇒ mỗi tenant một lượt quét mỗi ngày.</summary>
    public const string ScopeIdempotency = "ReturnExpire";

    /// <summary>Ngắn hơn một ngày để máy tắt lúc sang ngày vẫn quét bù ngay khi bật lại.</summary>
    public static readonly TimeSpan Nhip = TimeSpan.FromHours(1);

    private readonly IRepository<OrderReturn, Guid> _phieuTra;
    private readonly OrderReturnService _xuLy;
    private readonly IAbpDistributedLock _khoa;
    private readonly IIdempotencyGuard _guard;
    private readonly ICorrelationIdProvider _correlation;
    private readonly IUnitOfWorkManager _uow;
    private readonly ICurrentTenant _tenant;
    private readonly IDataFilter _dataFilter;
    private readonly IAsyncQueryableExecuter _thucThi;
    private readonly IClock _dongHo;
    private readonly ILogger<ReturnOverdueJob> _logger;
    private readonly eCommerceMetrics? _metrics;

    public ReturnOverdueJob(
        IRepository<OrderReturn, Guid> phieuTra,
        OrderReturnService xuLy,
        IAbpDistributedLock khoa,
        IIdempotencyGuard guard,
        ICorrelationIdProvider correlation,
        IUnitOfWorkManager uow,
        ICurrentTenant tenant,
        IDataFilter dataFilter,
        IAsyncQueryableExecuter thucThi,
        IClock dongHo,
        ILogger<ReturnOverdueJob> logger,
        eCommerceMetrics? metrics = null)
    {
        _phieuTra = phieuTra;
        _xuLy = xuLy;
        _khoa = khoa;
        _guard = guard;
        _correlation = correlation;
        _uow = uow;
        _tenant = tenant;
        _dataFilter = dataFilter;
        _thucThi = thucThi;
        _dongHo = dongHo;
        _logger = logger;
        _metrics = metrics;
    }

    /// <summary>Một lượt cho mọi tenant còn phiếu chờ hàng. Lỗi ở một tenant hay một phiếu không chặn phần còn lại. Trả số lỗi.</summary>
    public async Task<int> ChayAsync()
    {
        var luc = _dongHo.Now.ToUniversalTime();
        var soLoi = 0;

        foreach (var tenantId in await LietKeTenantAsync())
        {
            using (_tenant.Change(tenantId))
            using (_correlation.Change(Guid.NewGuid().ToString("N")))     // ngoài HTTP không ai đặt mã (`D-666`)
            {
                try
                {
                    soLoi += await XuLyTenantAsync(tenantId, luc);
                }
                catch (Exception ex)
                {
                    soLoi++;
                    _logger.LogError(ex, "JOB {Job}: tenant {TenantId} LỖI, nhịp sau làm tiếp. [SAL-006-QUA-HAN-LOI]", TenJob, Ten(tenantId));
                }
            }
        }

        return soLoi;
    }

    private async Task<List<Guid?>> LietKeTenantAsync()
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        using (_dataFilter.Disable<IMultiTenant>())
        {
            var ds = await _thucThi.ToListAsync((await _phieuTra.GetQueryableAsync())
                .Where(x => x.Status == ReturnLifecycleStatus.Approved && x.GoodsStatus == ReturnGoodsStatus.Awaiting)
                .Select(x => x.TenantId)
                .Distinct());
            await uow.CompleteAsync();
            return ds;
        }
    }

    private async Task<int> XuLyTenantAsync(Guid? tenantId, DateTime luc)
    {
        var tenKhoa = SalesConsts.LockKeys.Job(TenJob, tenantId);
        await using var giu = await _khoa.TryAcquireAsync(tenKhoa, TimeSpan.Zero);

        if (giu is null)
        {
            _metrics?.LockSkipped.Add(1, new KeyValuePair<string, object?>(eCommerceMetricTags.Module, "sales"));
            _logger.LogWarning(
                "JOB {Job}: bỏ nhịp của tenant {TenantId}, khoá {Khoa} đang bận. [SAL-006-QUA-HAN-BO-NHIP]", TenJob, Ten(tenantId), tenKhoa);
            return 0;
        }

        var khoa = $"{Ten(tenantId)}:{luc:yyyy-MM-dd}";
        var soLoi = 0;

        // Guard cần UoW còn sống; không transaction để mỗi phiếu commit riêng.
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        await _guard.ThucThiAsync(
            IdempotencyKey.Cua(ScopeIdempotency, khoa),
            JsonSerializer.Serialize(new { khoa }),
            async _ =>
            {
                soLoi = await XuLyCacPhieuAsync(luc);
                return null;
            });
        await uow.CompleteAsync();

        return soLoi;
    }

    private async Task<int> XuLyCacPhieuAsync(DateTime luc)
    {
        var soLoi = 0;
        var soDanhDau = 0;

        foreach (var id in await LietKePhieuAsync())
        {
            try
            {
                using var uow = _uow.Begin(requiresNew: true, isTransactional: true);
                var daDanhDau = await _xuLy.DanhDauQuaHanGuiHangAsync(id, luc);
                await uow.CompleteAsync();

                soDanhDau += daDanhDau ? 1 : 0;
            }
            catch (Exception ex)
            {
                soLoi++;
                _logger.LogError(ex, "JOB {Job}: phiếu {ReturnId} LỖI, lượt sau làm tiếp. [SAL-006-QUA-HAN-LOI]", TenJob, id);
            }
        }

        if (soDanhDau > 0)
        {
            _logger.LogInformation("JOB {Job}: đánh dấu {So} phiếu quá hạn gửi hàng. [SAL-006-QUA-HAN-KET-QUA]", TenJob, soDanhDau);
        }

        return soLoi;
    }

    private async Task<List<Guid>> LietKePhieuAsync()
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        var ds = await _thucThi.ToListAsync((await _phieuTra.GetQueryableAsync())
            .Where(x => x.Status == ReturnLifecycleStatus.Approved && x.GoodsStatus == ReturnGoodsStatus.Awaiting)
            .Select(x => x.Id));
        await uow.CompleteAsync();

        return ds;
    }

    private static string Ten(Guid? tenantId) => tenantId?.ToString() ?? "host";
}
