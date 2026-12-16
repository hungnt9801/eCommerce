namespace eCommerce.ShippingHub.Webhooks;

/// <summary>
/// Hợp đồng xác thực webhook — MỖI HÃNG MỘT IMPLEMENTATION (<c>shp-002</c> §6.1, SRS-delta S3). Vì sao là abstraction: GHTK KHÔNG có HMAC, GHN có chữ ký;
/// nhét xác thực vào một controller chung thì hãng yếu nhất quyết định mức bảo mật của TẤT CẢ.
/// 📌 WP-21 cài <b>0</b> verifier thật (payload/chữ ký GHN/GHTK chưa xác minh — Q1, <c>D-533</c> (5)); phần dùng chung ở <see cref="ShipmentWebhookVerifierBase"/>.
/// </summary>
public interface IShipmentWebhookVerifier
{
    string ProviderCode { get; }

    /// <summary>
    /// Kiểm các lớp xác thực (BR-001) TRƯỚC khi parse payload. Kết quả nói rõ LỚP NÀO thất bại bằng nhãn hữu hạn <see cref="WebhookFailureReasons"/> (nhãn <c>reason</c> của metric).
    /// </summary>
    Task<WebhookVerificationResult> VerifyAsync(WebhookVerificationContext context, CancellationToken cancellationToken = default);

    /// <summary>Chuẩn hoá payload → sự kiện chuẩn của ta. KHÔNG gọi DB, KHÔNG gọi mạng. Sai định dạng ⇒ NÉM <c>BusinessException(0203)</c> hoặc <see cref="System.Text.Json.JsonException"/>.</summary>
    Task<ProviderShipmentEvent> ParseAsync(string rawBody, CancellationToken cancellationToken = default);
}

/// <summary>Chọn <see cref="IShipmentWebhookVerifier"/> theo mã hãng (khuôn <c>ShippingCarrierProviderFactory</c>). Không có ⇒ <c>null</c> ⇒ <c>0207</c> (fail-closed).</summary>
public interface IShipmentWebhookVerifierFactory
{
    IShipmentWebhookVerifier? TryGet(string providerCode);
}
