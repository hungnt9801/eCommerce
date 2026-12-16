using eCommerce.Kernel.Data;

namespace eCommerce.Loyalty;

/// <summary>
/// Nhận diện **vi phạm unique theo TÊN index** (`D-503`; `LOY-001-arch` §3.8 (b); `TC-55`). Công khai (không `internal`) để test đơn vị gọi trực tiếp.
/// Đọc `SqlState` + `ConstraintName` bằng **reflection** để `Loyalty.Application` **không** tham chiếu Npgsql (module trung lập provider — khuôn
/// `LoyaltyAccountResolver.LaViPhamDuyNhat`, `AddressNormalizationAppService`).
/// </summary>
public static class LoyaltyViPhamRangBuoc
{
    /// <summary>Số lớp `InnerException` tối đa được duyệt.</summary>
    private const int SoLopToiDa = 10;

    /// <summary>
    /// `23505` **đúng index tên <paramref name="tenIndex"/>** ở bất kỳ lớp `InnerException` nào (≤ 10 lớp), so tên `Ordinal`.
    /// Tên khác / `SqlState` khác / exception không có thuộc tính ⇒ `false` (rơi về xử lý cũ — không nuốt lỗi lạ).
    /// </summary>
    public static bool LaTrungTheoTen(Exception? ex, string tenIndex)
    {
        for (var i = 0; ex is not null && i < SoLopToiDa; i++, ex = ex.InnerException)
        {
            var kieu = ex.GetType();
            var sqlState = kieu.GetProperty("SqlState")?.GetValue(ex) as string;
            if (!ViPhamRangBuocDb.LaViPhamDuyNhat(sqlState))
            {
                continue;
            }

            var ten = kieu.GetProperty("ConstraintName")?.GetValue(ex) as string;
            if (string.Equals(ten, tenIndex, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
