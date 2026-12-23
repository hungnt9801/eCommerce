using eCommerce.Kernel.Data;
using eCommerce.ShippingHub.Events;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Uow;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// Một chỗ ghi chuyển trạng thái <c>ShpCodAdjustments</c> (<c>SHP-003-arch</c> §5.2): UoW <c>requiresNew</c> transactional, nạp entity mới, method của máy trạng thái, <c>xmin</c>.
/// Xung đột ⇒ NÉM <c>0309</c>, không coi là thành công (§3.2 #16). Không gọi hãng trong này.
/// </summary>
public class CodAdjustmentWriter : ITransientDependency
{
    private readonly IRepository<ShipmentCodAdjustment, Guid> _adjustments;
    private readonly IUnitOfWorkManager _uow;
    private readonly IDistributedEventBus _bus;

    public CodAdjustmentWriter(IRepository<ShipmentCodAdjustment, Guid> adjustments, IUnitOfWorkManager uow, IDistributedEventBus bus)
    {
        _adjustments = adjustments;
        _uow = uow;
        _bus = bus;
    }

    /// <param name="adjustmentId">Yêu cầu cần chuyển.</param>
    /// <param name="apply">Đổi entity và ghi kèm trong cùng UoW; trả <c>false</c> ⇒ huỷ cả UoW.</param>
    /// <returns><c>false</c> khi <paramref name="apply"/> yêu cầu huỷ.</returns>
    /// <exception cref="BusinessException"><c>0309</c> khi luồng khác vừa ghi; mã của máy trạng thái khi sai cạnh.</exception>
    public async Task<bool> TryTransitionAsync(Guid adjustmentId, Func<ShipmentCodAdjustment, Task<bool>> apply)
    {
        try
        {
            using var uow = _uow.Begin(requiresNew: true, isTransactional: true);
            var adjustment = await _adjustments.GetAsync(adjustmentId);
            if (!await apply(adjustment))
                return false;

            await _adjustments.UpdateAsync(adjustment, autoSave: true);
            await uow.CompleteAsync();
            return true;
        }
        catch (Exception ex) when (ViPhamRangBuocDb.LaXungDotDuLieu(ex))
        {
            throw Conflict(adjustmentId, ex);
        }
    }

    /// <summary>Giá trị <c>Data["reason"]</c> của <see cref="Conflict"/>.</summary>
    public const string ConcurrencyConflict = "ConcurrencyConflict";

    /// <summary><c>0309</c> nghĩa (ii): luồng khác đã ghi yêu cầu này trước ta (SRS §6.2).</summary>
    public static BusinessException Conflict(Guid adjustmentId, Exception? inner = null)
        => new BusinessException(ShippingHubErrorCodes.CodAdjustStateUnknown, innerException: inner).WithData("adjustmentId", adjustmentId).WithData("reason", ConcurrencyConflict);

    public Task TransitionAsync(Guid adjustmentId, Func<ShipmentCodAdjustment, Task> apply)
        => TryTransitionAsync(adjustmentId, async a =>
        {
            await apply(a);
            return true;
        });

    /// <summary>Ghi ETO vào outbox của UoW đang chạy.</summary>
    public Task PublishAsync<T>(T eto) where T : CodAdjustmentEtoBase
        => _bus.PublishAsync(eto, onUnitOfWorkComplete: true, useOutbox: true);
}
