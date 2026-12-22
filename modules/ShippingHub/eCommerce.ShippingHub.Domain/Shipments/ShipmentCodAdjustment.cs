using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>Yêu cầu đổi COD</b> (<c>ShpCodAdjustments</c> — <c>shp-003</c> §5.2): sổ append-only về <b>nội dung</b> (số cũ/mới, lý do, khoá chống trùng, người yêu cầu — setter
/// <c>private</c>, không method nào đổi); chỉ các cột xử lý đổi, và chỉ qua method của máy trạng thái <see cref="CodAdjustmentStateMachine"/> (sai ⇒ NÉM).
/// <c>ShipmentId</c> tham chiếu mềm (không FK — <c>SHP-003-arch</c> B1). Đồng thời: <c>RowVersion</c> = <c>xmin</c> ⇒ bên gọi ánh xung đột thành <c>0309</c>.
/// 🚨 <b>OTP không tồn tại ở đây</b> (BR-04/D10): không cột, không tham số nào nhận OTP.
/// Method chỉ đổi đối tượng trong bộ nhớ; gọi hãng, đọc lại, so-và-đặt <c>CodAmount</c> và phát ETO là việc của tầng Application.
/// </summary>
public class ShipmentCodAdjustment : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid ShipmentId { get; private set; }

    /// <summary>Số thứ tự yêu cầu của vận đơn, server cấp (≥ 1) — audit + đếm trần/ngày, KHÔNG phải khoá chống trùng.</summary>
    public int AttemptNo { get; private set; }

    public decimal OldCodAmount { get; private set; }
    public decimal NewCodAmount { get; private set; }
    public string Currency { get; private set; } = default!;

    /// <summary>Lý do — <b>đã che</b> dữ liệu nhạy cảm (bên gọi chịu trách nhiệm).</summary>
    public string Reason { get; private set; } = default!;

    public CodAdjustmentStatus Status { get; private set; }

    /// <summary>Chụp cấu hình hãng lúc tạo yêu cầu (cấu hình có thể đổi sau — D2).</summary>
    public bool RequiresOtp { get; private set; }

    public DateTime? OtpSentAtUtc { get; private set; }
    public DateTime? OtpExpiresAtUtc { get; private set; }
    public int OtpAttemptCount { get; private set; }

    public string IdempotencyKey { get; private set; } = default!;
    public string PayloadHash { get; private set; } = default!;

    /// <summary>Tham chiếu request phía hãng — KHÔNG chứa OTP.</summary>
    public string? ProviderRequestRef { get; private set; }

    public string? FailureCode { get; private set; }

    /// <summary>Thông điệp hãng / lý do từ chối, đóng tay — <b>đã che</b>.</summary>
    public string? FailureReason { get; private set; }

    public DateTime? ConfirmedAtUtc { get; private set; }
    public Guid? ApprovedBy { get; private set; }
    public DateTime? ApprovedAtUtc { get; private set; }
    public Guid? ClosedBy { get; private set; }
    public DateTime? ClosedAtUtc { get; private set; }
    public Guid RequestedBy { get; private set; }
    public DateTime RequestedAtUtc { get; private set; }
    public string? CorrelationId { get; private set; }

    /// <summary>Optimistic concurrency — <c>xmin</c> của PostgreSQL, KHÔNG tạo cột thật.</summary>
    public uint RowVersion { get; private set; }

    protected ShipmentCodAdjustment()
    {
    }

    /// <summary>Yêu cầu mới: <c>PendingApproval</c> khi <paramref name="requiresApproval"/>, ngược lại <c>Requested</c> (§3.2 #1 — ghi thẳng, không qua bước trung gian).</summary>
    /// <exception cref="BusinessException"><c>0111</c> khi <paramref name="newCodAmount"/> có phần lẻ; <c>0312</c> khi lý do quá ngắn.</exception>
    /// <exception cref="ArgumentException">Bất biến khởi tạo sai (lỗi lập trình — app service đã kiểm trước với mã nghiệp vụ).</exception>
    public ShipmentCodAdjustment(
        Guid id,
        Guid? tenantId,
        Guid shipmentId,
        int attemptNo,
        decimal oldCodAmount,
        decimal newCodAmount,
        string currency,
        string reason,
        bool requiresApproval,
        bool requiresOtp,
        string idempotencyKey,
        string payloadHash,
        Guid requestedBy,
        DateTime requestedAtUtc,
        string? correlationId = null) : base(id)
    {
        if (shipmentId == Guid.Empty)
            throw new ArgumentException("ShipmentId bắt buộc.", nameof(shipmentId));
        if (attemptNo < 1)
            throw new ArgumentOutOfRangeException(nameof(attemptNo), "AttemptNo phải ≥ 1.");
        if (oldCodAmount < 0m)
            throw new ArgumentOutOfRangeException(nameof(oldCodAmount), "OldCodAmount không được âm.");
        if (requestedBy == Guid.Empty)
            throw new ArgumentException("RequestedBy bắt buộc.", nameof(requestedBy));
        _ = ShippingMoney.ToVndMinorUnits(newCodAmount); // âm ⇒ ArgumentOutOfRange (0308 ở app service), lẻ ⇒ 0111

        TenantId = tenantId;
        ShipmentId = shipmentId;
        AttemptNo = attemptNo;
        OldCodAmount = oldCodAmount;
        NewCodAmount = newCodAmount;
        Currency = ShippingHubGuard.CurrencyCode(currency, nameof(currency));
        Reason = ShippingHubGuard.Required(EnsureReason(reason), nameof(reason), ShippingHubConsts.ReasonMaxLength);
        Status = requiresApproval ? CodAdjustmentStatus.PendingApproval : CodAdjustmentStatus.Requested;
        RequiresOtp = requiresOtp;
        IdempotencyKey = ShippingHubGuard.Required(idempotencyKey, nameof(idempotencyKey), ShippingHubConsts.IdempotencyKeyMaxLength);
        PayloadHash = ShippingHubGuard.Sha256Hex(payloadHash, nameof(payloadHash));
        RequestedBy = requestedBy;
        RequestedAtUtc = requestedAtUtc;
        CorrelationId = ShippingHubGuard.Optional(correlationId, nameof(correlationId), ShippingHubConsts.CorrelationIdMaxLength);
    }

    /// <summary>
    /// Luật lý do MỘT chỗ (BR-08, <c>D-607</c>): sau khi cắt khoảng trắng còn ≥ <see cref="ShippingHubConsts.ReasonMinLength"/> ký tự — đếm theo <b>điểm mã</b>, cùng cách với
    /// <c>length(btrim(…))</c> của CHECK DB (đếm <c>char</c> thì 5 biểu tượng cảm xúc lọt ở đây rồi vỡ <c>23514</c>). Trả lý do đã cắt.
    /// </summary>
    /// <exception cref="BusinessException"><c>0312</c>.</exception>
    public static string EnsureReason(string? reason)
    {
        var trimmed = reason?.Trim() ?? string.Empty;
        if (trimmed.EnumerateRunes().Count() < ShippingHubConsts.ReasonMinLength)
            throw new BusinessException(ShippingHubErrorCodes.CodReasonTooShort).WithData("minLength", ShippingHubConsts.ReasonMinLength);
        return trimmed;
    }

    /// <summary>#2 <c>PendingApproval → Requested</c>. Luật "người duyệt ≠ người yêu cầu" đọc Setting ⇒ kiểm ở app service.</summary>
    /// <exception cref="BusinessException"><c>0305</c>.</exception>
    public void Approve(Guid approvedBy, DateTime approvedAtUtc)
    {
        if (approvedBy == Guid.Empty)
            throw new ArgumentException("ApprovedBy bắt buộc (audit).", nameof(approvedBy));
        CodAdjustmentStateMachine.EnsureAllowed(Status, CodAdjustmentStatus.Requested);

        Status = CodAdjustmentStatus.Requested;
        ApprovedBy = approvedBy;
        ApprovedAtUtc = approvedAtUtc;
    }

    /// <summary>#3 <c>PendingApproval → Rejected</c> kèm lý do (đã che).</summary>
    /// <exception cref="BusinessException"><c>0312</c> lý do ngắn; <c>0305</c> sai trạng thái.</exception>
    public void Reject(string maskedReason)
    {
        var reason = CheckedFailureReason(EnsureReason(maskedReason));
        CodAdjustmentStateMachine.EnsureAllowed(Status, CodAdjustmentStatus.Rejected);

        Status = CodAdjustmentStatus.Rejected;
        FailureReason = reason;
    }

    /// <summary>#4 <c>Requested → OtpSent</c>: hãng <b>đã</b> gửi OTP; hạn = <paramref name="sentAtUtc"/> + <paramref name="otpTtlSeconds"/>.</summary>
    /// <exception cref="BusinessException"><c>0302</c> khi không ở <c>Requested</c> hoặc yêu cầu không thuộc luồng OTP.</exception>
    public void MarkOtpSent(DateTime sentAtUtc, int otpTtlSeconds, string? providerRequestRef = null)
    {
        if (otpTtlSeconds <= 0)
            throw new ArgumentOutOfRangeException(nameof(otpTtlSeconds), otpTtlSeconds, "Hạn OTP phải > 0 giây.");
        var requestRef = ShippingHubGuard.Optional(providerRequestRef, nameof(providerRequestRef), ShippingHubConsts.ProviderRequestRefMaxLength);
        // `OtpFailed → OtpSent` là cạnh #8 (thử lại, KHÔNG gia hạn) — chỉ đi qua BeginOtpAttempt.
        if (Status != CodAdjustmentStatus.Requested || !RequiresOtp)
            throw CodAdjustmentStateMachine.Invalid(Status, CodAdjustmentStatus.OtpSent);

        Status = CodAdjustmentStatus.OtpSent;
        OtpSentAtUtc = sentAtUtc;
        OtpExpiresAtUtc = sentAtUtc.AddSeconds(otpTtlSeconds);
        ProviderRequestRef = requestRef;
    }

    /// <summary>Đã quá hạn OTP tại <paramref name="nowUtc"/> chưa (<c>now &gt; OtpExpiresAtUtc</c>; đúng hạn vẫn còn hiệu lực).</summary>
    public bool IsOtpOverdue(DateTime nowUtc) => OtpExpiresAtUtc is { } expires && nowUtc > expires;

    /// <summary>
    /// Mở một lượt nhập OTP <b>trước</b> khi gọi hãng: <c>OtpSent</c> giữ nguyên, <c>OtpFailed</c> quay về <c>OtpSent</c> (#8, không gia hạn, không xoá số lần đã sai).
    /// Quá hạn hoặc đã chạm trần ⇒ bên gọi phải <see cref="ExpireOtp"/> trước; hàm này NÉM thay vì tự đóng.
    /// </summary>
    /// <exception cref="BusinessException"><c>0303</c> (quá hạn / chạm trần / đã <c>OtpExpired</c>), <c>0302</c> (trạng thái khác).</exception>
    public void BeginOtpAttempt(DateTime nowUtc, int otpMaxAttempts)
    {
        CodAdjustmentStateMachine.EnsureCanVerify(Status);
        if (IsOtpOverdue(nowUtc) || OtpAttemptCount >= otpMaxAttempts)
            throw new BusinessException(ShippingHubErrorCodes.CodOtpInvalidOrExpired).WithData("from", Status.ToString());

        Status = CodAdjustmentStatus.OtpSent;
        FailureCode = null;
        FailureReason = null;
    }

    /// <summary>Hãng trả OTP sai: tăng số lần thử ⇒ chưa chạm trần <c>OtpFailed</c> (#7, <c>0303</c>), chạm trần <c>OtpExpired</c> (#9 (b), <c>0306</c>).</summary>
    /// <returns><c>true</c> khi lần này <b>chạm trần</b> (bên gọi ném <c>0306</c>); <c>false</c> ⇒ ném <c>0303</c>.</returns>
    /// <exception cref="BusinessException"><c>0302</c> khi không ở <c>OtpSent</c>.</exception>
    public bool RecordOtpInvalid(int otpMaxAttempts, string? maskedReason = null)
    {
        if (otpMaxAttempts < 1)
            throw new ArgumentOutOfRangeException(nameof(otpMaxAttempts), otpMaxAttempts, "Trần số lần thử OTP phải ≥ 1.");
        var reason = CheckedFailureReason(maskedReason);
        CodAdjustmentStateMachine.EnsureAllowed(Status, CodAdjustmentStatus.OtpFailed);

        OtpAttemptCount++;
        var locked = OtpAttemptCount >= otpMaxAttempts;
        Status = locked ? CodAdjustmentStatus.OtpExpired : CodAdjustmentStatus.OtpFailed;
        FailureCode = locked ? ShippingHubErrorCodes.CodOtpAttemptsExceeded : ShippingHubErrorCodes.CodOtpInvalidOrExpired;
        FailureReason = reason;
        return locked;
    }

    /// <summary>#9 (a) <c>OtpSent/OtpFailed → OtpExpired</c>: quá hạn, hoặc dữ liệu lệch đã chạm trần mà còn <c>OtpFailed</c> (#8). 0 lời gọi hãng.</summary>
    /// <exception cref="BusinessException"><c>0302</c> khi sai trạng thái hoặc chưa đủ điều kiện đóng.</exception>
    public void ExpireOtp(DateTime nowUtc, int otpMaxAttempts)
    {
        CodAdjustmentStateMachine.EnsureAllowed(Status, CodAdjustmentStatus.OtpExpired);
        if (!IsOtpOverdue(nowUtc) && OtpAttemptCount < otpMaxAttempts)
            throw CodAdjustmentStateMachine.Invalid(Status, CodAdjustmentStatus.OtpExpired);

        Status = CodAdjustmentStatus.OtpExpired;
        FailureCode = ShippingHubErrorCodes.CodOtpInvalidOrExpired;
    }

    /// <summary>
    /// #5/#6/#12 <c>→ Confirmed</c> — <b>bắt buộc bằng chứng đọc lại</b> (BR-10): số hãng đang giữ (<paramref name="readBackMinorUnits"/>) phải bằng số mới, so số nguyên đồng.
    /// Từ <c>Requested</c> chỉ khi hãng không cần OTP. Không xét lại hạn OTP ở đây: hạn được chặn <b>trước</b> lời gọi hãng (<see cref="BeginOtpAttempt"/>); hãng đã áp số mới thì phải ghi nhận.
    /// </summary>
    /// <exception cref="BusinessException"><c>0302</c> khi sai cạnh, bỏ qua bước OTP, hoặc số đọc lại không khớp.</exception>
    public void Confirm(long readBackMinorUnits, DateTime confirmedAtUtc)
    {
        CodAdjustmentStateMachine.EnsureAllowed(Status, CodAdjustmentStatus.Confirmed);
        if ((Status == CodAdjustmentStatus.Requested && RequiresOtp) || readBackMinorUnits != ShippingMoney.ToVndMinorUnits(NewCodAmount))
            throw CodAdjustmentStateMachine.Invalid(Status, CodAdjustmentStatus.Confirmed);

        Status = CodAdjustmentStatus.Confirmed;
        ConfirmedAtUtc = confirmedAtUtc;
        FailureCode = null;
        FailureReason = null;
    }

    /// <summary>#10/#11 <c>Requested/OtpSent → Unknown</c>: không biết hãng đã áp hay chưa ⇒ chờ đối soát, <b>không</b> thử lại.</summary>
    /// <exception cref="BusinessException"><c>0302</c>.</exception>
    public void MarkUnknown(string? failureCode, string? maskedReason) => Close(CodAdjustmentStatus.Unknown, failureCode, maskedReason);

    /// <summary>#19 (hãng từ chối dứt khoát) và #13 (đối soát thấy số cũ) <c>→ Failed</c>. <c>CodAmount</c> của vận đơn không đổi.</summary>
    /// <exception cref="BusinessException"><c>0302</c>.</exception>
    public void Fail(string? failureCode, string? maskedReason) => Close(CodAdjustmentStatus.Failed, failureCode, maskedReason);

    /// <summary>#18 kế toán đóng tay <c>Unknown → Failed</c> (sau khi đối soát một lần vẫn không kết luận được).</summary>
    /// <exception cref="BusinessException"><c>0312</c> lý do ngắn; <c>0302</c> khi không ở <c>Unknown</c>.</exception>
    public void CloseUnknown(Guid closedBy, string maskedReason, DateTime closedAtUtc)
    {
        if (closedBy == Guid.Empty)
            throw new ArgumentException("ClosedBy bắt buộc (audit).", nameof(closedBy));
        var reason = CheckedFailureReason(EnsureReason(maskedReason));
        if (Status != CodAdjustmentStatus.Unknown) // Requested/OtpSent → Failed là cạnh #19 của hãng, không phải đóng tay
            throw CodAdjustmentStateMachine.Invalid(Status, CodAdjustmentStatus.Failed);

        Status = CodAdjustmentStatus.Failed;
        FailureReason = reason;
        ClosedBy = closedBy;
        ClosedAtUtc = closedAtUtc;
    }

    private void Close(CodAdjustmentStatus to, string? failureCode, string? maskedReason)
    {
        var code = ShippingHubGuard.Optional(failureCode, nameof(failureCode), ShippingHubConsts.FailureCodeMaxLength);
        var reason = CheckedFailureReason(maskedReason);
        CodAdjustmentStateMachine.EnsureAllowed(Status, to);

        Status = to;
        FailureCode = code;
        FailureReason = reason;
    }

    private static string? CheckedFailureReason(string? maskedReason)
        => ShippingHubGuard.Optional(maskedReason, nameof(maskedReason), ShippingHubConsts.FailureReasonMaxLength);
}
