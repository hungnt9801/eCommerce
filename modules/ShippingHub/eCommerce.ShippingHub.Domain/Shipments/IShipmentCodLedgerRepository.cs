namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// Cửa DUY NHẤT đổi <c>ShpShipments.CodAmount</c> sau khi tạo vận đơn (<c>shp-003</c> §8.1 #15): so-và-đặt theo <b>giá trị</b>, không theo <c>xmin</c> —
/// webhook đổi <c>Status</c> cùng hàng không được làm hỏng lần ghi khi hãng đã áp số mới.
/// </summary>
public interface IShipmentCodLedgerRepository
{
    /// <summary>Đặt <c>CodAmount</c> + <c>CodLastConfirmedAtUtc</c> khi số đang lưu còn bằng <paramref name="oldCodAmount"/>. Chạy trong UoW của bên gọi.</summary>
    /// <returns><c>false</c> ⇒ số đang lưu đã khác, 0 thay đổi.</returns>
    Task<bool> TrySetCodAmountAsync(Guid shipmentId, decimal oldCodAmount, decimal newCodAmount, DateTime confirmedAtUtc, CancellationToken cancellationToken = default);
}
