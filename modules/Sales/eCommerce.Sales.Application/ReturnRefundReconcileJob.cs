using System.Text.Json;
using eCommerce.Kernel.Observability;
using eCommerce.Messaging.Idempotency;
using eCommerce.Orders;
using eCommerce.PaymentHub;
using eCommerce.Sales;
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
/// Đối soát các lần hoàn qua cổng chưa có kết luận (`SAL-006-arch` §5.6): lấy kết quả từ `PaymentHub` rồi ghi lên phiếu trả. Đây là
/// đường duy nhất đưa phiếu ra khỏi `Unknown`. Job **chỉ hỏi, không bao giờ gửi lệnh hoàn**: gửi lại có thể trả tiền hai lần.
/// </summary>
public class ReturnRefundReconcileJob : ITransientDependency
{
    public const string TenJob = "return-refund-reconcile";

    /// <summary>Phạm vi idempotency; khoá = `{tenant}:{cuối cửa sổ UTC}` (`SAL-006` §7.3).</summary>
    public const string ScopeIdempotency = "RefundReconcile";

    public static readonly TimeSpan Nhip = TimeSpan.FromMinutes(15);

    /// <summary>Lần hoàn trẻ hơn mốc này có thể còn đang chờ cổng trong request của người dùng ⇒ chưa đụng tới.</summary>
    public static readonly TimeSpan ChoKetQua = TimeSpan.FromMinutes(15);

    public static readonly TimeSpan CanhBaoSau = TimeSpan.FromHours(24);

    private readonly IRepository<OrderReturn, Guid> _phieuTra;
    private readonly IRepository<OrderRefund, Guid> _lanHoan;
    private readonly OrderReturnService _xuLy;
    private readonly IPaymentRefundPort _hoanTien;
    private readonly IAbpDistributedLock _khoa;
    private readonly IIdempotencyGuard _guard;
    private readonly ICorrelationIdProvider _correlation;
    private readonly IUnitOfWorkManager _uow;
    private readonly ICurrentTenant _tenant;
    private readonly IDataFilter _dataFilter;
    private readonly IAsyncQueryableExecuter _thucThi;
    private readonly IClock _dongHo;
    private readonly ILogger<ReturnRefundReconcileJob> _logger;
    private readonly eCommerceMetrics? _metrics;

    public ReturnRefundReconcileJob(
        IRepository<OrderReturn, Guid> phieuTra,
        IRepository<OrderRefund, Guid> lanHoan,
        OrderReturnService xuLy,
        IPaymentRefundPort hoanTien,
        IAbpDistributedLock khoa,
        IIdempotencyGuard guard,
        ICorrelationIdProvider correlation,
        IUnitOfWorkManager uow,
        ICurrentTenant tenant,
        IDataFilter dataFilter,
        IAsyncQueryableExecuter thucThi,
        IClock dongHo,
        ILogger<ReturnRefundReconcileJob> logger,
        eCommerceMetrics? metrics = null)
    {
        _phieuTra = phieuTra;
        _lanHoan = lanHoan;
        _xuLy = xuLy;
        _hoanTien = hoanTien;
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

    private sealed record Dong(
        Guid Id, Guid ReturnId, Guid? PaymentRefundId, OrderRefundStatus Status, DateTime OccurredAtUtc, string ChannelCode);

    /// <summary>Một nhịp cho mọi tenant còn lần hoàn chưa kết luận. Lỗi ở một tenant hay một dòng không chặn phần còn lại. Trả số lỗi.</summary>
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
                    _logger.LogError(ex, "JOB {Job}: tenant {TenantId} LỖI, nhịp sau làm tiếp. [SAL-006-DOI-SOAT-LOI]", TenJob, Ten(tenantId));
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
            var ds = await _thucThi.ToListAsync((await _lanHoan.GetQueryableAsync())
                .Where(x => x.Status == OrderRefundStatus.Processing || x.Status == OrderRefundStatus.Unknown)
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
                "JOB {Job}: bỏ nhịp của tenant {TenantId}, khoá {Khoa} đang bận. [SAL-006-DOI-SOAT-BO-NHIP]", TenJob, Ten(tenantId), tenKhoa);
            return 0;
        }

        var cuoiCuaSo = new DateTime((luc.Ticks / Nhip.Ticks + 1) * Nhip.Ticks, DateTimeKind.Utc);
        var khoa = $"{Ten(tenantId)}:{cuoiCuaSo:O}";
        var soLoi = 0;

        // Guard cần UoW còn sống; không transaction để mỗi dòng commit riêng.
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        var kq = await _guard.ThucThiAsync(
            IdempotencyKey.Cua(ScopeIdempotency, khoa),
            JsonSerializer.Serialize(new { khoa }),
            async _ =>
            {
                soLoi = await XuLyCacDongAsync(luc);
                return null;
            });
        await uow.CompleteAsync();

