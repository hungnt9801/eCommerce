using Microsoft.AspNetCore.Http;

namespace eCommerce.Address;

/// <summary>Đọc header `Idempotency-Key` của request hiện tại cho `ADDR-003` `NormalizeAsync`.</summary>
public class HttpAddressIdempotencyKeyAccessor : IAddressIdempotencyKeyAccessor
{
    public const string TenHeader = "Idempotency-Key";

    private readonly IHttpContextAccessor _http;

    public HttpAddressIdempotencyKeyAccessor(IHttpContextAccessor http) => _http = http;

    public string? LayIdempotencyKey()
    {
        var giaTri = _http.HttpContext?.Request.Headers[TenHeader].ToString();

        return string.IsNullOrWhiteSpace(giaTri) ? null : giaTri;
    }
}
