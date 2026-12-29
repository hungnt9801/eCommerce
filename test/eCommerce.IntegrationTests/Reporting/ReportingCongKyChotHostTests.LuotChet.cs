using System.Collections.Concurrent;
using System.Net;
using eCommerce.Kernel.Locking;
using eCommerce.Kernel.Observability;
using eCommerce.Reporting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.IntegrationTests;

/// <summary>
/// `REP-003-arch` §4 (lát 1b, `D-719`) — TC-48, TC-07 (b)–(e) trên PostgreSQL + Redis thật. Rào giữa hai giao dịch: chỉ kết luận
/// "đang chờ" khi thấy khoá chưa cấp trong `pg_locks`, hoặc khi bên kia đã tới rào `TaskCompletionSource`.
/// </summary>
public partial class ReportingCongKyChotHostTests
{
    private sealed class GomLog : ILogger<DonLuotChet>, ILogger, ILoggerProvider
    {
        public ConcurrentQueue<(LogLevel Muc, string Noi, Exception? Loi)> Dong { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Dong.Enqueue((logLevel, formatter(state, exception), exception));

        public ILogger CreateLogger(string categoryName) => this;

        public void Dispose()
        {
        }
    }

    /// <summary>Khoá thật, dừng TRƯỚC lời xin khoá dòng thứ <paramref name="lanDung"/> (1 = pha 1) tới khi được thả.</summary>
    private sealed class KhoaCoRao(IKhoaBaoCao that, int lanDung) : IKhoaBaoCao
    {
        private int _lan;

