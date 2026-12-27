using eCommerce.Inventory;
using eCommerce.Reporting;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.SettingManagement;

namespace eCommerce.IntegrationTests;

/// <summary>`REP-002` lát 2g (`D-686`, `D-709`, `REP-002-arch` §5.7) — một NHỊP ĐỦ của worker thật trên PostgreSQL.</summary>
public partial class ReportingCongKyChotHostTests
{
    private Task NhipDayDuAsync() => MotLuotWorkerAsync<ReportingAggregationWorker>();

    /// <summary>Hai tenant mới, `A` đứng trước `B` theo thứ tự chạy.</summary>
    private static (Guid A, Guid B) HaiTenant()
    {
        var ds = new[] { Guid.NewGuid(), Guid.NewGuid() }.Order().ToArray();
        return (ds[0], ds[1]);
    }

    private Task<List<Guid>> HoaDonCuaFactAsync(Guid? tenant)
        => TrongUowAsync(async sp => (await sp.GetRequiredService<IRepository<RptFactSalesLine, Guid>>().GetListAsync())
            .Select(x => x.DocumentId).ToList(), tenant);

    private Task GieoMocAsync(Guid tenant, DateOnly ngay)
        => TrongUowAsync(async sp =>
        {
            foreach (var nguon in new[] { NguonBaoCao.BanLe, NguonBaoCao.DonHang })
            {
                var moc = new RptWatermark(Guid.NewGuid(), nguon);
                moc.GhiNhan(ngay, DateTime.UtcNow, 0);
                await sp.GetRequiredService<IRepository<RptWatermark, Guid>>().InsertAsync(moc);
            }

            return true;
        }, tenant);

    /// <summary>Đỏ trên code cũ: job chạy một lượt ở host nên tenant có 0 fact.</summary>
    [Fact]
    public async Task TC93_TC12_mot_nhip__moi_tenant_co_du_fact_va_chi_cua_minh()
    {
        var ((a, b), homNay) = (HaiTenant(), await HomNayAsync());
        var cuaA = await HoaDonAsync(a, homNay);
        var cuaB = await HoaDonAsync(b, homNay);
        var cuaHost = await HoaDonAsync(null, homNay);

        await NhipDayDuAsync();

        Assert.Equal([cuaA], await HoaDonCuaFactAsync(a));
        Assert.Equal([cuaB], await HoaDonCuaFactAsync(b));
        // Host dùng DB chung nên còn dữ liệu của ca khác: chỉ đòi có chứng từ của mình và không có của A, B.
        var factHost = await HoaDonCuaFactAsync(null);
        Assert.Contains(cuaHost, factHost);
        Assert.DoesNotContain(cuaA, factHost);
        Assert.DoesNotContain(cuaB, factHost);
        // Số gộp: mỗi tenant đúng một hoá đơn 100.000, lọt dữ liệu tenant khác thì tổng lớn hơn.
        Assert.Equal([100_000m], (await OAsync(a)).Values);
        Assert.Equal([100_000m], (await OAsync(b)).Values);
        Assert.Single(await NhatKyLuotAsync(a), x => x.Status == RepRunStatus.Succeeded && x.TenantId == a);
        Assert.Single(await NhatKyLuotAsync(b), x => x.Status == RepRunStatus.Succeeded && x.TenantId == b);
    }

    /// <summary>
    /// `REP-002-arch` §5.7 hàng "Danh sách tenant": tenant chỉ có MỘT trong bốn nguồn vẫn được liệt kê (đơn sàn chỉ sinh đơn hàng).
    /// </summary>
    [Fact]
    public async Task TC93_liet_ke_tenant__du_bon_nguon__host_dung_dau__tang_dan_khong_trung()
    {
        var homNay = await HomNayAsync();
        var (chiHoaDon, chiDon, chiTon, chiMoc) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        await HoaDonAsync(chiHoaDon, homNay);
        await DonAsync(chiDon, homNay);
        await TrongUowAsync(async sp =>
        {
            var kho = new Warehouse(Guid.NewGuid(), "R2G-" + chiTon.ToString("N")[..16], "Kho kiểm thử liệt kê tenant");
            await sp.GetRequiredService<IRepository<Warehouse, Guid>>().InsertAsync(kho);
            await sp.GetRequiredService<IRepository<InventoryItem, Guid>>().InsertAsync(new InventoryItem(Guid.NewGuid(), kho.Id, "R2G-SKU"));
            return true;
        }, chiTon);
        await GieoMocAsync(chiMoc, homNay);

        var ds = await RiengAsync(sp => sp.GetRequiredService<TongHopBaoCaoService>().LietKeTenantAsync());

        Assert.Null(ds[0]);
        var tenant = ds.Skip(1).Select(x => x!.Value).ToList();
        Assert.Contains(chiHoaDon, tenant);
        Assert.Contains(chiDon, tenant);
        Assert.Contains(chiTon, tenant);
        Assert.Contains(chiMoc, tenant);
        Assert.Equal(tenant.Distinct().Order(), tenant);
    }

