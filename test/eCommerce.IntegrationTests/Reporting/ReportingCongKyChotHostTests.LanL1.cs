using System.Collections.Concurrent;
using System.Reflection;
using eCommerce.Kernel.Observability;
using eCommerce.Reporting;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Domain.Repositories;

namespace eCommerce.IntegrationTests;

/// <summary>
/// Làn L1 (`REP-003-arch` §5.3) trên Host và PostgreSQL thật: DI, truy vấn EF, chỉ mục lượt đang chạy, hai mốc.
/// BR-REP-003-014.
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    /// <summary>
    /// Gọi thẳng thân một tenant với hạn khung ở rất xa: Host dùng đồng hồ thật nên ca không phụ thuộc giờ chạy test. Khung giờ
    /// đã kiểm ở unit. Không đặt principal, như worker thật. Host của collection này không khởi chạy worker nên không nhịp nào chen vào.
    /// </summary>
    private Task<bool> NhipLanAsync(Guid tenant, DateOnly ngayNhip)
        => Task.Run(async () =>
        {
            var worker = ha.Di.GetRequiredService<ReportInventoryDailyWorker>();
            var lam = typeof(ReportInventoryDailyWorker).GetMethod(
                "ChayMotTenantAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;

            return await (Task<bool>)lam.Invoke(
                worker, [ha.Di, (Guid?)tenant, ngayNhip, DateTime.MaxValue, NgayKinhDoanh.GioLechMacDinh])!;
        });

    private Task<(List<RepRunLog> Luot, RptLaneMark Moc, List<RptInventoryDailySnapshot> Anh)> DocLanAsync(Guid tenant)
        => TrongUowAsync(async sp => (
            (await sp.GetRequiredService<IRepository<RepRunLog, Guid>>()
                .GetListAsync(x => x.TenantId == tenant && x.JobName == RepRunLog.TenJob.Aggregate
                    && x.Projection == RepProjection.TonKhoNgay))
                .OrderBy(x => x.StartedAtUtc).ToList(),
            (await sp.GetRequiredService<IRepository<RptLaneMark, Guid>>()
                .GetListAsync(x => x.TenantId == tenant && x.Projection == RepProjection.TonKhoNgay)).Single(),
            await sp.GetRequiredService<IRepository<RptInventoryDailySnapshot, Guid>>().GetListAsync(x => x.TenantId == tenant)),
            tenant);

    [Fact]
    public async Task L1_tren_Host_that__tinh_anh_ton__dong_Aggregate__hai_moc__but_toan_lui_duoc_tinh_lai()
    {
        var tenant = await TenantTonMoiAsync();
        var kho = await KhoTonAsync(tenant);
        var homNay = NgayKinhDoanh.TuUtc(DateTime.UtcNow);
        await NhapAsync(tenant, kho, "L1-A", 10, homNay.AddDays(-3));

        // Worker thật phải thấy tenant chỉ có phiếu kho.
        var cacTenant = await Task.Run(async () => await (Task<IReadOnlyList<Guid?>>)typeof(ReportInventoryDailyWorker)
            .GetMethod("LietKeTenantAsync", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(ha.Di.GetRequiredService<ReportInventoryDailyWorker>(), [ha.Di])!);
        Assert.Contains((Guid?)tenant, cacTenant);

        Assert.True(await NhipLanAsync(tenant, homNay));

        var (luot, moc, anh) = await DocLanAsync(tenant);
        var dau = Assert.Single(luot);
        Assert.Equal(
            (RepRunStatus.Succeeded, homNay.AddDays(-30), homNay.AddDays(-1), 30, 3L),
            (dau.Status, dau.FromDate, dau.ToDate, dau.WindowsTotal, dau.RowsWritten));
        Assert.Equal(3, anh.Count);
        Assert.NotNull(moc.ReadThroughUtc);
        Assert.True(moc.LastSuccessAtUtc >= moc.ReadThroughUtc);

        // Đã xong đêm nay ⇒ không thêm lượt.
        await NhipLanAsync(tenant, homNay);
        Assert.Single((await DocLanAsync(tenant)).Luot);

        // Đêm sau: bút toán ghi lùi về ngày −2 nằm trong cửa sổ đọc lại.
        await NhapAsync(tenant, kho, "L1-A", 5, homNay.AddDays(-2));
        await NhipLanAsync(tenant, homNay.AddDays(1));

        (luot, _, anh) = await DocLanAsync(tenant);
        Assert.Equal(2, luot.Count);
        Assert.Equal((RepRunStatus.Succeeded, homNay), (luot[1].Status, luot[1].ToDate));
        Assert.True(luot[1].FromDate <= homNay.AddDays(-2));
        Assert.Equal(15m, anh.Single(x => x.BusinessDate == homNay.AddDays(-2)).ClosingOnHand);
        Assert.Equal(15m, anh.Single(x => x.BusinessDate == homNay).ClosingOnHand);
    }

    /// <summary>
    /// TC-48 (v) và trạng thái sau (vi) trên làn thật: dòng `Aggregate` `Running` kẹt chiếm chỉ mục "đang chạy", nên không dọn thì
    /// pha 1 gặp `23505`. `xong = 3` là dòng để lại khi pha 3 lỗi sau khi đã commit đủ ngày.
    /// </summary>
    [Theory]
    [InlineData(0, RepRunStatus.Failed, "LuotMatChu")]
    [InlineData(3, RepRunStatus.Succeeded, null)]
    public async Task TC48_v_vi_dong_Running_ket_tren_PostgreSQL_duoc_lan_L1_don_roi_chay_luot_moi(
        int xong, RepRunStatus mong, string? maLoi)
    {
        var tenant = await TenantTonMoiAsync();
        var kho = await KhoTonAsync(tenant);
        var homNay = NgayKinhDoanh.TuUtc(DateTime.UtcNow);
        await NhapAsync(tenant, kho, "L1-KET", 4, homNay.AddDays(-1));
        var ket = await GieoLuotDangChayAsync(
            homNay.AddDays(-5), xong, tenant, RepRunLog.TenJob.Aggregate, phepChieu: RepProjection.TonKhoNgay);

        Assert.True(await NhipLanAsync(tenant, homNay));

        var (luot, moc, anh) = await DocLanAsync(tenant);
        var cu = Assert.Single(luot, x => x.Id == ket);
        Assert.Equal((mong, maLoi), (cu.Status, cu.LastErrorCode));
        Assert.Equal(RepRunStatus.Succeeded, Assert.Single(luot, x => x.Id != ket).Status);
        Assert.Equal(4m, Assert.Single(anh).ClosingOnHand);
        Assert.NotNull(moc.ReadThroughUtc);
    }

    /// <summary>
    /// `DatGaugeAsync` nuốt lỗi, nên chỉ gọi thôi không kiểm được gì: đặt giá trị lính canh rồi đòi câu EF (tắt lọc tenant) ghi đè.
    /// </summary>
    [Fact]
    public async Task L1_gauge_doc_moc_tren_PostgreSQL_that()
    {
        var tenant = await TenantTonMoiAsync();
        await NhipLanAsync(tenant, NgayKinhDoanh.TuUtc(DateTime.UtcNow));

        var metrics = ha.Di.GetRequiredService<eCommerceMetrics>();
        metrics.SetReportingWatermarkLagSeconds(-1, "ton-kho-ngay");

        await Task.Run(async () => await (Task)typeof(ReportInventoryDailyWorker)
            .GetMethod("DatGaugeAsync", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(ha.Di.GetRequiredService<ReportInventoryDailyWorker>(), [ha.Di])!);

        var gauge = (ConcurrentDictionary<string, long>)typeof(eCommerceMetrics)
            .GetField("_reportingWatermarkLag", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(metrics)!;
        Assert.True(gauge["ton-kho-ngay"] >= 0);
    }
}
