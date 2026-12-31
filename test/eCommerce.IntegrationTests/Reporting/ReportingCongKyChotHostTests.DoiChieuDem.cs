using eCommerce.Reporting;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Domain.Repositories;

namespace eCommerce.IntegrationTests;

/// <summary>
/// Đối chiếu đêm L3 (`REP-003-arch` §5.6) trên Host thật + PostgreSQL, đi đúng đường của worker (đổi tenant, scope DI, không
/// principal, không UoW ngoài): đăng ký DI, các câu EF dịch được, nhịp sau không thêm lượt. BR-REP-003-008; TC-53, TC-58 (v).
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    private Task GieoLuotXongAsync(Guid tenant, string job, DateTime batDau, DateOnly ngay, Guid? nguoiGoi = null)
        => TrongUowAsync(async sp =>
        {
            var id = Guid.NewGuid();
            var run = new RepRunLog(
                id, job, RepProjection.TonKhoNgay, ngay, ngay, 1, RepRunLog.LyDoHeThong.DoiChieu, nguoiGoi, $"l3:{id}");
            run.BatDau(batDau, "test");
            run.GhiCuaSo(ngay, 0);
            run.HoanTat(batDau);
            await sp.GetRequiredService<IRepository<RepRunLog, Guid>>().InsertAsync(run);
            return true;
        }, tenant);

    /// <summary>
    /// Làn đã xong đêm nay nên nhịp chỉ còn L3. Kỳ chốt có bút toán ghi lùi để câu đọc sổ cái theo kỳ chạy thật; lượt của làn
    /// và lượt đêm trước để hai câu `RepRunLogs` chạy thật; lượt đối chiếu của người gọi đêm nay không được làm L3 bỏ đêm.
    /// </summary>
    [Fact]
    public async Task L3_tren_Host_that__mot_luot_Reconcile_cua_he_thong__so_ca_ky_chot_bi_cham__nhip_sau_khong_them_luot()
    {
        var tenant = await TenantDoiChieuAsync();
        var kho = await KhoTonAsync(tenant);
        var bayGio = DateTime.UtcNow;
        var homNay = NgayKinhDoanh.TuUtc(bayGio);
        var homQua = homNay.AddDays(-1);
        await NhapAsync(tenant, kho, "L3-A", 1, homQua);
        await NhapAsync(tenant, kho, "L3-A", 1, homQua.AddDays(-11));
        await GieoGiaTonAsync(tenant, "L3-A", 101m);

        await TrongUowAsync(async sp =>
        {
            var moc = new RptLaneMark(Guid.NewGuid(), tenant, RepProjection.TonKhoNgay, bayGio);
            moc.GhiNhanThanhCong(bayGio, bayGio);
            await sp.GetRequiredService<IRepository<RptLaneMark, Guid>>().InsertAsync(moc);

            var ky = new RepPeriodClose(
                Guid.NewGuid(), homQua.AddDays(-12), homQua.AddDays(-10), "chốt kỳ cho ca L3", $"l3-ky:{tenant}");
            ky.BatDauChot(Guid.NewGuid(), "chốt kỳ cho ca L3");
            ky.Chot(new string('a', 64), Guid.NewGuid(), bayGio.AddDays(-2));
            await sp.GetRequiredService<IRepository<RepPeriodClose, Guid>>().InsertAsync(ky);
            return true;
        }, tenant);

        await GieoLuotXongAsync(tenant, RepRunLog.TenJob.Reconcile, bayGio.AddDays(-5), homQua.AddDays(-4));
        await GieoLuotXongAsync(tenant, RepRunLog.TenJob.Aggregate, bayGio.AddHours(-1), homQua.AddDays(-4));
        var nguoiGoi = Guid.NewGuid();
        await GieoLuotXongAsync(tenant, RepRunLog.TenJob.Reconcile, bayGio, homQua, nguoiGoi);
        var daCo = (await LuotDoiChieuAsync(tenant)).Select(x => x.Id).ToHashSet();

        await NhipLanAsync(tenant, homNay);
        await NhipLanAsync(tenant, homNay);

        var moi = (await LuotDoiChieuAsync(tenant)).Where(x => !daCo.Contains(x.Id)).ToList();
        var run = Assert.Single(moi, x => x.Projection == RepProjection.TonKhoNgay);

        // L3 của `HieuSuatKenh` (lát 7b) chỉ chạy từ 04:30 vì làn của nó không có mốc đêm nay: có thì đúng một dòng.
        // Làn vòng quay chạy ngay sau ảnh tồn trong cùng nhịp nên L3 của nó so luôn, đúng một dòng.
        Assert.All(moi, x => Assert.Contains(
            x.Projection, new[] { RepProjection.TonKhoNgay, RepProjection.VongQuay, RepProjection.HieuSuatKenh }));
        Assert.Equal(moi.Count, moi.Select(x => x.Projection).Distinct().Count());
        Assert.Equal(RepRunStatus.Succeeded, Assert.Single(moi, x => x.Projection == RepProjection.VongQuay).Status);
        Assert.Equal(
            (RepProjection.TonKhoNgay, RepRunStatus.Succeeded, (string?)null, (Guid?)null, RepRunLog.LyDoHeThong.DoiChieuDem),
            (run.Projection, run.Status, run.LastErrorCode, run.RequestedBy, run.Reason));

        // Hai ngày của kỳ chốt bị chạm (−11, −10), ngày làn vừa ghi (−4) và ba ngày lookback.
        Assert.Equal((homQua.AddDays(-11), homQua, 6, 6), (run.FromDate, run.ToDate, run.WindowsTotal, run.WindowsDone));

        var lech = await LechTonAsync(tenant);
        Assert.Contains(lech, x => x.FactDate == homQua && x.DetectedByRunId == run.Id);
        Assert.Contains(lech, x => x.FactDate == homQua.AddDays(-10) && x.DetectedByRunId == run.Id);
        Assert.DoesNotContain(lech, x => x.FactDate == homQua.AddDays(-12));
    }
}
