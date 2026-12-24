using eCommerce.Kernel.Observability;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Uow;

namespace eCommerce.Orders;

/// <summary>
/// Khoá phân tán của Sales, giữ **tới hết UoW**: nhả sau commit, hoặc khi UoW lỗi/bị dispose. `await using` trong thân
/// hàm nhả **trước** commit nên không tuần tự hoá được gì (`SAL-006-arch` §1.2 N3). Cùng khuôn `LoyaltyUowLockHolder`.
/// </summary>
internal sealed class SalesUowLockHolder(
    IAbpDistributedLock khoa,
    IUnitOfWorkManager uowManager,
    ILogger logger,
    eCommerceMetrics? metrics)
{
    /// <summary>Giành khoá, bên gọi tự nhả. Không giành được ⇒ NÉM `Lock:0001`.</summary>
    public async Task<IAsyncDisposable> GiuAsync(string tenKhoa)
    {
        var handle = await khoa.TryAcquireAsync(tenKhoa, TimeSpan.FromSeconds(SalesConsts.ChoKhoaToiDaGiay));

        if (handle is null)
        {
            metrics?.LockTimeout.Add(1, new KeyValuePair<string, object?>(eCommerceMetricTags.Module, "sales"));

            throw new BusinessException(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa)
                .WithData("khoa", tenKhoa).WithData("choGiay", SalesConsts.ChoKhoaToiDaGiay);
        }

        return handle;
    }

    /// <exception cref="InvalidOperationException">Không có UoW: không có mốc nào để nhả khoá.</exception>
    public async Task GiuDenHetUowAsync(string tenKhoa)
    {
        var uow = uowManager.Current
            ?? throw new InvalidOperationException("Khoá của Sales giữ tới hết UoW nhưng không có UoW hiện tại.");

        var giu = new MotLan(await GiuAsync(tenKhoa), tenKhoa, logger);

        try
        {
            uow.OnCompleted(giu.NhaAsync);
            uow.Failed += (_, _) => giu.NhaDongBo();
            uow.Disposed += (_, _) => giu.NhaDongBo();
        }
        catch
        {
            await giu.NhaAsync();
            throw;
        }
    }

    /// <summary>Nhả đúng **một** lần dù ba đường cùng kích hoạt.</summary>
    private sealed class MotLan(IAsyncDisposable handle, string tenKhoa, ILogger logger)
    {
        private int _daNha;

        public async Task NhaAsync()
        {
            if (Interlocked.Exchange(ref _daNha, 1) != 0)
            {
                return;
            }

            try
            {
                await handle.DisposeAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "KHÔNG NHẢ ĐƯỢC khoá {Khoa} (sẽ tự hết hạn theo TTL). [SAL-NHA-KHOA]", tenKhoa);
            }
        }

        // `Failed`/`Disposed` là `EventHandler` đồng bộ.
        public void NhaDongBo() => NhaAsync().GetAwaiter().GetResult();
    }
}
