namespace eCommerce.ShippingHub.Carriers;

/// <summary>
/// Cổng ĐỌC trạng thái vận đơn ở hãng cho đối soát (<c>SHP-002-arch</c> §3.4, S9) = interface TUỲ CHỌN (thêm, KHÔNG đổi <see cref="IShippingCarrierProvider"/> — khuôn <see cref="IShippingCarrierLookup"/>).
/// GHN CHƯA cài (endpoint tra trạng thái chưa xác minh — Q1, R3-2; cấm suy đoán) ⇒ <see cref="IShippingCarrierProviderFactory.TryGetStatusReader"/> trả <c>null</c> ⇒ đối soát <c>NotSupported</c>.
/// Implementation KHÔNG ném cho lỗi hãng/mạng — trả <see cref="CarrierShipmentStatusResult.Failure"/> (khuôn <c>D-129</c>); <c>ShipmentReconciler</c> vẫn bắt ngoại lệ lạ (fail-closed, đếm như thất bại).
/// </summary>
public interface IShippingCarrierStatusReader
{
    string ProviderCode { get; }

    /// <param name="providerTrackingCode">Mã vận đơn của hãng (khác rỗng — đã được vị từ "đủ điều kiện đối soát" bảo đảm).</param>
    Task<CarrierShipmentStatusResult> GetStatusAsync(string providerTrackingCode, CancellationToken ct = default);
}
