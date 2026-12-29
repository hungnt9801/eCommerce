using eCommerce.Kernel.Observability;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Reporting;
using eCommerce.Tests.Reporting.HaTang;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.DistributedLocking;
using Volo.Abp.MultiTenancy;

namespace eCommerce.Tests.Reporting;

/// <summary>`D-719`, `REP-003-arch` §4: máy trạng thái của lượt không còn ai chạy, khoá của lượt và bước dọn.</summary>
public class LuotChetTests
{
    private static readonly DateTime Luc = new(2026, 12, 29, 3, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Ngay1 = new(2026, 12, 1);

    private static RepRunLog Luot(int xong, string job = RepRunLog.TenJob.Rebuild)
    {
        var run = new RepRunLog(
            Guid.NewGuid(), job, RepProjection.BanHang, Ngay1, Ngay1.AddDays(2), 3, "Lượt kẹt để kiểm D-719", null, "k-" + Guid.NewGuid());
        run.BatDau(Luc, "may-cu");

        for (var i = 0; i < xong; i++)
        {
            run.GhiCuaSo(Ngay1.AddDays(i), 1);
        }

        return run;
    }

    [Theory]
    [InlineData(0, RepRunStatus.Failed, "LuotMatChu")]
    [InlineData(1, RepRunStatus.PartiallySucceeded, "LuotMatChu")]
    [InlineData(3, RepRunStatus.Succeeded, null)]
    public void KetThucVangChu_theo_so_ngay_da_commit(int xong, RepRunStatus trangThai, string? maLoi)
    {
        var run = Luot(xong);

        run.KetThucVangChu(Luc);

        Assert.Equal((trangThai, maLoi, xong), (run.Status, run.LastErrorCode, run.WindowsDone));
        Assert.Equal(xong == 0 ? null : (DateOnly?)Ngay1.AddDays(xong - 1), run.CheckpointDate);

        var loi = Assert.Throws<BusinessException>(() => run.KetThucVangChu(Luc));
        Assert.Equal(ReportingErrorCodes.ChuyenTrangThaiKhongHopLe, loi.Code);
    }

    [Fact]
    public void BatDau_cong_AttemptNo__chi_dung_lan_chay_dang_Running_la_chu()
    {
        var run = Luot(1);
        run.KiemConLaChu(1);
        run.KetThucVangChu(Luc);

        Assert.Throws<BusinessException>(() => run.KiemConLaChu(1));

        run.YeuCauChayLai();
        run.BatDau(Luc, "may-moi");

        Assert.Equal(2, run.AttemptNo);
        run.KiemConLaChu(2);
        var loi = Assert.Throws<BusinessException>(() => run.KiemConLaChu(1));
        Assert.Equal(ReportingErrorCodes.ChuyenTrangThaiKhongHopLe, loi.Code);
    }

    [Fact]
    public void Resume_luot_Aggregate_nem_0015_va_khong_doi_dong()
    {
        var run = Luot(1, RepRunLog.TenJob.Aggregate);
        run.MotPhan("loi-gia");

        var loi = Assert.Throws<BusinessException>(run.YeuCauChayLai);

        Assert.Equal(ReportingErrorCodes.ChuyenTrangThaiKhongHopLe, loi.Code);
        Assert.Equal(RepRunStatus.PartiallySucceeded, run.Status);
    }

    [Fact]
    public void Khoa_cua_luot_theo_loai_luot_va_phep_chieu()
    {
        var tenant = Guid.Parse("00000001-0000-0000-0000-000000000000");

        Assert.Equal(
            ReportingLockKeys.Rebuild(tenant, RepProjection.TonKho),
            ReportingLockKeys.CuaLuot(RepRunLog.TenJob.Rebuild, tenant, RepProjection.TonKho));
        Assert.Equal("report:tong-hop", ReportingLockKeys.CuaLuot(RepRunLog.TenJob.Aggregate, null, RepProjection.BanHang));
        Assert.Equal($"report:tong-hop:{tenant}", ReportingLockKeys.CuaLuot(RepRunLog.TenJob.Aggregate, tenant, RepProjection.TonKho));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ReportingLockKeys.CuaLuot(RepRunLog.TenJob.Reconcile, tenant, RepProjection.BanHang));
    }

    private sealed class KhoaNem : IAbpDistributedLock
    {
        public Task<IAbpDistributedLockHandle?> TryAcquireAsync(
            string name, TimeSpan timeout = default, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("Redis lỗi (giả lập).");
    }

    private sealed class KhoaDongKhongDung : IKhoaBaoCao
    {
        public Task GiuOAsync(RepProjection projection, DateOnly ngay, CancellationToken ct = default) => throw new NotSupportedException();

        public Task GiuDongLuotAsync(Guid runId, int hanGiay, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class BoLocGia : IDataFilter
    {
        private sealed class Khong : IDisposable
        {
            public void Dispose() { }
        }

        public IDisposable Enable<TFilter>() where TFilter : class => new Khong();

        public IDisposable Disable<TFilter>() where TFilter : class => new Khong();

        public bool IsEnabled<TFilter>() where TFilter : class => true;
    }

    [Fact]
    public async Task Redis_loi_luc_thu_khoa_thi_LogError_va_khong_ket_thuc_luot_nao()
    {
        var repo = new RepoBaoCaoGia<RepRunLog>();
        var run = Luot(1);
        repo.Them(run);
        var uow = new UowManagerLoy();
        var nhatKy = new LogGhi<DonLuotChet>();
        var don = new DonLuotChet(
            repo, uow, new DongHoBaoCaoGia(Luc), new TenantBaoCaoGia(), new BoLocGia(), new KhoaNem(), new KhoaDongKhongDung(),
            new eCommerceMetrics(), nhatKy);

        await don.DonTatCaAsync();

        Assert.Equal((RepRunStatus.Running, 0), (run.Status, uow.LanBegin.Count));
        Assert.Equal(LogLevel.Error, Assert.Single(nhatKy.Dong).Muc);
    }
}
