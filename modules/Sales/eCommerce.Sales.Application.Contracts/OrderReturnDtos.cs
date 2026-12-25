using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Dtos;

namespace eCommerce.Sales.Dtos;

/// <summary>🆕 `S14` — một **phiếu trả hàng** (`SAL-006`).</summary>
public class OrderReturnDto
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }

    /// <summary>Số của đơn gốc; `null` = không đọc được đơn.</summary>
    public string? OrderNumber { get; set; }

    /// <summary>Lúc tạo phiếu.</summary>
    public DateTime CreationTime { get; set; }

    public string ReturnNumber { get; set; } = default!;
    public string ChannelCode { get; set; } = default!;
    public string Status { get; set; } = default!;
    public string GoodsStatus { get; set; } = default!;

    /// <summary>Trục **tiền**: `NotRequired` · `Pending` · `Processing` · `Succeeded` · `Failed` · `Unknown`.</summary>
    public string RefundStatus { get; set; } = default!;

    public string ReasonCode { get; set; } = default!;
    public string? ReasonText { get; set; }
    public Guid WarehouseId { get; set; }
    public string RefundMethod { get; set; } = default!;
    public decimal RefundedAmount { get; set; }

    /// <summary>Số đề nghị hoàn của phiếu (đã gồm thuế) — trần của mọi lần hoàn cộng lại.</summary>
    public decimal RefundProposedAmount { get; set; }

    /// <summary>Phần thuế nằm trong <see cref="RefundProposedAmount"/>.</summary>
    public decimal TaxRefundedAmount { get; set; }

    /// <summary>Số lần hoàn gần nhất; `null` = chưa hoàn lần nào ⇒ lần kế tiếp gửi `1`.</summary>
    public int? LastRefundAttemptNo { get; set; }

    public string RefundCurrency { get; set; } = default!;
    public long Version { get; set; }
    public DateTime? ReceivedAtUtc { get; set; }

    /// <summary>Đợt nhận hàng gần nhất đã ghi; `null` = chưa nhận đợt nào ⇒ đợt kế tiếp gửi `1`.</summary>
    public int? LastReceiptRevision { get; set; }

    /// <summary>Chỉ có nghĩa ở kết quả **tạo phiếu**: `true` = khoá chống trùng đã dùng, đây là phiếu cũ.</summary>
    public bool AlreadyExists { get; set; }

    /// <summary>Cờ hoàn qua cổng của shop. `false` ⇒ ẩn nút hoàn qua cổng.</summary>
    public bool GatewayRefundEnabled { get; set; }

    /// <summary>
    /// `true` = cổng đã từ chối phiếu này đủ `Returns.MaxRefundAttempts` lần: chỉ còn hoàn tay. Không nói gì về cờ
    /// <see cref="GatewayRefundEnabled"/> hay trạng thái tiền của phiếu.
    /// </summary>
    public bool GatewayRefundAttemptsExhausted { get; set; }

    public List<OrderReturnLineDto> Lines { get; set; } = new();

    /// <summary>Mọi lần hoàn của phiếu, theo số lần tăng dần.</summary>
    public List<OrderRefundDto> Refunds { get; set; } = new();
}

/// <summary>Một lần hoàn tiền của phiếu trả.</summary>
public class OrderRefundDto
{
    public Guid Id { get; set; }
    public int AttemptNo { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = default!;

    /// <summary>`Processing` · `Succeeded` · `Failed` · `Unknown`.</summary>
    public string Status { get; set; } = default!;

    /// <summary>`Manual` = hoàn tay · `Original` = qua cổng.</summary>
    public string Method { get; set; } = default!;

    public string? ProviderCode { get; set; }

    /// <summary>`null` ở lần qua cổng đã thành công = cổng không trả mã hoàn.</summary>
    public string? ProviderRefundId { get; set; }

    /// <summary>Số chứng từ của lần **hoàn tay**; lần qua cổng luôn `null`.</summary>
    public string? EvidenceReference { get; set; }

    public string? FailureCode { get; set; }
    public DateTime OccurredAtUtc { get; set; }
}

/// <summary>Một dòng nhật ký chuyển trạng thái của phiếu trả.</summary>
public class OrderReturnHistoryDto
{
    public Guid Id { get; set; }

    /// <summary>`Lifecycle` · `Goods` · `Refund`.</summary>
    public string Axis { get; set; } = default!;

    /// <summary>Tên trạng thái của trục <see cref="Axis"/>, cùng chuỗi với trường tương ứng của phiếu.</summary>
    public string FromStatus { get; set; } = default!;

    public string ToStatus { get; set; } = default!;
    public string ActorType { get; set; } = default!;
    public Guid? ActorId { get; set; }
    public string ReasonCode { get; set; } = default!;
    public string? ReasonText { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
    public long VersionAfter { get; set; }
    public DateTime OccurredAtUtc { get; set; }
}

/// <summary>Lọc + phân trang danh sách phiếu trả. Thứ tự cố định: mới nhất trước.</summary>
public class OrderReturnListInput
{
    private int _page = 1;
    private int _pageSize = 20;

    /// <summary>Trang **1-based** (mặc định 1).</summary>
    public int Page
    {
        get => _page;
        set => _page = value < 1 ? 1 : value;
    }

    /// <summary>Cỡ trang — trần 200, ngoài khoảng thì về mặc định 20.</summary>
    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value is < 1 or > 200 ? 20 : value;
    }

    public Guid? OrderId { get; set; }

    /// <summary>Tên trạng thái vòng đời (`Requested`, `Approved`…); bỏ trống = tất cả. Tên lạ ⇒ lỗi validation.</summary>
    public string? Status { get; set; }

