using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Orders;
using eCommerce.Reporting;
using eCommerce.ShippingHub.Deliveries;
using eCommerce.Tests.Reporting.HaTang;
using Microsoft.Extensions.Logging;

namespace eCommerce.Tests.Reporting;

/// <summary>`REP-002` lát 2d1 — `BoNapDon` (`REP-002-arch` §5.4 `NapDon`) trên cổng và repo giả.</summary>
public class BoNapDonTests
{
    private static readonly DateOnly Ngay28 = new(2026, 11, 28);
    private static readonly DateOnly Ngay29 = new(2026, 11, 29);
    private static readonly DateOnly Ngay30 = new(2026, 11, 30);

    private static DateTime Trua(DateOnly ngay) => ngay.ToDateTime(new TimeOnly(5, 0), DateTimeKind.Utc);

    private sealed class CongGia : IDeliveredShipmentReader
    {
        public List<DeliveredShipmentDto> VanDon { get; } = [];

        public List<int> Lo { get; } = [];

        public Task<DeliveredShipmentPageDto> GetPageAsync(GetDeliveredShipmentPageInput input, CancellationToken ct = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<DeliveredShipmentDto>> GetByOrderIdsAsync(IReadOnlyCollection<Guid> orderIds, CancellationToken ct = default)
        {
            Assert.InRange(orderIds.Count, 1, 1000);
            Assert.Equal(orderIds.Count, orderIds.Distinct().Count());
            Lo.Add(orderIds.Count);

            return Task.FromResult<IReadOnlyList<DeliveredShipmentDto>>(VanDon.Where(x => orderIds.Contains(x.OrderId)).ToList());
        }
    }

    private sealed class Bo
    {
        public CongGia Cong { get; } = new();
        public RepoBaoCaoGia<Order> DonHang { get; } = new();
        public RepoBaoCaoGia<OrderLine> DongDon { get; } = new();
        public RepoBaoCaoGia<RptFactSalesLine> Fact { get; } = new();
        public LogGhi<BoNapDon> Log { get; } = new();
        public BoNapDon Nap { get; }

        public Bo() => Nap = new BoNapDon(Cong, DonHang, DongDon, Fact, Log);

        public (Order Don, OrderLine Dong) GieoDon(bool daHuy = false)
        {
            var don = new Order(Guid.NewGuid(), "DH-2D1", "web");
            var dong = don.AddLine(Guid.NewGuid(), "SKU-2D1", 1, 100_000m);
            typeof(OrderLine).GetProperty(nameof(OrderLine.OrderId))!.SetValue(dong, don.Id);   // bản thật do EF gán
            typeof(Order).GetProperty(nameof(Order.IsCancelled))!.SetValue(don, daHuy);
            DongDon.Them(dong);
            DonHang.Them(don);
            return (don, dong);
        }

        public DeliveredShipmentDto GieoVanDon(Guid orderId, DateOnly giao, DateOnly xacNhan, Guid? id = null)
        {
            var vanDon = new DeliveredShipmentDto
            {
                ShipmentId = id ?? Guid.NewGuid(), OrderId = orderId, DeliveryEventAtUtc = Trua(giao), ConfirmedAtUtc = Trua(xacNhan)
            };
            Cong.VanDon.Add(vanDon);
            return vanDon;
        }

        public void GieoFact(Guid orderId, Guid lineId, DateOnly ngay, NguonBaoCao nguon = NguonBaoCao.DonHang)
            => Fact.Them(RptFactSalesLine.TuSuKien(Guid.NewGuid(), new DongSuKienBanHang(
                ngay, nguon, orderId, lineId, "DH-2D1", null, null, null, "SKU-2D1", null, 1m, 100_000m, 0m, 100_000m, null, 0m,
                Trua(ngay))));
    }

    [Fact]
    public async Task Tap_rong__khong_goi_cong()
    {
        var bo = new Bo();

        Assert.Empty(await bo.Nap.NapDonAsync([]));
        Assert.Empty(bo.Cong.Lo);
    }

    [Fact]
    public async Task Don_1001__hai_lo__id_trung_chi_hoi_mot_lan()
    {
        var bo = new Bo();
        var ids = Enumerable.Range(0, 1001).Select(_ => bo.GieoDon().Don.Id).ToList();

        var kq = await bo.Nap.NapDonAsync(ids.Concat(ids.Take(5)));

        Assert.Equal([1000, 1], bo.Cong.Lo);
        Assert.Equal(ids.Order(), kq.Select(x => x.OrderId).Order());
    }

    [Fact]
    public async Task Kem_don_huy_dong_don_va_ngay_fact_cua_dung_nguon_DonHang()
    {
        var bo = new Bo();
        var (don, dong) = bo.GieoDon(daHuy: true);
        bo.GieoFact(don.Id, dong.Id, Ngay28);
        bo.GieoFact(Guid.NewGuid(), dong.Id, Ngay29, NguonBaoCao.BanLe);
        var (khac, _) = bo.GieoDon();

        var kq = await bo.Nap.NapDonAsync([don.Id, khac.Id, Guid.NewGuid()]);

        var mot = Assert.Single(kq, x => x.OrderId == don.Id);
        Assert.True(mot.DaHuy);
        Assert.Null(mot.VanDon);
        Assert.Equal(dong.Id, Assert.Single(mot.Dong).Id);
        Assert.Equal([Ngay28], mot.NgayCu);
        Assert.Empty(Assert.Single(kq, x => x.OrderId == khac.Id).NgayCu);
        Assert.Equal(2, kq.Count);   // id không có đơn thì vắng mặt
    }

