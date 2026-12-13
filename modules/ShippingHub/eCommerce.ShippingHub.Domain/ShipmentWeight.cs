using Volo.Abp;

namespace eCommerce.ShippingHub;

/// <summary>Một dòng đơn để tính cân nặng: số lượng <c>decimal(18,3)</c> (<c>D-31</c>) × cân nặng MỘT đơn vị (gram) — <c>null</c> = SKU chưa khai cân.</summary>
public sealed record ShipmentWeightLine(decimal Quantity, int? UnitWeightGrams);

/// <summary>Cân nặng gửi hãng (Q5 <c>D-114</c>, Q5b <c>D-116</c>, BR-SHP-001-023, TC-54). Hàm thuần, <b>0 <c>double</c></b>. Gọi ở <b>Pha 0</b> (§5.1).</summary>
public static class ShipmentWeight
{
    /// <summary>
    /// <c>Order.WeightGram</c> trước: <paramref name="orderWeightGrams"/> &gt; 0 ⇒ dùng NGUYÊN (vd 700 ⇒ 700); <b>âm</b> ⇒ NÉM <c>0110</c> (dữ liệu hỏng, không rơi xuống Σ).
    /// <c>null</c> hoặc 0 ⇒ <c>Σ UnitWeightGrams × Quantity</c> bằng <c>decimal</c>, <c>decimal.Ceiling</c> <b>MỘT lần trên tổng</b> (không từng dòng, không theo bậc hãng):
    /// 1250,5 ⇒ 1251; 1250,000 ⇒ 1250; 3 dòng × (1 g × 0,333) ⇒ 1.
    /// </summary>
    /// <exception cref="BusinessException"><c>0110</c> (<c>DonThieuCanNang</c>): <paramref name="orderWeightGrams"/> âm, không có dòng, dòng thiếu/âm cân, hoặc tổng ≤ 0 · <c>0112</c> (<c>CanNangVuotGioiHan</c>): tổng sau <c>Ceiling</c> &gt; <c>int.MaxValue</c> (hoặc tràn <c>decimal</c>) — không cắt/ép kiểu im lặng.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Một dòng có <c>Quantity</c> ≤ 0 (lỗi lập trình/dữ liệu đơn hỏng).</exception>
    public static int Tinh(int? orderWeightGrams, IEnumerable<ShipmentWeightLine>? lines)
    {
        if (orderWeightGrams is < 0)
            throw new BusinessException(ShippingHubErrorCodes.DonThieuCanNang).WithData("orderWeightGrams", orderWeightGrams.Value);
        if (orderWeightGrams is > 0)
            return orderWeightGrams.Value;

        decimal total = 0m;
        var count = 0;
        try
        {
            foreach (var line in lines ?? Array.Empty<ShipmentWeightLine>())
            {
                if (line.Quantity <= 0m)
                    throw new ArgumentOutOfRangeException(nameof(lines), line.Quantity, "Số lượng dòng phải > 0.");
                if (line.UnitWeightGrams is not { } unit || unit < 0)
                    throw new BusinessException(ShippingHubErrorCodes.DonThieuCanNang);

                checked
                {
                    total += unit * line.Quantity;
                }

                count++;
            }
        }
        catch (OverflowException)
        {
            throw new BusinessException(ShippingHubErrorCodes.CanNangVuotGioiHan);
        }

        if (count == 0 || total <= 0m)
            throw new BusinessException(ShippingHubErrorCodes.DonThieuCanNang);

        var ceiled = decimal.Ceiling(total);
        if (ceiled.CompareTo((decimal)int.MaxValue) > 0)
            throw new BusinessException(ShippingHubErrorCodes.CanNangVuotGioiHan).WithData("totalGrams", ceiled);

        return (int)ceiled;
    }
}
