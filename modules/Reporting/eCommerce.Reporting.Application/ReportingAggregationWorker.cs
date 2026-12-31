using System.Diagnostics;
using eCommerce.Kernel.Observability;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.Reporting;

/// <summary>
/// **JOB TỔNG HỢP READ-MODEL ĐỊNH KỲ** (`WP-08`, `07 §WP-08`: *"Job tổng hợp theo watermark"*).
///
/// 🔑 **VÌ SAO LÀ JOB (không tính lúc mở báo cáo):** tổng hợp là việc **đọc toàn bộ chứng từ của một ngày**.
/// Tính trong request ⇒ mỗi lần mở Dashboard là một lần quét bảng chứng từ, chậm dần theo dữ liệu, và
/// **không** có chỗ nào trả lời *"số liệu mới tới ngày nào"*.
///
/// 🚨 **BA BẪY ĐÃ TRẢ GIÁ (được `BackgroundWorkerCoCheTests` chặn):**
/// <list type="number">
///   <item>**Đăng ký** (`AddBackgroundWorkerAsync`) — thiếu là job **không bao giờ chạy**, không lỗi nào.</item>
///   <item>**Log VÔ ĐIỀU KIỆN ở câu lệnh ĐẦU TIÊN** — thiếu là *"im lặng"* không phân biệt được *"job không
///     chạy"* với *"chạy mà không có việc"*.</item>
///   <item>**Worker KHÔNG gọi `*AppService`** (có `[Authorize]`): worker không có principal ⇒
///     `AbpAuthorizationException` ⇒ job **chết giữa đường** mà chỉ có log mới thấy. Worker gọi
///     <see cref="TongHopBaoCaoService"/> (dịch vụ miền, có `UnitOfWork` bọc ngoài).</item>
/// </list>
/// **LÀN KÊNH `REP-003`** (`REP-003-arch` §5.5): sau lượt của mỗi tenant, kể cả lượt lỗi hay bỏ, chạy <see cref="LanHieuSuatKenh"/>
/// ở scope DI riêng — fact đã commit vẫn đúng. Cùng nhịp job, không có nhịp thứ hai.
/// 📌 `RunOnStart = true`: sau mỗi lần deploy, số liệu được cập nhật **ngay** thay vì trễ một nhịp.
///
/// **LẶP TENANT** (`REP-002-arch` §5.7, `D-686`): mỗi nhịp chạy host rồi lần lượt từng tenant có dữ liệu. Mỗi tenant một scope DI,
/// đổi `ICurrentTenant` **trước** khi mở UoW, UoW transactional riêng; một tenant lỗi không chặn tenant sau.
/// Nhịp đọc từ Setting toàn hệ thống `Reporting.NhipJobPhut` ở cuối mỗi nhịp.
///
/// 🆕 **`D-275` (giữ `D-271`):** lượt `Aggregate` **có việc** ghi `RepRunLog` (`BanHang`/`TonKho`) **trong cùng
/// UoW**; lượt **lỗi** ghi **đúng 1** dòng `Failed` (mỗi tenant) ở UoW **riêng** sau khi UoW chính rollback; lượt **không đổi số nào**
/// **0 dòng**; **bỏ nhịp vì khoá** chỉ `LogWarning` (`Skipped` dự trữ).
/// </summary>
public class ReportingAggregationWorker : AsyncPeriodicBackgroundWorkerBase
{
    public ReportingAggregationWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        // ⚠️ KHÔNG khai lại `Logger` — lớp cơ sở đã có (bài học CS0108).
        Timer.Period = ReportingSettingNames.NhipJobPhutMacDinh * 60 * 1000;
        Timer.RunOnStart = true;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        // 📌 **LOG VÔ ĐIỀU KIỆN Ở ĐẦU MỖI LƯỢT** — BẮT BUỘC cho mọi job (`inv-001` §27.3 + §43.4).
        Logger.LogInformation("JOB ReportingAggregationWorker: bắt đầu một lượt (mốc {Moc}, {JobName}, {CorrelationId}).",
            DateTime.UtcNow, nameof(ReportingAggregationWorker), PhamViNhip.MaMoi(out var maNhip));

        using var phamVi = PhamViNhip.Mo(
            Logger, workerContext.ServiceProvider, nameof(ReportingAggregationWorker), maNhip);

        foreach (var tenantId in await LietKeTenantAsync(workerContext.ServiceProvider))
        {
            try
            {
                await ChayMotTenantAsync(workerContext.ServiceProvider, tenantId);
            }
            catch (Exception ex)
            {
                // Lỗi ngoài phần tổng hợp (dựng scope, mở hay huỷ UoW): vẫn phải chạy tiếp tenant sau.
                Logger.LogError(ex, "JOB ReportingAggregationWorker: lượt của tenant {TenantId} hỏng.", tenantId);
            }

            // Sau khi UoW của lượt `REP-002` đã đóng.
            await ChayLanKenhAsync(workerContext.ServiceProvider, tenantId);
        }

