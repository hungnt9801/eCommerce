using eCommerce.Kernel.Observability;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Uow;

namespace eCommerce.Loyalty;

/// <summary>
/// **KHOÁ PHÂN TÁN GIỮ TỚI HẾT UoW** (`LOY-001-arch` §6.2, `G6`). Khác `await using` (nhả khi ra khỏi hàm — **trước** khi
/// commit, để lọt một khoảng hở giữa "nhả" và "commit" cho giao dịch khác chen vào): ở đây khoá được nhả
///
/// <list type="bullet">
/// <item>**sau commit** — qua `CurrentUnitOfWork.OnCompleted`;</item>
/// <item>**khi UoW lỗi/rollback** (`Failed`) **và** khi UoW bị dispose (`Disposed`) — lưới cuối, kể cả khi `CompleteAsync` chưa bao giờ chạy.</item>
/// </list>
/// Nhả **đúng một lần** (cờ nguyên tử) dù ba đường cùng kích hoạt; lỗi khi nhả chỉ ghi log (khoá còn lại tự hết hạn theo TTL của provider).
///
/// 🔒 Không lấy được khoá trong thời hạn chờ ⇒ **NÉM** `0005` (fail-closed — không bán/ghi điểm khi không có khoá).
/// 🚨 Tên khoá do `LoyaltyConsts.LockKeys.*` sinh — **cấm** tự thêm `ecommerce:` (KeyPrefix của ABP đã thêm).
/// </summary>
public class LoyaltyUowLockHolder : ITransientDependency
{
    private readonly IAbpDistributedLock _khoa;
    private readonly IUnitOfWorkManager _uowManager;
    private readonly ILogger<LoyaltyUowLockHolder> _logger;
    private readonly eCommerceMetrics? _metrics;

    public LoyaltyUowLockHolder(
        IAbpDistributedLock khoa,
        IUnitOfWorkManager uowManager,
        ILogger<LoyaltyUowLockHolder> logger,
        eCommerceMetrics? metrics = null)
    {
        _khoa = khoa;
        _uowManager = uowManager;
        _logger = logger;
        _metrics = metrics;
    }

    /// <summary>Lấy khoá <paramref name="tenKhoa"/> (chờ tối đa <paramref name="choToiDa"/>) và gắn việc nhả vào UoW hiện tại.</summary>
    /// <exception cref="BusinessException">`0005` khi không lấy được khoá trong thời hạn chờ.</exception>
    /// <exception cref="InvalidOperationException">Không có UoW — cổng điểm phải chạy trong UoW của chứng từ.</exception>
    public async Task GiuDenHetUowAsync(string tenKhoa, TimeSpan choToiDa)
    {
        Check.NotNullOrWhiteSpace(tenKhoa, nameof(tenKhoa));

        var uow = _uowManager.Current
            ?? throw new InvalidOperationException(
                "Khoá điểm thưởng phải giữ tới hết UoW nhưng không có UoW hiện tại — cổng phải được gọi trong UoW của chứng từ.");

        var handle = await _khoa.TryAcquireAsync(tenKhoa, choToiDa);
        if (handle is null)
        {
            // `lock_timeout_total{module=loyalty}` (XC-003, SRS §13) — nhãn KHÔNG có tên khoá (`lockKey` bị cấm: cardinality). An toàn: không ném.
            DemKhoaQuaHan(tenKhoa);

            throw new BusinessException(LoyaltyErrorCodes.ConcurrencyConflict)
                .WithData("khoa", tenKhoa)
                .WithData("choGiay", choToiDa.TotalSeconds);
        }

        var giu = new GiuKhoa(handle, tenKhoa, _logger);
        try
        {
            uow.OnCompleted(giu.NhaAsync);
            uow.Failed += (_, _) => giu.NhaDongBo();
            uow.Disposed += (_, _) => giu.NhaDongBo();
        }
        catch
        {
            // Đăng ký thất bại ⇒ không ai nhả hộ ⇒ nhả ngay rồi ném tiếp (không để khoá mồ côi tới hết TTL).
            await giu.NhaAsync();
            throw;
        }
    }

    private void DemKhoaQuaHan(string tenKhoa)
    {
        try
        {
            _metrics?.LockTimeout.Add(1, new KeyValuePair<string, object?>(eCommerceMetricTags.Module, LoyaltyTelemetry.Module));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "ĐIỂM THƯỞNG: không đếm được lock_timeout_total cho khoá {Khoa} — bỏ qua. [LOY-METRIC-LOI]", tenKhoa);
        }
    }

    /// <summary>Một khoá đang giữ: nhả đúng **một** lần dù nhiều đường cùng gọi.</summary>
    private sealed class GiuKhoa
    {
        private readonly IAbpDistributedLockHandle _handle;
        private readonly string _tenKhoa;
        private readonly ILogger _logger;
        private int _daNha;

        public GiuKhoa(IAbpDistributedLockHandle handle, string tenKhoa, ILogger logger)
        {
            _handle = handle;
            _tenKhoa = tenKhoa;
            _logger = logger;
        }

        public async Task NhaAsync()
        {
            if (Interlocked.Exchange(ref _daNha, 1) != 0)
            {
                return;
            }

            try
            {
                await _handle.DisposeAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KHÔNG NHẢ ĐƯỢC khoá điểm thưởng {Khoa} (sẽ tự hết hạn theo TTL). [LOY-NHA-KHOA]", _tenKhoa);
            }
        }

        // Sự kiện `Failed`/`Disposed` của UoW là `EventHandler` đồng bộ ⇒ chờ đồng bộ việc nhả (một lệnh Redis, ngắn).
        public void NhaDongBo() => NhaAsync().GetAwaiter().GetResult();
    }
}
