using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace eCommerce.Orders;

/// <summary>Trạng thái **một lần** hoàn tiền (`OrdRefunds`). Lưu DB: chỉ thêm ở cuối.</summary>
public enum OrderRefundStatus
{
    Processing = 0,
    Succeeded = 1,
    Failed = 2,
    Unknown = 3
}

/// <summary>Cờ `Returns.GatewayRefundEnabled` và trần `Returns.MaxRefundAttempts` đang có hiệu lực.</summary>
public readonly record struct ChinhSachHoanQuaCong(bool DangBat, int SoLanToiDa)
{
    /// <summary>Số lần cổng **từ chối** của một phiếu: chỉ lần qua cổng có kết luận `Failed` (`D-657`).</summary>
    public static int DemLanCongTuChoi(IEnumerable<OrderRefund> lanHoan)
        => lanHoan.Count(x => x is { Method: ReturnRefundMethod.Original, Status: OrderRefundStatus.Failed });

    public bool HetLuot(IEnumerable<OrderRefund> lanHoan) => DemLanCongTuChoi(lanHoan) >= SoLanToiDa;
}

/// <summary>
/// `SAL-006` — chứng từ **một lần hoàn tiền** của phiếu trả, gồm cả hoàn tay cho đơn COD. Khác `PayRefunds`
/// (một lần hoàn trên một giao dịch cổng); `PaymentTransactionId`/`PaymentRefundId` là tham chiếu mềm.
/// Mỗi lần hoàn một dòng mới, không xoá, không đổi số tiền; chỉ dòng qua cổng được ghi thêm **kết quả** một lần
/// (<see cref="GhiKetQuaCong"/>).
/// </summary>
public class OrderRefund : CreationAuditedEntity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid ReturnId { get; protected set; }

    public int AttemptNo { get; protected set; }

    public decimal Amount { get; protected set; }

    public string Currency { get; protected set; } = default!;

    public OrderRefundStatus Status { get; protected set; }

    /// <summary>Theo **thao tác**: hoàn tay = `Manual`, qua cổng = `Original` (không copy từ phiếu).</summary>
    public ReturnRefundMethod Method { get; protected set; }

    public string? ProviderCode { get; protected set; }

    public string MerchantReference { get; protected set; } = default!;

    public string? ProviderRefundId { get; protected set; }

    public Guid? PaymentTransactionId { get; protected set; }

    public Guid? PaymentRefundId { get; protected set; }

    public string IdempotencyKey { get; protected set; } = default!;

    public string? EvidenceReference { get; protected set; }

    public string? FailureCode { get; protected set; }

    public string? FailureReason { get; protected set; }

    public DateTime OccurredAtUtc { get; protected set; }

    public string CorrelationId { get; protected set; } = string.Empty;

    public uint RowVersion { get; private set; }

    protected OrderRefund() { }

    /// <summary>Một lần hoàn **tay** đã trả xong. <paramref name="giaoDich"/> `null` = đơn không có giao dịch đã thu.</summary>
    /// <param name="chungTu">Đã qua <see cref="ChuanHoaChungTu"/>.</param>
    public static OrderRefund HoanTay(
        Guid id, OrderReturn phieu, int attemptNo, decimal soTien, string chungTu, GiaoDichDaHoan? giaoDich,
        string correlationId, DateTime atUtc)
    {
        var lan = Tao(id, phieu, attemptNo, soTien, giaoDich, correlationId, atUtc);
        lan.Status = OrderRefundStatus.Succeeded;
        lan.Method = ReturnRefundMethod.Manual;
        lan.EvidenceReference = ChuanHoaChungTu(chungTu);
        return lan;
    }

    /// <summary>Một lần hoàn **qua cổng** vừa chuẩn bị xong, chưa gửi lệnh: phải commit dòng này rồi mới được gọi cổng.</summary>
    public static OrderRefund QuaCong(
        Guid id, OrderReturn phieu, int attemptNo, decimal soTien, GiaoDichDaHoan giaoDich, string correlationId, DateTime atUtc)
    {
        var lan = Tao(id, phieu, attemptNo, soTien, giaoDich, correlationId, atUtc);
        lan.Status = OrderRefundStatus.Processing;
        lan.Method = ReturnRefundMethod.Original;
        return lan;
    }

    private static OrderRefund Tao(
        Guid id, OrderReturn phieu, int attemptNo, decimal soTien, GiaoDichDaHoan? giaoDich, string correlationId, DateTime atUtc)
        => new()
        {
            Id = id,
            ReturnId = phieu.Id,
            AttemptNo = attemptNo,
            Amount = soTien,
            Currency = phieu.RefundCurrency,
            ProviderCode = giaoDich?.ProviderCode,
            MerchantReference = $"{phieu.ReturnNumber}-R{attemptNo}",
            PaymentTransactionId = giaoDich?.PaymentTransactionId,
            PaymentRefundId = giaoDich?.PaymentRefundId,
            IdempotencyKey = SalesConsts.KhoaLanHoan(phieu.TenantId, phieu.Id, attemptNo),
            OccurredAtUtc = atUtc,
            CorrelationId = OrderReturnService.CatMaTuongQuan(correlationId)
        };

    /// <summary>
    /// Ghi kết quả của lần hoàn qua cổng: `Processing → Succeeded | Failed | Unknown`, `Unknown → Succeeded | Failed`. Dòng hoàn tay,
    /// dòng đã có kết luận, kết quả không đổi, hoặc `Failed` thiếu mã lỗi của cổng ⇒ NÉM. Không đổi <see cref="OccurredAtUtc"/>: job đối soát tính tuổi từ lúc gửi.
    /// </summary>
    public void GhiKetQuaCong(KetQuaHoanQuaCong ketQua)
    {
        if (Method != ReturnRefundMethod.Original
            || Status is not (OrderRefundStatus.Processing or OrderRefundStatus.Unknown)
            || ketQua.Status == OrderRefundStatus.Processing
            || ketQua.Status == Status)
        {
            throw new BusinessException(SalesErrorCodes.PhieuTraKhongHopLe)
                .WithData("lyDo", "Lần hoàn này không còn chờ kết quả của cổng.")
                .WithData("refundId", Id).WithData("from", Status.ToString()).WithData("to", ketQua.Status.ToString());
        }

        if (ketQua.Status == OrderRefundStatus.Failed && string.IsNullOrWhiteSpace(ketQua.FailureCode))
        {
            throw new BusinessException(SalesErrorCodes.PhieuTraKhongHopLe)
                .WithData("lyDo", "Cổng từ chối hoàn tiền phải kèm mã lỗi.")
                .WithData("refundId", Id);
        }

        Status = ketQua.Status;

        if (Status == OrderRefundStatus.Succeeded)
        {
            // Cổng nói đã trả tiền mà không kèm mã: vẫn phải ghi được (CHECK của DB đòi một bằng chứng) ⇒ trỏ về dòng của `PaymentHub`.
            ProviderRefundId = string.IsNullOrWhiteSpace(ketQua.ProviderRefundId) ? null : ketQua.ProviderRefundId;
            EvidenceReference = ProviderRefundId is null ? $"PayRefunds:{PaymentRefundId}" : null;
        }
        else if (Status == OrderRefundStatus.Failed)
        {
            FailureCode = ketQua.FailureCode;
        }
    }

    /// <summary>
    /// Cắt khoảng trắng hai đầu (cả tab, xuống dòng: CHECK của DB chỉ cắt dấu cách). Trống ⇒ `Return:0013`; dài hơn cột ⇒ NÉM, không
    /// cắt bớt vì số chứng từ cụt không tra lại được.
    /// </summary>
    public static string ChuanHoaChungTu(string? chungTu)
    {
        var sach = chungTu?.Trim() ?? string.Empty;

        if (sach.Length == 0)
        {
            throw new BusinessException(SalesErrorCodes.HoanTayThieuChungTu)
                .WithData("lyDo", "Hoàn tiền thủ công bắt buộc có chứng từ.");
        }

        return sach.Length <= SalesConsts.DoDaiChungTuHoanTien
            ? sach
            : throw new BusinessException(SalesErrorCodes.PhieuTraKhongHopLe)
                .WithData("lyDo", $"Số chứng từ hoàn tiền dài quá {SalesConsts.DoDaiChungTuHoanTien} ký tự.");
    }

    /// <summary>Yêu cầu hoàn tay gửi lại có đúng nội dung của dòng này không (tiền so sau khi làm tròn theo loại tiền).</summary>
    public bool KhopHoanTay(decimal soTien, string? chungTu)
        => Method == ReturnRefundMethod.Manual
            && OrderReturn.LamTronTien(soTien, Currency).CompareTo(OrderReturn.LamTronTien(Amount, Currency)) == 0
            && string.Equals(EvidenceReference, chungTu?.Trim(), StringComparison.Ordinal);
}

/// <summary>Lần hoàn vừa ghi vào giao dịch thanh toán gốc (tham chiếu mềm sang `PaymentHub`).</summary>
public sealed record GiaoDichDaHoan(Guid PaymentTransactionId, Guid PaymentRefundId, string ProviderCode);

/// <summary>Yêu cầu ghi nhận hoàn tay. <paramref name="AttemptNo"/> phải là số lần hoàn gần nhất của phiếu + 1.</summary>
public sealed record YeuCauHoanTay(int AttemptNo, decimal SoTien, string? ChungTu, string CorrelationId = "");

/// <summary>Yêu cầu hoàn qua cổng. <paramref name="AttemptNo"/> phải là số lần hoàn gần nhất của phiếu + 1.</summary>
public sealed record YeuCauHoanQuaCong(int AttemptNo, decimal SoTien, string CorrelationId = "");

/// <summary>Kết quả một lần hoàn qua cổng. <paramref name="Status"/> không nhận `Processing`.</summary>
public sealed record KetQuaHoanQuaCong(OrderRefundStatus Status, string? ProviderRefundId = null, string? FailureCode = null);
