using eCommerce.Inventory;
using eCommerce.Kernel.Money;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Orders;
using eCommerce.Pos;
using eCommerce.Pricing;
using eCommerce.Reporting;
using eCommerce.ShippingHub.Deliveries;
using eCommerce.Tests.Reporting.HaTang;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-002` (`WP-32` lát 2c, `REP-002-arch` §5.5) — job chụp giá vốn vào fact qua cổng <see cref="ICostPriceLookup"/> giả. Hai đường ghi
/// (`ChayAsync` của job, `ChayKhoangAsync` của rebuild) phải cho cùng kết quả. Cổng thật + PostgreSQL: `ReportingCongKyChotHostTests.GiaVon`.
/// </summary>
public class ChupGiaVonTests
{
    private static readonly DateOnly HomNay = new(2026, 9, 15);
    private static readonly DateOnly HomQua = new(2026, 9, 14);
    private static readonly DateTime Luc = new(2026, 9, 15, 10, 0, 0, DateTimeKind.Utc);

    private sealed class Bo
    {
        public RepoBaoCaoGia<RetailBill> HoaDon { get; } = new();
        public RepoBaoCaoGia<RetailBillLine> DongHoaDon { get; } = new();
        public RepoBaoCaoGia<Order> DonHang { get; } = new();
        public RepoBaoCaoGia<OrderLine> DongDonHang { get; } = new();
        public RepoBaoCaoGia<RptFactSalesLine> Fact { get; } = new();
        public RepoBaoCaoGia<RptAggDailySales> Agg { get; } = new();
        public GiaVonGia GiaVon { get; } = new();
        public LogGhi<TongHopBaoCaoService> NhatKy { get; } = new();
        public CongVanDonGia VanDon { get; } = new();
        public TongHopBaoCaoService TongHop { get; }

        public Bo()
        {
            TongHop = new TongHopBaoCaoService(
                HoaDon, DongHoaDon, DonHang, DongDonHang, new RepoBaoCaoGia<InventoryItem>(), new RepoBaoCaoGia<Warehouse>(),
                Fact, Agg, new RepoBaoCaoGia<RptFactInventorySnapshot>(), new RepoBaoCaoGia<RptDimDate>(),
                new RepoBaoCaoGia<RptDimProduct>(), new RepoBaoCaoGia<RptDimStore>(), new RepoBaoCaoGia<RptDimStaff>(),
                new RepoBaoCaoGia<RptWatermark>(), new KhoaBaoCaoGia(), Options.Create(new ReportingOptions()),
                new DongHoBaoCaoGia(Luc), new GuidBaoCaoGia(), new CongKyChotGia(new RepoBaoCaoGia<RepPeriodClose>()), GiaVon,
                new CaiDatBaoCaoGia())
            {
                LazyServiceProvider = new AbpLazyServiceProvider(
                    new ServiceCollection()
                        .AddSingleton<ILoggerFactory>(new NhaMayLog(NhatKy))
                        .AddSingleton<IDeliveredShipmentReader>(VanDon)
                        .BuildServiceProvider())
            };
        }

        /// <summary>Một đơn hàng 100.000 mỗi dòng, tạo, giao và đối soát lúc 10:00 giờ VN của ngày.</summary>
        public Order GieoDon(DateOnly ngay, params string[] sku)
        {
            var don = new Order(Guid.NewGuid(), "DH-2C", "web") { CreationTime = ngay.ToDateTime(new TimeOnly(3, 0), DateTimeKind.Utc) };

            foreach (var x in sku)
            {
                var dong = don.AddLine(Guid.NewGuid(), x, 1, 100_000m);
                typeof(OrderLine).GetProperty(nameof(OrderLine.OrderId))!.SetValue(dong, don.Id);   // bản thật do EF gán
                DongDonHang.Them(dong);
            }

            DonHang.Them(don);
            VanDon.Gieo(don.Id, don.CreationTime);
            return don;
        }

        public void GieoHoaDon(DateOnly ngay, string sku)
        {
            var hoaDon = new RetailBill(Guid.NewGuid(), "HD-2C", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid())
            {
                CreationTime = ngay.ToDateTime(new TimeOnly(3, 0), DateTimeKind.Utc)
            };

            var dong = new RetailBillLine(Guid.NewGuid(), hoaDon.Id, sku, 1m, 100_000m);
            hoaDon.HoanTat([dong], [new RetailBillPayment(Guid.NewGuid(), hoaDon.Id, RetailPaymentMethod.Cash, 100_000m)]);
            HoaDon.Them(hoaDon);
            DongHoaDon.Them(dong);
        }

        public Task ChayAsync(bool quaRebuild, DateOnly ngay)
            => quaRebuild ? TongHop.ChayKhoangAsync(ngay) : TongHop.ChayAsync(ngay, ngay, ghiAnhTonKho: false);

        /// <summary>`(giá vốn, CostMissing)` theo SKU.</summary>
        public (decimal? Gia, bool Thieu) GiaCua(string sku, DateOnly? ngay = null)
        {
            var fact = Assert.Single(Fact.TatCa, x => x.Sku == sku && (ngay is null || x.BusinessDate == ngay));
            return (fact.CostUnitAmount, fact.CostMissing);
        }

        public IEnumerable<string> CanhBao() => NhatKy.Dong
            .Where(x => x.Muc == LogLevel.Warning && !LogMocGiao.La(x.Truong)).Select(x => x.NoiDung);
    }

    // ═════════════════════════ TC-16 / TC-45 / TC-47 ═════════════════════════

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TC16_TC45_TC47_chup_nguyen_gia_da_duyet__khong_tra_duoc_thi_NULL_va_co__0_da_duyet_la_0(bool quaRebuild)
    {
        var bo = new Bo();
        bo.GieoDon(HomNay, "CO-GIA", "CHUA-DUYET", "GIA-0");
        bo.GieoHoaDon(HomNay, "QUAY");
        bo.GiaVon.Gia["CO-GIA"] = (12345.6789m, "VND");
        bo.GiaVon.Gia["GIA-0"] = (0m, "VND");
        bo.GiaVon.Gia["QUAY"] = (70_000m, "VND");

        await bo.ChayAsync(quaRebuild, HomNay);

        Assert.Equal(4, bo.Fact.TatCa.Count);                    // lô N đầu vào ⇒ không mất dòng nào
        Assert.Equal((12345.6789m, false), bo.GiaCua("CO-GIA"));
        Assert.Equal((null, true), bo.GiaCua("CHUA-DUYET"));
        Assert.Equal((0m, false), bo.GiaCua("GIA-0"));
        Assert.Equal((70_000m, false), bo.GiaCua("QUAY"));       // áp cho cả `BanLe`
        Assert.Empty(bo.CanhBao());
    }

    /// <summary>§5.5: một lời gọi cho cả lượt, đầu vào là cặp `(SKU, ngày)` phân biệt; giá của ngày nào vào fact của ngày đó.</summary>
    [Fact]
    public async Task Mot_loi_goi_cho_ca_luot__cap_SKU_ngay_phan_biet__gia_theo_dung_ngay()
    {
        var bo = new Bo();
        bo.GieoDon(HomQua, "A", "B");
        bo.GieoDon(HomNay, "A");
        bo.GieoHoaDon(HomNay, "A");
        bo.GiaVon.TraTheoNgay = (sku, ngay) => sku == "A" ? (ngay == HomQua ? 10m : 20m, "VND") : (30m, "VND");

        await bo.TongHop.ChayAsync(HomQua, HomNay, ghiAnhTonKho: false);

        Assert.Equal([("A", HomQua), ("A", HomNay), ("B", HomQua)], Assert.Single(bo.GiaVon.LoiGoi).Order());
        Assert.Equal((10m, false), bo.GiaCua("A", HomQua));
        Assert.Equal((30m, false), bo.GiaCua("B", HomQua));
        Assert.All(bo.Fact.TatCa.Where(x => x.BusinessDate == HomNay), x => Assert.Equal(20m, x.CostUnitAmount));
        Assert.Equal(2, bo.Fact.TatCa.Count(x => x.BusinessDate == HomNay));
    }

    [Fact]
    public async Task Ngay_khong_co_dong_nao__khong_goi_cong_gia_von()
    {
        var bo = new Bo();

        await bo.TongHop.ChayKhoangAsync(HomNay);

        Assert.Empty(bo.GiaVon.LoiGoi);
    }

    /// <summary>Ghép theo thứ tự mà kết quả thiếu/đảo dòng ⇒ giá vốn của SKU này rơi vào SKU khác: phải nổ trước khi xoá fact.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Cong_tra_thieu_hoac_dao_thu_tu__NEM_truoc_khi_xoa_fact(bool thieu)
    {
        var bo = new Bo();
        bo.GieoDon(HomNay, "A", "B");
        bo.GiaVon.SuaKetQua = ds => thieu ? ds.Skip(1).ToList() : ds.AsEnumerable().Reverse().ToList();

        await Assert.ThrowsAsync<InvalidOperationException>(() => bo.TongHop.ChayKhoangAsync(HomNay));

        Assert.Equal(0, bo.Fact.SoLanGoiXoa + bo.Agg.SoLanGoiXoa + bo.Fact.SoLanChen);
    }

    // ═════════════════════════ TC-63 — khác loại tiền ═════════════════════════

    [Theory]
    [InlineData("USD", "12.5")]
    [InlineData(null, "100")]
    [InlineData("", "100")]
    public async Task TC63_gia_von_khac_VND_hoac_khong_ro_loai_tien__CostMissing__MOT_Warning__ngay_van_duoc_ghi(string? loaiTien, string gia)
    {
        var bo = new Bo();
        bo.GieoDon(HomNay, "NGOAI-TE", "VND");
        bo.GieoHoaDon(HomNay, "NGOAI-TE-2");
        var ngoaiTe = (decimal.Parse(gia, System.Globalization.CultureInfo.InvariantCulture), loaiTien);
        bo.GiaVon.Gia["NGOAI-TE"] = ngoaiTe;
        bo.GiaVon.Gia["NGOAI-TE-2"] = ngoaiTe;
        bo.GiaVon.Gia["VND"] = (500m, "vnd");

        await bo.TongHop.ChayKhoangAsync(HomNay);

        Assert.Equal((null, true), bo.GiaCua("NGOAI-TE"));
        Assert.Equal((null, true), bo.GiaCua("NGOAI-TE-2"));
        Assert.Equal((500m, false), bo.GiaCua("VND"));
        Assert.Equal(300_000m, bo.Agg.TatCa.Sum(x => x.Revenue));

        Assert.Single(bo.CanhBao());   // gom theo ngày, không phải mỗi dòng một log
        Assert.Equal((2, HomNay), bo.NhatKy.Dong.Where(x => x.Muc == LogLevel.Warning && !LogMocGiao.La(x.Truong))
            .Select(x => ((int)x.Truong["SoDong"]!, (DateOnly)x.Truong["Ngay"]!)).Single());
    }

    // ═════════════════════════ TC-25 / TC-36 / TC-84 — số đã chụp là bất biến ═════════════════════════

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TC25_TC36_TC84_tong_hop_lai_giu_gia_da_chup__dong_thieu_thi_tra_lai(bool quaRebuild)
    {
        var bo = new Bo();
        bo.GieoDon(HomNay, "DA-CHUP", "GIA-0", "DUYET-MUON");
        bo.GiaVon.Gia["DA-CHUP"] = (100m, "VND");
        bo.GiaVon.Gia["GIA-0"] = (0m, "VND");
        await bo.ChayAsync(quaRebuild, HomNay);

        // Sau ngày bán: bảng giá vốn bị sửa, và dòng còn thiếu mới được duyệt.
        bo.GiaVon.Gia["DA-CHUP"] = (120m, "VND");
        bo.GiaVon.Gia["GIA-0"] = (999m, "VND");
        bo.GiaVon.Gia["DUYET-MUON"] = (120m, "VND");
        bo.GiaVon.LoiGoi.Clear();
        await bo.ChayAsync(quaRebuild, HomNay);

        Assert.Equal((100m, false), bo.GiaCua("DA-CHUP"));
        Assert.Equal((0m, false), bo.GiaCua("GIA-0"));
        Assert.Equal((120m, false), bo.GiaCua("DUYET-MUON"));
        Assert.Equal([("DUYET-MUON", HomNay)], Assert.Single(bo.GiaVon.LoiGoi));   // dòng đã chụp không tra lại

        // Giá vốn kỳ tính từ fact nên cũng không đổi theo bảng giá mới.
        var giaVonKy = TinhLaiGop.GiaVon(
            bo.Fact.TatCa.Select(x => new NhomGiaVon(x.Quantity, x.CostUnitAmount, 1)), new RoundHalfAwayFromZeroPolicy());
        Assert.Equal(Money.Vnd(220m), giaVonKy);
    }

    /// <summary>Một lượt trải nhiều ngày: số đã chụp của MỌI ngày trong khoảng được giữ, không chỉ ngày đầu hoặc ngày cuối.</summary>
    [Fact]
    public async Task TC25_TC84_ghi_lai_NHIEU_ngay_trong_mot_luot__ngay_nao_cung_giu_gia_da_chup()
    {
        var bo = new Bo();
        bo.GieoDon(HomQua, "A");
        bo.GieoDon(HomNay, "B");
        bo.GiaVon.Gia["A"] = (100m, "VND");
        bo.GiaVon.Gia["B"] = (200m, "VND");
        await bo.TongHop.ChayAsync(HomQua, HomNay, ghiAnhTonKho: false);

        bo.GiaVon.Gia["A"] = (120m, "VND");
        bo.GiaVon.Gia["B"] = (240m, "VND");
        bo.GiaVon.LoiGoi.Clear();
        await bo.TongHop.ChayAsync(HomQua, HomNay, ghiAnhTonKho: false);

        Assert.Equal((100m, false), bo.GiaCua("A", HomQua));
        Assert.Equal((200m, false), bo.GiaCua("B", HomNay));
        Assert.Empty(bo.GiaVon.LoiGoi);
    }

    /// <summary>§5.5: chỉ dùng lại số đã chụp của CÙNG ngày; dòng chuyển sang ngày khác thì lấy giá của ngày đó.</summary>
    [Fact]
    public async Task Fact_cu_o_ngay_khac__khong_dung_lai_gia_da_chup()
    {
        var bo = new Bo();
        var don = bo.GieoDon(HomQua, "A");
        bo.GieoDon(HomQua, "B");   // ở lại hôm qua, để khoảng đọc số đã chụp của lượt sau còn phủ ngày cũ của "A"
        bo.GiaVon.TraTheoNgay = (_, ngay) => (ngay == HomQua ? 10m : 20m, "VND");
        await bo.TongHop.ChayKhoangAsync(HomQua);

        // Mốc giao của đơn chuyển sang hôm nay.
        bo.VanDon.Bo(don.Id);
        bo.VanDon.Gieo(don.Id, HomNay.ToDateTime(new TimeOnly(3, 0), DateTimeKind.Utc));
        await bo.TongHop.ChayAsync(HomQua, HomNay, ghiAnhTonKho: false);

        Assert.Equal((20m, false), bo.GiaCua("A", HomNay));
        Assert.Equal((10m, false), bo.GiaCua("B", HomQua));
        Assert.Equal(2, bo.Fact.TatCa.Count);
    }

    // ═════════════════════════ TC-77 — phần phí của ô ═════════════════════════

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TC77_tong_hop_hai_lan__nam_so_phi_cua_o_khong_doi(bool quaRebuild)
    {
        var bo = new Bo();
        var san = bo.GieoDon(HomNay, "A");
        san.ChannelShopId = Guid.NewGuid();
        san.ChannelFeeAmount = 1234.5678m;
        bo.GieoDon(HomNay, "B").DatVanChuyen(phiShipThucTe: 15_000m);
        bo.GieoDon(HomNay, "D").ChannelShopId = Guid.NewGuid();   // đơn sàn chưa có số phí nào
        bo.GieoHoaDon(HomNay, "C");

        List<(NguonBaoCao, decimal?, decimal?, int?, int?, int?)> Phi() => bo.Agg.TatCa
            .OrderBy(x => x.Nguon)
            .Select(x => (x.Nguon, x.ChannelFeeAmount, x.ShippingFeeActualAmount, x.SettlementPendingCount, x.ShippingFeeMissingCount,
                x.ChannelFeeMissingCount))
            .ToList();

        await bo.ChayAsync(quaRebuild, HomNay);
        var lanMot = Phi();
        await bo.ChayAsync(quaRebuild, HomNay);

        Assert.Equal(
            [(NguonBaoCao.BanLe, 0m, 0m, 0, 0, 0), (NguonBaoCao.DonHang, 1234.57m, 15_000m, 1, 2, 1)],
            lanMot);
        Assert.Equal(lanMot, Phi());
    }
}
