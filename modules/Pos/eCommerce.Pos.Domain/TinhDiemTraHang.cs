using Volo.Abp;

namespace eCommerce.Pos;

/// <summary>
/// 🚨 **HÀM THUẦN: `T`/`V`/`V_trước` CHO CỔNG THU HỒI ĐIỂM KHI TRẢ HÀNG** (`WP-31`, `LOY-001-arch` §3.2 mục 4, `D-491` (2)).
///
/// 📌 **Công thức (theo DÒNG, không theo tổng hoá đơn):**
/// <code>
/// f_i(q) = Round(Amount_i × q / Quantity_i, 2, AwayFromZero)      Amount_i = thành tiền dòng SAU chiết khấu dòng (HoanTat đặt)
/// T       = Σ f_i(Quantity_i)
/// V       = Σ f_i(ReturnedQuantity_i SAU phiếu)
/// V_trước = Σ f_i(ReturnedQuantity_i TRƯỚC phiếu)
/// </code>
/// ⇒ `0 ≤ V_trước ≤ V ≤ T`; trả hết ⇒ `V = T` ⇒ Σ thu hồi = `E`. 🚨 **KHÔNG** dùng `Subtotal − DiscountTotal`/`GoodsAmount`
/// cho `T`/`V` (chiết khấu tổng bỏ khỏi cả hai vế; `GoodsAmount` tính bằng giá TRƯỚC chiết khấu — nợ có chủ, `D-491` (3)).
///
/// 🔒 Người gọi phải **chụp `ReturnedQuantity` TRƯỚC `foreach (input.Lines)` và SAU khi `foreach` kết thúc** (không chụp trong
/// vòng `CongTra`: từ dòng yêu cầu thứ hai `V_trước` đã gồm phần vừa trả). Hàm này không đọc DB, không có trạng thái.
/// </summary>
public static class TinhDiemTraHang
{
    /// <summary>Một dòng hoá đơn gốc: thành tiền sau chiết khấu dòng, SL bán, SL đã trả trước/sau phiếu.</summary>
    public sealed record Dong(decimal ThanhTien, decimal SoLuong, decimal DaTraTruoc, decimal DaTraSau);

    /// <summary>`T` (toàn hoá đơn), `V` (luỹ kế sau phiếu), `V_trước` (luỹ kế trước phiếu) — VND, 2 chữ số.</summary>
    public sealed record KetQua(decimal T, decimal V, decimal VTruoc);

    /// <summary>`f_i(q)` — phần thành tiền dòng ứng với `q` đơn vị, làm tròn 2 chữ số (`AwayFromZero`).</summary>
    public static decimal PhanThanhTien(decimal thanhTien, decimal soLuongDong, decimal q)
    {
        if (soLuongDong <= 0m)
        {
            throw new BusinessException(PosErrorCodes.SoLuongKhongHopLe)
                .WithData("soLuong", soLuongDong)
                .WithData("lyDo", "Số lượng dòng hoá đơn gốc phải LỚN HƠN 0 để chia thành tiền theo dòng.");
        }

        return Math.Round(thanhTien * q / soLuongDong, 2, MidpointRounding.AwayFromZero);
    }

    public static KetQua Tinh(IEnumerable<Dong> dong)
    {
        var t = 0m;
        var v = 0m;
        var vTruoc = 0m;

        foreach (var d in dong)
        {
            t += PhanThanhTien(d.ThanhTien, d.SoLuong, d.SoLuong);
            v += PhanThanhTien(d.ThanhTien, d.SoLuong, d.DaTraSau);
            vTruoc += PhanThanhTien(d.ThanhTien, d.SoLuong, d.DaTraTruoc);
        }

        return new KetQua(t, v, vTruoc);
    }
}
