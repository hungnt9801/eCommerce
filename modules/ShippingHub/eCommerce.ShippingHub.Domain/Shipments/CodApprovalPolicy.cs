namespace eCommerce.ShippingHub.Shipments;

/// <summary>Vì sao một yêu cầu đổi COD phải chờ duyệt. Không lưu DB.</summary>
public enum CodApprovalDecision
{
    /// <summary>Không cần duyệt ⇒ ghi <c>Requested</c>; mọi giá trị khác ⇒ <c>PendingApproval</c>.</summary>
    NotRequired = 0,
    ZeroAmount = 1,
    ThresholdUnset = 2,
    DailyCapUnset = 3,
    AboveThreshold = 4
}

/// <summary>
/// Quyết định duyệt đổi COD (BR-07, <c>SHP-003-arch</c> §5.1 bước 9 (f)) — hàm thuần, không ném, trả nhánh ĐẦU TIÊN khớp.
/// Không đếm trần: vượt trần đã ném <c>0304</c> ở bước (d); số mới trùng số cũ đã ném <c>0308</c> ở bước (e). Chỉ gọi cho yêu cầu MỚI — yêu cầu đã duyệt không đánh giá lại.
/// </summary>
public static class CodApprovalPolicy
{
    /// <summary>Ngày lịch giờ Việt Nam (UTC+7) chứa <paramref name="nowUtc"/>, dạng nửa khoảng UTC <c>[Start, End)</c> — cửa sổ đếm trần số lần đổi (<c>D-600</c>).</summary>
    public static (DateTime StartUtc, DateTime EndUtc) DailyCapWindow(DateTime nowUtc)
    {
        if (nowUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Thời điểm phải là UTC.", nameof(nowUtc));

        var startUtc = nowUtc.AddHours(7).Date.AddHours(-7);
        return (startUtc, startUtc.AddDays(1));
    }

    /// <summary>Mọi số tiền là đồng nguyên, không âm (đã qua <see cref="ShippingMoney.ToVndMinorUnits"/>).</summary>
    /// <param name="newMinorUnits">Số COD mới.</param>
    /// <param name="oldMinorUnits">Số COD hiện hành, đọc trong khoá.</param>
    /// <param name="thresholdMinorUnits">Ngưỡng chung cho tăng và giảm (<c>D-598</c>); <c>null</c> = chưa đặt ⇒ luôn chờ duyệt (<c>D-597</c>).</param>
    /// <param name="maxAdjustmentsPerDay">Trần số lần đổi/ngày; ở đây chỉ xét có đặt hay chưa (<c>D-600</c>).</param>
    public static CodApprovalDecision Decide(long newMinorUnits, long oldMinorUnits, long? thresholdMinorUnits, int? maxAdjustmentsPerDay)
    {
        if (newMinorUnits == 0)
            return CodApprovalDecision.ZeroAmount; // D-599: về 0 luôn chờ duyệt, bất kể ngưỡng
        if (thresholdMinorUnits is not { } threshold)
            return CodApprovalDecision.ThresholdUnset;
        if (maxAdjustmentsPerDay is null)
            return CodApprovalDecision.DailyCapUnset;

        return Math.Abs(newMinorUnits - oldMinorUnits) > threshold ? CodApprovalDecision.AboveThreshold : CodApprovalDecision.NotRequired;
    }
}
