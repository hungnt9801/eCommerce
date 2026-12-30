using System.Diagnostics;
using System.Linq.Expressions;
using eCommerce.Orders;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;

namespace eCommerce.Sales.Reporting;

/// <inheritdoc cref="IOrderReportReader"/>
/// <remarks>Mọi câu đọc chiếu thẳng ra các cột cần dùng ⇒ không entity nào bị theo dõi thay đổi.</remarks>
public class OrderReportReader : IOrderReportReader, ITransientDependency
{
    /// <summary>Trần một lô id.</summary>
    private const int MaxBatchSize = 1000;

    /// <summary>Trần một trang sự kiện.</summary>
    private const int MaxPageSize = 5000;

    private const long NguongCanhBaoMs = 10_000;

    private readonly IRepository<Order, Guid> _don;
    private readonly IRepository<OrderStatusHistory, Guid> _lichSuDon;
    private readonly IRepository<OrderReturn, Guid> _phieuTra;
    private readonly IRepository<OrderReturnHistory, Guid> _lichSuPhieu;
    private readonly IRepository<OrderRefund, Guid> _lanHoan;
    private readonly IAsyncQueryableExecuter _exec;
    private readonly ILogger<OrderReportReader> _log;

    public OrderReportReader(
        IRepository<Order, Guid> don,
        IRepository<OrderStatusHistory, Guid> lichSuDon,
        IRepository<OrderReturn, Guid> phieuTra,
        IRepository<OrderReturnHistory, Guid> lichSuPhieu,
        IRepository<OrderRefund, Guid> lanHoan,
        IAsyncQueryableExecuter exec,
        ILogger<OrderReportReader> log)
    {
        _don = don;
        _lichSuDon = lichSuDon;
        _phieuTra = phieuTra;
        _lichSuPhieu = lichSuPhieu;
        _lanHoan = lanHoan;
        _exec = exec;
        _log = log;
    }

    public async Task<IReadOnlyList<OrderReportDto>> GetByIdsAsync(IReadOnlyCollection<Guid> orderIds, CancellationToken ct = default)
    {
        var ids = KiemDanhSach(orderIds);

        return await _exec.ToListAsync(
            (await _don.GetQueryableAsync())
                .Where(x => ids.Contains(x.Id))
                .Select(x => new OrderReportDto
                {
                    OrderId = x.Id,
                    ChannelCode = x.ChannelCode,
                    ChannelShopId = x.ChannelShopId,
                    Currency = x.Currency,
                    DiscountTotal = x.DiscountTotal,
                    ShippingTotal = x.ShippingTotal,
                    ChannelFeeAmount = x.ChannelFeeAmount,
                    ShippingFeeActual = x.ShippingFeeActual,
                    CodAmount = x.CodAmount,
                    ReconciliationStatus = x.ReconciliationStatus,
                }),
            ct);
    }

    public async Task<OrderCountEventPageDto> GetCountEventsAsync(GetOrderCountEventsInput input, CancellationToken ct = default)
    {
        Validate(input);

        // Ba nguồn, mỗi nguồn lấy đúng thứ tự keyset và dư một dòng: trang đầu của hợp nằm trọn trong các phần đó.
        var dong = new List<OrderCountEventDto>();
        dong.AddRange(await DocDonTaoAsync(input, ct));
        dong.AddRange(await DocTuLichSuAsync(input, OrderCountKind.Cancelled, AnhXaSuKienDon.LaDongHuy, ct));
        dong.AddRange(await DocTuLichSuAsync(input, OrderCountKind.Returned, AnhXaSuKienDon.LaDongHoan, ct));

        // `Guid.CompareTo` xếp cùng thứ tự với `uuid` của PostgreSQL, nên trộn ở đây không lệch con trỏ.
        var thuTu = dong.OrderBy(x => x.RecordedAtUtc).ThenBy(x => x.OrderId).ThenBy(x => x.Kind).ToList();

        return new OrderCountEventPageDto
        {
            Items = thuTu.Take(input.PageSize).ToList(),
            HasMore = thuTu.Count > input.PageSize,
        };
    }

