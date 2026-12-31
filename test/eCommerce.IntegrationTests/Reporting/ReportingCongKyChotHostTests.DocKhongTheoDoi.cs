using eCommerce.Orders;
using eCommerce.Pos;
using eCommerce.Reporting;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Domain.Repositories;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `D-754` ⑥(i)(ii) (`REP-003` lát 8b): đối chiếu và chốt kỳ đọc không theo dõi entity. Đọc change tracker TRƯỚC khi UoW hoàn tất,
/// trên PostgreSQL thật: bộ giả trong bộ nhớ không có change tracker.
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    private static readonly Type[] KieuKhongDuocTheoDoi =
    [
        typeof(Order), typeof(OrderLine), typeof(RetailBill), typeof(RetailBillLine),
        typeof(RptFactSalesLine), typeof(RptAggDailySales), typeof(RptChannelDailyPerformance)
    ];

    /// <summary>Một đơn online và một hoá đơn quầy cùng ngày, đã tổng hợp; cả bảy bảng phải có dòng thì ca mới không xanh rỗng.</summary>
    private async Task<DateOnly> GieoDuBayBangAsync()
    {
        var ngay = NgayMoi();
        var donId = await GieoDonAsync(ngay, soDong: 2);
        await GieoHoaDonAsync(ngay);
        await TrongUowAsync(sp => RebuildAsync(sp, ngay));

        var dem = await TrongUowAsync(async sp =>
        {
            var tu = ngay.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            var den = tu.AddDays(1);
            var hoaDon = await sp.GetRequiredService<IRepository<RetailBill, Guid>>()
                .GetListAsync(x => x.CreationTime >= tu && x.CreationTime < den);
            var hoaDonIds = hoaDon.Select(x => x.Id).ToList();
            var fact = await sp.GetRequiredService<IRepository<RptFactSalesLine, Guid>>().GetListAsync(x => x.BusinessDate == ngay);

            return new long[]
            {
                await sp.GetRequiredService<IRepository<Order, Guid>>().CountAsync(x => x.Id == donId),
                await sp.GetRequiredService<IRepository<OrderLine, Guid>>().CountAsync(x => x.OrderId == donId),
                hoaDon.Count,
                await sp.GetRequiredService<IRepository<RetailBillLine, Guid>>().CountAsync(x => hoaDonIds.Contains(x.RetailBillId)),
                fact.Where(x => x.Nguon == NguonBaoCao.DonHang).Count(),
                await sp.GetRequiredService<IRepository<RptAggDailySales, Guid>>().CountAsync(x => x.BusinessDate == ngay),
                await sp.GetRequiredService<IRepository<RptChannelDailyPerformance, Guid>>().CountAsync(x => x.BusinessDate == ngay)
            };
        });

        Assert.All(dem, x => Assert.True(x > 0, "Gieo thiếu dòng: " + string.Join(",", dem)));
        return ngay;
    }

    /// <summary>Kiểu của mọi entity đang bị theo dõi trong UoW hiện tại, trên mọi DbContext chứa bảy bảng và bảng kỳ chốt.</summary>
    private static async Task<List<Type>> DangTheoDoiAsync(IServiceProvider sp)
    {
        var db = new[]
        {
            await sp.GetRequiredService<IRepository<Order, Guid>>().GetDbContextAsync(),
            await sp.GetRequiredService<IRepository<OrderLine, Guid>>().GetDbContextAsync(),
            await sp.GetRequiredService<IRepository<RetailBill, Guid>>().GetDbContextAsync(),
            await sp.GetRequiredService<IRepository<RetailBillLine, Guid>>().GetDbContextAsync(),
            await sp.GetRequiredService<IRepository<RptFactSalesLine, Guid>>().GetDbContextAsync(),
            await sp.GetRequiredService<IRepository<RptAggDailySales, Guid>>().GetDbContextAsync(),
            await sp.GetRequiredService<IRepository<RptChannelDailyPerformance, Guid>>().GetDbContextAsync(),
            await sp.GetRequiredService<IRepository<RepPeriodClose, Guid>>().GetDbContextAsync()
        };

        return db.Distinct().SelectMany(x => x.ChangeTracker.Entries()).Select(x => x.Entity.GetType()).ToList();
    }

    private static void KiemKhongTheoDoi(List<Type> dangTheoDoi)
        => Assert.Empty(dangTheoDoi.Where(x => KieuKhongDuocTheoDoi.Any(k => k.IsAssignableFrom(x)))
            .GroupBy(x => x.Name).Select(x => $"{x.Key}={x.Count()}"));

    [Fact]
    public async Task D754_i_doi_chieu_BanHang_va_HieuSuatKenh_khong_theo_doi_entity_nao_cua_bay_bang()
    {
        var ngay = await GieoDuBayBangAsync();

        var (kenh, banHang, dangTheoDoi) = await TrongUowAsync(async sp =>
        {
            var b = await DoiChieuAsync(sp, ngay);
            var k = await DoiChieuAsync(sp, ngay, RepProjection.HieuSuatKenh);
            return (k, b, await DangTheoDoiAsync(sp));
        });

        Assert.Equal((1, 0, 1, 0), (banHang.SoNgayDaSo, banHang.SoDongLech, kenh.SoNgayDaSo, kenh.SoDongLech));
        Assert.Contains(typeof(RepRunLog), dangTheoDoi);   // đúng change tracker của lượt này
        KiemKhongTheoDoi(dangTheoDoi);
    }

    [Fact]
    public async Task D754_ii_sau_tron_luot_chot_ky_khong_theo_doi_entity_nao_cua_bay_bang()
    {
        var ngay = await GieoDuBayBangAsync();

        var (ky, dangTheoDoi) = await TrongUowAsync(async sp => (await ChotAsync(sp, ngay), await DangTheoDoiAsync(sp)));

        Assert.Equal(RepPeriodStatus.DaChot, ky.Status);
        Assert.Contains(typeof(RepPeriodClose), dangTheoDoi);   // đúng change tracker của lượt này
        KiemKhongTheoDoi(dangTheoDoi);
    }
}
