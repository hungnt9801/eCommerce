using System.Data;
using eCommerce.Pricing;
using eCommerce.Pricing.Dtos;
using eCommerce.Reporting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities.Events;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EventBus.Local;
using Volo.Abp.MultiTenancy;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `REP-003-arch` §9.1 lát 5c, ca (i)–(vi) và việc A2: cổng chèn lô, cổng đọc ảnh tồn, đọc giá vốn không theo dõi.
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    private static RptInventoryDailySnapshot DongAnh(Guid? tenant, DateOnly ngay, string sku, decimal? giaTri = 100m)
        => new(
            Guid.NewGuid(), tenant, ngay,
            new TonNgay(1.125m, 2m, 3m, 4m, 5m, 6m, 7m,
                new SoDuKho(Guid.Parse("cccccccc-0000-0000-0000-000000000001"), sku, 10.5m, 1m, 2m, 0.25m)),
            giaTri is { } x ? eCommerce.Kernel.Money.Money.Vnd(x) : null,
            new DateTime(2026, 12, 30, 1, 2, 3, DateTimeKind.Utc), Guid.NewGuid());

    private Task<bool> ChenAnhAsync(Guid? tenant, IReadOnlyList<RptInventoryDailySnapshot> dong, bool transactional = true)
        => TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<ICongGhiAnhTon>().ChenAsync(dong);
            return true;
        }, tenant, transactional);

    /// <summary>Đếm mọi tenant.</summary>
    private Task<long> DemAnhAsync(DateOnly ngay) => TrongUowAsync(async sp =>
    {
        using var tat = sp.GetRequiredService<IDataFilter>().Disable<IMultiTenant>();
        return await sp.GetRequiredService<IRepository<RptInventoryDailySnapshot, Guid>>().LongCountAsync(x => x.BusinessDate == ngay);
    });

    private static async Task<int> SoTrongTrackerAsync<T>(IServiceProvider sp) where T : class, Volo.Abp.Domain.Entities.IEntity<Guid>
    {
        var db = await sp.GetRequiredService<IRepository<T, Guid>>().GetDbContextAsync();
        return db.ChangeTracker.Entries<T>().Count();
    }

    [Fact]
    public async Task Lat5c_i_ghi_mot_ngay__tracker_0_anh_ton__0_su_kien_entity()
    {
        var (tenant, ngay) = (await TenantTonMoiAsync(), NgayMoi());
        var kho = await KhoTonAsync(tenant);
        await NhapAsync(tenant, kho, "A", 10, ngay);
        await NhapAsync(tenant, kho, "B", 5, ngay);
        await GieoGiaTonAsync(tenant, "A", 101m);
        await GieoGiaTonAsync(tenant, "B", 7m);

        var soSuKien = 0;
        using var nghe = ha.Di.GetRequiredService<ILocalEventBus>()
            .Subscribe<EntityCreatedEventData<RptInventoryDailySnapshot>>(_ =>
            {
                Interlocked.Increment(ref soSuKien);
                return Task.CompletedTask;
            });

        var (soDong, anhTrongTracker, giaTrongTracker) = await TrongUowAsync(async sp =>
        {
            var boGhi = sp.GetServices<IBoGhiO>().Single(x => x.Projection == RepProjection.TonKhoNgay);
            var n = await boGhi.GhiNgayAsync(ngay, [], Guid.NewGuid(), CancellationToken.None);
            return (n, await SoTrongTrackerAsync<RptInventoryDailySnapshot>(sp), await SoTrongTrackerAsync<CostPrice>(sp));
        }, tenant);

        // Sự kiện phát lúc `CompleteAsync`, nên đọc bộ đếm SAU khi UoW đã xong.
        Assert.Equal((2L, 0, 0, 0), (soDong, anhTrongTracker, giaTrongTracker, soSuKien));
        Assert.Equal(
            [35m, 1010m], (await AnhTonNgayAsync(tenant, ngay)).Select(x => x.InventoryValueAmount!.Value).Order());
    }

    [Fact]
    public async Task Lat5c_A2_doc_gia_von_ca_hai_method__tracker_giu_0_CostPrice()
    {
        var tenant = await TenantTonMoiAsync();
        await GieoGiaTonAsync(tenant, "A", 101m);

        var (lo, trongTrackerSauLo, don, trongTrackerSauDon) = await TrongUowAsync(async sp =>
        {
            var tra = sp.GetRequiredService<ICostPriceLookup>();
            var nhieu = await tra.GetApprovedCostManyAsync(new GetApprovedCostManyInput
            {
                Items = [new CostLookupItemDto { Sku = "A", At = new DateOnly(2026, 1, 1) }]
            });
            var sauLo = await SoTrongTrackerAsync<CostPrice>(sp);
            var mot = await tra.GetApprovedCostAsync("A", new DateOnly(2026, 1, 1));
            return (nhieu.Single().AmountValue, sauLo, mot!.AmountValue, await SoTrongTrackerAsync<CostPrice>(sp));
        }, tenant);

        Assert.Equal((101m, 0, 101m, 0), (lo!.Value, trongTrackerSauLo, don!.Value, trongTrackerSauDon));
    }

    [Fact]
    public async Task Lat5c_ii_lo_thu_hai_hong_khi_thay_o__o_cu_con_nguyen()
    {
        var (tenant, ngay) = (Guid.NewGuid(), NgayMoi());
        await ChenAnhAsync(tenant, [DongAnh(tenant, ngay, "CU")]);

        var moi = Enumerable.Range(0, 10_000).Select(i => DongAnh(tenant, ngay, "M" + i)).ToList();
        moi.Add(DongAnh(tenant, ngay, "M0"));          // trùng khoá duy nhất, nằm ở lô thứ hai

        var loi = await Assert.ThrowsAsync<PostgresException>(() => TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<RptInventoryDailySnapshot, Guid>>().DeleteDirectAsync(x => x.BusinessDate == ngay);
            await sp.GetRequiredService<ICongGhiAnhTon>().ChenAsync(moi);
            return true;
        }, tenant));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, loi.SqlState);
        Assert.Equal(1, await DemAnhAsync(ngay));
        Assert.Equal("CU", Assert.Single(await AnhTonNgayAsync(tenant, ngay)).Sku);
    }

    [Fact]
    public async Task Lat5c_iii_tenant_va_host__moi_ben_chi_doc_dong_cua_minh_ke_ca_khi_tat_bo_loc()
    {
        var (tenant, ngay) = (Guid.NewGuid(), NgayMoi());
        await ChenAnhAsync(tenant, [DongAnh(tenant, ngay, "CUA-TENANT")]);
        await ChenAnhAsync(null, [DongAnh(null, ngay, "CUA-HOST", giaTri: null)]);

        foreach (var (ai, sku) in new (Guid?, string)[] { (tenant, "CUA-TENANT"), (null, "CUA-HOST") })
        {
            var doc = await TrongUowAsync(async sp =>
            {
                using var tat = sp.GetRequiredService<IDataFilter>().Disable<IMultiTenant>();
                return await sp.GetRequiredService<ICongDocAnhTon>().DocNgayAsync(ngay);
            }, ai);

            Assert.Equal(sku, Assert.Single(doc).Sku);
        }

        Assert.Equal(2, await DemAnhAsync(ngay));
    }

    [Fact]
    public async Task Lat5c_v_ghi_qua_cong_roi_doc_lai_bang_EF_va_cong_doc__moi_cot_bang__CacCot_bang_model()
    {
        var (tenant, ngay, ngayChuaCommit) = (Guid.NewGuid(), NgayMoi(), NgayMoi());
        var vao = new[] { DongAnh(tenant, ngay, "A", giaTri: 12345m), DongAnh(tenant, ngay, "B", giaTri: null) };
        await ChenAnhAsync(tenant, vao);

        var ra = await AnhTonNgayAsync(tenant, ngay);
        var cot = await TrongUowAsync(async sp =>
        {
            var db = await sp.GetRequiredService<IRepository<RptInventoryDailySnapshot, Guid>>().GetDbContextAsync();
            return db.Model.FindEntityType(typeof(RptInventoryDailySnapshot))!.GetProperties()
                .Select(x => (Ten: x.GetColumnName(), x.PropertyInfo)).ToList();
        });

        Assert.Equal(cot.Select(x => x.Ten).Order(StringComparer.Ordinal), CongGhiAnhTon.CacCot.Order(StringComparer.Ordinal));
        Assert.Equal(2, ra.Count);

        foreach (var (a, b) in vao.Zip(ra))     // cả hai xếp A, B
        {
            foreach (var p in cot)
            {
                Assert.Equal((p.Ten, p.PropertyInfo!.GetValue(a)), (p.Ten, p.PropertyInfo!.GetValue(b)));
            }
        }

        var mong = ra.Select(x => new DongAnhTon(
            x.WarehouseId, x.Sku, x.ClosingOnHand, x.ClosingReserved, x.ClosingAvailable, x.InventoryValueAmount)).ToList();

        // Không giao dịch: kết nối đang đóng ⇒ cổng tự mở, đọc xong đóng lại.
        var (truoc, doc, sau) = await TrongUowAsync(async sp =>
        {
            var db = await sp.GetRequiredService<IRepository<RptInventoryDailySnapshot, Guid>>().GetDbContextAsync();
            var truocDoc = db.Database.GetDbConnection().State;
            var kq = await sp.GetRequiredService<ICongDocAnhTon>().DocNgayAsync(ngay);
            return (truocDoc, kq, db.Database.GetDbConnection().State);
        }, tenant, transactional: false);

        Assert.Equal((ConnectionState.Closed, ConnectionState.Closed), (truoc, sau));
        Assert.Equal(mong, doc.OrderBy(x => x.Sku, StringComparer.Ordinal));

        // Có giao dịch: đọc trong giao dịch đang mở nên thấy cả dòng chưa commit.
        var chuaCommit = await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<ICongGhiAnhTon>().ChenAsync([DongAnh(tenant, ngayChuaCommit, "C")]);
            return await sp.GetRequiredService<ICongDocAnhTon>().DocNgayAsync(ngayChuaCommit);
        }, tenant);

        Assert.Equal("C", Assert.Single(chuaCommit).Sku);
    }

    [Fact]
    public async Task Lat5c_vi_ngoai_giao_dich_va_dong_tenant_khac__nem__0_dong()
    {
        var (tenant, ngay) = (Guid.NewGuid(), NgayMoi());

        await Assert.ThrowsAsync<InvalidOperationException>(() => ChenAnhAsync(tenant, [DongAnh(tenant, ngay, "A")], transactional: false));
        await Assert.ThrowsAsync<InvalidOperationException>(() => ChenAnhAsync(tenant, [], transactional: false));

        var lan = Enumerable.Range(0, 10_000).Select(i => DongAnh(tenant, ngay, "M" + i)).ToList();
        lan.Add(DongAnh(Guid.NewGuid(), ngay, "KHAC"));        // lạc tenant nằm ở lô thứ hai
        await Assert.ThrowsAsync<InvalidOperationException>(() => ChenAnhAsync(tenant, lan));
        await ChenAnhAsync(tenant, []);

        Assert.Equal(0, await DemAnhAsync(ngay));

        // Cổng đọc không đòi giao dịch nhưng đòi UoW.
        await Assert.ThrowsAsync<InvalidOperationException>(() => RiengAsync(sp => sp.GetRequiredService<ICongDocAnhTon>().DocNgayAsync(ngay)));
    }

    [Fact]
    public async Task Lat5c_iv_hai_SKU_lech_bu_nhau_trong_mot_kho__chot_ky_0014()
    {
        var (tenant, ngay) = (await TenantDoiChieuAsync(), NgayMoi());
        var kho = await KhoTonAsync(tenant);
        await NhapAsync(tenant, kho, "A", 5, ngay);
        await NhapAsync(tenant, kho, "B", 5, ngay);
        await GhiTuLauAsync(tenant);
        await RebuildTonNgayAsync(tenant, ngay, ngay);
        await SuaAsync(
            """
            update "RptInventoryDailySnapshots"
            set "ClosingOnHand" = case "Sku" when 'A' then 6 else 4 end, "ClosingAvailable" = case "Sku" when 'A' then 6 else 4 end
            where "TenantId" = $1
            """, tenant);
        // Vòng quay tính từ chính ảnh đã sửa nên khớp: `0014` kế tiếp chỉ còn do hai dòng lệch của `TonKhoNgay`.
        await RebuildVongQuayAsync(tenant, ngay, ngay);

        await ChotBiChanAsync(tenant, ngay, ngay);

        // Tính lại thì chốt được: đúng hai dòng lệch bù nhau ở trên là thứ đã chặn.
        await RebuildTonNgayAsync(tenant, ngay, ngay);
        await RebuildVongQuayAsync(tenant, ngay, ngay);
        Assert.Equal(RepPeriodStatus.DaChot, (await ChotThatAsync(tenant, ngay, ngay)).Status);
    }
}
