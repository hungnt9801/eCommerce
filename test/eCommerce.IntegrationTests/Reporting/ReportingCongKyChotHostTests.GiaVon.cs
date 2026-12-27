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
}
