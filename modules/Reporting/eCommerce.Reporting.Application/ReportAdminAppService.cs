using System.Data.Common;
using eCommerce.Inventory;
using eCommerce.Kernel.Data;
using eCommerce.Kernel.Observability;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.Reporting;

/// <summary>
/// **APP SERVICE VẬN HÀNH GĐ3** (`WP-26`, `REP-001` §6) — rebuild · chốt kỳ · đối chiếu.
///
/// 🔐 `[Authorize]` **cấp class** = `eCommerce.Reports`; các method **ghi** gắn thêm quyền hẹp (AND-combination).
/// 🚨 **Idempotency ở mọi biên vào** (`D-274`/`§5.6`): rebuild cùng khoảng+cùng lý do ⇒ trả bản ghi cũ
/// (`AlreadyRequested`); dòng `Reconcile` dùng khoá theo lượt (`…:{runId}`) ⇒ chạy lại cùng khoảng **không**
/// `unique_violation`. Không nhận `tenantId` từ client — server lấy `ICurrentTenant`.
/// </summary>
[Authorize(eCommerceConsts.Permissions.Reports.Default)]
public class ReportAdminAppService : ApplicationService, IReportAdminAppService
{
    private readonly IRepository<RepRunLog, Guid> _lanChay;
    private readonly IRepository<RepPeriodClose, Guid> _kyChot;
    private readonly IRepository<RepConsistencyCheck, Guid> _lech;
    private readonly IRepository<RptAggDailySales, Guid> _agg;
    private readonly IRepository<RptFactSalesLine, Guid> _fact;
    private readonly IRepository<RptFactInventorySnapshot, Guid> _anhTonKho;
    private readonly IRepository<InventoryItem, Guid> _tonKho;
    private readonly TongHopBaoCaoService _tongHop;
    private readonly IAbpDistributedLock _khoa;
    private readonly IClock _dongHo;
    private readonly ICurrentTenant _tenant;
    private readonly IGuidGenerator _guid;
    private readonly IOptions<ReportingOptions> _tuyChon;
    private readonly eCommerceMetrics _metrics;
    private readonly ICongKyChot _congKyChot;

