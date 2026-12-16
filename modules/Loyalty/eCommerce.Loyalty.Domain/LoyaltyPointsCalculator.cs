using eCommerce.Kernel.Money;
using Volo.Abp;

namespace eCommerce.Loyalty;

/// <summary>
/// **Hàm thuần tính điểm** (không IO, không đồng hồ): cộng điểm `Floor2` (`BR-007`) và thu hồi luỹ kế khi trả hàng
/// (`BR-021`, `D-165`). Điểm là `decimal`; **không** so `==`; **không** làm tròn ngầm của CLR.
/// </summary>
public static class LoyaltyPointsCalculator
{
    /// <summary>Làm tròn **XUỐNG** tới 2 chữ số thập phân (<see cref="LoyaltyConsts.PointScale"/>), tường minh.</summary>
    public static decimal Floor2(decimal value)
        => decimal.Floor(value * 100m) / 100m;

    /// <summary>
    /// Điểm cộng của đơn = `Floor2(tienHang × EarningRate)` (`TC-01`/`TC-02`). Tiền phải là **VND** (khác tiền tệ ⇒ **NÉM**,
    /// không tự quy đổi — T2); tiền âm ⇒ lỗi tham số. Kết quả `0` hợp lệ (rule `EarningRate = 0` hoặc `Floor2` ra 0 —
    /// người gọi **không** ghi `Earn`/lô, `D-494`).
    /// </summary>
    public static decimal CalculateEarn(Money tienHang, LoyaltyProgramRule rule)
    {
        if (tienHang.Currency != Currency.Vnd)
            throw new ArgumentException("Điểm chỉ tính trên tiền VND.", nameof(tienHang));
        if (tienHang.Amount < 0m)
            throw new ArgumentOutOfRangeException(nameof(tienHang), "Tiền hàng không được âm.");
        return Floor2(tienHang.Amount * rule.EarningRate);
    }

    /// <summary>
    /// **Thu hồi luỹ kế** của một kỳ trả: `Floor2(E×V/T) − Floor2(E×V_trước/T)` (`BR-021`, `D-165`).
    /// <list type="bullet">
    /// <item>No-op **phần điểm** (xét **trước**, không ném): `E &lt;= 0` ∨ `T == 0` ⇒ `0`.</item>
    /// <item>Ngược lại `T &lt; 0` ∨ `V_trước &lt; 0` ∨ `V &lt; V_trước` ∨ `V &gt; T` ⇒ **NÉM** `0015` (0 ghi).</item>
    /// <item>Trả hết (`V = T`) ⇒ Σ các kỳ = `Floor2(E)` = `E` (E đã là bội của 0,01).</item>
    /// </list>
    /// Kẹp `0` do số dư khách **không** xử lý ở đây (tầng cổng): phần hụt **không** thu lại ở phiếu sau (`BR-017`) —
    /// `V_trước` luôn là phần **yêu cầu**, không phải phần đã đảo thực.
    /// </summary>
    public static decimal ComputeReturnPoints(decimal e, decimal t, decimal v, decimal vTruoc)
    {
        // No-op phần điểm XÉT TRƯỚC (SRS §6.2 `0015`): E <= 0 ∨ T == 0 ⇒ 0, không ném. `T < 0` luôn là vi phạm bất biến.
        if (e <= 0m)
            return 0m;
        if (t < 0m)
            throw KhongHopLe(e, t, v, vTruoc);
        if (t <= 0m)
            return 0m;
        if (vTruoc < 0m || v < vTruoc || v > t)
            throw KhongHopLe(e, t, v, vTruoc);
        return Floor2(e * v / t) - Floor2(e * vTruoc / t);
    }

    private static BusinessException KhongHopLe(decimal e, decimal t, decimal v, decimal vTruoc)
        => new BusinessException(LoyaltyErrorCodes.InvalidReturnParameters)
            .WithData("E", e).WithData("T", t).WithData("V", v).WithData("V_truoc", vTruoc);
}
