using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Dtos;

namespace eCommerce.Loyalty;

// ══════════════════════════════════════════════════════════════════════════════════════════════════
// DTO của `ILoyaltyAppService` — lượt ① (đọc). Điểm là `decimal` (BR-001, `numeric(18,2)`); thời điểm UTC (`…Utc`).
// 🔒 Enum lưu DB (`LoyaltyLedgerEntryType`/`LoyaltyAccountStatus`/`LoyaltyAdjustmentStatus`) lộ ra dạng CHUỖI TÊN — Contracts
// không tham chiếu `Loyalty.Domain` (arch §2) và FE dựa vào `schema.d.ts` sinh từ OpenAPI.
// ══════════════════════════════════════════════════════════════════════════════════════════════════

/// <summary>Kết quả `GET balance` (SRS §6.1/§10). **Không** có `debt` (`D-114` P13).</summary>
public sealed class LoyaltyBalanceDto
{
    public Guid CustomerId { get; set; }

    /// <summary>**Điểm tích luỹ** = `Customer.Points` (sổ khách, nguồn duy nhất — `D-45` ①). **Không** phải số dư khả dụng (xem `preview.maxRedeemable`).</summary>
    public decimal Balance { get; set; }

    /// <summary>Đã có `LoyAccounts` cho khách chưa. `false` ⇒ trạng thái rỗng bình thường ("chưa có điểm"), **không** phải lỗi (SRS §10).</summary>
    public bool HasAccount { get; set; }

    /// <summary>Tên `LoyaltyAccountStatus` (`Active`/`Suspended`/`Closed`); `null` khi <see cref="HasAccount"/> = `false`.</summary>
    public string? Status { get; set; }

    /// <summary>Σ `RemainingAmount` các lô **chưa hết hạn** sẽ hết hạn trong <see cref="ExpiringSoonWindowDays"/> ngày tới. `0` khi tenant không đặt hạn.</summary>
    public decimal ExpiringSoon { get; set; }

    /// <summary>Cửa sổ "sắp hết hạn" (ngày) dùng để tính <see cref="ExpiringSoon"/> — để UI ghi nhãn đúng.</summary>
    public int ExpiringSoonWindowDays { get; set; }
}

/// <summary>Đầu vào `GET ledger`: phân trang ABP + `customerId` (admin/CSKH — `D-493` (2)(c)). `Sorting` chỉ nhận `OccurredAtUtc [asc|desc]` (mặc định `desc`).</summary>
public class GetLoyaltyLedgerInput : PagedAndSortedResultRequestDto
{
    public Guid CustomerId { get; set; }
}

/// <summary>Một bút toán nhật ký (SRS §10 "Bảng lịch sử điểm"). **Không** có `RuleId` (không hiện cho khách).</summary>
public sealed class LoyaltyLedgerEntryDto
{
    public Guid Id { get; set; }
    public Guid AccountId { get; set; }
    public Guid CustomerId { get; set; }

    /// <summary>Tên `LoyaltyLedgerEntryType`: `Earn`/`Redeem`/`VoidRedeem`/`Reversal`/`Expire`/`Adjust`.</summary>
    public string EntryType { get; set; } = default!;

    /// <summary>Có dấu theo `EntryType` (`Earn`/`VoidRedeem` &gt; 0, `Redeem`/`Expire` &lt; 0, …).</summary>
    public decimal AmountDelta { get; set; }

    /// <summary>Ảnh chụp `Customer.Points` **sau chứng từ** (không phải số dư chạy — `D-499` Q2): UI **không** suy số dư bằng cộng dồn `AmountDelta`.</summary>
    public decimal BalanceAfter { get; set; }

    public string ReferenceType { get; set; } = default!;
    public string ReferenceId { get; set; } = default!;
    public DateTime OccurredAtUtc { get; set; }
    public string? Note { get; set; }
}

/// <summary>
/// Đầu vào `POST preview`. SRS §6.1 ghi `{ orderAmount, currency }`; thêm **`customerId`** (additive — preview phải biết tính cho khách nào;
/// không có storefront để suy khách từ tài khoản đăng nhập, `D-06`). `docDeviation` đã báo.
/// </summary>
public class PreviewRedeemDto
{
    public Guid CustomerId { get; set; }

    /// <summary>Giá trị đơn (&gt;= 0), tiền VND. Hiện chỉ để kiểm hợp lệ — xem <see cref="RedeemPreviewDto.MaxRedeemPercentOfOrder"/>.</summary>
    [Range(typeof(decimal), "0", "1000000000000000")]
    public decimal OrderAmount { get; set; }

    /// <summary>Mã tiền tệ; hiện chỉ `VND` (khác ⇒ `eCommerce:Kernel:Money:0001`/400, không tự quy đổi — T2).</summary>
    [Required]
    [StringLength(3, MinimumLength = 3)]
    public string Currency { get; set; } = "VND";
}

