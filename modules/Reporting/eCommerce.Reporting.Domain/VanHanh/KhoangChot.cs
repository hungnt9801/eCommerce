using Volo.Abp;

namespace eCommerce.Reporting;

/// <summary>
/// **KHOẢNG NGÀY CỦA KỲ CHỐT** — hàm THUẦN (`REP-001` §3.5).
/// 🔒 `to >= from` và ≤ **366** ngày (tái dùng trần `KhoangTongHop.SoNgayToiDa`).
/// </summary>
public static class KhoangChot
{
    /// <summary>`true` nếu khoảng hợp lệ; `false` nếu sai (dùng cho tiền kiểm không ném).</summary>
    public static bool HopLe(DateOnly fromDate, DateOnly toDate)
    {
        try
        {
            Kiem(fromDate, toDate);
            return true;
        }
        catch (BusinessException)
        {
            return false;
        }
    }

    /// <summary>Kiểm khoảng — NÉM `0002` (đảo) hoặc `0003` (quá dài).</summary>
    public static void Kiem(DateOnly fromDate, DateOnly toDate)
    {
        if (toDate < fromDate)
        {
            throw new BusinessException(ReportingErrorCodes.KhoangKhongHopLe)
                .WithData("tu", fromDate)
                .WithData("den", toDate)
                .WithData("lyDo", "Ngày bắt đầu PHẢI ≤ ngày kết thúc.");
        }

        var soNgay = toDate.DayNumber - fromDate.DayNumber + 1;

        if (soNgay > KhoangTongHop.SoNgayToiDa)
        {
            throw new BusinessException(ReportingErrorCodes.KhoangQuaDai)
                .WithData("tu", fromDate)
                .WithData("den", toDate)
                .WithData("soNgay", soNgay)
                .WithData("toiDa", KhoangTongHop.SoNgayToiDa);
        }
    }

    /// <summary>
    /// Chỉ chốt kỳ đã kết thúc (`D-712`): `toDate ≥ homNay` (ngày kinh doanh) ⇒ NÉM `0002`. Không gộp vào <see cref="Kiem"/>:
    /// rebuild và đối chiếu phải chạy được cho hôm nay.
    /// </summary>
    public static void KiemDaKetThuc(DateOnly toDate, DateOnly homNay)
    {
        if (toDate >= homNay)
        {
            throw new BusinessException(ReportingErrorCodes.KhoangKhongHopLe)
                .WithData("den", toDate)
                .WithData("homNay", homNay)
                .WithData("lyDo", "Kỳ chưa kết thúc — ngày cuối kỳ muộn nhất chốt được là hôm qua.");
        }
    }

    /// <summary>
    /// Ô hiệu suất kênh có số ngay trong ngày nên rebuild tới hôm nay được, nhưng không được tổng hợp ngày chưa tới (`D-739`):
    /// `toDate > homNay` ⇒ NÉM `0002`.
    /// </summary>
    public static void KiemKhongSauHomNay(DateOnly toDate, DateOnly homNay)
    {
        if (toDate > homNay)
        {
            throw new BusinessException(ReportingErrorCodes.KhoangKhongHopLe)
                .WithData("den", toDate)
                .WithData("homNay", homNay)
                .WithData("lyDo", "Ngày chưa tới — ngày cuối của khoảng muộn nhất là hôm nay.");
        }
    }

    /// <summary>
    /// `TonKho` là ảnh **trạng thái hiện tại** ⇒ rebuild CHỈ cho `from == to == hôm nay` (ngày kinh doanh).
    /// Ngày quá khứ / projection không hỗ trợ ⇒ NÉM `KhongHoTroRebuild` = `0013` (`D-272`).
    /// </summary>
    public static void KiemRebuildTonKho(RepProjection projection, DateOnly fromDate, DateOnly toDate, DateOnly homNay)
    {
        if (projection == RepProjection.TonKho && !(fromDate == homNay && toDate == homNay))
        {
            throw new BusinessException(ReportingErrorCodes.KhongHoTroRebuild)
                .WithData("projection", projection.ToString())
                .WithData("homNay", homNay)
                .WithData("lyDo", "Ảnh tồn kho là trạng thái hiện tại — CHỈ rebuild cho hôm nay.");
        }
    }

    /// <summary>Chốt kỳ khi còn dòng lệch **mở** ⇒ NÉM `ConLechChuaXuLy` = `0014` (không chốt được).</summary>
    public static void KiemConLechChuaXuLy(int soDongMo)
    {
        if (soDongMo > 0)
        {
            throw new BusinessException(ReportingErrorCodes.ConLechChuaXuLy)
                .WithData("soDongMo", soDongMo)
                .WithData("lyDo", "Còn dòng lệch CHƯA XỬ LÝ trong kỳ — không được chốt.");
        }
    }
}
