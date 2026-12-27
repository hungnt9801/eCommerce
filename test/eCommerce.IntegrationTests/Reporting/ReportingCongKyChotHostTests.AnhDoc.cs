using eCommerce.Reporting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>`REP-002-b-review` #1 — đường đọc lãi gộp và chất lượng dữ liệu đọc một ảnh, kể cả khi lượt tổng hợp commit xen giữa.</summary>
public partial class ReportingCongKyChotHostTests
{
    /// <summary>Lượt tổng hợp thật ghi xong, khoá bảng fact rồi mới commit: câu đọc ô chạy trước commit, câu đọc fact chạy sau.</summary>
    private async Task<T> CommitXenGiuaAsync<T>(DateOnly ngay, Func<Task<T>> doc)
    {
        await using var ghi = await MoAsync(async sp =>
        {
            var soDong = await GhiAsync(sp, DuongGhi.TongHop, ngay);
            await sp.GetRequiredService<IUnitOfWorkManager>().Current!.SaveChangesAsync();
            var db = (await sp.GetRequiredService<IRepository<RptFactSalesLine, Guid>>().GetDbContextAsync()).Database;
            await db.ExecuteSqlRawAsync("""lock table "RptFactSalesLines" in access exclusive mode""");
            return soDong;
        });

        var viecDoc = doc();
        Assert.True(await DangChoKhoaBangAsync("\"RptFactSalesLines\"", viecDoc), "Câu đọc fact không xếp hàng sau khoá bảng.");
        await ghi.CommitAsync();

        return await viecDoc;
    }

    private async Task<bool> DangChoKhoaBangAsync(string bang, Task viec)
    {
        for (var dh = System.Diagnostics.Stopwatch.StartNew(); dh.Elapsed < TimeSpan.FromSeconds(20) && !viec.IsCompleted;)
        {
            await using var cmd = ha.Nguon.CreateCommand(
                """
                select count(*) from pg_locks
                where locktype = 'relation' and not granted and relation = $1::regclass
                  and database = (select oid from pg_database where datname = current_database())
                """);
            cmd.Parameters.AddWithValue(bang);

            if ((long)(await cmd.ExecuteScalarAsync())! > 0)
            {
                return true;
            }

            await Task.Delay(15);
        }

        return false;
    }

    /// <summary>BR-REP-002-003.</summary>
    [Fact]
    public async Task Lai_gop__tong_hop_commit_xen_giua_hai_cau_doc__so_cung_mot_anh__cau_noi_lech_0()
    {
        var ngay = NgayLaiGop();
        await HoaDonLeAsync(ngay, ("R2E-ANH", 1m, 100_000m));
        await GieoGiaVonAsync(ngay, "R2E-ANH", 60_000m);
        await TrongUowAsync(sp => GhiAsync(sp, DuongGhi.TongHop, ngay));
        await HoaDonLeAsync(ngay, ("R2E-ANH", 0.5m, 100_000m));

        var kq = await CommitXenGiuaAsync(ngay, () => LaiGopAsync(Khoang(ngay)));

        Assert.Equal((100_000m, 60_000m, 40_000m), (kq.RevenueNet, kq.CostAmount!.Value, kq.GrossProfitAmount!.Value));
        Assert.Equal(kq.GrossProfitAmount, kq.CauNoi!.GrossProfitAmount);
        Assert.Equal(
            kq.CauNoi.GrossProfitAmount,
            kq.CauNoi.TongLineGrossMarginAmount - kq.CauNoi.DocumentDiscountTotal - kq.CauNoi.ChannelFeeAmount - kq.CauNoi.ShippingFeeActualAmount);

        var sau = await LaiGopAsync(Khoang(ngay));
        Assert.Equal((150_000m, 90_000m, 60_000m), (sau.RevenueNet, sau.CostAmount!.Value, sau.GrossProfitAmount!.Value));
    }

    /// <summary>Đếm thiếu giá vốn đọc fact sau khi đã đọc ô: dòng mới commit xen giữa không được lọt vào số đếm.</summary>
    [Fact]
    public async Task Chat_luong__tong_hop_commit_xen_giua__so_dem_theo_anh_luc_doc_o()
    {
        var ngay = NgayLaiGop();
        await HoaDonLeAsync(ngay, ("R2E-THIEU-1", 1m, 100_000m));
        await TrongUowAsync(sp => GhiAsync(sp, DuongGhi.TongHop, ngay));
        await HoaDonLeAsync(ngay, ("R2E-THIEU-2", 1m, 100_000m));

        var kq = await CommitXenGiuaAsync(ngay, () => ChatLuongAsync(ngay, ngay));

        Assert.Equal(1, kq.CostMissingCount);
        Assert.Equal(2, (await ChatLuongAsync(ngay, ngay)).CostMissingCount);
    }
}
