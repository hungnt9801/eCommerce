using eCommerce.Orders;
using eCommerce.ShippingHub.Deliveries;
using Microsoft.Extensions.Logging;
using Volo.Abp.Domain.Repositories;

namespace eCommerce.Reporting;

/// <summary>Đơn đã nạp đủ để xếp ngày và để ánh xạ thành dòng doanh thu.</summary>
public sealed record DonDaNap(Order Don, IReadOnlyList<OrderLine> Dong, MocVanDon? VanDon, IReadOnlyList<DateOnly> NgayCu)
    : DonCanXep(Don.Id, Don.IsCancelled, VanDon, NgayCu);

/// <summary>
/// **BỘ NẠP ĐƠN** (`REP-002-arch` §5.4) — chỗ DUY NHẤT của `Reporting` gọi <see cref="IDeliveredShipmentReader"/>, và cũng là chỗ duy
/// nhất chọn giữa mốc giao và ngày tạo đơn: job và đối chiếu cùng đi qua đây nên không thể tính theo hai cách.
/// Vận đơn đại diện phải chọn trên TOÀN BỘ vận đơn đã giao của đơn: chọn theo từng cửa sổ thì hai ô chọn hai vận đơn khác nhau và đơn
/// rơi vào cả hai.
/// </summary>
/// <remarks>
/// Đọc không theo dõi entity (`D-754`): đối chiếu một kỳ nạp hàng trăm nghìn dòng, còn theo dõi thì chúng bị giữ tới lúc commit,
/// trong khi vẫn giữ khoá 3201. Đơn và dòng đơn lấy qua repository chỉ đọc; fact thì chiếu ra cột cần dùng, vì bên gọi truyền vào
/// chính kho ghi fact.
/// </remarks>
/// <param name="vanDonDaGiao">Trống (cờ `Reporting:DonHangTheoMocGiao` tắt) ⇒ mốc theo ngày tạo đơn (<see cref="MocVanDon.TuNgayTao"/>).</param>
public sealed class BoNapDon(
    IDeliveredShipmentReader? vanDonDaGiao,
    IReadOnlyRepository<Order, Guid> donHang,
    IReadOnlyRepository<OrderLine, Guid> dongDonHang,
    IReadOnlyRepository<RptFactSalesLine, Guid> dongSuKien,
    ILogger logger)
{
    /// <summary>Trần một lô đơn của cổng đọc.</summary>
    private const int KichThuocLo = 1000;

    private static readonly string TrucGiaoHang = OrderAxis.Fulfillment.ToString();

    public bool TheoMocGiao => vanDonDaGiao is not null;

    /// <summary>
    /// Mọi đơn có thể thuộc ô `DonHang` của một ngày (kể cả đơn huỷ): đơn có mốc trong ngày và đơn đang có fact ở ô đó. Thiếu vế sau thì
    /// đơn có mốc ở ngày khác mà fact còn ở ô này bị xoá mất khi ô được tính lại.
    /// </summary>
    public async Task<IReadOnlyList<DonDaNap>> NapUngVienAsync(DateOnly ngay, int gioLech, CancellationToken ct = default)
    {
        var tuUtc = NgayKinhDoanh.BatDauUtc(ngay, gioLech);
        var denUtc = NgayKinhDoanh.KetThucUtc(ngay, gioLech);

        var coMoc = vanDonDaGiao is null
            ? (await donHang.GetListAsync(x => x.CreationTime >= tuUtc && x.CreationTime < denUtc, cancellationToken: ct)).Select(x => x.Id)
            : await DocDonDaGiaoAsync(vanDonDaGiao, tuUtc, denUtc, ct);
        var coFact = await dongSuKien.AsyncExecuter.ToListAsync(
            (await dongSuKien.GetQueryableAsync())
                .Where(x => x.Nguon == NguonBaoCao.DonHang && x.BusinessDate == ngay)
                .Select(x => x.DocumentId),
            ct);

        return await NapDonAsync(coMoc.Concat(coFact), ct);
    }

    /// <summary>
    /// Đơn mầm của lượt tự động: đơn (kể cả đơn huỷ) có vận đơn giao hoặc được xác nhận trong `[tuUtc, denUtc)`. Theo ngày tạo đơn thì
    /// không có đơn mầm.
    /// </summary>
    public async Task<IReadOnlyList<DonDaNap>> NapDonMamAsync(DateTime tuUtc, DateTime denUtc, CancellationToken ct = default)
        => vanDonDaGiao is null ? [] : await NapDonAsync(await DocDonDaGiaoAsync(vanDonDaGiao, tuUtc, denUtc, ct), ct);

    /// <summary>
    /// Số đơn chưa huỷ, đang `Delivered`, chuyển sang `Delivered` trong `[tuUtc, denUtc)` mà không có vận đơn được xác nhận: các đơn này
    /// không vào doanh thu (`D-698`).
    /// </summary>
    public async Task<int> DemDonGiaoKhongVanDonAsync(DateTime tuUtc, DateTime denUtc, CancellationToken ct = default)
    {
        if (vanDonDaGiao is null)
        {
            return 0;
        }

        // `Order` không có cột ngày giao: mốc lấy từ lịch sử trạng thái.
        var daGiao = await donHang.AsyncExecuter.ToListAsync(
            (await donHang.GetQueryableAsync())
                .Where(x => !x.IsCancelled && x.FulfillmentStatus == FulfillmentStatus.Delivered
                            && x.StatusHistory.Any(h => h.Axis == TrucGiaoHang && h.ToStatus == (int)FulfillmentStatus.Delivered
                                                        && h.OccurredAtUtc >= tuUtc && h.OccurredAtUtc < denUtc))
                .Select(x => x.Id),
            ct);

        var dem = 0;

        foreach (var lo in daGiao.Chunk(KichThuocLo))
        {
            var coVanDon = (await vanDonDaGiao.GetByOrderIdsAsync(lo, ct)).Select(x => x.OrderId).ToHashSet();
            dem += lo.Count(x => !coVanDon.Contains(x));
        }

        return dem;
    }

    /// <summary>Nạp đơn (kể cả đơn huỷ), dòng đơn, vận đơn đại diện và ngày fact hiện có. Tập rỗng thì không đọc gì.</summary>
    public async Task<IReadOnlyList<DonDaNap>> NapDonAsync(IEnumerable<Guid> orderIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(orderIds);

        var ketQua = new List<DonDaNap>();

        foreach (var lo in orderIds.Distinct().Chunk(KichThuocLo))
        {
            var ids = lo.ToList();
            var cacDon = await donHang.GetListAsync(x => ids.Contains(x.Id), cancellationToken: ct);
            var moc = vanDonDaGiao is null
                ? cacDon.ToDictionary(x => x.Id, x => MocVanDon.TuNgayTao(x.CreationTime))
                : await NapMocAsync(vanDonDaGiao, ids, ct);
            var dong = await dongDonHang.GetListAsync(x => ids.Contains(x.OrderId), cancellationToken: ct);
            var dongTheoDon = dong.ToLookup(x => x.OrderId);
            var ngayCu = await NapNgayCuAsync(dong, ct);

            ketQua.AddRange(cacDon.Select(don => new DonDaNap(
                don,
                dongTheoDon[don.Id].ToList(),
                moc.TryGetValue(don.Id, out var m) ? m : null,
                ngayCu[don.Id].Distinct().Order().ToList())));
        }

        return ketQua;
    }

    /// <summary>Id đơn (có thể trùng) của mọi trang. Mốc giao phải lấy lại ở <see cref="NapDonAsync"/>, không lấy từ trang.</summary>
    private static async Task<IReadOnlyList<Guid>> DocDonDaGiaoAsync(
        IDeliveredShipmentReader cong, DateTime tuUtc, DateTime denUtc, CancellationToken ct)
    {
        var donIds = new List<Guid>();
        DeliveredShipmentDto? cuoiTrang = null;

        while (true)
        {
            var trang = await cong.GetPageAsync(
                new GetDeliveredShipmentPageInput
                {
                    FromUtc = tuUtc,
                    ToUtc = denUtc,
                    AfterConfirmedAtUtc = cuoiTrang?.ConfirmedAtUtc,
                    AfterShipmentId = cuoiTrang?.ShipmentId
                },
                ct);

            donIds.AddRange(trang.Items.Select(x => x.OrderId));

            if (!trang.HasMore)
            {
                return donIds;
            }

            cuoiTrang = trang.Items[^1];
        }
    }

    private async Task<Dictionary<Guid, MocVanDon>> NapMocAsync(IDeliveredShipmentReader cong, List<Guid> ids, CancellationToken ct)
    {
        var ketQua = new Dictionary<Guid, MocVanDon>();

        foreach (var nhom in (await cong.GetByOrderIdsAsync(ids, ct)).GroupBy(x => x.OrderId))
        {
            var daiDien = nhom.OrderBy(x => x.ConfirmedAtUtc).ThenBy(x => x.ShipmentId).First();

            if (nhom.Count() > 1)
            {
                logger.LogWarning(
                    "Đơn {OrderId} có {SoVanDon} vận đơn đã giao — lấy vận đơn được xác nhận sớm nhất ({ShipmentId}).",
                    nhom.Key, nhom.Count(), daiDien.ShipmentId);
            }

            ketQua[nhom.Key] = new MocVanDon(daiDien.DeliveryEventAtUtc, daiDien.ConfirmedAtUtc);
        }

        return ketQua;
    }

    /// <summary>Ngày fact `DonHang` theo đơn, tra theo `(Nguon, SourceLineId)` (đi được index UNIQUE của bảng fact).</summary>
    private async Task<ILookup<Guid, DateOnly>> NapNgayCuAsync(IReadOnlyList<OrderLine> dong, CancellationToken ct)
    {
        var donCuaDong = dong.ToDictionary(x => x.Id, x => x.OrderId);
        var dongIds = donCuaDong.Keys.ToList();

        var fact = dongIds.Count == 0
            ? []
            : await dongSuKien.AsyncExecuter.ToListAsync(
                (await dongSuKien.GetQueryableAsync())
                    .Where(x => x.Nguon == NguonBaoCao.DonHang && dongIds.Contains(x.SourceLineId))
                    .Select(x => new { x.SourceLineId, x.BusinessDate }),
                ct);

        return fact.ToLookup(x => donCuaDong[x.SourceLineId], x => x.BusinessDate);
    }
}
