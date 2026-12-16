using Microsoft.AspNetCore.Http;

namespace eCommerce.Loyalty;

/// <summary>Đọc header `Idempotency-Key` của request hiện tại cho `LOY-001` `POST redeem` (BR-013; khuôn `HttpAddressIdempotencyKeyAccessor`).</summary>
public class HttpLoyaltyIdempotencyKeyAccessor : ILoyaltyIdempotencyKeyAccessor
{
    public const string TenHeader = "Idempotency-Key";

    private readonly IHttpContextAccessor _http;

    public HttpLoyaltyIdempotencyKeyAccessor(IHttpContextAccessor http) => _http = http;

    public string? LayIdempotencyKey()
    {
        var giaTri = _http.HttpContext?.Request.Headers[TenHeader].ToString();

        return string.IsNullOrWhiteSpace(giaTri) ? null : giaTri;
    }
}
