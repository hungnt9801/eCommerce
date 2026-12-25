using eCommerce.Kernel.Money;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace eCommerce.Orders;

/// <summary>🆕 **`S14`** — vòng đời **phiếu trả hàng** (`SAL-006` §3).</summary>
public enum ReturnLifecycleStatus
{
    Requested = 0,
    Approved = 1,
    Rejected = 2,
    Cancelled = 3,
    Received = 4,
    Closed = 5
}

/// <summary>🆕 **`S14`** — trạng thái **hàng hoàn** (trục thứ hai của phiếu, `SAL-006` §3).</summary>
public enum ReturnGoodsStatus
{
    Awaiting = 0,
    PartiallyReceived = 1,
    Received = 2,
    Waived = 3,
    NotReturned = 4
}

/// <summary>🆕 **`S14`** — cách hoàn tiền. 📌 `Q4` = **chỉ ghi nhận**: `Manual` + `RefundedAmount` do kế toán
/// ghi kèm chứng từ; **không** tự gọi cổng (gọi cổng là slice riêng có duyệt).</summary>
public enum ReturnRefundMethod
{
    Original = 0,
    Manual = 1,
    None = 2
}

/// <summary>`SAL-006` §3.3 — trục **tiền** của phiếu (thứ ba). Lưu DB: **chỉ thêm ở cuối**.</summary>
public enum ReturnRefundStatus
{
    NotRequired = 0,
    Pending = 1,
    Processing = 2,
    Succeeded = 3,
    Failed = 4,
    Unknown = 5
}

/// <summary>Bảng cạnh **duy nhất** của <see cref="ReturnRefundStatus"/> (`SAL-006-arch` §5.4).
/// `NotRequired` và `Succeeded` hấp thụ.</summary>
public static class ReturnRefundStateMachine
{
    private static readonly HashSet<(ReturnRefundStatus Tu, ReturnRefundStatus Den)> Canh =
    [
        (ReturnRefundStatus.Pending, ReturnRefundStatus.Processing),
        (ReturnRefundStatus.Failed, ReturnRefundStatus.Processing),
        (ReturnRefundStatus.Processing, ReturnRefundStatus.Succeeded),
        (ReturnRefundStatus.Processing, ReturnRefundStatus.Pending),
        (ReturnRefundStatus.Processing, ReturnRefundStatus.Failed),
        (ReturnRefundStatus.Processing, ReturnRefundStatus.Unknown),
        (ReturnRefundStatus.Unknown, ReturnRefundStatus.Succeeded),
        (ReturnRefundStatus.Unknown, ReturnRefundStatus.Failed),
        (ReturnRefundStatus.Unknown, ReturnRefundStatus.Pending),
        // Từ chối/huỷ phiếu và "chốt tiền hoàn" (`AQ3`).
        (ReturnRefundStatus.Pending, ReturnRefundStatus.NotRequired),
        (ReturnRefundStatus.Pending, ReturnRefundStatus.Succeeded),
        (ReturnRefundStatus.Failed, ReturnRefundStatus.NotRequired),
        (ReturnRefundStatus.Failed, ReturnRefundStatus.Succeeded)
    ];

    public static bool CoCanh(ReturnRefundStatus tu, ReturnRefundStatus den) => Canh.Contains((tu, den));
}

/// <summary>🆕 **`S14`** — cách xử lý hàng nhận về (chỉ đặt sau khi **đã nhận**).</summary>
public enum ReturnDisposition
{
    Unset = 0,
    Restock = 1,
    Damaged = 2,
    ReturnToSupplier = 3
}