        public TaskCompletionSource DaToi { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource Tha { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task GiuOAsync(RepProjection projection, DateOnly ngay, CancellationToken ct = default) => that.GiuOAsync(projection, ngay, ct);

        public async Task GiuDongLuotAsync(Guid runId, int hanGiay, CancellationToken ct = default)
        {
            if (Interlocked.Increment(ref _lan) == lanDung)
            {
                DaToi.TrySetResult();
                await Tha.Task;
            }

            await that.GiuDongLuotAsync(runId, hanGiay, ct);
        }
    }

    /// <summary>Bộ ghi doanh thu thật, ghi lại ngày được gọi; <paramref name="trongLucGhi"/> chạy khi đang giữ khoá dòng.</summary>
    private sealed class BoGhiCoDau(IBoGhiO that, Func<DateOnly, Task>? trongLucGhi = null) : IBoGhiO
    {
        public List<DateOnly> DaGhi { get; } = [];

        public RepProjection Projection => that.Projection;

        public async Task<long> GhiNgayAsync(DateOnly ngay, IReadOnlyList<KyDaChot> kyChot, Guid runId, CancellationToken ct)
        {
            DaGhi.Add(ngay);

            if (trongLucGhi is not null)
            {
                await trongLucGhi(ngay);
            }

            return await that.GhiNgayAsync(ngay, kyChot, runId, ct);
        }
    }

    /// <summary>Một chủ lượt: đúng khung ba pha, KHÔNG giữ khoá Redis (chủ đã mất khoá). Trả mốc kết thúc của khung.</summary>
    private Task<DateTime?> ChayKhungAsync(
        Guid runId, Guid? tenant, ILogger nhatKy, BoGhiCoDau[] boGhiRa, Func<IKhoaBaoCao, IKhoaBaoCao>? boc = null,
        Func<DateOnly, Task>? trongLucGhi = null)
        => RiengAsync(async sp =>
        {
            using var doi = sp.GetRequiredService<ICurrentTenant>().Change(tenant);
            var repo = sp.GetRequiredService<IRepository<RepRunLog, Guid>>();
            var run = await repo.GetAsync(runId);
            var boGhi = new BoGhiCoDau(sp.GetServices<IBoGhiO>().Single(x => x.Projection == run.Projection), trongLucGhi);
            boGhiRa[0] = boGhi;
            var khoa = sp.GetRequiredService<IKhoaBaoCao>();

            var khung = new KhungLuotChay(
                repo, sp.GetRequiredService<IUnitOfWorkManager>(), sp.GetRequiredService<IClock>(),
                sp.GetRequiredService<eCommerceMetrics>(), sp.GetRequiredService<ICongKyChot>(), [boGhi],
                boc?.Invoke(khoa) ?? khoa, sp.GetRequiredService<IOptions<ReportingOptions>>());

            var cacNgay = new List<DateOnly>();

            for (var ngay = run.CheckpointDate?.AddDays(1) ?? run.FromDate; ngay <= run.ToDate; ngay = ngay.AddDays(1))
            {
                cacNgay.Add(ngay);
            }

            return await khung.ChayAsync(run, cacNgay, "test", nhatKy);
        });

    /// <summary>Dòng lượt khoảng ba ngày đã qua pha 1, xong <paramref name="xong"/> ngày — như Host dừng giữa lượt.</summary>
    private async Task<Guid> GieoLuotDangChayAsync(
        DateOnly tu, int xong, Guid? tenant = null, string job = RepRunLog.TenJob.Rebuild, DateTime? batDau = null,
        RepProjection phepChieu = RepProjection.BanHang)
    {
        var id = Guid.NewGuid();

        await TrongUowAsync(async sp =>
        {
            var run = new RepRunLog(id, job, phepChieu, tu, tu.AddDays(2), 3, "Lượt kẹt để thử D-719", null, "tc48-" + id);
            run.BatDau(batDau ?? DateTime.UtcNow, "may-cu");

            for (var i = 0; i < xong; i++)
            {
                run.GhiCuaSo(tu.AddDays(i), 1);
            }

            await sp.GetRequiredService<IRepository<RepRunLog, Guid>>().InsertAsync(run, autoSave: true);
            return true;
        }, tenant);

        return id;
    }

    private Task<RepRunLog> DocLuotAsync(Guid id, Guid? tenant = null)
        => TrongUowAsync(sp => sp.GetRequiredService<IRepository<RepRunLog, Guid>>().GetAsync(id), tenant);

    private Task<bool> SuaLuotAsync(Guid id, Action<RepRunLog> sua, Guid? tenant = null)
        => TrongUowAsync(async sp =>
        {
            var repo = sp.GetRequiredService<IRepository<RepRunLog, Guid>>();
            var run = await repo.GetAsync(id);
            sua(run);
            await repo.UpdateAsync(run);
            return true;
        }, tenant);

    private Task<LanChayDto> RebuildLaiAsync(DateOnly tu, DateOnly den, string lyDo)
        => RiengAsync(sp => sp.GetRequiredService<IReportAdminAppService>().StartRebuildAsync(
            new StartRebuildInput { FromDate = tu, ToDate = den, Projection = RepProjection.BanHang, Reason = lyDo }));

    private Task<LanChayDto> ResumeAsync(Guid id)
        => RiengAsync(sp => sp.GetRequiredService<IReportAdminAppService>().ResumeRebuildAsync(id));

    /// <summary>Đúng một lượt dọn như đầu nhịp của worker, với log gom được.</summary>
    private Task<bool> DonAsync(GomLog nhatKy)
        => RiengAsync(async sp =>
        {
            await ActivatorUtilities.CreateInstance<DonLuotChet>(sp, (ILogger<DonLuotChet>)nhatKy).DonTatCaAsync();
            return true;
        });

    private async Task XoaLuotAsync(params Guid[] ids)
    {
        foreach (var id in ids)
        {
            await using var cmd = ha.Nguon.CreateCommand("""delete from "RepRunLogs" where "Id" = $1""");
            cmd.Parameters.AddWithValue(id);
            await cmd.ExecuteNonQueryAsync();
        }
    }

    // ═════════════════════════ TC-48 ═════════════════════════

    [Fact]
    public async Task TC48_i_rebuild_ket_xong_1_tren_3__PartiallySucceeded__khong_tu_chay_tiep__resume_thi_Succeeded()
    {
        var ngay = NgayMoi();
        await GieoDonAsync(ngay);
        await GieoDonAsync(ngay.AddDays(1));
        var id = await GieoLuotDangChayAsync(ngay, 1);

        await MotLuotWorkerAsync<ReportRebuildWorker>();   // nhịp thật: bỏ bước dọn khỏi worker thì ca này đỏ

        var run = await DocLuotAsync(id);
        Assert.Equal(
            (RepRunStatus.PartiallySucceeded, 1, (DateOnly?)ngay, (string?)RepRunLog.MaKetThuc.LuotMatChu),
            (run.Status, run.WindowsDone, run.CheckpointDate, run.LastErrorCode));

        await MotLuotWorkerAsync<ReportRebuildWorker>();
        Assert.Equal(RepRunStatus.PartiallySucceeded, (await DocLuotAsync(id)).Status);   // không tự chạy tiếp

        await ResumeAsync(id);
        await MotLuotWorkerAsync<ReportRebuildWorker>();

        var cuoi = await DocLuotAsync(id);
        Assert.Equal((RepRunStatus.Succeeded, 3, 2), (cuoi.Status, cuoi.WindowsDone, cuoi.AttemptNo));
        Assert.Empty((await AnhAsync(ngay)).FactId);   // ngày đã xong không chạy lại
        Assert.Single((await AnhAsync(ngay.AddDays(1))).FactId);

        // Log của bước dọn: worker dùng logger của Host nên đo bằng một dòng kẹt thứ hai, gọi thẳng với logger gom.
        var ketNua = await GieoLuotDangChayAsync(NgayMoi(), 1);
        var nhatKy = new GomLog();
        await DonAsync(nhatKy);
        Assert.Single(nhatKy.Dong, x => x.Muc == LogLevel.Warning && x.Noi.Contains(ketNua.ToString(), StringComparison.Ordinal));
    }

    [Fact]
    public async Task TC48_ii_xong_0_tren_3__Failed__rebuild_ly_do_khac_la_luot_moi()
    {
        var ngay = NgayMoi();
        var id = await GieoLuotDangChayAsync(ngay, 0);

        await MotLuotWorkerAsync<ReportRebuildWorker>();

        var run = await DocLuotAsync(id);
        Assert.Equal((RepRunStatus.Failed, (string?)RepRunLog.MaKetThuc.LuotMatChu), (run.Status, run.LastErrorCode));

        var moi = await RebuildLaiAsync(ngay, ngay.AddDays(2), "Chạy lại sau lượt chết");
        Assert.False(moi.AlreadyRequested);
        Assert.NotEqual(id, moi.Id);

        await MotLuotWorkerAsync<ReportRebuildWorker>();
        Assert.Equal(RepRunStatus.Succeeded, (await DocLuotAsync(moi.Id)).Status);
    }

    /// <summary>(iii) đủ 3/3, và (viii): dòng kẹt của một tenant, nhịp chạy ở host.</summary>
    [Fact]
    public async Task TC48_iii_viii_dong_ket_cua_tenant_B_du_3_tren_3__nhip_o_host_thi_Succeeded()
    {
        var tenant = Guid.NewGuid();
        var id = await GieoLuotDangChayAsync(NgayMoi(), 3, tenant);

        await MotLuotWorkerAsync<ReportRebuildWorker>();

        var run = await DocLuotAsync(id, tenant);
        Assert.Equal((RepRunStatus.Succeeded, (string?)null), (run.Status, run.LastErrorCode));
    }

    [Theory]
    [InlineData(RepRunLog.TenJob.Rebuild)]
    [InlineData(RepRunLog.TenJob.Aggregate)]
    public async Task TC48_iv_khoa_cua_luot_dang_co_nguoi_giu_thi_dong_khong_doi_du_da_chay_5_gio(string job)
    {
        var tenant = Guid.NewGuid();
        var id = await GieoLuotDangChayAsync(NgayMoi(), 1, tenant, job, DateTime.UtcNow.AddHours(-5));
        var khoa = ha.Di.GetRequiredService<IAbpDistributedLock>();

        // Giữ đúng khoá mà CHỦ giữ, không lấy qua `CuaLuot`: `CuaLuot` trả sai khoá thì ca này phải đỏ.
        var khoaCuaChu = job == RepRunLog.TenJob.Rebuild
            ? ReportingLockKeys.Rebuild(tenant, RepProjection.BanHang)
            : ReportingLockKeys.TongHopTheoTenant(tenant);

        await using (var giu = await khoa.TryAcquireAsync(khoaCuaChu))
        {
            Assert.NotNull(giu);
            await MotLuotWorkerAsync<ReportRebuildWorker>();

            var run = await DocLuotAsync(id, tenant);
            Assert.Equal((RepRunStatus.Running, 1, (string?)null), (run.Status, run.WindowsDone, run.LastErrorCode));
        }

        // Nhả khoá thì nhịp sau kết thúc: khoá là thứ duy nhất đã giữ dòng lại.
        await MotLuotWorkerAsync<ReportRebuildWorker>();
        Assert.Equal(RepRunStatus.PartiallySucceeded, (await DocLuotAsync(id, tenant)).Status);
    }

    /// <summary>Nhịp của một làn tổng hợp: khoá của làn → dọn → pha 1 chèn dòng mới → khung. `null` ⇒ làn bỏ nhịp.</summary>
    private async Task<Guid?> NhipLanAsync(DateOnly ngay, Guid? tenant, string lyDo)
    {
        var khoa = ha.Di.GetRequiredService<IAbpDistributedLock>();
        await using var giu = await khoa.TryAcquireAsync(ReportingLockKeys.TongHopTheoTenant(tenant), TimeSpan.FromSeconds(10));
        Assert.NotNull(giu);

        var duocChay = await RiengAsync(async sp =>
        {
            using var doi = sp.GetRequiredService<ICurrentTenant>().Change(tenant);
            return await sp.GetRequiredService<DonLuotChet>().DonCuaLanAsync(RepProjection.BanHang);
        });

        if (!duocChay)
        {
            return null;
        }

        var id = await ChenLuotTongHopAsync(ngay, tenant, lyDo);
        await ChayKhungAsync(id, tenant, new GomLog(), new BoGhiCoDau[1]);
        return id;
    }

    private async Task<Guid> ChenLuotTongHopAsync(DateOnly ngay, Guid? tenant, string lyDo)
    {
        var id = Guid.NewGuid();

        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<RepRunLog, Guid>>().InsertAsync(
                new RepRunLog(id, RepRunLog.TenJob.Aggregate, RepProjection.BanHang, ngay, ngay, 1, lyDo, null, "tc48-" + id),
                autoSave: true);
            return true;
        }, tenant);

