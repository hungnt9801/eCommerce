using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// Cửa DUY NHẤT chèn <c>ShpCodRecords</c> (<c>D-629</c>, <c>SHP-003-arch</c> §5.6): sự kiện tạo vận đơn, lúc xác nhận đổi COD mà chưa có dòng, và quét bù. Số tiền luôn đọc từ <c>ShpShipments</c>, không lấy từ sự kiện.
/// </summary>
public class ShipmentCodRecordProvisioner : ITransientDependency
{
    private readonly IRepository<Shipment, Guid> _shipments;
    private readonly IRepository<ShipmentCodRecord, Guid> _codRecords;
    private readonly IGuidGenerator _guid;
    private readonly ILogger<ShipmentCodRecordProvisioner> _logger;

    public ShipmentCodRecordProvisioner(
        IRepository<Shipment, Guid> shipments, IRepository<ShipmentCodRecord, Guid> codRecords, IGuidGenerator guid, ILogger<ShipmentCodRecordProvisioner> logger)
    {
        _shipments = shipments;
        _codRecords = codRecords;
        _guid = guid;
        _logger = logger;
    }

    /// <summary>
    /// Trả dòng COD của vận đơn, chưa có thì chèn. Chạy TRONG UoW của bên gọi; bên gọi bọc cả UoW đó bằng <see cref="RetryOnInsertRaceAsync{T}"/>.
    /// </summary>
    /// <exception cref="BusinessException"><c>0301</c> khi không thấy vận đơn trong tenant hiện hành.</exception>
    public async Task<ShipmentCodRecord> DamBaoDongAsync(Guid shipmentId, CancellationToken cancellationToken = default)
    {
        var shipment = await _shipments.FindAsync(shipmentId, cancellationToken: cancellationToken)
                       ?? throw new BusinessException(ShippingHubErrorCodes.CodShipmentNotFound).WithData("shipmentId", shipmentId);
        if (await _codRecords.FindAsync(r => r.ShipmentId == shipmentId, cancellationToken: cancellationToken) is { } existing)
            return existing;

        return await _codRecords.InsertAsync(new ShipmentCodRecord(_guid.Create(), shipment), autoSave: true, cancellationToken);
    }

    /// <summary>
    /// Chạy <paramref name="unitOfWork"/>; luồng khác chèn dòng COD trước ta ⇒ chạy lại đúng một lần. Phải chạy lại CẢ UoW: sau <c>23505</c>, UoW cũ không ghi tiếp được và chưa thấy dòng của luồng kia.
    /// </summary>
    /// <param name="unitOfWork">Tự mở và hoàn tất UoW <c>requiresNew</c> của mình; không gọi hãng bên trong.</param>
    public async Task<T> RetryOnInsertRaceAsync<T>(Func<Task<T>> unitOfWork)
    {
        try
        {
            return await unitOfWork();
        }
        catch (Exception ex) when (ShippingHubViPhamRangBuoc.LaTrungTheoTen(ex, ShippingHubConsts.IndexNames.UxCodRecordShipment))
        {
            _logger.LogDebug("Dòng COD vừa được luồng khác chèn, chạy lại ở UoW mới.");
        }

        return await unitOfWork();
    }
}
