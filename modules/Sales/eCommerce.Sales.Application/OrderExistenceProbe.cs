using eCommerce.Orders;
using eCommerce.Sales;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;

namespace eCommerce.Application.Sales;

/// <summary>
/// **HIỆN THỰC CHỈ ĐỌC của <see cref="IOrderExistenceProbe"/>** (`D-490` (1)(b)) — một truy vấn `SELECT "Id" FROM "OrdOrders" WHERE "Id" = ANY(@ids)`.
///
/// 🔒 Không kiểm quyền (worker hệ thống) · không ghi · 0 đổi schema `Ord*` · tenant filter của ABP giữ nguyên (đơn của tenant khác ⇒ coi là không có).
/// 🔒 Tắt **duy nhất** bộ lọc xoá mềm — đơn xoá mềm vẫn là *đã tồn tại* (bằng chứng phải **chặt**: thiếu ⇒ không void).
/// 📌 `ITransientDependency` (hạ tầng nội bộ, **không** phải app service ⇒ không sinh route); lỗi DB **không** bị nuốt — bên gọi fail-closed.
/// </summary>
[ExposeServices(typeof(IOrderExistenceProbe))]
public class OrderExistenceProbe : IOrderExistenceProbe, ITransientDependency
{
    private readonly IRepository<Order, Guid> _donHang;
    private readonly IAsyncQueryableExecuter _thucThi;
    private readonly IDataFilter _boLoc;

    public OrderExistenceProbe(IRepository<Order, Guid> donHang, IAsyncQueryableExecuter thucThi, IDataFilter boLoc)
    {
        _donHang = donHang;
        _thucThi = thucThi;
        _boLoc = boLoc;
    }

    public async Task<IReadOnlySet<Guid>> LocateExistingAsync(
        IReadOnlyCollection<Guid> orderIds, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(orderIds);

        var can = orderIds.Where(id => id != Guid.Empty).Distinct().ToList();
        if (can.Count == 0)
        {
            return new HashSet<Guid>();
        }

        // 🚨 Tắt bộ lọc xoá mềm CÓ CHỦ: bằng chứng "đơn không tồn tại" phải chặt — đơn xoá mềm vẫn tính là có.
        using (_boLoc.Disable<ISoftDelete>())
        {
            var truyVan = await _donHang.GetQueryableAsync();
            var co = await _thucThi.ToListAsync(truyVan.Where(o => can.Contains(o.Id)).Select(o => o.Id), cancellationToken);
            return co.ToHashSet();
        }
    }
}
