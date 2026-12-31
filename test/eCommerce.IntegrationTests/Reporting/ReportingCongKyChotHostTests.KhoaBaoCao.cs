using System.Diagnostics;
using eCommerce.Inventory;
using eCommerce.Kernel.Locking;
using eCommerce.Reporting;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `REP-003-arch` §3.2, §4.4 (lát 1a) — `IKhoaBaoCao` trên PostgreSQL thật (khoá đã cài, khung chưa gọi) và worker rebuild đi qua
/// khung ba pha.
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    private static async Task<bool> GiuAsync(IServiceProvider sp, Func<IKhoaBaoCao, Task> goi)
    {
        await goi(sp.GetRequiredService<IKhoaBaoCao>());
        return true;
    }

    [Fact]
    public async Task Khoa_bao_cao_khong_co_UoW_transactional_thi_NEM()
    {
        Func<IKhoaBaoCao, Task>[] cacKhoa =
            [k => k.GiuOAsync(RepProjection.BanHang, NgayMoi()), k => k.GiuDongLuotAsync(Guid.NewGuid(), 2)];

        foreach (var goi in cacKhoa)
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => RiengAsync(sp => GiuAsync(sp, goi)));
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => TrongUowAsync(sp => GiuAsync(sp, goi), transactional: false));
            Assert.True(await TrongUowAsync(sp => GiuAsync(sp, goi)));
        }
    }

    [Fact]
    public async Task Khoa_dong_luot_chan_ben_thu_hai_toi_commit_va_qua_han_la_Lock_0001()
    {
        var runId = Guid.NewGuid();

        await using (var giu = await MoAsync(sp => GiuAsync(sp, k => k.GiuDongLuotAsync(runId, 2))))
        {
            var dongHo = Stopwatch.StartNew();
            var loi = await Assert.ThrowsAsync<BusinessException>(
                () => TrongUowAsync(sp => GiuAsync(sp, k => k.GiuDongLuotAsync(runId, 1))));

            Assert.Equal(LockErrorCodes.KhongGianhDuocKhoa, loi.Code);
            Assert.Equal("report:pg:dong-luot", loi.Data["khoa"]);
            // `hanGiay` của bên gọi được dùng (1 giây), không phải hạn khoá ghi mặc định 30 giây.
            Assert.True(dongHo.Elapsed < TimeSpan.FromSeconds(15), $"Chờ {dongHo.Elapsed} dù hạn là 1 giây.");

            // Lượt khác không chờ.
            Assert.True(await TrongUowAsync(sp => GiuAsync(sp, k => k.GiuDongLuotAsync(Guid.NewGuid(), 1))));
            await giu.CommitAsync();
        }

        Assert.True(await TrongUowAsync(sp => GiuAsync(sp, k => k.GiuDongLuotAsync(runId, 1))));
    }

    [Fact]
    public async Task Khoa_o_cho_dung_o_va_nha_khi_commit()
    {
        var ngay = NgayMoi();
        await using var giu = await MoAsync(sp => GiuAsync(sp, k => k.GiuOAsync(RepProjection.BanHang, ngay)));

        var cho = TrongUowAsync(sp => GiuAsync(sp, k => k.GiuOAsync(RepProjection.BanHang, ngay)));
        Assert.True(await DangChoKhoaAsync(ReportingLockKeys.KhongGianGiuO, cho), "Bên thứ hai không chờ ô đang giữ.");

        // Ô khác (phép chiếu khác cùng ngày, hoặc ngày khác) không chờ.
        Assert.True(await TrongUowAsync(sp => GiuAsync(sp, k => k.GiuOAsync(RepProjection.TonKho, ngay))));
        Assert.True(await TrongUowAsync(sp => GiuAsync(sp, k => k.GiuOAsync(RepProjection.BanHang, ngay.AddDays(1)))));
        Assert.False(cho.IsCompleted);

        await giu.CommitAsync();
        Assert.True(await cho);
    }

    [Fact]
    public void Host_that_co_dung_mot_bo_ghi_cho_moi_phep_chieu()
    {
        using var scope = ha.Di.CreateScope();

        var phepChieu = scope.ServiceProvider.GetServices<IBoGhiO>().Select(x => x.Projection).Order().ToList();

        // Phép chiếu chưa có bộ ghi bị `StartRebuild` từ chối `0013`.
        Assert.Equal(
            [RepProjection.BanHang, RepProjection.TonKho, RepProjection.TonKhoNgay, RepProjection.VongQuay,
                RepProjection.HieuSuatKenh],
            phepChieu);
    }

    /// <summary>Lượt `resume`: worker chỉ đưa vào khung các ngày SAU checkpoint (`TC-10`).</summary>
    [Fact]
    public async Task Worker_rebuild_chay_tiep_tu_ngay_sau_checkpoint()
    {
        var ngay = NgayMoi();
        await GieoDonAsync(ngay);
        await GieoDonAsync(ngay.AddDays(1));
        var runId = Guid.NewGuid();

        await TrongUowAsync(async sp =>
        {
            var run = new RepRunLog(
                runId, RepRunLog.TenJob.Rebuild, RepProjection.BanHang, ngay, ngay.AddDays(2), 3,
                "Chạy tiếp sau checkpoint", null, "lat-1a-" + runId);
            run.BatDau(DateTime.UtcNow, "may-cu");
            run.GhiCuaSo(ngay, 7);
            run.MotPhan("loi-gia");
            run.YeuCauChayLai();
            await sp.GetRequiredService<IRepository<RepRunLog, Guid>>().InsertAsync(run, autoSave: true);
            return true;
        });

        await MotLuotWorkerAsync<ReportRebuildWorker>();

        var cuoi = await TrongUowAsync(sp => sp.GetRequiredService<IRepository<RepRunLog, Guid>>().GetAsync(runId));
        Assert.Equal(
            (RepRunStatus.Succeeded, 3, (DateOnly?)ngay.AddDays(2)),
            (cuoi.Status, cuoi.WindowsDone, cuoi.CheckpointDate));
        Assert.Empty((await AnhAsync(ngay)).FactId);   // ngày trước checkpoint không chạy lại
        Assert.Single((await AnhAsync(ngay.AddDays(1))).FactId);
    }

    /// <summary>Lượt `TonKho` phải đi vào bộ ghi ảnh tồn, không phải bộ ghi doanh thu.</summary>
    [Fact]
    public async Task Worker_rebuild_TonKho_ghi_anh_ton_kho()
    {
        var ngay = NgayMoi();
        var runId = Guid.NewGuid();
        var sku = "L1A-" + runId.ToString("N")[..16];

        await TrongUowAsync(async sp =>
        {
            var kho = new Warehouse(Guid.NewGuid(), sku, "Kho kiểm thử khung lượt chạy");
            await sp.GetRequiredService<IRepository<Warehouse, Guid>>().InsertAsync(kho);
            await sp.GetRequiredService<IRepository<InventoryItem, Guid>>().InsertAsync(new InventoryItem(Guid.NewGuid(), kho.Id, sku));
            // Chèn thẳng dòng lượt: app service chỉ nhận rebuild `TonKho` cho hôm nay, ca này cần một ngày riêng.
            await sp.GetRequiredService<IRepository<RepRunLog, Guid>>().InsertAsync(
                new RepRunLog(
                    runId, RepRunLog.TenJob.Rebuild, RepProjection.TonKho, ngay, ngay, 1,
                    "Ảnh tồn qua khung lượt chạy", null, "lat-1a-" + runId),
                autoSave: true);
            return true;
        });

        await MotLuotWorkerAsync<ReportRebuildWorker>();

        var cuoi = await TrongUowAsync(sp => sp.GetRequiredService<IRepository<RepRunLog, Guid>>().GetAsync(runId));
        var anh = await TrongUowAsync(
            sp => sp.GetRequiredService<IRepository<RptFactInventorySnapshot, Guid>>().GetListAsync(x => x.SnapshotDate == ngay));

        Assert.Equal((RepRunStatus.Succeeded, (string?)null), (cuoi.Status, cuoi.LastErrorCode));
        Assert.Contains(anh, x => x.Sku == sku);
        Assert.Equal(anh.Count, cuoi.RowsWritten);
    }
}
