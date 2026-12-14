using eCommerce.Kernel.Money;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// So COD ta giữ với COD hãng báo (BR-007, <c>D-114</c> P1: dung sai 0) — <b>chỉ</b> qua <see cref="Money.Equals(Money)"/> cùng <see cref="Currency"/>
/// (<c>shared/eCommerce.Kernel/Money/Money.cs:123</c>); CẤM <c>==</c> trên <c>decimal</c> trần. Khác loại tiền ⇒ <c>Equals = false</c> ⇒ lệch (không quy đổi, không ném).
/// Kết quả <c>true</c> ⇒ bên gọi ghi <c>Discrepancy(AmountMismatch)</c> (<c>W21-2d</c>); <b>cấm</b> tự sửa số của hãng. Hàm thuần.
/// </summary>
public static class ShipmentCodComparer
{
    /// <summary><c>true</c> khi COD lệch: <c>!expected.Equals(actual)</c> (scale khác nhưng cùng giá trị ⇒ khớp: <c>250000.00m</c> ≡ <c>250000m</c>).</summary>
    /// <exception cref="ArgumentNullException">Thiếu một trong hai.</exception>
    public static bool IsMismatch(Money expected, Money actual)
    {
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(actual);
        return !expected.Equals(actual);
    }

    /// <summary>
    /// Bản nhận cột thô (<c>numeric(18,4)</c> + mã ISO): loại tiền <b>chưa đăng ký</b> ở <c>Kernel</c> (một trong hai bên) ⇒ <c>true</c> (fail-closed: ghi lệch để người xem,
    /// không im lặng coi là khớp). Mã so không phân biệt hoa/thường (chuẩn hoá qua <see cref="Currency.TryFromCode"/>).
    /// </summary>
    /// <exception cref="ArgumentNullException">Thiếu mã tiền.</exception>
    public static bool IsMismatch(decimal expectedAmount, string expectedCurrency, decimal actualAmount, string actualCurrency)
    {
        ArgumentNullException.ThrowIfNull(expectedCurrency);
        ArgumentNullException.ThrowIfNull(actualCurrency);
        if (!Currency.TryFromCode(expectedCurrency, out var cuaTa) || !Currency.TryFromCode(actualCurrency, out var cuaHang))
            return true;

        return IsMismatch(Money.Cua(expectedAmount, cuaTa), Money.Cua(actualAmount, cuaHang));
    }
}
