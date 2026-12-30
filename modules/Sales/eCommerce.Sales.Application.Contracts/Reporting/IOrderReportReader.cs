namespace eCommerce.Sales.Reporting;

/// <summary>
/// `REP-003-arch` §6.3 — cổng đọc đơn, sự kiện đơn và tiền hoàn cho báo cáo hiệu suất kênh. CHỈ ĐỌC, không phải app service.
/// Tenant = <c>ICurrentTenant</c> qua data filter <c>IMultiTenant</c> (cấm tắt filter); input không có <c>TenantId</c>.
/// Đầu vào sai ⇒ NÉM <see cref="ArgumentException"/> (hoặc lớp con) trước mọi truy vấn; mọi mốc giờ vào phải <c>Kind = Utc</c>.
/// Cổng trả MỐC GIỜ, không trả ngày nghiệp vụ: ngày phụ thuộc kỳ chốt, là luật của bên gọi.
/// </summary>
public interface IOrderReportReader
{
    /// <summary>Theo tập đơn (1..1000, không trùng). Đơn không có ⇒ vắng mặt.</summary>
    Task<IReadOnlyList<OrderReportDto>> GetByIdsAsync(IReadOnlyCollection<Guid> orderIds, CancellationToken ct = default);

    /// <summary>
    /// Sự kiện tạo / huỷ / hoàn có <c>OccurredAtUtc</c> HOẶC <c>RecordedAtUtc</c> trong nửa khoảng <c>[FromUtc, ToUtc)</c>; trang keyset theo
    /// <c>(RecordedAtUtc, OrderId, Kind)</c>. Mỗi đơn nhiều nhất MỘT sự kiện mỗi loại: dòng lịch sử đầu tiên theo <c>(CreationTime, Id)</c>.
    /// </summary>
    Task<OrderCountEventPageDto> GetCountEventsAsync(GetOrderCountEventsInput input, CancellationToken ct = default);

    /// <summary>
    /// Lần hoàn tiền thành công có <c>OccurredAtUtc</c> hoặc <c>RecordedAtUtc</c> (nghĩa ở `D-729`) trong nửa khoảng. Dòng có HAI MỐC TRỐNG
    /// là khoản hoàn sai dữ liệu ⇒ bên gọi PHẢI ném, không được bỏ qua: (a) phiếu có liên quan tới khoảng mà số lần hoàn qua cổng lệch
    /// số dòng kết quả thành công, kể cả còn dòng kết quả mà 0 lần hoàn (một dòng, <c>RefundId</c> trống, <c>Amount = 0</c>, `D-748`);
    /// (b) không đọc được phiếu trả hoặc đơn (`D-749`, `D-750`): lọc theo khoảng trước, xoá trống hai mốc sau.
    /// Bất biến: có mốc ⇒ <c>RefundId</c>, <c>OrderId</c>, <c>ChannelCode</c>, <c>Currency</c> đều có.
    /// Nhiều câu đọc: bên gọi mở một UoW <c>RepeatableRead</c>, nếu không một kết quả cổng commit xen giữa ra hai mốc trống giả.
    /// </summary>
    Task<IReadOnlyList<OrderRefundReportDto>> GetRefundsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);

    /// <summary>Đơn có dòng lịch sử trục đối soát với <c>CreationTime</c> trong nửa khoảng; không trùng.</summary>
    Task<IReadOnlyList<Guid>> GetReconciliationChangedOrderIdsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);

    /// <summary>Đơn tạo trong nửa khoảng, đang ở trạng thái huỷ/hoàn mà không có dòng lịch sử tương ứng: chỉ để log + metric.</summary>
    Task<int> CountEndedWithoutHistoryAsync(DateTime createdFromUtc, DateTime createdToUtc, CancellationToken ct = default);
}

public sealed class OrderReportDto
{
    public required Guid OrderId { get; init; }
    public required string ChannelCode { get; init; }
    public Guid? ChannelShopId { get; init; }
    public required string Currency { get; init; }
    public required decimal DiscountTotal { get; init; }
    public required decimal ShippingTotal { get; init; }
    public decimal? ChannelFeeAmount { get; init; }
    public decimal? ShippingFeeActual { get; init; }
    public decimal? CodAmount { get; init; }
    public required ReconciliationStatus ReconciliationStatus { get; init; }
}

/// <summary>Loại sự kiện đếm đơn. Là một phần của con trỏ keyset: chỉ thêm ở cuối.</summary>
public enum OrderCountKind
{
    Created = 0,
    Cancelled = 1,
    Returned = 2
}

public sealed class GetOrderCountEventsInput
{
    /// <summary>GỒM; <c>Kind</c> phải <c>Utc</c>.</summary>
    public required DateTime FromUtc { get; init; }

    /// <summary>KHÔNG gồm; <c>FromUtc &lt; ToUtc</c>.</summary>
    public required DateTime ToUtc { get; init; }

    /// <summary>Con trỏ = phần tử cuối trang trước; ba trường cùng có hoặc cùng trống.</summary>
    public DateTime? AfterRecordedAtUtc { get; init; }

    public Guid? AfterOrderId { get; init; }

    public OrderCountKind? AfterKind { get; init; }

    /// <summary>1..5000.</summary>
    public int PageSize { get; init; } = 5000;
}

public sealed class OrderCountEventPageDto
{
    public required IReadOnlyList<OrderCountEventDto> Items { get; init; }

    /// <summary><c>true</c> ⇒ gọi lại với con trỏ = phần tử cuối của <see cref="Items"/>.</summary>
    public required bool HasMore { get; init; }
}

public sealed class OrderCountEventDto
{
    public required Guid OrderId { get; init; }
    public required string ChannelCode { get; init; }
    public Guid? ChannelShopId { get; init; }
    public required OrderCountKind Kind { get; init; }

    /// <summary>Mốc nghiệp vụ (ngày gốc). Đơn tạo: <c>CreationTime</c> của đơn.</summary>
    public required DateTime OccurredAtUtc { get; init; }

    /// <summary>Mốc hệ thống ghi nhận: <c>CreationTime</c> của đơn hoặc của dòng lịch sử.</summary>
    public required DateTime RecordedAtUtc { get; init; }
}

public sealed class OrderRefundReportDto
{
    /// <summary>Trống = phiếu có dòng kết quả thành công mà không còn lần hoàn nào (`D-748`).</summary>
    public required Guid? RefundId { get; init; }

    public required Guid ReturnId { get; init; }

    /// <summary>Trống = không đọc được phiếu trả (`D-749`).</summary>
    public required Guid? OrderId { get; init; }

    /// <summary>Trống = không đọc được đơn (`D-750`), hoặc không đọc được phiếu.</summary>
    public required string? ChannelCode { get; init; }

    public Guid? ChannelShopId { get; init; }
    public required decimal Amount { get; init; }

    /// <summary>Trống chỉ khi 0 lần hoàn VÀ không đọc được phiếu.</summary>
    public required string? Currency { get; init; }

    /// <summary>Trống (cùng <see cref="RecordedAtUtc"/>) = khoản hoàn sai dữ liệu: bên gọi PHẢI ném.</summary>
    public DateTime? OccurredAtUtc { get; init; }

    public DateTime? RecordedAtUtc { get; init; }
}
