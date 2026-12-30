using eCommerce.Reporting;
using Volo.Abp;

namespace eCommerce.Tests.Reporting;

public partial class RepVanHanhAppServiceTests
{
    /// <summary>`D-739` ⑥: ngày chưa tới ⇒ `0002`, 0 dòng lượt.</summary>
    [Theory]
    [InlineData(-1, 1)]
    [InlineData(1, 1)]
    public async Task REP003_R5_HieuSuatKenh_ngay_chua_toi__0002_va_khong_chen(int tu, int den)
    {
        var bo = new BoVanHanh(coBoGhi: BaPhepChieuMoi);

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.Admin.StartRebuildAsync(
            Rebuild(RepProjection.HieuSuatKenh, HomNay.AddDays(tu), HomNay.AddDays(den))));

        Assert.Equal(ReportingErrorCodes.KhoangKhongHopLe, loi.Code);
        Assert.Empty(bo.LanChay.TatCa);
    }

    /// <summary>`D-739` (5): `BanHang` không đổi.</summary>
    [Fact]
    public async Task REP003_R5_BanHang_ngay_mai_van_xep_hang_nhu_cu()
    {
        var bo = new BoVanHanh(coBoGhi: BaPhepChieuMoi);

        await bo.Admin.StartRebuildAsync(Rebuild(RepProjection.BanHang, HomQua, HomNay.AddDays(1)));

        Assert.Single(bo.LanChay.TatCa);
    }
}
