using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Auditing;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>COD hiện hành của một vận đơn (<c>GetAsync</c>).</summary>
public class ShipmentCodDto
{
    public Guid ShipmentId { get; set; }
    public decimal CodAmount { get; set; }
    public string CodCurrency { get; set; } = default!;

    /// <summary>Lần gần nhất đọc lại xác nhận với hãng; <c>null</c> = chưa xác nhận ⇒ UI phải hiện khác "đã xác nhận".</summary>
    public DateTime? CodLastConfirmedAtUtc { get; set; }

    /// <summary>Trạng thái số tiền trong sổ COD; <c>null</c> = chưa có dòng sổ.</summary>
    public ShipmentCodRecordStatus? CollectionStatus { get; set; }

    public DateTime? CollectedAtUtc { get; set; }

    /// <summary>Yêu cầu đổi chưa hoàn tất (tối đa một); có ⇒ chưa nhận yêu cầu mới (<c>0313</c>).</summary>
    public CodAdjustmentDto? OpenAdjustment { get; set; }
}

/// <summary>Một yêu cầu đổi COD. 🔒 Không có trường nào mang OTP (BR-04); <see cref="Reason"/>/<see cref="FailureReason"/> là bản đã che.</summary>
public class CodAdjustmentDto : EntityDto<Guid>
{
    public Guid ShipmentId { get; set; }
    public int AttemptNo { get; set; }
    public CodAdjustmentStatus Status { get; set; }
    public decimal OldCodAmount { get; set; }
    public decimal NewCodAmount { get; set; }
    public string Currency { get; set; } = default!;
    public string Reason { get; set; } = default!;
    public bool RequiresOtp { get; set; }
    public DateTime? OtpExpiresAtUtc { get; set; }
    public int OtpAttemptCount { get; set; }
    public Guid RequestedBy { get; set; }
    public DateTime RequestedAtUtc { get; set; }
    public Guid? ApprovedBy { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public Guid? ClosedBy { get; set; }
    public DateTime? ClosedAtUtc { get; set; }
    public DateTime? ConfirmedAtUtc { get; set; }
    public string? FailureCode { get; set; }
    public string? FailureReason { get; set; }
}

/// <summary>Phân trang lịch sử yêu cầu đổi COD; thứ tự cố định mới nhất trước, không có <c>Sorting</c>.</summary>
public class GetCodAdjustmentsInput : PagedResultRequestDto
{
    [Required]
    public Guid ShipmentId { get; set; }
}

/// <summary>
/// Yêu cầu đổi COD. Các trường chuỗi để nullable và KHÔNG <c>[Required]</c> có chủ ý: thiếu phải ra đúng mã nghiệp vụ (<c>0315</c>/<c>0308</c>/<c>0312</c>) ở tầng ứng dụng, kể cả khi gọi trong tiến trình,
/// thay vì lỗi validation chung của framework chặn trước.
/// </summary>
public class RequestCodAdjustmentDto
{
    /// <summary>Khoá chống gửi trùng do client sinh một lần khi mở form, 1–64 ký tự; gửi lại phải giữ nguyên (<c>D-120</c>). Thiếu/sai ⇒ <c>0315</c>, server không sinh thay.</summary>
    public string? RequestKey { get; set; }

    /// <summary>Số COD mới, số nguyên đồng; <c>0</c> = bỏ thu hộ. <c>[JsonRequired]</c>: body thiếu trường này phải bị từ chối, không được hiểu là <c>0</c>.</summary>
    [JsonRequired]
    public decimal NewCodAmount { get; set; }

    /// <summary>ISO-4217, phải trùng loại tiền COD của vận đơn (khác ⇒ <c>0308</c>).</summary>
    public string? Currency { get; set; }

    /// <summary>Lý do, tối thiểu 10 ký tự. 🔒 <c>[DisableAuditing]</c>: bản thô không vào <c>AbpAuditLogActions.Parameters</c>; bản đã che nằm ở cột <c>Reason</c>.</summary>
    [StringLength(ShippingHubConsts.ReasonMaxLength)]
    [DisableAuditing]
    public string? Reason { get; set; }

    /// <summary>Bản sao của header <c>Idempotency-Key</c>, chỉ controller gán (không nhận từ body); có mà khác <see cref="RequestKey"/> ⇒ <c>0315</c>.</summary>
    [JsonIgnore]
    public string? IdempotencyKeyHeader { get; set; }
}

/// <summary>
/// OTP do hãng gửi tới số điện thoại của tài khoản shop; chỉ đi vào, không có ở DTO ra.
/// 🔒 Phải là <c>class</c>, không phải <c>record</c>: <c>ToString()</c> của record in ra giá trị OTP.
/// </summary>
public class VerifyCodAdjustmentDto
{
    /// <summary>🚨 <c>[DisableAuditing]</c>: thiếu thì OTP vào <c>AbpAuditLogActions.Parameters</c> (BR-04). CẤM log, lưu, đưa vào khoá hay nội dung chống trùng.</summary>
    [Required]
    [StringLength(ShippingHubConsts.OtpMaxLength)]
    [DisableAuditing]
    public string Otp { get; set; } = default!;
}

/// <summary>Kết quả đối soát COD ngay (<c>TriggerReconcileAsync</c>).</summary>
public class CodReconcileResultDto
{
    public Guid ShipmentId { get; set; }
    public CodReconcileOutcome Outcome { get; set; }

    /// <summary>Yêu cầu vừa đối soát, ở trạng thái sau đối soát; <c>null</c> khi không có yêu cầu <c>Unknown</c>.</summary>
    public CodAdjustmentDto? Adjustment { get; set; }
}

/// <summary>Lý do từ chối hoặc đóng tay.</summary>
public class CodReasonDto
{
    /// <summary>Tối thiểu 10 ký tự (<c>0312</c>). 🔒 <c>[DisableAuditing]</c> (<c>D-635</c>): bản đã che nằm ở <c>FailureReason</c>.</summary>
    [StringLength(ShippingHubConsts.ReasonMaxLength)]
    [DisableAuditing]
    public string? Reason { get; set; }
}