    /// <summary>Tên trạng thái hàng; như <see cref="Status"/>.</summary>
    public string? GoodsStatus { get; set; }

    /// <summary>Tên trạng thái tiền; như <see cref="Status"/>.</summary>
    public string? RefundStatus { get; set; }

    /// <summary>Lọc theo ngày **tạo phiếu** (UTC), tính cả hai đầu.</summary>
    public DateTime? FromUtc { get; set; }

    public DateTime? ToUtc { get; set; }
}

public class OrderReturnLineDto
{
    public Guid Id { get; set; }
    public Guid OrderLineId { get; set; }
    public string Sku { get; set; } = default!;
    public int Quantity { get; set; }
    public int ReceivedQuantity { get; set; }
    public string Disposition { get; set; } = default!;
    public decimal RefundAmount { get; set; }

    /// <summary>Phần thuế nằm trong <see cref="RefundAmount"/>; `null` = phiếu cũ sai tiền, không tách được.</summary>
    public decimal? TaxAmount { get; set; }

    /// <summary>Số đã mua của dòng đơn, chụp lúc tạo phiếu.</summary>
    public int OrderLineQuantity { get; set; }
}

public class CreateOrderReturnInput
{
    public Guid OrderId { get; set; }

    /// <summary>Kho **nhận hàng hoàn** (bắt buộc).</summary>
    public Guid WarehouseId { get; set; }

    /// <summary>Mã lý do **ĐÓNG** (`SAL-006` BR-014) — không nhận văn bản tự do.</summary>
    [Required]
    [StringLength(64)]
    public string ReasonCode { get; set; } = default!;

    [StringLength(512)]
    public string? ReasonText { get; set; }

    /// <summary>🔒 Khoá chống trùng của yêu cầu tạo phiếu (`XC-002` BR-003) — **bắt buộc**.</summary>
    [Required]
    [StringLength(256)]
    public string IdempotencyKey { get; set; } = default!;

    [Required]
    [MinLength(1)]
    public List<CreateOrderReturnLineInput> Lines { get; set; } = new();
}

public class CreateOrderReturnLineInput
{
    public Guid OrderLineId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Số lượng trả phải ≥ 1.")]
    public int Quantity { get; set; }
}

public class ReceiveOrderReturnInput
{
    /// <summary>
    /// Số đợt nhận = `LastReceiptRevision + 1` (`D-137`). Thiếu hoặc sai ⇒ NÉM `Sales:0010` ở tầng miền, **không** gắn
    /// `[Range]`: mọi nhánh sai của số đợt phải ra cùng một mã (`D-654`).
    /// </summary>
    public int ReceiptRevision { get; set; }

    [Required]
    [MinLength(1)]
    public List<ReceiveOrderReturnLineInput> Lines { get; set; } = new();
}

public class ReceiveOrderReturnLineInput
{
    public Guid ReturnLineId { get; set; }

    /// <summary>Số đã nhận **luỹ kế** sau đợt này (không phải số của riêng đợt); không được giảm.</summary>
    [Range(0, int.MaxValue)]
    public int ReceivedQuantity { get; set; }

    /// <summary>`Restock` · `Damaged` · `ReturnToSupplier` — **bắt buộc** khi đã nhận hàng, không đổi được ở đợt sau.</summary>
    public string Disposition { get; set; } = default!;
}

/// <summary>Lý do cho thao tác từ chối/huỷ phiếu — **bắt buộc** (`SAL-006` BR-008).</summary>
public class LyDoTraHangInput
{
    [Required]
    [StringLength(512, MinimumLength = 3)]
    public string LyDo { get; set; } = default!;
}

/// <summary>Ghi nhận **đã hoàn tiền** (thủ công) — `Q4`: chỉ ghi nhận, không gọi cổng.</summary>
public class GhiNhanHoanTienInput
{
    /// <summary>
    /// Số lần hoàn = `LastRefundAttemptNo + 1`. Thiếu hoặc sai ⇒ NÉM `Sales:0010` ở tầng miền, **không** gắn `[Range]`: mọi nhánh sai
    /// phải ra cùng một mã.
    /// </summary>
    public int AttemptNo { get; set; }

    /// <summary>
    /// Số chứng từ (uỷ nhiệm chi, biên nhận) — bắt buộc. **Không** gắn `[Required]`: thiếu phải ra `Return:0013`, không phải lỗi
    /// validation chung.
    /// </summary>
    [StringLength(eCommerce.Orders.SalesConsts.DoDaiChungTuHoanTien)]
    public string? EvidenceReference { get; set; }

    [Range(0.01, double.MaxValue, ErrorMessage = "Số tiền hoàn phải lớn hơn 0.")]
    public decimal SoTien { get; set; }
}

/// <summary>Hoàn tiền **qua cổng thanh toán** của giao dịch gốc.</summary>
public class HoanQuaCongInput
{
    /// <summary>Như <see cref="GhiNhanHoanTienInput.AttemptNo"/>: bấm hai lần thì lần sau NÉM `Sales:0010`, không gửi lệnh hoàn thứ hai.</summary>
    public int AttemptNo { get; set; }

    [Range(0.01, double.MaxValue, ErrorMessage = "Số tiền hoàn phải lớn hơn 0.")]
    public decimal SoTien { get; set; }
}

/// <summary>"Chốt tiền hoàn": không trả thêm nữa. Lý do bắt buộc, thiếu ⇒ `Sales:0010` ở tầng miền.</summary>
public class ChotTienHoanInput
{
    [StringLength(512)]
    public string? LyDo { get; set; }
}
