using eCommerce.Reporting;
using Microsoft.Extensions.DependencyInjection;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `REP-002` lát 2d2a (`REP-002-arch` §5.4) — bao đóng S trên PostgreSQL thật: xoá–chèn nhiều ô trong một giao dịch, đơn đổi ngày
/// không vấp UNIQUE `(Nguon, SourceLineId)`; TC-99 ⑫ ⑭ (`D-707`). "Fact gieo sẵn" = tổng hợp đơn ở ngày cũ rồi sửa `CreationTime`.
/// Mọi ca ghim cờ `DonHangTheoMocGiao = false` (K5); bản chạy bằng cờ thật ở `ReportingCongKyChotHostTests.MocGiao`.
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    private Task DoiNgayTaoAsync(Guid donId, DateOnly ngay)
        => SuaAsync("""update "OrdOrders" set "CreationTime" = $2 where "Id" = $1""",
            donId, ngay.ToDateTime(new TimeOnly(3, 0), DateTimeKind.Utc));

    private Task<int> RebuildTenantAsync(Guid tenant, DateOnly ngay) => TrongUowAsync(sp => RebuildAsync(sp, ngay), tenant);

    private async Task<(Guid Tenant, Guid Don)> DonCoFactAsync(DateOnly ngayTao, DateOnly ngayFact)
    {
        var tenant = Guid.NewGuid();
        var don = await DonAsync(tenant, ngayFact);
        await RebuildTenantAsync(tenant, ngayFact);
        await DoiNgayTaoAsync(don, ngayTao);
        return (tenant, don);
    }

    [Fact]
    public async Task L2d2a_don_tao_28_co_fact_gieo_o_30__khong_23505__con_dung_mot_ban_o_28__ca_hai_o_tinh_lai()
    {
        using var co = DatCoMocGiao(false);
        var (a, b) = (new DateOnly(2022, 3, 28), new DateOnly(2022, 3, 30));
        var (tenant, don) = await DonCoFactAsync(a, b);
        var donKhac = await DonAsync(tenant, b);

        Assert.Equal(2, await RebuildTenantAsync(tenant, a));

        var fact = await FactAsync(tenant);
        Assert.Equal([(a, don), (b, donKhac)], fact.Select(x => (x.BusinessDate, x.DocumentId)).OrderBy(x => x.BusinessDate));
        var o = await OAsync(tenant);
        Assert.Equal((100_000m, 100_000m), (o[(a, NguonBaoCao.DonHang)], o[(b, NguonBaoCao.DonHang)]));
    }

    /// <summary>Host có `TenantId` trống: UNIQUE `NULLS NOT DISTINCT`, EF phải xoá trước khi chèn trong cùng một lần lưu.</summary>
    [Fact]
    public async Task L2d2a_host_dong_doi_ngay_trong_mot_lan_luu__khong_23505()
    {
        using var co = DatCoMocGiao(false);
        var (a, b) = (new DateOnly(2022, 4, 28), new DateOnly(2022, 4, 30));
        var don = await GieoDonAsync(b, soDong: 2);
        await TrongUowAsync(sp => RebuildAsync(sp, b));
        await DoiNgayTaoAsync(don, a);

        Assert.Equal(2, await TrongUowAsync(sp => RebuildAsync(sp, a)));

        Assert.Empty((await AnhAsync(b)).FactId);
        Assert.Equal(200_000m, (await AnhAsync(a)).TongAgg);
    }

    [Fact]
    public async Task L2d2a_loi_o_buoc_chen_o_cuoi__ca_S_lui()
    {
        using var co = DatCoMocGiao(false);
        var (a, b) = (new DateOnly(2022, 5, 28), new DateOnly(2022, 5, 30));
        var (tenant, _) = await DonCoFactAsync(a, b);
        await DonAsync(tenant, b);
        var (factTruoc, gopTruoc) = (await FactAsync(tenant), await GopAsync(tenant));

        await using (var tao = ha.Nguon.CreateCommand(
                         $"""
                          create function r2d2a_loi() returns trigger language plpgsql as $f$ begin raise exception 'r2d2a'; end $f$;
                          create trigger r2d2a_loi before insert on "RptAggDailySales"
                          for each row when (new."BusinessDate" = date '{b:yyyy-MM-dd}') execute function r2d2a_loi();
                          """))
        {
            await tao.ExecuteNonQueryAsync();
        }

        try
        {
            var loi = await Assert.ThrowsAnyAsync<Exception>(() => RebuildTenantAsync(tenant, a));
            Assert.Contains("r2d2a", loi.ToString(), StringComparison.Ordinal);
        }
        finally
        {
            await using var go = ha.Nguon.CreateCommand("""drop trigger r2d2a_loi on "RptAggDailySales"; drop function r2d2a_loi();""");
            await go.ExecuteNonQueryAsync();
        }

        Assert.Equal(factTruoc.Select(x => x.Id).Order(), (await FactAsync(tenant)).Select(x => x.Id).Order());
        Assert.Equal(gopTruoc.Select(x => x.Id).Order(), (await GopAsync(tenant)).Select(x => x.Id).Order());
    }

    [Fact]
    public async Task L2d2a_fact_o_ngay_DaChot_giu_nguyen()
    {
        using var co = DatCoMocGiao(false);
        var (a, b) = (new DateOnly(2022, 6, 28), new DateOnly(2022, 6, 3));
        var (tenant, _) = await DonCoFactAsync(a, b);
        var fact = Assert.Single(await FactAsync(tenant));
        await ChotKyAsync(tenant, b, b);

        Assert.Equal(0, await RebuildTenantAsync(tenant, a));

        var sau = Assert.Single(await FactAsync(tenant));
        Assert.Equal((fact.Id, b), (sau.Id, sau.BusinessDate));
    }

    [Fact]
    public async Task L2d2a_don_tao_trong_ngay_DaChot_chua_co_fact__luot_tu_dong_khong_0011()
    {
        using var co = DatCoMocGiao(false);
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        await LuotTuDongAsync(tenant);
        await ChotKyAsync(tenant, homNay.AddDays(-20), homNay.AddDays(-1));
        await DonAsync(tenant, homNay.AddDays(-1));
        await DonAsync(tenant, homNay);

        await LuotTuDongAsync(tenant);

        var nhatKy = Assert.Single(await NhatKyLuotAsync(tenant));
        KiemNhatKy(nhatKy, homNay, homNay, 1, 1);
        Assert.Equal(homNay, Assert.Single(await FactAsync(tenant)).BusinessDate);
    }

    [Fact]
    public async Task L2d2a_qua_worker_S_gom_hai_ngay_cach_nhau_5__luot_commit__WindowsTotal_6()
    {
        using var co = DatCoMocGiao(false);
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        var don = await DonAsync(tenant, homNay.AddDays(-5));
        await LuotTuDongAsync(tenant);
        await DoiNgayTaoAsync(don, homNay);

        await LuotTuDongAsync(tenant);

        var nhatKy = await NhatKyLuotAsync(tenant);
        Assert.Equal(2, nhatKy.Count);
        KiemNhatKy(nhatKy[1], homNay.AddDays(-5), homNay, 6, 1);
        Assert.Equal(homNay, Assert.Single(await FactAsync(tenant)).BusinessDate);
    }

    // ═════════════════════════ TC-99 ⑫ ⑭ (`D-707`) ═════════════════════════

    [Fact]
    public async Task TC99_12_qua_worker_va_rebuild__ngay_tao_da_chot__fact_o_ngay_mo__khong_0011__chi_tinh_mot_lan()
    {
        using var co = DatCoMocGiao(false);
        var (tenant, homNay) = (Guid.NewGuid(), await HomNayAsync());
        var (tao, ngayFact) = (homNay.AddDays(-7), homNay.AddDays(-1));
        var don = await DonAsync(tenant, ngayFact);
        await LuotTuDongAsync(tenant);
        await DoiNgayTaoAsync(don, tao);
        await ChotKyAsync(tenant, homNay.AddDays(-20), homNay.AddDays(-6));
        await HoaDonAsync(tenant, ngayFact);

        await LuotTuDongAsync(tenant);
        await RebuildTenantAsync(tenant, ngayFact);

        Assert.All(await NhatKyLuotAsync(tenant), x => Assert.Equal(RepRunStatus.Succeeded, x.Status));
        var fact = Assert.Single(await FactAsync(tenant), x => x.Nguon == NguonBaoCao.DonHang);
        Assert.Equal((don, ngayFact), (fact.DocumentId, fact.BusinessDate));
        var o = await OAsync(tenant);
        Assert.Equal((100_000m, 100_000m), (o[(ngayFact, NguonBaoCao.DonHang)], o[(ngayFact, NguonBaoCao.BanLe)]));
        Assert.DoesNotContain(o.Keys, x => x.Item1 < ngayFact);
    }

    [Fact]
    public async Task TC99_14_doi_chieu_don_GiuOMo_0_lech__don_tao_trong_ky_chua_co_fact_thi_lech_khong_nem()
    {
        using var co = DatCoMocGiao(false);
        var (tao, ngayFact, chuaCoFact) = (new DateOnly(2022, 11, 28), new DateOnly(2022, 12, 5), new DateOnly(2022, 11, 15));
        var don = await GieoDonAsync(ngayFact);
        await TrongUowAsync(sp => RebuildAsync(sp, ngayFact));
        await DoiNgayTaoAsync(don, tao);

        // Fact ở ngày sẽ chốt, ngày tạo ở ngày mở: đối chiếu cũng phải giữ đơn ở ngày fact (`GiuNguyen`).
        var (factDaChot, taoMo) = (new DateOnly(2022, 11, 20), new DateOnly(2022, 12, 10));
        var donGiu = await GieoDonAsync(factDaChot);
        await TrongUowAsync(sp => RebuildAsync(sp, factDaChot));
        await DoiNgayTaoAsync(donGiu, taoMo);
        await TrongUowAsync(async sp =>
        {
            var ky = new RepPeriodClose(Guid.NewGuid(), new DateOnly(2022, 11, 1), new DateOnly(2022, 11, 30), LyDoChot, "r2d2a-14");
            ky.BatDauChot(Guid.NewGuid(), LyDoChot);
            ky.Chot(new string('a', 64), Guid.NewGuid(), DateTime.UtcNow);
            await sp.GetRequiredService<Volo.Abp.Domain.Repositories.IRepository<RepPeriodClose, Guid>>().InsertAsync(ky);
            return true;
        });
        await GieoDonAsync(chuaCoFact);

        var khop = await RiengAsync(sp => DoiChieuAsync(sp, ngayFact));
        var ngayTao = await RiengAsync(sp => DoiChieuAsync(sp, tao));
        var lech = await RiengAsync(sp => DoiChieuAsync(sp, chuaCoFact));

        var giuNguyen = await RiengAsync(sp => DoiChieuAsync(sp, factDaChot));
        var ngayTaoMo = await RiengAsync(sp => DoiChieuAsync(sp, taoMo));

        Assert.Equal((0, 0), (khop.SoDongLech, ngayTao.SoDongLech));
        Assert.Equal((0, 0), (giuNguyen.SoDongLech, ngayTaoMo.SoDongLech));
        Assert.Equal(3, lech.SoDongLech);
    }
}
