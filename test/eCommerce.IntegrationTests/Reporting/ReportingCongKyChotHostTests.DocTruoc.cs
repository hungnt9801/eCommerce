using eCommerce.Reporting;

namespace eCommerce.IntegrationTests;

/// <summary>`REP-003-arch` §5.6 bậc B2 (`D-744` ⑥ (ix)) trên Host thật + PostgreSQL.</summary>
public partial class ReportingCongKyChotHostTests
{
    /// <summary>
    /// `NaN` hợp lệ với `numeric(18,3)` nhưng không đọc được vào `decimal`: chỉ ảnh tồn ngày THỨ HAI hỏng, tức đúng ngày do
    /// tác vụ đọc trước đọc. Khung `DocMotNgayAsync` trong stack chứng minh Host thật có đọc trước (hai tham số tuỳ chọn của
    /// bộ so được DI cấp).
    /// </summary>
    [Fact]
    public async Task D744_ix_tac_vu_doc_truoc_loi_o_ngay_thu_hai__loi_goc_ra_ngoai__ky_khong_chot()
    {
        var (tenant, ngay) = (await TenantDoiChieuAsync(), NgayMoi());
        var kho = await KhoTonAsync(tenant);
        await NhapAsync(tenant, kho, "A", 5, ngay);
        await RebuildTonNgayAsync(tenant, ngay, ngay.AddDays(2));
        await RebuildVongQuayAsync(tenant, ngay, ngay.AddDays(2));
        await SuaAsync(
            """
            update "RptInventoryDailySnapshots" set "ClosingOnHand" = 'NaN' where "TenantId" = $1 and "BusinessDate" = $2
            """, tenant, ngay.AddDays(1));

        var loi = await Assert.ThrowsAsync<InvalidCastException>(() => ChotThatAsync(tenant, ngay, ngay.AddDays(2)));

        Assert.Contains("DocMotNgayAsync", loi.StackTrace);
        Assert.DoesNotContain(await KyTonAsync(tenant), x => x.Status == RepPeriodStatus.DaChot);
        Assert.Empty(await LechTonAsync(tenant));

        // Sửa xong chốt được ngay: khoá 3201 và khoá Redis đã nhả.
        await SuaAsync(
            """
            update "RptInventoryDailySnapshots" set "ClosingOnHand" = 5 where "TenantId" = $1 and "BusinessDate" = $2
            """, tenant, ngay.AddDays(1));
        Assert.Equal(RepPeriodStatus.DaChot, (await ChotThatAsync(tenant, ngay, ngay.AddDays(2))).Status);
    }
}