    public async Task<IReadOnlyList<OrderRefundReportDto>> GetRefundsAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
    {
        KiemKhoang(fromUtc, toUtc);

        var thanhCong = (await _lanHoan.GetQueryableAsync()).Where(x => x.Status == OrderRefundStatus.Succeeded);
        var lichSu = await _lichSuPhieu.GetQueryableAsync();

        // Hoàn tay: hai mốc nằm ngay trên dòng hoàn.
        var tay = await _exec.ToListAsync(
            thanhCong
                .Where(x => x.Method == ReturnRefundMethod.Manual
                    && ((x.OccurredAtUtc >= fromUtc && x.OccurredAtUtc < toUtc) || (x.CreationTime >= fromUtc && x.CreationTime < toUtc)))
                .Select(x => new LanHoanDoc(
                    x.Id, x.ReturnId, x.AttemptNo, x.Method, x.Status, x.Amount, x.Currency, x.OccurredAtUtc, x.CreationTime)),
            ct);

        var ket = tay.Select(x => (Lan: x, OccurredAtUtc: (DateTime?)x.OccurredAtUtc, RecordedAtUtc: (DateTime?)x.CreationTime)).ToList();

        // Hoàn qua cổng: mốc nằm ở lịch sử phiếu. Phiếu ứng viên là HỢP của (a) phiếu có dòng kết quả trong khoảng và (b) phiếu có lần
        // hoàn thành công GỬI LỆNH trong khoảng. (b) chỉ để phát hiện dòng lịch sử bị thiếu, giờ gửi không bao giờ làm mốc.
        var dongHo = Stopwatch.GetTimestamp();
        var theoKetQua = await _exec.ToListAsync(
            lichSu
                .Where(x => x.Axis == GhepKetQuaHoan.TrucTien && x.ReasonCode == GhepKetQuaHoan.LyDoKetQuaCong
                    && ((x.OccurredAtUtc >= fromUtc && x.OccurredAtUtc < toUtc) || (x.CreationTime >= fromUtc && x.CreationTime < toUtc)))
                .Select(x => x.ReturnId)
                .Distinct(),
            ct);
        GhiThoiGian(dongHo, theoKetQua.Count);

        var theoLucGui = await _exec.ToListAsync(
            thanhCong
                .Where(x => x.Method == ReturnRefundMethod.Original && x.OccurredAtUtc >= fromUtc && x.OccurredAtUtc < toUtc)
                .Select(x => x.ReturnId)
                .Distinct(),
            ct);

        // Phiếu còn dòng kết quả thành công mà không còn lần hoàn nào: lệch số lượng theo chiều kia (`D-748`).
        var khongConLan = new List<Guid>();

        foreach (var lo in theoKetQua.Union(theoLucGui).Chunk(MaxBatchSize))
        {
            var lan = await _exec.ToListAsync(
                thanhCong
                    .Where(x => x.Method == ReturnRefundMethod.Original && lo.Contains(x.ReturnId))
                    .Select(x => new LanHoanDoc(
                        x.Id, x.ReturnId, x.AttemptNo, x.Method, x.Status, x.Amount, x.Currency, x.OccurredAtUtc, x.CreationTime)),
                ct);

            var dong = await _exec.ToListAsync(
                lichSu
                    .Where(x => lo.Contains(x.ReturnId)
                        && x.Axis == GhepKetQuaHoan.TrucTien && x.ReasonCode == GhepKetQuaHoan.LyDoKetQuaCong)
                    .Select(x => new
                    {
                        x.ReturnId, x.VersionAfter, x.Axis, x.ReasonCode, x.ToStatus, x.OccurredAtUtc, x.CreationTime,
                    }),
                ct);
            var dongTheoPhieu = dong.ToLookup(
                x => x.ReturnId,
                x => new DongLichSuHoan(x.VersionAfter, x.Axis, x.ReasonCode, x.ToStatus, x.OccurredAtUtc, x.CreationTime));

            var phieuCoLan = lan.Select(x => x.ReturnId).ToHashSet();
            khongConLan.AddRange(lo.Where(x => !phieuCoLan.Contains(x) && dongTheoPhieu[x].Any(GhepKetQuaHoan.LaDongKetQuaThanhCong)));

            foreach (var phieu in lan.GroupBy(x => x.ReturnId))
            {
                var moc = GhepKetQuaHoan
                    .Ghep(phieu.Select(x => new LanHoanCanGhep(x.Id, x.AttemptNo, x.Method, x.Status)), dongTheoPhieu[phieu.Key])
                    .ToDictionary(x => x.RefundId);

                foreach (var l in phieu)
                {
                    var (_, occurred, recorded) = moc[l.Id];

                    // Mốc trống LUÔN được trả, dù khoảng nào: bỏ đi là mất khoản hoàn mà không ai biết.
                    if (occurred is null || TrongKhoang(occurred.Value) || TrongKhoang(recorded!.Value))
                    {
                        ket.Add((l, occurred, recorded));
                    }
                }
            }
        }

        var phieuTheoId = new Dictionary<Guid, (Guid OrderId, string Currency)>();
        foreach (var lo in ket.Select(x => x.Lan.ReturnId).Concat(khongConLan).Distinct().Chunk(MaxBatchSize))
        {
            var doc = await _exec.ToListAsync(
                (await _phieuTra.GetQueryableAsync()).Where(x => lo.Contains(x.Id)).Select(x => new { x.Id, x.OrderId, x.RefundCurrency }),
                ct);
            foreach (var p in doc)
            {
                phieuTheoId[p.Id] = (p.OrderId, p.RefundCurrency);
            }
        }

        var donTheoId = new Dictionary<Guid, (string ChannelCode, Guid? ChannelShopId)>();
        foreach (var lo in phieuTheoId.Values.Select(x => x.OrderId).Distinct().Chunk(MaxBatchSize))
        {
            var doc = await _exec.ToListAsync(
                (await _don.GetQueryableAsync()).Where(x => lo.Contains(x.Id)).Select(x => new { x.Id, x.ChannelCode, x.ChannelShopId }), ct);
            foreach (var d in doc)
            {
                donTheoId[d.Id] = (d.ChannelCode, d.ChannelShopId);
            }
        }

        var dto = new List<OrderRefundReportDto>(ket.Count + khongConLan.Count);
        dto.AddRange(ket.Select(x => Dong(x.Lan.ReturnId, x.Lan.Id, x.Lan.Amount, x.Lan.Currency, x.OccurredAtUtc, x.RecordedAtUtc)));
        dto.AddRange(khongConLan.Select(x => Dong(x, null, 0m, phieuTheoId.TryGetValue(x, out var p) ? p.Currency : null, null, null)));

        return dto.OrderBy(x => x.RecordedAtUtc).ThenBy(x => x.RefundId).ThenBy(x => x.ReturnId).ToList();

        OrderRefundReportDto Dong(
            Guid returnId, Guid? refundId, decimal soTien, string? loaiTien, DateTime? occurred, DateTime? recorded)
        {
            var coPhieu = phieuTheoId.TryGetValue(returnId, out var phieu);
            (string ChannelCode, Guid? ChannelShopId) don = default;
            var coDon = coPhieu && donTheoId.TryGetValue(phieu.OrderId, out don);

            // Không đọc được phiếu (`D-749`) hay đơn (`D-750`): vẫn trả dòng, xoá trống hai mốc SAU khi đã lọc theo khoảng.
            return new OrderRefundReportDto
            {
                RefundId = refundId,
                ReturnId = returnId,
                OrderId = coPhieu ? phieu.OrderId : null,
                ChannelCode = coDon ? don.ChannelCode : null,
                ChannelShopId = coDon ? don.ChannelShopId : null,
                Amount = soTien,
                Currency = loaiTien,
                OccurredAtUtc = coDon ? occurred : null,
                RecordedAtUtc = coDon ? recorded : null,
            };
        }

        bool TrongKhoang(DateTime moc) => moc >= fromUtc && moc < toUtc;
    }