        return id;
    }

    [Fact]
    public async Task TC48_v_luot_Aggregate_ket__nhip_cua_lan_don_roi_ghi_duoc_o_moi__khong_23505()
    {
        var ngay = NgayMoi();
        var ket = await GieoLuotDangChayAsync(ngay, 1, job: RepRunLog.TenJob.Aggregate);
        await GieoDonAsync(ngay);

        // Ngoài phạm vi của làn: phép chiếu khác, và cùng phép chiếu của tenant khác. Chủ của chúng giữ khoá KHÁC khoá làn này.
        var tenantKhac = Guid.NewGuid();
        var khacPhepChieu = await GieoLuotDangChayAsync(
            ngay, 1, job: RepRunLog.TenJob.Aggregate, phepChieu: RepProjection.TonKho);
        var khacTenant = await GieoLuotDangChayAsync(ngay, 1, tenantKhac, RepRunLog.TenJob.Aggregate);

        try
        {
            var moi = await NhipLanAsync(ngay, null, "TC-48 v nhịp sau khi kẹt");

            Assert.NotNull(moi);
            Assert.Equal(RepRunStatus.PartiallySucceeded, (await DocLuotAsync(ket)).Status);
            Assert.Equal(RepRunStatus.Succeeded, (await DocLuotAsync(moi.Value)).Status);
            Assert.Single((await AnhAsync(ngay)).FactId);
            Assert.Equal(RepRunStatus.Running, (await DocLuotAsync(khacPhepChieu)).Status);
            Assert.Equal(RepRunStatus.Running, (await DocLuotAsync(khacTenant, tenantKhac)).Status);
        }
        finally
        {
            await XoaLuotAsync(khacPhepChieu, khacTenant);
        }
    }