/// <summary>
/// 🆕 **`S14` — PHIẾU TRẢ HÀNG (RMA)** (`OrdReturns`) — `SAL-006`.
///
/// 🚨 **BA TRỤC ĐỘC LẬP:** `ReturnLifecycleStatus` (thủ tục), `ReturnGoodsStatus` (hàng đã về chưa) và
/// `ReturnRefundStatus` (tiền đã hoàn chưa).
/// 📌 Gộp làm một là mất khả năng trả lời *"phiếu đã duyệt nhưng hàng chưa về"* — đúng trạng thái vận hành
/// phổ biến nhất, và là chỗ **không được** hoàn tiền / **không được** hoàn kho.
///
/// 🔒 **BẤT BIẾN:** mọi chuyển trạng thái **NÉM** `BusinessException` khi sai guard (`D12` — cấm no-op im lặng);
/// `RefundedAmount ≤ Σ dòng`: phiếu không giữ dòng nên tầng dịch vụ tính Σ rồi truyền vào.
/// </summary>
public class OrderReturn : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid OrderId { get; protected set; }

    /// <summary>Mã phiếu `RT-yyyyMMdd-N` — **unique** theo tenant (`NULLS NOT DISTINCT`).</summary>
    public string ReturnNumber { get; protected set; } = default!;

    /// <summary>Copy từ `Order.ChannelCode` — **không** nhận từ client (chống giả mạo đối soát).</summary>
    public string ChannelCode { get; protected set; } = default!;

    public ReturnLifecycleStatus Status { get; protected set; } = ReturnLifecycleStatus.Requested;

    public ReturnGoodsStatus GoodsStatus { get; protected set; } = ReturnGoodsStatus.Awaiting;

    public string ReasonCode { get; protected set; } = default!;

    public string? ReasonText { get; protected set; }

    public Guid WarehouseId { get; protected set; }

    public ReturnRefundMethod RefundMethod { get; protected set; } = ReturnRefundMethod.None;

    /// <summary>Σ tiền **đã ghi nhận** hoàn của phiếu (ghi tay ở slice này — xem `Q4`).</summary>
    public decimal RefundedAmount { get; protected set; }

    public string RefundCurrency { get; protected set; } = "VND";

    public ReturnRefundStatus RefundStatus { get; protected set; } = ReturnRefundStatus.NotRequired;

    /// <summary>Σ thuế nằm trong số đề nghị hoàn của phiếu.</summary>
    public decimal TaxRefundedAmount { get; protected set; }

    /// <summary>Số đợt nhận hàng gần nhất đã áp (`D-137`); `null` = chưa nhận đợt nào.</summary>
    public int? LastReceiptRevision { get; protected set; }

    /// <summary>Người **yêu cầu trả**, ghi một lần lúc tạo. Người thao tác về sau nằm ở `OrdReturnHistory`.</summary>
    public string RequestedByActorType { get; protected set; } = default!;

    public Guid? RequestedByActorId { get; protected set; }

    /// <summary>Khoá chống trùng yêu cầu tạo phiếu (`XC-002` BR-005) — **unique** `(TenantId, IdempotencyKey)`.</summary>
    public string IdempotencyKey { get; protected set; } = default!;

    /// <summary>SHA-256 payload canonical — phát hiện **dùng lại khoá với nội dung khác** (`Messaging:0001`).</summary>
    public string PayloadHash { get; protected set; } = default!;

    /// <summary>Bộ đếm của **phiếu** — mỗi chuyển trạng thái +1 (dùng cho `AggregateVersion` của ETO).</summary>
    public long Version { get; protected set; }

    public string CorrelationId { get; protected set; } = string.Empty;

    public DateTime? ReceivedAtUtc { get; protected set; }

    public DateTime? ClosedAtUtc { get; protected set; }

    /// <summary>Còn mở (chưa đóng/huỷ/từ chối) — chỉ phiếu còn mở mới nhận hàng/hoàn tiền.</summary>
    public bool ConMo => Status is ReturnLifecycleStatus.Requested or ReturnLifecycleStatus.Approved
        or ReturnLifecycleStatus.Received;

    /// <summary>Trục hàng cho phép **đóng** phiếu.</summary>
    public bool HangDaXong => GoodsStatus is ReturnGoodsStatus.Received or ReturnGoodsStatus.Waived;

    protected OrderReturn() { }

    public OrderReturn(
        Guid id,
        Guid orderId,
        string returnNumber,
        string channelCode,
        Guid warehouseId,
        string reasonCode,
        string? reasonText,
        string idempotencyKey,
        string payloadHash,
        string requestedByActorType,
        Guid? requestedByActorId,
        string refundCurrency = "VND",
        string? correlationId = null) : base(id)
    {
        if (orderId == Guid.Empty)
        {
            throw Loi("Thiếu `OrderId` — phiếu trả **luôn** thuộc một đơn.");
        }

        if (string.IsNullOrWhiteSpace(returnNumber))
        {
            throw Loi("Thiếu `ReturnNumber`.");
        }

        if (string.IsNullOrWhiteSpace(channelCode))
        {
            throw Loi("Thiếu `ChannelCode` (phải copy từ đơn).");
        }

        if (warehouseId == Guid.Empty)
        {
            throw Loi("Thiếu `WarehouseId` — kho nhận hàng hoàn.");
        }

        // 📌 `ReasonCode` là **mã đóng**, không phải văn bản tự do (`BR-014`): lý do tự do không đếm/so sánh được
        // và dễ chứa PII (số điện thoại, địa chỉ) ⇒ `XC-005` BR-005.
        if (string.IsNullOrWhiteSpace(reasonCode))
        {
            throw Loi("Thiếu `ReasonCode` (lý do trả hàng phải là MÃ ĐÓNG, không phải văn bản tự do).");
        }

        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            throw Loi("Thiếu `IdempotencyKey` — biên vào tạo phiếu **bắt buộc** idempotent (`XC-002` BR-004).");
        }

        OrderId = orderId;
        ReturnNumber = returnNumber.Trim();
        ChannelCode = channelCode.Trim();
        WarehouseId = warehouseId;
        ReasonCode = reasonCode.Trim();
        ReasonText = string.IsNullOrWhiteSpace(reasonText) ? null : reasonText.Trim();
        IdempotencyKey = idempotencyKey.Trim();
        PayloadHash = payloadHash;
        RequestedByActorType = requestedByActorType;
        RequestedByActorId = requestedByActorId;
        RefundCurrency = refundCurrency;
        CorrelationId = correlationId ?? string.Empty;
    }

    private BusinessException Loi(string lyDo)
        => new BusinessException(SalesErrorCodes.PhieuTraKhongHopLe).WithData("lyDo", lyDo).WithData("returnId", Id);

    /// <summary>`Requested → Approved` (`BR-008`). **NÉM** nếu không ở `Requested`.</summary>
    public void Duyet(string actorType, Guid? actorId)
    {
        if (Status != ReturnLifecycleStatus.Requested)
        {
            throw Loi("Chỉ phiếu `Requested` mới duyệt được.").WithData("status", Status.ToString());
        }

        Status = ReturnLifecycleStatus.Approved;
        Version++;
    }

    /// <summary>`Requested → Rejected`. **NÉM** nếu không ở `Requested`. `BR-008`: phải có lý do.</summary>
    public void TuChoi(string actorType, Guid? actorId, string lyDo)
    {
        if (Status != ReturnLifecycleStatus.Requested)
        {
            throw Loi("Chỉ phiếu `Requested` mới từ chối được.").WithData("status", Status.ToString());
        }

        if (string.IsNullOrWhiteSpace(lyDo))
        {
            throw Loi("Từ chối phiếu trả **bắt buộc** có lý do.");
        }

        KiemTienChuaRa();

        ReasonText = lyDo.Length > 512 ? lyDo[..512] : lyDo;
        Status = ReturnLifecycleStatus.Rejected;
        KhongPhaiHoanNua();
        Version++;
    }

    /// <summary>`Requested|Approved → Cancelled` (khách/đơn huỷ). 🚨 **Cấm** huỷ khi **đã nhận hàng**.</summary>
    public void Huy(string actorType, Guid? actorId, string lyDo)
    {
        if (Status is ReturnLifecycleStatus.Rejected or ReturnLifecycleStatus.Cancelled or ReturnLifecycleStatus.Closed)
        {
            throw Loi("Phiếu đã kết thúc ⇒ không huỷ được.").WithData("status", Status.ToString());
        }

        if (GoodsStatus is ReturnGoodsStatus.Received or ReturnGoodsStatus.PartiallyReceived)
        {
            throw Loi("ĐÃ NHẬN HÀNG ⇒ không huỷ phiếu được (phải nhận lại đủ rồi đóng).");
        }

        if (string.IsNullOrWhiteSpace(lyDo))
        {
            throw Loi("Huỷ phiếu trả **bắt buộc** có lý do.");
        }

        KiemTienChuaRa();

        Status = ReturnLifecycleStatus.Cancelled;
        KhongPhaiHoanNua();
        Version++;
    }

    /// <summary>Chưa đồng nào ra khỏi shop và không có lần hoàn đang chạy.</summary>
    public bool ChuaChiTien
        => RefundStatus is ReturnRefundStatus.Pending or ReturnRefundStatus.NotRequired && RefundedAmount == 0m;

    /// <summary>
    /// `Awaiting → NotReturned` khi quá hạn gửi hàng (`SAL-006` §3.2 #4, `D-656`). Không đụng trục tiền, phiếu giữ `Approved` và chỉ
    /// huỷ được, nên phiếu đã chi tiền thì NÉM: đánh dấu nó là phiếu vừa không huỷ vừa không đóng được.
    /// </summary>
    public void DanhDauKhongGuiHang()
    {
        if (Status != ReturnLifecycleStatus.Approved || GoodsStatus != ReturnGoodsStatus.Awaiting || !ChuaChiTien)
        {
            throw Loi("Chỉ phiếu đã duyệt, chưa nhận gì và chưa hoàn đồng nào mới đánh dấu không gửi hàng được.")
                .WithData("status", Status.ToString()).WithData("goods", GoodsStatus.ToString())
                .WithData("refundStatus", RefundStatus.ToString());
        }

        GoodsStatus = ReturnGoodsStatus.NotReturned;
        Version++;
    }

    /// <summary>Đặt trục tiền **một lần**, ngay khi tạo phiếu: không có gì để hoàn ⇒ `NotRequired`,
    /// còn lại ⇒ `Pending` (kể cả đơn COD chưa thu — `AQ3`).</summary>
    /// <param name="tongThue">Σ thuế **nằm trong** <paramref name="tongDeNghi"/>.</param>
    public void KhoiTaoTienHoan(decimal tongDeNghi, decimal tongThue = 0m)
    {
        if (Status != ReturnLifecycleStatus.Requested || Version != 0 || RefundStatus != ReturnRefundStatus.NotRequired)
        {
            throw Loi("Trục tiền chỉ khởi tạo một lần, lúc tạo phiếu.");
        }

        TaxRefundedAmount = tongThue;

        if (tongDeNghi != 0m)
        {
            RefundStatus = ReturnRefundStatus.Pending;
        }
    }

    /// <summary>Từ chối/huỷ chỉ đi được khi chưa đồng nào ra (`Return:0012`).</summary>
    private void KiemTienChuaRa()
    {
        if (RefundedAmount > 0m
            || RefundStatus is not (ReturnRefundStatus.NotRequired or ReturnRefundStatus.Pending))
        {
            throw LoiTienChuaNgaNgu("Phiếu đã hoàn hoặc đang hoàn tiền ⇒ không từ chối/huỷ được.");
        }
    }

    /// <summary>Phiếu bị từ chối/huỷ thì rời danh sách "chờ hoàn". **Không** tăng `Version` riêng.</summary>
    private void KhongPhaiHoanNua()
    {
        if (RefundStatus == ReturnRefundStatus.Pending)
        {
            ChuyenTienHoan(ReturnRefundStatus.NotRequired);
        }
    }

    private void ChuyenTienHoan(ReturnRefundStatus moi)
    {
        if (!ReturnRefundStateMachine.CoCanh(RefundStatus, moi))
        {
            throw Loi("Trạng thái hoàn tiền không chuyển được.")
                .WithData("from", RefundStatus.ToString()).WithData("to", moi.ToString());
        }

        RefundStatus = moi;
    }

    private BusinessException LoiTienChuaNgaNgu(string lyDo)
        => new BusinessException(SalesErrorCodes.TienHoanChuaNgaNgu)
            .WithData("lyDo", lyDo).WithData("returnId", Id).WithData("refundStatus", RefundStatus.ToString());

    /// <summary>
    /// Ghi nhận **đã nhận hàng hoàn** và disposition cho từng dòng. **NÉM** nếu chưa `Approved`, hàng đã
    /// `NotReturned`/`Waived`, số lượng nhận không hợp lệ, hoặc chưa chọn disposition.
    ///
    /// 🚨 **`S14F` — `GoodsStatus` KHÔNG được suy từ `ketQua`:** `ketQua` chỉ là **tập con** các dòng của lần gọi,
    /// nên *"mọi dòng trong lần gọi đã đủ"* **không** đồng nghĩa *"cả phiếu đã về đủ"* (lỗi đã đo ở `SAL-006`
    /// §32.4 #1). Người gọi **bắt buộc** truyền `daNhanDuTatCaDong` đã tính trên **toàn bộ** dòng của phiếu.
    ///
    /// 📌 **Không** tự hoàn kho ở đây: bút toán kho do tầng dịch vụ tạo qua chứng từ `CustomerReturn`
    /// (slice riêng) — entity chỉ giữ **sự thật nghiệp vụ**.
    ///
    /// **Nhiều đợt** (`D-137`): số nhận gửi lên là **luỹ kế**, trả về phần **tăng thêm** của từng dòng để nhập kho.
    /// <paramref name="receiptRevision"/> phải là đợt kế tiếp; gửi lại đúng đợt vừa áp với đúng nội dung ⇒ trả danh sách
    /// **rỗng** và không đổi gì; mọi trường hợp khác NÉM. Đợt không tăng dòng nào cũng NÉM, nên rỗng chỉ có một nghĩa.
    /// Kiểm hết mọi dòng rồi mới ghi: NÉM giữa chừng không để lại dòng đã đổi.
    /// </summary>
    public IReadOnlyList<(OrderReturnLine Dong, int Delta)> NhanHang(
        string actorType,
        Guid? actorId,
        int receiptRevision,
        IReadOnlyCollection<(OrderReturnLine Dong, int SoLuongNhan, ReturnDisposition XuLy)> ketQua,
        bool daNhanDuTatCaDong,
        DateTime atUtc)
    {
        // Trước khi xét `Status`: đợt cuối đã đưa phiếu sang `Received`, gửi lại nó vẫn phải trả kết quả cũ.
        if (receiptRevision == LastReceiptRevision)
        {
            if (ketQua.Any(x => x.SoLuongNhan > 0) && ketQua.All(x => x.Dong.KhopSoDaNhan(x.SoLuongNhan, x.XuLy)))
            {
                return [];
            }

            throw LoiDotNhan("Đợt nhận này đã ghi với nội dung khác ⇒ tải lại phiếu rồi nhập đợt kế tiếp.", receiptRevision);
        }

        if (Status != ReturnLifecycleStatus.Approved)
        {
            throw Loi("Chỉ phiếu `Approved` mới ghi nhận hàng hoàn.").WithData("status", Status.ToString());
        }

        // `SAL-006` §3.2 #5: hai trạng thái này hấp thụ mà phiếu vẫn `Approved` (job quá hạn chỉ đổi trục hàng).
        if (GoodsStatus is ReturnGoodsStatus.NotReturned or ReturnGoodsStatus.Waived)
        {
            throw Loi("Phiếu không còn chờ hàng về ⇒ không ghi nhận hàng hoàn.").WithData("goods", GoodsStatus.ToString());
        }

        if (ketQua.Count == 0)
        {
            throw Loi("Không có dòng nào để ghi nhận.");
        }

        if (receiptRevision != (LastReceiptRevision ?? 0) + 1)
        {
            throw LoiDotNhan("Số đợt nhận phải là đợt kế tiếp của phiếu.", receiptRevision);
        }

        var phanTang = ketQua.Select(x => (x.Dong, Delta: x.Dong.TinhPhanTang(x.SoLuongNhan, x.XuLy))).ToList();

        if (phanTang.All(x => x.Delta == 0))
        {
            throw LoiDotNhan("Đợt nhận không có dòng nào tăng thêm ⇒ không ghi.", receiptRevision);
        }

        foreach (var (dong, soLuongNhan, xuLy) in ketQua)
        {
            dong.GhiNhanHang(soLuongNhan, xuLy);
        }

        LastReceiptRevision = receiptRevision;

        if (daNhanDuTatCaDong)
        {
            GoodsStatus = ReturnGoodsStatus.Received;
            Status = ReturnLifecycleStatus.Received;
            ReceivedAtUtc = atUtc;
        }
        else if (ketQua.Any(x => x.SoLuongNhan > 0) || GoodsStatus == ReturnGoodsStatus.PartiallyReceived)
        {
            // 📌 Giữ **đơn điệu**: một lần gọi toàn số 0 (no-op hợp lệ) không được kéo phiếu từ
            // `PartiallyReceived` về `Awaiting` — hàng đã về thì không "về lại".
            GoodsStatus = ReturnGoodsStatus.PartiallyReceived;
        }

        Version++;

        return phanTang;
    }

    private BusinessException LoiDotNhan(string lyDo, int receiptRevision)
        => Loi(lyDo).WithData("receiptRevision", receiptRevision).WithData("lastReceiptRevision", LastReceiptRevision ?? 0);

    /// <summary>
    /// Đóng phiếu (`→ Closed`). **NÉM** khi phiếu đã kết thúc, khi hàng chưa `Received`/`Waived`, hoặc khi tiền hoàn chưa ngã
    /// ngũ. Phiếu `NotReturned` chỉ huỷ được (`D-656`): đóng sẽ trừ doanh số của khách cho lô hàng chưa hề về.
    /// </summary>
    public void Dong(string actorType, Guid? actorId, DateTime atUtc)
    {
        if (Status is ReturnLifecycleStatus.Closed or ReturnLifecycleStatus.Rejected or ReturnLifecycleStatus.Cancelled)
        {
            throw Loi("Phiếu đã kết thúc ⇒ không đóng được.").WithData("status", Status.ToString());
        }

        if (!HangDaXong)
        {
            throw Loi(GoodsStatus == ReturnGoodsStatus.NotReturned
                    ? "Khách không gửi hàng về ⇒ phiếu chỉ huỷ được, không đóng được."
                    : "Hàng hoàn CHƯA về đủ ⇒ không đóng phiếu.")
                .WithData("goods", GoodsStatus.ToString());
        }

        if (RefundStatus is not (ReturnRefundStatus.Succeeded or ReturnRefundStatus.NotRequired))
        {
            throw LoiTienChuaNgaNgu("Tiền hoàn chưa ngã ngũ ⇒ không đóng phiếu.");
        }

        Status = ReturnLifecycleStatus.Closed;
        ClosedAtUtc = atUtc;
        Version++;
    }

    /// <summary>
    /// Phiếu còn mở và trục tiền đang ở `Pending`/`Failed`. Lần trước còn `Processing`/`Unknown` thì cấm cả hoàn lẫn chốt
    /// (`BR-SAL-006-010`): chưa biết tiền đã ra hay chưa.
    /// </summary>
    public void KiemTienConMo()
    {
        if (!ConMo)
        {
            throw Loi("Phiếu đã kết thúc ⇒ không hoàn hay chốt tiền.").WithData("status", Status.ToString());
        }

        if (!ReturnRefundStateMachine.CoCanh(RefundStatus, ReturnRefundStatus.Processing))
        {
            throw Loi("Phiếu không ở trạng thái chờ hoàn tiền.").WithData("refundStatus", RefundStatus.ToString());
        }
    }

    /// <summary>
    /// Phiếu chưa duyệt không hoàn (`D-681`) và khách không gửi hàng cũng không (`D-656`), bất kể thiết lập; còn lại hàng phải về
    /// đủ khi `Returns.RequireGoodsReceipt`. Không đặt phép "đã duyệt" vào <see cref="KiemTienConMo"/>: chốt tiền hoàn không chi tiền.
    /// </summary>
    public void KiemHangTruocKhiHoan(bool doiNhanDuHang)
    {
        if (Status == ReturnLifecycleStatus.Requested)
        {
            throw Loi("Phiếu chưa được duyệt ⇒ chưa hoàn tiền được.").WithData("status", Status.ToString());
        }

        if (GoodsStatus == ReturnGoodsStatus.NotReturned)
        {
            throw Loi("Khách không gửi hàng về ⇒ không hoàn tiền, phiếu chỉ huỷ được.").WithData("goods", GoodsStatus.ToString());
        }

        if (doiNhanDuHang && GoodsStatus != ReturnGoodsStatus.Received)
        {
            throw Loi("Hàng hoàn CHƯA về đủ ⇒ chưa hoàn tiền được.").WithData("goods", GoodsStatus.ToString());
        }
    }

    internal static Money LamTronTien(decimal soTien, string loaiTien)
        => new RoundHalfAwayFromZeroPolicy().Round(Money.Cua(soTien, Currency.FromCode(loaiTien)));

    /// <summary>
    /// Số tiền sẽ ghi, làm tròn về đơn vị nhỏ nhất của loại tiền (VND: đồng): số được so trần cũng là số được lưu. NÉM khi ra 0 hoặc
    /// vượt trần của phiếu (`Return:0007`). Không đổi gì.
    /// </summary>
    public decimal TinhSoHoan(decimal soTien, decimal tongDeNghi)
    {
        var soGhi = LamTronTien(soTien, RefundCurrency);

        if (!soGhi.IsPositive)
        {
            throw Loi("Số tiền hoàn phải > 0 (bản ghi hoàn 0 đồng không phải hoàn tiền).").WithData("soTien", soTien);
        }

        if (LamTronTien(RefundedAmount, RefundCurrency) + soGhi > LamTronTien(tongDeNghi, RefundCurrency))
        {
            throw new BusinessException(SalesErrorCodes.TraHangVuotSoHoan)
                .WithData("returnId", Id).WithData("soTien", soTien)
                .WithData("daHoan", RefundedAmount).WithData("tongDeNghi", tongDeNghi);
        }

        return soGhi.Amount;
    }

    /// <summary>
    /// "Chốt tiền hoàn" (`SAL-006` §3.3 #11): không hoàn thêm nữa. Chưa trả đồng nào ⇒ `NotRequired`, đã trả một phần ⇒ `Succeeded`.
    /// Không chi tiền nên không đòi hàng đã về.
    /// </summary>
    public void ChotTienHoan(string? lyDo)
    {
        KiemTienConMo();

        if (string.IsNullOrWhiteSpace(lyDo))
        {
            throw Loi("Chốt tiền hoàn **bắt buộc** có lý do.");
        }

        ChuyenTienHoan(RefundedAmount > 0m ? ReturnRefundStatus.Succeeded : ReturnRefundStatus.NotRequired);
        Version++;
    }

    /// <summary>
    /// Kế toán ghi nhận **đã hoàn tiền** (thủ công) — `Q4`: **chỉ ghi nhận**, không gọi cổng.
    /// Đi **hai cạnh** `→ Processing → Succeeded | Pending`, mỗi cạnh tăng `Version` một lần.
    /// </summary>
    /// <param name="tongDeNghi">Σ `RefundAmount` các dòng của phiếu — trần được hoàn.</param>
    public void GhiNhanHoanTien(decimal soTien, ReturnRefundMethod phuongThuc, decimal tongDeNghi)
    {
        KiemTienConMo();
        KiemHangTruocKhiHoan(doiNhanDuHang: false);     // phần theo thiết lập do dịch vụ kiểm
        var soGhi = TinhSoHoan(soTien, tongDeNghi);

        ChuyenTienHoan(ReturnRefundStatus.Processing);
        Version++;

        CongTienDaHoan(soGhi, phuongThuc, tongDeNghi);
        Version++;
    }

    /// <summary>Bắt đầu hoàn **qua cổng**: `Pending | Failed → Processing`. Chưa đồng nào ra; kết quả ghi bằng
    /// <see cref="GhiKetQuaHoanQuaCong"/>.</summary>
    public void BatDauHoanQuaCong()
    {
        KiemTienConMo();
        KiemHangTruocKhiHoan(doiNhanDuHang: false);     // phần theo thiết lập do dịch vụ kiểm
        ChuyenTienHoan(ReturnRefundStatus.Processing);
        Version++;
    }

    /// <summary>
    /// Ghi kết quả lần hoàn qua cổng đang `Processing`/`Unknown`. Cổng đã trả tiền ⇒ cộng <paramref name="soTien"/>, đủ thì
    /// `Succeeded`, còn thiếu thì `Pending`.
    /// </summary>
    /// <param name="soTien">Số của chính lần hoàn đó, đã làm tròn và kiểm trần lúc bắt đầu.</param>
    public void GhiKetQuaHoanQuaCong(OrderRefundStatus ketQua, decimal soTien, decimal tongDeNghi)
    {
        // Kiểm riêng: `Pending`/`Failed` cũng có cạnh sang `Succeeded` (chốt tiền hoàn), bảng cạnh không chặn được ca gọi nhầm.
        if (RefundStatus is not (ReturnRefundStatus.Processing or ReturnRefundStatus.Unknown))
        {
            throw Loi("Phiếu không chờ kết quả hoàn tiền của cổng.").WithData("refundStatus", RefundStatus.ToString());
        }

        switch (ketQua)
        {
            case OrderRefundStatus.Succeeded:
                CongTienDaHoan(soTien, ReturnRefundMethod.Original, tongDeNghi);
                break;
            case OrderRefundStatus.Failed:
                ChuyenTienHoan(ReturnRefundStatus.Failed);
                break;
            case OrderRefundStatus.Unknown:
                ChuyenTienHoan(ReturnRefundStatus.Unknown);
                break;
            default:
                throw Loi("Kết quả hoàn tiền không hợp lệ.").WithData("ketQua", ketQua.ToString());
        }

        Version++;
    }

    private void CongTienDaHoan(decimal soGhi, ReturnRefundMethod phuongThuc, decimal tongDeNghi)
    {
        RefundedAmount += soGhi;
        RefundMethod = phuongThuc;

        ChuyenTienHoan(LamTronTien(RefundedAmount, RefundCurrency) >= LamTronTien(tongDeNghi, RefundCurrency)
            ? ReturnRefundStatus.Succeeded
            : ReturnRefundStatus.Pending);
    }
}