    public async Task<IReadOnlyList<Guid>> GetReconciliationChangedOrderIdsAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
    {
        KiemKhoang(fromUtc, toUtc);

        return await _exec.ToListAsync(
            (await _lichSuDon.GetQueryableAsync())
                .Where(x => x.CreationTime >= fromUtc && x.CreationTime < toUtc && x.Axis == nameof(OrderAxis.Reconciliation))
                .Select(x => x.OrderId)
                .Distinct(),
            ct);
    }

    public async Task<int> CountEndedWithoutHistoryAsync(
        DateTime createdFromUtc, DateTime createdToUtc, CancellationToken ct = default)
    {
        KiemKhoang(createdFromUtc, createdToUtc);

        var don = (await _don.GetQueryableAsync())
            .Where(x => x.CreationTime >= createdFromUtc && x.CreationTime < createdToUtc);
        var lichSu = await _lichSuDon.GetQueryableAsync();
        var huy = lichSu.Where(AnhXaSuKienDon.LaDongHuy);
        var hoan = lichSu.Where(AnhXaSuKienDon.LaDongHoan);

        var thieuHuy = don.Where(AnhXaSuKienDon.DonDangHuy).Where(d => !huy.Any(h => h.OrderId == d.Id));
        var thieuHoan = don.Where(AnhXaSuKienDon.DonDangHoan).Where(d => !hoan.Any(h => h.OrderId == d.Id));

        // Một đơn đếm một lần dù thiếu cả hai.
        return await _exec.CountAsync(thieuHuy.Select(x => x.Id).Union(thieuHoan.Select(x => x.Id)), ct);
    }