    [Fact]
    public async Task TC93_tenant_truoc_nem__tenant_sau_van_Succeeded__dong_Failed_mang_TenantId_cua_A()
    {
        var ((a, b), homNay) = (HaiTenant(), await HomNayAsync());
        await GieoMocAsync(a, homNay.AddDays(-400));        // khoảng quá 366 ngày ⇒ `Reports:0003`
        var cuaB = await HoaDonAsync(b, homNay);

        await NhipDayDuAsync();

        var loi = Assert.Single(await NhatKyLuotAsync(a));
        Assert.Equal((RepRunStatus.Failed, ReportingErrorCodes.KhoangQuaDai, (Guid?)a), (loi.Status, loi.LastErrorCode, loi.TenantId));
        Assert.Equal([cuaB], await HoaDonCuaFactAsync(b));
        Assert.Single(await NhatKyLuotAsync(b), x => x.Status == RepRunStatus.Succeeded);
    }

    [Fact]
    public async Task TC93_khoa_cua_A_dang_ban__B_van_chay__A_khong_co_dong_Failed()
    {
        var ((a, b), homNay) = (HaiTenant(), await HomNayAsync());
        await HoaDonAsync(a, homNay);
        var cuaB = await HoaDonAsync(b, homNay);

        var giu = await ha.Di.GetRequiredService<IAbpDistributedLock>().TryAcquireAsync(ReportingLockKeys.TongHopTheoTenant(a));
        Assert.NotNull(giu);

        await using (giu)
        {
            await NhipDayDuAsync();

            Assert.Empty(await HoaDonCuaFactAsync(a));
            Assert.Empty(await NhatKyLuotAsync(a));
            Assert.Equal([cuaB], await HoaDonCuaFactAsync(b));
        }
    }

    [Fact]
    public async Task TC93_LookbackNgay_cua_moi_tenant__trong_cung_mot_nhip()
    {
        var ((a, b), homNay) = (HaiTenant(), await HomNayAsync());
        foreach (var (tenant, soNgay) in new[] { (a, "1"), (b, "5") })
        {
            await TrongUowAsync(async sp =>
            {
                await sp.GetRequiredService<ISettingManager>().SetForTenantAsync(tenant, "Reporting.LookbackNgay", soNgay);
                return true;
            });
            await GieoMocAsync(tenant, homNay);
            await HoaDonAsync(tenant, homNay);
            await HoaDonAsync(tenant, homNay.AddDays(-4));
        }

        await NhipDayDuAsync();

        Assert.Equal([homNay], (await OAsync(a)).Keys.Select(x => x.Item1));
        Assert.Equal([homNay.AddDays(-4), homNay], (await OAsync(b)).Keys.Select(x => x.Item1).Order());
    }

    /// <summary>Đỏ trên code cũ: mốc nhảy về ngày cách đây 400 ngày, mọi lượt tự động sau ném `0003`.</summary>
    [Fact]
    public async Task TC94_d_chua_co_moc_goi_tay_khoang_cu__moc_van_trong__luot_tu_dong_chay_30_ngay()
    {
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        await HoaDonAsync(tenant, homNay.AddDays(-29));
        await HoaDonAsync(tenant, homNay.AddDays(-400));

        await TongHopTayAsync(tenant, homNay.AddDays(-430), homNay.AddDays(-400));
        Assert.Equal((null, null), await MocAsync(tenant));
        Assert.Equal(100_000m, (await OAsync(tenant))[(homNay.AddDays(-400), NguonBaoCao.BanLe)]);   // ô vẫn được ghi

        await LuotTuDongAsync(tenant);

        Assert.Equal(100_000m, (await OAsync(tenant))[(homNay.AddDays(-29), NguonBaoCao.BanLe)]);
        Assert.Equal(homNay, (await MocAsync(tenant)).Ngay);
    }

    [Fact]
    public async Task TC94_a_TC43_tong_hop_tay_ngay_cu__asOfUtc_giu_nguyen__chua_co_luot_thi_null()
    {
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        // Dựng tay để đi vòng interceptor phân quyền: `admin` host không có quyền trong ngữ cảnh tenant mới.
        Task<BaoCaoDoanhThuDto> DocAsync() => TrongUowAsync(sp =>
        {
            var doc = ActivatorUtilities.CreateInstance<ReportAppService>(sp);
            doc.LazyServiceProvider = sp.GetRequiredService<IAbpLazyServiceProvider>();
            return doc.GetDoanhThuAsync(new DoanhThuInput());
        }, tenant);

        var truoc = await DocAsync();
        Assert.Equal((null, null), (truoc.AsOfUtc, truoc.IsStale));

        await HoaDonAsync(tenant, homNay);
        await LuotTuDongAsync(tenant);
        var t1 = await DocAsync();
        Assert.False(t1.IsStale);
        Assert.NotNull(t1.AsOfUtc);

        await TongHopTayAsync(tenant, homNay.AddDays(-10), homNay.AddDays(-10));
        Assert.Equal(t1.AsOfUtc, (await DocAsync()).AsOfUtc);

        await LuotTuDongAsync(tenant);
        Assert.True((await DocAsync()).AsOfUtc > t1.AsOfUtc);
    }
}
