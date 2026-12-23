using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// App service COD (<c>shp-003</c> §6.1). Lớp mỏng: phần đọc ở đây, phần đổi uỷ cho <see cref="IShipmentCodAdjuster"/>.
/// 🔐 <c>[Authorize]</c> cấp class + quyền từng method; <c>[RemoteService(IsEnabled = false)]</c>: route do <c>ShipmentController</c> khai.
/// 🚨 Method ghi: <c>[UnitOfWork(isTransactional: false)]</c> (lời gọi hãng ngoài transaction — controller mang cùng thuộc tính, <c>D-503</c> Q3) và <c>virtual</c> (thiếu ⇒ interceptor không chạy ⇒ không có dòng audit, <c>D-475</c>).
/// </summary>
[Authorize]
[RemoteService(IsEnabled = false)]
public class ShipmentCodAppService : ApplicationService, IShipmentCodAppService
{
    private readonly IRepository<Shipment, Guid> _shipments;
    private readonly IRepository<ShipmentCodAdjustment, Guid> _adjustments;
    private readonly IRepository<ShipmentCodRecord, Guid> _codRecords;
    private readonly IShipmentCodAdjuster _adjuster;
    private readonly IShipmentCodReconciler _reconciler;

    public ShipmentCodAppService(
        IRepository<Shipment, Guid> shipments,
        IRepository<ShipmentCodAdjustment, Guid> adjustments,
        IRepository<ShipmentCodRecord, Guid> codRecords,
        IShipmentCodAdjuster adjuster,
        IShipmentCodReconciler reconciler)
    {
        _shipments = shipments;
        _adjustments = adjustments;
        _codRecords = codRecords;
        _adjuster = adjuster;
        _reconciler = reconciler;
    }

    [Authorize(eCommerceConsts.Permissions.Shipping.CodView)]
    public virtual async Task<ShipmentCodDto> GetAsync(Guid shipmentId)
    {
        var shipment = await _shipments.GetAsync(shipmentId);
        var record = await _codRecords.FindAsync(r => r.ShipmentId == shipmentId);
        var open = await _adjustments.FindAsync(a => a.ShipmentId == shipmentId && CodAdjustmentStateMachine.OpenStatuses.Contains(a.Status));
        return new ShipmentCodDto
        {
            ShipmentId = shipment.Id,
            CodAmount = shipment.CodAmount,
            CodCurrency = shipment.CodCurrency,
            CodLastConfirmedAtUtc = shipment.CodLastConfirmedAtUtc,
            CollectionStatus = record?.Status,
            CollectedAtUtc = record?.CollectedAtUtc,
            OpenAdjustment = open is null ? null : CodAdjustmentMapper.ToDto(open),
        };
    }

    [Authorize(eCommerceConsts.Permissions.Shipping.CodView)]
    public virtual async Task<PagedResultDto<CodAdjustmentDto>> GetAdjustmentsAsync(GetCodAdjustmentsInput input)
    {
        Check.NotNull(input, nameof(input));
        _ = await _shipments.GetAsync(input.ShipmentId); // vận đơn lạ/tenant khác ⇒ 404, không phải danh sách rỗng

        var query = (await _adjustments.GetQueryableAsync()).Where(a => a.ShipmentId == input.ShipmentId);
        var total = await AsyncExecuter.CountAsync(query);
        var items = await AsyncExecuter.ToListAsync(query.OrderByDescending(a => a.AttemptNo).Skip(input.SkipCount).Take(input.MaxResultCount));
        return new PagedResultDto<CodAdjustmentDto>(total, items.Select(CodAdjustmentMapper.ToDto).ToList());
    }

    [Authorize(eCommerceConsts.Permissions.Shipping.CodAdjust)]
    [UnitOfWork(isTransactional: false)]
    public virtual Task<CodAdjustmentDto> RequestAdjustmentAsync(Guid shipmentId, RequestCodAdjustmentDto input) => _adjuster.RequestAsync(shipmentId, input);

    [Authorize(eCommerceConsts.Permissions.Shipping.CodAdjust)]
    [UnitOfWork(isTransactional: false)]
    public virtual Task<CodAdjustmentDto> VerifyAdjustmentAsync(Guid adjustmentId, VerifyCodAdjustmentDto input)
    {
        Check.NotNull(input, nameof(input));
        return _adjuster.VerifyAsync(adjustmentId, input.Otp);
    }

    [Authorize(eCommerceConsts.Permissions.Shipping.CodApprove)]
    [UnitOfWork(isTransactional: false)]
    public virtual Task<CodAdjustmentDto> ApproveAdjustmentAsync(Guid adjustmentId) => _adjuster.ApproveAsync(adjustmentId);

    [Authorize(eCommerceConsts.Permissions.Shipping.CodApprove)]
    [UnitOfWork(isTransactional: false)]
    public virtual Task<CodAdjustmentDto> RejectAdjustmentAsync(Guid adjustmentId, CodReasonDto input)
    {
        Check.NotNull(input, nameof(input));
        return _adjuster.RejectAsync(adjustmentId, input.Reason);
    }

    [Authorize(eCommerceConsts.Permissions.Shipping.CodCloseUnknown)]
    [UnitOfWork(isTransactional: false)]
    public virtual Task<CodAdjustmentDto> CloseUnknownAdjustmentAsync(Guid adjustmentId, CodReasonDto input)
    {
        Check.NotNull(input, nameof(input));
        return _adjuster.CloseUnknownAsync(adjustmentId, input.Reason, _reconciler);
    }

    [Authorize(eCommerceConsts.Permissions.Shipping.CodReconcile)]
    [UnitOfWork(isTransactional: false)]
    public virtual Task<CodReconcileResultDto> TriggerReconcileAsync(Guid shipmentId) => _reconciler.ReconcileAsync(shipmentId);
}
