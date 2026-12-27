using eCommerce.Reporting;
using Volo.Abp;

namespace eCommerce.Tests.Reporting;

/// <summary>`REP-002-arch` §4.1–§4.2 — phần thuần của cổng kỳ chốt: luật tìm kỳ, khoá theo tenant, hạn chờ mặc định.</summary>
public class LuatKyChotTests
{
    private static readonly DateOnly Tu = new(2026, 11, 1);
    private static readonly DateOnly Den = new(2026, 11, 30);
    private static readonly KyDaChot Ky = new(Guid.NewGuid(), Tu, Den, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(29, true)]
    [InlineData(30, false)]
    public void Ky_phu_ca_hai_dau(int lechTuNgayDau, bool thuocKy)
    {
        var ngay = Tu.AddDays(lechTuNgayDau);

        Assert.Equal(thuocKy ? Ky : null, LuatKyChot.TimKy([Ky], ngay));

        var loi = Record.Exception(() => LuatKyChot.ChanNeuDaChot([Ky], ngay));

        if (!thuocKy)
        {
            Assert.Null(loi);
            return;
        }

        var nghiepVu = Assert.IsType<BusinessException>(loi);
        Assert.Equal(ReportingErrorCodes.KyDaChot, nghiepVu.Code);
        Assert.Equal((ngay, Ky.Id), (nghiepVu.Data["ngay"], nghiepVu.Data["kyId"]));
    }

    [Fact]
    public void Nhieu_ky__tra_dung_ky_phu_ngay__khong_co_ky_thi_null()
    {
        var ky12 = new KyDaChot(Guid.NewGuid(), Den.AddDays(1), Den.AddDays(31), Ky.ChotLucUtc);

        Assert.Equal(ky12, LuatKyChot.TimKy([Ky, ky12], Den.AddDays(1)));
        Assert.Null(LuatKyChot.TimKy([], Tu));
    }

    [Fact]
    public void Khoa_tenant_la_XOR_bon_int_cua_Guid__host_bang_0()
    {
        Assert.Equal(0, ReportingLockKeys.KhoaTenant(null));

        // Giá trị ghim: đổi công thức thì hai bản Host chạy song song lúc triển khai không thấy khoá của nhau.
        var id = new Guid([1, 0, 0, 0, 2, 0, 0, 0, 4, 0, 0, 0, 0, 0, 0, 0x80]);
        Assert.Equal(unchecked((int)0x80000007), ReportingLockKeys.KhoaTenant(id));
    }

    [Fact]
    public void Ba_khong_gian_khoa_khac_nhau_va_co_ten()
    {
        Assert.Equal(
            (3201, 3202, 3203),
            (ReportingLockKeys.KhongGianKyChot, ReportingLockKeys.KhongGianGhiDonHang, ReportingLockKeys.KhongGianDoiChieu));
        Assert.Equal("report:pg:ky-chot", ReportingLockKeys.TenKhongGian(ReportingLockKeys.KhongGianKyChot));
        Assert.Equal("report:pg:ghi-don-hang", ReportingLockKeys.TenKhongGian(ReportingLockKeys.KhongGianGhiDonHang));
        Assert.Equal("report:pg:doi-chieu", ReportingLockKeys.TenKhongGian(ReportingLockKeys.KhongGianDoiChieu));
        Assert.Throws<ArgumentOutOfRangeException>(() => ReportingLockKeys.TenKhongGian(0));
    }

    [Fact]
    public void Han_cho_mac_dinh__ghi_30_giay__chot_2_giay()
    {
        var tuyChon = new ReportingOptions();

        Assert.Equal((30, 2), (tuyChon.ChoKhoaGhiGiay, tuyChon.ChoKhoaChotGiay));
    }
}
