namespace eCommerce.ChannelHub.Directory;

/// <summary>
/// `REP-003-arch` §6.3 — danh mục kênh và tên shop cho báo cáo. CHỈ ĐỌC, không phải app service; KHÔNG trả token hay trạng thái kết nối.
/// ⚠️ Khác <c>eCommerce.Catalog.Dtos.IChannelDirectory</c> (tra kênh cho hiển thị sản phẩm).
/// </summary>
public interface IChannelDirectory
{
    /// <summary>Mọi kênh chưa xoá, kể cả đang tắt (số cũ vẫn thuộc kênh đó). Kênh là cấu hình chung, không theo tenant.</summary>
    Task<IReadOnlyList<ChannelInfoDto>> GetChannelsAsync(CancellationToken ct = default);

    /// <summary>
    /// Shop của tenant hiện tại theo tập id (tối đa 1000; rỗng ⇒ rỗng, không truy vấn). Shop không có hoặc đã xoá ⇒ vắng mặt.
    /// <c>null</c> hoặc quá trần ⇒ NÉM <see cref="ArgumentException"/>.
    /// </summary>
    Task<IReadOnlyList<ChannelShopInfoDto>> GetShopsAsync(IReadOnlyCollection<Guid> shopIds, CancellationToken ct = default);
}

public sealed class ChannelInfoDto
{
    public required string Code { get; init; }
    public required string Name { get; init; }
    public required ChannelType Type { get; init; }
}

public sealed class ChannelShopInfoDto
{
    public required Guid Id { get; init; }
    public required string ChannelCode { get; init; }
    public required string ShopName { get; init; }
}