    public ReportAdminAppService(
        IRepository<RepRunLog, Guid> lanChay,
        IRepository<RepPeriodClose, Guid> kyChot,
        IRepository<RepConsistencyCheck, Guid> lech,
        IRepository<RptAggDailySales, Guid> agg,
        IRepository<RptFactSalesLine, Guid> fact,
        IRepository<RptFactInventorySnapshot, Guid> anhTonKho,
        IRepository<InventoryItem, Guid> tonKho,
        TongHopBaoCaoService tongHop,
        IAbpDistributedLock khoa,
        IClock dongHo,
        ICurrentTenant tenant,
        IGuidGenerator guid,
        IOptions<ReportingOptions> tuyChon,
        eCommerceMetrics metrics,
        ICongKyChot congKyChot)
    {
        _lanChay = lanChay;
        _kyChot = kyChot;
        _lech = lech;
        _agg = agg;
        _fact = fact;
        _anhTonKho = anhTonKho;
        _tonKho = tonKho;
        _tongHop = tongHop;
        _khoa = khoa;
        _dongHo = dongHo;
        _tenant = tenant;
        _guid = guid;
        _tuyChon = tuyChon;
        _metrics = metrics;
        _congKyChot = congKyChot;
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    // REBUILD
    // ══════════════════════════════════════════════════════════════════════════════════════════════════

    /// <inheritdoc />
    [Authorize(eCommerceConsts.Permissions.Reports.Rebuild)]
    public async Task<LanChayDto> StartRebuildAsync(StartRebuildInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        KiemHopLeKhoang(input.FromDate, input.ToDate);

        if (!Enum.IsDefined(input.Projection))
        {
            throw new BusinessException(ReportingErrorCodes.NguonKhongHopLe).WithData("projection", input.Projection);
        }

        var lyDo = KiemLyDo(input.Reason, RepPeriodClose.NguongLyDoToiThieu);

        KhoangChot.KiemRebuildTonKho(input.Projection, input.FromDate, input.ToDate, NgayHomNay());
        KiemHoTroRebuildRep003(input.Projection);

        // Ngày chưa hết thì chưa có số cuối ngày, kỳ chưa hết thì chưa có dòng (`D-723` (4)).
        if (input.Projection is RepProjection.TonKhoNgay or RepProjection.VongQuay)
        {
            KhoangChot.KiemDaKetThuc(input.ToDate, NgayHomNay());
        }

        await ChanNeuGiaoKyDaChotAsync(input.FromDate, input.ToDate);

        var key = RepIdempotency.Rebuild(input.Projection, _tenant.Id, input.FromDate, input.ToDate, lyDo);

        var hienCo = await TimTheoKhoaAsync(key);

        if (hienCo is not null)
        {
            return ChuyenLanChay(hienCo, alreadyRequested: true);
        }

        // 🚨 Hàng rào NGHIỆP VỤ trước unique `UX_RepRunLogs_TenantId_Job_Projection_DangChay`
        // (partial `WHERE Status IN (0,1)`): đã có lượt `Rebuild` `Queued`/`Running` cùng projection —
        // khoảng/lý do KHÁC nên `IdempotencyKey` khác ⇒ nếu cứ `InsertAsync` sẽ `23505` nổi thành **500**.
        // Trả lượt đang chạy (`AlreadyRequested = true`) để client biết *"một lượt rebuild đang chờ/chạy"*.
        var dangChay = await TimRebuildDangChayAsync(input.Projection);

        if (dangChay is not null)
        {
            return ChuyenLanChay(dangChay, alreadyRequested: true);
        }

        // Ảnh tồn kho chỉ có hôm nay; phép chiếu khác đi từng ngày, kể cả `VongQuay` (ngày D ghi các kỳ kết thúc ở D).
        var soNgayKhoang = input.ToDate.DayNumber - input.FromDate.DayNumber + 1;
        var soNgay = input.Projection switch
        {
            RepProjection.TonKho => 1,
            RepProjection.BanHang or RepProjection.TonKhoNgay or RepProjection.VongQuay or RepProjection.HieuSuatKenh
                => soNgayKhoang,
            _ => throw new ArgumentOutOfRangeException(nameof(input), input.Projection, "Phép chiếu không khai.")
        };

        var run = new RepRunLog(
            _guid.Create(),
            RepRunLog.TenJob.Rebuild,
            input.Projection,
            input.FromDate,
            input.ToDate,
            soNgay,
            lyDo,
            CurrentUser.Id,
            key);

        // Chèn trong UoW RIÊNG, bắt `23505` bên ngoài nó: sau lỗi đó PostgreSQL từ chối mọi lệnh tiếp theo của giao dịch.
        try
        {
            using var uow = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: true);

            await _lanChay.InsertAsync(run);
            await uow.SaveChangesAsync();
            await uow.CompleteAsync();
        }
        catch (Exception ex) when (LaTrungDuyNhat(ex))
        {
            // Hai yêu cầu cùng lúc: bên thua trả lượt của bên thắng. Lượt đó vừa xong nên không còn thấy ⇒ 409, không chèn lại.
            var kia = await TimTheoKhoaAsync(key) ?? await TimRebuildDangChayAsync(input.Projection);

            return kia is not null
                ? ChuyenLanChay(kia, alreadyRequested: true)
                : throw LuotRebuildKhac(input.Projection, null, ex);
        }

        return ChuyenLanChay(run, alreadyRequested: false);
    }

