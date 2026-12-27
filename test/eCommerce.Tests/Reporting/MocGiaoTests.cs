using eCommerce.Inventory;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Orders;
using eCommerce.Pos;
using eCommerce.Reporting;
using eCommerce.ShippingHub.Deliveries;
using eCommerce.Tests.Reporting.HaTang;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-002` lát 2d2b (`REP-002-arch` §5.2, §5.4) — nguồn `DonHang` theo mốc giao trên repo và cổng giả: đơn mầm, bao đóng S, hai
/// `Warning`. PostgreSQL thật, worker và cờ thật: `ReportingCongKyChotHostTests.MocGiao`.
/// </summary>
public class MocGiaoTests
{
    private static readonly DateOnly HomNay = new(2026, 12, 6);
    private static readonly DateTime Luc = new(2026, 12, 6, 1, 0, 0, DateTimeKind.Utc);   // 08:00 giờ VN

    private static DateOnly Ngay(int thang, int ngay) => new(2026, thang, ngay);

    private static DateTime MuoiGio(DateOnly ngay) => ngay.ToDateTime(new TimeOnly(3, 0), DateTimeKind.Utc);

    private sealed class Bo
    {
        public RepoBaoCaoGia<Order> DonHang { get; } = new();
        public RepoBaoCaoGia<OrderLine> DongDonHang { get; } = new();
        public RepoBaoCaoGia<RptFactSalesLine> Fact { get; } = new();
        public RepoBaoCaoGia<RptAggDailySales> Agg { get; } = new();
        public RepoBaoCaoGia<RptWatermark> Moc { get; } = new();
        public RepoBaoCaoGia<RepPeriodClose> KyChot { get; } = new();
        public CongVanDonGia VanDon { get; } = new();
        public ReportingOptions TuyChon { get; } = new();
        public LogGhi<TongHopBaoCaoService> NhatKy { get; } = new();
        public TongHopBaoCaoService TongHop { get; }

        public Bo(bool coCong = true)
        {
            var dichVu = new ServiceCollection().AddSingleton<ILoggerFactory>(new NhaMayLog(NhatKy));

            if (coCong)
            {
                dichVu.AddSingleton<IDeliveredShipmentReader>(VanDon);
            }

            TongHop = new TongHopBaoCaoService(
                new RepoBaoCaoGia<RetailBill>(), new RepoBaoCaoGia<RetailBillLine>(), DonHang, DongDonHang,
                new RepoBaoCaoGia<InventoryItem>(), new RepoBaoCaoGia<Warehouse>(), Fact, Agg,
                new RepoBaoCaoGia<RptFactInventorySnapshot>(), new RepoBaoCaoGia<RptDimDate>(), new RepoBaoCaoGia<RptDimProduct>(),
                new RepoBaoCaoGia<RptDimStore>(), new RepoBaoCaoGia<RptDimStaff>(), Moc, new KhoaBaoCaoGia(), Options.Create(TuyChon),
                new DongHoBaoCaoGia(Luc), new GuidBaoCaoGia(), new CongKyChotGia(KyChot), new GiaVonGia(), new CaiDatBaoCaoGia())
            {
                LazyServiceProvider = new AbpLazyServiceProvider(dichVu.BuildServiceProvider())
            };

            foreach (var nguon in new[] { NguonBaoCao.BanLe, NguonBaoCao.DonHang })
            {
                var moc = new RptWatermark(Guid.NewGuid(), nguon);
                moc.GhiNhan(HomNay, Luc.AddDays(-1), 0);
                Moc.Them(moc);
            }
        }

        public Order GieoDon(DateOnly ngayTao, DateOnly? giao = null, DateOnly? xacNhan = null)
        {
            var don = new Order(Guid.NewGuid(), "DH-2D2B", "web") { CreationTime = MuoiGio(ngayTao) };
            var dong = don.AddLine(Guid.NewGuid(), "SKU-DON", 1, 100_000m);
            typeof(OrderLine).GetProperty(nameof(OrderLine.OrderId))!.SetValue(dong, don.Id);
            DongDonHang.Them(dong);
            DonHang.Them(don);

            if (giao is { } g)
            {
                VanDon.Gieo(don.Id, MuoiGio(g), MuoiGio(xacNhan ?? g));
            }

            return don;
        }

        public void ChotKy(DateOnly tu, DateOnly den)
        {
            var ky = new RepPeriodClose(Guid.NewGuid(), tu, den, "Lý do đóng kỳ đủ dài", "ky-" + Guid.NewGuid());
            ky.BatDauChot(Guid.NewGuid(), "Lý do đóng kỳ đủ dài");
            ky.Chot(new string('a', 64), Guid.NewGuid(), Luc);
            KyChot.Them(ky);
        }

        public Task<KetQuaLuotTongHop> TuDongAsync() => TongHop.ChayLuotAsync(null, null, ghiAnhTonKho: false);

        public decimal DoanhThu(DateOnly ngay)
            => Agg.TatCa.Where(x => x.BusinessDate == ngay && x.Nguon == NguonBaoCao.DonHang).Sum(x => x.Revenue);

        /// <summary>`SoDon` của từng `Warning` một loại, theo thứ tự lượt.</summary>
        public List<int> SoDon(string loai)
            => NhatKy.Dong.Where(x => x.Muc == LogLevel.Warning && x.NoiDung.Contains(loai, StringComparison.Ordinal))
                .Select(x => Convert.ToInt32(x.Truong["SoDon"])).ToList();
    }

    private static void ChuyenDelivered(Order don, DateTime luc)
    {
        foreach (var buoc in new[]
                 {
                     FulfillmentStatus.Confirmed, FulfillmentStatus.Packing, FulfillmentStatus.AwaitingPickup,
                     FulfillmentStatus.OutForDelivery, FulfillmentStatus.Delivered
                 })
        {
            don.ChuyenThucHien(buoc, StatusActorType.Staff, Guid.NewGuid(), "XacNhanDon", occurredAtUtc: luc);
        }
    }

    // ═════════════════════════ Cờ ═════════════════════════

    [Theory]
    [InlineData(null, true)]
    [InlineData("true", true)]
    [InlineData("false", false)]
    public void D700_thieu_cau_hinh_la_BAT(string? giaTri, bool mongDoi)
    {
        var cauHinh = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Reporting:GioLechUtc"] = "7", ["Reporting:DonHangTheoMocGiao"] = giaTri }
                .Where(x => x.Value is not null))
            .Build();

        Assert.Equal(mongDoi, cauHinh.GetSection("Reporting").Get<ReportingOptions>()!.DonHangTheoMocGiao);
    }

    /// <summary>Rơi về ngày tạo đơn khi thiếu cổng là báo cáo sai cách tính mà không ai biết.</summary>
    [Fact]
    public async Task Co_bat_ma_khong_co_cong_van_don__nem__khong_tinh_theo_ngay_tao()
    {
        var bo = new Bo(coCong: false);
        bo.GieoDon(HomNay);

        await Assert.ThrowsAsync<InvalidOperationException>(bo.TuDongAsync);
        Assert.Empty(bo.Fact.TatCa);
    }

    // ═════════════════════════ Đơn mầm và ô ═════════════════════════

    [Fact]
    public async Task Luot_tu_dong__o_theo_moc_giao_ngoai_cua_so__don_chua_giao_khong_vao()
    {
        var bo = new Bo();
        var don = bo.GieoDon(Ngay(11, 20), giao: Ngay(11, 28), xacNhan: Ngay(12, 5));   // chỉ mốc xác nhận nằm trong ba ngày
        bo.GieoDon(HomNay);                                                                // chưa giao

        var kq = await bo.TuDongAsync();

        var fact = Assert.Single(bo.Fact.TatCa);
        Assert.Equal((don.Id, Ngay(11, 28), MuoiGio(Ngay(11, 28))), (fact.DocumentId, fact.BusinessDate, fact.OccurredAtUtc));
        Assert.Equal((Ngay(11, 28), Ngay(11, 28), 1, 1), (kq.NgayGhiDau, kq.NgayGhiCuoi, kq.SoOGhi, kq.SoDongGhi));
        Assert.Equal((Ngay(12, 4), HomNay), (kq.Dto.TuNgay, kq.Dto.DenNgay));
    }

    /// <summary>Mọi trang đều được đọc, con trỏ đi giữa các vận đơn cùng mốc xác nhận.</summary>
    [Fact]
    public async Task Don_mam_nhieu_trang__khong_sot_don()
    {
        var bo = new Bo();
        bo.VanDon.TranTrang = 2;

        for (var i = 0; i < 5; i++)
        {
            bo.GieoDon(Ngay(12, 1), giao: Ngay(12, 5));
        }

        await bo.TuDongAsync();

        Assert.Equal(500_000m, bo.DoanhThu(Ngay(12, 5)));
        Assert.True(bo.VanDon.SoTrangDaDoc >= 3);
    }

    /// <summary>TC-42 ⑩: ô được tính lại phải gồm cả đơn đã có ở ô đó, không chỉ đơn vừa nhặt.</summary>
    [Fact]
    public async Task TC42_10_o_duoc_tinh_lai_du_ca_don_cu_lan_don_moi()
    {
        var bo = new Bo();
        bo.GieoDon(Ngay(11, 25), giao: Ngay(11, 30));
        await bo.TongHop.ChayKhoangAsync(Ngay(11, 30));
        bo.GieoDon(Ngay(11, 25), giao: Ngay(11, 30), xacNhan: Ngay(12, 5));

        await bo.TuDongAsync();

        Assert.Equal(200_000m, bo.DoanhThu(Ngay(11, 30)));
    }

    /// <summary>TC-42 ⑨: tính lại ngày xác nhận không ghi lại dòng đã nằm ở kỳ đã chốt, và nói ra bằng đúng một log `Information`.</summary>
    [Fact]
    public async Task TC42_9_fact_o_ky_da_chot__tinh_lai_ngay_xac_nhan_giu_nguyen__dung_mot_log_Information()
    {
        var bo = new Bo();
        bo.GieoDon(Ngay(11, 28), giao: Ngay(11, 30), xacNhan: Ngay(12, 1));
        await bo.TongHop.ChayKhoangAsync(Ngay(11, 30));
        var fact = Assert.Single(bo.Fact.TatCa);
        bo.ChotKy(Ngay(11, 1), Ngay(11, 30));

        await bo.TongHop.ChayKhoangAsync(Ngay(12, 1));

        Assert.Same(fact, Assert.Single(bo.Fact.TatCa));
        Assert.Equal(Ngay(11, 30), fact.BusinessDate);
        Assert.Single(bo.NhatKy.Dong, x => x.Muc == LogLevel.Information && x.Truong.ContainsKey("OGiuNguyen"));
    }

    /// <summary>Đỏ nếu đơn mầm lọc đơn huỷ: ô 01/12 không vào lượt và dòng của đơn huỷ ở lại doanh thu.</summary>
    [Fact]
    public async Task TC44_3_don_da_co_fact_bi_huy__o_ngoai_cua_so_duoc_tinh_lai()
    {
        var bo = new Bo();
        var don = bo.GieoDon(Ngay(11, 28), giao: Ngay(12, 1), xacNhan: Ngay(12, 5));
        await bo.TongHop.ChayKhoangAsync(Ngay(12, 1));
        Assert.Equal(100_000m, bo.DoanhThu(Ngay(12, 1)));
        typeof(Order).GetProperty(nameof(Order.IsCancelled))!.SetValue(don, true);

        var kq = await bo.TuDongAsync();

        Assert.Equal((Ngay(12, 1), Ngay(12, 1), 1, 0), (kq.NgayGhiDau, kq.NgayGhiCuoi, kq.SoOGhi, kq.SoDongGhi));
        Assert.Empty(bo.Fact.TatCa);
        Assert.Empty(bo.Agg.TatCa);
    }

    // ═════════════════════════ TC-83 (b) (d) — cửa sổ đơn mầm gồm cả ngày đã chốt ═════════════════════════

    [Fact]
    public async Task TC83_b_don_giao_va_doi_soat_trong_ky_da_chot__chua_co_fact__luot_tu_dong_nem_0011__khong_ghi()
    {
        var bo = new Bo();
        bo.ChotKy(Ngay(11, 1), Ngay(12, 5));
        bo.GieoDon(Ngay(12, 1), giao: Ngay(12, 5));

        var loi = await Assert.ThrowsAsync<BusinessException>(bo.TuDongAsync);

        Assert.Equal(ReportingErrorCodes.KyDaChot, loi.Code);
        Assert.Equal(0, bo.Fact.SoLanGoiXoa + bo.Agg.SoLanGoiXoa + bo.Fact.SoLanChen);
    }

    [Fact]
    public async Task TC83_d_don_da_co_fact_trong_ky_da_chot__luot_tu_dong_khong_0011__fact_giu_nguyen()
    {
        var bo = new Bo();
        bo.GieoDon(Ngay(12, 1), giao: Ngay(12, 4), xacNhan: Ngay(12, 5));
        await bo.TuDongAsync();
        var fact = Assert.Single(bo.Fact.TatCa);
        bo.ChotKy(Ngay(11, 1), Ngay(12, 5));

        var kq = await bo.TuDongAsync();

        Assert.Equal(0, kq.SoOGhi);
        Assert.Same(fact, Assert.Single(bo.Fact.TatCa));
    }

    // ═════════════════════════ TC-97, TC-98 — hai `Warning` mỗi lượt ═════════════════════════

    [Fact]
    public async Task TC97_don_chua_Delivered_van_co_doanh_thu__dem_ca_khi_o_giong_het__don_huy_khong_dem()
    {
        var bo = new Bo();
        bo.GieoDon(Ngay(12, 1), giao: Ngay(12, 5));   // trục giao hàng còn `Pending`
        var daGiao = bo.GieoDon(Ngay(12, 1), giao: Ngay(12, 5));
        ChuyenDelivered(daGiao, MuoiGio(Ngay(12, 5)));
        var huy = bo.GieoDon(Ngay(12, 1), giao: Ngay(12, 5));
        typeof(Order).GetProperty(nameof(Order.IsCancelled))!.SetValue(huy, true);

        await bo.TuDongAsync();
        var lan2 = await bo.TuDongAsync();

        Assert.Equal(0, lan2.SoOGhi);
        Assert.Equal(200_000m, bo.DoanhThu(Ngay(12, 5)));
        Assert.Equal([1, 1], bo.SoDon(LogMocGiao.ChuaDelivered));
    }

    [Fact]
    public async Task TC98_don_Delivered_khong_van_don__0_fact__dem_dung_cua_so__0_van_log__don_huy_va_don_da_co_van_don_khong_dem()
    {
        var bo = new Bo();
        ChuyenDelivered(bo.GieoDon(Ngay(12, 1), giao: Ngay(12, 1)), MuoiGio(Ngay(12, 5)));   // ② vận đơn xác nhận trước cửa sổ
        ChuyenDelivered(bo.GieoDon(Ngay(12, 1)), MuoiGio(Ngay(12, 3)));                       // chuyển `Delivered` trước cửa sổ
        var huy = bo.GieoDon(Ngay(12, 1));
        ChuyenDelivered(huy, MuoiGio(Ngay(12, 5)));
        typeof(Order).GetProperty(nameof(Order.IsCancelled))!.SetValue(huy, true);
        await bo.TuDongAsync();

        ChuyenDelivered(bo.GieoDon(Ngay(12, 1)), MuoiGio(Ngay(12, 5)));                       // ①
        await bo.TuDongAsync();
        await bo.TongHop.ChayKhoangAsync(Ngay(12, 5));
        await bo.TongHop.ChayKhoangAsync(HomNay);

        Assert.Equal([0, 1, 1, 0], bo.SoDon(LogMocGiao.KhongVanDon));
        Assert.Equal([0, 0, 0, 0], bo.SoDon(LogMocGiao.ChuaDelivered));
        Assert.Empty(bo.Fact.TatCa);
    }

    [Fact]
    public async Task Co_tat__khong_log_cau_nao_trong_hai_cau__don_vao_theo_ngay_tao()
    {
        var bo = new Bo { TuyChon = { DonHangTheoMocGiao = false } };
        ChuyenDelivered(bo.GieoDon(Ngay(12, 5)), MuoiGio(Ngay(12, 5)));

        await bo.TuDongAsync();

        Assert.Equal(100_000m, bo.DoanhThu(Ngay(12, 5)));
        Assert.DoesNotContain(bo.NhatKy.Dong, x => x.Muc == LogLevel.Warning);
        Assert.Equal(0, bo.VanDon.SoTrangDaDoc);
    }
}
