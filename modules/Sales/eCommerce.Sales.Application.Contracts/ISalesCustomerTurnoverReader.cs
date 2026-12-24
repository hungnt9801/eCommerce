using Volo.Abp;

namespace eCommerce.Sales;

/// <summary>
/// **CỔNG ĐỌC DOANH SỐ ĐƠN GIAO VẬN CỦA MỘT KHÁCH** (`D-133` (6)) — cho phép đối chiếu số dư khách của module `Customers`.
/// Chỉ đọc, không kiểm quyền: bên gọi đã kiểm quyền xem khách.
/// </summary>
[RemoteService(IsEnabled = false)]
public interface ISalesCustomerTurnoverReader
{
    /// <summary>
    /// `PostedAmount` = Σ (`Subtotal − DiscountTotal`) của đơn đã ghi sổ khách; `ReversedAmount` = Σ tiền hàng (không thuế) của
    /// phiếu trả đã đóng trên chính các đơn đó.
    /// </summary>
    Task<(decimal PostedAmount, decimal ReversedAmount)> GetAsync(Guid customerId);
}
