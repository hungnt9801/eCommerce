namespace eCommerce.Loyalty;

/// <summary>
/// Đọc header `Idempotency-Key` của lượt gọi hiện tại cho `POST redeem` (`LOY-001` §6.1, BR-013; khuôn `IAddressIdempotencyKeyAccessor`).
/// Tầng Application không tham chiếu HTTP ⇒ bản đọc thật do **Host** cung cấp (đè bản mặc định bên dưới).
/// </summary>
public interface ILoyaltyIdempotencyKeyAccessor
{
    /// <summary>`null` khi không có header (⇒ `redeem` NÉM `0006`, fail-closed).</summary>
    string? LayIdempotencyKey();
}

/// <summary>Mặc định cho tiến trình không cắm bản HTTP: **không có khoá** ⇒ `redeem` NÉM `0006` — không tự sinh khoá thay bên gọi.</summary>
internal sealed class KhongCoIdempotencyKey : ILoyaltyIdempotencyKeyAccessor
{
    public string? LayIdempotencyKey() => null;
}
