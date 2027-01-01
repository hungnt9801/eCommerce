using System.Diagnostics;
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
    private const string LyDoCongTacTat = "Công tắc Reporting:BaoCaoTonKhoKenh đang tắt.";

    /// <summary>Số ngày tối đa của một lượt so chỉ đọc (`REP-003-arch` §6.4).</summary>
    private const int SoNgayDriftToiDa = 31;

    private readonly IRepository<RepRunLog, Guid> _lanChay;
    private readonly IRepository<RepPeriodClose, Guid> _kyChot;
    private readonly IRepository<RepConsistencyCheck, Guid> _lech;
    private readonly IReadOnlyRepository<RptAggDailySales, Guid> _agg;
    private readonly IRepository<RptFactSalesLine, Guid> _fact;
    private readonly DoiChieuBaoCaoService _doiChieu;
    private readonly IAbpDistributedLock _khoa;
    private readonly IClock _dongHo;
    private readonly ICurrentTenant _tenant;
    private readonly IGuidGenerator _guid;
    private readonly IOptions<ReportingOptions> _tuyChon;
    private readonly ICongKyChot _congKyChot;

    public ReportAdminAppService(
        IRepository<RepRunLog, Guid> lanChay,
        IRepository<RepPeriodClose, Guid> kyChot,
        IRepository<RepConsistencyCheck, Guid> lech,
        IReadOnlyRepository<RptAggDailySales, Guid> agg,
        IRepository<RptFactSalesLine, Guid> fact,
        DoiChieuBaoCaoService doiChieu,
        IAbpDistributedLock khoa,
        IClock dongHo,
        ICurrentTenant tenant,
        IGuidGenerator guid,
        IOptions<ReportingOptions> tuyChon,
        ICongKyChot congKyChot)
    {
        _lanChay = lanChay;
        _kyChot = kyChot;
        _lech = lech;
        _agg = agg;
        _fact = fact;
        _doiChieu = doiChieu;
        _khoa = khoa;
        _dongHo = dongHo;
        _tenant = tenant;
        _guid = guid;
        _tuyChon = tuyChon;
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

        if (input.Projection is RepProjection.HieuSuatKenh)
        {
            KhoangChot.KiemKhongSauHomNay(input.ToDate, NgayHomNay());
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
        catch (Exception ex) when (DoiChieuBaoCaoService.LaTrungDuyNhat(ex))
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
        catch (Exception ex) when (DoiChieuBaoCaoService.LaTrungDuyNhat(ex))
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

        // So số liệu TRƯỚC khoá, dưới khoá chỉ xác nhận số đã so còn nguyên (`REP-003-arch` §5.7.4, `D-755`): lượt so dài hơn một
        // phút, lượt ghi báo cáo không chờ được lâu vậy.
        var so = await NenSoTruocAsync(input.FromDate, input.ToDate)
            ? await _doiChieu.SoTruocKhoaAsync(input.FromDate, input.ToDate)
            : null;

        // 🔒 Chờ mọi lượt ghi `Rpt*` đang mở commit, rồi chặn lượt ghi mới tới khi kỳ này commit. Phải đứng trước mọi phép kiểm
        // kỳ và phép xác nhận: băm xong mà số còn đổi thì `SnapshotHash` sai (`D-572` (3)).
        await _congKyChot.GiuDeChotAsync();
        var giuTu = Stopwatch.GetTimestamp();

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

        // Bước kiểm trước khoá bảo chưa chốt được nên chưa so gì, mà giờ mọi phép kiểm đều qua. Chưa so KHÔNG phải là không lệch.
        if (so is null)
        {
            throw DoiChieuBaoCaoService.KhongChotDuoc("Điều kiện chốt vừa đổi trong lúc chờ khoá, số liệu chưa được đối chiếu — chốt lại.");
        }

        // Chờ lượt đối chiếu đang mở commit: khoá Redis của nó nhả trước commit nên không chặn được lượt này chèn trùng dòng lệch.
        await _congKyChot.GiuDeDoiChieuAsync();
        var docDauVan = await _doiChieu.KiemConNguyenAsync(so);

        if (ky is null)
        {
            ky = new RepPeriodClose(_guid.Create(), input.FromDate, input.ToDate, lyDo, key);
            await _kyChot.InsertAsync(ky);
        }

        var daDong = await _doiChieu.GhiKetQuaAsync(so);

        // Câu đếm bên dưới đọc từ DB: chưa lưu thì lệch vừa thấy không được đếm và kỳ vẫn chốt (`D-695`).
        await _doiChieu.LuuDoiChieuAsync();

        var moQ = await _lech.GetQueryableAsync();
        moQ = moQ.Where(x => x.ResolvedAtUtc == null && x.FactDate >= input.FromDate && x.FactDate <= input.ToDate);

        // Công tắc `REP-003` tắt ⇒ chốt kỳ trở lại như trước: chỉ đếm hai phép chiếu có trước (`REP-003-arch` §5.1 R10).
        if (!_tuyChon.Value.BaoCaoTonKhoKenh)
        {
            moQ = moQ.Where(x => x.Projection == RepProjection.BanHang || x.Projection == RepProjection.TonKho);
        }

        // Lượt này còn thấy lệch thì cũng không chốt, dù DB hết dòng mở: lượt đối chiếu khác, so trước lúc nguồn đổi, có thể vừa
        // đóng đúng dòng mà lượt này thấy còn lệch.
        var soDongMo = await AsyncExecuter.CountAsync(moQ);
        KhoangChot.KiemConLechChuaXuLy(soDongMo > 0 ? soDongMo : so.TongSoLech);
        _doiChieu.GhiNhanDaDong(input.FromDate, input.ToDate, daDong);

        var hash = await TinhHashKyAsync(input.FromDate, input.ToDate);
        var by = CurrentUser.Id;
        var luc = _dongHo.Now.ToUniversalTime();

        ky.BatDauChot(by, lyDo);
        ky.Chot(hash, by, luc);
        await _kyChot.UpdateAsync(ky);

        LogChotKyXongSauCommit(giuTu, so, docDauVan);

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

        // Công tắc tắt thì rebuild `REP-003` bị chặn, nên dòng lệch mở lúc này không gỡ được (`D-741`).
        if (input.Projection is { } rep003 && rep003.LaRep003() && !_tuyChon.Value.BaoCaoTonKhoKenh)
        {
            throw new BusinessException(ReportingErrorCodes.KhongHoTroRebuild)
                .WithData("projection", rep003.ToString())
                .WithData("lyDo", LyDoCongTacTat);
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

        var doiChieu = await _doiChieu.DoiChieuKhoangAsync(
            input.FromDate, input.ToDate, input.Projection, ghiRunLog: true, requestedBy: CurrentUser.Id);

        await _doiChieu.LuuDoiChieuAsync();
        _doiChieu.GhiNhanDaDong(input.FromDate, input.ToDate, doiChieu.DaDong);

        return doiChieu.KetQua;
    }

    /// <inheritdoc />
    [Authorize(eCommerceConsts.Permissions.Reports.DriftInspect)]
    public async Task<DriftReportDto> GetDriftAsync(GetDriftInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (input.TuNgay is not { } tu || input.DenNgay is not { } den)
        {
            throw new BusinessException(ReportingErrorCodes.KhoangKhongHopLe)
                .WithData("lyDo", "Phải có cả tuNgay và denNgay.");
        }

        KiemHopLeKhoang(tu, den);

        var soNgay = den.DayNumber - tu.DayNumber + 1;

        if (soNgay > SoNgayDriftToiDa)
        {
            throw new BusinessException(ReportingErrorCodes.KhoangQuaDai)
                .WithData("tu", tu)
                .WithData("den", den)
                .WithData("soNgay", soNgay)
                .WithData("toiDa", SoNgayDriftToiDa);
        }

        KhoangChot.KiemKhongSauHomNay(den, NgayHomNay());

        if (input.Projection is { } yeuCau && !Enum.IsDefined(yeuCau))
        {
            throw new BusinessException(ReportingErrorCodes.NguonKhongHopLe).WithData("projection", yeuCau);
        }

        // Cùng luật với đối chiếu chỉ định phép chiếu khi công tắc tắt (`D-741`).
        if (input.Projection is { } rep003 && rep003.LaRep003() && !_tuyChon.Value.BaoCaoTonKhoKenh)
        {
            throw new BusinessException(ReportingErrorCodes.KhongHoTroRebuild)
                .WithData("projection", rep003.ToString())
                .WithData("lyDo", LyDoCongTacTat);
        }

        var ketQua = new DriftReportDto { TuNgay = tu, DenNgay = den };

        foreach (var projection in _doiChieu.DanhSachCanSo(input.Projection))
        {
            // Khoá của làn ghi phép chiếu này: so lúc làn đang ghi dở chỉ ra lệch giả.
            var tenKhoa = ReportingLockKeys.CuaLuot(RepRunLog.TenJob.Aggregate, _tenant.Id, projection);

            await using var giuKhoa = await _khoa.TryAcquireAsync(tenKhoa, TimeSpan.FromSeconds(2));

            if (giuKhoa is null)
            {
                throw new BusinessException(eCommerceConsts.ErrorCodes.KhongGianhDuocKhoa).WithData("khoa", tenKhoa);
            }

            foreach (var (ngay, so) in await _doiChieu.SoKhongGhiAsync(projection, tu, den))
            {
                GomDrift(ketQua, projection, ngay, so);
            }
        }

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
    // TIỆN ÍCH
    // ══════════════════════════════════════════════════════════════════════════════════════════════════

    /// <summary>Đổ kết quả so của một (phép chiếu, ngày) vào báo cáo, cắt theo cùng trần với dòng lệch được ghi.</summary>
    private static void GomDrift(DriftReportDto ketQua, RepProjection projection, DateOnly ngay, KetQuaSoNgay so)
    {
        if (so.TrangThai == TrangThaiSo.KhongSoDuoc)
        {
            ketQua.NgayKhongSoDuoc.Add(new DriftNgayDto { FactDate = ngay, Projection = projection });
            return;
        }

        ketQua.SoNgayDaSo++;
        ketQua.SoDongLech += so.DongLech.Count;

        foreach (var nhom in so.DongLech.GroupBy(x => x.Kind))
        {
            ketQua.BiCatTran |= nhom.Count() > DoiChieuBaoCaoService.TranDongLechMoi;
            ketQua.Items.AddRange(nhom.Take(DoiChieuBaoCaoService.TranDongLechMoi).Select(x => new DriftDongDto
            {
                FactDate = ngay,
                Projection = projection,
                MismatchKind = x.Kind,
                FactKey = x.FactKey,
                ExpectedValue = x.ExpectedValue,
                ActualValue = x.ActualValue,
                Delta = x.Delta
            }));
        }
    }

    /// <summary>
    /// Kiểm rẻ trước khoá, CHỈ để quyết định có so trước khoá: không ném, không trả kết quả. Mã lỗi và `AlreadyClosed` do phép
    /// kiểm dưới khoá quyết định. Đọc kỳ bằng record: entity đã nằm trong change tracker thì câu đọc sau khoá trả lại bản cũ.
    /// </summary>
    private async Task<bool> NenSoTruocAsync(DateOnly from, DateOnly to)
    {
        if (!_tuyChon.Value.DonHangTheoMocGiao || to >= NgayHomNay())
        {
            return false;
        }

        var daChot = await _congKyChot.DocKyDaChotAsync();

        return !daChot.Any(x => x.Tu <= to && x.Den >= from);
    }

    /// <summary>
    /// NFR-013: `DurationMs` là thời gian giữ khoá kỳ chốt độc quyền, gồm cả commit, nên ghi sau khi giao dịch xong. Trong các
    /// trường còn lại chỉ `LockedFingerprintMs` nằm trong khoảng đó; lượt so, kể cả bốn phần của bộ so `TonKhoNgay`, nằm trước
    /// khoá.
    /// </summary>
    private void LogChotKyXongSauCommit(long giuTu, KetQuaSoTruoc so, TimeSpan docDauVan)
        => CurrentUnitOfWork!.OnCompleted(() =>
        {
            Logger.LogInformation(
                "Chốt kỳ xong {FromDate}..{ToDate}: CompareStartedAtUtc {CompareStartedAtUtc:O}, PreLockCompareMs {PreLockCompareMs}, "
                + "CompareRounds {CompareRounds}, RecomparedDays {RecomparedDays}, LockedFingerprintMs {LockedFingerprintMs}, "
                + "BalanceRescanned {BalanceRescanned}, "
                + "DurationMs {DurationMs}, BalanceMs {BalanceMs}, MovementMs {MovementMs}, CostMs {CostMs}, ReadModelMs {ReadModelMs}.",
                so.PhamVi.Tu, so.PhamVi.Den,
                so.BatDauUtc,
                (long)so.ThoiGianSo.TotalMilliseconds,
                so.SoVong,
                so.SoNgaySoLai,
                (long)docDauVan.TotalMilliseconds,
                so.DocLaiSoDu,
                (long)Stopwatch.GetElapsedTime(giuTu).TotalMilliseconds,
                (long)so.ThoiGianSoTon.SoDu.TotalMilliseconds,
                (long)so.ThoiGianSoTon.PhatSinh.TotalMilliseconds,
                (long)so.ThoiGianSoTon.GiaVon.TotalMilliseconds,
                (long)so.ThoiGianSoTon.ReadModel.TotalMilliseconds);

            return Task.CompletedTask;
        });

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
            .WithData("lyDo", batCongTac ? "Phép chiếu này chưa có bộ ghi số." : LyDoCongTacTat);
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