/// <summary>🆕 **`S14`** — **MỘT DÒNG TRẢ** (`OrdReturnLines`) — bám đúng **một** dòng đơn (`SAL-006` §5.1).</summary>
public class OrderReturnLine : FullAuditedEntity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid ReturnId { get; protected set; }

    public Guid OrderLineId { get; protected set; }

    /// <summary>Copy từ dòng đơn (snapshot) — SKU trên đơn có thể đổi sau này.</summary>
    public string Sku { get; protected set; } = default!;

    public int Quantity { get; protected set; }

    /// <summary>Số đã mua của dòng đơn, chụp lúc tạo phiếu.</summary>
    public int OrderLineQuantitySnapshot { get; protected set; }

    /// <summary>Số đã trả/đang giữ của dòng đơn **trước** phiếu này.</summary>
    public int ReturnedBeforeQuantity { get; protected set; }

    /// <summary>Phần giảm giá cấp đơn phân bổ cho **cả dòng đơn**. `null` = phiếu cũ sai tiền (`AQ7`).</summary>
    public decimal? OrderDiscountAllocatedSnapshot { get; protected set; }

    /// <summary>Phần thuế cấp đơn phân bổ cho **cả dòng đơn**. `null` = phiếu cũ sai tiền (`AQ7`).</summary>
    public decimal? OrderTaxAllocatedSnapshot { get; protected set; }

    /// <summary>Dòng của **phiếu cũ sai tiền** (`AQ7`): `RefundAmount` tính theo công thức cũ, không dùng để hoàn hay đóng phiếu.</summary>
    public bool SaiTienKieuCu => OrderDiscountAllocatedSnapshot is null || OrderTaxAllocatedSnapshot is null;

    public int ReceivedQuantity { get; protected set; }

    public ReturnDisposition Disposition { get; protected set; } = ReturnDisposition.Unset;

    public decimal UnitPriceSnapshot { get; protected set; }

    public decimal DiscountAmountSnapshot { get; protected set; }

    public decimal TaxAmountSnapshot { get; protected set; }

    public decimal RefundAmount { get; protected set; }

    public Guid? LedgerEntryId { get; protected set; }

    protected OrderReturnLine() { }

    public OrderReturnLine(
        Guid id,
        Guid returnId,
        Guid orderLineId,
        string sku,
        int quantity,
        decimal unitPriceSnapshot,
        decimal discountAmountSnapshot,
        decimal taxAmountSnapshot,
        int orderLineQuantitySnapshot,
        int returnedBeforeQuantity,
        decimal orderDiscountAllocated = 0m,
        decimal orderTaxAllocated = 0m,
        string currency = "VND") : base(id)
    {
        if (quantity < 1)
        {
            throw new BusinessException(SalesErrorCodes.PhieuTraKhongHopLe)
                .WithData("lyDo", "Số lượng trả phải ≥ 1.").WithData("sku", sku).WithData("quantity", quantity);
        }

        ReturnId = returnId;
        OrderLineId = orderLineId;
        Sku = sku.Trim();
        Quantity = quantity;
        UnitPriceSnapshot = unitPriceSnapshot;
        DiscountAmountSnapshot = discountAmountSnapshot;
        TaxAmountSnapshot = taxAmountSnapshot;
        OrderLineQuantitySnapshot = orderLineQuantitySnapshot;
        ReturnedBeforeQuantity = returnedBeforeQuantity;
        OrderDiscountAllocatedSnapshot = orderDiscountAllocated;
        OrderTaxAllocatedSnapshot = orderTaxAllocated;

        RefundAmount = TinhTienHoan(currency).RefundAmount;
    }

    /// <summary>
    /// Tính tiền hoàn của dòng **từ snapshot** (`BR-SAL-006-005`), tách tiền hàng và thuế. NÉM với dòng của phiếu cũ
    /// sai tiền (chưa ghi phân bổ): coi `null` là 0 sẽ ra một số trông hợp lệ mà sai.
    /// </summary>
    public TienHoanDong TinhTienHoan(string currency)
    {
        if (OrderDiscountAllocatedSnapshot is not { } giamCapDon || OrderTaxAllocatedSnapshot is not { } thueCapDon)
        {
            throw new BusinessException(SalesErrorCodes.PhieuTraKhongHopLe)
                .WithData("lyDo", "Dòng trả chưa ghi phần giảm giá/thuế cấp đơn (phiếu cũ sai tiền).").WithData("sku", Sku);
        }

        return ReturnRefundCalculator.TinhDong(
            UnitPriceSnapshot, OrderLineQuantitySnapshot, ReturnedBeforeQuantity, Quantity,
            DiscountAmountSnapshot + giamCapDon, TaxAmountSnapshot + thueCapDon, currency);
    }

    /// <summary>
    /// Ghi nhận hàng về cho dòng này. **NÉM** nếu vượt số yêu cầu hoặc disposition không hợp lệ.
    ///
    /// 🚨 **`S14F` — `ReceivedQuantity = 0` là NO-OP, không phải "đã nhận":** số `0` kèm `Disposition` khác
    /// `Unset` **NÉM** `Sales:0010` **ngay tại đây** (trước khi chạm DB) — nếu để xuống DB, `CHECK`
    /// `CK_OrdReturnLines_Disposition_ChiSauKhiNhan` sẽ ném `DbUpdateException` ⇒ API trả **`500`** thay vì mã
    /// nghiệp vụ (`SAL-006` §32.4 #2). Số `0` + `Unset` là **no-op hợp lệ**: giữ nguyên số nhận/disposition đã có.
    /// </summary>
    public void GhiNhanHang(int soLuongNhan, ReturnDisposition xuLy)
    {
        if (TinhPhanTang(soLuongNhan, xuLy) == 0)
        {
            return;   // No-op, hoặc gửi lại đúng số đã nhận: KHÔNG ghi đè số nhận/disposition đã có.
        }

        ReceivedQuantity = soLuongNhan;
        Disposition = xuLy;
    }

    /// <summary>
    /// Phần **tăng thêm** nếu ghi số luỹ kế <paramref name="soLuongNhan"/>; chỉ kiểm, không đổi gì. NÉM khi số ngoài
    /// `[0, Quantity]`, khi giảm so với số đã nhận (`D-140`), hoặc khi đổi cách xử lý của dòng đã nhận (`D-137`):
    /// phần trước đã vào kho theo cách xử lý cũ.
    /// </summary>
    public int TinhPhanTang(int soLuongNhan, ReturnDisposition xuLy)
    {
        if (soLuongNhan < 0 || soLuongNhan > Quantity)
        {
            throw new BusinessException(SalesErrorCodes.PhieuTraKhongHopLe)
                .WithData("lyDo", "Số lượng nhận phải trong [0, Quantity].")
                .WithData("soLuongNhan", soLuongNhan).WithData("quantity", Quantity);
        }

        if (soLuongNhan == 0)
        {
            if (xuLy != ReturnDisposition.Unset)
            {
                throw new BusinessException(SalesErrorCodes.PhieuTraKhongHopLe)
                    .WithData("lyDo", "Nhận 0 thì KHÔNG được chọn cách xử lý (bỏ trống = không nhận dòng này).")
                    .WithData("disposition", xuLy.ToString()).WithData("sku", Sku);
            }

            return 0;
        }

        if (xuLy == ReturnDisposition.Unset)
        {
            throw new BusinessException(SalesErrorCodes.PhieuTraKhongHopLe)
                .WithData("lyDo", "Đã nhận hàng ⇒ phải chọn cách xử lý (Restock/Damaged/ReturnToSupplier).");
        }

        if (soLuongNhan < ReceivedQuantity)
        {
            throw new BusinessException(SalesErrorCodes.PhieuTraKhongHopLe)
                .WithData("lyDo", "Số đã nhận là luỹ kế, KHÔNG được giảm so với đợt trước.")
                .WithData("sku", Sku).WithData("soLuongNhan", soLuongNhan).WithData("daNhan", ReceivedQuantity);
        }

        if (ReceivedQuantity > 0 && xuLy != Disposition)
        {
            throw new BusinessException(SalesErrorCodes.PhieuTraKhongHopLe)
                .WithData("lyDo", "Dòng đã nhận hàng ⇒ KHÔNG đổi được cách xử lý.")
                .WithData("sku", Sku).WithData("disposition", xuLy.ToString()).WithData("daChon", Disposition.ToString());
        }

        return soLuongNhan - ReceivedQuantity;
    }

    /// <summary>Nội dung gửi lại có đúng số đang lưu không. `0` + `Unset` = "dòng không có trong đợt" ⇒ khớp.</summary>
    internal bool KhopSoDaNhan(int soLuongNhan, ReturnDisposition xuLy)
        => soLuongNhan == 0
            ? xuLy == ReturnDisposition.Unset
            : soLuongNhan == ReceivedQuantity && xuLy == Disposition;

    /// <summary>Hàng lỗi hoặc trả NCC: vào kho nhưng không bán được (`D-132`).</summary>
    public bool LaHangLoi => Disposition is ReturnDisposition.Damaged or ReturnDisposition.ReturnToSupplier;

    /// <summary>
    /// 🆕 **`S14` phần C** — gắn **chứng từ kho** đã sinh cho dòng này (nhập lại kho khi `Disposition = Restock`).
    /// `null` = chưa ghi sổ kho. Nhiều đợt ⇒ chứng từ của đợt **gần nhất** có hàng cho dòng này.
    /// </summary>
    public void GanChungTuKho(Guid chungTuId)
    {
        if (chungTuId == Guid.Empty)
        {
            throw new BusinessException(SalesErrorCodes.PhieuTraKhongHopLe)
                .WithData("lyDo", "Chứng từ kho rỗng.");
        }

        if (Disposition != ReturnDisposition.Restock)
        {
            throw new BusinessException(SalesErrorCodes.PhieuTraKhongHopLe)
                .WithData("lyDo", "Chỉ dòng xử lý `Restock` mới được gắn chứng từ NHẬP KHO.")
                .WithData("disposition", Disposition.ToString());
        }

        LedgerEntryId = chungTuId;
    }

    /// <summary>Gắn chứng từ `…-L` cho dòng **hàng lỗi**. Tách khỏi <see cref="GanChungTuKho"/> để hai nhánh không lẫn chứng từ.</summary>
    public void GanChungTuHangLoi(Guid chungTuId)
    {
        if (chungTuId == Guid.Empty || !LaHangLoi)
        {
            throw new BusinessException(SalesErrorCodes.PhieuTraKhongHopLe)
                .WithData("lyDo", "Chỉ dòng `Damaged`/`ReturnToSupplier` mới gắn được chứng từ hàng lỗi, và chứng từ không được rỗng.")
                .WithData("disposition", Disposition.ToString());
        }

        LedgerEntryId = chungTuId;
    }
}

