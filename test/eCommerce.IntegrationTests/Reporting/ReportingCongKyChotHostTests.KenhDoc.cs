using eCommerce.ChannelHub.Channels;
using eCommerce.Reporting;
using eCommerce.Reporting.Channels;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `REP-003` lát `9b` — đường đọc hiệu suất kênh trên PostgreSQL thật (`D-760`, `D-761`, TC-12, TC-39, TC-42 (v), TC-43 (vi),
/// TC-59). Ô gieo thẳng, trừ TC-59 đi qua đường tổng hợp thật; mỗi ca một tenant mới. Quyền và JSON qua HTTP: `…HttpTests.Kenh`.
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    private static DateOnly Ba(int ngay) => new(2025, 3, ngay);

    private async Task<Guid> TenantDocKenhAsync()
    {
        var tenant = await TenantTonMoiAsync();

        foreach (var quyen in new[] { "eCommerce.Reports.ChannelPerformance", "eCommerce.Reports.GrossMargin" })
        {
            await SuaAsync(
                """
                insert into "AbpPermissionGrants" ("Id","TenantId","Name","ProviderName","ProviderKey")
                values (gen_random_uuid(), $1, $2, 'R', 'admin')
                """, tenant, quyen);
        }

        return tenant;
    }

    private Task<T> HoiKenhAsync<T>(Guid tenant, Func<IChannelPerformanceReportAppService, Task<T>> viec)
        => RiengAsync(async sp =>
        {
            using var doi = sp.GetRequiredService<ICurrentTenant>().Change(tenant);
            return await viec(sp.GetRequiredService<IChannelPerformanceReportAppService>());
        });

    private static GetChannelPerformanceInput Loc(DateOnly tu, DateOnly den, string? kenh = null, Guid? shop = null)
        => new() { TuNgay = tu, DenNgay = den, ChannelCode = kenh, ChannelShopId = shop };

    private static GetChannelTrendInput LocXuHuong(DateOnly tu, DateOnly den, DonViXuHuong donVi = DonViXuHuong.Ngay)
        => new() { TuNgay = tu, DenNgay = den, DonVi = donVi };

    /// <summary>Một ô; `lg2` trống ⇔ `CostMissing`.</summary>
    private static RptChannelDailyPerformance OKenh(
        Guid tenant, DateOnly ngay, string kenh = "web", decimal rong = 0m, int soDon = 0, decimal? lg2 = 0m, Guid? shop = null,
        decimal? phiSan = null)
        => new(
            Guid.NewGuid(), tenant, ngay,
            new SoOKenh(
                kenh, shop, soDon + 2, 1, 1, 3.5m, soDon, rong + 20m, 15m, 8m, 30m, phiSan, rong, 4m,
                soDon == 0 ? null : decimal.Round(rong / soDon, 4), lg2 + 11m, lg2, 1, 2, lg2 is null, true, true, 0),
            DateTime.UtcNow, Guid.NewGuid());

    private Task<bool> GieoOAsync(Guid tenant, params RptChannelDailyPerformance[] o)
        => TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<RptChannelDailyPerformance, Guid>>().InsertManyAsync(o);
            return true;
        }, tenant);

    private Task<bool> GieoTongNgayAsync(Guid tenant, DateOnly ngay, NguonBaoCao nguon)
        => TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<RptAggDailySales, Guid>>().InsertAsync(RptAggDailySales.TuTongHop(
                Guid.NewGuid(), new DongTongHopNgay(ngay, nguon, 1, 1, 1m, 100m, 0m, 100m, 0m, 0m, 0m, 0, 0, 0), DateTime.UtcNow));
            return true;
        }, tenant);

    /// <summary>Cờ `ReadModelBeforeChannelReport` của bốn route mang cờ.</summary>
    private async Task<bool[]> CoThieuOAsync(Guid tenant, GetChannelPerformanceInput loc)
        =>
        [
            (await HoiKenhAsync(tenant, x => x.GetDailyAsync(loc))).ReadModelBeforeChannelReport,
            (await HoiKenhAsync(tenant, x => x.GetDailyMarginAsync(loc))).ReadModelBeforeChannelReport,
            (await HoiKenhAsync(tenant, x => x.GetSummaryAsync(loc))).ReadModelBeforeChannelReport,
            (await HoiKenhAsync(tenant, x => x.GetSummaryMarginAsync(loc))).ReadModelBeforeChannelReport
        ];

    private static readonly bool[] BonTat = [false, false, false, false];
    private static readonly bool[] BonBat = [true, true, true, true];

    // ═════════════════════════ D-761 ⑥ — kỳ tháng 3 đã chốt ═════════════════════════

    private async Task<Guid> TenantKyChotBaAsync()
    {
        var tenant = await TenantDocKenhAsync();
        await ChotKyLucAsync(tenant, Ba(1), Ba(31), DateTime.UtcNow);
        return tenant;
    }

    [Fact]
    public async Task D761_i_ngay_nghi_ban_trong_ky_da_co_o__doc_dung_ngay_do__khong_co()
    {
        var tenant = await TenantKyChotBaAsync();
        await GieoOAsync(tenant, OKenh(tenant, Ba(5), rong: 100m, soDon: 1));

        Assert.Equal(BonTat, await CoThieuOAsync(tenant, Loc(Ba(6), Ba(6))));
        Assert.Null((await HoiKenhAsync(tenant, x => x.GetSummaryAsync(Loc(Ba(6), Ba(6))))).Total);
    }

    [Fact]
    public async Task D761_ii_TC42_v_ca_ky_khong_o__co_bat__tong_trong_khong_phai_0()
    {
        var tenant = await TenantKyChotBaAsync();
        var loc = Loc(Ba(1), Ba(31));

        Assert.Equal(BonBat, await CoThieuOAsync(tenant, loc));

        var tong = await HoiKenhAsync(tenant, x => x.GetSummaryMarginAsync(loc));
        Assert.Null(tong.Total);
        Assert.Empty(tong.Channels);
        var ngay = await HoiKenhAsync(tenant, x => x.GetDailyAsync(loc));
        Assert.Equal((0L, 0), (ngay.TotalCount, ngay.Items.Count));
        Assert.Empty(await HoiKenhAsync(tenant, x => x.GetTrendAsync(LocXuHuong(Ba(1), Ba(31)))));
    }

    [Theory]
    [InlineData(NguonBaoCao.DonHang, true)]   // (iii)
    [InlineData(NguonBaoCao.BanLe, false)]    // (iv)
    public async Task D761_iii_iv_ngay_co_doanh_thu_ma_khong_o__chi_nguon_DonHang_bat_co(NguonBaoCao nguon, bool mongDoi)
    {
        var tenant = await TenantKyChotBaAsync();
        await GieoOAsync(tenant, OKenh(tenant, Ba(5), rong: 100m, soDon: 1));
        await GieoTongNgayAsync(tenant, Ba(7), nguon);

        Assert.Equal(mongDoi ? BonBat : BonTat, await CoThieuOAsync(tenant, Loc(Ba(7), Ba(7))));
    }

    [Fact]
    public async Task D761_v_ky_mo_khong_o__khong_co()
    {
        var tenant = await TenantKyChotBaAsync();
        var (tu, den) = (new DateOnly(2025, 4, 1), new DateOnly(2025, 4, 30));
        await GieoTongNgayAsync(tenant, tu, NguonBaoCao.DonHang);

        Assert.Equal(BonTat, await CoThieuOAsync(tenant, Loc(tu, den)));
        Assert.Null((await HoiKenhAsync(tenant, x => x.GetSummaryAsync(Loc(tu, den)))).Total);
    }

    [Fact]
    public async Task D761_vi_loc_kenh_khong_co_o__ky_co_o_cua_kenh_khac__khong_co()
    {
        var tenant = await TenantKyChotBaAsync();
        await GieoOAsync(tenant, OKenh(tenant, Ba(5), "web"), OKenh(tenant, Ba(6), "web"));
        await GieoTongNgayAsync(tenant, Ba(5), NguonBaoCao.DonHang);
        var loc = Loc(Ba(5), Ba(6), kenh: "shopee");

        Assert.Equal(BonTat, await CoThieuOAsync(tenant, loc));
        Assert.Null((await HoiKenhAsync(tenant, x => x.GetSummaryAsync(loc))).Total);
    }

    [Fact]
    public async Task D761_vii_vat_qua_ky_rong_va_ky_mo_co_o__tong_cac_o_dang_co_kem_co()
    {
        var tenant = await TenantKyChotBaAsync();
        var ngayMo = new DateOnly(2025, 4, 2);
        await GieoOAsync(tenant, OKenh(tenant, ngayMo, rong: 90_000m, soDon: 1));
        var (tu, den) = (Ba(25), new DateOnly(2025, 4, 5));

        Assert.Equal(BonBat, await CoThieuOAsync(tenant, Loc(tu, den)));

        var tong = await HoiKenhAsync(tenant, x => x.GetSummaryAsync(Loc(tu, den)));
        Assert.Equal(90_000m, tong.Total!.NetRevenueAmount);
        Assert.Equal(90_000m, Assert.Single(tong.Channels).NetRevenueAmount);
        Assert.Equal(90_000m, Assert.Single(await HoiKenhAsync(tenant, x => x.GetTrendAsync(LocXuHuong(tu, den)))).NetRevenueAmount);
    }

    // ═════════════════════════ D-760 ⑥, TC-39 (v), TC-43 (vi) ═════════════════════════

    [Fact]
    public async Task D760_iv_hai_route_tong_hai_thu_tu__kenh_thieu_gia_von_cuoi_o_summary_margin()
    {
        var tenant = await TenantDocKenhAsync();
        await GieoOAsync(tenant,
            OKenh(tenant, Ba(5), "web", rong: 900m, soDon: 1, lg2: 100m),
            OKenh(tenant, Ba(5), "shopee", rong: 500m, soDon: 1, lg2: 300m),
            OKenh(tenant, Ba(5), "tiktok", rong: 2000m, soDon: 1, lg2: null));
        var loc = Loc(Ba(5), Ba(5));

        var thuong = await HoiKenhAsync(tenant, x => x.GetSummaryAsync(loc));
        var lai = await HoiKenhAsync(tenant, x => x.GetSummaryMarginAsync(loc));

        Assert.Equal(["tiktok", "web", "shopee"], thuong.Channels.Select(x => x.ChannelCode));
        Assert.Equal(["shopee", "web", "tiktok"], lai.Channels.Select(x => x.ChannelCode));
        Assert.Equal([(decimal?)300m, 100m, null], lai.Channels.Select(x => x.GrossMargin2Amount));
        Assert.Equal([(decimal?)311m, 111m, null], lai.Channels.Select(x => x.GrossMargin1Amount));
        Assert.Equal([false, false, true], lai.Channels.Select(x => x.CostMissing));
    }

    [Fact]
    public async Task TC39_v_TC43_vi_mot_ngay_thieu_gia_von__tong_LG_trong_o_ban_margin__ban_thuong_van_co_co()
    {
        var tenant = await TenantDocKenhAsync();
        await GieoOAsync(tenant,
            OKenh(tenant, Ba(3), rong: 100m, soDon: 1, lg2: 40m),
            OKenh(tenant, Ba(4), rong: 900m, soDon: 3, lg2: null));
        var loc = Loc(Ba(3), Ba(4));

        var lai = await HoiKenhAsync(tenant, x => x.GetSummaryMarginAsync(loc));

        foreach (var dong in lai.Channels.Append(lai.Total!))
        {
            Assert.Equal((null, null, true, 1), (dong.GrossMargin1Amount, dong.GrossMargin2Amount, dong.CostMissing, dong.CostMissingCellCount));
            Assert.Equal((1000m, 4, (decimal?)250m), (dong.NetRevenueAmount, dong.RevenueOrderCount, dong.AovAmount));
        }

        var thuong = await HoiKenhAsync(tenant, x => x.GetSummaryAsync(loc));
        Assert.Equal((true, 1, 1000m), (thuong.Total!.CostMissing, thuong.Total.CostMissingCellCount, thuong.Total.NetRevenueAmount));

        var tuan = Assert.Single(await HoiKenhAsync(tenant, x => x.GetTrendMarginAsync(LocXuHuong(Ba(3), Ba(4), DonViXuHuong.Tuan))));
        Assert.Equal((null, null, true, 1), (tuan.GrossMargin1Amount, tuan.GrossMargin2Amount, tuan.CostMissing, tuan.CostMissingCellCount));

        // Đối chứng cùng dữ liệu: phạm vi không có ô thiếu thì có số, không phải luôn trống.
        var du = await HoiKenhAsync(tenant, x => x.GetSummaryMarginAsync(Loc(Ba(3), Ba(3))));
        Assert.Equal(((decimal?)51m, (decimal?)40m, false), (du.Total!.GrossMargin1Amount, du.Total.GrossMargin2Amount, du.Total.CostMissing));
    }

    // ═════════════════════════ Lọc, phân trang, chép số ═════════════════════════

    [Fact]
    public async Task Kenh__loc_kenh_shop_phan_trang__ten_shop__so_chep_nguyen__so_trong_giu_trong()
    {
        var tenant = await TenantDocKenhAsync();
        var (shop, shopDaXoa) = (Guid.NewGuid(), Guid.NewGuid());
        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<ChannelShop, Guid>>()
                .InsertAsync(new ChannelShop(shop, "shopee", "L9B-" + shop.ToString("N"), "Shop L9B"), autoSave: true);
            return true;
        }, tenant);
        await GieoOAsync(tenant,
            OKenh(tenant, Ba(4), "web", rong: 100.25m, soDon: 2, lg2: 7m),
            OKenh(tenant, Ba(3), "shopee", rong: 300m, soDon: 1, lg2: null, shop: shop, phiSan: 12m),
            OKenh(tenant, Ba(3), "shopee", rong: 50m, shop: shopDaXoa),
            OKenh(tenant, Ba(9), "web", rong: 999m));
        var loc = Loc(Ba(3), Ba(4));

        var tatCa = await HoiKenhAsync(tenant, x => x.GetDailyMarginAsync(loc));

        Assert.Equal((3L, Ba(3), Ba(4)), (tatCa.TotalCount, tatCa.TuNgay, tatCa.DenNgay));
        Assert.Equal([Ba(3), Ba(3), Ba(4)], tatCa.Items.Select(x => x.BusinessDate));
        var web = tatCa.Items[2];
        Assert.Equal(
            (4, 1, 1, 3.5m, 2, 120.25m, 15m, 8m, 30m, 100.25m, 4m, (decimal?)50.125m),
            (web.GrossOrders, web.CancelledOrders, web.ReturnedOrders, web.UnitsSold, web.RevenueOrderCount, web.GrossRevenueAmount,
                web.DiscountAmount, web.TaxAmount, web.ShippingCollectedAmount, web.NetRevenueAmount, web.RefundAmount, web.AovAmount));
        Assert.Equal(
            (null, null, (decimal?)18m, (decimal?)7m, 1, 2, false, true, true, "VND"),
            (web.ChannelFeeEstimatedAmount, web.ChannelFeeActualAmount, web.GrossMargin1Amount, web.GrossMargin2Amount,
                web.ShippingFeeMissingCount, web.ChannelFeeMissingCount, web.CostMissing, web.SettlementPending, web.CodUnreconciled, web.Currency));

        var coShop = Assert.Single(tatCa.Items, x => x.ChannelShopId == shop);
        Assert.Equal(("Shop L9B", (decimal?)12m, null, null, true), (coShop.ChannelShopName, coShop.ChannelFeeEstimatedAmount, coShop.GrossMargin1Amount, coShop.GrossMargin2Amount, coShop.CostMissing));
        Assert.Null(Assert.Single(tatCa.Items, x => x.ChannelShopId == shopDaXoa).ChannelShopName);

        Assert.Equal(2L, (await HoiKenhAsync(tenant, x => x.GetDailyAsync(Loc(Ba(3), Ba(4), kenh: " shopee ")))).TotalCount);
        var theoShop = await HoiKenhAsync(tenant, x => x.GetDailyAsync(Loc(Ba(3), Ba(4), shop: shop)));
        Assert.Equal((1L, 300m), (theoShop.TotalCount, Assert.Single(theoShop.Items).NetRevenueAmount));
        Assert.Equal(300m, (await HoiKenhAsync(tenant, x => x.GetSummaryAsync(Loc(Ba(3), Ba(4), shop: shop)))).Total!.NetRevenueAmount);

        var trang = Loc(Ba(3), Ba(4));
        (trang.SkipCount, trang.MaxResultCount) = (2, 1);
        var mot = await HoiKenhAsync(tenant, x => x.GetDailyAsync(trang));
        Assert.Equal((3L, "web"), (mot.TotalCount, Assert.Single(mot.Items).ChannelCode));

        // Phân trang chỉ của bảng ngày: tổng kỳ và xu hướng vẫn cộng đủ.
        Assert.Equal(450.25m, (await HoiKenhAsync(tenant, x => x.GetSummaryAsync(trang))).Total!.NetRevenueAmount);
        var xuHuong = LocXuHuong(Ba(3), Ba(4));
        (xuHuong.SkipCount, xuHuong.MaxResultCount) = (1, 1);
        Assert.Equal([350m, 100.25m], (await HoiKenhAsync(tenant, x => x.GetTrendAsync(xuHuong))).Select(x => x.NetRevenueAmount));

        var thang = Assert.Single(await HoiKenhAsync(tenant, x => x.GetTrendAsync(LocXuHuong(Ba(3), Ba(4), DonViXuHuong.Thang))));
        Assert.Equal((Ba(3), Ba(4), 450.25m, null), (thang.TuNgay, thang.DenNgay, thang.NetRevenueAmount, thang.ChannelCode));
    }

    // ═════════════════════════ TC-59 phần số ═════════════════════════

    /// <summary>Đi qua đường tổng hợp thật: khoản hoàn chỉ ở ngày D, ngày D+1 ghi `0`, tổng kỳ bằng Σ các ô (`D-731`).</summary>
    [Fact]
    public async Task TC59_ngay_khong_co_khoan_hoan_la_0__tong_ky_bang_tong_cac_o__khong_tru_doanh_thu_rong()
    {
        using var co = DatCoMocGiao(true);
        var tenant = await TenantDocKenhAsync();
        var d = (await HomNayAsync()).AddDays(-6);
        var don = await DonAsync(tenant, d);
        await DonAsync(tenant, d.AddDays(1));
        await HoanTayKenhAsync(tenant, don, 50_000m, LucVn(d, 11));
        await TongHopTayAsync(tenant, d, d.AddDays(1));
        await GhiKenhAsync(tenant, d);
        await GhiKenhAsync(tenant, d.AddDays(1));
        var loc = Loc(d, d.AddDays(1));

        var ngay = await HoiKenhAsync(tenant, x => x.GetDailyAsync(loc));
        var tong = await HoiKenhAsync(tenant, x => x.GetSummaryAsync(loc));
        var diem = await HoiKenhAsync(tenant, x => x.GetTrendAsync(LocXuHuong(d, d.AddDays(1))));

        Assert.Equal([(d, 50_000m, 100_000m), (d.AddDays(1), 0m, 100_000m)], ngay.Items.Select(x => (x.BusinessDate, x.RefundAmount, x.NetRevenueAmount)));
        Assert.Equal((50_000m, 200_000m), (tong.Total!.RefundAmount, tong.Total.NetRevenueAmount));
        Assert.Equal(50_000m, Assert.Single(tong.Channels).RefundAmount);
        Assert.Equal([50_000m, 0m], diem.Select(x => x.RefundAmount));
    }

    // ═════════════════════════ Cờ đọc ═════════════════════════

    [Theory]
    [InlineData(RepProjection.HieuSuatKenh, 10, false, true)]
    [InlineData(RepProjection.HieuSuatKenh, 20, false, true)]
    [InlineData(RepProjection.HieuSuatKenh, 9, false, false)]
    [InlineData(RepProjection.HieuSuatKenh, 21, false, false)]
    [InlineData(RepProjection.HieuSuatKenh, 15, true, false)]   // dòng đã đóng
    [InlineData(RepProjection.BanHang, 15, false, false)]
    [InlineData(RepProjection.TonKhoNgay, 15, false, false)]
    [InlineData(RepProjection.VongQuay, 15, false, false)]
    public async Task D760_HasOpenMismatch_cua_man_kenh__chi_HieuSuatKenh__trong_khoang__khong_theo_bo_loc(
        RepProjection phepChieu, int ngay, bool daDong, bool mongDoi)
    {
        var tenant = await TenantDocKenhAsync();
        await GieoLechAsync(tenant, phepChieu, Ba(ngay));

        if (daDong)
        {
            await SuaAsync("""update "RepConsistencyChecks" set "ResolvedAtUtc" = now() where "TenantId" = $1""", tenant);
        }

        var loc = Loc(Ba(10), Ba(20), kenh: "khong-co", shop: Guid.NewGuid());

        bool[] co =
        [
            (await HoiKenhAsync(tenant, x => x.GetDailyAsync(loc))).HasOpenMismatch,
            (await HoiKenhAsync(tenant, x => x.GetDailyMarginAsync(loc))).HasOpenMismatch,
            (await HoiKenhAsync(tenant, x => x.GetSummaryAsync(loc))).HasOpenMismatch,
            (await HoiKenhAsync(tenant, x => x.GetSummaryMarginAsync(loc))).HasOpenMismatch
        ];

        Assert.Equal(mongDoi ? BonBat : BonTat, co);
    }

    [Fact]
    public async Task Kenh_co_doc__luot_gan_nhat_va_do_moi_theo_phep_chieu_cua_man__co_phi_cua_ky_chot_va_ky_mo()
    {
        var tenant = await TenantKyChotBaAsync();
        var (chot, mo) = (Ba(10), new DateOnly(2025, 4, 10));
        await GieoTongNgayAsync(tenant, chot, NguonBaoCao.DonHang);
        await GieoTongNgayAsync(tenant, mo, NguonBaoCao.DonHang);
        await SuaAsync(
            """
            update "RptAggDailySales" set "ChannelFeeAmount" = null, "ShippingFeeActualAmount" = null,
                "SettlementPendingCount" = null, "ShippingFeeMissingCount" = null, "ChannelFeeMissingCount" = null
            where "TenantId" = $1
            """, tenant);

        var thangBa = await HoiKenhAsync(tenant, x => x.GetSummaryAsync(Loc(Ba(1), Ba(31))));
        var thangTu = await HoiKenhAsync(tenant, x => x.GetDailyAsync(Loc(mo, mo)));

        Assert.Equal((true, false), (thangBa.ReadModelBeforeGrossMargin, thangBa.FeesNotAggregated));
        Assert.Equal((false, true), (thangTu.ReadModelBeforeGrossMargin, thangTu.FeesNotAggregated));
        Assert.Equal((null, null), (thangTu.LatestRunStatus, thangTu.LastSuccessAtUtc));

        await DungXongAsync(tenant, mo, mo, RepProjection.BanHang);
        Assert.Null((await HoiKenhAsync(tenant, x => x.GetDailyAsync(Loc(mo, mo)))).LatestRunStatus);

        await DungXongAsync(tenant, mo, mo, RepProjection.HieuSuatKenh);
        await NhipKenhAsync(tenant);
        var sau = await HoiKenhAsync(tenant, x => x.GetDailyAsync(Loc(mo, mo)));
        Assert.Equal((RepRunStatus?)RepRunStatus.Succeeded, sau.LatestRunStatus);
        Assert.Equal(DateTimeKind.Utc, Assert.NotNull(sau.LastSuccessAtUtc).Kind);
    }

    // ═════════════════════════ TC-12 ═════════════════════════

    [Fact]
    public async Task TC12_kenh__hai_tenant__A_khong_thay_o_co_va_co_lech_cua_B()
    {
        var a = await TenantDocKenhAsync();
        var b = await TenantDocKenhAsync();
        await GieoOAsync(a, OKenh(a, Ba(5), rong: 10m, soDon: 1, lg2: 1m));
        await GieoOAsync(b, OKenh(b, Ba(5), rong: 999m, soDon: 1, lg2: null), OKenh(b, Ba(6), "shopee", rong: 7m));
        await GieoLechAsync(b, RepProjection.HieuSuatKenh, Ba(5));
        await ChotKyLucAsync(b, Ba(1), Ba(31), DateTime.UtcNow);
        await GieoTongNgayAsync(b, Ba(7), NguonBaoCao.DonHang);
        var loc = Loc(Ba(1), Ba(31));

        var ngay = await HoiKenhAsync(a, x => x.GetDailyMarginAsync(loc));
        var tong = await HoiKenhAsync(a, x => x.GetSummaryMarginAsync(loc));
        var diem = await HoiKenhAsync(a, x => x.GetTrendMarginAsync(LocXuHuong(Ba(1), Ba(31))));

        Assert.Equal((1L, 10m), (ngay.TotalCount, Assert.Single(ngay.Items).NetRevenueAmount));
        Assert.Equal((10m, (decimal?)1m, false), (tong.Total!.NetRevenueAmount, tong.Total.GrossMargin2Amount, tong.Total.CostMissing));
        Assert.Equal(10m, Assert.Single(diem).NetRevenueAmount);
        Assert.Equal((false, false, false, false), (ngay.HasOpenMismatch, tong.HasOpenMismatch, ngay.ReadModelBeforeChannelReport, tong.ReadModelBeforeChannelReport));

        var cuaB = await HoiKenhAsync(b, x => x.GetSummaryAsync(loc));
        Assert.Equal((1006m, true, true), (cuaB.Total!.NetRevenueAmount, cuaB.HasOpenMismatch, cuaB.ReadModelBeforeChannelReport));
    }
}
