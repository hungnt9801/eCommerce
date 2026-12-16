using Volo.Abp;

namespace eCommerce.ShippingHub;

/// <summary>Đổi tiền ra biên hãng (ADR-05, BR-SHP-001-008). Hãng nhận SỐ NGUYÊN VND; tuyệt đối không <c>double</c>/<c>float</c>, không làm tròn.</summary>
public static class ShippingMoney
{
    /// <summary>
    /// <c>decimal</c> (VND) → <c>long</c> minor units (VND = 0 chữ số thập phân ⇒ minor unit = đồng). Có phần thập phân (kể cả <c>250000,5</c>) ⇒
    /// NÉM <c>0111</c> (<c>CodKhongLaSoNguyenVnd</c>) — <b>không</b> làm tròn (Q17 <c>D-114</c>); <c>250000,0</c> (scale thừa) hợp lệ. Gọi ở <b>Pha 0</b> (§5.1).
    /// Ngoài miền <c>long</c> cũng ⇒ <c>0111</c> (không biểu diễn được). Số âm là lỗi lập trình (tiền thu hộ ≥ 0, CHECK DB).
    /// </summary>
    /// <exception cref="BusinessException"><c>eCommerce:Shipping:0111</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> &lt; 0.</exception>
    public static long ToVndMinorUnits(decimal amount)
    {
        if (amount < 0m)
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Số tiền không được âm.");

        var whole = decimal.Truncate(amount);
        if (whole.CompareTo(amount) != 0 || whole.CompareTo((decimal)long.MaxValue) > 0)
        {
            throw new BusinessException(ShippingHubErrorCodes.CodKhongLaSoNguyenVnd)
                .WithData("amount", amount);
        }

        return (long)whole;
    }
}