    [Fact]
    public async Task TC48_vi_pha_3_loi_DB_mot_lan__nhip_ke_don_va_khong_con_dong_Running()
    {
        const string lyDo = "TC-48 vi pha ba loi";
        var tenant = Guid.NewGuid();
        var ngay = NgayMoi();

        await ChayLenhAsync(
            $$"""
            create or replace function qa_tc48_vi() returns trigger language plpgsql as $f$ begin raise exception 'tc48-vi'; end $f$;
            create trigger qa_tc48_vi before update on "RepRunLogs" for each row
                when (old."Reason" = '{{lyDo}}' and old."Status" = 1 and new."Status" <> 1) execute function qa_tc48_vi();
            """);

        try
        {
            await Assert.ThrowsAnyAsync<Exception>(() => NhipLanAsync(ngay, tenant, lyDo));
        }
        finally
        {
            await ChayLenhAsync("""drop trigger qa_tc48_vi on "RepRunLogs"; drop function qa_tc48_vi();""");
        }

        Assert.Equal(1, await DemLuotRunningAsync(tenant));

        var moi = await NhipLanAsync(ngay, tenant, "TC-48 vi nhịp kế tiếp");

        Assert.NotNull(moi);
        Assert.Equal(RepRunStatus.Succeeded, (await DocLuotAsync(moi.Value, tenant)).Status);
        Assert.Equal(0, await DemLuotRunningAsync(tenant));
    }

