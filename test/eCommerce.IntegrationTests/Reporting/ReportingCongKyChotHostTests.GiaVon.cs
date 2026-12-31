using eCommerce.Reporting;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Domain.Repositories;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `REP-002` (`WP-32` lát 2c) — chụp giá vốn và phí trên Host thật: adapter giá vốn thật đọc `PrcCostPrices`, job ghi fact qua EF.
/// Ca EF ở đây cũng là vế "chèn qua EF" của TC-78: cột `CostMissing` có `DEFAULT true` ở DB, nên nếu EF bỏ cột khi INSERT thì CHECK chặn.
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    /// <summary>Giá vốn chỉ hiệu lực đúng một ngày, để không lẫn sang ca khác dùng chung DB.</summary>
    private async Task GieoGiaVonAsync(DateOnly ngay, string sku, decimal gia, bool daDuyet = true, string loaiTien = "VND")
    {
        await using var cmd = ha.Nguon.CreateCommand(
            """
            insert into "PrcCostPrices"
                ("Id","Sku","AmountValue","CurrencyCode","EffectiveFrom","EffectiveTo","ApprovedBy","ApprovedAtUtc",
                 "ExtraProperties","ConcurrencyStamp","CreationTime")
            values (gen_random_uuid(), $1, $2, $3, $4, $4, $5, $6, '{}', 'r2c', now())
            """);
        cmd.Parameters.AddWithValue(sku);
        cmd.Parameters.AddWithValue(gia);
        cmd.Parameters.AddWithValue(loaiTien);
        cmd.Parameters.AddWithValue(ngay);
        cmd.Parameters.AddWithValue(daDuyet ? Guid.NewGuid() : DBNull.Value);
        cmd.Parameters.AddWithValue(daDuyet ? DateTime.UtcNow : DBNull.Value);
        Assert.Equal(1, await cmd.ExecuteNonQueryAsync());
    }

    private async Task SuaAsync(string sql, params object[] ps)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        foreach (var p in ps)
        {
            cmd.Parameters.AddWithValue(p);
        }

        Assert.True(await cmd.ExecuteNonQueryAsync() > 0, "Câu sửa dữ liệu không chạm dòng nào.");
    }

    private Task<Dictionary<string, (decimal? Gia, bool Thieu)>> GiaVonCuaNgayAsync(DateOnly ngay)
        => TrongUowAsync(async sp => (await sp.GetRequiredService<IRepository<RptFactSalesLine, Guid>>()
                .GetListAsync(x => x.BusinessDate == ngay))
            .ToDictionary(x => x.Sku, x => (x.CostUnitAmount, x.CostMissing)));

    [Theory]
    [InlineData(DuongGhi.Rebuild)]
    [InlineData(DuongGhi.TongHop)]
    public async Task TC16_TC45_TC78_job_that_chup_gia_da_duyet_qua_EF__va_ghi_nam_so_phi(DuongGhi duong)
    {
        var ngay = NgayMoi();
        var donId = await GieoDonAsync(ngay, soDong: 4);
        await GieoGiaVonAsync(ngay, "R2B-0", 12345.6789m);
        await GieoGiaVonAsync(ngay, "R2B-1", 500m, daDuyet: false);
        await GieoGiaVonAsync(ngay, "R2B-2", 0m);
        await GieoGiaVonAsync(ngay, "R2B-3", 12.5m, loaiTien: "USD");
        await SuaAsync(
            """update "OrdOrders" set "ChannelFeeAmount" = 1234.5678, "ChannelShopId" = gen_random_uuid() where "Id" = $1""", donId);

        Assert.Equal(4, await TrongUowAsync(sp => GhiAsync(sp, duong, ngay)));

        var gia = await GiaVonCuaNgayAsync(ngay);
        Assert.Equal((12345.6789m, false), gia["R2B-0"]);
        Assert.Equal((null, true), gia["R2B-1"]);
        Assert.Equal((0m, false), gia["R2B-2"]);
        Assert.Equal((null, true), gia["R2B-3"]);

        var o = await TrongUowAsync(async sp => Assert.Single(await sp.GetRequiredService<IRepository<RptAggDailySales, Guid>>()
            .GetListAsync(x => x.BusinessDate == ngay)));
        Assert.Equal(
            (1234.57m, 0m, 1, 1, 0),
            (o.ChannelFeeAmount, o.ShippingFeeActualAmount, o.SettlementPendingCount, o.ShippingFeeMissingCount,
                o.ChannelFeeMissingCount));
    }

    [Theory]
    [InlineData(DuongGhi.Rebuild)]
    [InlineData(DuongGhi.TongHop)]
    public async Task TC25_TC84_ghi_lai_o_giu_gia_da_chup__gia_duyet_muon_thi_vao(DuongGhi duong)
    {
        var ngay = NgayMoi();
        await GieoDonAsync(ngay, soDong: 2);
        await GieoGiaVonAsync(ngay, "R2B-0", 100m);
        await GieoGiaVonAsync(ngay, "R2B-1", 120m, daDuyet: false);
        await TrongUowAsync(sp => GhiAsync(sp, duong, ngay));
        var truoc = await AnhAsync(ngay);

        await SuaAsync("""update "PrcCostPrices" set "AmountValue" = 120 where "Sku" = 'R2B-0' and "EffectiveFrom" = $1""", ngay);
        await SuaAsync(
            """
            update "PrcCostPrices" set "ApprovedBy" = gen_random_uuid(), "ApprovedAtUtc" = now()
            where "Sku" = 'R2B-1' and "EffectiveFrom" = $1
            """, ngay);
        await TrongUowAsync(sp => GhiAsync(sp, duong, ngay));

        Assert.NotEqual(truoc.FactId, (await AnhAsync(ngay)).FactId);   // ô thật sự được ghi lại
        var gia = await GiaVonCuaNgayAsync(ngay);
        Assert.Equal((100m, false), gia["R2B-0"]);
        Assert.Equal((120m, false), gia["R2B-1"]);
    }

    // ═════════════════════════ `D-717` — giá vốn duyệt muộn hơn khoảng đọc lại ═════════════════════════

    private const string LyDoRebuild = "Duyệt giá vốn muộn, dựng lại trước khi chốt kỳ";

    private async Task GieoGiaVonChuaDuyetAsync(Guid tenant, DateOnly tu, string sku, decimal gia)
    {
        await using var cmd = ha.Nguon.CreateCommand(
            """
            insert into "PrcCostPrices"
                ("Id","TenantId","Sku","AmountValue","CurrencyCode","EffectiveFrom","ExtraProperties","ConcurrencyStamp","CreationTime")
            values (gen_random_uuid(), $1, $2, $3, 'VND', $4, '{}', 'r2c', now())
            """);
        cmd.Parameters.AddWithValue(tenant);
        cmd.Parameters.AddWithValue(sku);
        cmd.Parameters.AddWithValue(gia);
        cmd.Parameters.AddWithValue(tu);
        Assert.Equal(1, await cmd.ExecuteNonQueryAsync());
    }

    /// <summary>Tenant mới chưa có grant nào: chốt kỳ, rebuild và đọc chất lượng đi qua cổng quyền thật.</summary>
    private async Task CapQuyenBaoCaoAsync(Guid tenant)
    {
        foreach (var quyen in new[] { "eCommerce.Reports", "eCommerce.Reports.PeriodClose", "eCommerce.Reports.Rebuild" })
        {
            await SuaAsync(
                """
                insert into "AbpPermissionGrants" ("Id","TenantId","Name","ProviderName","ProviderKey")
                values (gen_random_uuid(), $1, $2, 'R', 'admin')
                """, tenant, quyen);
        }
    }

    private async Task<List<(Guid Id, string Sku, decimal? Gia, bool Thieu, decimal Tien)>> DongCuaNgayAsync(Guid tenant, DateOnly ngay)
        => (await FactAsync(tenant))
            .Where(x => x.BusinessDate == ngay)
            .OrderBy(x => x.Sku, StringComparer.Ordinal)
            .Select(x => (x.Id, x.Sku, x.CostUnitAmount, x.CostMissing, x.LineAmount))
            .ToList();

    private async Task<Dictionary<NguonBaoCao, decimal>> DoanhThuCuaNgayAsync(Guid tenant, DateOnly ngay)
        => (await OAsync(tenant)).Where(x => x.Key.Item1 == ngay).ToDictionary(x => x.Key.Item2, x => x.Value);

    private Task<int> SoDongThieuGiaVonAsync(Guid tenant, DateOnly ngay)
        => TrongUowAsync(async sp => (await sp.GetRequiredService<IReportAppService>()
            .GetDataQualityAsync(new DataQualityInput { TuNgay = ngay, DenNgay = ngay })).CostMissingCount, tenant);

    /// <summary>
    /// Lượt tự động ghi ngày lùi 10 lúc chưa có giá vốn, duyệt giá vốn hiệu lực từ trước ngày đó, rồi lượt tự động kế tiếp chạy:
    /// khoảng đọc lại không tới ngày ấy nên dòng không đổi.
    /// </summary>
    private async Task<(Guid Tenant, DateOnly Ngay)> DuyetGiaVonMuonAsync()
    {
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        var ngay = homNay.AddDays(-10);
        await CapQuyenBaoCaoAsync(tenant);
        await HoaDonAsync(tenant, ngay);
        await DonAsync(tenant, ngay);
        await GieoGiaVonChuaDuyetAsync(tenant, ngay.AddDays(-5), "R2C2-SKU", 60_000m);
        await GieoGiaVonChuaDuyetAsync(tenant, ngay.AddDays(-5), "R2C2-DON", 70_000m);

        await LuotTuDongAsync(tenant);

        var truoc = await DongCuaNgayAsync(tenant, ngay);
        Assert.Equal(
            [("R2C2-DON", (decimal?)null, true), ("R2C2-SKU", null, true)],
            truoc.Select(x => (x.Sku, x.Gia, x.Thieu)));

        await SuaAsync(
            """update "PrcCostPrices" set "ApprovedBy" = gen_random_uuid(), "ApprovedAtUtc" = now() where "TenantId" = $1""", tenant);
        await HoaDonAsync(tenant, homNay);
        await LuotTuDongAsync(tenant);

        // Lượt thứ hai chạy thật và giá vốn đã tra được (ô hôm nay có giá), nhưng khoảng của nó không tới ngày lùi 10.
        var luot = await NhatKyLuotAsync(tenant);
        Assert.Equal([RepRunStatus.Succeeded, RepRunStatus.Succeeded], luot.Select(x => x.Status));
        Assert.True(luot[1].FromDate > ngay);
        Assert.Equal((decimal?)60_000m, Assert.Single(await DongCuaNgayAsync(tenant, homNay)).Gia);
        Assert.Equal(truoc, await DongCuaNgayAsync(tenant, ngay));
        Assert.Equal(2, await SoDongThieuGiaVonAsync(tenant, ngay));

        return (tenant, ngay);
    }

    /// <summary>BR-REP-002-002, `D-717` ⑥: còn dòng thiếu giá vốn vẫn chốt được kỳ. Ai thêm chặn thì ca này đỏ.</summary>
    [Fact]
    public async Task D717_gia_von_duyet_muon__luot_tu_dong_khong_doi_dong__chot_ky_van_duoc()
    {
        using var co = DatCoMocGiao(true);
        var (tenant, ngay) = await DuyetGiaVonMuonAsync();
        var truoc = await DongCuaNgayAsync(tenant, ngay);
        await TrongUowAsync(sp => GhiOKenhAsync(sp, ngay), tenant);

        var ky = await TrongUowAsync(sp => ChotAsync(sp, ngay), tenant);

        Assert.Equal((RepPeriodStatus.DaChot, ngay, ngay), (ky.Status, ky.FromDate, ky.ToDate));
        Assert.Equal(truoc, await DongCuaNgayAsync(tenant, ngay));
    }

    /// <summary>BR-REP-002-002, `D-717` ⑥, đối chứng không chốt: rebuild khoảng đó (runbook) thì có giá vốn, doanh thu không đổi.</summary>
    [Fact]
    public async Task D717_gia_von_duyet_muon__rebuild_khoang_do__co_gia_von__het_dong_thieu__doanh_thu_khong_doi()
    {
        using var co = DatCoMocGiao(true);
        var (tenant, ngay) = await DuyetGiaVonMuonAsync();
        var doanhThu = await DoanhThuCuaNgayAsync(tenant, ngay);

        var lan = await TrongUowAsync(
            sp => sp.GetRequiredService<IReportAdminAppService>().StartRebuildAsync(
                new StartRebuildInput { FromDate = ngay, ToDate = ngay, Projection = RepProjection.BanHang, Reason = LyDoRebuild }),
            tenant);
        await MotLuotWorkerAsync<ReportRebuildWorker>(tenant);

        var run = await TrongUowAsync(sp => sp.GetRequiredService<IRepository<RepRunLog, Guid>>().GetAsync(lan.Id), tenant);
        Assert.Equal((RepRunStatus.Succeeded, (string?)null), (run.Status, run.LastErrorCode));
        Assert.Equal(
            [("R2C2-DON", (decimal?)70_000m, false, 100_000m), ("R2C2-SKU", 60_000m, false, 100_000m)],
            (await DongCuaNgayAsync(tenant, ngay)).Select(x => (x.Sku, x.Gia, x.Thieu, x.Tien)));
        Assert.Equal(0, await SoDongThieuGiaVonAsync(tenant, ngay));
        Assert.Equal(
            new Dictionary<NguonBaoCao, decimal> { [NguonBaoCao.BanLe] = 100_000m, [NguonBaoCao.DonHang] = 100_000m },
            doanhThu);
        Assert.Equal(doanhThu, await DoanhThuCuaNgayAsync(tenant, ngay));
    }
}