    /// <inheritdoc />
    [Authorize(eCommerceConsts.Permissions.Reports.Rebuild)]
    public async Task<LanChayDto> ResumeRebuildAsync(Guid runId)
    {
        var projection = default(RepProjection);

        try
        {
            using var uow = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: true);

            var run = await LayLanChayAsync(runId);
            projection = run.Projection;
            KiemHoTroRebuildRep003(projection);
            run.YeuCauChayLai();

            if (await TimRebuildDangChayAsync(projection, truLuot: runId) is { } khac)
            {
                throw LuotRebuildKhac(projection, khac.Id);
            }

            await _lanChay.UpdateAsync(run);
            await uow.SaveChangesAsync();
            await uow.CompleteAsync();

            return ChuyenLanChay(run, alreadyRequested: false);
        }
        catch (Exception ex) when (LaTrungDuyNhat(ex))
        {
            var khac = await TimRebuildDangChayAsync(projection, truLuot: runId);

            throw LuotRebuildKhac(projection, khac?.Id, ex);
        }
    }

    /// <inheritdoc />
    public async Task<LanChayDto> GetLanChayAsync(Guid runId)
        => ChuyenLanChay(await LayLanChayAsync(runId), alreadyRequested: false);

    /// <inheritdoc />
    public async Task<LanChayPageDto> GetLanChaysAsync(GetLanChayInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var q = await _lanChay.GetQueryableAsync();

        if (input.Projection is { } projection)
        {
            q = q.Where(x => x.Projection == projection);
        }

        if (input.Status is { } status)
        {
            q = q.Where(x => x.Status == status);
        }

        var total = await AsyncExecuter.CountAsync(q);

        var items = await AsyncExecuter.ToListAsync(
            q.OrderByDescending(x => x.CreationTime)
             .Skip(Math.Max(0, input.SkipCount))
             .Take(input.MaxResultCount <= 0 ? 20 : input.MaxResultCount));

        return new LanChayPageDto
        {
            TotalCount = total,
            Items = items.Select(x => ChuyenLanChay(x, alreadyRequested: false)).ToList()
        };
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    // CHỐT KỲ
    // ══════════════════════════════════════════════════════════════════════════════════════════════════

    /// <inheritdoc />
    [UnitOfWork(isTransactional: true)]
    [Authorize(eCommerceConsts.Permissions.Reports.PeriodClose)]
    public async Task<KyChotDto> ClosePeriodAsync(ClosePeriodInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        KiemHopLeKhoang(input.FromDate, input.ToDate);
        var lyDo = KiemLyDo(input.Reason, RepPeriodClose.NguongLyDoToiThieu);

        var tenant = _tenant.Id;

        await using var giuKhoa = await _khoa.TryAcquireAsync(
            ReportingLockKeys.PeriodClose(tenant), TimeSpan.FromSeconds(2));

        if (giuKhoa is null)
        {
            throw new BusinessException(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa)
                .WithData("khoa", ReportingLockKeys.PeriodClose(tenant))
                .WithData("lyDo", "Một lượt chốt kỳ KHÁC đang chạy — chờ rồi thử lại.");
        }

        // 🔒 Chờ mọi lượt ghi `Rpt*` đang mở commit, rồi chặn lượt ghi mới tới khi kỳ này commit. Phải đứng trước mọi lệnh đọc kỳ
        // và đọc số liệu: băm xong mà số còn đổi thì `SnapshotHash` sai (`D-572` (3)).
        await _congKyChot.GiuDeChotAsync();

        var key = RepIdempotency.PeriodClose(tenant, input.FromDate, input.ToDate);

        var ky = await _kyChot.FirstOrDefaultAsync(x => x.IdempotencyKey == key);

        if (ky is not null && ky.Status == RepPeriodStatus.DaChot)
        {
            return ChuyenKyChot(ky, alreadyClosed: true);
        }

        // Chốt lúc này là khoá luôn doanh thu của đơn chưa giao (`D-705`). Kỳ chỉ có bán lẻ cũng không miễn.
        if (!_tuyChon.Value.DonHangTheoMocGiao)
        {
            throw new BusinessException(ReportingErrorCodes.ChotKyKhiCoMocGiaoTat)
                .WithData("tu", input.FromDate)
                .WithData("den", input.ToDate)
                .WithData("lyDo", "Đơn hàng đang tính theo ngày tạo đơn — bật Reporting:DonHangTheoMocGiao và rebuild doanh thu khoảng mở trước khi chốt kỳ.");
        }

        // Chốt kỳ còn đang chạy thì phần còn lại của ngày bị bỏ ô mà không có lỗi (`D-712`). Đứng sau nhánh `AlreadyClosed`: gọi lại
        // kỳ đã chốt vẫn trả như cũ.
        KhoangChot.KiemDaKetThuc(input.ToDate, NgayHomNay());

        // 🚨 Hai kỳ `DaChot` chồng nhau ⇒ 0012 (kiểm TRƯỚC; EXCLUDE ở DB là hàng rào cuối).
        var q = await _kyChot.GetQueryableAsync();
        var kyKhac = ky?.Id ?? Guid.Empty;

        var trung = await AsyncExecuter.CountAsync(q.Where(x =>
            x.Status == RepPeriodStatus.DaChot
            && x.Id != kyKhac
            && x.FromDate <= input.ToDate
            && x.ToDate >= input.FromDate));

        if (trung > 0)
        {
            throw new BusinessException(ReportingErrorCodes.KyChongLan)
                .WithData("tu", input.FromDate)
                .WithData("den", input.ToDate)
                .WithData("lyDo", "Khoảng ngày giao với một kỳ ĐÃ CHỐT khác.");
        }

        if (ky is null)
        {
            ky = new RepPeriodClose(_guid.Create(), input.FromDate, input.ToDate, lyDo, key);
            await _kyChot.InsertAsync(ky);
        }

        // Đối chiếu lại toàn khoảng (không tạo RepRunLog) — §6.2 bước 4. Chờ lượt đối chiếu đang mở commit: khoá Redis của nó nhả
        // trước commit nên không chặn được lượt này chèn trùng dòng lệch.
        await _congKyChot.GiuDeDoiChieuAsync();
        var (_, daDong) = await DoiChieuKhoangAsync(input.FromDate, input.ToDate, null, ghiRunLog: false, requestedBy: null);

        // Câu đếm bên dưới đọc từ DB: chưa lưu thì lệch vừa thấy không được đếm và kỳ vẫn chốt (`D-695`).
        await LuuDoiChieuAsync();

        var moQ = await _lech.GetQueryableAsync();

        var conMo = await AsyncExecuter.CountAsync(moQ.Where(x =>
            x.ResolvedAtUtc == null && x.FactDate >= input.FromDate && x.FactDate <= input.ToDate));

        KhoangChot.KiemConLechChuaXuLy(conMo);
        GhiNhanDaDong(input.FromDate, input.ToDate, daDong);

        var hash = await TinhHashKyAsync(input.FromDate, input.ToDate);
        var by = CurrentUser.Id;
        var luc = _dongHo.Now.ToUniversalTime();

        ky.BatDauChot(by, lyDo);
        ky.Chot(hash, by, luc);
        await _kyChot.UpdateAsync(ky);

        return ChuyenKyChot(ky, alreadyClosed: false);
    }

    /// <inheritdoc />
    [UnitOfWork(isTransactional: true)]
    [Authorize(eCommerceConsts.Permissions.Reports.PeriodReopen)]
    public async Task<KyChotDto> ReopenPeriodAsync(ReopenPeriodInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var tenant = _tenant.Id;

        await using var giuKhoa = await _khoa.TryAcquireAsync(
            ReportingLockKeys.PeriodClose(tenant), TimeSpan.FromSeconds(2));

        if (giuKhoa is null)
        {
            throw new BusinessException(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa)
                .WithData("khoa", ReportingLockKeys.PeriodClose(tenant));
        }

        await _congKyChot.GiuDeChotAsync();

        // Đọc kỳ SAU khi có khoá: đọc trước thì lượt mở đến sau dùng bản cũ và ghi đè dấu vết của lượt vừa commit.
        var ky = await _kyChot.FirstOrDefaultAsync(x => x.Id == input.PeriodId)
                 ?? throw new BusinessException(ReportingErrorCodes.LanChayKhongTonTai)
                     .WithData("periodId", input.PeriodId);

        ky.MoLai(CurrentUser.Id, input.Reason, _dongHo.Now.ToUniversalTime());
        await _kyChot.UpdateAsync(ky);

        return ChuyenKyChot(ky, alreadyClosed: false);
    }

    /// <inheritdoc />
    public async Task<KyChotDto> GetKyChotAsync(Guid id)
    {
        var ky = await _kyChot.FirstOrDefaultAsync(x => x.Id == id)
                 ?? throw new BusinessException(ReportingErrorCodes.LanChayKhongTonTai).WithData("periodId", id);

        return ChuyenKyChot(ky, alreadyClosed: false);
    }

    /// <inheritdoc />
    public async Task<KyChotPageDto> GetKyChotsAsync(GetKyChotInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var q = await _kyChot.GetQueryableAsync();

        if (input.Status is { } status)
        {
            q = q.Where(x => x.Status == status);
        }

        var total = await AsyncExecuter.CountAsync(q);

        var items = await AsyncExecuter.ToListAsync(
            q.OrderByDescending(x => x.FromDate)
             .Skip(Math.Max(0, input.SkipCount))
             .Take(input.MaxResultCount <= 0 ? 20 : input.MaxResultCount));

        return new KyChotPageDto
        {
            TotalCount = total,
            Items = items.Select(x => ChuyenKyChot(x, alreadyClosed: false)).ToList()
        };
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    // ĐỐI CHIẾU
    // ══════════════════════════════════════════════════════════════════════════════════════════════════

    /// <inheritdoc />
    [UnitOfWork(isTransactional: true)]
    [Authorize(eCommerceConsts.Permissions.Reports.Reconcile)]
    public async Task<KetQuaDoiChieuDto> RunReconciliationAsync(RunReconciliationInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        KiemHopLeKhoang(input.FromDate, input.ToDate);

        // Khoá idempotency của dòng lượt dựng từ mã chuỗi, mà mã chuỗi ném với giá trị lạ ⇒ chặn ở cửa.
        if (input.Projection is { } yeuCau && !Enum.IsDefined(yeuCau))
        {
            throw new BusinessException(ReportingErrorCodes.NguonKhongHopLe).WithData("projection", yeuCau);
        }

        var tenant = _tenant.Id;

        await using var giuKhoa = await _khoa.TryAcquireAsync(
            ReportingLockKeys.Reconciliation(tenant), TimeSpan.FromSeconds(2));

        if (giuKhoa is null)
        {
            throw new BusinessException(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa)
                .WithData("khoa", ReportingLockKeys.Reconciliation(tenant));
        }

        await _congKyChot.GiuDeDoiChieuAsync();

        var (ketQua, daDong) = await DoiChieuKhoangAsync(
            input.FromDate, input.ToDate, input.Projection, ghiRunLog: true, requestedBy: CurrentUser.Id);

        await LuuDoiChieuAsync();
        GhiNhanDaDong(input.FromDate, input.ToDate, daDong);

        return ketQua;
    }

    /// <inheritdoc />
    public async Task<LechSoPageDto> GetLechSoAsync(GetLechSoInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var q = await _lech.GetQueryableAsync();

        if (input.Projection is { } projection)
        {
            q = q.Where(x => x.Projection == projection);
        }

        if (input.FromDate is { } tu)
        {
            q = q.Where(x => x.FactDate >= tu);
        }

        if (input.ToDate is { } den)
        {
            q = q.Where(x => x.FactDate <= den);
        }

        if (input.DaXuLy is { } daXuLy)
        {
            q = daXuLy
                ? q.Where(x => x.ResolvedAtUtc != null)
                : q.Where(x => x.ResolvedAtUtc == null);
        }

        var total = await AsyncExecuter.CountAsync(q);

        var items = await AsyncExecuter.ToListAsync(
            q.OrderByDescending(x => x.FactDate)
             .Skip(Math.Max(0, input.SkipCount))
             .Take(input.MaxResultCount <= 0 ? 20 : input.MaxResultCount));

        return new LechSoPageDto
        {
            TotalCount = total,
            Items = items.Select(ChuyenLechSo).ToList()
        };
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    // ĐỐI CHIẾU — LÕI DÙNG CHUNG
    // ══════════════════════════════════════════════════════════════════════════════════════════════════

    /// <summary>Bên gọi phải giữ <see cref="ICongKyChot.GiuDeDoiChieuAsync"/> trước, và gọi <see cref="LuuDoiChieuAsync"/> sau.</summary>
    private async Task<(KetQuaDoiChieuDto KetQua, IReadOnlyDictionary<RepProjection, int> DaDong)> DoiChieuKhoangAsync(
        DateOnly from,
        DateOnly to,
        RepProjection? projection,
        bool ghiRunLog,
        Guid? requestedBy)
    {
        var dsProjection = projection.HasValue
            ? new[] { projection.Value }
            : new[] { RepProjection.BanHang, RepProjection.TonKho };

        var luc = _dongHo.Now.ToUniversalTime();
        var soNgayKhoang = to.DayNumber - from.DayNumber + 1;

        // Đọc sau khoá đối chiếu của bên gọi: không lượt chốt kỳ nào commit được nên danh sách không đổi giữa lượt.
        var kyChot = await _congKyChot.DocKyDaChotAsync();

        var soNgayDaSo = 0;
        var soDongLech = 0;
        var soDongLechMoi = 0;
        var daDong = new Dictionary<RepProjection, int>();

        foreach (var p in dsProjection)
        {
            RepRunLog? run = null;

            if (ghiRunLog)
            {
                var runId = _guid.Create();

                run = new RepRunLog(
                    runId,
                    RepRunLog.TenJob.Reconcile,
                    p,
                    from,
                    to,
                    soNgayKhoang,
                    RepRunLog.LyDoHeThong.DoiChieu,
                    requestedBy,
                    RepIdempotency.Reconcile(_tenant.Id, p, runId));

                run.BatDau(luc, null);
                await _lanChay.InsertAsync(run);
            }

            for (var ngay = from; ngay <= to; ngay = ngay.AddDays(1))
            {
                var (soLech, soMoi, soDong) = await DoiChieuMotNgayAsync(p, ngay, kyChot, run?.Id);

                soNgayDaSo++;
                soDongLech += soLech;
                soDongLechMoi += soMoi;
                daDong[p] = daDong.GetValueOrDefault(p) + soDong;

                if (run is not null)
                {
                    run.GhiCuaSo(ngay, soLech);
                }
            }

            if (run is not null)
            {
                run.HoanTat(luc);
                await _lanChay.UpdateAsync(run);
            }
        }

        var ketQua = new KetQuaDoiChieuDto
        {
            SoNgayDaSo = soNgayDaSo,
            SoDongLech = soDongLech,
            SoDongLechMoi = soDongLechMoi,
            SoDongDaDong = daDong.Values.Sum()
        };

        return (ketQua, daDong);
    }

    /// <summary>
    /// Lưu dòng lệch vừa chèn/đóng, KHÔNG commit. Không có UoW ⇒ để ném: bỏ qua im lặng thì chốt kỳ lại không đếm lệch vừa thấy.
    /// </summary>
    private async Task LuuDoiChieuAsync()
    {
        try
        {
            await CurrentUnitOfWork!.SaveChangesAsync();
        }
        catch (Exception ex) when (LaTrungDuyNhat(ex))
        {
            // Có khoá đối chiếu rồi thì chỉ gặp khi ai đó ghi ngoài hai đường gọi. Giao dịch đã hỏng ⇒ không thử lại ở đây.
            throw new BusinessException(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa, innerException: ex)
                .WithData("khoa", ReportingLockKeys.TenKhongGian(ReportingLockKeys.KhongGianDoiChieu))
                .WithData("lyDo", "Một lượt đối chiếu KHÁC vừa ghi cùng dòng lệch — thử lại.");
        }
    }

    private static bool LaTrungDuyNhat(Exception ex)
    {
        for (var e = (Exception?)ex; e is not null; e = e.InnerException)
        {
            if (e is DbException db && ViPhamRangBuocDb.LaViPhamDuyNhat(db.SqlState))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gọi SAU khi lưu (chốt kỳ: sau khi qua `0014`), để không báo số dòng đóng của giao dịch đã lùi.</summary>
    private void GhiNhanDaDong(DateOnly from, DateOnly to, IReadOnlyDictionary<RepProjection, int> daDong)
    {
        foreach (var (projection, soDong) in daDong.Where(x => x.Value > 0))
        {
            Logger.LogInformation(
                "Đối chiếu {Projection} {From}..{To}: đóng {SoDong} dòng lệch đã khớp.",
                projection.MaChuoi(), from, to, soDong);

            _metrics.ReportingProjectionFailed.Add(
                soDong,
                new KeyValuePair<string, object?>(eCommerceMetricTags.Projection, projection.MaChuoi()),
                new KeyValuePair<string, object?>(eCommerceMetricTags.Reason, "resolved"));
        }
    }

    /// <summary>So nguồn với read-model của một ngày. Đọc, không ghi.</summary>
    private async Task<KetQuaSoNgay> SoMotNgayAsync(RepProjection projection, DateOnly ngay, IReadOnlyList<KyDaChot> kyChot)
    {
        // Chưa có bộ so thì ném: trả "không so được" sẽ cho một lượt đối chiếu `Succeeded` báo "0 lệch" giả (`rep-003` §3 R3).
        if (projection.LaRep003())
        {
            throw new BusinessException(ReportingErrorCodes.NguonKhongHopLe)
                .WithData("projection", projection.ToString())
                .WithData("lyDo", "Phép chiếu này chưa có bộ so nên chưa đối chiếu được.");
        }

        if (projection.LaDoanhThu())
        {
            var nguon = await _tongHop.TinhNgayNguonAsync(ngay, kyChot);

            var agg = await _agg.GetListAsync(x => x.BusinessDate == ngay);

            var factQ = await _fact.GetQueryableAsync();
            var soDongReadModel = await AsyncExecuter.CountAsync(factQ.Where(x => x.BusinessDate == ngay));

            var lech = SoDoiChieu.KiemNgay(
                projection,
                ngay,
                nguon.TongHop.Sum(x => x.DoanhThu),
                agg.Sum(x => x.Revenue),
                nguon.Dong.Count,
                soDongReadModel,
                nguon.TongHop.Sum(x => x.SoChungTu),
                agg.Sum(x => x.DocumentCount));

            return KetQuaSoNgay.DaSo(lech, RepMismatchKind.SoDong, RepMismatchKind.SoChungTu, RepMismatchKind.DoanhThu);
        }

        if (projection == RepProjection.TonKho && ngay == NgayHomNay())
        {
            // 📌 Ảnh tồn kho là trạng thái HIỆN TẠI ⇒ chỉ so được hôm nay (D-47 ⑦).
            var anhQ = await _anhTonKho.GetQueryableAsync();
            var soAnhReadModel = await AsyncExecuter.CountAsync(anhQ.Where(x => x.SnapshotDate == ngay));

            var tonQ = await _tonKho.GetQueryableAsync();
            var soAnhNguon = await AsyncExecuter.CountAsync(tonQ);

            // 🚨 Ảnh tồn kho là phép ĐẾM ⇒ truyền qua `anhTonKhoNguon/anhTonKhoReadModel` để phát đúng
            // `MismatchKind.AnhTonKho` (3, §5.2.5) và `Delta` = read-model − nguồn. Nhét vào `soDong*` thì
            // kind là `SoDong` (0) và `Expected/Actual` bị ghi 0 ⇒ loại 3 KHÔNG BAO GIỜ xuất hiện.
            var lech = SoDoiChieu.KiemNgay(
                projection, ngay, 0m, 0m, 0, 0, 0, 0, soAnhNguon, soAnhReadModel);

            return KetQuaSoNgay.DaSo(lech, RepMismatchKind.AnhTonKho);
        }

        return KetQuaSoNgay.KhongSoDuoc;
    }

    private async Task<(int SoLech, int SoMoi, int SoDong)> DoiChieuMotNgayAsync(
        RepProjection projection, DateOnly ngay, IReadOnlyList<KyDaChot> kyChot, Guid? runId)
    {
        var ketQua = await SoMotNgayAsync(projection, ngay, kyChot);

        if (ketQua.TrangThai == TrangThaiSo.KhongSoDuoc)
        {
            return (0, 0, 0);
        }

        var dangMo = await _lech.GetListAsync(x =>
            x.FactDate == ngay && x.Projection == projection && x.ResolvedAtUtc == null);

        var luc = _dongHo.Now.ToUniversalTime();
        var dongDuocDong = SoDoiChieu.ChonDongDong(ketQua, dangMo);

        foreach (var dong in dongDuocDong)
        {
            dong.DongDoDoiChieuKhop(luc);
            await _lech.UpdateAsync(dong);
        }

        var khoaDangMo = dangMo.Select(x => (x.MismatchKind, x.FactKey)).ToHashSet();
        var soMoi = 0;

        foreach (var l in ketQua.DongLech)
        {
            if (!khoaDangMo.Add((l.Kind, l.FactKey)))
            {
                // 📌 Đã có dòng lệch MỞ ⇒ KHÔNG tạo thêm (unique partial chống trùng) — không phải "mới".
                continue;
            }

            soMoi++;

            var dong = RepConsistencyCheck.GhiNhan(
                _guid.Create(), ngay, projection, l.Kind, l.FactKey, l.ExpectedValue, l.ActualValue, luc, runId);

            await _lech.InsertAsync(dong);

            _metrics.ReportingProjectionFailed.Add(
                1,
                new KeyValuePair<string, object?>(eCommerceMetricTags.Projection, projection.MaChuoi()),
                new KeyValuePair<string, object?>(eCommerceMetricTags.Reason, "mismatch"));
        }

        return (ketQua.DongLech.Count, soMoi, dongDuocDong.Count);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    // TIỆN ÍCH
    // ══════════════════════════════════════════════════════════════════════════════════════════════════

    private async Task<string> TinhHashKyAsync(DateOnly from, DateOnly to)
    {
        var aggQ = await _agg.GetQueryableAsync();
        var dong = await AsyncExecuter.ToListAsync(aggQ.Where(x => x.BusinessDate >= from && x.BusinessDate <= to));

        var dongKy = dong
            .Select(x => new DongKy(x.BusinessDate, x.Nguon, x.DocumentCount, x.LineCount, x.Quantity, x.Revenue))
            .ToList();

        var factQ = await _fact.GetQueryableAsync();
        var soFact = await AsyncExecuter.CountAsync(factQ.Where(x => x.BusinessDate >= from && x.BusinessDate <= to));

        return BamKyChot.Bam(dongKy, soFact);
    }

    /// <summary>
    /// Phép chiếu `REP-003` chỉ nhận rebuild khi công tắc bật (`REP-003-arch` §10) và đã có bộ ghi ô; thiếu một trong hai ⇒
    /// `0013`, để không xếp hàng một lượt không ai chạy được.
    /// </summary>
    private void KiemHoTroRebuildRep003(RepProjection projection)
    {
        if (!projection.LaRep003())
        {
            return;
        }

        var batCongTac = _tuyChon.Value.BaoCaoTonKhoKenh;

        if (batCongTac && LazyServiceProvider.LazyGetRequiredService<IEnumerable<IBoGhiO>>().Any(x => x.Projection == projection))
        {
            return;
        }

        throw new BusinessException(ReportingErrorCodes.KhongHoTroRebuild)
            .WithData("projection", projection.ToString())
            .WithData("lyDo", batCongTac
                ? "Phép chiếu này chưa có bộ ghi số."
                : "Công tắc Reporting:BaoCaoTonKhoKenh đang tắt.");
    }

    private async Task<RepRunLog?> TimTheoKhoaAsync(string key)
        => await _lanChay.FirstOrDefaultAsync(x => x.IdempotencyKey == key);

    private async Task<RepRunLog?> TimRebuildDangChayAsync(RepProjection projection, Guid? truLuot = null)
        => await _lanChay.FirstOrDefaultAsync(x =>
            x.JobName == RepRunLog.TenJob.Rebuild
            && x.Projection == projection
            && x.Id != truLuot
            && (x.Status == RepRunStatus.Queued || x.Status == RepRunStatus.Running));

    private BusinessException LuotRebuildKhac(RepProjection projection, Guid? runId, Exception? goc = null)
    {
        var loi = new BusinessException(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa, innerException: goc)
            .WithData("khoa", ReportingLockKeys.Rebuild(_tenant.Id, projection))
            .WithData("lyDo", "Một lượt rebuild KHÁC cùng phép chiếu đang chờ hoặc đang chạy.");

        return runId is { } id ? loi.WithData("runId", id) : loi;
    }

    private async Task<RepRunLog> LayLanChayAsync(Guid runId)
        => await _lanChay.FirstOrDefaultAsync(x => x.Id == runId)
           ?? throw new BusinessException(ReportingErrorCodes.LanChayKhongTonTai).WithData("runId", runId);

    private async Task ChanNeuGiaoKyDaChotAsync(DateOnly from, DateOnly to)
    {
        var q = await _kyChot.GetQueryableAsync();

        var trung = await AsyncExecuter.CountAsync(q.Where(x =>
            x.Status == RepPeriodStatus.DaChot && x.FromDate <= to && x.ToDate >= from));

        if (trung > 0)
        {
            throw new BusinessException(ReportingErrorCodes.KyDaChot)
                .WithData("tu", from)
                .WithData("den", to)
                .WithData("lyDo", "Khoảng ngày giao với một kỳ ĐÃ CHỐT — mở kỳ trước khi rebuild.");
        }
    }

    private void KiemHopLeKhoang(DateOnly from, DateOnly to) => KhoangChot.Kiem(from, to);

    private static string KiemLyDo(string? lyDo, int toiThieu)
    {
        var sach = lyDo?.Trim() ?? string.Empty;

        if (sach.Length < toiThieu)
        {
            throw new BusinessException(ReportingErrorCodes.ThieuLyDo)
                .WithData("doDai", sach.Length)
                .WithData("toiThieu", toiThieu);
        }

        return sach;
    }

    private DateOnly NgayHomNay() => NgayKinhDoanh.TuUtc(_dongHo.Now, _tuyChon.Value.GioLechUtc);

    private static LanChayDto ChuyenLanChay(RepRunLog x, bool alreadyRequested) => new()
    {
        Id = x.Id,
        JobName = x.JobName,
        Projection = x.Projection,
        Status = x.Status,
        FromDate = x.FromDate,
        ToDate = x.ToDate,
        WindowsTotal = x.WindowsTotal,
        WindowsDone = x.WindowsDone,
        CheckpointDate = x.CheckpointDate,
        RowsWritten = x.RowsWritten,
        Reason = x.Reason,
        RequestedBy = x.RequestedBy,
        StartedAtUtc = x.StartedAtUtc,
        FinishedAtUtc = x.FinishedAtUtc,
        HostName = x.HostName,
        LastErrorCode = x.LastErrorCode,
        AlreadyRequested = alreadyRequested
    };

    private static KyChotDto ChuyenKyChot(RepPeriodClose x, bool alreadyClosed) => new()
    {
        Id = x.Id,
        FromDate = x.FromDate,
        ToDate = x.ToDate,
        Status = x.Status,
        SnapshotHash = x.SnapshotHash,
        ClosedBy = x.ClosedBy,
        ClosedAtUtc = x.ClosedAtUtc,
        CloseReason = x.CloseReason,
        ReopenedBy = x.ReopenedBy,
        ReopenReason = x.ReopenReason,
        ReopenedAtUtc = x.ReopenedAtUtc,
        AlreadyClosed = alreadyClosed
    };

    private static LechSoDto ChuyenLechSo(RepConsistencyCheck x) => new()
    {
        Id = x.Id,
        FactDate = x.FactDate,
        Projection = x.Projection,
        MismatchKind = x.MismatchKind,
        FactKey = x.FactKey,
        ExpectedValue = x.ExpectedValue,
        ActualValue = x.ActualValue,
        Delta = x.Delta,
        AutoCorrected = x.AutoCorrected,
        DetectedAtUtc = x.DetectedAtUtc,
        ResolvedAtUtc = x.ResolvedAtUtc
    };
}
