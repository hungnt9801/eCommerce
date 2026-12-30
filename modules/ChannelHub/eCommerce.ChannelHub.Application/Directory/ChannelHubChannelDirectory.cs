using eCommerce.ChannelHub.Channels;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;

namespace eCommerce.ChannelHub.Directory;

/// <inheritdoc cref="IChannelDirectory"/>
/// <remarks>
/// Tên có tiền tố module vì host đã có lớp <c>ChannelDirectory</c> (hợp đồng tra kênh của Catalog) và
/// <c>HopDongHostTests</c> cấm module nhắc tên lớp đó. Tên vẫn kết thúc bằng tên interface bỏ chữ <c>I</c> ⇒ ABP tự đăng ký.
/// </remarks>
public class ChannelHubChannelDirectory : IChannelDirectory, ITransientDependency
{
    private const int MaxBatchSize = 1000;

    private readonly IRepository<Channel, Guid> _kenh;
    private readonly IRepository<ChannelShop, Guid> _shop;
    private readonly IAsyncQueryableExecuter _exec;

    public ChannelHubChannelDirectory(
        IRepository<Channel, Guid> kenh, IRepository<ChannelShop, Guid> shop, IAsyncQueryableExecuter exec)
    {
        _kenh = kenh;
        _shop = shop;
        _exec = exec;
    }

    public async Task<IReadOnlyList<ChannelInfoDto>> GetChannelsAsync(CancellationToken ct = default)
        => await _exec.ToListAsync(
            (await _kenh.GetQueryableAsync())
                .OrderBy(x => x.Code)
                .Select(x => new ChannelInfoDto { Code = x.Code, Name = x.Name, Type = (ChannelType)x.Type }),
            ct);

    public async Task<IReadOnlyList<ChannelShopInfoDto>> GetShopsAsync(IReadOnlyCollection<Guid> shopIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(shopIds);

        var ids = shopIds.ToArray();
        if (ids.Length > MaxBatchSize)
            throw new ArgumentOutOfRangeException(nameof(shopIds), ids.Length, $"Số shop không được quá {MaxBatchSize}.");
        if (ids.Length == 0)
            return [];

        // Chiếu đúng ba cột: token và trạng thái kết nối của shop không rời module.
        return await _exec.ToListAsync(
            (await _shop.GetQueryableAsync())
                .Where(x => ids.Contains(x.Id))
                .Select(x => new ChannelShopInfoDto { Id = x.Id, ChannelCode = x.ChannelCode, ShopName = x.ShopName }),
            ct);
    }
}
