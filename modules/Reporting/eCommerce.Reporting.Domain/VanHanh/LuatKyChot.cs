using Volo.Abp;

namespace eCommerce.Reporting;

/// <summary>Luật "ngày này có thuộc kỳ đã chốt không" (hàm thuần), dùng với danh sách của <see cref="ICongKyChot.GiuDeGhiAsync"/>.</summary>
public static class LuatKyChot
{
    /// <summary>Kỳ `DaChot` phủ `ngay` (tính cả hai đầu); không có ⇒ `null`.</summary>
    public static KyDaChot? TimKy(IReadOnlyList<KyDaChot> ky, DateOnly ngay)
    {
        ArgumentNullException.ThrowIfNull(ky);

        return ky.FirstOrDefault(x => x.Tu <= ngay && x.Den >= ngay);
    }

    /// <summary>
    /// 🚨 **CỔNG `eCommerce:Reports:0011` Ở ĐƯỜNG GHI** (`REP-001` §3.3 hàng cuối, §8.2 #7): gọi **trước** `DELETE` của `ngay`.
    /// Ném ⇒ UoW của lượt ghi rollback, 0 dòng thay đổi. Cổng ở `StartRebuildAsync` chỉ là báo sớm, không thay được cổng này.
    /// </summary>
    public static void ChanNeuDaChot(IReadOnlyList<KyDaChot> ky, DateOnly ngay)
    {
        if (TimKy(ky, ngay) is { } trung)
        {
            throw new BusinessException(ReportingErrorCodes.KyDaChot)
                .WithData("ngay", ngay)
                .WithData("kyId", trung.Id)
                .WithData("tu", trung.Tu)
                .WithData("den", trung.Den)
                .WithData("lyDo", "Ngày ghi giao một kỳ ĐÃ CHỐT — mở kỳ trước khi tổng hợp/rebuild.");
        }
    }
}
