namespace eCommerce.Address;

/// <summary>
/// Đọc header `Idempotency-Key` của lượt gọi hiện tại (`ADDR-003` §6.3). Tầng Application không tham chiếu
/// HTTP ⇒ bản đọc thật do Host cung cấp.
/// </summary>
public interface IAddressIdempotencyKeyAccessor
{
    /// <summary>`null` khi không có header.</summary>
    string? LayIdempotencyKey();
}

/// <summary>
/// Mặc định cho tiến trình không cắm bản HTTP: **không có khoá** ⇒ `NormalizeAsync` NÉM (fail-closed),
/// không tự sinh khoá thay client.
/// </summary>
internal sealed class KhongCoIdempotencyKey : IAddressIdempotencyKeyAccessor
{
    public string? LayIdempotencyKey() => null;
}
