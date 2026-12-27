using System.Text.RegularExpressions;
using eCommerce.EntityFrameworkCore;
using eCommerce.Kernel.Money;
using eCommerce.Orders;
using eCommerce.Reporting;
using Microsoft.EntityFrameworkCore;
using Volo.Abp;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-002` (`WP-32` lát 2c), phần thuần: tiền giá vốn dòng (`TinhLaiGop`), năm số phí của ô (`TongHopDoanhThu`), hai bản ghi
/// `Rpt*` và mô hình EF. Phần job gọi cổng giá vốn: `ChupGiaVonTests`. CHECK và migration: `PostgreSqlWp32LaiGopSchemaTests`.
/// </summary>
public class LaiGopPhiVaSchemaTests
{
    private static readonly DateOnly Ngay = new(2026, 12, 5);
    private static readonly DateTime Luc = new(2026, 12, 5, 3, 0, 0, DateTimeKind.Utc);
    private static readonly IRoundingPolicy LamTron = new RoundHalfAwayFromZeroPolicy();

    // ═════════════════════════ `TinhLaiGop` — giá vốn ═════════════════════════

    [Fact]
    public void TC48_lam_tron_MOT_lan_o_tien_gia_von_dong__khong_lam_tron_don_gia_truoc()
    {
        // Làm tròn đơn giá trước (1000.13 × 1000) sẽ ra 1.000.130.
        Assert.Equal(Money.Vnd(1_000_125m), TinhLaiGop.GiaVonDong(1000m, 1000.125m, LamTron));
    }

    [Fact]
    public void TC49_gia_von_ky_la_tong_cac_dong_DA_lam_tron()
    {
        var baDong = Enumerable.Repeat(new NhomGiaVon(1m, 0.4m, 1), 3);

        Assert.Equal(Money.Vnd(0m), TinhLaiGop.GiaVon(baDong, LamTron));
        Assert.Equal(Money.Vnd(0m), TinhLaiGop.GiaVon([new NhomGiaVon(1m, 0.4m, 3)], LamTron));   // gộp nhóm không đổi kết quả
        Assert.Equal(Money.Vnd(3m), TinhLaiGop.GiaVon([new NhomGiaVon(1m, 0.5m, 3)], LamTron));   // 0.5 ⇒ 1, không về số chẵn
    }

    [Fact]
    public void TC16_mot_dong_thieu_gia_von__tong_la_null__gia_von_0_thi_van_la_so()
    {
        Assert.Null(TinhLaiGop.GiaVon([new NhomGiaVon(1m, 100m, 1), new NhomGiaVon(1m, null, 1)], LamTron));
        Assert.Equal(Money.Vnd(100m), TinhLaiGop.GiaVon([new NhomGiaVon(1m, 100m, 1), new NhomGiaVon(5m, 0m, 1)], LamTron));
        Assert.Equal(Money.Vnd(0m), TinhLaiGop.GiaVon([], LamTron));
    }

    // ═════════════════════════ năm số phí của ô ═════════════════════════

    private static ChungTuBanHangNguon Don(decimal? phiSan = null, decimal? phiShip = null, bool laDonSan = false)
        => new(NguonBaoCao.DonHang, Guid.NewGuid(), "DH", Ngay, Luc, null, null, null, 0m, phiSan, phiShip, laDonSan);

    private static DongBanHangNguon DongCua(ChungTuBanHangNguon chungTu)
        => new(Guid.NewGuid(), chungTu.ChungTuId, "SKU-A", null, 1m, 100_000m, 0m, 100_000m, null, 0m);

    private static DongTongHopNgay O(params ChungTuBanHangNguon[] chungTu)
        => Assert.Single(TongHopDoanhThu.TinhNgay(chungTu, chungTu.Select(DongCua).ToList()).TongHop);

    [Theory]
    [InlineData(new[] { "0.0040", "0.0040", "0.0040" }, "0.01")]   // làm tròn từng đơn ⇒ 0
    [InlineData(new[] { "1234.5678" }, "1234.57")]                 // làm tròn theo số lẻ của VND ⇒ 1235
    [InlineData(new[] { "0.0050" }, "0.01")]                       // `ToEven` ⇒ 0.00
    public void TC90_lam_tron_mot_lan_o_tong_o__ca_hai_cot_phi(string[] phi, string mongDoi)
    {
        static decimal So(string x) => decimal.Parse(x, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Equal(So(mongDoi), O([.. phi.Select(x => Don(phiSan: So(x)))]).PhiSan);
        Assert.Equal(So(mongDoi), O([.. phi.Select(x => Don(phiShip: So(x)))]).PhiShipThucTe);
    }

    [Fact]
    public void TC90_phi_lam_tron_ve_0_van_dem_la_cho_settlement()
    {
        var o = O(Don(phiSan: 0.0040m, laDonSan: true));

        Assert.Equal((0m, 1, 0), (o.PhiSan, o.SoDonCoPhiSan, o.SoDonThieuPhiSan));
    }

    [Fact]
    public void TC72_don_chua_co_phi_khong_gop__o_khong_don_nao_mang_phi_thi_0__don_san_co_phi_du_kien_dem_1()
    {
        var o = O(Don(), Don(phiSan: 20_000m, phiShip: 15_000m, laDonSan: true));
        Assert.Equal((20_000m, 15_000m, 1), (o.PhiSan, o.PhiShipThucTe, o.SoDonCoPhiSan));

        var khongPhi = O(Don(), Don());
        Assert.Equal((0m, 0m, 0), (khongPhi.PhiSan, khongPhi.PhiShipThucTe, khongPhi.SoDonCoPhiSan));
    }

    [Fact]
    public void TC72_TC91_o_BanLe_ghi_0_o_ca_nam_so__ke_ca_khi_cung_ngay_co_don_hang()
    {
        var hoaDon = Don() with { Nguon = NguonBaoCao.BanLe };
        var don = Don(laDonSan: true);

        var tongHop = TongHopDoanhThu.TinhNgay([hoaDon, don], [DongCua(hoaDon), DongCua(don)]).TongHop;

        var banLe = Assert.Single(tongHop, x => x.Nguon == NguonBaoCao.BanLe);
        Assert.Equal(
            (0m, 0m, 0, 0, 0),
            (banLe.PhiSan, banLe.PhiShipThucTe, banLe.SoDonCoPhiSan, banLe.SoDonThieuPhiShip, banLe.SoDonThieuPhiSan));

        var donHang = Assert.Single(tongHop, x => x.Nguon == NguonBaoCao.DonHang);
        Assert.Equal((1, 1), (donHang.SoDonThieuPhiShip, donHang.SoDonThieuPhiSan));   // đối chứng
    }

    [Fact]
    public void TC91_dem_don_chua_co_so_phi__phi_0_la_da_biet__don_web_khong_dem_thieu_phi_san()
    {
        var motDonCoShip = O(Don(phiShip: 15_000m), Don(), Don());
        Assert.Equal((2, 15_000m), (motDonCoShip.SoDonThieuPhiShip, motDonCoShip.PhiShipThucTe));

        Assert.Equal(0, O(Don(phiShip: 0m)).SoDonThieuPhiShip);
        Assert.Equal(0, O(Don()).SoDonThieuPhiSan);
        Assert.Equal(1, O(Don(laDonSan: true)).SoDonThieuPhiSan);
        Assert.Equal(0, O(Don(phiSan: 0m, laDonSan: true)).SoDonThieuPhiSan);
    }

    /// <summary>TC-91 ⑧: hai số đếm dùng đúng tập đơn của `DocumentCount`, nếu không nhãn "n/m đơn" có thể có n lớn hơn m.</summary>
    [Fact]
    public void TC91_don_khong_co_dong_nao__DocumentCount_va_nam_so_phi_khong_doi()
    {
        var coDong = Don(phiShip: 15_000m);
        var khongDong = Don(phiSan: 9_000m, laDonSan: true);
        var khongDongThieuPhi = Don(laDonSan: true);

        var truoc = O(coDong);
        var sau = Assert.Single(
            TongHopDoanhThu.TinhNgay([coDong, khongDong, khongDongThieuPhi], [DongCua(coDong)]).TongHop);

        Assert.Equal(truoc, sau);
        Assert.Equal((1, 0m, 0, 0, 0), (sau.SoChungTu, sau.PhiSan, sau.SoDonCoPhiSan, sau.SoDonThieuPhiShip, sau.SoDonThieuPhiSan));
    }

    [Fact]
    public void Anh_xa_don_hang_lay_dung_phi_san__phi_ship_THUC_TRA__va_ChannelShopId()
    {
        var don = new Order(Guid.NewGuid(), "DH-PHI", "shopee") { ChannelFeeAmount = 1234.5678m, ChannelShopId = Guid.NewGuid() };
        don.DatVanChuyen(phiShipBaoKhach: 30_000m, phiShipThucTe: 22_000m);

        var (chungTu, _) = AnhXaNguonBanHang.TuDonHang(don, [], default, don.CreationTime);
        Assert.Equal((1234.5678m, 22_000m, true), (chungTu.PhiSan!.Value, chungTu.PhiShipThucTe!.Value, chungTu.LaDonSan));

        // Đơn sàn CHƯA có số phí vẫn là đơn sàn: cờ suy từ `ChannelShopId`, không suy từ việc đã có phí.
        var (chuaCoPhi, _) = AnhXaNguonBanHang.TuDonHang(
            new Order(Guid.NewGuid(), "DH-SAN", "shopee") { ChannelShopId = Guid.NewGuid() }, [], default, default);
        Assert.Equal((null, null, true), (chuaCoPhi.PhiSan, chuaCoPhi.PhiShipThucTe, chuaCoPhi.LaDonSan));

        var (web, _) = AnhXaNguonBanHang.TuDonHang(new Order(Guid.NewGuid(), "DH-WEB", "web"), [], default, default);
        Assert.Equal((null, null, false), (web.PhiSan, web.PhiShipThucTe, web.LaDonSan));
    }

    // ═════════════════════════ bản ghi `Rpt*` ═════════════════════════

    [Fact]
    public void Dong_tong_hop_ghi_dung_nam_cot_phi__khong_bao_gio_NULL()
    {
        var dong = new DongTongHopNgay(Ngay, NguonBaoCao.DonHang, 9, 9, 9m, 900m, 0m, 900m, 0m, 1.11m, 2.22m, 3, 4, 5);
        var agg = RptAggDailySales.TuTongHop(Guid.NewGuid(), dong, Luc);

        Assert.Equal(
            (1.11m, 2.22m, 3, 4, 5),
            (agg.ChannelFeeAmount, agg.ShippingFeeActualAmount, agg.SettlementPendingCount, agg.ShippingFeeMissingCount,
                agg.ChannelFeeMissingCount));
    }

    private static DongSuKienBanHang SuKien(decimal? donGiaVon)
        => new(Ngay, NguonBaoCao.BanLe, Guid.NewGuid(), Guid.NewGuid(), "HD-1", null, null, null, "SKU-A", null,
            1m, 1m, 0m, 1m, null, 0m, Luc) { DonGiaVon = donGiaVon };

    [Theory]
    [InlineData(null, true)]
    [InlineData("0", false)]             // 0 là giá vốn hợp lệ
    [InlineData("12345.6789", false)]    // TC-47: chép nguyên bốn chữ số
    public void TC16_TC45_TC47_fact_giu_nguyen_don_gia_von__co_CostMissing_khop(string? gia, bool thieu)
    {
        decimal? donGia = gia is null ? null : decimal.Parse(gia, System.Globalization.CultureInfo.InvariantCulture);
        var fact = RptFactSalesLine.TuSuKien(Guid.NewGuid(), SuKien(donGia));

        Assert.Equal((donGia, thieu), (fact.CostUnitAmount, fact.CostMissing));
    }

    [Fact]
    public void Don_gia_von_AM_thi_NEM_Reports_0004()
    {
        var loi = Assert.Throws<BusinessException>(() => RptFactSalesLine.TuSuKien(Guid.NewGuid(), SuKien(-0.0001m)));
        Assert.Equal(ReportingErrorCodes.DoanhThuAm, loi.Code);
    }

    // ═════════════════════════ mô hình EF ═════════════════════════

    private static eCommerceDbContext Db()
        => new(new DbContextOptionsBuilder<eCommerceDbContext>()
            .UseNpgsql("Host=khong-ket-noi;Database=khong-ket-noi")
            .Options);

    [Fact]
    public void TC46_CostUnitAmount_la_numeric_18_4__hai_cot_tien_phi_la_18_2()
    {
        using var db = Db();
        var giaVon = db.Model.FindEntityType(typeof(RptFactSalesLine))!.FindProperty(nameof(RptFactSalesLine.CostUnitAmount))!;
        Assert.Equal((18, 4, true), (giaVon.GetPrecision(), giaVon.GetScale(), giaVon.IsNullable));

        var agg = db.Model.FindEntityType(typeof(RptAggDailySales))!;

        foreach (var ten in new[] { nameof(RptAggDailySales.ChannelFeeAmount), nameof(RptAggDailySales.ShippingFeeActualAmount) })
        {
            var cot = agg.FindProperty(ten)!;
            Assert.Equal((18, 2, true), (cot.GetPrecision(), cot.GetScale(), cot.IsNullable));
        }
    }

    [Fact]
    public void TC75_khong_bang_Rpt_nao_luu_lai_gop()
    {
        using var db = Db();
        var rpt = db.Model.GetEntityTypes().Where(x => x.GetTableName()?.StartsWith("Rpt", StringComparison.Ordinal) == true).ToList();

        Assert.True(rpt.Count >= 8, $"Chỉ thấy {rpt.Count} bảng `Rpt*` — phép quét hỏng.");

        var viPham = rpt
            .SelectMany(e => e.GetProperties().Select(p => $"{e.GetTableName()}.{p.Name}/{p.GetColumnName()}"))
            .Where(x => Regex.IsMatch(x, "GrossProfit", RegexOptions.IgnoreCase));

        Assert.Empty(viPham);
    }
}
