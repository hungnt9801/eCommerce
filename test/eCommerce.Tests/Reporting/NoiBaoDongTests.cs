using eCommerce.Inventory;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Orders;
using eCommerce.Pos;
using eCommerce.Reporting;
using eCommerce.Tests.Reporting.HaTang;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-002` lát 2d2a (`REP-002-arch` §5.4) — bao đóng S đã nối vào job, đơn vẫn theo ngày tạo, gồm nhánh `GiuOMo` (`D-707`,
/// TC-99 ⑫ ⑬) trên fact gieo sẵn. Ghim cờ `DonHangTheoMocGiao = false` (K5) và KHÔNG đăng ký cổng vận đơn: cờ tắt mà gọi cổng thì đỏ. Đối chiếu (TC-99 ⑭) và PostgreSQL thật: `ReportingCongKyChotHostTests.BaoDong`.
/// </summary>
public class NoiBaoDongTests
{
    private static readonly DateOnly HomNay = new(2026, 12, 6);
    private static readonly DateTime Luc = new(2026, 12, 6, 1, 0, 0, DateTimeKind.Utc);   // 08:00 giờ VN

    private static DateOnly Ngay(int thang, int ngay) => new(2026, thang, ngay);

    private static DateTime MuoiGio(DateOnly ngay) => ngay.ToDateTime(new TimeOnly(3, 0), DateTimeKind.Utc);

    private static KyDaChot Ky(DateOnly tu, DateOnly den) => new(Guid.NewGuid(), tu, den, Luc);

    // ═════════════════════════ Hàm thuần ═════════════════════════

    [Fact]
    public void D707_moc_theo_ngay_tao__ngay_tao_da_chot__fact_o_ngay_mo__GiuOMo_tai_ngay_fact()
    {
        var kq = XepNgayGhiNhan.Tinh(MocVanDon.TuNgayTao(MuoiGio(Ngay(11, 28))), Ngay(12, 5), [Ky(Ngay(11, 1), Ngay(11, 30))], 7);

        Assert.Equal(new KetQuaXepNgay(LoaiXepNgay.GiuOMo, Ngay(12, 5)), kq);
        Assert.Equal(5, (int)LoaiXepNgay.GiuOMo);
    }

    [Fact]
    public void D707_khong_co_fact_hoac_moc_cua_van_don__van_BiKyChotChan()
    {
        KyDaChot[] ky = [Ky(Ngay(11, 1), Ngay(11, 30))];
        var luc = MuoiGio(Ngay(11, 28));

        Assert.Equal(LoaiXepNgay.BiKyChotChan, XepNgayGhiNhan.Tinh(MocVanDon.TuNgayTao(luc), null, ky, 7).Loai);
        Assert.Equal(LoaiXepNgay.BiKyChotChan, XepNgayGhiNhan.Tinh(new MocVanDon(luc, luc), Ngay(12, 5), ky, 7).Loai);
    }

    [Fact]
    public void Xep_don_co_fact_o_hai_ngay__ngay_da_chot_quyet_dinh()
    {
        var don = new DonCanXep(
            Guid.NewGuid(), false, MocVanDon.TuNgayTao(MuoiGio(Ngay(12, 3))), [Ngay(10, 5), Ngay(11, 5)]);

        Assert.Equal(
            new KetQuaXepNgay(LoaiXepNgay.GiuNguyen, Ngay(11, 5)),
            BaoDongNgay.Xep(don, [Ky(Ngay(11, 1), Ngay(11, 30))], 7));
    }

    // ═════════════════════════ Job trên repo giả ═════════════════════════

    private sealed class Bo
    {
        public RepoBaoCaoGia<RetailBill> HoaDon { get; } = new();
        public RepoBaoCaoGia<RetailBillLine> DongHoaDon { get; } = new();
        public RepoBaoCaoGia<Order> DonHang { get; } = new();
        public RepoBaoCaoGia<OrderLine> DongDonHang { get; } = new();
        public RepoBaoCaoGia<RptFactSalesLine> Fact { get; } = new();
        public RepoBaoCaoGia<RptAggDailySales> Agg { get; } = new();
        public RepoBaoCaoGia<RptWatermark> Moc { get; } = new();
        public RepoBaoCaoGia<RepPeriodClose> KyChot { get; } = new();
        public DongHoBaoCaoGia DongHo { get; } = new(Luc);
        public LogGhi<TongHopBaoCaoService> NhatKy { get; } = new();
        public TongHopBaoCaoService TongHop { get; }

        public Bo()
        {
            TongHop = new TongHopBaoCaoService(
                HoaDon, DongHoaDon, DonHang, DongDonHang, new RepoBaoCaoGia<InventoryItem>(), new RepoBaoCaoGia<Warehouse>(),
                Fact, Agg, new RepoBaoCaoGia<RptFactInventorySnapshot>(), new RepoBaoCaoGia<RptDimDate>(),
                new RepoBaoCaoGia<RptDimProduct>(), new RepoBaoCaoGia<RptDimStore>(), new RepoBaoCaoGia<RptDimStaff>(),
                Moc, new KhoaBaoCaoGia(), Options.Create(new ReportingOptions { DonHangTheoMocGiao = false }), DongHo, new GuidBaoCaoGia(),
                new CongKyChotGia(KyChot), new GiaVonGia(), new CaiDatBaoCaoGia())
            {
                LazyServiceProvider = new AbpLazyServiceProvider(
                    new ServiceCollection().AddSingleton<ILoggerFactory>(new NhaMayLog(NhatKy)).BuildServiceProvider())
            };
        }

        public void GieoHoaDon(DateOnly ngay)
        {
            var hoaDon = new RetailBill(Guid.NewGuid(), "HD-2D2", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid())
            {
                CreationTime = MuoiGio(ngay)
            };

            var dong = new RetailBillLine(Guid.NewGuid(), hoaDon.Id, "SKU-2D2", 1m, 100_000m);
            hoaDon.HoanTat([dong], [new RetailBillPayment(Guid.NewGuid(), hoaDon.Id, RetailPaymentMethod.Cash, 100_000m)]);
            HoaDon.Them(hoaDon);
            DongHoaDon.Them(dong);
        }

        public Order GieoDon(DateOnly ngay)
        {
            var don = new Order(Guid.NewGuid(), "DH-2D2", "web") { CreationTime = MuoiGio(ngay) };
            var dong = don.AddLine(Guid.NewGuid(), "SKU-DON", 1, 100_000m);
            typeof(OrderLine).GetProperty(nameof(OrderLine.OrderId))!.SetValue(dong, don.Id);
            DongDonHang.Them(dong);
            DonHang.Them(don);
            return don;
        }

        /// <summary>Đơn tạo ở <paramref name="ngayTao"/> nhưng fact và ô gộp đang nằm ở <paramref name="ngayFact"/>.</summary>
        public async Task<Order> GieoDonCoFactAsync(DateOnly ngayTao, DateOnly ngayFact)
        {
            var don = GieoDon(ngayFact);
            await TongHop.ChayKhoangAsync(ngayFact);
            don.CreationTime = MuoiGio(ngayTao);
            return don;
        }

        public void ChotKy(DateOnly tu, DateOnly den)
        {
            var ky = new RepPeriodClose(Guid.NewGuid(), tu, den, "Lý do đóng kỳ đủ dài", "ky-" + Guid.NewGuid());
            ky.BatDauChot(Guid.NewGuid(), "Lý do đóng kỳ đủ dài");
            ky.Chot(new string('a', 64), Guid.NewGuid(), Luc);
            KyChot.Them(ky);
        }

        public void GieoMoc(DateOnly ngay)
        {
            foreach (var nguon in new[] { NguonBaoCao.BanLe, NguonBaoCao.DonHang })
            {
                var moc = new RptWatermark(Guid.NewGuid(), nguon);
                moc.GhiNhan(ngay, Luc.AddDays(-1), 0);
                Moc.Them(moc);
            }
        }

        public Task<KetQuaLuotTongHop> TuDongAsync() => TongHop.ChayLuotAsync(null, null, ghiAnhTonKho: false);

        public DateOnly NgayFact(Order don) => Assert.Single(Fact.TatCa, x => x.DocumentId == don.Id).BusinessDate;

        public decimal DoanhThu(DateOnly ngay, NguonBaoCao nguon)
            => Agg.TatCa.Where(x => x.BusinessDate == ngay && x.Nguon == nguon).Sum(x => x.Revenue);

        public List<string> Log(LogLevel muc, string truong)
            => NhatKy.Dong.Where(x => x.Muc == muc && x.Truong.ContainsKey(truong)).Select(x => x.NoiDung).ToList();
    }

    [Fact]
    public async Task Don_co_fact_o_ngay_khac__chuyen_ve_ngay_tao__o_cu_lam_rong__BanLe_cua_ngay_lan_them_khong_bi_dung()
    {
        var bo = new Bo();
        bo.GieoHoaDon(Ngay(11, 30));
        var don = await bo.GieoDonCoFactAsync(Ngay(11, 28), Ngay(11, 30));
        var quay = Assert.Single(bo.Fact.TatCa, x => x.Nguon == NguonBaoCao.BanLe);
        bo.GieoHoaDon(Ngay(11, 30));   // chưa tổng hợp: ngày lan thêm không đọc lại hoá đơn quầy

        var soDong = await bo.TongHop.ChayKhoangAsync(Ngay(11, 28));

        Assert.Equal(1, soDong);
        Assert.Equal(Ngay(11, 28), bo.NgayFact(don));
        Assert.Equal((100_000m, 0m), (bo.DoanhThu(Ngay(11, 28), NguonBaoCao.DonHang), bo.DoanhThu(Ngay(11, 30), NguonBaoCao.DonHang)));
        Assert.Same(quay, Assert.Single(bo.Fact.TatCa, x => x.Nguon == NguonBaoCao.BanLe));
        Assert.Equal(100_000m, bo.DoanhThu(Ngay(11, 30), NguonBaoCao.BanLe));
    }

    [Fact]
    public async Task Don_tao_ngay_khac_dang_co_fact_o_o_duoc_tinh_lai__cung_chuyen_ve_ngay_tao()
    {
        var bo = new Bo();
        var don = await bo.GieoDonCoFactAsync(Ngay(11, 28), Ngay(11, 30));

        await bo.TongHop.ChayKhoangAsync(Ngay(11, 30));

        Assert.Equal(Ngay(11, 28), bo.NgayFact(don));
        Assert.Equal(100_000m, bo.DoanhThu(Ngay(11, 28), NguonBaoCao.DonHang));
    }

    [Fact]
    public async Task Don_huy_co_fact_o_ngay_mo_khac__luot_tinh_ngay_tao_go_dong_do()
    {
        var bo = new Bo();
        var don = await bo.GieoDonCoFactAsync(Ngay(11, 28), Ngay(11, 30));
        typeof(Order).GetProperty(nameof(Order.IsCancelled))!.SetValue(don, true);

        await bo.TongHop.ChayKhoangAsync(Ngay(11, 28));

        Assert.Empty(bo.Fact.TatCa);
        Assert.Empty(bo.Agg.TatCa);
    }

    [Fact]
    public async Task Fact_o_ngay_DaChot_giu_nguyen__log_Information_giu_nguyen()
    {
        var bo = new Bo();
        var don = await bo.GieoDonCoFactAsync(Ngay(12, 3), Ngay(11, 30));
        var fact = Assert.Single(bo.Fact.TatCa);
        var gop = Assert.Single(bo.Agg.TatCa);
        bo.ChotKy(Ngay(11, 1), Ngay(11, 30));

        Assert.Equal(0, await bo.TongHop.ChayKhoangAsync(Ngay(12, 3)));

        Assert.Same(fact, Assert.Single(bo.Fact.TatCa));
        Assert.Same(gop, Assert.Single(bo.Agg.TatCa));   // số của kỳ đã chốt không đổi, không thêm ô ở ngày tạo
        Assert.Equal(Ngay(11, 30), bo.NgayFact(don));
        Assert.Contains("2026-11-30", Assert.Single(bo.Log(LogLevel.Information, "OGiuNguyen")), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Don_tao_trong_ngay_doc_lai_DaChot_chua_co_fact__luot_tu_dong_khong_0011()
    {
        var bo = new Bo();
        bo.GieoMoc(HomNay);
        bo.ChotKy(Ngay(11, 1), Ngay(12, 5));
        bo.GieoDon(Ngay(12, 5));
        bo.GieoDon(HomNay);

        var kq = await bo.TuDongAsync();

        Assert.Equal((HomNay, HomNay, 1, 1), (kq.NgayGhiDau, kq.NgayGhiCuoi, kq.SoOGhi, kq.SoDongGhi));
    }

    // ═════════════════════════ TC-99 ⑫ ⑬ (`D-707`) ═════════════════════════

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TC99_12_ngay_tao_da_chot__fact_o_ngay_mo__giu_o_cho__BanLe_cung_ngay_tinh_lai__mot_Warning(bool quaRebuild)
    {
        var bo = new Bo();
        bo.GieoMoc(HomNay);
        var don = await bo.GieoDonCoFactAsync(Ngay(11, 28), Ngay(12, 5));
        bo.ChotKy(Ngay(11, 1), Ngay(11, 30));
        bo.GieoHoaDon(Ngay(12, 5));

        if (quaRebuild)
        {
            await bo.TongHop.ChayKhoangAsync(Ngay(12, 5));
        }
        else
        {
            await bo.TuDongAsync();
        }

        Assert.Equal(Ngay(12, 5), bo.NgayFact(don));
        Assert.Equal(
            (100_000m, 100_000m), (bo.DoanhThu(Ngay(12, 5), NguonBaoCao.DonHang), bo.DoanhThu(Ngay(12, 5), NguonBaoCao.BanLe)));
        Assert.DoesNotContain(bo.Fact.TatCa, x => x.BusinessDate <= Ngay(11, 30));
        var log = Assert.Single(bo.NhatKy.Dong, x => x.Muc == LogLevel.Warning);
        Assert.Contains("2026-12-05", log.NoiDung, StringComparison.Ordinal);
        Assert.Equal(1, Convert.ToInt32(log.Truong["SoDon"]));
    }

    [Fact]
    public async Task TC99_13_thang_10_chot_thang_11_mo_lai__rebuild__don_thang_10_o_nguyen__don_thang_11_ve_ngay_tao()
    {
        var bo = new Bo();
        var donThang10 = await bo.GieoDonCoFactAsync(Ngay(10, 28), Ngay(11, 5));
        var donThang11 = await bo.GieoDonCoFactAsync(Ngay(11, 28), Ngay(12, 5));
        bo.ChotKy(Ngay(10, 1), Ngay(10, 31));

        for (var ngay = Ngay(11, 1); ngay <= HomNay; ngay = ngay.AddDays(1))
        {
            await bo.TongHop.ChayKhoangAsync(ngay);
        }

        Assert.Equal((Ngay(11, 5), Ngay(11, 28)), (bo.NgayFact(donThang10), bo.NgayFact(donThang11)));
        Assert.Equal(2, bo.Fact.TatCa.Count);
        Assert.Equal(0m, bo.DoanhThu(Ngay(12, 5), NguonBaoCao.DonHang));
    }

    [Fact]
    public async Task D707_goi_dich_danh_ngay_DaChot__van_0011()
    {
        var bo = new Bo();
        await bo.GieoDonCoFactAsync(Ngay(11, 28), Ngay(12, 5));
        bo.ChotKy(Ngay(11, 1), Ngay(11, 30));

        var loi = await Assert.ThrowsAsync<BusinessException>(() => bo.TongHop.ChayKhoangAsync(Ngay(11, 28)));

        Assert.Equal(ReportingErrorCodes.KyDaChot, loi.Code);
    }
}
