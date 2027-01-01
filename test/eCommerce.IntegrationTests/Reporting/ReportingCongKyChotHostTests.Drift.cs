using eCommerce.Reporting;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.DistributedLocking;
using Volo.Abp.MultiTenancy;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `REP-003` lát `10`, TC-36 (`D-184`, `D-575`, `BR-REP-003-001`) trên PostgreSQL + Redis thật. Quyền qua HTTP:
/// `ReportingCongKyChotHttpTests.Drift.cs`.
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    private async Task<Guid> TenantDriftAsync(bool capDrift = true)
    {
        var tenant = await TenantTonMoiAsync();

        foreach (var quyen in capDrift
                     ? new[] { "eCommerce.Reports.DriftInspect" }
                     : new[] { "eCommerce.Reports.Reconcile" })
        {
            await SuaAsync(
                """
                insert into "AbpPermissionGrants" ("Id","TenantId","Name","ProviderName","ProviderKey")
                values (gen_random_uuid(), $1, $2, 'R', 'admin')
                """, tenant, quyen);
        }

        return tenant;
    }

    private Task<DriftReportDto> DriftAsync(Guid tenant, DateOnly tu, DateOnly den, RepProjection? phepChieu = null)
        => RiengAsync(async sp =>
        {
            using var doi = sp.GetRequiredService<ICurrentTenant>().Change(tenant);
            return await sp.GetRequiredService<IReportAdminAppService>()
                .GetDriftAsync(new GetDriftInput { TuNgay = tu, DenNgay = den, Projection = phepChieu });
        });

    /// <summary>Số dòng và dấu vân nội dung của MỌI bảng `Rep*`, `Rpt*` (mọi tenant): thêm, xoá, sửa đều đổi.</summary>
    private async Task<SortedDictionary<string, (long SoDong, string DauVan)>> AnhBangBaoCaoAsync()
    {
        var bang = new List<string>();

        await using (var cmd = ha.Nguon.CreateCommand(
            """select tablename::text from pg_tables where schemaname = 'public' and (tablename like 'Rep%' or tablename like 'Rpt%')"""))
        await using (var doc = await cmd.ExecuteReaderAsync())
        {
            while (await doc.ReadAsync())
            {
                bang.Add(doc.GetString(0));
            }
        }

        var ket = new SortedDictionary<string, (long, string)>(StringComparer.Ordinal);

        foreach (var ten in bang)
        {
            await using var cmd = ha.Nguon.CreateCommand(
                $"""select count(*), md5(coalesce(string_agg(t::text, '|' order by t::text), '')) from "{ten}" t""");
            await using var doc = await cmd.ExecuteReaderAsync();
            Assert.True(await doc.ReadAsync());
            ket.Add(ten, (doc.GetInt64(0), doc.GetString(1)));
        }

        return ket;
    }

    [Fact]
    public async Task TC36_D184_nguon_lech_1_dong__drift_thay_lech_1__khong_ghi_bang_Rep_Rpt_nao()
    {
        var tenant = await TenantDriftAsync();
        var d = (await HomNayAsync()).AddDays(-9);
        var don = await DonAsync(tenant, d);
        await TongHopTayAsync(tenant, d, d);

        var truocKhiLech = await DriftAsync(tenant, d, d, RepProjection.BanHang);
        await SuaAsync("""update "OrdOrderLines" set "UnitPrice" = "UnitPrice" + 1 where "OrderId" = $1""", don);
        var truoc = await AnhBangBaoCaoAsync();

        var banHang = await DriftAsync(tenant, d, d, RepProjection.BanHang);
        var moiPhepChieu = await DriftAsync(tenant, d.AddDays(-1), d);

        Assert.Equal((1, 0, 0), (truocKhiLech.SoNgayDaSo, truocKhiLech.SoDongLech, truocKhiLech.Items.Count));
        Assert.Equal(1, banHang.SoNgayDaSo);
        Assert.NotEmpty(banHang.Items);
        Assert.Equal(banHang.Items.Count, banHang.SoDongLech);
        Assert.All(banHang.Items, x => Assert.Equal((d, RepProjection.BanHang, 1m), (x.FactDate, x.Projection, Math.Abs(x.Delta!.Value))));
        Assert.True(moiPhepChieu.SoDongLech >= banHang.SoDongLech);

        var sau = await AnhBangBaoCaoAsync();
        Assert.Superset(
            new HashSet<string> { "RepRunLogs", "RepConsistencyChecks", "RptWatermarks", "RptAggDailySales" }, sau.Keys.ToHashSet());
        Assert.Equal(truoc, sau);
    }

    [Fact]
    public async Task TC36_lan_cung_phep_chieu_dang_giu_khoa__Lock_0001__phep_chieu_khac_van_so_duoc()
    {
        var tenant = await TenantDriftAsync();
        var d = (await HomNayAsync()).AddDays(-9);
        var khoa = ReportingLockKeys.CuaLuot(RepRunLog.TenJob.Aggregate, tenant, RepProjection.BanHang);

        await using (var giu = await ha.Di.GetRequiredService<IAbpDistributedLock>().TryAcquireAsync(khoa, TimeSpan.FromSeconds(5)))
        {
            Assert.NotNull(giu);
            var loi = await Assert.ThrowsAsync<BusinessException>(() => DriftAsync(tenant, d, d, RepProjection.BanHang));
            Assert.Equal(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa, loi.Code);
            var ton = await DriftAsync(tenant, d, d, RepProjection.TonKhoNgay);
            Assert.Equal(1, ton.SoNgayDaSo + ton.NgayKhongSoDuoc.Count);
        }

        Assert.Equal(1, (await DriftAsync(tenant, d, d, RepProjection.BanHang)).SoNgayDaSo);
    }

    [Fact]
    public async Task TC36_khoang_31_ngay_so_du__32_ngay_0003__thieu_DriftInspect_bi_chan_o_app_service()
    {
        var tenant = await TenantDriftAsync();
        var d = (await HomNayAsync()).AddDays(-9);

        Assert.Equal(31, (await DriftAsync(tenant, d.AddDays(-30), d, RepProjection.BanHang)).SoNgayDaSo);
        var loi = await Assert.ThrowsAsync<BusinessException>(() => DriftAsync(tenant, d.AddDays(-31), d, RepProjection.BanHang));
        Assert.Equal(ReportingErrorCodes.KhoangQuaDai, loi.Code);

        var chiDoiChieu = await TenantDriftAsync(capDrift: false);
        await Assert.ThrowsAsync<AbpAuthorizationException>(() => DriftAsync(chiDoiChieu, d, d, RepProjection.BanHang));
    }
}
