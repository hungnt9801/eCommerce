using eCommerce.Kernel.Observability;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.Reporting;

/// <summary>
/// Khung ba pha của một lượt chạy (`REP-003-arch` §4.4): pha 1 `Queued → Running`; pha 2 mỗi ngày một UoW, dữ liệu và `GhiCuaSo`
/// cùng commit; pha 3 ghi trạng thái cuối trong UoW riêng.
///
/// Bên gọi giữ khoá phân tán của lượt suốt lời gọi và đã đổi `ICurrentTenant` sang tenant của lượt. Lấy một thể hiện cho MỘT lượt
/// (các <see cref="IBoGhiO"/> đi theo thể hiện đó).
/// </summary>
public class KhungLuotChay : ITransientDependency
{
    private readonly IRepository<RepRunLog, Guid> _luot;
    private readonly IUnitOfWorkManager _uow;
    private readonly IClock _dongHo;
    private readonly eCommerceMetrics _metrics;
    private readonly ICongKyChot _congKyChot;
    private readonly IEnumerable<IBoGhiO> _boGhi;

    public KhungLuotChay(
        IRepository<RepRunLog, Guid> luot,
        IUnitOfWorkManager uow,
        IClock dongHo,
        eCommerceMetrics metrics,
        ICongKyChot congKyChot,
        IEnumerable<IBoGhiO> boGhi)
    {
        _luot = luot;
        _uow = uow;
        _dongHo = dongHo;
        _metrics = metrics;
        _congKyChot = congKyChot;
        _boGhi = boGhi;
    }

    /// <param name="ban">Dòng lượt đọc trước pha 1; chỉ dùng `Id`, `Projection`, `CheckpointDate`, `ToDate`.</param>
    /// <param name="cacNgay">Các ngày phải ghi, tăng dần. Ngày đầu lỗi thì dừng, không chạy ngày sau.</param>
    /// <param name="tenJob">Tên đứng đầu dòng log.</param>
    /// <returns>Mốc kết thúc lượt (UTC) của pha 3.</returns>
    public async Task<DateTime> ChayAsync(
        RepRunLog ban,
        IReadOnlyList<DateOnly> cacNgay,
        string tenJob,
        ILogger nhatKy,
        CancellationToken ct = default)
    {
        var runId = ban.Id;
        var projection = ban.Projection;

        // Chọn bộ ghi TRƯỚC pha 1: thiếu thì ném lúc dòng còn `Queued`.
        var boGhi = _boGhi.SingleOrDefault(x => x.Projection == projection)
            ?? throw new InvalidOperationException($"Chưa có bộ ghi ô cho phép chiếu {projection}.");

        var luc = _dongHo.Now.ToUniversalTime();

        // Pha 1: Queued → Running.
        using (var uow = _uow.Begin(requiresNew: true, isTransactional: true))
        {
            var r = await _luot.GetAsync(runId);
            r.BatDau(luc, Environment.MachineName);
            await _luot.UpdateAsync(r);
            await uow.CompleteAsync();
        }

        var coLoi = false;
        string? maLoi = null;

        // Pha 2: mỗi ngày một UoW — ghi dữ liệu + GhiCuaSo cùng commit.
        foreach (var ngay in cacNgay)
        {
            try
            {
                using var uow = _uow.Begin(requiresNew: true, isTransactional: true);

                var r = await _luot.GetAsync(runId);
                var kyChot = await _congKyChot.GiuDeGhiAsync(ct);
                var soDong = await boGhi.GhiNgayAsync(ngay, kyChot, runId, ct);

                r.GhiCuaSo(ngay, soDong);
                await _luot.UpdateAsync(r);
                await uow.CompleteAsync();

                _metrics.ReportingRowsWritten.Add(soDong, Tag(projection));
                _metrics.ReportingReplaceConflict.Add(1, Tag(projection));
            }
            catch (Exception ex)
            {
                coLoi = true;
                maLoi = ex is BusinessException be ? be.Code : ex.GetType().Name;

                _metrics.ReportingProjectionFailed.Add(
                    1,
                    Tag(projection),
                    new KeyValuePair<string, object?>(eCommerceMetricTags.Reason, "error"));

                nhatKy.LogError(ex,
                    "JOB {Job}: lượt {RunId} lỗi ở cửa sổ {Ngay} — dừng (đã commit {Done}/{Total} cửa sổ).",
                    tenJob, runId, ngay, ban.CheckpointDate, ban.ToDate);
                break;
            }
        }

        // Pha 3: trạng thái terminal trong UoW RIÊNG (không bị rollback cùng lỗi cửa sổ).
        using (var uow = _uow.Begin(requiresNew: true, isTransactional: true))
        {
            var r = await _luot.GetAsync(runId);
            var now = _dongHo.Now.ToUniversalTime();

            if (!coLoi && r.WindowsDone == r.WindowsTotal)
            {
                r.HoanTat(now);
                nhatKy.LogInformation("JOB {Job}: lượt {RunId} XONG ({Rows} dòng).", tenJob, runId, r.RowsWritten);
            }
            else if (r.WindowsDone > 0)
            {
                r.MotPhan(maLoi ?? ReportingErrorCodes.ChuyenTrangThaiKhongHopLe);
                nhatKy.LogWarning("JOB {Job}: lượt {RunId} MỘT PHẦN ({Done}/{Total}).",
                    tenJob, runId, r.WindowsDone, r.WindowsTotal);
            }
            else
            {
                r.ThatBai(maLoi ?? ReportingErrorCodes.ChuyenTrangThaiKhongHopLe, now);
                nhatKy.LogWarning("JOB {Job}: lượt {RunId} THẤT BẠI.", tenJob, runId);
            }

            await _luot.UpdateAsync(r);
            await uow.CompleteAsync();

            return now;
        }
    }

    private static KeyValuePair<string, object?> Tag(RepProjection projection)
        => new(eCommerceMetricTags.Projection, projection.MaChuoi());
}