    private async Task ChayLenhAsync(string sql)
    {
        await using var cmd = ha.Nguon.CreateCommand(sql);
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task<long> DemLuotRunningAsync(Guid tenant)
    {
        await using var cmd = ha.Nguon.CreateCommand("""select count(*) from "RepRunLogs" where "TenantId" = $1 and "Status" = 1""");
        cmd.Parameters.AddWithValue(tenant);
        return (long)(await cmd.ExecuteScalarAsync())!;
    }

    /// <summary>(vii): chủ cũ dừng giữa hai ngày và đã mất khoá; nhịp khác kết thúc dòng rồi mới thả.</summary>
    [Fact]
    public async Task TC48_vii_chu_cu_ghi_tiep_sau_khi_luot_da_bi_ket_thuc__nem_0015__ngay_do_khong_doi()
    {
        var ngay = NgayMoi();
        await GieoDonAsync(ngay.AddDays(1));
        var id = await ChenLuotRebuildAsync(ngay);
        var nhatKy = new GomLog();
        var boGhi = new BoGhiCoDau[1];
        KhoaCoRao rao = null!;

        var chuCu = ChayKhungAsync(id, null, nhatKy, boGhi, k => rao = new KhoaCoRao(k, 3));
        await ChoToiAsync(() => rao?.DaToi.Task, chuCu);

        try
        {
            await DonAsync(new GomLog());
        }
        finally
        {
            rao.Tha.SetResult();
        }

        Assert.Null(await chuCu);
        Assert.Contains(nhatKy.Dong, x => x.Loi is BusinessException { Code: ReportingErrorCodes.ChuyenTrangThaiKhongHopLe });
        Assert.Equal([ngay], boGhi[0].DaGhi);
        Assert.Empty((await AnhAsync(ngay.AddDays(1))).FactId);

        var run = await DocLuotAsync(id);
        Assert.Equal(
            (RepRunStatus.PartiallySucceeded, 1, (DateOnly?)ngay, (string?)RepRunLog.MaKetThuc.LuotMatChu),
            (run.Status, run.WindowsDone, run.CheckpointDate, run.LastErrorCode));
    }

    /// <summary>(vii-b): như (vii) nhưng lượt đã `resume` và đang chạy với chủ mới khi chủ cũ được thả.</summary>
    [Fact]
    public async Task TC48_vii_b_chu_cu_duoc_tha_khi_chu_moi_dang_chay__chu_cu_khong_ghi__chu_moi_ghi_du_moi_ngay()
    {
        var ngay = NgayMoi();
        var id = await ChenLuotRebuildAsync(ngay);
        var boCu = new BoGhiCoDau[1];
        var boMoi = new BoGhiCoDau[1];
        KhoaCoRao raoCu = null!;
        KhoaCoRao raoMoi = null!;

        var chuCu = ChayKhungAsync(id, null, new GomLog(), boCu, k => raoCu = new KhoaCoRao(k, 3));
        await ChoToiAsync(() => raoCu?.DaToi.Task, chuCu);
        Task<DateTime?> chuMoi;

        // Ca đỏ giữa chừng vẫn phải thả hai rào, không để lượt treo kéo đổ ca khác trên DB chung.
        try
        {
            await DonAsync(new GomLog());
            await ResumeAsync(id);

            chuMoi = ChayKhungAsync(id, null, new GomLog(), boMoi, k => raoMoi = new KhoaCoRao(k, 2));
            await ChoToiAsync(() => raoMoi?.DaToi.Task, chuMoi);

            raoCu.Tha.SetResult();
            Assert.Null(await chuCu);
            Assert.Equal([ngay], boCu[0].DaGhi);

            var giua = await DocLuotAsync(id);
            Assert.Equal((RepRunStatus.Running, 2, (DateOnly?)ngay), (giua.Status, giua.AttemptNo, giua.CheckpointDate));
        }
        finally
        {
            raoCu.Tha.TrySetResult();
            raoMoi?.Tha.TrySetResult();
        }

        Assert.NotNull(await chuMoi);
        Assert.Equal([ngay.AddDays(1), ngay.AddDays(2)], boMoi[0].DaGhi);

        var cuoi = await DocLuotAsync(id);
        Assert.Equal((RepRunStatus.Succeeded, 3), (cuoi.Status, cuoi.WindowsDone));
    }

    /// <summary>Khoá dòng lượt: bước dọn chen vào giữa lúc chủ kiểm và lúc chủ ghi thì không đổi được dòng.</summary>
    [Fact]
    public async Task Buoc_don_xen_vao_khi_chu_dang_ghi_mot_ngay__dong_van_Running__chu_chay_xong()
    {
        var ngay = NgayMoi();
        var id = await ChenLuotRebuildAsync(ngay);
        var daToi = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tha = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var chu = ChayKhungAsync(id, null, new GomLog(), new BoGhiCoDau[1], trongLucGhi: async d =>
        {
            if (d == ngay)
            {
                daToi.TrySetResult();
                await tha.Task;
            }
        });
        await ChoToiAsync(() => daToi.Task, chu);

        try
        {
            await DonAsync(new GomLog());
            Assert.Equal(RepRunStatus.Running, (await DocLuotAsync(id)).Status);
        }
        finally
        {
            tha.SetResult();
        }

        Assert.NotNull(await chu);
        Assert.Equal((RepRunStatus.Succeeded, 3), ((await DocLuotAsync(id)).Status, (await DocLuotAsync(id)).WindowsDone));
    }

    [Fact]
    public async Task Lan_ma_khoa_dong_dang_ban_thi_bo_nhip__khong_cham_dong__nha_roi_thi_chay_khong_23505()
    {
        var tenant = Guid.NewGuid();
        var ngay = NgayMoi();
        var ket = await GieoLuotDangChayAsync(ngay, 1, tenant, RepRunLog.TenJob.Aggregate);

        await using (var chu = await MoAsync(sp => GiuAsync(sp, k => k.GiuDongLuotAsync(ket, 2)), tenant))
        {
            Assert.Null(await NhipLanAsync(ngay, tenant, "Nhịp khi chủ còn đang ghi"));
            Assert.Equal(RepRunStatus.Running, (await DocLuotAsync(ket, tenant)).Status);
            await chu.CommitAsync();
        }

        Assert.NotNull(await NhipLanAsync(ngay, tenant, "Nhịp sau khi chủ nhả khoá"));
        Assert.Equal(RepRunStatus.PartiallySucceeded, (await DocLuotAsync(ket, tenant)).Status);
    }

    private async Task<Guid> ChenLuotRebuildAsync(DateOnly tu)
    {
        var id = Guid.NewGuid();

        await TrongUowAsync(async sp =>
        {
            await sp.GetRequiredService<IRepository<RepRunLog, Guid>>().InsertAsync(
                new RepRunLog(id, RepRunLog.TenJob.Rebuild, RepProjection.BanHang, tu, tu.AddDays(2), 3, "Lượt thử chủ cũ chủ mới",
                    null, "tc48-" + id),
                autoSave: true);
            return true;
        });

        return id;
    }

    /// <summary>Chờ rào được chạm; <paramref name="viec"/> xong trước rào là ca hỏng.</summary>
    private static async Task ChoToiAsync(Func<Task?> rao, Task viec)
    {
        for (var i = 0; i < 2000 && rao() is null && !viec.IsCompleted; i++)
        {
            await Task.Delay(10);
        }

        var toi = rao();
        Assert.NotNull(toi);
        Assert.Same(toi, await Task.WhenAny(toi, viec, Task.Delay(TimeSpan.FromSeconds(30))));
    }

    // ═════════════════════════ TC-07 (b)–(e) ═════════════════════════

    [Fact]
    public async Task TC07_b_resume_luot_Aggregate__0015__dong_khong_doi()
    {
        var ngay = NgayMoi();
        var id = await GieoLuotDangChayAsync(ngay, 1, job: RepRunLog.TenJob.Aggregate);
        await SuaLuotAsync(id, x => x.MotPhan("loi-gia"));

        var loi = await Assert.ThrowsAsync<BusinessException>(() => ResumeAsync(id));

        Assert.Equal(ReportingErrorCodes.ChuyenTrangThaiKhongHopLe, loi.Code);
        Assert.Equal(HttpStatusCode.Conflict, MaHttp(loi.Code!));
        var run = await DocLuotAsync(id);
        Assert.Equal((RepRunStatus.PartiallySucceeded, 1, "loi-gia"), (run.Status, run.AttemptNo, run.LastErrorCode));
    }

    /// <summary>Mã HTTP Host thật trả cho mã lỗi; thiếu map thì ABP trả `403`.</summary>
    private HttpStatusCode MaHttp(string ma)
        => ha.Di.GetRequiredService<IOptions<AbpExceptionHttpStatusCodeOptions>>().Value.ErrorCodeToHttpStatusCodeMappings[ma];

    [Fact]
    public async Task TC07_c_dong_Aggregate_Queued__worker_khong_chay__1_log_Error__dong_khong_doi()
    {
        var tenant = Guid.NewGuid();
        var id = await ChenLuotTongHopAsync(NgayMoi(), tenant, "Dòng Aggregate chèn tay");
        var nhatKy = new GomLog();

        try
        {
            await Task.Run(async () =>
            {
                using var scope = ha.Di.CreateScope();
                var worker = ActivatorUtilities.CreateInstance<ReportRebuildWorker>(scope.ServiceProvider);
                worker.LazyServiceProvider = new AbpLazyServiceProvider(
                    new ServiceCollection().AddLogging(b => b.AddProvider(nhatKy)).BuildServiceProvider());
                var doWork = typeof(ReportRebuildWorker).GetMethod(
                    "DoWorkAsync", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
                await (Task)doWork.Invoke(worker, [new PeriodicBackgroundWorkerContext(scope.ServiceProvider)])!;
            });

            var run = await DocLuotAsync(id, tenant);
            Assert.Equal((RepRunStatus.Queued, 0, 0), (run.Status, run.AttemptNo, run.WindowsDone));
            Assert.Single(nhatKy.Dong, x => x.Muc == LogLevel.Error && x.Noi.Contains(id.ToString(), StringComparison.Ordinal));
        }
        finally
        {
            await XoaLuotAsync(id);
        }
    }

    private async Task<Guid> ChenLuotMotPhanAsync()
    {
        var ngay = NgayMoi();
        var id = await GieoLuotDangChayAsync(ngay, 1);
        await SuaLuotAsync(id, x => x.MotPhan("loi-gia"));
        return id;
    }

    [Fact]
    public async Task TC07_d_resume_khi_co_luot_Rebuild_khac_cung_phep_chieu__Lock_0001_kem_runId__dong_khong_doi()
    {
        var id = await ChenLuotMotPhanAsync();
        var khac = await ChenLuotRebuildAsync(NgayMoi());

        try
        {
            var loi = await Assert.ThrowsAsync<BusinessException>(() => ResumeAsync(id));

            Assert.Equal((LockErrorCodes.KhongGianhDuocKhoa, (object)khac), (loi.Code, loi.Data["runId"]));
            Assert.Equal(HttpStatusCode.Conflict, MaHttp(loi.Code!));
            var run = await DocLuotAsync(id);
            Assert.Equal((RepRunStatus.PartiallySucceeded, 1), (run.Status, run.AttemptNo));
        }
        finally
        {
            await XoaLuotAsync(khac);
        }
    }

    /// <summary>
    /// Rào sau câu đọc: giữ `SHARE` trên bảng nên đọc chạy, ghi chờ. Cả hai bên đã đọc xong và đang chờ ghi thì mới thả.
    /// </summary>
    private async Task<T[]> HaiBenCungGhiAsync<T>(params Func<Task<T>>[] viec)
    {
        Task<T>[] chay;

        await using (var ketNoi = await ha.Nguon.OpenConnectionAsync())
        await using (var giaoDich = await ketNoi.BeginTransactionAsync())
        {
            await using (var khoa = new Npgsql.NpgsqlCommand("""lock table "RepRunLogs" in share mode""", ketNoi, giaoDich))
            {
                await khoa.ExecuteNonQueryAsync();
            }

            chay = viec.Select(x => x()).ToArray();

            var haiBenCho = false;

            for (var i = 0; i < 1000 && !haiBenCho && !chay.Any(x => x.IsCompleted); i++)
            {
                await using var dem = ha.Nguon.CreateCommand(
                    """select count(*) from pg_locks where not granted and locktype = 'relation' and relation = '"RepRunLogs"'::regclass""");
                haiBenCho = (long)(await dem.ExecuteScalarAsync())! == 2;
                await Task.Delay(10);
            }

            await giaoDich.CommitAsync();
            Assert.True(haiBenCho, "Hai bên không cùng tới bước ghi.");
        }

        return await Task.WhenAll(chay);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TC07_e_hai_POST_rebuild_dong_thoi__mot_luot_moi__ben_kia_AlreadyRequested(bool cungLyDo)
    {
        var ngay = NgayMoi();

        var kq = await HaiBenCungGhiAsync(
            () => RebuildLaiAsync(ngay, ngay, "Hai yêu cầu cùng một lúc"),
            () => RebuildLaiAsync(ngay, ngay, cungLyDo ? "Hai yêu cầu cùng một lúc" : "Yêu cầu thứ hai lý do khác"));

        try
        {
            Assert.Equal([false, true], kq.Select(x => x.AlreadyRequested).Order());
            Assert.Equal(kq[0].Id, kq[1].Id);
            Assert.Equal(1, await DemAsync("""select count(*) from "RepRunLogs" where "FromDate" = $1""", ngay));
        }
        finally
        {
            await XoaLuotAsync(kq[0].Id);
        }
    }

    /// <summary>Hai `resume` cùng qua câu đọc: index "đang chạy" chặn bên sau (`23505`) ⇒ vẫn là `Lock:0001`, không lỗi DB.</summary>
    [Fact]
    public async Task Hai_resume_dong_thoi__mot_ben_duoc__ben_kia_Lock_0001()
    {
        Guid[] id = [await ChenLuotMotPhanAsync(), await ChenLuotMotPhanAsync()];

        async Task<string?> ThuAsync(Guid x)
        {
            try
            {
                await ResumeAsync(x);
                return null;
            }
            catch (BusinessException ex)
            {
                return ex.Code;
            }
        }

        try
        {
            var kq = await HaiBenCungGhiAsync(() => ThuAsync(id[0]), () => ThuAsync(id[1]));

            Assert.Equal([null, LockErrorCodes.KhongGianhDuocKhoa], kq.Order());
        }
        finally
        {
            await XoaLuotAsync(id);
        }
    }
}