    private async Task<List<OrderCountEventDto>> DocDonTaoAsync(GetOrderCountEventsInput input, CancellationToken ct)
    {
        var (fromUtc, toUtc) = (input.FromUtc, input.ToUtc);
        var don = (await _don.GetQueryableAsync()).Where(x => x.CreationTime >= fromUtc && x.CreationTime < toUtc);

        if (input is { AfterRecordedAtUtc: { } sauMoc, AfterOrderId: { } sauDon, AfterKind: { } sauLoai })
        {
            var layCaDonConTro = OrderCountKind.Created > sauLoai;
            don = don.Where(x => x.CreationTime > sauMoc
                || (x.CreationTime == sauMoc && (x.Id.CompareTo(sauDon) > 0 || (layCaDonConTro && x.Id == sauDon))));
        }

        return await _exec.ToListAsync(
            don.OrderBy(x => x.CreationTime).ThenBy(x => x.Id)
                .Take(input.PageSize + 1)
                .Select(x => new OrderCountEventDto
                {
                    OrderId = x.Id,
                    ChannelCode = x.ChannelCode,
                    ChannelShopId = x.ChannelShopId,
                    Kind = OrderCountKind.Created,
                    OccurredAtUtc = x.CreationTime,
                    RecordedAtUtc = x.CreationTime,
                }),
            ct);
    }

    private async Task<List<OrderCountEventDto>> DocTuLichSuAsync(
        GetOrderCountEventsInput input, OrderCountKind loai, Expression<Func<OrderStatusHistory, bool>> laDong, CancellationToken ct)
    {
        var (fromUtc, toUtc) = (input.FromUtc, input.ToUtc);
        var dong = (await _lichSuDon.GetQueryableAsync()).Where(laDong);

        // "Dòng đầu tiên" xét trên MỌI dòng khớp của đơn, không riêng dòng trong khoảng, và theo (CreationTime, Id), KHÔNG theo
        // OccurredAtUtc: dòng ghi sau mà mang giờ sớm hơn sẽ đổi ngày của sự kiện đã đếm.
        var dau = dong
            .Where(h => (h.CreationTime >= fromUtc && h.CreationTime < toUtc) || (h.OccurredAtUtc >= fromUtc && h.OccurredAtUtc < toUtc))
            .Where(h => !dong.Any(t => t.OrderId == h.OrderId
                && (t.CreationTime < h.CreationTime || (t.CreationTime == h.CreationTime && t.Id.CompareTo(h.Id) < 0))));

        if (input is { AfterRecordedAtUtc: { } sauMoc, AfterOrderId: { } sauDon, AfterKind: { } sauLoai })
        {
            var layCaDonConTro = loai > sauLoai;
            dau = dau.Where(h => h.CreationTime > sauMoc
                || (h.CreationTime == sauMoc && (h.OrderId.CompareTo(sauDon) > 0 || (layCaDonConTro && h.OrderId == sauDon))));
        }

        return await _exec.ToListAsync(
            dau.Join(await _don.GetQueryableAsync(), h => h.OrderId, d => d.Id, (h, d) => new { h, d })
                .OrderBy(x => x.h.CreationTime).ThenBy(x => x.h.OrderId)
                .Take(input.PageSize + 1)
                .Select(x => new OrderCountEventDto
                {
                    OrderId = x.d.Id,
                    ChannelCode = x.d.ChannelCode,
                    ChannelShopId = x.d.ChannelShopId,
                    Kind = loai,
                    OccurredAtUtc = x.h.OccurredAtUtc,
                    RecordedAtUtc = x.h.CreationTime,
                }),
            ct);
    }

