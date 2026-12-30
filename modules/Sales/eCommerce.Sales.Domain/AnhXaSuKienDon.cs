using System.Linq.Expressions;

namespace eCommerce.Orders;

/// <summary>
/// `REP-003-arch` §5.5, bảng ánh xạ huỷ / hoàn (nợ `D-573` (3)): dòng <c>OrdStatusHistory</c> nào là sự kiện đếm đơn. Là
/// <see cref="Expression"/> để câu truy vấn của cổng báo cáo dùng đúng định nghĩa này. <c>PartiallyReturned</c> không tính là hoàn.
/// </summary>
public static class AnhXaSuKienDon
{
    public static readonly Expression<Func<OrderStatusHistory, bool>> LaDongHuy = x =>
        (x.Axis == nameof(OrderAxis.Closure) && x.ToStatus == (int)ReturnStatus.Cancelled)
        || (x.Axis == nameof(OrderAxis.Fulfillment)
            && (x.ToStatus == (int)FulfillmentStatus.CustomerCancelled
                || x.ToStatus == (int)FulfillmentStatus.SystemCancelled
                || x.ToStatus == (int)FulfillmentStatus.CarrierCancelled));

    public static readonly Expression<Func<OrderStatusHistory, bool>> LaDongHoan = x =>
        (x.Axis == nameof(OrderAxis.Fulfillment) && x.ToStatus == (int)FulfillmentStatus.Returned)
        || (x.Axis == nameof(OrderAxis.Closure) && x.ToStatus == (int)ReturnStatus.Returned);

    /// <summary>Đơn đang ở trạng thái huỷ (để tìm đơn huỷ mà không có dòng lịch sử).</summary>
    public static readonly Expression<Func<Order, bool>> DonDangHuy = x =>
        x.IsCancelled
        || x.ReturnStatus == ReturnStatus.Cancelled
        || x.FulfillmentStatus == FulfillmentStatus.CustomerCancelled
        || x.FulfillmentStatus == FulfillmentStatus.SystemCancelled
        || x.FulfillmentStatus == FulfillmentStatus.CarrierCancelled;

    public static readonly Expression<Func<Order, bool>> DonDangHoan = x =>
        x.ReturnStatus == ReturnStatus.Returned || x.FulfillmentStatus == FulfillmentStatus.Returned;
}
