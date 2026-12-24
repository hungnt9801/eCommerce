using eCommerce.Kernel.Money;
using eCommerce.Loyalty;
using eCommerce.Orders;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;

namespace eCommerce.Application.Sales;

/// <summary>
/// **CỬA DUY NHẤT chuyển trục thực hiện của đơn** (`D-133`, `BR-SAL-006-023`). Vào `Delivered` thì đơn có khách được ghi doanh số và
/// điểm vào sổ khách **đúng một lần**, cùng UoW; cổng điểm NÉM thì cả bước chuyển rollback.
/// Huỷ đơn (`Order.HuyDonNhanh`) không đi qua đây vì không bao giờ tới `Delivered`.
/// </summary>
public class OrderFulfillmentTransition : ITransientDependency
{
    private readonly IRepository<Order, Guid> _donHang;
    private readonly ILoyaltyEarnGateway _diemThuong;

    public OrderFulfillmentTransition(IRepository<Order, Guid> donHang, ILoyaltyEarnGateway diemThuong)
    {
        _donHang = donHang;
        _diemThuong = diemThuong;
    }

    /// <summary>Bên gọi vẫn phải lưu đơn sau khi hàm trả về: dấu sổ khách chỉ mới đặt trên entity.</summary>
    public async Task<OrderStatusHistory> ChuyenAsync(
        Order don,
        FulfillmentStatus moi,
        StatusActorType actor,
        Guid? actorId,
        string reasonCode,
        string? reasonText = null,
        string? correlationId = null,
        DateTime? occurredAtUtc = null)
    {
        var lichSu = don.ChuyenThucHien(moi, actor, actorId, reasonCode, correlationId, reasonText, occurredAtUtc);

        if (moi == FulfillmentStatus.Delivered && don.CustomerId is { } khachId && don.CustomerLedgerPostedAtUtc is null)
        {
            KiemTienVnd(don);
            await LuuTruocKhiGhiSoAsync(don);

            await _diemThuong.GhiNhanDiemDonHangAsync(
                khachId, don.Id, tienHang: don.Subtotal - don.DiscountTotal, diemSuDung: 0m, noTang: 0m, nguon: $"ORD:{don.Number}");

            don.DanhDauDaGhiSoKhach(DateTime.UtcNow);
        }

        return lichSu;
    }

    /// <summary>`D-664`: sổ khách tính bằng VND, cổng điểm không nhận tiền tệ ⇒ tiền khác phải NÉM ở đây, nếu không 100 USD thành 100 đồng.</summary>
    private static void KiemTienVnd(Order don)
    {
        if (!Currency.TryFromCode(don.Currency, out var tien) || tien.Code != Currency.Vnd.Code)
        {
            throw new BusinessException(MoneyErrorCodes.CurrencyMismatch)
                .WithData("expected", Currency.Vnd.Code)
                .WithData("actual", don.Currency)
                .WithData("orderId", don.Id);
        }
    }

    /// <summary>
    /// Cổng điểm tự `SaveChanges`. Không lưu đơn trước thì xung đột phiên bản **của đơn** nổ bên trong cổng và ra mã
    /// `Loyalty:0005` thay vì `Order:0002`.
    /// </summary>
    private async Task LuuTruocKhiGhiSoAsync(Order don)
    {
        try
        {
            await _donHang.UpdateAsync(don, autoSave: true);
        }
        catch (Exception ex) when (OrderReturnService.LaXungDotPhienBan(ex))
        {
            // Không gắn `ex` làm InnerException: bộ lọc của Host dò cả chuỗi và sẽ đổi mã thành `Db:0002`.
            throw new BusinessException(OrderErrorCodes.XungDotPhienBan)
                .WithData("orderId", don.Id)
                .WithData("rowVersion", don.RowVersion)
                .WithData("lyDo", "Đơn vừa bị người khác sửa ⇒ tải lại rồi thao tác.");
        }
    }
}
