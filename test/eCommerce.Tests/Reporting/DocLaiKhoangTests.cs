using System.Reflection;
using eCommerce.Inventory;
using eCommerce.Loyalty.Tests.HaTang;
using eCommerce.Orders;
using eCommerce.Pos;
using eCommerce.Reporting;
using eCommerce.ShippingHub.Deliveries;
using eCommerce.Tests.Reporting.HaTang;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Settings;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-002` lát 2c2 (`D-686`, `REP-002-arch` §5.3, §5.4) — lượt tự động đọc lại các ngày gần nhất, mốc chỉ tiến khi khoảng liền, ô giống
/// hệt thì không ghi lại. Hàm thuần + job trên repo giả. Worker thật + PostgreSQL: `ReportingCongKyChotHostTests.DocLai`.
/// </summary>
public class DocLaiKhoangTests
{
    private static readonly DateOnly HomNay = new(2026, 9, 15);
    private static readonly DateTime Luc = new(2026, 9, 15, 1, 0, 0, DateTimeKind.Utc);   // 08:00 giờ VN

    private static DateOnly Lui(int soNgay) => HomNay.AddDays(-soNgay);

    // ═════════════════════════ Khoảng của lượt tự động — hàm thuần ═════════════════════════

    /// <summary>Tham số là số ngày lùi so với hôm nay; `null` ⇒ nguồn chưa có mốc.</summary>
    [Theory]
    [InlineData(0, 0, 3, 2, -1)]          // đã chạy hôm nay: đọc lại 3 ngày, 0 ngày bắt buộc
    [InlineData(1, 1, 3, 2, 0)]           // lượt đầu của ngày mới
    [InlineData(10, 10, 3, 10, 9)]        // job dừng lâu: từ ngày của mốc (đọc lại), bắt buộc từ mốc + 1 (D-711)
    [InlineData(0, 5, 3, 5, 4)]           // lấy nguồn chậm hơn
    [InlineData(null, null, 3, 29, 29)]   // chưa chạy bao giờ: 30 ngày
    [InlineData(0, null, 3, 29, 29)]      // nguồn chưa có mốc không bị bỏ qua
    [InlineData(40, null, 3, 40, 39)]
    [InlineData(3, 3, 3, 3, 2)]           // TC-88 (d): job nghỉ đúng bằng khoảng đọc lại
    [InlineData(1, 1, 1, 1, 0)]           // TC-88 (d): LookbackNgay = 1 vẫn gồm ngày của mốc
    [InlineData(0, 0, 1, 0, -1)]          // LookbackNgay = 1: chỉ hôm nay
    [InlineData(0, 0, 5, 4, -1)]
    public void Khoang_tu_dong__min_cua_moc_cong_1_va_dau_khoang_doc_lai(int? mocBanLe, int? mocDonHang, int lookback, int tu, int batBuocTu)
    {
        DateOnly?[] moc = [mocBanLe is { } a ? Lui(a) : null, mocDonHang is { } b ? Lui(b) : null];

        var khoang = KhoangTongHop.XacDinhTuDong(moc, HomNay, lookback);

        Assert.Equal((Lui(tu), HomNay, false), (khoang.Tu, khoang.Den, khoang.Rong));
        Assert.Equal(Lui(batBuocTu), khoang.BatBuocTu);
        Assert.All(khoang.CacNgay(), x => Assert.Equal(x < Lui(batBuocTu), khoang.LaDocLai(x)));
    }

    /// <summary>`D-711` (3): trần 366 ngày tính cả ngày của mốc.</summary>
    [Fact]
    public void TC88_d_moc_lui_365_ngay_thi_chay_tu_ngay_cua_moc()
    {
        var khoang = KhoangTongHop.XacDinhTuDong([Lui(365), Lui(365)], HomNay, 3);

        Assert.Equal((Lui(365), HomNay, Lui(364)), (khoang.Tu, khoang.Den, khoang.BatBuocTu!.Value));
    }

    [Fact]
    public void TC88_d_moc_lui_366_ngay_thi_nem_0003()
        => Assert.Equal(
            ReportingErrorCodes.KhoangQuaDai,
            Assert.Throws<BusinessException>(() => KhoangTongHop.XacDinhTuDong([Lui(366), Lui(366)], HomNay, 3)).Code);

    [Fact]
    public void Khoang_nguoi_goi_yeu_cau__moi_ngay_la_bat_buoc()
    {
        var khoang = KhoangTongHop.XacDinh(HomNay, Lui(5), Lui(3), HomNay);

        Assert.DoesNotContain(khoang.CacNgay(), khoang.LaDocLai);
    }

    [Fact]
    public void Khoang_tu_dong_qua_366_ngay_van_NEM()
        => Assert.Equal(
            ReportingErrorCodes.KhoangQuaDai,
            Assert.Throws<BusinessException>(() => KhoangTongHop.XacDinhTuDong([Lui(400)], HomNay, 3)).Code);

    // ═════════════════════════ Mốc — `GhiNhanKhoang` ═════════════════════════

    private static readonly DateTime LucCu = Luc.AddDays(-1);

    /// <summary>Mốc `null` ⇒ chưa có mốc. Cột cuối: mốc sau lượt (số ngày lùi) và `LastRunAtUtc` có đổi không.</summary>
    [Theory]
    [InlineData(9, 0, 0, false, 9, false)]        // TC-94 (b): hở ⇒ giữ cả ba
    [InlineData(9, 7, 7, false, 9, false)]        // hở đúng một ngày
    [InlineData(9, 8, 0, false, 9, false)]        // D-711: mốc + 1 .. hôm nay không gồm ngày của mốc ⇒ hở
    [InlineData(9, 9, 0, true, 0, true)]          // tu = ngày của mốc: liền
    [InlineData(9, 9, 3, true, 3, false)]         // liền, kết thúc trước hôm nay ⇒ giữ LastRunAtUtc
    [InlineData(9, 9, 1, true, 1, false)]         // biên: kết thúc hôm qua vẫn chưa phải "tới hôm nay"
    [InlineData(0, 5, 5, true, 0, false)]         // TC-94 (a): ngày cũ ⇒ mốc không lùi, LastRunAtUtc giữ
    [InlineData(0, 2, 0, true, 0, true)]
    [InlineData(null, 0, 0, false, null, false)]  // TC-94 (c)
    [InlineData(null, 28, 0, false, null, false)]
    [InlineData(null, 29, 0, true, 0, true)]      // đúng khoảng lần chạy đầu tiên
    public void TC94_moc_chi_tien_khi_khoang_lien__LastRunAtUtc_chi_doi_khi_toi_hom_nay(
        int? mocCu, int tu, int den, bool lien, int? mocMoi, bool doiLanChay)
    {
        var moc = new RptWatermark(Guid.NewGuid(), NguonBaoCao.BanLe);

        if (mocCu is { } cu)
        {
            moc.GhiNhan(Lui(cu), LucCu, 11);
        }

        Assert.Equal(lien, moc.GhiNhanKhoang(Lui(tu), Lui(den), HomNay, Luc, 22));

        Assert.Equal(mocMoi is { } m ? Lui(m) : null, moc.LastAggregatedDate);
        Assert.Equal(doiLanChay ? Luc : mocCu is null ? null : LucCu, moc.LastRunAtUtc);
        Assert.Equal(lien ? 22 : mocCu is null ? 0 : 11, moc.LastRowCount);
    }

    [Fact]
    public void GhiNhanKhoang_so_dong_am_thi_NEM_va_moc_giu_nguyen()
    {
        var moc = new RptWatermark(Guid.NewGuid(), NguonBaoCao.BanLe);

        Assert.Throws<BusinessException>(() => moc.GhiNhanKhoang(Lui(29), HomNay, HomNay, Luc, -1));

        Assert.Null(moc.LastAggregatedDate);
    }

    // ═════════════════════════ TC-35 — Setting `Reporting.LookbackNgay` ═════════════════════════

    [Theory]
    [InlineData(null, 3)]
    [InlineData("", 3)]
    [InlineData("abc", 3)]
    [InlineData("2.5", 3)]
    [InlineData("0", 3)]
    [InlineData("-1", 3)]
    [InlineData("99999999999", 3)]
    [InlineData("367", 3)]   // quá trần một lượt: dùng nguyên thì mọi lượt ném `Reports:0003`
    [InlineData("1", 1)]
    [InlineData("7", 7)]
    [InlineData("366", 366)]
    public void TC35_LookbackNgay_trong_hoac_sai_thi_3(string? giaTri, int mongDoi)
        => Assert.Equal(mongDoi, ReportingSettingNames.DocLookbackNgay(giaTri));

    [Fact]
    public void TC35_dinh_nghia_Setting__ten_mac_dinh_va_bon_pham_vi_khong_co_nguoi_dung()
    {
        var kho = new Dictionary<string, SettingDefinition>();
        new ReportingSettingDefinitionProvider().Define(new SettingDefinitionContext(kho));

        var lookback = kho["Reporting.LookbackNgay"];

        Assert.Equal("3", lookback.DefaultValue);
        Assert.Equal(
            [
                DefaultValueSettingValueProvider.ProviderName, ConfigurationSettingValueProvider.ProviderName,
                GlobalSettingValueProvider.ProviderName, TenantSettingValueProvider.ProviderName
            ],
            lookback.Providers);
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
        public CaiDatBaoCaoGia CaiDat { get; } = new();
        public DongHoBaoCaoGia DongHo { get; } = new(Luc);
        public LogGhi<TongHopBaoCaoService> NhatKy { get; } = new();
        public CongVanDonGia VanDon { get; } = new();
        public TongHopBaoCaoService TongHop { get; }

        private readonly bool _theoMocGiao;

        /// <param name="theoMocGiao">`null` ⇒ không cấu hình cờ (mặc định bật).</param>
        public Bo(bool? theoMocGiao = null)
        {
            var tuyChon = theoMocGiao is { } co ? new ReportingOptions { DonHangTheoMocGiao = co } : new ReportingOptions();
            _theoMocGiao = tuyChon.DonHangTheoMocGiao;
            TongHop = new TongHopBaoCaoService(
                HoaDon, DongHoaDon, DonHang, DongDonHang, new RepoBaoCaoGia<InventoryItem>(), new RepoBaoCaoGia<Warehouse>(),
                Fact, Agg, new RepoBaoCaoGia<RptFactInventorySnapshot>(), new RepoBaoCaoGia<RptDimDate>(),
                new RepoBaoCaoGia<RptDimProduct>(), new RepoBaoCaoGia<RptDimStore>(), new RepoBaoCaoGia<RptDimStaff>(),
                Moc, new KhoaBaoCaoGia(), Options.Create(tuyChon), DongHo, new GuidBaoCaoGia(),
                new CongKyChotGia(KyChot), new GiaVonGia(), CaiDat)
            {
                LazyServiceProvider = new AbpLazyServiceProvider(
                    new ServiceCollection()
                        .AddSingleton<ILoggerFactory>(new NhaMayLog(NhatKy))
                        .AddSingleton<IDeliveredShipmentReader>(VanDon)
                        .BuildServiceProvider())
            };
        }

        /// <summary>Hoá đơn 100.000 tạo lúc 10:00 giờ VN của ngày.</summary>
        public RetailBill GieoHoaDon(DateOnly ngay)
        {
            var hoaDon = new RetailBill(Guid.NewGuid(), "HD-2C2", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid())
            {
                CreationTime = ngay.ToDateTime(new TimeOnly(3, 0), DateTimeKind.Utc)
            };

            var dong = new RetailBillLine(Guid.NewGuid(), hoaDon.Id, "SKU-2C2", 1m, 100_000m);
            hoaDon.HoanTat([dong], [new RetailBillPayment(Guid.NewGuid(), hoaDon.Id, RetailPaymentMethod.Cash, 100_000m)]);
            HoaDon.Them(hoaDon);
            DongHoaDon.Them(dong);
            return hoaDon;
        }

        public Order GieoDon(DateOnly ngay, decimal gia = 100_000m)
        {
            var don = new Order(Guid.NewGuid(), "DH-2C2", "web") { CreationTime = ngay.ToDateTime(new TimeOnly(3, 0), DateTimeKind.Utc) };
            var dong = don.AddLine(Guid.NewGuid(), "SKU-DON", 1, gia);
            typeof(OrderLine).GetProperty(nameof(OrderLine.OrderId))!.SetValue(dong, don.Id);   // bản thật do EF gán
            DongDonHang.Them(dong);
            DonHang.Them(don);

            // Cờ bật: đơn chỉ vào doanh thu khi đã giao. Cờ tắt: dữ liệu giữ nguyên như trước khi có cờ (K5).
            if (_theoMocGiao)
            {
                VanDon.Gieo(don.Id, don.CreationTime);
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

        public void GieoMoc(NguonBaoCao nguon, DateOnly ngay)
        {
            var moc = new RptWatermark(Guid.NewGuid(), nguon);
            moc.GhiNhan(ngay, LucCu, 0);
            Moc.Them(moc);
        }

        public Task<KetQuaLuotTongHop> TuDongAsync() => TongHop.ChayLuotAsync(null, null, ghiAnhTonKho: false);

        public decimal DoanhThu(DateOnly ngay, NguonBaoCao nguon)
            => Agg.TatCa.Where(x => x.BusinessDate == ngay && x.Nguon == nguon).Sum(x => x.Revenue);

        public (DateOnly? Ngay, DateTime? Luc) MocCua(NguonBaoCao nguon)
        {
            var moc = Assert.Single(Moc.TatCa, x => x.Nguon == nguon);
            return (moc.LastAggregatedDate, moc.LastRunAtUtc);
        }

        public List<string> LogCo(string truong)
            => NhatKy.Dong.Where(x => x.Muc == LogLevel.Information && x.Truong.ContainsKey(truong)).Select(x => x.NoiDung).ToList();
    }

    private static (DateOnly?, DateOnly?, int, int) DaGhi(KetQuaLuotTongHop x) => (x.NgayGhiDau, x.NgayGhiCuoi, x.SoOGhi, x.SoDongGhi);

    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task TC88_chung_tu_phat_sinh_sau_luot_dau_cua_ngay__vao_o_hom_nay_va_o_hom_qua(bool? theoMocGiao)
    {
        var bo = new Bo(theoMocGiao);
        bo.GieoHoaDon(HomNay);
        await bo.TuDongAsync();

        bo.GieoHoaDon(HomNay);
        bo.GieoHoaDon(Lui(1));
        bo.GieoDon(Lui(2));
        bo.GieoDon(Lui(3));   // ngoài khoảng đọc lại
        var kq = await bo.TuDongAsync();

        Assert.Equal(200_000m, bo.DoanhThu(HomNay, NguonBaoCao.BanLe));
        Assert.Equal(100_000m, bo.DoanhThu(Lui(1), NguonBaoCao.BanLe));
        Assert.Equal(100_000m, bo.DoanhThu(Lui(2), NguonBaoCao.DonHang));
        Assert.Equal(0m, bo.DoanhThu(Lui(3), NguonBaoCao.DonHang));
        Assert.Equal((Lui(2), HomNay, 3), (kq.Dto.TuNgay, kq.Dto.DenNgay, kq.Dto.SoNgay));
        Assert.Equal((Lui(2), HomNay, 3, 4), DaGhi(kq));
    }

    /// <summary>Lượt cuối của hôm qua đã chạy (mốc = D−1), hoá đơn của D−1 phát sinh sau đó: chỉ khoảng đọc lại mới nhặt được.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task TC88_hoa_don_cua_hom_qua_phat_sinh_sau_luot_cuoi_cua_hom_qua__vao_o_hom_qua(bool? theoMocGiao)
    {
        var bo = new Bo(theoMocGiao);
        bo.DongHo.Now = Luc.AddDays(-1);
        bo.GieoHoaDon(Lui(1));
        await bo.TuDongAsync();
        Assert.Equal((Lui(1), Luc.AddDays(-1)), bo.MocCua(NguonBaoCao.BanLe));

        bo.GieoHoaDon(Lui(1));
        bo.DongHo.Now = Luc;
        var kq = await bo.TuDongAsync();

        Assert.Equal(200_000m, bo.DoanhThu(Lui(1), NguonBaoCao.BanLe));
        Assert.Equal((Lui(2), HomNay), (kq.Dto.TuNgay, kq.Dto.DenNgay));
        Assert.Equal((Lui(1), Lui(1), 1, 2), DaGhi(kq));
    }

    /// <summary>
    /// `D-711`: mốc = D chỉ nói job đã chạy trong ngày D. Job nghỉ tới D+3, khoảng bắt đầu ở D+1 thì hoá đơn bán sau lượt cuối của D
    /// mất khỏi báo cáo mà không có lỗi.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task TC88_job_nghi_3_ngay__hoa_don_ban_sau_luot_cuoi_cua_ngay_moc__vao_o_ngay_moc(bool? theoMocGiao)
    {
        var bo = new Bo(theoMocGiao);
        bo.DongHo.Now = Luc.AddDays(-3);
        bo.GieoHoaDon(Lui(3));
        await bo.TuDongAsync();

        bo.GieoHoaDon(Lui(3));
        bo.DongHo.Now = Luc;
        await bo.TuDongAsync();

        Assert.Equal(200_000m, bo.DoanhThu(Lui(3), NguonBaoCao.BanLe));
        Assert.All(new[] { NguonBaoCao.BanLe, NguonBaoCao.DonHang }, x => Assert.Equal((HomNay, Luc), bo.MocCua(x)));
    }

    /// <summary>Đơn giá 4 chữ số thập phân: cột fact giữ 2, nên so số thô thì ô này bị ghi lại ở mọi nhịp.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task TC89_o_giong_het__khong_xoa_khong_chen__LastRunAtUtc_van_tien(bool? theoMocGiao)
    {
        var bo = new Bo(theoMocGiao);
        bo.GieoHoaDon(HomNay);
        bo.GieoDon(Lui(1), 1000.1234m);
        await bo.TuDongAsync();
        var truoc = (bo.Fact.SoLanGoiXoa, bo.Fact.SoLanChen, bo.Agg.SoLanGoiXoa, bo.Agg.SoLanChen);

        // Bản đọc lại từ `numeric(18,2)`.
        var factDon = Assert.Single(bo.Fact.TatCa, x => x.Nguon == NguonBaoCao.DonHang);
        typeof(RptFactSalesLine).GetProperty(nameof(RptFactSalesLine.UnitPrice))!.SetValue(factDon, 1000.12m);

        bo.DongHo.Now = Luc.AddMinutes(15);
        var kq = await bo.TuDongAsync();

        Assert.Equal((null, null, 0, 0), DaGhi(kq));
        Assert.Equal((2, 2), (kq.Dto.SoDongSuKien, kq.Dto.SoDongTongHop));   // vẫn đếm ô đã tính
        Assert.Equal(truoc, (bo.Fact.SoLanGoiXoa, bo.Fact.SoLanChen, bo.Agg.SoLanGoiXoa, bo.Agg.SoLanChen));
        Assert.All(new[] { NguonBaoCao.BanLe, NguonBaoCao.DonHang }, x => Assert.Equal((HomNay, Luc.AddMinutes(15)), bo.MocCua(x)));
    }

    /// <summary>Ô phí `NULL` là ô tổng hợp trước khi có cột phí: luôn coi là khác để đọc lại điền số vào.</summary>
    [Fact]
    public async Task O_phi_NULL_luon_duoc_ghi_lai()
    {
        var bo = new Bo();
        bo.GieoHoaDon(HomNay);
        await bo.TuDongAsync();
        var o = Assert.Single(bo.Agg.TatCa);

        foreach (var cot in new[]
                 {
                     nameof(RptAggDailySales.ChannelFeeAmount), nameof(RptAggDailySales.ShippingFeeActualAmount),
                     nameof(RptAggDailySales.SettlementPendingCount), nameof(RptAggDailySales.ShippingFeeMissingCount),
                     nameof(RptAggDailySales.ChannelFeeMissingCount)
                 })
        {
            typeof(RptAggDailySales).GetProperty(cot)!.SetValue(o, null);
        }

        Assert.Equal((HomNay, HomNay, 1, 1), DaGhi(await bo.TuDongAsync()));
        Assert.Equal(0m, Assert.Single(bo.Agg.TatCa).ChannelFeeAmount);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, null)]
    [InlineData(true, null)]
    public async Task TC82_chi_o_DonHang_doi__o_BanLe_cung_ngay_giu_nguyen_tung_dong(bool quaRebuild, bool? theoMocGiao)
    {
        var bo = new Bo(theoMocGiao);
        bo.GieoHoaDon(HomNay);
        bo.GieoDon(HomNay);
        await bo.TuDongAsync();
        var factQuay = Assert.Single(bo.Fact.TatCa, x => x.Nguon == NguonBaoCao.BanLe);
        var gopQuay = Assert.Single(bo.Agg.TatCa, x => x.Nguon == NguonBaoCao.BanLe);

        bo.GieoDon(HomNay);
        var soDongGhi = quaRebuild ? await bo.TongHop.ChayKhoangAsync(HomNay) : (await bo.TuDongAsync()).SoDongGhi;

        Assert.Equal(2, soDongGhi);
        Assert.Same(factQuay, Assert.Single(bo.Fact.TatCa, x => x.Nguon == NguonBaoCao.BanLe));
        Assert.Same(gopQuay, Assert.Single(bo.Agg.TatCa, x => x.Nguon == NguonBaoCao.BanLe));
        Assert.Equal((100_000m, 200_000m), (bo.DoanhThu(HomNay, NguonBaoCao.BanLe), bo.DoanhThu(HomNay, NguonBaoCao.DonHang)));
    }

    /// <summary>Hai ngày đọc lại đều thuộc kỳ đã chốt: một log, hôm nay vẫn được ghi, chứng từ muộn của ngày đã chốt không vào (K8).</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task TC89_ngay_doc_lai_thuoc_ky_DaChot__bo_o__dung_mot_log__khong_0011(bool? theoMocGiao)
    {
        var bo = new Bo(theoMocGiao);
        bo.GieoHoaDon(Lui(1));
        await bo.TuDongAsync();
        bo.ChotKy(Lui(20), Lui(1));
        bo.GieoHoaDon(Lui(1));
        bo.GieoHoaDon(HomNay);

        var kq = await bo.TuDongAsync();

        Assert.Equal((HomNay, HomNay, 1, 1), DaGhi(kq));
        Assert.Equal(100_000m, bo.DoanhThu(Lui(1), NguonBaoCao.BanLe));
        var log = Assert.Single(bo.LogCo("NgayBoO"));
        Assert.Contains("2026-09-13, 2026-09-14", log, StringComparison.Ordinal);
        Assert.Equal((HomNay, Luc), bo.MocCua(NguonBaoCao.BanLe));
    }

    /// <summary>`D-711` (1): ngày của mốc là ngày đọc lại, không bắt buộc. Đã chốt kỳ thì bỏ ô, không `0011`.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task TC89_ky_chot_chua_ngay_cua_moc__job_nghi_3_ngay__mot_log_bo_o__khong_0011(bool? theoMocGiao)
    {
        var bo = new Bo(theoMocGiao);
        bo.DongHo.Now = Luc.AddDays(-3);
        bo.GieoHoaDon(Lui(3));
        await bo.TuDongAsync();
        bo.ChotKy(Lui(20), Lui(3));
        bo.GieoHoaDon(Lui(3));
        bo.GieoHoaDon(HomNay);
        bo.DongHo.Now = Luc;

        var kq = await bo.TuDongAsync();

        Assert.Equal((HomNay, HomNay, 1, 1), DaGhi(kq));
        Assert.Equal(100_000m, bo.DoanhThu(Lui(3), NguonBaoCao.BanLe));
        Assert.Contains(Lui(3).ToString("yyyy-MM-dd"), Assert.Single(bo.LogCo("NgayBoO")), StringComparison.Ordinal);
        Assert.Equal((HomNay, Luc), bo.MocCua(NguonBaoCao.BanLe));
    }

    /// <summary>Bỏ ô áp cho cả hai nguồn và cả hai chiều: chứng từ huỷ lẫn chứng từ mới của ngày đã chốt đều không đổi số của kỳ.</summary>
    [Fact]
    public async Task TC89_huy_va_don_moi_trong_ngay_da_chot__ca_hai_nguon_giu_nguyen()
    {
        // Chỉ đúng khi cờ tắt. Cờ bật thì đơn giao và đối soát trong ngày đã chốt mà chưa có fact ném `0011` (TC-83 (b)).
        var bo = new Bo(theoMocGiao: false);
        var hoaDon = bo.GieoHoaDon(Lui(1));
        bo.GieoDon(Lui(1));
        await bo.TuDongAsync();
        bo.ChotKy(Lui(20), Lui(1));
        Assert.True(hoaDon.Huy(Guid.NewGuid(), "Khách đổi ý", Luc, caDaKetThuc: false));
        bo.GieoDon(Lui(1));
        var soLanXoa = (bo.Fact.SoLanGoiXoa, bo.Agg.SoLanGoiXoa);

        var kq = await bo.TuDongAsync();

        Assert.Equal((null, null, 0, 0), DaGhi(kq));
        Assert.Equal(soLanXoa, (bo.Fact.SoLanGoiXoa, bo.Agg.SoLanGoiXoa));
        Assert.Equal((100_000m, 100_000m), (bo.DoanhThu(Lui(1), NguonBaoCao.BanLe), bo.DoanhThu(Lui(1), NguonBaoCao.DonHang)));
    }

    /// <summary>
    /// Bản cờ bật của ca trên: huỷ trong ngày đã chốt vẫn giữ số của kỳ; đơn đã giao và đối soát trong ngày đã chốt mà chưa có fact thì
    /// ném `0011` (TC-83 (b)), không lặng lẽ rơi khỏi mọi kỳ.
    /// </summary>
    [Fact]
    public async Task TC89_co_bat__huy_trong_ngay_da_chot_giu_nguyen__don_moi_da_giao_trong_ngay_da_chot_thi_0011()
    {
        var bo = new Bo();
        var hoaDon = bo.GieoHoaDon(Lui(1));
        var don = bo.GieoDon(Lui(1));
        await bo.TuDongAsync();
        bo.ChotKy(Lui(20), Lui(1));
        Assert.True(hoaDon.Huy(Guid.NewGuid(), "Khách đổi ý", Luc, caDaKetThuc: false));
        typeof(Order).GetProperty(nameof(Order.IsCancelled))!.SetValue(don, true);
        var soLanXoa = (bo.Fact.SoLanGoiXoa, bo.Agg.SoLanGoiXoa);

        Assert.Equal((null, null, 0, 0), DaGhi(await bo.TuDongAsync()));

        bo.GieoDon(Lui(1));
        var loi = await Assert.ThrowsAsync<BusinessException>(bo.TuDongAsync);

        Assert.Equal(ReportingErrorCodes.KyDaChot, loi.Code);
        Assert.Equal(soLanXoa, (bo.Fact.SoLanGoiXoa, bo.Agg.SoLanGoiXoa));
        Assert.Equal((100_000m, 100_000m), (bo.DoanhThu(Lui(1), NguonBaoCao.BanLe), bo.DoanhThu(Lui(1), NguonBaoCao.DonHang)));
    }

    /// <summary>Liền hay hở xét riêng từng dòng mốc; lượt tự động sau đó lấy đầu khoảng theo nguồn chậm nhất.</summary>
    [Fact]
    public async Task Moc_xet_lien_rieng_tung_nguon__nguon_ho_giu_moc__nguon_lien_van_tien()
    {
        var bo = new Bo();
        bo.GieoMoc(NguonBaoCao.BanLe, Lui(9));
        bo.GieoMoc(NguonBaoCao.DonHang, Lui(1));

        // Bắt đầu đúng ngày mốc của `DonHang` ⇒ liền với nguồn đó (D-711), vẫn hở với `BanLe` (mốc lùi 9).
        await bo.TongHop.ChayAsync(Lui(1), HomNay, ghiAnhTonKho: false);

        Assert.Equal((Lui(9), LucCu), bo.MocCua(NguonBaoCao.BanLe));
        Assert.Equal((HomNay, Luc), bo.MocCua(NguonBaoCao.DonHang));
        var log = Assert.Single(bo.LogCo("NguonGiuMoc"));
        Assert.Contains("BanLe", log, StringComparison.Ordinal);
        Assert.DoesNotContain("DonHang", log, StringComparison.Ordinal);

        var kq = await bo.TuDongAsync();

        Assert.Equal((Lui(9), HomNay), (kq.Dto.TuNgay, kq.Dto.DenNgay));
        Assert.All(new[] { NguonBaoCao.BanLe, NguonBaoCao.DonHang }, x => Assert.Equal((HomNay, Luc), bo.MocCua(x)));
    }

    [Fact]
    public async Task Rebuild__khong_dung_moc__ngay_khong_doi_so_tra_0_va_khong_xoa_khong_chen()
    {
        var bo = new Bo();
        bo.GieoMoc(NguonBaoCao.BanLe, Lui(9));
        bo.GieoMoc(NguonBaoCao.DonHang, Lui(9));
        bo.GieoHoaDon(Lui(6));

        Assert.Equal(1, await bo.TongHop.ChayKhoangAsync(Lui(6)));
        var truoc = (bo.Fact.SoLanGoiXoa, bo.Fact.SoLanChen, bo.Agg.SoLanGoiXoa, bo.Agg.SoLanChen);
        Assert.Equal(0, await bo.TongHop.ChayKhoangAsync(Lui(6)));

        Assert.Equal(truoc, (bo.Fact.SoLanGoiXoa, bo.Fact.SoLanChen, bo.Agg.SoLanGoiXoa, bo.Agg.SoLanChen));
        Assert.All(new[] { NguonBaoCao.BanLe, NguonBaoCao.DonHang }, x => Assert.Equal((Lui(9), LucCu), bo.MocCua(x)));
    }

    /// <summary>Ngày bắt buộc (từ `mốc + 1`, hoặc người gọi yêu cầu) thuộc kỳ đã chốt thì vẫn `0011`, trước mọi lệnh xoá.</summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, null)]
    [InlineData(true, null)]
    public async Task TC89_ngay_bat_buoc_thuoc_ky_DaChot__van_0011__khong_ghi_gi(bool nguoiGoiYeuCau, bool? theoMocGiao)
    {
        var bo = new Bo(theoMocGiao);

        foreach (var nguon in new[] { NguonBaoCao.BanLe, NguonBaoCao.DonHang })
        {
            var moc = new RptWatermark(Guid.NewGuid(), nguon);
            moc.GhiNhan(nguoiGoiYeuCau ? HomNay : Lui(2), LucCu, 0);
            bo.Moc.Them(moc);
        }

        bo.GieoHoaDon(HomNay);
        bo.ChotKy(Lui(1), Lui(1));

        var loi = await Assert.ThrowsAsync<BusinessException>(
            () => nguoiGoiYeuCau ? bo.TongHop.ChayAsync(Lui(1), HomNay, false) : bo.TuDongAsync());

        Assert.Equal(ReportingErrorCodes.KyDaChot, loi.Code);
        Assert.Equal(0, bo.Fact.SoLanGoiXoa + bo.Agg.SoLanGoiXoa + bo.Fact.SoLanChen);
        Assert.Empty(bo.LogCo("NgayBoO"));
        Assert.Equal((nguoiGoiYeuCau ? HomNay : Lui(2), LucCu), bo.MocCua(NguonBaoCao.BanLe));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task TC30_TC44_hoa_don_huy_va_don_huy__trong_khoang_doc_lai_thi_tu_giam__cu_hon_thi_phai_goi_tay(bool? theoMocGiao)
    {
        var bo = new Bo(theoMocGiao);
        RetailBill[] hoaDon = [bo.GieoHoaDon(Lui(1)), bo.GieoHoaDon(Lui(1)), bo.GieoHoaDon(Lui(5))];
        Order[] don = [bo.GieoDon(Lui(1)), bo.GieoDon(Lui(5))];
        await bo.TuDongAsync();
        Assert.Equal(5, bo.Fact.TatCa.Count);

        Assert.All(hoaDon.Skip(1), x => Assert.True(x.Huy(Guid.NewGuid(), "Khách đổi ý", Luc, caDaKetThuc: false)));
        Assert.All(don, x => typeof(Order).GetProperty(nameof(Order.IsCancelled))!.SetValue(x, true));
        var kq = await bo.TuDongAsync();

        // ② trong khoảng: ô `DonHang` bị làm rỗng vẫn tính là ô đã ghi, với 0 dòng.
        Assert.Equal((Lui(1), Lui(1), 2, 1), DaGhi(kq));
        Assert.Equal([hoaDon[0].Id], bo.Fact.TatCa.Where(x => x.BusinessDate == Lui(1)).Select(x => x.DocumentId));
        Assert.DoesNotContain(bo.Agg.TatCa, x => x.BusinessDate == Lui(1) && x.Nguon == NguonBaoCao.DonHang);
        // ① cũ hơn khoảng: giữ nguyên tới khi gọi tay đúng ngày đó.
        Assert.Equal(2, bo.Fact.TatCa.Count(x => x.BusinessDate == Lui(5)));

        var tay = await bo.TongHop.ChayAsync(Lui(5), Lui(5), ghiAnhTonKho: false);

        Assert.Equal((1, 0), (tay.SoNgay, tay.SoDongSuKien));
        Assert.DoesNotContain(bo.Fact.TatCa, x => x.BusinessDate == Lui(5));
        Assert.DoesNotContain(bo.Agg.TatCa, x => x.BusinessDate == Lui(5));
    }

    [Theory]
    [InlineData("1", 1)]
    [InlineData("5", 5)]
    [InlineData("sai", 3)]
    public async Task TC35_luot_tu_dong_doc_Setting_moi_luot(string giaTri, int soNgay)
    {
        var bo = new Bo();
        await bo.TuDongAsync();
        bo.CaiDat.GiaTri["Reporting.LookbackNgay"] = giaTri;

        Assert.Equal(soNgay, (await bo.TuDongAsync()).Dto.SoNgay);
    }

    [Fact]
    public async Task TC94_a_tong_hop_tay_ngay_cu__tinh_lai_o_do__moc_va_LastRunAtUtc_giu_nguyen()
    {
        var bo = new Bo();
        await bo.TuDongAsync();
        bo.GieoHoaDon(Lui(6));

        bo.DongHo.Now = Luc.AddHours(1);
        await bo.TongHop.ChayAsync(Lui(6), Lui(6), ghiAnhTonKho: false);

        Assert.Equal(100_000m, bo.DoanhThu(Lui(6), NguonBaoCao.BanLe));
        Assert.Equal((HomNay, Luc), bo.MocCua(NguonBaoCao.BanLe));

        bo.DongHo.Now = Luc.AddHours(2);
        await bo.TuDongAsync();
        Assert.Equal((HomNay, Luc.AddHours(2)), bo.MocCua(NguonBaoCao.BanLe));
    }

    /// <summary>(b) mốc cũ + gọi tay riêng hôm nay; (c) chưa có mốc + gọi tay riêng hôm nay: lượt tự động sau đó vẫn chạy các ngày ở giữa.</summary>
    [Theory]
    [InlineData(9, 9)]        // D-711: gồm chứng từ của chính ngày mốc, phát sinh sau lượt cuối
    [InlineData(null, 29)]
    public async Task TC94_b_c_tong_hop_tay_rieng_hom_nay__moc_khong_nhay__luot_tu_dong_chay_du_cac_ngay_giua(int? mocCu, int ngayDau)
    {
        var bo = new Bo();

        if (mocCu is { } cu)
        {
            foreach (var nguon in new[] { NguonBaoCao.BanLe, NguonBaoCao.DonHang })
            {
                var moc = new RptWatermark(Guid.NewGuid(), nguon);
                moc.GhiNhan(Lui(cu), LucCu, 0);
                bo.Moc.Them(moc);
            }
        }

        bo.GieoHoaDon(Lui(ngayDau));
        bo.GieoHoaDon(HomNay);
        await bo.TongHop.ChayAsync(HomNay, HomNay, ghiAnhTonKho: false);

        Assert.Equal(100_000m, bo.DoanhThu(HomNay, NguonBaoCao.BanLe));
        Assert.Equal(mocCu is null ? (null, null) : (Lui(mocCu.Value), LucCu), bo.MocCua(NguonBaoCao.BanLe));
        Assert.Contains("BanLe, DonHang", Assert.Single(bo.LogCo("NguonGiuMoc")), StringComparison.Ordinal);

        var kq = await bo.TuDongAsync();

        Assert.Equal((Lui(ngayDau), HomNay), (kq.Dto.TuNgay, kq.Dto.DenNgay));
        Assert.Equal(100_000m, bo.DoanhThu(Lui(ngayDau), NguonBaoCao.BanLe));
        Assert.All(new[] { NguonBaoCao.BanLe, NguonBaoCao.DonHang }, x => Assert.Equal((HomNay, Luc), bo.MocCua(x)));
    }

    /// <summary>`D-713`: gọi tay chỉ gửi `denNgay` bắt đầu từ `mốc + 1` ⇒ không gồm ngày của mốc ⇒ không được đẩy mốc.</summary>
    [Fact]
    public async Task TC94_e_goi_tay_chi_gui_denNgay__tu_moc_cong_1__moc_giu_nguyen__luot_tu_dong_bu_ngay_cua_moc()
    {
        var bo = new Bo();
        bo.GieoMoc(NguonBaoCao.BanLe, Lui(9));
        bo.GieoMoc(NguonBaoCao.DonHang, Lui(9));
        bo.GieoHoaDon(Lui(9));
        bo.GieoHoaDon(HomNay);

        var tay = await bo.TongHop.ChayAsync(null, HomNay, ghiAnhTonKho: false);

        Assert.Equal((Lui(8), HomNay), (tay.TuNgay, tay.DenNgay));
        Assert.Equal(100_000m, bo.DoanhThu(HomNay, NguonBaoCao.BanLe));
        Assert.All(new[] { NguonBaoCao.BanLe, NguonBaoCao.DonHang }, x => Assert.Equal((Lui(9), LucCu), bo.MocCua(x)));

        await bo.TuDongAsync();

        Assert.Equal(100_000m, bo.DoanhThu(Lui(9), NguonBaoCao.BanLe));
        Assert.All(new[] { NguonBaoCao.BanLe, NguonBaoCao.DonHang }, x => Assert.Equal((HomNay, Luc), bo.MocCua(x)));
    }

    /// <summary>
    /// `TC-94` (b), `BR-REP-002-006`/`013`: hai lời gọi tay trên cùng một mốc (`D-711`). Từ `mốc + 1` tới hôm nay là không liền
    /// ⇒ giữ cả ba trường của mốc; từ đúng ngày của mốc tới hôm nay là liền ⇒ mốc = hôm nay. Ô được ghi ở cả hai ca.
    /// </summary>
    [Theory]
    [InlineData(8, false)]
    [InlineData(9, true)]
    public async Task TC94_b_goi_tay_tu_moc_cong_1_giu_ca_ba_truong__tu_ngay_cua_moc_thi_moc_tien(int tuLui, bool lien)
    {
        var bo = new Bo();
        bo.GieoMoc(NguonBaoCao.BanLe, Lui(9));
        bo.GieoMoc(NguonBaoCao.DonHang, Lui(9));
        bo.GieoHoaDon(Lui(8));
        bo.GieoHoaDon(HomNay);

        await bo.TongHop.ChayAsync(Lui(tuLui), HomNay, ghiAnhTonKho: false);

        Assert.Equal(100_000m, bo.DoanhThu(Lui(8), NguonBaoCao.BanLe));
        Assert.Equal(100_000m, bo.DoanhThu(HomNay, NguonBaoCao.BanLe));
        Assert.All(new[] { NguonBaoCao.BanLe, NguonBaoCao.DonHang },
            x => Assert.Equal(lien ? (HomNay, Luc) : (Lui(9), LucCu), bo.MocCua(x)));
        Assert.Equal(lien, bo.Moc.TatCa.Single(x => x.Nguon == NguonBaoCao.BanLe).LastRowCount > 0);
    }

    // ═════════════════════════ `SoSanhO` — đổi bất kỳ cột nào cũng phải thấy ═════════════════════════

    private static readonly DongSuKienBanHang DongGoc = new(
        HomNay, NguonBaoCao.DonHang, Guid.NewGuid(), Guid.NewGuid(), "DH-1", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "SKU",
        "Ten", 1m, 100m, 5m, 95m, 8m, 7.6m, Luc) { DonGiaVon = 60m };

    private static readonly DongTongHopNgay GopGoc = new(HomNay, NguonBaoCao.DonHang, 1, 1, 1m, 95m, 0m, 95m, 7.6m, 2m, 3m, 1, 0, 0);

    private static RptFactSalesLine Fact(DongSuKienBanHang x) => RptFactSalesLine.TuSuKien(Guid.NewGuid(), x);

    private static RptAggDailySales Gop(DongTongHopNgay x, int phut = 0) => RptAggDailySales.TuTongHop(Guid.NewGuid(), x, Luc.AddMinutes(phut));

    [Fact]
    public void SoSanhO_doi_mot_cot_bat_ky_cua_fact_hay_o_gop__la_khac()
    {
        DongSuKienBanHang[] factKhac =
        [
            DongGoc with { ChungTuId = Guid.NewGuid() }, DongGoc with { DongNguonId = Guid.NewGuid() }, DongGoc with { SoChungTu = "DH-2" },
            DongGoc with { KhoId = null }, DongGoc with { NhanVienId = null }, DongGoc with { KhachId = null }, DongGoc with { Sku = "SKU-2" },
            DongGoc with { TenSanPham = "Ten moi" }, DongGoc with { SoLuong = 1.001m }, DongGoc with { DonGia = 100.01m },
            DongGoc with { ChietKhauDong = 5.01m }, DongGoc with { ThanhTienDong = 95.01m }, DongGoc with { PhanTramVat = null },
            DongGoc with { TienVat = 7.61m }, DongGoc with { DonGiaVon = 60.0001m }, DongGoc with { DonGiaVon = null },
            DongGoc with { XayRaLucUtc = Luc.AddSeconds(1) }
        ];
        DongTongHopNgay[] gopKhac =
        [
            GopGoc with { SoChungTu = 2 }, GopGoc with { SoDong = 2 }, GopGoc with { SoLuong = 1.001m }, GopGoc with { TongTienDong = 95.01m },
            GopGoc with { ChietKhauChungTu = 0.01m }, GopGoc with { DoanhThu = 95.01m }, GopGoc with { TienVat = 7.61m },
            GopGoc with { PhiSan = 2.01m }, GopGoc with { PhiShipThucTe = 3.01m }, GopGoc with { SoDonCoPhiSan = 0 },
            GopGoc with { SoDonThieuPhiShip = 1 }, GopGoc with { SoDonThieuPhiSan = 1 }
        ];

        Assert.True(SoSanhO.GiongHet([Fact(DongGoc)], Gop(GopGoc), [Fact(DongGoc)], Gop(GopGoc, phut: 15)));   // khác Id và mốc ghi
        Assert.All(factKhac, x => Assert.False(SoSanhO.GiongHet([Fact(DongGoc)], Gop(GopGoc), [Fact(x)], Gop(GopGoc)), x.ToString()));
        Assert.All(gopKhac, x => Assert.False(SoSanhO.GiongHet([Fact(DongGoc)], Gop(GopGoc), [Fact(DongGoc)], Gop(x)), x.ToString()));
    }

    /// <summary>
    /// Cột thêm sau này mà quên đưa vào `SoSanhO` thì ô có số đổi ở cột đó không bao giờ được ghi lại, không có lỗi nào. Quét mọi cột khai
    /// trên entity; cột được loại trừ phải ghi đích danh ở đây.
    /// </summary>
    [Fact]
    public void SoSanhO_so_du_moi_cot_khai_tren_hai_entity()
    {
        // Khoá ô + khoá dòng; `CostMissing` bị CHECK buộc khớp `CostUnitAmount`.
        string[] boQuaFact = ["TenantId", "BusinessDate", "Nguon", "SourceLineId", "CostMissing"];
        string[] boQuaGop = ["TenantId", "BusinessDate", "Nguon", "AggregatedAtUtc"];

        foreach (var cot in CotKhai<RptFactSalesLine>(boQuaFact))
        {
            var moi = Fact(DongGoc);
            cot.SetValue(moi, GiaTriKhac(cot, cot.GetValue(moi)));

            Assert.False(SoSanhO.GiongHet([Fact(DongGoc)], Gop(GopGoc), [moi], Gop(GopGoc)), "fact." + cot.Name);
        }

        foreach (var cot in CotKhai<RptAggDailySales>(boQuaGop))
        {
            var moi = Gop(GopGoc);
            cot.SetValue(moi, GiaTriKhac(cot, cot.GetValue(moi)));

            Assert.False(SoSanhO.GiongHet([Fact(DongGoc)], Gop(GopGoc), [Fact(DongGoc)], moi), "gop." + cot.Name);
        }
    }

    private static IEnumerable<PropertyInfo> CotKhai<T>(string[] boQua)
        => typeof(T).GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .Where(x => x.CanWrite && !boQua.Contains(x.Name));

    private static object GiaTriKhac(PropertyInfo cot, object? cu)
        => (Nullable.GetUnderlyingType(cot.PropertyType) ?? cot.PropertyType) switch
        {
            var t when t == typeof(Guid) => Guid.NewGuid(),
            var t when t == typeof(string) => cu + "x",
            var t when t == typeof(decimal) => ((decimal?)cu ?? 0m) + 1m,
            var t when t == typeof(int) => ((int?)cu ?? 0) + 1,
            var t when t == typeof(DateTime) => ((DateTime?)cu ?? Luc).AddSeconds(1),
            var t => throw new NotSupportedException($"Cột `{cot.Name}` kiểu {t.Name}: khai thêm giá trị khác cho kiểu này.")
        };

    [Fact]
    public void SoSanhO_o_trong__thieu_hoac_thua_dong__thang_cot()
    {
        Assert.True(SoSanhO.GiongHet([], null, [], null));
        Assert.False(SoSanhO.GiongHet([Fact(DongGoc)], Gop(GopGoc), [], null));
        Assert.False(SoSanhO.GiongHet([], null, [Fact(DongGoc)], Gop(GopGoc)));
        Assert.False(SoSanhO.GiongHet([Fact(DongGoc)], Gop(GopGoc), [Fact(DongGoc), Fact(DongGoc with { DongNguonId = Guid.NewGuid() })], Gop(GopGoc)));

        // Nửa ra xa số 0, như PostgreSQL ép về `numeric(18,2)`.
        Assert.True(SoSanhO.GiongHet(
            [Fact(DongGoc with { DonGia = 100.13m })], Gop(GopGoc), [Fact(DongGoc with { DonGia = 100.125m })], Gop(GopGoc)));
    }
}
