using eCommerce.Kernel.Events;

namespace eCommerce.Sales.Events;

/// <summary>
/// Phần chung của 6 sự kiện phiếu trả (`SAL-006` §7.1, `XC-002` BR-020). Tất cả là **thông báo**: mọi trường là cột ghi cùng
/// transaction, phát qua outbox trong UoW đổi trạng thái ⇒ mất sự kiện không mất dữ liệu. Bên nhận nào quyết định tiền phải tự có
/// đường đọc lại (`D-538`).
/// `AggregateVersion` tăng dần nhưng **có khoảng trống**: thiếu số không có nghĩa là mất sự kiện (`D-668`). Sự kiện yêu cầu, duyệt, từ
/// chối, nhận hàng là ảnh trạng thái: bỏ qua bản có phiên bản không lớn hơn bản đã áp của cùng (`ReturnId`, trục). `RefundIssuedEto` và
/// `OrderReturnedEto` là khoản phát sinh: chỉ chống trùng theo khoá, **cấm** bỏ qua vì phiên bản nhỏ hơn.
/// </summary>
public abstract class OrderReturnEtoBase : INotificationEvent
{
    /// <summary>Trùng `OrdReturnHistory.EventId` khi lần đổi này có dòng lịch sử.</summary>
    public Guid EventId { get; set; }

    public DateTime OccurredOn { get; set; }

    public Guid ReturnId { get; set; }

    public Guid OrderId { get; set; }

    public Guid? TenantId { get; set; }

    public string ChannelCode { get; set; } = default!;

    /// <summary>`OrdReturns.Version` sau lần đổi.</summary>
    public long AggregateVersion { get; set; }

    public string CorrelationId { get; set; } = string.Empty;
}

public class OrderReturnLineEto
{
    public Guid OrderLineId { get; set; }
    public string Sku { get; set; } = default!;
    public int Quantity { get; set; }

    /// <summary>Số đề nghị hoàn của dòng, đã gồm thuế.</summary>
    public decimal RefundAmount { get; set; }
}

/// <summary>Phiếu vừa được tạo (`→ Requested`). Không mang lý do tự do vì có thể chứa thông tin cá nhân.</summary>
public class OrderReturnRequestedEto : OrderReturnEtoBase
{
    public string ReasonCode { get; set; } = default!;
    public List<OrderReturnLineEto> Lines { get; set; } = [];
}

public class OrderReturnApprovedEto : OrderReturnEtoBase
{
    public string ReasonCode { get; set; } = default!;
    public List<OrderReturnLineEto> Lines { get; set; } = [];
    public Guid? ApprovedBy { get; set; }
    public decimal RefundExpectedAmount { get; set; }
}

public class OrderReturnRejectedEto : OrderReturnEtoBase
{
    /// <summary>Mã của thao tác từ chối (`OrdReturnHistory.ReasonCode`), không phải lý do trả hàng.</summary>
    public string ReasonCode { get; set; } = default!;

    public List<OrderReturnLineEto> Lines { get; set; } = [];
}

/// <summary>
/// Mỗi đợt nhận hàng. **CẤM ghi kho từ sự kiện này**: nhập kho đã đi qua cổng đồng bộ `ICustomerReturnGateway` trong cùng UoW, ghi
/// thêm lần nữa là nhân đôi tồn.
/// </summary>
public class OrderReturnReceivedEto : OrderReturnEtoBase
{
    public Guid WarehouseId { get; set; }
    public int ReceiptRevision { get; set; }

    /// <summary>**Mọi** dòng của phiếu, số nhận luỹ kế.</summary>
    public List<OrderReturnReceivedLineEto> Lines { get; set; } = [];
}

public class OrderReturnReceivedLineEto
{
    public Guid OrderLineId { get; set; }
    public string Sku { get; set; } = default!;
    public int ReceivedQuantity { get; set; }
    public string Disposition { get; set; } = default!;
}

/// <summary>Phiếu đã đóng (`→ Closed`). `ReturnId` là khoá chống trùng của mọi bên nhận.</summary>
public class OrderReturnedEto : OrderReturnEtoBase
{
    public string ClosureKind { get; set; } = "Returned";
    public decimal RefundedAmount { get; set; }
    public string RefundCurrency { get; set; } = default!;
    public decimal TaxRefundedAmount { get; set; }
    public List<OrderReturnLineEto> Lines { get; set; } = [];
}

/// <summary>Một lần hoàn tiền đã thành công (`OrdRefunds → Succeeded`).</summary>
public class RefundIssuedEto : OrderReturnEtoBase
{
    public Guid RefundId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = default!;

    /// <summary>`Manual` hoặc `Original` (qua cổng).</summary>
    public string Method { get; set; } = default!;

    public string? ProviderRefundId { get; set; }
}