/// <summary>
/// Kết quả `POST preview`.
/// 🚨 `MaxRedeemable` = **số dư khả dụng** (Σ lô chưa hết hạn, `Floor2`) — **chưa** áp trần `MaxRedeemPercentOfOrder`: trần đó là % **giá trị tiền**
/// của đơn nên cần tỉ lệ điểm→tiền mà `D-492` (1) hoãn tới `ACC-001`; `Loyalty` không được đặt hằng tỉ lệ. Hai tham số của rule trả kèm để bên gọi áp.
/// </summary>
public sealed class RedeemPreviewDto
{
    public Guid CustomerId { get; set; }

    /// <summary>Số điểm tối đa dùng được theo **số dư khả dụng** (xem ghi chú của lớp).</summary>
    public decimal MaxRedeemable { get; set; }

    /// <summary>`Customer.Points` (điểm tích luỹ) — để UI hiện cạnh `MaxRedeemable` (hai số **khác nghĩa**, SRS §10).</summary>
    public decimal Balance { get; set; }

    /// <summary>Số điểm tối thiểu cho một lần tiêu của rule hiệu lực (`BR-015` — đọc từ dữ liệu, không hard-code).</summary>
    public decimal MinRedeemAmount { get; set; }

    /// <summary>% tối đa giá trị đơn được trả bằng điểm (`0…100`) của rule hiệu lực — **chưa** quy ra điểm (xem ghi chú của lớp).</summary>
    public int MaxRedeemPercentOfOrder { get; set; }
}

/// <summary>Đầu vào `GET adjustments`: phân trang ABP + lọc. `Sorting` chỉ nhận `CreationTime [asc|desc]` (mặc định `desc`).</summary>
public class GetLoyaltyAdjustmentsInput : PagedAndSortedResultRequestDto
{
    /// <summary>Lọc theo tên `LoyaltyAdjustmentStatus` (`PendingApproval`/`Approved`/`Rejected`/`Applied`/`Cancelled`); bỏ trống = tất cả.</summary>
    [RegularExpression("^(PendingApproval|Approved|Rejected|Applied|Cancelled)$")]
    public string? Status { get; set; }

    /// <summary>Lọc theo khách; bỏ trống = tất cả khách của tenant.</summary>
    public Guid? CustomerId { get; set; }
}

/// <summary>Một yêu cầu điều chỉnh điểm (SRS §6.1 `LoyaltyAdjustmentRequestDto`, §5.2 hàng 7).</summary>
public sealed class LoyaltyAdjustmentRequestDto
{
    public Guid Id { get; set; }
    public Guid AccountId { get; set; }
    public Guid CustomerId { get; set; }

    /// <summary>Có dấu (`+` cộng / `−` trừ), `&lt;&gt; 0`.</summary>
    public decimal Amount { get; set; }

    public string Reason { get; set; } = default!;
    public string TicketId { get; set; } = default!;

    /// <summary>Tên `LoyaltyAdjustmentStatus`.</summary>
    public string Status { get; set; } = default!;

    public Guid RequestedBy { get; set; }
    public Guid? DecidedBy { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? DecidedAtUtc { get; set; }
    public DateTime? AppliedAtUtc { get; set; }
}

/// <summary>
/// Kết quả `GET reconciliation` (SRS §10 "Tab đối soát"). `customerId` có ⇒ đúng **một** dòng; bỏ trống ⇒ quét tối đa
/// <see cref="CustomersChecked"/> tài khoản của tenant (trần cố định trong app service) và <see cref="Items"/> **chỉ** gồm dòng lệch.
/// </summary>
public sealed class LoyaltyReconciliationDto
{
    /// <summary>Khách được hỏi (echo); `null` = quét tenant.</summary>
    public Guid? CustomerId { get; set; }

    /// <summary>Σ `Customer.Points` của các khách đã kiểm (qua `ICustomerDirectory`).</summary>
    public decimal PointsFromDirectory { get; set; }

    /// <summary>Σ `RemainingAmount` **mọi** lô của các khách đã kiểm — **gồm** lô đã hết hạn chưa quét (NFR-003).</summary>
    public decimal PointsFromLots { get; set; }

    /// <summary>`PointsFromDirectory − PointsFromLots`; `!= 0` ⇒ UI tô đỏ + cảnh báo, **không** có nút sửa/tạo ticket (`D-502` Q2; **không** sửa tay số dư).</summary>
    public decimal Difference { get; set; }

    /// <summary>Số khách đã kiểm.</summary>
    public int CustomersChecked { get; set; }

    /// <summary>`true` ⇒ còn tài khoản chưa quét (chạm trần) — kết quả chỉ phản ánh phần đã quét.</summary>
    public bool Truncated { get; set; }

    /// <summary>`customerId` có ⇒ đúng 1 dòng (dù lệch hay không); không ⇒ chỉ các dòng `Difference != 0`.</summary>
    public List<LoyaltyReconciliationItemDto> Items { get; set; } = new();
}

/// <summary>Một khách trong đối soát.</summary>
public sealed class LoyaltyReconciliationItemDto
{
    public Guid CustomerId { get; set; }
    public decimal PointsFromDirectory { get; set; }
    public decimal PointsFromLots { get; set; }
    public decimal Difference { get; set; }
}
