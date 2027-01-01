using System.Data;
using System.Linq.Expressions;
using eCommerce.Inventory.Reporting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Content;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;

namespace eCommerce.Reporting.Inventory;

/// <summary>
/// Đường đọc tồn kho luân chuyển (`REP-003` §6, `REP-003-arch` §6.4). CHỈ đọc read-model của Reporting (BR-001), không ghi.
/// Mọi câu đọc chiếu thẳng ra DTO nên không theo dõi entity (`D-754`).
/// Mã, tên kho không có trong read-model: lấy qua cổng đọc <see cref="IWarehouseNameLookup"/> của Inventory (`D-767`).
///
/// `[Authorize]` đặt ở đây chứ không chỉ ở controller: ABP tự sinh thêm route cho mọi app service.
/// </summary>
[Authorize(eCommerceConsts.Permissions.Reports.Default)]
// Tên giao diện xuất tệp không khớp tên lớp nên quy ước của ABP không tự đăng ký nó.
[ExposeServices(typeof(IInventoryTurnoverReportAppService), typeof(IInventoryTurnoverExportAppService), IncludeSelf = true)]
public class InventoryTurnoverReportAppService
    : ApplicationService, IInventoryTurnoverReportAppService, IInventoryTurnoverExportAppService
{
    private readonly IReadOnlyRepository<RptInventoryTurnover, Guid> _vongQuay;
    private readonly IReadOnlyRepository<RptInventoryDailySnapshot, Guid> _anhNgay;
    private readonly IReadOnlyRepository<RptFactSalesLine, Guid> _fact;
    private readonly IReadOnlyRepository<RptAggDailySales, Guid> _tongHopNgay;
    private readonly IReadOnlyRepository<RepConsistencyCheck, Guid> _lech;
    private readonly IReadOnlyRepository<RepRunLog, Guid> _lanChay;
    private readonly ICongKyChot _congKyChot;
    private readonly IOptions<ReportingOptions> _tuyChon;
    private readonly IWarehouseNameLookup _tenKho;

    public InventoryTurnoverReportAppService(
        IReadOnlyRepository<RptInventoryTurnover, Guid> vongQuay,
        IReadOnlyRepository<RptInventoryDailySnapshot, Guid> anhNgay,
        IReadOnlyRepository<RptFactSalesLine, Guid> fact,
        IReadOnlyRepository<RptAggDailySales, Guid> tongHopNgay,
        IReadOnlyRepository<RepConsistencyCheck, Guid> lech,
        IReadOnlyRepository<RepRunLog, Guid> lanChay,
        ICongKyChot congKyChot,
        IOptions<ReportingOptions> tuyChon,
        IWarehouseNameLookup tenKho)
    {
        _tenKho = tenKho;
        _vongQuay = vongQuay;
        _anhNgay = anhNgay;
        _fact = fact;
        _tongHopNgay = tongHopNgay;
        _lech = lech;
        _lanChay = lanChay;
        _congKyChot = congKyChot;
        _tuyChon = tuyChon;
    }

    private DateOnly HomNay => NgayKinhDoanh.TuUtc(Clock.Now.ToUniversalTime(), _tuyChon.Value.GioLechUtc);

    /// <inheritdoc />
    [Authorize(eCommerceConsts.Permissions.Reports.InventoryTurnover)]
    public async Task<InventoryTurnoverPageDto> GetTurnoverAsync(GetInventoryTurnoverInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var ky = XacDinhKy(input.LoaiKy, input.Ngay);

        return await DocChungAnhAsync(() => DocVongQuayAsync(new InventoryTurnoverPageDto(), ky, input, ChieuSoLuong));
    }

    /// <inheritdoc />
    [Authorize(eCommerceConsts.Permissions.Reports.InventoryTurnover)]
    [Authorize(eCommerceConsts.Permissions.Reports.GrossMargin)]
    public async Task<InventoryTurnoverCostPageDto> GetTurnoverCostAsync(GetInventoryTurnoverInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var ky = XacDinhKy(input.LoaiKy, input.Ngay);

        return await DocChungAnhAsync(() => DocVongQuayAsync(new InventoryTurnoverCostPageDto(), ky, input, ChieuCoGiaVon));
    }

    /// <inheritdoc />
    [Authorize(eCommerceConsts.Permissions.Reports.InventoryTurnover)]
    public async Task<InventoryDailySnapshotPageDto> GetDailySnapshotsAsync(GetInventoryDailyInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var homNay = HomNay;

        // Kiểm trước vì `XacDinh` kẹp ngày tương lai về hôm nay.
        if (input.TuNgay > homNay || input.DenNgay > homNay)
        {
            throw KhoangSai("Không có số của ngày tương lai.");
        }

        var khoang = KhoangTongHop.XacDinh(null, input.TuNgay, input.DenNgay, homNay);
        var sku = input.Sku?.Trim();

        // Không cho quét cả bảng ngày (`REP-003-arch` §6.4).
        if (string.IsNullOrEmpty(sku) && khoang.Tu != khoang.Den)
        {
            throw KhoangSai("Chọn một SKU, hoặc đúng một ngày.");
        }

        return await DocChungAnhAsync(async () =>
        {
            var trang = new InventoryDailySnapshotPageDto { TuNgay = khoang.Tu, DenNgay = khoang.Den };
            trang.LatestRunStatus = await TrangThaiGanNhatAsync(RepProjection.TonKhoNgay);

            var q = (await _anhNgay.GetQueryableAsync()).Where(x => x.BusinessDate >= khoang.Tu && x.BusinessDate <= khoang.Den);

            if (!string.IsNullOrEmpty(sku))
            {
                q = q.Where(x => x.Sku == sku);
            }

            if (input.WarehouseId is { } kho)
            {
                q = q.Where(x => x.WarehouseId == kho);
            }

            trang.TotalCount = await AsyncExecuter.CountAsync(q);
            trang.Items = await AsyncExecuter.ToListAsync(q
                .OrderBy(x => x.BusinessDate).ThenBy(x => x.Sku).ThenBy(x => x.WarehouseId)
                .Skip(input.SkipCount).Take(input.MaxResultCount)
                .Select(x => new InventoryDailySnapshotDto
                {
                    BusinessDate = x.BusinessDate,
                    WarehouseId = x.WarehouseId,
                    Sku = x.Sku,
                    OpeningQty = x.OpeningQty,
                    ReceiptQty = x.ReceiptQty,
                    SaleQty = x.SaleQty,
                    ReturnQty = x.ReturnQty,
                    AdjustmentDelta = x.AdjustmentDelta,
                    TransferInQty = x.TransferInQty,
                    TransferOutQty = x.TransferOutQty,
                    ClosingOnHand = x.ClosingOnHand,
                    ClosingReserved = x.ClosingReserved,
                    ClosingAvailable = x.ClosingAvailable,
                    LastAggregatedAtUtc = x.LastAggregatedAtUtc
                }));

            var kyChot = await _congKyChot.DocKyDaChotAsync();
            await GanCoChungAsync(trang, khoang.Tu, khoang.Den, kyChot,
                x => x.Projection == RepProjection.TonKhoNgay && x.FactDate >= khoang.Tu && x.FactDate <= khoang.Den);
            trang.ReadModelBeforeChannelReport = await CoNgayChotKhongCoAnhAsync(khoang, kyChot, q);

            return trang;
        });
    }

    /// <inheritdoc />
    [Authorize(eCommerceConsts.Permissions.Reports.InventoryTurnover)]
    public async Task<SlowMovingStockPageDto> GetSlowMovingAsync(GetSlowMovingInput input)
        => await DocHangChamAsync<SlowMovingStockPageDto, InventoryTurnoverDto>(
            input,
            q => q.OrderByDescending(x => x.DaysOfInventory == null),
            ChieuSoLuong);

    /// <inheritdoc />
    [Authorize(eCommerceConsts.Permissions.Reports.InventoryTurnover)]
    [Authorize(eCommerceConsts.Permissions.Reports.GrossMargin)]
    public async Task<SlowMovingStockCostPageDto> GetSlowMovingCostAsync(GetSlowMovingInput input)
        => await DocHangChamAsync<SlowMovingStockCostPageDto, InventoryTurnoverCostDto>(
            input,
            // Thiếu giá vốn thì không xếp được theo tiền nên xuống cuối (`D-757` (2)).
            q => q.OrderBy(x => x.ClosingValueAmount == null).ThenByDescending(x => x.ClosingValueAmount)
                .ThenByDescending(x => x.DaysOfInventory == null),
            ChieuCoGiaVon);

    /// <inheritdoc />
    [Authorize(eCommerceConsts.Permissions.Reports.InventoryTurnover)]
    public async Task<InventoryAgingDto> GetAgingAsync(GetInventoryAgingInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var homNay = HomNay;

        if (input.Ngay > homNay)
        {
            throw KhoangSai("Không có số của ngày tương lai.");
        }

        var ngayXem = input.Ngay ?? homNay.AddDays(-1);
        var sku = input.Sku?.Trim();

        return await DocChungAnhAsync(async () =>
        {
            var ketQua = new InventoryAgingDto { TuNgay = ngayXem, DenNgay = ngayXem };
            ketQua.LatestRunStatus = await TrangThaiGanNhatAsync(RepProjection.TonKhoNgay);

            if (ngayXem == homNay)
            {
                ketQua.PeriodNotEnded = true;
                return ketQua;
            }

            var anh = await _anhNgay.GetQueryableAsync();

            // Kiểm ngày xem trước: đứng trước ảnh đầu tiên mà đi tìm chuỗi ngày thì `TuNgay` vượt quá ngày xem.
            var coAnh = await AsyncExecuter.AnyAsync(anh.Where(x => x.BusinessDate == ngayXem));

            if (coAnh)
            {
                ketQua.TuNgay = await NgayDauLichSuAsync(anh, ngayXem);
            }
            else
            {
                ketQua.ReadModelBeforeChannelReport =
                    LuatKyChot.TimKy(await _congKyChot.DocKyDaChotAsync(), ngayXem) is not null;
            }

            var tuNgay = ketQua.TuNgay;
            ketQua.HasOpenMismatch = await AsyncExecuter.AnyAsync((await _lech.GetQueryableAsync())
                .Where(x => x.ResolvedAtUtc == null && x.Projection == RepProjection.TonKhoNgay
                    && x.FactDate >= tuNgay && x.FactDate <= ngayXem));

            if (coAnh)
            {
                ketQua.Total = await TongTuoiTonAsync(anh, tuNgay, ngayXem, input.WarehouseId, sku);
            }

            return ketQua;
        });
    }

    // ── Kho ──────────────────────────────────────────────────────────────────────────────────────────

    /// <inheritdoc />
    [Authorize(eCommerceConsts.Permissions.Reports.InventoryTurnover)]
    public async Task<IReadOnlyList<InventoryReportWarehouseDto>> GetWarehousesAsync()
        => (await _tenKho.GetAllAsync())
            .Select(x => new InventoryReportWarehouseDto { Id = x.Id, Code = x.Code, Name = x.Name })
            .ToList();

    /// <summary>Kho của các dòng cộng kho đang lọc (dòng bộ lọc có cả khi tệp không có dòng nào), tra theo lô 1000.</summary>
    private async Task<IReadOnlyDictionary<Guid, WarehouseNameDto>> TraTenKhoAsync(IEnumerable<Guid> cuaDong, Guid? khoLoc)
    {
        var ids = cuaDong.ToHashSet();

        if (khoLoc is { } kho)
        {
            ids.Add(kho);
        }

        var bang = new Dictionary<Guid, WarehouseNameDto>();

        foreach (var lo in ids.Chunk(1000))
        {
            foreach (var x in await _tenKho.GetByIdsAsync(lo))
            {
                bang[x.Id] = x;
            }
        }

        return bang;
    }

    // ── Xuất tệp ─────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Mọi dòng của kỳ theo bộ lọc, đọc trên một ảnh dữ liệu (`REP-003` §12). Không có `Reports.GrossMargin` thì số giá vốn
    /// không được đưa vào tệp.
    /// </summary>
    [Authorize(eCommerceConsts.Permissions.Reports.InventoryTurnover)]
    [Authorize(eCommerceConsts.Permissions.Reports.Export)]
    public async Task<IRemoteStreamContent> ExportAsync(ExportInventoryTurnoverInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var ky = XacDinhKy(input.LoaiKy, input.Ngay);
        var coGiaVon = await AuthorizationService.IsGrantedAsync(eCommerceConsts.Permissions.Reports.GrossMargin);

        var noiDung = await DocChungAnhAsync(async () =>
        {
            var trang = new InventoryTurnoverPageDto { TuNgay = ky.Tu, DenNgay = ky.Den };
            var dong = new List<(InventoryTurnoverDto So, Guid RunId)>();

            if (ky.Den >= HomNay)
            {
                trang.PeriodNotEnded = true;
                return TepTonKho.Dung(
                    trang, input, dong, coGiaVon, await TraTenKhoAsync([], input.WarehouseId), kyCoSo: false);
            }

            var cuaKy = await CuaKyAsync(ky);
            var o = await AsyncExecuter.ToListAsync(Loc(cuaKy, input.Sku, input.WarehouseId, input.MovementClass)
                .OrderBy(x => x.Sku).ThenBy(x => x.WarehouseId));

            // Chiếu trong bộ nhớ bằng đúng phép chiếu của bảng trên màn; giữ lại `RunId` mà DTO không mang.
            var so = coGiaVon
                ? ChieuCoGiaVon(o.AsQueryable()).ToList<InventoryTurnoverDto>()
                : ChieuSoLuong(o.AsQueryable()).ToList();

            await DemDongTrongKhoAsync(so, ky);
            await GanCoKyAsync(trang, ky, cuaKy);
            dong.AddRange(so.Select((x, i) => (x, o[i].RunId)));

            var tenKho = await TraTenKhoAsync(so.Select(x => x.WarehouseId), input.WarehouseId);

            // Bộ lọc làm rỗng khác với kỳ chưa có dòng nào: hai câu khác nhau trong tệp (`REP-003` §6.1).
            var kyCoSo = o.Count > 0 || await AsyncExecuter.AnyAsync(cuaKy);

            return TepTonKho.Dung(trang, input, dong, coGiaVon, tenKho, kyCoSo);
        });

        return new RemoteStreamContent(
            XlsxDonGian.Ghi("Ton kho luan chuyen", noiDung),
            $"ton-kho-luan-chuyen_{ky.Tu:yyyyMMdd}_{ky.Den:yyyyMMdd}.xlsx",
            ReportingConsts.XlsxContentType);
    }

    // ── Tuổi tồn ─────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Ngày đầu của chuỗi ngày liền nhau mà tenant có ảnh, lùi từ <paramref name="ngayXem"/> (ngày này phải có ảnh). Không theo
    /// bộ lọc (`D-762` (4), `REP-003-Q36`).
    /// </summary>
    private async Task<DateOnly> NgayDauLichSuAsync(IQueryable<RptInventoryDailySnapshot> anh, DateOnly ngayXem)
    {
        // Xếp đủ cột của UNIQUE, kể cả `TenantId`: bỏ đi hoặc dùng `Min` thì khi `TenantId` trống PostgreSQL quét cả bảng.
        var mau = await AsyncExecuter.FirstAsync(anh
            .OrderBy(x => x.TenantId).ThenBy(x => x.BusinessDate).ThenBy(x => x.WarehouseId).ThenBy(x => x.Sku)
            .Select(x => new { x.BusinessDate, x.WarehouseId, x.Sku }));

        var ngayCuaMau = (await AsyncExecuter.ToListAsync(anh
                .Where(x => x.WarehouseId == mau.WarehouseId && x.Sku == mau.Sku && x.BusinessDate <= ngayXem)
                .Select(x => x.BusinessDate)))
            .ToHashSet();

        for (var ngay = ngayXem.AddDays(-1); ngay > mau.BusinessDate; ngay = ngay.AddDays(-1))
        {
            // Cặp mẫu thiếu chưa chắc tenant thiếu: bút toán ghi lùi để trống dòng ở ngày đã ghi rồi chốt.
            if (!ngayCuaMau.Contains(ngay) && !await AsyncExecuter.AnyAsync(anh.Where(x => x.BusinessDate == ngay)))
            {
                return ngay.AddDays(1);
            }
        }

        return mau.BusinessDate;
    }

    /// <summary>
    /// Hai câu đọc, bộ nhớ giữ một dòng mỗi (kho, SKU), không nạp dòng từng ngày (`D-762` (6), `D-763` (1)). Số câu đọc không
    /// phụ thuộc số cặp: đọc theo lô thì mỗi lô quét lại cả bảng khi `TenantId` trống. Trống khi bộ lọc không khớp dòng nào
    /// của ngày xem. Không đặt trần số ngày lịch sử: cắt ở trần là đổi công thức.
    /// </summary>
    private async Task<InventoryAgingTotalDto?> TongTuoiTonAsync(
        IQueryable<RptInventoryDailySnapshot> anh, DateOnly tuNgay, DateOnly ngayXem, Guid? warehouseId, string? sku)
    {
        var cuaNgay = anh.Where(x => x.BusinessDate == ngayXem);
        // Dòng không có nhập chỉ cộng `0`, bỏ ngay ở DB.
        var coNhap = anh.Where(x => x.ReceiptQty > 0 || x.TransferInQty > 0 || x.ReturnQty > 0);

        if (warehouseId is { } khoLoc)
        {
            cuaNgay = cuaNgay.Where(x => x.WarehouseId == khoLoc);
            coNhap = coNhap.Where(x => x.WarehouseId == khoLoc);
        }

        if (!string.IsNullOrEmpty(sku))
        {
            cuaNgay = cuaNgay.Where(x => x.Sku == sku);
        }

        var ton = await AsyncExecuter.ToListAsync(cuaNgay.Select(x => new { x.WarehouseId, x.Sku, x.ClosingOnHand }));

        if (ton.Count == 0)
        {
            return null;
        }

        if (!string.IsNullOrEmpty(sku))
        {
            // Lọc theo cả kho để đi index `(TenantId, WarehouseId, Sku, BusinessDate)`.
            var cacKho = ton.Select(x => x.WarehouseId).ToList();
            coNhap = coNhap.Where(x => cacKho.Contains(x.WarehouseId) && x.Sku == sku);
        }

        var moc = TinhTuoiTon.Moc(ngayXem);
        var (tu30, tu60, tu90, tu180) = (moc.Tu30, moc.Tu60, moc.Tu90, moc.Tu180);

        var nhapTheoCap = (await AsyncExecuter.ToListAsync(coNhap
                .Where(x => x.BusinessDate >= tuNgay && x.BusinessDate <= ngayXem)
                .GroupBy(x => new { x.WarehouseId, x.Sku })
                .Select(g => new
                {
                    g.Key.WarehouseId,
                    g.Key.Sku,
                    Nhom1 = g.Sum(x => x.BusinessDate >= tu30 ? x.ReceiptQty + x.TransferInQty + x.ReturnQty : 0m),
                    Nhom2 = g.Sum(x => x.BusinessDate >= tu60 && x.BusinessDate < tu30
                        ? x.ReceiptQty + x.TransferInQty + x.ReturnQty : 0m),
                    Nhom3 = g.Sum(x => x.BusinessDate >= tu90 && x.BusinessDate < tu60
                        ? x.ReceiptQty + x.TransferInQty + x.ReturnQty : 0m),
                    Nhom4 = g.Sum(x => x.BusinessDate >= tu180 && x.BusinessDate < tu90
                        ? x.ReceiptQty + x.TransferInQty + x.ReturnQty : 0m),
                    Nhom5 = g.Sum(x => x.BusinessDate < tu180 ? x.ReceiptQty + x.TransferInQty + x.ReturnQty : 0m)
                })))
            .ToDictionary(x => (x.WarehouseId, x.Sku), x => new NhapTheoTuoi(x.Nhom1, x.Nhom2, x.Nhom3, x.Nhom4, x.Nhom5));

        // Chia nhóm theo từng (kho, SKU) rồi mới cộng: cộng trước thì lần nhập của cặp này che tuổi của cặp khác.
        var tuoi = ton.Aggregate(default(TuoiTon), (cong, x) =>
            cong.Cong(TinhTuoiTon.Tinh(x.ClosingOnHand, nhapTheoCap.GetValueOrDefault((x.WarehouseId, x.Sku)))));

        return new InventoryAgingTotalDto
        {
            ClosingOnHand = tuoi.TonCuoi,
            Age0To30Qty = tuoi.Tu0Den30,
            Age31To60Qty = tuoi.Tu31Den60,
            Age61To90Qty = tuoi.Tu61Den90,
            Age91To180Qty = tuoi.Tu91Den180,
            AgeOver180Qty = tuoi.Tren180,
            UnknownAgeQty = tuoi.KhongRo
        };
    }

    // ── Hàng chậm ────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Hai route hàng chậm cùng tập dòng; chỉ khác khoá xếp đầu và phép chiếu.</summary>
    private async Task<TPage> DocHangChamAsync<TPage, TDto>(
        GetSlowMovingInput input,
        Func<IQueryable<RptInventoryTurnover>, IOrderedQueryable<RptInventoryTurnover>> xepDau,
        Func<IQueryable<RptInventoryTurnover>, IQueryable<TDto>> chieu)
        where TPage : SlowMovingPageDto<TDto>, new()
        where TDto : InventoryTurnoverDto
    {
        ArgumentNullException.ThrowIfNull(input);

        var ky = XacDinhKy(input.LoaiKy, input.Ngay);

        return await DocChungAnhAsync(async () =>
        {
            var trang = new TPage { TuNgay = ky.Tu, DenNgay = ky.Den };
            trang.LatestRunStatus = await TrangThaiGanNhatAsync(RepProjection.VongQuay);

            if (ky.Den >= HomNay)
            {
                trang.PeriodNotEnded = true;
                return trang;
            }

            var cuaKy = await CuaKyAsync(ky);
            var q = input.WarehouseId is { } kho ? cuaKy.Where(x => x.WarehouseId == kho) : cuaKy;

            trang.UnclassifiedSkuCount = await AsyncExecuter.CountAsync(q
                .Where(x => x.MovementClass == MovementClass.Unclassified && x.ClosingQty > 0)
                .Select(x => x.Sku).Distinct());

            var cham = q.Where(x => x.MovementClass == MovementClass.Slow || x.MovementClass == MovementClass.Dead);
            trang.TotalCount = await AsyncExecuter.CountAsync(cham);

            // Ngày tồn trống ở đây là còn tồn mà cả kỳ không bán, tức chậm nhất nên đứng đầu (`D-757` (1)).
            var xep = xepDau(cham)
                .ThenByDescending(x => x.DaysOfInventory)
                .ThenByDescending(x => x.ClosingQty)
                .ThenBy(x => x.Sku).ThenBy(x => x.WarehouseId);

            trang.Items = await AsyncExecuter.ToListAsync(chieu(xep.Skip(input.SkipCount).Take(input.MaxResultCount)));

            await DemDongTrongKhoAsync(trang.Items, ky);
            await GanCoKyAsync(trang, ky, cuaKy);

            return trang;
        });
    }

    // ── Phép chiếu ra DTO ────────────────────────────────────────────────────────────────────────────

    private static IQueryable<InventoryTurnoverDto> ChieuSoLuong(IQueryable<RptInventoryTurnover> q)
        => q.Select(x => new InventoryTurnoverDto
        {
            PeriodStart = x.PeriodStart,
            PeriodEnd = x.PeriodEnd,
            WarehouseId = x.WarehouseId,
            Sku = x.Sku,
            OpeningQty = x.OpeningQty,
            ClosingQty = x.ClosingQty,
            AverageQty = x.AverageQty,
            TurnoverRatio = x.TurnoverRatio,
            DaysOfInventory = x.DaysOfInventory,
            MovementClass = x.MovementClass,
            CoveredDays = x.CoveredDays,
            CostMissing = x.CostMissing
        });

    /// <summary>Số tiền chép nguyên từ read-model: trống giữ trống, không làm tròn lại (`D-566` (3)).</summary>
    private static IQueryable<InventoryTurnoverCostDto> ChieuCoGiaVon(IQueryable<RptInventoryTurnover> q)
        => q.Select(x => new InventoryTurnoverCostDto
        {
            PeriodStart = x.PeriodStart,
            PeriodEnd = x.PeriodEnd,
            WarehouseId = x.WarehouseId,
            Sku = x.Sku,
            OpeningQty = x.OpeningQty,
            ClosingQty = x.ClosingQty,
            AverageQty = x.AverageQty,
            TurnoverRatio = x.TurnoverRatio,
            DaysOfInventory = x.DaysOfInventory,
            MovementClass = x.MovementClass,
            CoveredDays = x.CoveredDays,
            CostMissing = x.CostMissing,
            CogsAmount = x.CogsAmount,
            OpeningValueAmount = x.OpeningValueAmount,
            ClosingValueAmount = x.ClosingValueAmount,
            InventoryValueAmount = x.ClosingValueAmount,
            Currency = x.Currency
        });

    // ── Vòng quay ────────────────────────────────────────────────────────────────────────────────────

    private async Task<TPage> DocVongQuayAsync<TPage, TDto>(
        TPage trang, KyVongQuay ky, GetInventoryTurnoverInput input, Func<IQueryable<RptInventoryTurnover>, IQueryable<TDto>> chieu)
        where TPage : InventoryReportPageDto<TDto>
        where TDto : InventoryTurnoverDto
    {
        trang.TuNgay = ky.Tu;
        trang.DenNgay = ky.Den;
        trang.LatestRunStatus = await TrangThaiGanNhatAsync(RepProjection.VongQuay);

        if (ky.Den >= HomNay)
        {
            trang.PeriodNotEnded = true;
            return trang;
        }

        var cuaKy = await CuaKyAsync(ky);

        if (input.BatBuocCoGiaVon && await AsyncExecuter.AnyAsync(cuaKy.Where(x => x.CostMissing)))
        {
            throw new BusinessException(ReportingErrorCodes.ThieuGiaVon)
                .WithData("tu", ky.Tu)
                .WithData("den", ky.Den)
                .WithData("lyDo", "Còn dòng vòng quay chưa tính được giá vốn (chưa duyệt giá vốn, chưa biết kho xuất, hoặc thiếu ảnh tồn đầu hoặc cuối kỳ).");
        }

        var q = Loc(cuaKy, input.Sku, input.WarehouseId, input.MovementClass);

        trang.TotalCount = await AsyncExecuter.CountAsync(q);
        trang.Items = await AsyncExecuter.ToListAsync(
            chieu(q.OrderBy(x => x.Sku).ThenBy(x => x.WarehouseId).Skip(input.SkipCount).Take(input.MaxResultCount)));

        await DemDongTrongKhoAsync(trang.Items, ky);
        await GanCoKyAsync(trang, ky, cuaKy);

        return trang;
    }

    /// <summary>Bộ lọc của bảng vòng quay, dùng chung cho màn và tệp xuất.</summary>
    private static IQueryable<RptInventoryTurnover> Loc(
        IQueryable<RptInventoryTurnover> q, string? skuLoc, Guid? warehouseId, MovementClass? movementClass)
    {
        var sku = skuLoc?.Trim();

        if (!string.IsNullOrEmpty(sku))
        {
            q = q.Where(x => x.Sku == sku);
        }

        if (warehouseId is { } kho)
        {
            q = q.Where(x => x.WarehouseId == kho);
        }

        if (movementClass is { } lop)
        {
            q = q.Where(x => x.MovementClass == lop);
        }

        return q;
    }

    private async Task<IQueryable<RptInventoryTurnover>> CuaKyAsync(KyVongQuay ky)
        => (await _vongQuay.GetQueryableAsync()).Where(x => x.PeriodStart == ky.Tu && x.PeriodEnd == ky.Den);

    /// <summary>Đếm lúc đọc, chỉ cho các SKU của trang, đi index `(TenantId, Sku)` (`D-724` (3)).</summary>
    private async Task DemDongTrongKhoAsync<TDto>(IReadOnlyList<TDto> dong, KyVongQuay ky)
        where TDto : InventoryTurnoverDto
    {
        if (dong.Count == 0)
        {
            return;
        }

        var cacSku = dong.Select(x => x.Sku).Distinct().ToList();
        var dem = (await AsyncExecuter.ToListAsync((await _fact.GetQueryableAsync())
                .Where(x => cacSku.Contains(x.Sku) && x.WarehouseId == null && x.BusinessDate >= ky.Tu && x.BusinessDate <= ky.Den)
                .GroupBy(x => x.Sku)
                .Select(g => new { Sku = g.Key, SoDong = g.Count() })))
            .ToDictionary(x => x.Sku, x => x.SoDong);

        foreach (var x in dong)
        {
            x.FactLinesWithoutWarehouse = dem.GetValueOrDefault(x.Sku);
        }
    }

    private async Task GanCoKyAsync<TDto>(InventoryReportPageDto<TDto> trang, KyVongQuay ky, IQueryable<RptInventoryTurnover> cuaKy)
    {
        var kyChot = await _congKyChot.DocKyDaChotAsync();

        // Số đầu kỳ chép từ ảnh ngày trước kỳ; ô vòng quay ngày đó là kỳ trước nên không lùi (`D-758`).
        var truocKy = ky.Tu.AddDays(-1);
        await GanCoChungAsync(trang, ky.Tu, ky.Den, kyChot,
            x => (x.Projection == RepProjection.TonKhoNgay && x.FactDate >= truocKy && x.FactDate <= ky.Den)
                || (x.Projection == RepProjection.VongQuay && x.FactDate >= ky.Tu && x.FactDate <= ky.Den));

        // Ô vòng quay đi theo ngày cuối kỳ (`D-723`): chốt trước khi có báo cáo thì cả kỳ không có dòng nào.
        trang.ReadModelBeforeChannelReport =
            LuatKyChot.TimKy(kyChot, ky.Den) is not null && !await AsyncExecuter.AnyAsync(cuaKy);
    }

    // ── Phần chung ───────────────────────────────────────────────────────────────────────────────────

    private KyVongQuay XacDinhKy(LoaiKyVongQuay loai, DateOnly? ngay)
    {
        var homNay = HomNay;

        if (ngay > homNay)
        {
            throw KhoangSai("Không có số của kỳ tương lai.");
        }

        var ky = KyVongQuay.ChuaNgay(loai, ngay ?? homNay.AddDays(-1));

        // Không chọn ngày ⇒ kỳ đã kết thúc gần nhất.
        return ngay is null && ky.Den >= homNay ? KyVongQuay.ChuaNgay(loai, ky.Tu.AddDays(-1)) : ky;
    }

    private static BusinessException KhoangSai(string lyDo)
        => (BusinessException)new BusinessException(ReportingErrorCodes.KhoangKhongHopLe).WithData("lyDo", lyDo);

    /// <summary>Lượt ghi gần nhất; lượt đối chiếu không nói số đã tổng hợp hay chưa nên không tính.</summary>
    private async Task<RepRunStatus?> TrangThaiGanNhatAsync(RepProjection phepChieu)
        => await AsyncExecuter.FirstOrDefaultAsync((await _lanChay.GetQueryableAsync())
            .Where(x => x.Projection == phepChieu && x.JobName != RepRunLog.TenJob.Reconcile)
            .OrderByDescending(x => x.CreationTime)
            .Select(x => (RepRunStatus?)x.Status));

    private async Task GanCoChungAsync<TDto>(
        InventoryReportPageDto<TDto> trang, DateOnly tu, DateOnly den, IReadOnlyList<KyDaChot> kyChot,
        Expression<Func<RepConsistencyCheck, bool>> lechCuaMan)
    {
        // Ô chưa có cột phí: kỳ đã chốt thì không sửa được nữa, kỳ mở thì tổng hợp lại là có (`D-571` (2)).
        var ngayThieuPhi = await AsyncExecuter.ToListAsync((await _tongHopNgay.GetQueryableAsync())
            .Where(x => x.BusinessDate >= tu && x.BusinessDate <= den && x.ChannelFeeAmount == null)
            .Select(x => x.BusinessDate)
            .Distinct());

        trang.ReadModelBeforeGrossMargin = ngayThieuPhi.Any(x => LuatKyChot.TimKy(kyChot, x) is not null);
        trang.FeesNotAggregated = ngayThieuPhi.Any(x => LuatKyChot.TimKy(kyChot, x) is null);

        trang.HasOpenMismatch = await AsyncExecuter.AnyAsync((await _lech.GetQueryableAsync())
            .Where(x => x.ResolvedAtUtc == null)
            .Where(lechCuaMan));
    }

    /// <summary>Có ngày đã chốt mà cả tenant không có ảnh tồn. Ngày thiếu dòng chỉ vì bộ lọc thì không tính.</summary>
    private async Task<bool> CoNgayChotKhongCoAnhAsync(
        KhoangNgay khoang, IReadOnlyList<KyDaChot> kyChot, IQueryable<RptInventoryDailySnapshot> daLoc)
    {
        var ngayChot = khoang.CacNgay().Where(x => LuatKyChot.TimKy(kyChot, x) is not null).ToList();

        if (ngayChot.Count == 0)
        {
            return false;
        }

        var coDong = await AsyncExecuter.ToListAsync(
            daLoc.Where(x => ngayChot.Contains(x.BusinessDate)).Select(x => x.BusinessDate).Distinct());
        var tatCa = await _anhNgay.GetQueryableAsync();

        foreach (var ngay in ngayChot.Except(coDong))
        {
            if (!await AsyncExecuter.AnyAsync(tatCa.Where(x => x.BusinessDate == ngay)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Nhiều câu đọc trên MỘT ảnh dữ liệu, như `ReportAppService`: lượt tổng hợp commit xen giữa không trộn hai phiên bản.</summary>
    private async Task<T> DocChungAnhAsync<T>(Func<Task<T>> doc)
    {
        using var uow = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: true, isolationLevel: IsolationLevel.RepeatableRead);
        var ketQua = await doc();
        await uow.CompleteAsync();

        return ketQua;
    }
}
