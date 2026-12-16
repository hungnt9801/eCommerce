using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Uow;

namespace eCommerce.Address;

/// <summary>
/// **Đường nhanh** của soát lại (`D-457`): lô ánh xạ vừa áp ⇒ chạy job cho đúng lô đó. Mất sự kiện hay lỗi ở đây
/// không làm sót — worker lưới quét chạy lại mọi lô.
/// </summary>
public class AddressUnitMappingsImportedHandler
    : IDistributedEventHandler<AddressUnitMappingsImportedEto>, ITransientDependency
{
    private readonly AddressRenormalizeJob _job;
    private readonly IUnitOfWorkManager _uow;
    private readonly ILogger<AddressUnitMappingsImportedHandler> _log;

    public AddressUnitMappingsImportedHandler(
        AddressRenormalizeJob job,
        IUnitOfWorkManager uow,
        ILogger<AddressUnitMappingsImportedHandler> log)
    {
        _job = job;
        _uow = uow;
        _log = log;
    }

    public async Task HandleEventAsync(AddressUnitMappingsImportedEto eventData)
    {
        try
        {
            using var uow = _uow.Begin(requiresNew: true, isTransactional: true);

            await _job.ChayChoLoAsync(eventData.ImportId);
            await uow.CompleteAsync();
        }
        catch (Exception ex)
        {
            _log.LogError(
                ex, "Soát lại sau lô ánh xạ {ImportId} lỗi — worker lưới quét sẽ chạy lại.", eventData.ImportId);
        }
    }
}
