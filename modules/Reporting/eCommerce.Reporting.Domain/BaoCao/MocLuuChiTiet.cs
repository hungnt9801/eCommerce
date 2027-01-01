namespace eCommerce.Reporting;

/// <summary>Mốc retention của chi tiết ngày (`D-182`), hàm thuần.</summary>
public static class MocLuuChiTiet
{
    /// <summary>
    /// Dòng có `BusinessDate` NHỎ HƠN mốc là quá hạn; đúng mốc thì giữ. `null` ⇒ không dòng nào quá hạn: retention tắt
    /// (`0`), hoặc số tháng lùi quá ngày đầu của lịch.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Số tháng âm.</exception>
    public static DateOnly? Tinh(DateOnly homNay, int soThang)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(soThang);

        var soThangTruocDo = ((homNay.Year - 1) * 12) + homNay.Month - 1;

        return soThang == 0 || soThang > soThangTruocDo ? null : homNay.AddMonths(-soThang);
    }
}