        if (kq.LaPhatLai || kq.LaLoi)
        {
            _logger.LogInformation(
                "JOB {Job}: tenant {TenantId} cửa sổ {CuaSo} đã xử lý ({Loai}) ⇒ không chạy lại. [SAL-006-DOI-SOAT-DA-XONG]",
                TenJob, Ten(tenantId), khoa, kq.Kind);
        }

        return soLoi;
    }

    private async Task<int> XuLyCacDongAsync(DateTime luc)
    {
        var dong = await ChupAsync();
        var soLoi = 0;

        foreach (var d in dong)
        {
            try
            {
                await XuLyDongAsync(d, luc);
            }
            catch (Exception ex)
            {
                soLoi++;
                _logger.LogError(ex,
                    "JOB {Job}: lần hoàn {LanHoanId} của phiếu {ReturnId} LỖI, nhịp sau làm tiếp. [SAL-006-DOI-SOAT-LOI]",
                    TenJob, d.Id, d.ReturnId);

                // Khoản kẹt vì không ghi được kết quả cũng là chưa kết luận (`D-671`).
                BaoNeuQuaHan(d, luc);
            }
        }

        return soLoi;
    }

    private async Task<List<Dong>> ChupAsync()
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        var truyVan =
            from lan in await _lanHoan.GetQueryableAsync()
            join phieu in await _phieuTra.GetQueryableAsync() on lan.ReturnId equals phieu.Id
            where lan.Status == OrderRefundStatus.Processing || lan.Status == OrderRefundStatus.Unknown
            orderby lan.OccurredAtUtc
            select new Dong(lan.Id, lan.ReturnId, lan.PaymentRefundId, lan.Status, lan.OccurredAtUtc, phieu.ChannelCode);
        var ds = await _thucThi.ToListAsync(truyVan);
        await uow.CompleteAsync();

        return ds;
    }

    private async Task XuLyDongAsync(Dong d, DateTime luc)
    {
        if (d.Status == OrderRefundStatus.Processing && luc - d.OccurredAtUtc <= ChoKetQua)
        {
            return;
        }

        // Hỏi trước, ngoài transaction, rồi mới mở UoW ghi: dòng `Processing` mà `PaymentHub` đã biết kết quả thì đi thẳng tới kết quả đó.
        var ketQua = await HoiAsync(d);

        if (ketQua.Status != d.Status)
        {
            using var uow = _uow.Begin(requiresNew: true, isTransactional: true);
            await _xuLy.GhiKetQuaHoanQuaCongAsync(d.ReturnId, d.Id, ketQua, StatusActorType.Reconciliation, TenJob);
            await uow.CompleteAsync();

            _logger.LogInformation(
                "JOB {Job}: lần hoàn {LanHoanId} của phiếu {ReturnId} {Tu} ⇒ {Den}. [SAL-006-DOI-SOAT-KET-QUA]",
                TenJob, d.Id, d.ReturnId, d.Status, ketQua.Status);
        }

        if (ketQua.Status == OrderRefundStatus.Unknown)
        {
            BaoNeuQuaHan(d, luc);
        }
    }

    /// <summary>Lần hoàn chưa kết luận quá 24 giờ ⇒ log `Error` và đếm `overdue`, mỗi nhịp một lần cho tới khi có kết luận.</summary>
    private void BaoNeuQuaHan(Dong d, DateTime luc)
    {
        var tuoi = luc - d.OccurredAtUtc;

        if (tuoi <= CanhBaoSau)
        {
            return;
        }

        _metrics?.SalesRefundUnknown.Add(1,
            new KeyValuePair<string, object?>(eCommerceMetricTags.Channel, d.ChannelCode),
            new KeyValuePair<string, object?>(eCommerceMetricTags.Result, "overdue"));
        _logger.LogError(
            "JOB {Job}: lần hoàn {LanHoanId} của phiếu {ReturnId} CHƯA CÓ KẾT LUẬN đã {SoGio} giờ ⇒ cần người đối chiếu với cổng, CẤM " +
            "hoàn lại. [SAL-006-HOAN-QUA-HAN]",
            TenJob, d.Id, d.ReturnId, (int)tuoi.TotalHours);
    }

    /// <summary>Không hỏi được cũng là "chưa rõ": không được suy ra thành công hay thất bại từ một lỗi.</summary>
    private async Task<KetQuaHoanQuaCong> HoiAsync(Dong d)
    {
        if (d.PaymentRefundId is { } dongHoanId)
        {
            try
            {
                return OrderReturnAppService.SangKetQua(await _hoanTien.QueryAsync(dongHoanId));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "JOB {Job}: không đọc được kết quả của lần hoàn {LanHoanId}. [SAL-006-DOI-SOAT-HOI]", TenJob, d.Id);
            }
        }

        return new KetQuaHoanQuaCong(OrderRefundStatus.Unknown);
    }

    private static string Ten(Guid? tenantId) => tenantId?.ToString() ?? "host";
}