        await LanTongHop.DatGaugeAsync(
            workerContext.ServiceProvider, Logger, nameof(ReportingAggregationWorker), RepProjection.HieuSuatKenh);
        await DatNhipAsync(workerContext.ServiceProvider);
    }

    /// <summary>Lỗi liệt kê ⇒ bỏ nhịp (danh sách rỗng): không đoán tenant nào phải chạy.</summary>
    private async Task<IReadOnlyList<Guid?>> LietKeTenantAsync(IServiceProvider goc)
    {
        try
        {
            using var scope = goc.CreateScope();

            return await scope.ServiceProvider.GetRequiredService<TongHopBaoCaoService>().LietKeTenantAsync();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "JOB ReportingAggregationWorker: KHÔNG liệt kê được tenant — bỏ nhịp này.");

            return [];
        }
    }

    private async Task ChayMotTenantAsync(IServiceProvider goc, Guid? tenantId)
    {
        using var scope = goc.CreateScope();

        // 🚨 ĐỔI TENANT TRƯỚC MỌI UoW — nếu không, query filter lọc nhầm tenant.
        using var doiTenant = scope.ServiceProvider.GetRequiredService<ICurrentTenant>().Change(tenantId);

        var uowManager = scope.ServiceProvider.GetRequiredService<IUnitOfWorkManager>();
        Exception? loiChinh = null;

        using (var uow = uowManager.Begin(requiresNew: true, isTransactional: true))
        {
            try
            {
                var tongHop = scope.ServiceProvider.GetRequiredService<TongHopBaoCaoService>();

                var batDauDo = Stopwatch.GetTimestamp();
                var luot = await tongHop.ChayLuotAsync(null, null, ghiAnhTonKho: true);

                // 🆕 `D-275` — ghi `RepRunLog` cho projection có việc, TRONG CÙNG UoW trước `CompleteAsync`.
                await GhiNhatKyThanhCongAsync(scope.ServiceProvider, luot);

                await uow.CompleteAsync();

                var ketQua = luot.Dto;

                Logger.LogInformation(
                    "JOB ReportingAggregationWorker: xong tenant {TenantId} — {SoNgay} ngày · {SoDongSuKien} dòng sự kiện · " +
                    "{SoDongTongHop} dòng tổng hợp · ghi lại {SoOGhi} ô · {SoAnh} ảnh tồn kho · mốc {MocBanLe}/{MocDonHang} · " +
                    "{DurationMs} ms.",
                    tenantId, ketQua.SoNgay, ketQua.SoDongSuKien, ketQua.SoDongTongHop, luot.SoOGhi, ketQua.SoAnhTonKho,
                    ketQua.MocBanLe, ketQua.MocDonHang, (long)Stopwatch.GetElapsedTime(batDauDo).TotalMilliseconds);
            }
            catch (BusinessException ex) when (ex.Code == eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa)
            {
                // 📌 Một lượt khác của tenant này đang chạy: **bỏ lượt**, KHÔNG phải lỗi. Ghi `Warning` để vẫn nhìn thấy
                // (nếu lặp liên tục nghĩa là nhịp quá ngắn so với thời gian tổng hợp). **0** dòng (`Skipped` dự trữ).
                Logger.LogWarning(
                    "JOB ReportingAggregationWorker: bỏ lượt tenant {TenantId} — một lượt tổng hợp khác đang chạy (khoá {Khoa}).",
                    tenantId, ex.Data["khoa"] ?? ReportingLockKeys.TongHopTheoTenant(tenantId));

                scope.ServiceProvider.GetService<eCommerceMetrics>()?.LockSkipped.Add(
                    1, new KeyValuePair<string, object?>(eCommerceMetricTags.Module, "reporting"));
            }
            catch (Exception ex)
            {
                // 🚨 KHÔNG nuốt lỗi thành "xong": nếu tổng hợp hỏng, read-model đứng ở ngày cũ và
                // **mọi báo cáo** sẽ nói số liệu của hôm qua như hôm nay.
                loiChinh = ex;
                Logger.LogError(ex,
                    "JOB ReportingAggregationWorker: THẤT BẠI ở tenant {TenantId} — read-model KHÔNG được cập nhật (báo cáo " +
                    "đang dừng ở mốc cũ). Xem log để sửa rồi chạy lại `POST /api/v1/reports/aggregate`.", tenantId);
            }
        }

        // 🆕 `D-275` — dòng lỗi ghi ở UoW RIÊNG, SAU khi UoW chính đã dispose/rollback, trong ngữ cảnh của CHÍNH tenant này.
        if (loiChinh is not null)
        {
            await GhiDongLoiAsync(scope.ServiceProvider, uowManager, loiChinh);
        }
    }

    private async Task ChayLanKenhAsync(IServiceProvider goc, Guid? tenantId)
    {
        try
        {
            using var scope = goc.CreateScope();

            // Đổi tenant TRƯỚC khi lấy dịch vụ và mở UoW.
            using var doiTenant = scope.ServiceProvider.GetRequiredService<ICurrentTenant>().Change(tenantId);

            await scope.ServiceProvider.GetRequiredService<LanHieuSuatKenh>()
                .ChayTrongNgayAsync(tenantId, nameof(ReportingAggregationWorker), Logger);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "JOB ReportingAggregationWorker: làn kênh của tenant {TenantId} hỏng.", tenantId);
        }
    }

    /// <summary>Đọc nhịp ở ngữ cảnh host: đổi Setting có hiệu lực từ nhịp sau, không cần khởi động lại.</summary>
    private async Task DatNhipAsync(IServiceProvider goc)
    {
        try
        {
            using var scope = goc.CreateScope();
            using var veHost = scope.ServiceProvider.GetRequiredService<ICurrentTenant>().Change(null);

            var caiDat = scope.ServiceProvider.GetRequiredService<ISettingProvider>();
            var phut = ReportingSettingNames.DocNhipJobPhut(await caiDat.GetOrNullAsync(ReportingSettingNames.NhipJobPhut));

            Timer.Period = phut * 60 * 1000;
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "JOB ReportingAggregationWorker: không đọc được nhịp job — giữ nhịp đang dùng.");
        }
    }

    private async Task GhiNhatKyThanhCongAsync(IServiceProvider sp, KetQuaLuotTongHop ketQua)
    {
        var quyetDinh = NhatKyAggregate.QuyetDinh(ketQua, NgayHomNay(sp));

        if (quyetDinh.Count == 0)
        {
            return;   // 📌 Không ô nào đổi số ⇒ 0 dòng (giữ log + metric as-built).
        }

        var repo = sp.GetRequiredService<IRepository<RepRunLog, Guid>>();
        var tenant = sp.GetRequiredService<ICurrentTenant>();
        var guid = sp.GetRequiredService<IGuidGenerator>();
        var luc = sp.GetRequiredService<IClock>().Now.ToUniversalTime();

        foreach (var q in quyetDinh)
        {
            var run = TaoRun(guid.Create(), tenant.Id, q, luc);

            run.BatDau(luc, Environment.MachineName);

            // `GhiCuaSo` từng ngày; dồn tổng số dòng vào cửa sổ cuối để bất biến RowsWritten = tổng.
            for (var ngay = q.FromDate; ngay <= q.ToDate; ngay = ngay.AddDays(1))
            {
                run.GhiCuaSo(ngay, ngay == q.ToDate ? q.RowsWritten : 0);
            }

            run.HoanTat(luc);
            await repo.InsertAsync(run);
        }
    }

    private async Task GhiDongLoiAsync(IServiceProvider sp, IUnitOfWorkManager uowManager, Exception loi)
    {
        try
        {
            using var uow = uowManager.Begin(requiresNew: true, isTransactional: true);

            var repo = sp.GetRequiredService<IRepository<RepRunLog, Guid>>();
            var tenant = sp.GetRequiredService<ICurrentTenant>();
            var guid = sp.GetRequiredService<IGuidGenerator>();
            var luc = sp.GetRequiredService<IClock>().Now.ToUniversalTime();
            var homNay = NgayHomNay(sp);

            // 📌 Lỗi là của CẢ lượt (không biết projection nào) ⇒ một dòng đại diện `BanHang`, phạm vi hôm nay.
            var q = new QuyetDinhNhatKy(RepProjection.BanHang, homNay, homNay, 1, 0);
            var run = TaoRun(guid.Create(), tenant.Id, q, luc);

            run.BatDau(luc, Environment.MachineName);
            run.ThatBai(NhatKyAggregate.MaLoi(loi), luc);

            await repo.InsertAsync(run);
            await uow.CompleteAsync();
        }
        catch (Exception loiGhi)
        {
            // 🚨 Ghi dòng lỗi cũng hỏng ⇒ LogError THỨ HAI, KHÔNG nuốt lỗi gốc (đã log ở trên).
            Logger.LogError(loiGhi,
                "JOB ReportingAggregationWorker: KHÔNG ghi được dòng RepRunLog lỗi cho lượt hỏng (xem lỗi gốc ở trên).");
        }
    }

    private static RepRunLog TaoRun(Guid runId, Guid? tenantId, QuyetDinhNhatKy q, DateTime luc)
        => new(
            runId,
            RepRunLog.TenJob.Aggregate,
            q.Projection,
            q.FromDate,
            q.ToDate,
            q.WindowsTotal,
            RepRunLog.LyDoHeThong.TongHopDinhKy,
            null,
            RepIdempotency.AggregateRun(tenantId, q.Projection, runId));

    private static DateOnly NgayHomNay(IServiceProvider sp)
    {
        var clock = sp.GetRequiredService<IClock>();
        var tuyChon = sp.GetRequiredService<IOptions<ReportingOptions>>().Value;

        return NgayKinhDoanh.TuUtc(clock.Now, tuyChon.GioLechUtc);
    }
}
