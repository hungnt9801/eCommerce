using eCommerce.Reporting;
using eCommerce.Reporting.Channels;
using eCommerce.Reporting.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Content;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `REP-003` lát `10`, TC-24 (`BR-REP-003-013`, `D12`, `D-766` ⑥ (iv)) trên PostgreSQL thật. Tính lại chen vào giữa lúc xuất
/// được dựng tất định: giữ `ACCESS EXCLUSIVE` bảng lệch số (tệp đọc nó SAU các dòng số liệu), chờ lượt xuất xếp hàng, đổi dữ
/// liệu rồi mới commit. Tệp đọc trên một ảnh thì không thấy dòng lệch mới; đọc `ReadCommitted` thì thấy.
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    private const string NhanConLech = "Ngày có lệch với dữ liệu gốc đang mở";

    private Task<bool> CapXuatAsync(Guid tenant)
        => RiengAsync(async _ =>
        {
            await SuaAsync(
                """
                insert into "AbpPermissionGrants" ("Id","TenantId","Name","ProviderName","ProviderKey")
                values (gen_random_uuid(), $1, 'eCommerce.Reports.Export', 'R', 'admin')
                """, tenant);
            return true;
        });

    private Task<DocTepXlsx> XuatAsync(Guid tenant, Func<IServiceProvider, Task<IRemoteStreamContent>> xuat)
        => RiengAsync(async sp =>
        {
            using var doi = sp.GetRequiredService<ICurrentTenant>().Change(tenant);
            using var tep = await xuat(sp);
            using var bo = new MemoryStream();
            await tep.GetStream().CopyToAsync(bo);
            return new DocTepXlsx(bo.ToArray());
        });

    /// <summary>Giữ bảng lệch số và chèn một dòng lệch mở, chưa commit.</summary>
    private Task<GiaoDichMo<int>> GiuBangLechAsync(Guid tenant, RepProjection phepChieu, DateOnly ngay)
        => MoAsync(async sp =>
        {
            var lech = sp.GetRequiredService<IRepository<RepConsistencyCheck, Guid>>();
            await (await lech.GetDbContextAsync()).Database
                .ExecuteSqlRawAsync("""lock table "RepConsistencyChecks" in access exclusive mode""");
            await lech.InsertAsync(RepConsistencyCheck.GhiNhan(
                Guid.NewGuid(), ngay, phepChieu, RepMismatchKind.SoDong, "QA-" + Guid.NewGuid().ToString("N"), 1m, 0m,
                DateTime.UtcNow), autoSave: true);
            return 0;
        }, tenant);

    private async Task<Guid> RunIdOKenhAsync(Guid tenant, DateOnly ngay)
        => Assert.Single(await TrongUowAsync(
            sp => sp.GetRequiredService<IRepository<RptChannelDailyPerformance, Guid>>().GetListAsync(x => x.BusinessDate == ngay),
            tenant)).RunId;

    [Fact]
    public async Task TC24_tep_kenh__tinh_lai_chen_giua_luc_xuat_khong_lot_vao_tep__tep_sau_mang_RunId_va_so_moi()
    {
        using var co = DatCoMocGiao(true);
        var tenant = await TenantDocKenhAsync();
        await CapXuatAsync(tenant);
        var d = (await HomNayAsync()).AddDays(-8);
        var input = new ExportChannelPerformanceInput { TuNgay = d, DenNgay = d };
        Task<DocTepXlsx> Xuat() => XuatAsync(tenant, sp => sp.GetRequiredService<IChannelPerformanceExportAppService>().ExportAsync(input));

        // Doanh thu của ô đọc từ fact nên tổng hợp bán hàng trước, rồi mới tính lại ô kênh.
        await DonAsync(tenant, d);
        await TongHopTayAsync(tenant, d, d);
        Assert.Equal(RepRunStatus.Succeeded, (await RebuildAsync(tenant, d, d, RepProjection.HieuSuatKenh)).Status);
        var luotMot = await RunIdOKenhAsync(tenant, d);
        var tepMot = await Xuat();

        await DonAsync(tenant, d);
        await TongHopTayAsync(tenant, d, d);
        DocTepXlsx tepGiua;
        Guid luotHai;

        await using (var giu = await GiuBangLechAsync(tenant, RepProjection.HieuSuatKenh, d))
        {
            var viec = Xuat();
            Assert.True(await DangChoKhoaBangAsync("\"RepConsistencyChecks\"", viec), "Lượt xuất không xếp hàng sau khoá bảng.");
            Assert.Equal(RepRunStatus.Succeeded, (await RebuildAsync(tenant, d, d, RepProjection.HieuSuatKenh)).Status);
            luotHai = await RunIdOKenhAsync(tenant, d);
            await giu.CommitAsync();
            tepGiua = await viec;
        }

        var tepSau = await Xuat();

        Assert.NotEqual(luotMot, luotHai);

        foreach (var tep in new[] { tepMot, tepGiua })
        {
            Assert.Equal(luotMot.ToString(), tep.Bang[0]["Mã lượt tổng hợp (RunId)"].GiaTri);
            Assert.Equal(100_000m, DocTepXlsx.So(tep.Bang[0]["Doanh thu ròng"]));
            Assert.DoesNotContain(tep.MoiO, x => x.Contains(NhanConLech, StringComparison.Ordinal));
        }

        Assert.Equal(luotHai.ToString(), tepSau.Bang[0]["Mã lượt tổng hợp (RunId)"].GiaTri);
        Assert.Equal(200_000m, DocTepXlsx.So(tepSau.Bang[0]["Doanh thu ròng"]));
        Assert.Contains(tepSau.MoiO, x => x.Contains(NhanConLech, StringComparison.Ordinal));
    }

    [Fact]
    public async Task TC24_tep_ton_kho__thay_dong_chen_giua_luc_xuat_khong_lot_vao_tep__tep_sau_mang_RunId_moi()
    {
        var tenant = await TenantDocTonAsync();
        await CapXuatAsync(tenant);
        var input = new ExportInventoryTurnoverInput { Ngay = ThangBa.Tu.AddDays(9) };
        Task<DocTepXlsx> Xuat() => XuatAsync(tenant, sp => sp.GetRequiredService<IInventoryTurnoverExportAppService>().ExportAsync(input));

        var dongMot = Dong(tenant, "TC24", MovementClass.Fast, ngayTon: 10, tonCuoi: 5m);
        await GieoVongAsync(tenant, dongMot);
        DocTepXlsx tepGiua;
        var dongHai = Dong(tenant, "TC24", MovementClass.Fast, ngayTon: 10, tonCuoi: 9m);

        await using (var giu = await GiuBangLechAsync(tenant, RepProjection.VongQuay, ThangBa.Den))
        {
            var viec = Xuat();
            Assert.True(await DangChoKhoaBangAsync("\"RepConsistencyChecks\"", viec), "Lượt xuất không xếp hàng sau khoá bảng.");
            await SuaAsync("""delete from "RptInventoryTurnover" where "TenantId" = $1""", tenant);
            await GieoVongAsync(tenant, dongHai);
            await giu.CommitAsync();
            tepGiua = await viec;
        }

        var tepSau = await Xuat();

        Assert.Equal(dongMot.RunId.ToString(), tepGiua.Bang[0]["Mã lượt tổng hợp (RunId)"].GiaTri);
        Assert.Equal(5m, DocTepXlsx.So(tepGiua.Bang[0]["Tồn cuối kỳ"]));
        Assert.DoesNotContain(tepGiua.MoiO, x => x.Contains(NhanConLech, StringComparison.Ordinal));
        Assert.Equal(dongHai.RunId.ToString(), tepSau.Bang[0]["Mã lượt tổng hợp (RunId)"].GiaTri);
        Assert.Equal(9m, DocTepXlsx.So(tepSau.Bang[0]["Tồn cuối kỳ"]));
        Assert.Contains(tepSau.MoiO, x => x.Contains(NhanConLech, StringComparison.Ordinal));
    }
}