    private void GhiThoiGian(long batDau, int soPhieu)
    {
        var durationMs = (long)Stopwatch.GetElapsedTime(batDau).TotalMilliseconds;

        // Câu này không có index riêng (`REP-003-arch` §7.2): theo dõi thời gian để biết lúc nào phải thêm.
        _log.Log(
            durationMs > NguongCanhBaoMs ? LogLevel.Warning : LogLevel.Information,
            "Tìm phiếu có kết quả hoàn qua cổng cho báo cáo: DurationMs={DurationMs} SoPhieu={SoPhieu}", durationMs, soPhieu);
    }

    private static void Validate(GetOrderCountEventsInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        KiemKhoang(input.FromUtc, input.ToUtc);
        if (input.AfterRecordedAtUtc.HasValue != input.AfterOrderId.HasValue || input.AfterOrderId.HasValue != input.AfterKind.HasValue)
            throw new ArgumentException("AfterRecordedAtUtc, AfterOrderId và AfterKind phải cùng có hoặc cùng trống.", nameof(input));
        if (input.AfterRecordedAtUtc is { } sauMoc)
            EnsureUtc(sauMoc, nameof(input.AfterRecordedAtUtc));
        if (input.AfterKind is { } sauLoai && !Enum.IsDefined(sauLoai))
            throw new ArgumentOutOfRangeException(nameof(input), sauLoai, "AfterKind không hợp lệ.");
        if (input.PageSize is < 1 or > MaxPageSize)
            throw new ArgumentOutOfRangeException(nameof(input), input.PageSize, $"PageSize phải trong [1, {MaxPageSize}].");
    }

    /// <returns>Bản chụp danh sách đơn đã kiểm — câu truy vấn dùng đúng bản này.</returns>
    private static Guid[] KiemDanhSach(IReadOnlyCollection<Guid> orderIds)
    {
        ArgumentNullException.ThrowIfNull(orderIds);

        var ids = orderIds.ToArray();
        if (ids.Length is < 1 or > MaxBatchSize)
            throw new ArgumentOutOfRangeException(nameof(orderIds), ids.Length, $"Số đơn phải trong [1, {MaxBatchSize}].");
        if (ids.Distinct().Count() != ids.Length)
            throw new ArgumentException("OrderId không được trùng.", nameof(orderIds));

        return ids;
    }

    private static void KiemKhoang(DateTime fromUtc, DateTime toUtc)
    {
        EnsureUtc(fromUtc, nameof(fromUtc));
        EnsureUtc(toUtc, nameof(toUtc));
        if (fromUtc >= toUtc)
            throw new ArgumentException("Mốc đầu phải nhỏ hơn mốc cuối.", nameof(fromUtc));
    }

    private static void EnsureUtc(DateTime value, string name)
    {
        if (value.Kind != DateTimeKind.Utc)
            throw new ArgumentException($"{name} phải có Kind = Utc.", name);
    }

    private sealed record LanHoanDoc(
        Guid Id, Guid ReturnId, int AttemptNo, ReturnRefundMethod Method, OrderRefundStatus Status, decimal Amount, string Currency,
        DateTime OccurredAtUtc, DateTime CreationTime);
}
