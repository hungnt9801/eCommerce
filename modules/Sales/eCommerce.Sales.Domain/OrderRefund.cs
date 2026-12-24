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

/// <summary>
/// `SAL-006` — chứng từ **một lần hoàn tiền** của phiếu trả, gồm cả hoàn tay cho đơn COD. Khác `PayRefunds`
/// (một lần hoàn trên một giao dịch cổng); `PaymentTransactionId`/`PaymentRefundId` là tham chiếu mềm.
/// Append-only: mỗi lần hoàn một dòng mới.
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
        => new()
        {
            Id = id,
            ReturnId = phieu.Id,
            AttemptNo = attemptNo,
            Amount = soTien,
            Currency = phieu.RefundCurrency,
            Status = OrderRefundStatus.Succeeded,
            Method = ReturnRefundMethod.Manual,
            ProviderCode = giaoDich?.ProviderCode,
            MerchantReference = $"{phieu.ReturnNumber}-R{attemptNo}",
            PaymentTransactionId = giaoDich?.PaymentTransactionId,
            PaymentRefundId = giaoDich?.PaymentRefundId,
            IdempotencyKey = SalesConsts.KhoaLanHoan(phieu.TenantId, phieu.Id, attemptNo),
            EvidenceReference = ChuanHoaChungTu(chungTu),
            OccurredAtUtc = atUtc,
            CorrelationId = correlationId.Length <= SalesConsts.DoDaiCorrelationId
                ? correlationId
                : correlationId[..SalesConsts.DoDaiCorrelationId]
        };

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
