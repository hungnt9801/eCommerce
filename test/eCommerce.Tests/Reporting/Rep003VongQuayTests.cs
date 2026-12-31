using eCommerce.Kernel.Money;
using eCommerce.Reporting;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-003` lát 8, hàm thuần của vòng quay (`REP-003-arch` §5.4, `rep-003` §5.2): kỳ, tập ô phải tính lại, công thức và phân
/// loại. BR-REP-003-002, BR-REP-003-009, BR-REP-003-013; `D-576`, `D-723`, `D-724`, `D-752`, `D-753`; TC-13, TC-25, TC-28.
/// </summary>
public class Rep003VongQuayTests
{
    private static readonly Guid KhoA = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid KhoB = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");
    private static readonly IRoundingPolicy LamTron = new RoundHalfAwayFromZeroPolicy();

    private static DateOnly N(int nam, int thang, int ngay) => new(nam, thang, ngay);

    private static DateOnly T(int thang, int ngay) => new(2026, thang, ngay);

    // ═════════════════════════ Kỳ (`D-723`) ═════════════════════════

    [Theory]
    [InlineData(2026, 9, 14, "")]                                      // thứ Hai giữa tháng: không là cuối kỳ nào
    [InlineData(2026, 9, 13, "T 2026-09-07")]                          // Chủ nhật
    [InlineData(2026, 8, 31, "H 2026-08-01")]                          // cuối tháng, không cuối quý
    [InlineData(2026, 12, 31, "H 2026-12-01|Q 2026-10-01")]            // cuối quý, thứ Năm
    [InlineData(2024, 6, 30, "T 2024-06-24|H 2024-06-01|Q 2024-04-01")] // cả ba cùng ngày cuối
    [InlineData(2028, 2, 29, "H 2028-02-01")]                          // năm nhuận
    [InlineData(2028, 2, 28, "")]
    public void BR002_D723_ky_ket_thuc_tai_mot_ngay(int nam, int thang, int ngay, string mong)
    {
        var ky = KyVongQuay.KetThucTai(N(nam, thang, ngay));

        Assert.Equal(mong, string.Join('|', ky.Select(x => $"{x.TienTo} {x.Tu:yyyy-MM-dd}")));
        Assert.All(ky, x => Assert.Equal(N(nam, thang, ngay), x.Den));
    }

    [Fact]
    public void BR013_so_ngay_cua_ky_tinh_ca_hai_dau()
    {
        var ky = KyVongQuay.KetThucTai(N(2024, 6, 30));

        Assert.Equal([7, 30, 91], ky.Select(x => x.SoNgay));
    }

    // ═════════════════════════ Tập ô phải tính lại (`REP-003-arch` §5.4) ═════════════════════════

    private static KyDaChot Chot(DateOnly tu, DateOnly den) => new(Guid.NewGuid(), tu, den, DateTime.UtcNow);

    private static TapNgay Tap(
        DateOnly homNay, DateOnly[]? thieu = null, DateOnly[]? ton = null, DateOnly[]? giaVon = null, params KyDaChot[] chot)
        => TapNgayVongQuay.Tinh(homNay, thieu ?? [], ton ?? [], giaVon ?? [], chot);

    [Fact]
    public void D723_4_ky_dang_chay_khong_vao_tap__ke_ca_ket_thuc_dung_hom_nay()
    {
        var chuNhat = T(9, 13);

        Assert.Empty(Tap(chuNhat, thieu: [chuNhat], ton: [T(9, 10)], giaVon: [T(9, 10)]).CacNgay);
        Assert.Equal([chuNhat], Tap(chuNhat.AddDays(1), thieu: [chuNhat], ton: [T(9, 10)]).CacNgay);
    }

    /// <summary>Ảnh tồn chạm kỳ khi nằm trong `[Tu − 1, Den]` (số dư đầu chép từ `Tu − 1`).</summary>
    [Theory]
    [InlineData(5, false, true)]     // Tu − 2 của tuần 07–13: chỉ tuần trước (kết thúc 06)
    [InlineData(6, true, true)]      // Tu − 1: cả hai tuần
    [InlineData(7, true, false)]
    [InlineData(13, true, false)]
    public void D723_anh_ton_vua_ghi_cham_ky_tu_ngay_truoc_dau_ky(int ngay, bool tuan13, bool tuan06)
    {
        var tap = Tap(T(9, 15), ton: [T(9, ngay)]).CacNgay;

        Assert.Equal(tuan13, tap.Contains(T(9, 13)));
        Assert.Equal(tuan06, tap.Contains(T(9, 6)));
    }

    /// <summary>Giá vốn bán đổi chỉ chạm kỳ chứa ngày đó, không chạm kỳ bắt đầu hôm sau.</summary>
    [Fact]
    public void D723_gia_von_ban_doi_chi_cham_ky_chua_ngay()
    {
        Assert.Equal([T(9, 6)], Tap(T(9, 15), giaVon: [T(9, 6)]).CacNgay);
        Assert.Equal([T(9, 13)], Tap(T(9, 15), giaVon: [T(9, 7)]).CacNgay);
    }

    [Fact]
    public void D723_2_mot_o_la_mot_ngay_cuoi_ky__khong_lap__tang_dan()
    {
        // Ngày 04/06/2024 chạm tuần kết thúc 09/06, tháng 6 và quý 2; hai nguồn cùng trỏ vẫn mỗi ô một lần.
        var tap = Tap(N(2024, 7, 1), thieu: [N(2024, 6, 30), N(2024, 6, 2)], ton: [N(2024, 6, 4)], giaVon: [N(2024, 6, 4)]);

        Assert.Equal([N(2024, 6, 2), N(2024, 6, 9), N(2024, 6, 30)], tap.CacNgay);
        Assert.Equal(0, tap.SoNgayDaChot);
    }

    /// <summary>`D-723` (1): chỉ xét `PeriodEnd`. Ngày ảnh tồn thuộc kỳ đã chốt vẫn làm kỳ lấn sang phần mở được tính lại.</summary>
    [Fact]
    public void D723_1_o_co_PeriodEnd_da_chot_bi_bo__ky_lan_sang_ngay_mo_van_tinh()
    {
        var thang9 = Chot(T(9, 1), T(9, 30));

        var tap = Tap(T(10, 14), ton: [T(9, 30)], chot: thang9);

        // Tuần 28/09–04/10 bắt đầu trong tháng đã chốt nhưng kết thúc ở ngày mở.
        Assert.Equal([T(10, 4)], tap.CacNgay);
        // Ô 30/09 (tháng 9, quý 3) thuộc kỳ đã chốt.
        Assert.Equal(1, tap.SoNgayDaChot);
    }

    // ═════════════════════════ Công thức một dòng — TC-28 ═════════════════════════

    private static DongVongQuay Dong(
        int soNgayKy = 30, decimal openingQty = 10m, decimal? openingValue = 100m, decimal closingQty = 10m,
        decimal? closingValue = 100m, decimal? cogs = 100m, decimal saleQty = 1m, int? coveredDays = null,
        NguongLuanChuyen? nguong = null)
        => TinhVongQuay.TinhDong(
            KhoA, "S", soNgayKy, coveredDays ?? soNgayKy, openingQty, openingValue, closingQty, closingValue, cogs, saleQty,
            nguong ?? NguongLuanChuyen.MacDinh);

    /// <summary>(i) tiền chia tiền, không dùng số lượng.</summary>
    [Fact]
    public void TC28_i_vong_quay_la_tien_chia_tien()
    {
        var x = Dong(openingQty: 100m, openingValue: 1_000_000m, closingQty: 0m, closingValue: 0m, cogs: 1_000_000m, saleQty: 100m);

        Assert.Equal((2.000000m, 15, false), (x.TurnoverRatio, x.DaysOfInventory, x.CostMissing));
    }

    [Fact]
    public void TC28_ii_gia_tri_hai_dau_bang_0__vong_quay_trong_khong_chia_0()
    {
        var x = Dong(openingValue: 0m, closingValue: 0m);

        Assert.Equal(((decimal?)null, (int?)null, false), (x.TurnoverRatio, x.DaysOfInventory, x.CostMissing));
        Assert.Equal(MovementClass.Unclassified, x.MovementClass);
    }

    [Fact]
    public void TC28_iii_co_ton_ma_khong_ban__vong_quay_0__ngay_ton_trong__Dead()
    {
        var x = Dong(cogs: 0m, saleQty: 0m);

        Assert.Equal(((decimal?)0m, (int?)null, MovementClass.Dead), (x.TurnoverRatio, x.DaysOfInventory, x.MovementClass));
    }

    /// <summary>`D-576` (2), BR-009: không có hàng thì giá trị `0` xác định; có hàng mà thiếu giá thì cả dòng thiếu.</summary>
    [Fact]
    public void TC28_iv_so_luong_0_thi_gia_tri_0__so_luong_khac_0_thieu_gia_thi_CostMissing_va_nam_truong_trong()
    {
        var hetHang = Dong(openingQty: 0m, openingValue: null);
        Assert.Equal(((decimal?)0m, false), (hetHang.OpeningValueAmount, hetHang.CostMissing));

        foreach (var x in new[] { Dong(openingValue: null), Dong(closingValue: null), Dong(cogs: null) })
        {
            Assert.True(x.CostMissing);
            Assert.Equal(
                ((decimal?)null, (decimal?)null, (decimal?)null, (decimal?)null, (int?)null),
                (x.CogsAmount, x.OpeningValueAmount, x.ClosingValueAmount, x.TurnoverRatio, x.DaysOfInventory));
        }
    }

    [Fact]
    public void TC28_v_CostMissing_thi_Unclassified_khong_phai_Fast()
    {
        var x = Dong(cogs: null);

        Assert.Equal(MovementClass.Unclassified, x.MovementClass);
    }

    [Fact]
    public void TC28_vi_ton_binh_quan_hai_dau__chay_hai_lan_giong_het()
    {
        var x = Dong(openingQty: 100m, closingQty: 0m);

        Assert.Equal(50m, x.AverageQty);
        Assert.Equal(x, Dong(openingQty: 100m, closingQty: 0m));
    }

    /// <summary>(vii) làm tròn `AwayFromZero`, không cắt: 30/7 ⇒ 4; 31/2 = 15,5 ⇒ 16.</summary>
    [Theory]
    [InlineData(30, 700, 4)]
    [InlineData(31, 200, 16)]
    public void TC28_vii_ngay_ton_lam_tron(int soNgayKy, int cogs, int mong)
    {
        var x = Dong(soNgayKy: soNgayKy, cogs: cogs);

        Assert.Equal(mong, x.DaysOfInventory);
    }

    [Fact]
    public void D576_1_vong_quay_lam_tron_6_chu_so()
    {
        var x = Dong(openingValue: 300m, closingQty: 0m, closingValue: null, cogs: 100m);

        Assert.Equal(0.666667m, x.TurnoverRatio);
    }

    // ═════════════════════════ Phân loại — `D-752` ⑥ (i), `D-576` (4) ═════════════════════════

    [Theory]
    [InlineData(30, MovementClass.Fast)]
    [InlineData(31, MovementClass.Moving)]
    [InlineData(90, MovementClass.Moving)]
    [InlineData(91, MovementClass.Slow)]
    [InlineData(180, MovementClass.Slow)]
    [InlineData(181, MovementClass.Dead)]
    public void D752_i_ba_nguong_la_can_tren_tinh_ca(int ngayTon, MovementClass mong)
    {
        // Giá vốn bằng giá trị bình quân ⇒ vòng quay 1 ⇒ ngày tồn đúng bằng số ngày của kỳ.
        var x = Dong(soNgayKy: ngayTon);

        Assert.Equal((ngayTon, mong), (x.DaysOfInventory, x.MovementClass));
    }

    [Theory]
    [InlineData(10, MovementClass.Fast)]
    [InlineData(11, MovementClass.Moving)]
    [InlineData(21, MovementClass.Slow)]
    [InlineData(31, MovementClass.Dead)]
    public void D752_3_nguong_truyen_vao_duoc_dung(int ngayTon, MovementClass mong)
        => Assert.Equal(mong, Dong(soNgayKy: ngayTon, nguong: new NguongLuanChuyen(10, 20, 30)).MovementClass);

    /// <summary>`Dead` theo số lượng đi TRƯỚC ngưỡng; hết hàng mà không bán thì không phải `Dead` theo số lượng.</summary>
    [Fact]
    public void D576_4_Dead_theo_so_luong_truoc_nguong()
    {
        var khongBan = Dong(soNgayKy: 5, saleQty: 0m);
        Assert.Equal((5, MovementClass.Dead), (khongBan.DaysOfInventory, khongBan.MovementClass));

        Assert.Equal(MovementClass.Dead, Dong(cogs: null, saleQty: 0m).MovementClass);
        Assert.Equal(MovementClass.Fast, Dong(soNgayKy: 5, closingQty: 0m, saleQty: 0m).MovementClass);
    }

    [Theory]
    [InlineData(null, 30, 90, 180, false)]
    [InlineData("30,90,180", 30, 90, 180, false)]
    [InlineData(" 10 , 20 , 30 ", 10, 20, 30, false)]
    [InlineData("", 30, 90, 180, true)]
    [InlineData("30,90", 30, 90, 180, true)]
    [InlineData("30,90,180,360", 30, 90, 180, true)]
    [InlineData("90,30,180", 30, 90, 180, true)]
    [InlineData("30,30,180", 30, 90, 180, true)]
    [InlineData("30,90,90", 30, 90, 180, true)]
    [InlineData("0,1,2", 30, 90, 180, true)]
    [InlineData("-1,20,30", 30, 90, 180, true)]
    [InlineData("a,b,c", 30, 90, 180, true)]
    public void D752_setting_nguong_sai_thi_mac_dinh_va_bao_sai(string? giaTri, int nhanh, int trungBinh, int cham, bool sai)
    {
        var x = ReportingSettingNames.DocNguongLuanChuyen(giaTri, out var baoSai);

        Assert.Equal((new NguongLuanChuyen(nhanh, trungBinh, cham), sai), (x, baoSai));
    }

    // ═════════════════════════ Ghép một kỳ — TC-13, TC-25, `D-724`, `D-753` ═════════════════════════

    private static readonly KyVongQuay Thang9 = new(LoaiKyVongQuay.Thang, new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 30));

    private static TonTrongKy Ton(
        Guid? kho = null, string sku = "S", int soNgay = 30, decimal banQty = 1m, SoCuoiNgayKy? truoc = null,
        SoCuoiNgayKy? cuoi = null)
        => new(kho ?? KhoA, sku, soNgay, banQty, truoc ?? new SoCuoiNgayKy(10m, 100m), cuoi ?? new SoCuoiNgayKy(10m, 100m));

    private static IReadOnlyList<DongVongQuay> Tinh(IReadOnlyList<TonTrongKy> ton, params NhomBanKy[] ban)
        => TinhVongQuay.Tinh(Thang9, ton, ban, NguongLuanChuyen.MacDinh, LamTron);

    /// <summary>BR-013: chỉ 20/30 ngày có ảnh ⇒ `CoveredDays = 20`, ngày tồn vẫn chia theo 30.</summary>
    [Fact]
    public void TC25_BR013_CoveredDays_thieu_ngay__ngay_ton_van_theo_so_ngay_ky()
    {
        var x = Assert.Single(Tinh([Ton(soNgay: 20)], new NhomBanKy(KhoA, "S", 1m, 100m, 1)));

        Assert.Equal((20, 1.000000m, 30), (x.CoveredDays, x.TurnoverRatio, x.DaysOfInventory));
    }

    /// <summary>TC-13, BR-009: một dòng thiếu giá vốn ⇒ không cộng phần còn lại; giá vốn `0` là số đã biết.</summary>
    [Fact]
    public void TC13_BR009_thieu_gia_von_mot_dong_ban__nam_truong_trong__gia_von_0_khong_la_thieu()
    {
        var thieu = Assert.Single(Tinh([Ton()], new NhomBanKy(KhoA, "S", 3m, 10m, 1), new NhomBanKy(KhoA, "S", 5m, null, 1)));

        Assert.True(thieu.CostMissing);
        Assert.Equal(
            ((decimal?)null, (decimal?)null, (decimal?)null, (decimal?)null, (int?)null),
            (thieu.CogsAmount, thieu.OpeningValueAmount, thieu.ClosingValueAmount, thieu.TurnoverRatio, thieu.DaysOfInventory));
        Assert.Equal((10m, 10m, 10m), (thieu.OpeningQty, thieu.ClosingQty, thieu.AverageQty));

        var khong = Assert.Single(Tinh([Ton()], new NhomBanKy(KhoA, "S", 3m, 0m, 1)));
        Assert.Equal(((decimal?)0m, false), (khong.CogsAmount, khong.CostMissing));
    }

    /// <summary>TC-13 ca ba: chỉ thiếu giá trị cuối kỳ thì giá vốn hàng bán cũng trống (tất cả hoặc không).</summary>
    [Fact]
    public void TC13_D576_3_chi_thieu_gia_tri_cuoi_ky__CogsAmount_cung_trong()
    {
        var x = Assert.Single(Tinh([Ton(cuoi: new SoCuoiNgayKy(10m, null))], new NhomBanKy(KhoA, "S", 1m, 100m, 1)));

        Assert.Equal((true, (decimal?)null), (x.CostMissing, x.CogsAmount));
    }

    /// <summary>Giá vốn làm tròn theo DÒNG rồi nhân số dòng (`D-566`): 3 dòng 0,5 ⇒ 3, không phải 2.</summary>
    [Fact]
    public void D566_gia_von_lam_tron_tung_dong_roi_cong()
    {
        var x = Assert.Single(Tinh([Ton()], new NhomBanKy(KhoA, "S", 1m, 0.5m, 3)));

        Assert.Equal((decimal?)3m, x.CogsAmount);
    }

    [Fact]
    public void D723_gia_von_chi_cong_dong_ban_cua_dung_kho_va_SKU()
    {
        var dong = Tinh(
            [Ton(KhoA, "S"), Ton(KhoB, "S"), Ton(KhoA, "K")],
            new NhomBanKy(KhoA, "S", 1m, 10m, 1), new NhomBanKy(KhoB, "S", 1m, 20m, 1), new NhomBanKy(KhoA, "K ", 1m, 30m, 1));

        Assert.Equal(
            [(KhoA, "K", (decimal?)30m), (KhoA, "S", 10m), (KhoB, "S", 20m)],
            dong.Select(x => (x.KhoId, x.Sku, x.CogsAmount)));
    }

    /// <summary>
    /// `D-724`, TC-55: kho A bán 3, online 5 trống kho ⇒ dòng kho A VÀ kho B đều thiếu, số lượng vẫn đủ; SKU khác không bị.
    /// </summary>
    [Fact]
    public void TC55_D724_fact_trong_kho__moi_kho_cua_SKU_CostMissing__SKU_khac_van_co_so()
    {
        var dong = Tinh(
            [Ton(KhoA, "S", banQty: 3m), Ton(KhoB, "S", banQty: 0m), Ton(KhoA, "K")],
            new NhomBanKy(KhoA, "S", 3m, 10m, 1), new NhomBanKy(null, "S", 5m, 10m, 1), new NhomBanKy(KhoA, "K", 1m, 100m, 1));

        var khac = dong.Single(x => x.Sku == "K");
        Assert.Equal(((decimal?)100m, false), (khac.CogsAmount, khac.CostMissing));

        var cuaS = dong.Where(x => x.Sku == "S").ToList();
        Assert.Equal(2, cuaS.Count);
        Assert.All(cuaS, x =>
        {
            Assert.True(x.CostMissing);
            Assert.Equal(
                ((decimal?)null, (decimal?)null, (decimal?)null, (decimal?)null, (int?)null),
                (x.CogsAmount, x.OpeningValueAmount, x.ClosingValueAmount, x.TurnoverRatio, x.DaysOfInventory));
            Assert.Equal((10m, 10m), (x.OpeningQty, x.ClosingQty));
        });

        // `D-576` (4): có tồn mà không xuất bán ⇒ `Dead`, còn lại chưa phân loại được.
        Assert.Equal(
            [MovementClass.Unclassified, MovementClass.Dead],
            cuaS.OrderBy(x => x.KhoId).Select(x => x.MovementClass));
    }

    /// <summary>`D-753`: cờ đầu kỳ chưa biết ⇒ cả dòng thiếu kể cả khi tồn đầu bằng `0`.</summary>
    [Fact]
    public void D753_dau_ky_chua_biet__CostMissing_ke_ca_khi_OpeningQty_bang_0()
    {
        var ton = new TonTrongKy(KhoA, "S", 10, 1m, null, new SoCuoiNgayKy(10m, 100m), TonDauNgayDau: 0m, DauKyChuaBiet: true);

        var x = Assert.Single(Tinh([ton], new NhomBanKy(KhoA, "S", 1m, 10m, 1)));

        Assert.Equal((true, (decimal?)null, 0m), (x.CostMissing, x.OpeningValueAmount, x.OpeningQty));

        // Đối chiếu: cùng dòng không bật cờ thì giá trị đầu kỳ `0` xác định.
        var co = Assert.Single(Tinh([ton with { DauKyChuaBiet = false }], new NhomBanKy(KhoA, "S", 1m, 10m, 1)));
        Assert.Equal((false, (decimal?)0m), (co.CostMissing, co.OpeningValueAmount));
    }

    /// <summary>Thiếu ảnh `PeriodStart − 1` ⇒ lấy `OpeningQty` ngày đầu có ảnh; khác `0` thì giá trị chưa biết.</summary>
    [Theory]
    [InlineData(0, false)]
    [InlineData(4, true)]
    public void D576_2_thieu_anh_truoc_ky(int tonDau, bool thieu)
    {
        var ton = new TonTrongKy(KhoA, "S", 10, 1m, null, new SoCuoiNgayKy(10m, 100m), TonDauNgayDau: tonDau);

        var x = Assert.Single(Tinh([ton], new NhomBanKy(KhoA, "S", 1m, 10m, 1)));

        Assert.Equal(((decimal)tonDau, thieu), (x.OpeningQty, x.CostMissing));
    }

    /// <summary>Thiếu ảnh ngày cuối kỳ ⇒ chưa biết tồn thật cuối kỳ: thiếu cả khi số thấy lần cuối là `0` (`§5.4`).</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public void D576_thieu_anh_cuoi_ky__CostMissing_ke_ca_khi_so_cuoi_bang_0(int tonCuoi)
    {
        var ton = new TonTrongKy(
            KhoA, "S", 10, 1m, new SoCuoiNgayKy(10m, 100m), null, TonCuoiNgayCuoi: tonCuoi);

        var x = Assert.Single(Tinh([ton], new NhomBanKy(KhoA, "S", 1m, 10m, 1)));

        Assert.Equal(((decimal)tonCuoi, true), (x.ClosingQty, x.CostMissing));
    }

    [Fact]
    public void D723_tap_dong_chi_gom_cap_co_anh_trong_ky()
        => Assert.Empty(Tinh([Ton(soNgay: 0)]));
}
