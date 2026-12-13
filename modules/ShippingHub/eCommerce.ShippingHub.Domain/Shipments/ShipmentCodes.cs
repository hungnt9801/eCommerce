using System.Globalization;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>Mã đơn gửi hãng — hàm thuần (<c>D-109</c> (1), BR-SHP-001-022). DÙNG CHUNG mọi adapter.</summary>
public static class ShipmentCodes
{
    /// <summary>
    /// <c>"{orderId:N}-{generation}"</c> (ASCII, ≤ 43 ký tự: 32 + 1 + tối đa 10 chữ số). <c>Generation</c> chỉ tăng khi tạo <c>Shipment</c> MỚI;
    /// retry cùng <c>Shipment</c> KHÔNG đổi mã; 🚨 CẤM ghép <c>attemptNo</c>/<c>SubmitAttemptCount</c> hay <c>Guid.NewGuid()</c> vào mã.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="orderId"/> rỗng.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="generation"/> &lt; 1.</exception>
    public static string TaoClientOrderCode(Guid orderId, int generation)
    {
        if (orderId == Guid.Empty)
            throw new ArgumentException("OrderId bắt buộc.", nameof(orderId));
        if (generation < 1)
            throw new ArgumentOutOfRangeException(nameof(generation), generation, "Generation phải ≥ 1 (D-109).");

        return string.Create(CultureInfo.InvariantCulture, $"{orderId:N}-{generation}");
    }
}
