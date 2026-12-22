using eCommerce.Kernel.Data;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// Nhận diện <b>vi phạm unique theo TÊN index</b> (khuôn <c>LoyaltyViPhamRangBuoc</c>): <c>23505</c> đúng index <c>tenIndex</c> ở bất kỳ lớp <c>InnerException</c> nào (≤ 10 lớp).
/// Đọc <c>SqlState</c> + <c>ConstraintName</c> bằng reflection để <c>ShippingHub.Application</c> KHÔNG tham chiếu Npgsql. Tên khác / SqlState khác ⇒ <c>false</c> (không nuốt lỗi lạ).
/// </summary>
public static class ShippingHubViPhamRangBuoc
{
    private const int SoLopToiDa = 10;

    public static bool LaTrungTheoTen(Exception? ex, string tenIndex)
    {
        for (var i = 0; ex is not null && i < SoLopToiDa; i++, ex = ex.InnerException)
        {
            var kieu = ex.GetType();
            var sqlState = kieu.GetProperty("SqlState")?.GetValue(ex) as string;
            if (!ViPhamRangBuocDb.LaViPhamDuyNhat(sqlState))
                continue;

            var ten = kieu.GetProperty("ConstraintName")?.GetValue(ex) as string;
            if (string.Equals(ten, tenIndex, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    /// <summary>Trùng <c>UX_ShpShipments_…_OrderId_Generation</c> hoặc <c>UX_ShpShipments_…_ClientOrderCode</c> — hai hàng rào cuối của Pha 1 (đã có người tạo vận đơn cho đơn).</summary>
    public static bool LaTrungVanDonCuaDon(Exception? ex)
        => LaTrungTheoTen(ex, ShippingHubConsts.IndexNames.UxShipmentOrderGeneration)
           || LaTrungTheoTen(ex, ShippingHubConsts.IndexNames.UxShipmentClientOrderCode);

    /// <summary>Trùng một trong ba unique của <c>ShpCodAdjustments</c> — có luồng khác vừa ghi yêu cầu cho cùng vận đơn (khoá phân tán mất hiệu lực giữa chừng).</summary>
    public static bool LaTrungYeuCauDoiCod(Exception? ex)
        => LaTrungTheoTen(ex, ShippingHubConsts.IndexNames.UxCodAdjustmentIdempotencyKey)
           || LaTrungTheoTen(ex, ShippingHubConsts.IndexNames.UxCodAdjustmentOpen)
           || LaTrungTheoTen(ex, ShippingHubConsts.IndexNames.UxCodAdjustmentAttemptNo);
}
