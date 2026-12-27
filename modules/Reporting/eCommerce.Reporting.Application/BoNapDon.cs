using eCommerce.Orders;
using eCommerce.ShippingHub.Deliveries;
using Microsoft.Extensions.Logging;
using Volo.Abp.Domain.Repositories;

namespace eCommerce.Reporting;

/// <summary>Đơn đã nạp đủ để xếp ngày và để ánh xạ thành dòng doanh thu.</summary>
public sealed record DonDaNap(Order Don, IReadOnlyList<OrderLine> Dong, MocVanDon? VanDon, IReadOnlyList<DateOnly> NgayCu)
    : DonCanXep(Don.Id, Don.IsCancelled, VanDon, NgayCu);

/// <summary>
/// **BỘ NẠP ĐƠN** (`REP-002-arch` §5.4) — chỗ DUY NHẤT của `Reporting` gọi <see cref="IDeliveredShipmentReader.GetByOrderIdsAsync"/>.
/// Vận đơn đại diện phải chọn trên TOÀN BỘ vận đơn đã giao của đơn: chọn theo từng cửa sổ thì hai ô chọn hai vận đơn khác nhau và đơn
/// rơi vào cả hai.
/// </summary>
/// <param name="vanDonDaGiao">Trống ⇒ mốc theo ngày tạo đơn (<see cref="MocVanDon.TuNgayTao"/>), không gọi cổng.</param>
public sealed class BoNapDon(
    IDeliveredShipmentReader? vanDonDaGiao,
    IRepository<Order, Guid> donHang,
    IRepository<OrderLine, Guid> dongDonHang,
    IRepository<RptFactSalesLine, Guid> dongSuKien,
    ILogger logger)
{
    /// <summary>Trần một lô đơn của cổng đọc.</summary>
    private const int KichThuocLo = 1000;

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
            : await dongSuKien.GetListAsync(
                x => x.Nguon == NguonBaoCao.DonHang && dongIds.Contains(x.SourceLineId), cancellationToken: ct);

        return fact.ToLookup(x => donCuaDong[x.SourceLineId], x => x.BusinessDate);
    }
}