/// <summary>🆕 **`S14`** — **NHẬT KÝ CHUYỂN TRẠNG THÁI PHIẾU TRẢ** (`OrdReturnHistory`) — **APPEND-ONLY**.</summary>
public class OrderReturnHistory : FullAuditedEntity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid ReturnId { get; protected set; }

    /// <summary>`Lifecycle`, `Goods` hoặc `Refund` (chuỗi để đọc log/SQL được).</summary>
    public string Axis { get; protected set; } = default!;

    public int FromStatus { get; protected set; }

    public int ToStatus { get; protected set; }

    public string ActorType { get; protected set; } = default!;

    public Guid? ActorId { get; protected set; }

    public string ReasonCode { get; protected set; } = default!;

    public string? ReasonText { get; protected set; }

    public string CorrelationId { get; protected set; } = string.Empty;

    public Guid EventId { get; protected set; }

    public long VersionAfter { get; protected set; }

    public DateTime OccurredAtUtc { get; protected set; }

    protected OrderReturnHistory() { }

    public OrderReturnHistory(
        Guid id,
        Guid returnId,
        string axis,
        int fromStatus,
        int toStatus,
        string actorType,
        Guid? actorId,
        string reasonCode,
        string? reasonText,
        Guid eventId,
        long versionAfter,
        DateTime occurredAtUtc,
        string? correlationId = null) : base(id)
    {
        if (fromStatus == toStatus)
        {
            throw new BusinessException(SalesErrorCodes.PhieuTraKhongHopLe)
                .WithData("lyDo", "Lịch sử chỉ ghi khi trạng thái THAY ĐỔI (from = to là dòng vô nghĩa).");
        }

        ReturnId = returnId;
        Axis = axis;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        ActorType = actorType;
        ActorId = actorId;
        ReasonCode = reasonCode;
        ReasonText = reasonText;
        EventId = eventId;
        VersionAfter = versionAfter;
        OccurredAtUtc = occurredAtUtc;
        CorrelationId = correlationId ?? string.Empty;
    }
}
