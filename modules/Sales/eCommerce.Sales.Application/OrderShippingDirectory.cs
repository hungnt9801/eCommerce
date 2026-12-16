using eCommerce.Orders;
using eCommerce.Sales;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;

namespace eCommerce.Application.Sales;

/// <summary>
/// **HIỆN THỰC CHỈ ĐỌC của <see cref="IOrderShippingDirectory"/>** (`D-108`, `D-514`; `SHP-001-arch` §3.3; lát `W20-2b`).
///
/// 🔒 `ITransientDependency`, **không** phải `IApplicationService` ⇒ **0** endpoint (khuôn <see cref="OrderExistenceProbe"/>).
/// 🔒 Không kiểm quyền (quyền ở bên gọi) · không ghi · 0 đổi schema `Ord*`.
/// 🔒 **Tenant:** dùng filter mặc định của ABP trên `ICurrentTenant` hiện tại (không `Change`, không tắt filter) ⇒
/// đơn của tenant khác = `null`; đơn xoá mềm = `null` (không thể vận chuyển đơn đã xoá).
/// 🚨 **`Delivery = null` LUÔN** (hôm nay `Order` chưa có snapshot giao ⇒ ShippingHub NÉM `0107`; `D-514` (2)/(5)) —
/// **không** tự suy địa chỉ từ nguồn khác. `UnitWeightGram = null` LUÔN (tới `SAL-002`/`CAT-001`).
/// </summary>
[ExposeServices(typeof(IOrderShippingDirectory))]
public class OrderShippingDirectory : IOrderShippingDirectory, ITransientDependency
{
    private readonly IRepository<Order, Guid> _donHang;
    private readonly IRepository<OrderLine, Guid> _dongDon;

    public OrderShippingDirectory(IRepository<Order, Guid> donHang, IRepository<OrderLine, Guid> dongDon)
    {
        _donHang = donHang;
        _dongDon = dongDon;
    }

    public async Task<OrderShippingSourceDto?> GetAsync(Guid orderId, CancellationToken ct = default)
    {
        var don = await _donHang.FindAsync(orderId, includeDetails: false, cancellationToken: ct);
        if (don is null)
        {
            return null;
        }

        var dong = await _dongDon.GetListAsync(x => x.OrderId == orderId, cancellationToken: ct);

        // Thứ tự xác định (khuôn OrderAppService.GetAsync): SKU theo Ordinal rồi Id.
        var dongVanChuyen = dong
            .OrderBy(x => x.Sku, StringComparer.Ordinal)
            .ThenBy(x => x.Id)
            .Select(x => new OrderShippingLineDto(x.Sku, x.Quantity, UnitWeightGram: null))
            .ToList();

        return new OrderShippingSourceDto(
            don.Id,
            don.Number,
            don.ChannelCode,
            don.Currency,
            don.CodAmount,
            don.WeightGram,
            dongVanChuyen,
            Delivery: null);
    }
}
