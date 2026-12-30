using eCommerce.Kernel.Money;

namespace eCommerce.Reporting;

/// <summary>Một nhóm dòng fact giống hệt nhau về số lượng và đơn giá vốn. `DonGiaVon = null` = thiếu giá vốn (`CostMissing`).</summary>
/// <param name="SoDong">Số dòng fact trong nhóm.</param>
public readonly record struct NhomGiaVon(decimal SoLuong, decimal? DonGiaVon, int SoDong);

/// <summary>
/// **HÀM THUẦN CỦA LÃI GỘP** (`REP-002` §6.3, `REP-002-arch` §6.2): không DB, không cấu hình, không số hạng thuế (doanh thu báo cáo
/// đã là chưa VAT). Loại tiền luôn là VND vì fact chỉ chứa đơn giá vốn đã qua guard loại tiền.
/// </summary>
public static class TinhLaiGop
{
    /// <summary>
    /// Tiền giá vốn của MỘT dòng. Đây là lần làm tròn duy nhất: đơn giá giữ nguyên bốn chữ số thập phân tới khi nhân xong, và tổng của
    /// các dòng không làm tròn lại (`D-566`).
    /// </summary>
    public static Money GiaVonDong(decimal soLuong, decimal donGiaVon, IRoundingPolicy lamTron)
    {
        ArgumentNullException.ThrowIfNull(lamTron);

        return lamTron.Round(Money.Vnd(donGiaVon) * soLuong);
    }

    /// <summary>Σ tiền giá vốn các dòng. Có dòng thiếu giá vốn ⇒ `null`, không trả tổng của phần đã biết.</summary>
    public static Money? GiaVon(IEnumerable<NhomGiaVon> nhom, IRoundingPolicy lamTron)
    {
        ArgumentNullException.ThrowIfNull(nhom);

        var tong = Money.Zero(Currency.Vnd);

        foreach (var x in nhom)
        {
            if (x.DonGiaVon is not { } donGiaVon)
            {
                return null;
            }

            tong += GiaVonDong(x.SoLuong, donGiaVon, lamTron) * x.SoDong;
        }

        return tong;
    }

    /// <summary>
    /// Lãi gộp sau phí (`D-570`): chỉ phép trừ các số đã chốt nên không làm tròn. Một số hạng chưa biết ⇒ `null`, không coi là `0`.
    /// </summary>
    public static Money? LaiGop(Money doanhThu, Money? giaVon, Money? phiSan, Money? phiShip)
    {
        ArgumentNullException.ThrowIfNull(doanhThu);

        return giaVon is null || phiSan is null || phiShip is null ? null : doanhThu - giaVon - phiSan - phiShip;
    }

    /// <summary>Lãi gộp 1 của ô kênh (`D-181`): trước phí sàn và phí ship. Giá vốn chưa biết ⇒ `null`.</summary>
    public static Money? LaiGop1(Money doanhThu, Money? giaVon)
    {
        ArgumentNullException.ThrowIfNull(doanhThu);

        return giaVon is null ? null : doanhThu - giaVon;
    }

    /// <summary>
    /// Lãi gộp 2 của ô kênh (`D-181`): phí trống thì KHÔNG trừ, ô mang số đếm đơn thiếu phí làm cảnh báo (`D-692`). Khác
    /// <see cref="LaiGop"/>, hàm đó trả trống khi phí trống. <paramref name="laiGop1"/> trống ⇒ `null`.
    /// </summary>
    public static Money? LaiGop2(Money? laiGop1, Money? phiSan, Money? phiShip)
    {
        if (laiGop1 is null)
        {
            return null;
        }

        var sauPhiSan = phiSan is null ? laiGop1 : laiGop1 - phiSan;

        return phiShip is null ? sauPhiSan : sauPhiSan - phiShip;
    }
}
