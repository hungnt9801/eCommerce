using eCommerce.Kernel.Observability;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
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
    private readonly IKhoaBaoCao _khoa;
    private readonly IOptions<ReportingOptions> _tuyChon;

    public KhungLuotChay(
        IRepository<RepRunLog, Guid> luot,
        IUnitOfWorkManager uow,
        IClock dongHo,
        eCommerceMetrics metrics,
        ICongKyChot congKyChot,
        IEnumerable<IBoGhiO> boGhi,
        IKhoaBaoCao khoa,
        IOptions<ReportingOptions> tuyChon)
    {
        _luot = luot;
        _uow = uow;
        _dongHo = dongHo;
        _metrics = metrics;
        _congKyChot = congKyChot;
        _boGhi = boGhi;
        _khoa = khoa;
        _tuyChon = tuyChon;
    }

    /// <param name="ban">
    /// Dòng lượt. Lượt có sẵn: đọc trước pha 1, chỉ dùng `Id`, `JobName`, `Projection`, `WindowsDone`, `WindowsTotal`. Lượt mới:
    /// dòng chưa lưu, pha 1 chèn chính nó.
    /// </param>
    /// <param name="cacNgay">Các ngày phải ghi, tăng dần. Ngày đầu lỗi thì dừng, không chạy ngày sau.</param>
    /// <param name="tenJob">Tên đứng đầu dòng log.</param>
    /// <param name="luotMoi">
    /// Lượt của làn L1/L2 (`REP-003-arch` §4.4): pha 1 `BatDau` rồi chèn trong cùng UoW, nên không bao giờ còn dòng `Queued`.
    /// </param>
    /// <returns>
    /// Mốc kết thúc lượt (UTC) của pha 3. `null` ⇒ lần gọi này không kết thúc lượt: bỏ nhịp ở pha 1, không còn là chủ, hoặc
    /// pha 3 không giành được khoá dòng lượt (dòng để `Running`, <see cref="DonLuotChet"/> xử lý ở nhịp sau).
    /// </returns>
    public async Task<DateTime?> ChayAsync(
        RepRunLog ban,
        IReadOnlyList<DateOnly> cacNgay,
        string tenJob,
        ILogger nhatKy,
        bool luotMoi = false,
        CancellationToken ct = default)
    {
        var runId = ban.Id;
        var projection = ban.Projection;

        // Chọn bộ ghi TRƯỚC pha 1: thiếu thì ném lúc dòng còn `Queued`.
        var boGhi = _boGhi.SingleOrDefault(x => x.Projection == projection)
            ?? throw new InvalidOperationException($"Chưa có bộ ghi ô cho phép chiếu {projection}.");

        var luc = _dongHo.Now.ToUniversalTime();
        var hanKhoaDong = _tuyChon.Value.ChoKhoaGhiGiay;
        int lanChay;

        // Pha 1: Queued → Running, dưới khoá dòng lượt. Hai bên cùng nhặt một dòng thì bên sau nhận 0015.
        try
        {
            using var uow = _uow.Begin(requiresNew: true, isTransactional: true);

            await _khoa.GiuDongLuotAsync(runId, hanKhoaDong, ct);
            var r = luotMoi ? ban : await _luot.GetAsync(runId);
            r.BatDau(luc, Environment.MachineName);
            lanChay = r.AttemptNo;

            if (luotMoi)
            {
                await _luot.InsertAsync(r, cancellationToken: ct);
            }
            else
            {
                await _luot.UpdateAsync(r);
            }

            await uow.CompleteAsync();
        }
        catch (BusinessException ex) when (ex.Code is eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa
                                           or ReportingErrorCodes.ChuyenTrangThaiKhongHopLe)
        {
            // `LockKey` chỉ có khi hết hạn khoá; nhánh 0015 để trống.
            nhatKy.LogWarning(ex,
                "JOB {Job}: bỏ lượt {RunId} — dòng lượt đang bận hoặc không còn Queued ({Code}), khoá {LockKey}.",
                tenJob, runId, ex.Code, ex.Data["khoa"]);

            // Dòng không còn `Queued` (0015) là hai bên cùng nhặt một lượt, không phải khoá bận (`D-737`).
            if (ex.Code == eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa)
            {
                _metrics.LockSkipped.Add(1, TagModule());
            }

            return null;
        }

        var coLoi = false;
        string? maLoi = null;
        var daCommit = ban.WindowsDone;
        var tongCuaSo = ban.WindowsTotal;

        // Pha 2: mỗi ngày một UoW — ghi dữ liệu + GhiCuaSo cùng commit.
        foreach (var ngay in cacNgay)
        {
            try
            {
                using var uow = _uow.Begin(requiresNew: true, isTransactional: true);

                // Bước (0): khoá dòng lượt giữ tới commit, nên không ai đổi dòng giữa lúc kiểm và lúc ghi.
                await _khoa.GiuDongLuotAsync(runId, hanKhoaDong, ct);
                var r = await _luot.GetAsync(runId);
                r.KiemConLaChu(lanChay);

                var kyChot = await _congKyChot.GiuDeGhiAsync(ct);
                var soDong = await boGhi.GhiNgayAsync(ngay, kyChot, runId, ct);

                r.GhiCuaSo(ngay, soDong);
                await _luot.UpdateAsync(r);
                await uow.CompleteAsync();
                daCommit++;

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

                // Hết hạn chờ khoá lúc ghi một ngày, dù ở khoá nào (`rep-003` §13).
                var hetHanKhoa = maLoi == eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa;

                if (hetHanKhoa)
                {
                    _metrics.LockTimeout.Add(1, TagModule());
                }

                // Hết hạn khoá: L1/L2 chỉ là bỏ nhịp nên `Warning`, rebuild vẫn `Error` (`D-579` (3)).
                if (!hetHanKhoa)
                {
                    nhatKy.LogError(ex,
                        "JOB {Job}: lượt {RunId} lỗi ở cửa sổ {Ngay} — dừng (đã commit {Done}/{Total} cửa sổ), mã {LastErrorCode}.",
                        tenJob, runId, ngay, daCommit, tongCuaSo, maLoi);
                }
                else if (ban.JobName == RepRunLog.TenJob.Rebuild)
                {
                    nhatKy.LogError(ex,
                        "JOB {Job}: lượt {RunId} lỗi ở cửa sổ {Ngay} — dừng (đã commit {Done}/{Total} cửa sổ), " +
                        "khoá {LockKey}, mã {LastErrorCode}.",
                        tenJob, runId, ngay, daCommit, tongCuaSo, ex.Data["khoa"], maLoi);
                }
                else
                {
                    nhatKy.LogWarning(ex,
                        "JOB {Job}: lượt {RunId} hết hạn chờ khoá {LockKey} ở cửa sổ {Ngay} — dừng " +
                        "(đã commit {Done}/{Total} cửa sổ).",
                        tenJob, runId, ex.Data["khoa"], ngay, daCommit, tongCuaSo);
                }

                break;
            }
        }

        // Pha 3: trạng thái terminal trong UoW RIÊNG (không bị rollback cùng lỗi cửa sổ).
        try
        {
            using var uow = _uow.Begin(requiresNew: true, isTransactional: true);

            await _khoa.GiuDongLuotAsync(runId, hanKhoaDong, ct);
            var r = await _luot.GetAsync(runId);

            if (!r.ConLaChu(lanChay))
            {
                nhatKy.LogWarning("JOB {Job}: lượt {RunId} không còn là của lần chạy này — không ghi trạng thái.", tenJob, runId);
                return null;
            }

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
        catch (BusinessException ex) when (ex.Code == eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa)
        {
            nhatKy.LogError(ex,
                "JOB {Job}: lượt {RunId} không ghi được trạng thái cuối, khoá {LockKey} — dòng để Running, nhịp sau dọn.",
                tenJob, runId, ex.Data["khoa"]);
            return null;
        }
    }

    private static KeyValuePair<string, object?> Tag(RepProjection projection)
        => new(eCommerceMetricTags.Projection, projection.MaChuoi());

    private static KeyValuePair<string, object?> TagModule()
        => new(eCommerceMetricTags.Module, "reporting");
}