    [Theory]
    [InlineData("22222222-0000-0000-0000-000000000000", "11111111-0000-0000-0000-000000000000", 29, 30)]   // xác nhận sớm hơn thắng dù id lớn hơn
    [InlineData("11111111-0000-0000-0000-000000000000", "22222222-0000-0000-0000-000000000000", 30, 30)]   // trùng lúc xác nhận: id nhỏ hơn
    public async Task Hai_van_don__chon_ConfirmedAtUtc_roi_ShipmentId_nho_nhat__log_Warning(string thang, string thua, int ngayThang, int ngayThua)
    {
        var bo = new Bo();
        var (don, _) = bo.GieoDon();
        // Vận đơn thua có mốc giao SỚM hơn: chọn theo mốc giao thay vì `ConfirmedAtUtc` là sai.
        bo.GieoVanDon(don.Id, Ngay28, new DateOnly(2026, 11, ngayThua), Guid.Parse(thua));
        bo.GieoVanDon(don.Id, Ngay29, new DateOnly(2026, 11, ngayThang), Guid.Parse(thang));

        var kq = Assert.Single(await bo.Nap.NapDonAsync([don.Id]));

        Assert.Equal(new MocVanDon(Trua(Ngay29), Trua(new DateOnly(2026, 11, ngayThang))), kq.VanDon);
        var canhBao = Assert.Single(bo.Log.Dong, x => x.Muc == LogLevel.Warning);
        Assert.Equal(2, canhBao.Truong["SoVanDon"]);
        Assert.Equal(Guid.Parse(thang), canhBao.Truong["ShipmentId"]);
    }

    [Fact]
    public async Task Hai_don__moi_don_lay_dung_van_don_dong_va_ngay_fact_cua_minh__mot_van_don_khong_Warning()
    {
        var bo = new Bo();
        var (a, dongA) = bo.GieoDon();
        var (b, dongB) = bo.GieoDon();
        bo.GieoVanDon(a.Id, Ngay28, Ngay29);
        bo.GieoVanDon(b.Id, Ngay29, Ngay30);
        bo.GieoFact(a.Id, dongA.Id, Ngay28);
        bo.GieoFact(b.Id, dongB.Id, Ngay29);

        var kq = (await bo.Nap.NapDonAsync([a.Id, b.Id])).ToDictionary(x => x.OrderId);

        Assert.Equal(new MocVanDon(Trua(Ngay28), Trua(Ngay29)), kq[a.Id].VanDon);
        Assert.Equal(new MocVanDon(Trua(Ngay29), Trua(Ngay30)), kq[b.Id].VanDon);
        Assert.Equal(dongA.Id, Assert.Single(kq[a.Id].Dong).Id);
        Assert.Equal(dongB.Id, Assert.Single(kq[b.Id].Dong).Id);
        Assert.Equal([Ngay28], kq[a.Id].NgayCu);
        Assert.Equal([Ngay29], kq[b.Id].NgayCu);
        Assert.DoesNotContain(bo.Log.Dong, x => x.Muc == LogLevel.Warning);
    }

    [Fact]
    public async Task Nhieu_dong_co_fact__ngay_cu_khong_trung_va_tang_dan()
    {
        var bo = new Bo();
        var (don, dong1) = bo.GieoDon();
        var them = new[] { Ngay30, Ngay28 }.Select(ngay =>
        {
            // `AddLine` gộp theo SKU ⇒ mỗi dòng một SKU riêng.
            var dong = don.AddLine(Guid.NewGuid(), $"SKU-2D1-{ngay.Day}", 1, 100_000m);
            typeof(OrderLine).GetProperty(nameof(OrderLine.OrderId))!.SetValue(dong, don.Id);
            bo.DongDon.Them(dong);
            return (dong, ngay);
        }).ToList();
        bo.GieoFact(don.Id, dong1.Id, Ngay30);
        them.ForEach(x => bo.GieoFact(don.Id, x.dong.Id, x.ngay));

        var kq = Assert.Single(await bo.Nap.NapDonAsync([don.Id]));

        Assert.Equal(3, kq.Dong.Count);
        Assert.Equal([Ngay28, Ngay30], kq.NgayCu);
    }

    /// <summary>Cả hai cửa sổ ngày đều nhặt đơn, nhưng đơn chỉ vào một ô vì mốc luôn lấy từ toàn bộ vận đơn của đơn.</summary>
    [Fact]
    public async Task Don_co_van_don_da_giao_o_hai_ngay__vao_dung_mot_o()
    {
        var bo = new Bo();
        var (don, _) = bo.GieoDon();
        bo.GieoVanDon(don.Id, Ngay29, Ngay29);
        bo.GieoVanDon(don.Id, Ngay30, Ngay30);

        var kq = await BaoDongNgay.TinhAsync<DonDaNap>(
            [Ngay29, Ngay30],
            [],
            ngay => bo.Nap.NapDonAsync(bo.Cong.VanDon.Where(x => NgayKinhDoanh.TuUtc(x.DeliveryEventAtUtc) == ngay).Select(x => x.OrderId)),
            [],
            7);

        var o = Assert.Single(kq.DonTheoNgay);
        Assert.Equal(Ngay29, o.Key);
        Assert.Equal(don.Id, Assert.Single(o.Value).OrderId);
    }
}
