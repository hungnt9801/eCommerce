using System.Data;
using eCommerce.ChannelHub.Directory;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Content;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;

namespace eCommerce.Reporting.Channels;

/// <summary>
/// Đường đọc hiệu suất kênh (`REP-003` §6, `REP-003-arch` §6.4). CHỈ đọc read-model (BR-001), không ghi. Số gộp đi qua
/// <see cref="GopOKenh"/>.
///
/// `[Authorize]` đặt ở đây chứ không chỉ ở controller: ABP tự sinh thêm route cho mọi app service.
/// </summary>
[Authorize(eCommerceConsts.Permissions.Reports.Default)]
// Tên giao diện xuất tệp không khớp tên lớp nên quy ước của ABP không tự đăng ký nó.
[ExposeServices(typeof(IChannelPerformanceReportAppService), typeof(IChannelPerformanceExportAppService), IncludeSelf = true)]
public class ChannelPerformanceReportAppService
    : ApplicationService, IChannelPerformanceReportAppService, IChannelPerformanceExportAppService
{
    private readonly IReadOnlyRepository<RptChannelDailyPerformance, Guid> _o;
    private readonly IReadOnlyRepository<RptLaneMark, Guid> _moc;
    private readonly IReadOnlyRepository<RptAggDailySales, Guid> _tongHopNgay;
    private readonly IReadOnlyRepository<RepConsistencyCheck, Guid> _lech;
    private readonly IReadOnlyRepository<RepRunLog, Guid> _lanChay;
    private readonly ICongKyChot _congKyChot;
    private readonly IChannelDirectory _kenh;
    private readonly IOptions<ReportingOptions> _tuyChon;

    public ChannelPerformanceReportAppService(
        IReadOnlyRepository<RptChannelDailyPerformance, Guid> o,
        IReadOnlyRepository<RptLaneMark, Guid> moc,
        IReadOnlyRepository<RptAggDailySales, Guid> tongHopNgay,
        IReadOnlyRepository<RepConsistencyCheck, Guid> lech,
        IReadOnlyRepository<RepRunLog, Guid> lanChay,
        ICongKyChot congKyChot,
        IChannelDirectory kenh,
        IOptions<ReportingOptions> tuyChon)
    {
        _o = o;
        _moc = moc;
        _tongHopNgay = tongHopNgay;
        _lech = lech;
        _lanChay = lanChay;
        _congKyChot = congKyChot;
        _kenh = kenh;
        _tuyChon = tuyChon;
    }

    /// <inheritdoc />
    [Authorize(eCommerceConsts.Permissions.Reports.ChannelPerformance)]
    public async Task<ChannelPerformancePageDto> GetDailyAsync(GetChannelPerformanceInput input)
        => await DocNgayAsync<ChannelPerformancePageDto, ChannelPerformanceDto>(input, Chep<ChannelPerformanceDto>);

    /// <inheritdoc />
    [Authorize(eCommerceConsts.Permissions.Reports.ChannelPerformance)]
    [Authorize(eCommerceConsts.Permissions.Reports.GrossMargin)]
    public async Task<ChannelPerformanceMarginPageDto> GetDailyMarginAsync(GetChannelPerformanceInput input)
        => await DocNgayAsync<ChannelPerformanceMarginPageDto, ChannelPerformanceMarginDto>(input, ChepCoLaiGop);

    /// <inheritdoc />
    [Authorize(eCommerceConsts.Permissions.Reports.ChannelPerformance)]
    public async Task<ChannelPerformanceSummaryDto> GetSummaryAsync(GetChannelPerformanceInput input)
        => await DocTongAsync<ChannelPerformanceSummaryDto, ChannelTotalDto>(
            input, theoLaiGop2: false, (kenh, so) => Chep(new ChannelTotalDto(), kenh, so));

    /// <inheritdoc />
    [Authorize(eCommerceConsts.Permissions.Reports.ChannelPerformance)]
    [Authorize(eCommerceConsts.Permissions.Reports.GrossMargin)]
    public async Task<ChannelPerformanceSummaryMarginDto> GetSummaryMarginAsync(GetChannelPerformanceInput input)
        => await DocTongAsync<ChannelPerformanceSummaryMarginDto, ChannelMarginTotalDto>(
            input, theoLaiGop2: true, (kenh, so) =>
            {
                var dto = Chep(new ChannelMarginTotalDto(), kenh, so);
                dto.GrossMargin1Amount = so.GrossMargin1Amount;
                dto.GrossMargin2Amount = so.GrossMargin2Amount;
                return dto;
            });

    /// <inheritdoc />
    [Authorize(eCommerceConsts.Permissions.Reports.ChannelPerformance)]
    public async Task<IReadOnlyList<ChannelTrendPointDto>> GetTrendAsync(GetChannelTrendInput input)
        => await DocXuHuongAsync(input, x => ChepDiem(new ChannelTrendPointDto(), x));

    /// <inheritdoc />
    [Authorize(eCommerceConsts.Permissions.Reports.ChannelPerformance)]
    [Authorize(eCommerceConsts.Permissions.Reports.GrossMargin)]
    public async Task<IReadOnlyList<ChannelTrendMarginPointDto>> GetTrendMarginAsync(GetChannelTrendInput input)
        => await DocXuHuongAsync(input, x =>
        {
            var dto = ChepDiem(new ChannelTrendMarginPointDto(), x);
            dto.GrossMargin1Amount = x.So.GrossMargin1Amount;
            dto.GrossMargin2Amount = x.So.GrossMargin2Amount;
            return dto;
        });

    // ── Xuất tệp ─────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Mọi ô của khoảng theo bộ lọc và dòng tổng, đọc trên một ảnh dữ liệu (`REP-003` §12). Không có `Reports.GrossMargin`
    /// thì lãi gộp không được đưa vào tệp.
    /// </summary>
    [Authorize(eCommerceConsts.Permissions.Reports.ChannelPerformance)]
    [Authorize(eCommerceConsts.Permissions.Reports.Export)]
    public async Task<IRemoteStreamContent> ExportAsync(ExportChannelPerformanceInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var loc = new GetChannelPerformanceInput
        {
            TuNgay = input.TuNgay,
            DenNgay = input.DenNgay,
            ChannelCode = input.ChannelCode,
            ChannelShopId = input.ChannelShopId
        };
        var khoang = XacDinhKhoang(loc);
        var coLaiGop = await AuthorizationService.IsGrantedAsync(eCommerceConsts.Permissions.Reports.GrossMargin);

        var noiDung = await DocChungAnhAsync(async () =>
        {
            var o = await AsyncExecuter.ToListAsync((await LocAsync(loc, khoang))
                .OrderBy(x => x.BusinessDate).ThenBy(x => x.ChannelCode).ThenBy(x => x.ChannelShopId));
            var so = o.Select(x => coLaiGop ? ChepCoLaiGop(x) : Chep<ChannelPerformanceDto>(x)).ToList();
            await GanTenShopAsync(so);

            var phamVi = new ChannelPerformanceSummaryDto();
            await GanCoAsync(phamVi, khoang);

            // Bộ lọc làm rỗng khác với khoảng chưa có ô nào: hai câu khác nhau trong tệp.
            var kyCoSo = o.Count > 0
                || await AsyncExecuter.AnyAsync(await LocAsync(new GetChannelPerformanceInput(), khoang));

            return TepHieuSuatKenh.Dung(
                phamVi, input, so.Select((x, i) => (x, o[i].RunId)).ToList(), GopOKenh.Gop(o), coLaiGop, _tuyChon.Value.GioLechUtc,
                kyCoSo);
        });

        return new RemoteStreamContent(
            XlsxDonGian.Ghi("Hieu suat kenh", noiDung),
            $"hieu-suat-kenh_{khoang.Tu:yyyyMMdd}_{khoang.Den:yyyyMMdd}.xlsx",
            ReportingConsts.XlsxContentType);
    }

    // ── Đọc ──────────────────────────────────────────────────────────────────────────────────────────

    private async Task<TPage> DocNgayAsync<TPage, TDto>(
        GetChannelPerformanceInput input, Func<RptChannelDailyPerformance, TDto> chieu)
        where TPage : ChannelDailyPageDto<TDto>, new()
        where TDto : ChannelPerformanceDto
    {
        var khoang = XacDinhKhoang(input);

        return await DocChungAnhAsync(async () =>
        {
            var trang = new TPage();
            var q = await LocAsync(input, khoang);

            trang.TotalCount = await AsyncExecuter.CountAsync(q);
            var dong = await AsyncExecuter.ToListAsync(q
                .OrderBy(x => x.BusinessDate).ThenBy(x => x.ChannelCode).ThenBy(x => x.ChannelShopId)
                .Skip(input.SkipCount).Take(input.MaxResultCount));
            trang.Items = dong.Select(chieu).ToList();
            await GanTenShopAsync(trang.Items);
            await GanCoAsync(trang, khoang);

            return trang;
        });
    }

    private async Task GanTenShopAsync(IEnumerable<ChannelPerformanceDto> dong)
    {
        var coShop = dong.Where(x => x.ChannelShopId is not null).ToList();
        var shop = coShop.Select(x => x.ChannelShopId!.Value).Distinct().ToList();
        var ten = (await _kenh.GetShopsAsync(shop)).ToDictionary(x => x.Id, x => x.ShopName);

        foreach (var x in coShop)
        {
            x.ChannelShopName = ten.GetValueOrDefault(x.ChannelShopId!.Value);
        }
    }

    private async Task<TSummary> DocTongAsync<TSummary, TDong>(
        GetChannelPerformanceInput input, bool theoLaiGop2, Func<string?, SoGopKenh, TDong> chieu)
        where TSummary : ChannelSummaryDto<TDong>, new()
        where TDong : ChannelTotalDto
    {
        var khoang = XacDinhKhoang(input);

        return await DocChungAnhAsync(async () =>
        {
            var tong = new TSummary();
            var o = await AsyncExecuter.ToListAsync(await LocAsync(input, khoang));

            tong.Total = GopOKenh.Gop(o) is { } so ? chieu(null, so) : null;
            tong.Channels = GopOKenh.TheoKenh(o, theoLaiGop2).Select(x => chieu(x.ChannelCode, x.So)).ToList();

            await GanCoAsync(tong, khoang);

            return tong;
        });
    }

    private async Task<IReadOnlyList<T>> DocXuHuongAsync<T>(GetChannelTrendInput input, Func<DiemKenh, T> chieu)
    {
        var khoang = XacDinhKhoang(input);
        var o = await AsyncExecuter.ToListAsync(await LocAsync(input, khoang));

        return GopOKenh.TheoKy(o, input.DonVi, khoang.Tu, khoang.Den).Select(chieu).ToList();
    }

    private KhoangNgay XacDinhKhoang(GetChannelPerformanceInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var homNay = NgayKinhDoanh.TuUtc(Clock.Now.ToUniversalTime(), _tuyChon.Value.GioLechUtc);

        // Kiểm trước vì `XacDinh` kẹp ngày tương lai về hôm nay.
        if (input.TuNgay > homNay || input.DenNgay > homNay)
        {
            throw new BusinessException(ReportingErrorCodes.KhoangKhongHopLe).WithData("lyDo", "Không có số của ngày tương lai.");
        }

        return KhoangTongHop.XacDinh(null, input.TuNgay, input.DenNgay, homNay);
    }

    private async Task<IQueryable<RptChannelDailyPerformance>> LocAsync(GetChannelPerformanceInput input, KhoangNgay khoang)
    {
        var q = (await _o.GetQueryableAsync()).Where(x => x.BusinessDate >= khoang.Tu && x.BusinessDate <= khoang.Den);
        var kenh = input.ChannelCode?.Trim();

        if (!string.IsNullOrEmpty(kenh))
        {
            q = q.Where(x => x.ChannelCode == kenh);
        }

        if (input.ChannelShopId is { } shop)
        {
            q = q.Where(x => x.ChannelShopId == shop);
        }

        return q;
    }

    // ── Cờ đọc ───────────────────────────────────────────────────────────────────────────────────────

    private async Task GanCoAsync(ChannelReportDto kq, KhoangNgay khoang)
    {
        kq.TuNgay = khoang.Tu;
        kq.DenNgay = khoang.Den;

        kq.LatestRunStatus = await AsyncExecuter.FirstOrDefaultAsync((await _lanChay.GetQueryableAsync())
            .Where(x => x.Projection == RepProjection.HieuSuatKenh && x.JobName != RepRunLog.TenJob.Reconcile)
            .OrderByDescending(x => x.CreationTime)
            .Select(x => (RepRunStatus?)x.Status));

        // Độ mới lấy từ mốc làn: ô không đổi thì không ghi lại (`REP-003-arch` §6.4).
        var moc = await AsyncExecuter.FirstOrDefaultAsync((await _moc.GetQueryableAsync())
            .Where(x => x.Projection == RepProjection.HieuSuatKenh)
            .Select(x => x.LastSuccessAtUtc));
        kq.LastSuccessAtUtc = moc is { } luc ? LanTongHop.Utc(luc) : null;
        kq.IsIntraday = _tuyChon.Value.BaoCaoTonKhoKenh && await LanHieuSuatKenh.LaTrongNgayAsync(SettingProvider);

        var kyChot = await _congKyChot.DocKyDaChotAsync();

        // Ô doanh thu chưa có cột phí: kỳ đã chốt thì không sửa được nữa, kỳ mở thì tổng hợp lại là có (`D-571` (2)).
        var ngayThieuPhi = await AsyncExecuter.ToListAsync((await _tongHopNgay.GetQueryableAsync())
            .Where(x => x.BusinessDate >= khoang.Tu && x.BusinessDate <= khoang.Den && x.ChannelFeeAmount == null)
            .Select(x => x.BusinessDate)
            .Distinct());
        kq.ReadModelBeforeGrossMargin = ngayThieuPhi.Any(x => LuatKyChot.TimKy(kyChot, x) is not null);
        kq.FeesNotAggregated = ngayThieuPhi.Any(x => LuatKyChot.TimKy(kyChot, x) is null);

        // Chỉ phép chiếu của màn này (`D-758` (3)), cả tenant, không theo bộ lọc.
        kq.HasOpenMismatch = await AsyncExecuter.AnyAsync((await _lech.GetQueryableAsync())
            .Where(x => x.ResolvedAtUtc == null && x.Projection == RepProjection.HieuSuatKenh
                && x.FactDate >= khoang.Tu && x.FactDate <= khoang.Den));

        var kyGiao = kyChot.Where(x => x.Tu <= khoang.Den && x.Den >= khoang.Tu).ToList();

        if (kyGiao.Count > 0)
        {
            // Trọn kỳ, không chỉ khoảng đọc: đọc đúng một ngày nghỉ bán phải còn thấy các ô khác của kỳ (`D-761`).
            var dauKy = kyGiao.Min(x => x.Tu);
            var cuoiKy = kyGiao.Max(x => x.Den);
            var ngayCoO = await AsyncExecuter.ToListAsync((await _o.GetQueryableAsync())
                .Where(x => x.BusinessDate >= dauKy && x.BusinessDate <= cuoiKy)
                .Select(x => x.BusinessDate)
                .Distinct());
            var ngayCoDonHang = await AsyncExecuter.ToListAsync((await _tongHopNgay.GetQueryableAsync())
                .Where(x => x.BusinessDate >= khoang.Tu && x.BusinessDate <= khoang.Den && x.Nguon == NguonBaoCao.DonHang)
                .Select(x => x.BusinessDate)
                .Distinct());

            kq.ReadModelBeforeChannelReport =
                GopOKenh.CoNgayChotThieuO(khoang, kyChot, ngayCoO.ToHashSet(), ngayCoDonHang.ToHashSet());
        }
    }

    /// <summary>Nhiều câu đọc trên MỘT ảnh dữ liệu, như `ReportAppService`: lượt tổng hợp commit xen giữa không trộn hai phiên bản.</summary>
    private async Task<T> DocChungAnhAsync<T>(Func<Task<T>> doc)
    {
        using var uow = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: true, isolationLevel: IsolationLevel.RepeatableRead);
        var ketQua = await doc();
        await uow.CompleteAsync();

        return ketQua;
    }

    // ── Chép ra DTO: số trống giữ trống, không làm tròn lại (`D-566` (3)) ────────────────────────────

    private static TDto Chep<TDto>(RptChannelDailyPerformance x)
        where TDto : ChannelPerformanceDto, new()
        => new()
        {
            BusinessDate = x.BusinessDate,
            ChannelCode = x.ChannelCode,
            ChannelShopId = x.ChannelShopId,
            GrossOrders = x.GrossOrders,
            CancelledOrders = x.CancelledOrders,
            ReturnedOrders = x.ReturnedOrders,
            UnitsSold = x.UnitsSold,
            RevenueOrderCount = x.RevenueOrderCount,
            GrossRevenueAmount = x.GrossRevenueAmount,
            DiscountAmount = x.DiscountAmount,
            TaxAmount = x.TaxAmount,
            ShippingCollectedAmount = x.ShippingCollectedAmount,
            ChannelFeeEstimatedAmount = x.ChannelFeeEstimatedAmount,
            ChannelFeeActualAmount = x.ChannelFeeActualAmount,
            NetRevenueAmount = x.NetRevenueAmount,
            RefundAmount = x.RefundAmount,
            AovAmount = x.AovAmount,
            ShippingFeeMissingCount = x.ShippingFeeMissingCount,
            ChannelFeeMissingCount = x.ChannelFeeMissingCount,
            CostMissing = x.CostMissing,
            SettlementPending = x.SettlementPending,
            CodUnreconciled = x.CodUnreconciled,
            UnclassifiedTaxSkuCount = x.UnclassifiedTaxSkuCount,
            Currency = x.Currency
        };

    private static ChannelPerformanceMarginDto ChepCoLaiGop(RptChannelDailyPerformance x)
    {
        var dto = Chep<ChannelPerformanceMarginDto>(x);
        dto.GrossMargin1Amount = x.GrossMargin1Amount;
        dto.GrossMargin2Amount = x.GrossMargin2Amount;
        return dto;
    }

    private static TDto Chep<TDto>(TDto dto, string? kenh, SoGopKenh so)
        where TDto : ChannelTotalDto
    {
        dto.ChannelCode = kenh;
        dto.GrossOrders = so.GrossOrders;
        dto.CancelledOrders = so.CancelledOrders;
        dto.ReturnedOrders = so.ReturnedOrders;
        dto.UnitsSold = so.UnitsSold;
        dto.RevenueOrderCount = so.RevenueOrderCount;
        dto.GrossRevenueAmount = so.GrossRevenueAmount;
        dto.DiscountAmount = so.DiscountAmount;
        dto.TaxAmount = so.TaxAmount;
        dto.ShippingCollectedAmount = so.ShippingCollectedAmount;
        dto.ChannelFeeEstimatedAmount = so.ChannelFeeEstimatedAmount;
        dto.ChannelFeeActualAmount = so.ChannelFeeActualAmount;
        dto.NetRevenueAmount = so.NetRevenueAmount;
        dto.RefundAmount = so.RefundAmount;
        dto.AovAmount = so.AovAmount;
        dto.ShippingFeeMissingCount = so.ShippingFeeMissingCount;
        dto.ChannelFeeMissingCount = so.ChannelFeeMissingCount;
        dto.CostMissing = so.CostMissing;
        dto.CostMissingCellCount = so.CostMissingCellCount;
        dto.SettlementPending = so.SettlementPending;
        dto.CodUnreconciled = so.CodUnreconciled;
        dto.HasUnclassifiedTaxSku = so.HasUnclassifiedTaxSku;
        dto.Currency = eCommerce.Kernel.Money.Currency.Vnd.Code;
        return dto;
    }

    private static TDto ChepDiem<TDto>(TDto dto, DiemKenh diem)
        where TDto : ChannelTrendPointDto
    {
        dto.TuNgay = diem.Tu;
        dto.DenNgay = diem.Den;
        return Chep(dto, null, diem.So);
    }
}
