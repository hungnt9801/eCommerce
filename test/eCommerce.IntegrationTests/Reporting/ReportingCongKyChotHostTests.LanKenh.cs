using System.Reflection;
using eCommerce.Orders;
using eCommerce.Reporting;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.SettingManagement;

namespace eCommerce.IntegrationTests;

/// <summary>
/// Làn L2 (`REP-003-arch` §5.5) trên Host và PostgreSQL thật: DI, truy vấn EF của tập ngày, khung ba pha, mốc, công tắc, kỳ chốt
/// (§9.1 "Bốn ca kỳ chốt mới", ca 3 và 4). BR-REP-003-002, BR-REP-003-013.
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    private Task<bool> NhipKenhAsync(Guid tenant)
        => Task.Run(async () =>
        {
            var lam = typeof(ReportingAggregationWorker).GetMethod(
                "ChayLanKenhAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;

            await (Task)lam.Invoke(ha.Di.GetRequiredService<ReportingAggregationWorker>(), [ha.Di, (Guid?)tenant])!;
            return true;
        });

    private Task<(List<RepRunLog> Luot, List<RptLaneMark> Moc, List<RptChannelDailyPerformance> O)> DocKenhAsync(Guid tenant)
        => TrongUowAsync(async sp => (
            (await sp.GetRequiredService<IRepository<RepRunLog, Guid>>()
                .GetListAsync(x => x.TenantId == tenant && x.Projection == RepProjection.HieuSuatKenh))
                .OrderBy(x => x.StartedAtUtc).ToList(),
            await sp.GetRequiredService<IRepository<RptLaneMark, Guid>>()
                .GetListAsync(x => x.TenantId == tenant && x.Projection == RepProjection.HieuSuatKenh),
            await sp.GetRequiredService<IRepository<RptChannelDailyPerformance, Guid>>().GetListAsync(x => x.TenantId == tenant)),
            tenant);

    private static DateTime LucVn(DateOnly ngay, double gio) => NgayKinhDoanh.BatDauUtc(ngay).AddHours(gio);

    /// <summary>Lúc ghi "vừa xong" của ngày hôm nay: không ở tương lai (làn đọc tới giờ hiện tại), không lùi sang hôm qua.</summary>
    private static DateTime VuaXong(DateOnly homNay)
    {
        var lui = DateTime.UtcNow.AddSeconds(-2);
        var dauNgay = NgayKinhDoanh.BatDauUtc(homNay);
        return lui > dauNgay ? lui : dauNgay;
    }

    private async Task<Guid> DonKenhLucAsync(Guid tenant, DateTime taoUtc)
    {
        var id = Guid.NewGuid();

        await TrongUowAsync(async sp =>
        {
            var don = new Order(id, "R7B-" + id.ToString("N")[..16], "web");
            don.AddLine(Guid.NewGuid(), "R7B-DON", 1, 100_000m);
            await sp.GetRequiredService<IRepository<Order, Guid>>().InsertAsync(don);
            return true;
        }, tenant);

        await SuaAsync("""update "OrdOrders" set "CreationTime" = $2 where "Id" = $1""", id, taoUtc);
        return id;
    }

    /// <summary>Dòng lịch sử huỷ: ngày gốc theo <paramref name="xayRa"/>, mốc hệ thống theo <paramref name="ghiLuc"/>.</summary>
    private async Task HuyKenhAsync(Guid tenant, Guid donId, DateTime xayRa, DateTime ghiLuc)
    {
        var id = Guid.NewGuid();

        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<OrderStatusHistory, Guid>>().InsertAsync(new OrderStatusHistory(
                id, donId, OrderAxis.Closure.ToString(), 0, (int)ReturnStatus.Cancelled, StatusActorType.SystemJob, null, "X", null,
                1, xayRa));
            return true;
        }, tenant);

        await SuaAsync("""update "OrdStatusHistory" set "CreationTime" = $2 where "Id" = $1""", id, ghiLuc);
    }

    private Task ChotKyLucAsync(Guid tenant, DateOnly tu, DateOnly den, DateTime chotLuc)
        => TrongUowAsync(async sp =>
        {
            var ky = new RepPeriodClose(Guid.NewGuid(), tu, den, LyDoChot, "r7b-" + Guid.NewGuid());
            ky.BatDauChot(Guid.NewGuid(), LyDoChot);
            ky.Chot(new string('a', 64), Guid.NewGuid(), chotLuc);
            await sp.GetRequiredService<IRepository<RepPeriodClose, Guid>>().InsertAsync(ky);
            return true;
        }, tenant);

    [Fact]
    public async Task L2_tren_Host_that__o_hom_nay__nhip_sau_khong_luot_moi__don_moi_thi_ghi_lai()
    {
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        await DonAsync(tenant, homNay);
        await LuotTuDongAsync(tenant);

        await NhipKenhAsync(tenant);

        var (luot, moc, o) = await DocKenhAsync(tenant);
        var dau = Assert.Single(luot);
        Assert.Equal((RepRunStatus.Succeeded, (string?)null), (dau.Status, dau.LastErrorCode));
        var dong = Assert.Single(o);
        Assert.Equal((homNay, "web", 1, 1, 100_000m),
            (dong.BusinessDate, dong.ChannelCode, dong.GrossOrders, dong.RevenueOrderCount, dong.NetRevenueAmount));
        var doc1 = Assert.Single(moc).ReadThroughUtc!.Value;

        // Không đổi gì: ô đọc từ DB (đã qua thang cột) phải bằng ô vừa tính.
        await NhipKenhAsync(tenant);

        (luot, moc, _) = await DocKenhAsync(tenant);
        Assert.Single(luot);
        Assert.True(Assert.Single(moc).ReadThroughUtc > doc1);

        await DonAsync(tenant, homNay);
        await LuotTuDongAsync(tenant);
        await NhipKenhAsync(tenant);

        (luot, _, o) = await DocKenhAsync(tenant);
        Assert.Equal(2, luot.Count);
        Assert.All(luot, x => Assert.Equal(RepRunStatus.Succeeded, x.Status));
        Assert.Equal((2, 2), (Assert.Single(o).GrossOrders, Assert.Single(o).RevenueOrderCount));
    }

    /// <summary>Một nhịp đủ của worker thật: làn kênh chạy SAU lượt `REP-002` của tenant nên ô có tiền ngay nhịp đầu.</summary>
    [Fact]
    public async Task L2_nhip_du_cua_worker__chay_lan_kenh_sau_luot_REP002()
    {
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        await DonAsync(tenant, homNay);

        await NhipDayDuAsync();

        var (luot, moc, o) = await DocKenhAsync(tenant);
        Assert.Equal(RepRunStatus.Succeeded, Assert.Single(luot).Status);
        Assert.NotNull(Assert.Single(moc).ReadThroughUtc);
        Assert.Equal((1, 1), (Assert.Single(o).GrossOrders, Assert.Single(o).RevenueOrderCount));
    }

    [Fact]
    public async Task L2_luot_REP002_bo_vi_khoa__lan_kenh_van_chay()
    {
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        await DonKenhLucAsync(tenant, VuaXong(homNay));

        var giu = await ha.Di.GetRequiredService<IAbpDistributedLock>()
            .TryAcquireAsync(ReportingLockKeys.TongHopTheoTenant(tenant));
        Assert.NotNull(giu);

        await using (giu)
        {
            await NhipDayDuAsync();
        }

        Assert.Empty(await FactAsync(tenant));
        var (luot, _, o) = await DocKenhAsync(tenant);
        Assert.Equal(RepRunStatus.Succeeded, Assert.Single(luot).Status);
        Assert.Equal((1, 0), (Assert.Single(o).GrossOrders, Assert.Single(o).RevenueOrderCount));
    }

    [Fact]
    public async Task L2_cong_tac_tenant_tat__trong_ngay_khong_chay__lan_dem_chay()
    {
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<ISettingManager>().SetForTenantAsync(tenant, "Reporting.KenhTrongNgay", "false");
            return true;
        });
        await DonAsync(tenant, homNay);
        await LuotTuDongAsync(tenant);

        await NhipKenhAsync(tenant);

        var (luot, moc, o) = await DocKenhAsync(tenant);
        Assert.Equal((0, 0, 0), (luot.Count, moc.Count, o.Count));

        Assert.True(await NhipLanAsync(tenant, homNay));

        (luot, moc, o) = await DocKenhAsync(tenant);
        Assert.Equal(RepRunStatus.Succeeded, Assert.Single(luot, x => x.JobName == RepRunLog.TenJob.Aggregate).Status);
        Assert.Single(moc);
        Assert.Single(o);
    }

    [Fact]
    public async Task L2_mac_dinh_trong_ngay__worker_dem_khong_chay_lan_kenh()
    {
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        await DonAsync(tenant, homNay);
        await LuotTuDongAsync(tenant);

        Assert.True(await NhipLanAsync(tenant, homNay));

        var (luot, moc, o) = await DocKenhAsync(tenant);
        Assert.DoesNotContain(luot, x => x.JobName == RepRunLog.TenJob.Aggregate);
        Assert.Empty(moc);
        Assert.Empty(o);
    }

    /// <summary>
    /// §9.1 ca kỳ chốt 3, dạng ngày tương đối của "22–28/12 và 29–31/12": đơn huỷ ngày cuối kỳ K, ghi sau giờ chốt K (đã đếm vào
    /// ngày đầu của K2), rồi K2 chốt. Không so mốc với K2 ⇒ `0011` và làn đứng.
    /// </summary>
    [Fact]
    public async Task L2_ky_chot_3__hai_ky_lien_nhau__hai_nhip_Succeeded__moc_tien__hom_nay_duoc_ghi()
    {
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        var (ketThucK, dauK2) = (homNay.AddDays(-4), homNay.AddDays(-3));
        var donHuy = await DonKenhLucAsync(tenant, LucVn(homNay.AddDays(-8), 10));
        await ChotKyLucAsync(tenant, homNay.AddDays(-10), ketThucK, LucVn(dauK2, 9));
        await HuyKenhAsync(tenant, donHuy, LucVn(ketThucK, 10), LucVn(dauK2, 10));
        await ChotKyLucAsync(tenant, dauK2, homNay.AddDays(-1), LucVn(homNay, 0));
        await DonKenhLucAsync(tenant, VuaXong(homNay));

        await NhipKenhAsync(tenant);

        var (luot, moc, o) = await DocKenhAsync(tenant);
        Assert.Equal((RepRunStatus.Succeeded, (string?)null), (Assert.Single(luot).Status, Assert.Single(luot).LastErrorCode));
        var doc1 = Assert.Single(moc).ReadThroughUtc!.Value;
        Assert.Equal((homNay, 1), (Assert.Single(o).BusinessDate, Assert.Single(o).GrossOrders));

        await DonKenhLucAsync(tenant, VuaXong(homNay));
        await NhipKenhAsync(tenant);

        (luot, moc, o) = await DocKenhAsync(tenant);
        Assert.Equal(2, luot.Count);
        Assert.All(luot, x => Assert.Equal((RepRunStatus.Succeeded, (string?)null), (x.Status, x.LastErrorCode)));
        Assert.True(Assert.Single(moc).ReadThroughUtc > doc1);
        Assert.Equal((homNay, 2), (Assert.Single(o).BusinessDate, Assert.Single(o).GrossOrders));
    }

    /// <summary>§9.1 ca kỳ chốt 4: dòng kỳ chèn thẳng, giờ chốt K2 đứng trước mốc ghi của sự kiện dời vào K2.</summary>
    [Fact]
    public async Task L2_ky_chot_4__ngay_doi_thuoc_K2_va_moc_sau_gio_chot_K2__0011__moc_dung_yen()
    {
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        var (ketThucK, dauK2) = (homNay.AddDays(-4), homNay.AddDays(-3));
        var donHuy = await DonKenhLucAsync(tenant, LucVn(homNay.AddDays(-8), 10));
        await ChotKyLucAsync(tenant, homNay.AddDays(-10), ketThucK, LucVn(dauK2, 9));
        await ChotKyLucAsync(tenant, dauK2, homNay.AddDays(-1), LucVn(dauK2, 9.5));
        await HuyKenhAsync(tenant, donHuy, LucVn(ketThucK, 10), LucVn(dauK2, 10));

        await NhipKenhAsync(tenant);

        var (luot, moc, o) = await DocKenhAsync(tenant);
        var loi = Assert.Single(luot);
        Assert.Equal((RepRunStatus.Failed, ReportingErrorCodes.KyDaChot), (loi.Status, loi.LastErrorCode));
        Assert.Null(Assert.Single(moc).ReadThroughUtc);
        Assert.Empty(o);
    }
}
