using eCommerce.Reporting;
using Volo.Abp.Settings;

namespace eCommerce.Tests.Reporting;

/// <summary>
/// `REP-003-arch` §9.1 lát 7b — tập ngày đích của làn hiệu suất kênh, "ngày giống hệt" và công tắc L2 (hàm thuần).
/// BR-REP-003-013.
/// </summary>
public class Rep003TapNgayKenhTests
{
    private static DateOnly D(int ngay) => new(2026, 12, ngay);

    /// <summary>Giờ VN <paramref name="gio"/> của ngày, đổi ra UTC.</summary>
    private static DateTime Luc(int ngay, double gio = 10) => NgayKinhDoanh.BatDauUtc(D(ngay)).AddHours(gio);

    private static MocSuKien Sk(int goc, int heThong, double gio = 10) => new(Luc(goc), Luc(heThong, gio));

    /// <summary>Kỳ 1–7 chốt 09:00 ngày 8.</summary>
    private static readonly KyDaChot K = new(Guid.NewGuid(), new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 7), Luc(8, 9));

    /// <summary>Kỳ 10–12 chốt 09:00 ngày 14.</summary>
    private static readonly KyDaChot K2 = new(Guid.NewGuid(), new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 12), Luc(14, 9));

    private static TapKenh Tinh(
        DateOnly[]? oGop = null,
        DateOnly[]? matGop = null,
        MocSuKien[]? moi = null,
        DateOnly[]? doiSoat = null,
        KhoangKy[]? kyDoi = null,
        MocSuKien[]? suKienKy = null,
        KyDaChot[]? ky = null)
        => TapNgayKenh.Tinh(
            new NguonTapNgayKenh(oGop ?? [], matGop ?? [], moi ?? [], doiSoat ?? [], kyDoi ?? [], suKienKy ?? []),
            ky ?? [K, K2], 7);

    [Theory]
    [InlineData("a")]
    [InlineData("b")]
    [InlineData("d")]
    public void Phan_a_b_d__ngay_mo_vao_Ghi__ngay_da_chot_bo_han(string phan)
    {
        DateOnly[] ngay = [D(20), D(3), D(11), D(9)];

        var tap = phan switch
        {
            "a" => Tinh(oGop: ngay),
            "b" => Tinh(matGop: ngay),
            _ => Tinh(doiSoat: ngay)
        };

        Assert.Equal([D(9), D(20)], tap.Ghi);
        Assert.Empty(tap.ChiSo);
        Assert.Empty(tap.AnhChot);
    }

    [Fact]
    public void Phan_c__ngay_goc_mo__Ghi_ngay_goc()
    {
        var tap = Tinh(moi: [Sk(9, 20)]);

        Assert.Equal([D(9)], tap.Ghi);
        Assert.Empty(tap.ChiSo);
    }

    [Fact]
    public void Phan_c__su_kien_thuoc_anh_chot__chi_vao_ChiSo__dem_theo_ky()
    {
        var tap = Tinh(moi: [Sk(3, 8, 8), Sk(4, 7), Sk(11, 13)]);

        Assert.Empty(tap.Ghi);
        Assert.Equal([D(3), D(4), D(11)], tap.ChiSo);
        Assert.Equal([new SuKienAnhChot(K, 2), new SuKienAnhChot(K2, 1)], tap.AnhChot);
    }

    [Fact]
    public void Phan_c__ghi_sau_chot__ngay_ghi_mo__Ghi_ngay_ghi()
    {
        var tap = Tinh(moi: [Sk(3, 8, 10)]);

        Assert.Equal([D(8)], tap.Ghi);
        Assert.Empty(tap.ChiSo);
    }

    [Fact]
    public void Phan_c__ngay_ghi_thuoc_ky_hai__moc_truoc_chot_ky_hai__chi_vao_ChiSo()
    {
        var tap = Tinh(moi: [Sk(3, 11)]);

        Assert.Empty(tap.Ghi);
        Assert.Equal([D(11)], tap.ChiSo);
        Assert.Equal([new SuKienAnhChot(K2, 1)], tap.AnhChot);
    }

    [Fact]
    public void Phan_c__moc_sau_chot_ky_hai__ngay_da_chot_VAN_vao_Ghi_de_cong_0011_gap()
    {
        // Dòng kỳ ghi ngoài cửa chốt: K2 "chốt" lúc 09:00 ngày 11, sự kiện ghi 10:00 cùng ngày.
        var tap = Tinh(moi: [Sk(3, 11, 10)], ky: [K, K2 with { ChotLucUtc = Luc(11, 9) }]);

        Assert.Equal([D(11)], tap.Ghi);
        Assert.Empty(tap.ChiSo);
    }

    [Fact]
    public void Phan_e__lay_ca_ngay_goc_va_ngay_ghi__mo_vao_Ghi__da_chot_vao_ChiSo()
    {
        // Kỳ 1–7 vừa chốt lại: đơn gốc ngày 3 ghi ngày 9 (mở); đơn gốc ngày 4 ghi ngày 11 (đã chốt).
        var tap = Tinh(kyDoi: [new KhoangKy(D(1), D(7))], suKienKy: [Sk(3, 9), Sk(4, 11)]);

        Assert.Equal([D(9)], tap.Ghi);
        Assert.Equal([D(3), D(4), D(11)], tap.ChiSo);
        Assert.Empty(tap.AnhChot);
    }

    [Fact]
    public void Phan_e__ky_mo_lai__ca_hai_ngay_mo_vao_Ghi()
    {
        var tap = Tinh(kyDoi: [new KhoangKy(D(1), D(7))], suKienKy: [Sk(3, 9)], ky: []);

        Assert.Equal([D(3), D(9)], tap.Ghi);
        Assert.Empty(tap.ChiSo);
    }

    [Fact]
    public void Phan_e__bo_su_kien_trung_ngay_va_su_kien_ngay_goc_ngoai_ky()
    {
        var tap = Tinh(kyDoi: [new KhoangKy(D(1), D(7))], suKienKy: [Sk(3, 3), Sk(8, 9), Sk(9, 20)], ky: []);

        Assert.Empty(tap.Ghi);
        Assert.Empty(tap.ChiSo);
    }

    [Fact]
    public void Hop_nam_phan__tang_dan_khong_trung()
    {
        var tap = Tinh(
            oGop: [D(20), D(16)], matGop: [D(16)], moi: [Sk(20, 20), Sk(15, 20)], doiSoat: [D(20)],
            kyDoi: [new KhoangKy(D(1), D(7))], suKienKy: [Sk(3, 16)]);

        Assert.Equal([D(15), D(16), D(20)], tap.Ghi);
        Assert.Equal([D(3)], tap.ChiSo);
    }

    /// <summary>01:00 giờ VN còn là ngày hôm trước theo UTC: đổi ngày bằng UTC ⇒ đỏ.</summary>
    [Fact]
    public void Phan_c_va_e__ngay_goc_va_ngay_ghi_theo_gio_VN()
    {
        Assert.Equal([D(9)], Tinh(moi: [new MocSuKien(Luc(9, 1), Luc(20, 1))]).Ghi);

        var tap = Tinh(kyDoi: [new KhoangKy(D(9), D(9))], suKienKy: [new MocSuKien(Luc(9, 1), Luc(20, 1))], ky: []);

        Assert.Equal([D(9), D(20)], tap.Ghi);
    }

    // ═════════════════════════ Ngày giống hệt ═════════════════════════

    private static readonly SoOKenh Goc = new(
        "web", null, 5, 1, 1, 3.5m, 2, 200_000m, 10_000m, 19_000m, 30_000m, 5_000m, 190_000m, 40_000m, 95_000m, 70_000m,
        60_000m, 1, 0, false, false, false, 0);

    private static RptChannelDailyPerformance Dong(SoOKenh so)
        => new(Guid.NewGuid(), null, D(20), so, Luc(20), Guid.NewGuid());

    [Fact]
    public void Giong_het__cung_so__va_khac_le_duoi_thang_cot()
    {
        Assert.True(SoSanhOKenh.GiongHet([Dong(Goc)], [Goc]));
        Assert.True(SoSanhOKenh.GiongHet([Dong(Goc)], [Goc with { AovAmount = 95_000.00001m, UnitsSold = 3.5001m }]));
        Assert.True(SoSanhOKenh.GiongHet([], []));
    }

    public static TheoryData<SoOKenh> MoiCot() =>
    [
        Goc with { ChannelCode = "shopee" },
        Goc with { ChannelShopId = Guid.NewGuid() },
        Goc with { GrossOrders = 6 },
        Goc with { CancelledOrders = 2 },
        Goc with { ReturnedOrders = 2 },
        Goc with { UnitsSold = 3.501m },
        Goc with { RevenueOrderCount = 3 },
        Goc with { GrossRevenueAmount = 200_001m },
        Goc with { DiscountAmount = 10_001m },
        Goc with { TaxAmount = 19_001m },
        Goc with { ShippingCollectedAmount = 30_001m },
        Goc with { ChannelFeeEstimatedAmount = null },
        Goc with { NetRevenueAmount = 190_001m },
        Goc with { RefundAmount = 40_001m },
        Goc with { AovAmount = null },
        Goc with { GrossMargin1Amount = 70_001m },
        Goc with { GrossMargin2Amount = 60_001m },
        Goc with { ShippingFeeMissingCount = 2 },
        Goc with { ChannelFeeMissingCount = 1 },
        Goc with { CostMissing = true },
        Goc with { SettlementPending = true },
        Goc with { CodUnreconciled = true },
        Goc with { UnclassifiedTaxSkuCount = 1 }
    ];

    [Theory]
    [MemberData(nameof(MoiCot))]
    public void Khac_mot_cot_so_hoac_co__la_khac(SoOKenh moi)
        => Assert.False(SoSanhOKenh.GiongHet([Dong(Goc)], [moi]));

    /// <summary>Phí sàn thực tế chưa có nguồn: ô đang mang số là ô khác, để bộ ghi đưa về trống.</summary>
    [Fact]
    public void O_dang_luu_co_phi_san_thuc_te__la_khac()
    {
        var o = Dong(Goc);
        typeof(RptChannelDailyPerformance).GetProperty(nameof(RptChannelDailyPerformance.ChannelFeeActualAmount))!
            .SetValue(o, 0m);

        Assert.False(SoSanhOKenh.GiongHet([o], [Goc]));
    }

    [Fact]
    public void Khac_so_o__la_khac()
    {
        Assert.False(SoSanhOKenh.GiongHet([Dong(Goc)], []));
        Assert.False(SoSanhOKenh.GiongHet([], [Goc]));
    }

    // ═════════════════════════ Công tắc L2 ═════════════════════════

    [Theory]
    [InlineData(null, null, true)]
    [InlineData("true", "14", true)]
    [InlineData("rac", "0", true)]      // sai giá trị ⇒ mặc định bật, nhịp 5
    [InlineData("false", "5", false)]
    [InlineData("False", null, false)]
    [InlineData(null, "15", false)]
    [InlineData("true", "1440", false)]
    public void Kenh_trong_ngay(string? congTac, string? nhip, bool mongDoi)
        => Assert.Equal(mongDoi, ReportingSettingNames.DocKenhTrongNgay(congTac, nhip));

    [Fact]
    public void Dinh_nghia_Setting_KenhTrongNgay__mac_dinh_true__co_pham_vi_tenant()
    {
        var kho = new Dictionary<string, SettingDefinition>();
        new ReportingSettingDefinitionProvider().Define(new SettingDefinitionContext(kho));

        var dinhNghia = kho["Reporting.KenhTrongNgay"];

        Assert.Equal("true", dinhNghia.DefaultValue);
        Assert.Contains(TenantSettingValueProvider.ProviderName, dinhNghia.Providers);
        Assert.DoesNotContain(UserSettingValueProvider.ProviderName, dinhNghia.Providers);
    }
}
