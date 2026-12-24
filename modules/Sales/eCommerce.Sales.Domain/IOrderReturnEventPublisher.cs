namespace eCommerce.Orders;

/// <summary>
/// Chỗ <see cref="OrderReturnService"/> báo phiếu trả vừa đổi trạng thái, gọi **trong** UoW ghi thay đổi đó. Tầng Application hiện
/// thực: ETO nằm ở `Sales.Application.Contracts` mà Domain không được thấy.
/// </summary>
public interface IOrderReturnEventPublisher
{
    Task DaYeuCauAsync(OrderReturn phieu, IReadOnlyCollection<OrderReturnLine> dong, MocSuKienPhieuTra moc);

    Task DaDuyetAsync(OrderReturn phieu, IReadOnlyCollection<OrderReturnLine> dong, MocSuKienPhieuTra moc, Guid? nguoiDuyet);

    Task DaTuChoiAsync(OrderReturn phieu, IReadOnlyCollection<OrderReturnLine> dong, MocSuKienPhieuTra moc, string reasonCode);

    Task DaNhanHangAsync(OrderReturn phieu, IReadOnlyCollection<OrderReturnLine> dong, MocSuKienPhieuTra moc);

    Task DaDongAsync(OrderReturn phieu, IReadOnlyCollection<OrderReturnLine> dong, MocSuKienPhieuTra moc);

    Task DaHoanTienAsync(OrderReturn phieu, OrderRefund lanHoan, MocSuKienPhieuTra moc);
}

/// <summary>Định danh một lần đổi trạng thái, lấy từ dòng lịch sử của nó để tra chéo được outbox với `OrdReturnHistory`.</summary>
public sealed record MocSuKienPhieuTra(Guid EventId, long Version, DateTime AtUtc);
