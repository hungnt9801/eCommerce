using eCommerce.Reporting;

namespace eCommerce.Tests.Reporting;

/// <summary>`REP-002` lát 2d1 — hàm thuần `XepNgayGhiNhan.Tinh`: đủ năm dòng bảng `REP-002-arch` §5.1 và TC-83 (a)–(d) (`D-683`).</summary>
public class XepNgayGhiNhanTests
{
    private static readonly DateOnly Ngay29 = new(2026, 11, 29);
    private static readonly DateOnly Ngay30 = new(2026, 11, 30);
    private static readonly DateOnly Ngay01 = new(2026, 12, 1);

    private static KyDaChot Ky(DateOnly tu, DateOnly den) => new(Guid.NewGuid(), tu, den, new DateTime(2026, 12, 1, 3, 0, 0, DateTimeKind.Utc));

    private static readonly KyDaChot Thang11 = Ky(new(2026, 11, 1), Ngay30);
    private static readonly KyDaChot NgayMot = Ky(Ngay01, Ngay01);

    /// <summary>12:00 giờ VN của ngày.</summary>
    private static DateTime Trua(DateOnly ngay) => ngay.ToDateTime(new TimeOnly(5, 0), DateTimeKind.Utc);

    private static MocVanDon Moc(DateOnly giao, DateOnly xacNhan) => new(Trua(giao), Trua(xacNhan));

    private static KetQuaXepNgay Tinh(MocVanDon? moc, DateOnly? ngayFact, params KyDaChot[] ky)
        => XepNgayGhiNhan.Tinh(moc, ngayFact, ky, 7);

    [Fact]
    public void Dong1_fact_o_ky_da_chot__giu_nguyen__du_van_don_noi_ngay_khac()
        => Assert.Equal(new(LoaiXepNgay.GiuNguyen, Ngay29), Tinh(Moc(Ngay01, Ngay01), Ngay29, Thang11));

    [Fact]
    public void Dong1_fact_o_ky_da_chot_KHONG_co_van_don__van_giu_nguyen()
        => Assert.Equal(new(LoaiXepNgay.GiuNguyen, Ngay29), Tinh(null, Ngay29, Thang11));

    [Theory]
    [InlineData(false)]   // chưa có fact
    [InlineData(true)]    // fact ở ngày MỞ không giữ được đơn
    public void Dong2_khong_co_van_don(bool coFactMo)
        => Assert.Equal(new(LoaiXepNgay.KhongCoVanDon, null), Tinh(null, coFactMo ? Ngay01 : null, Thang11));

    [Fact]
    public void Dong3_ngay_giao_mo__lay_ngay_giao_du_xac_nhan_ngay_sau()
        => Assert.Equal(new(LoaiXepNgay.NgayGiao, Ngay30), Tinh(Moc(Ngay30, Ngay01), null));

    /// <summary>Ngày là ngày giờ VN: 17:00 UTC ngày 29 đã là ngày 30.</summary>
    [Fact]
    public void Dong3_ngay_theo_gio_VN_khong_theo_UTC()
    {
        var moc = new MocVanDon(new(2026, 11, 29, 17, 0, 0, DateTimeKind.Utc), Trua(Ngay01));

        Assert.Equal(new(LoaiXepNgay.NgayGiao, Ngay30), Tinh(moc, null));
    }

    [Fact]
    public void TC83a_ngay_giao_da_chot__chua_co_fact__ngay_xac_nhan_mo__vao_ngay_xac_nhan()
        => Assert.Equal(new(LoaiXepNgay.NgayXacNhan, Ngay01), Tinh(Moc(Ngay30, Ngay01), null, Thang11));

    [Fact]
    public void TC83b_ca_hai_ngay_deu_da_chot__bi_ky_chot_chan__tra_ngay_giao()
        => Assert.Equal(new(LoaiXepNgay.BiKyChotChan, Ngay30), Tinh(Moc(Ngay30, Ngay01), null, Thang11, NgayMot));

    [Fact]
    public void TC83c_fact_cu_o_o_mo__ca_hai_ngay_dich_da_chot__bi_ky_chot_chan()
        => Assert.Equal(
            new(LoaiXepNgay.BiKyChotChan, Ngay30),
            Tinh(Moc(Ngay30, Ngay01), new DateOnly(2026, 12, 2), Thang11, NgayMot));

    [Fact]
    public void TC83d_giao_29_xac_nhan_30__fact_o_29__chot_thang_11__giu_nguyen_khong_bi_chan()
        => Assert.Equal(new(LoaiXepNgay.GiuNguyen, Ngay29), Tinh(Moc(Ngay29, Ngay30), Ngay29, Thang11));

    /// <summary>`D-683`: không so mốc xác nhận với lúc chốt — đơn xác nhận TRƯỚC lúc chốt, chưa có fact, vẫn được xếp ngày.</summary>
    [Fact]
    public void TC83a_xac_nhan_truoc_luc_chot_ky__van_vao_ngay_xac_nhan()
    {
        var chotSau = Thang11 with { ChotLucUtc = new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc) };

        Assert.Equal(new(LoaiXepNgay.NgayXacNhan, Ngay01), Tinh(Moc(Ngay30, Ngay01), null, chotSau));
    }

    [Fact]
    public void Dong3_fact_o_ngay_mo_co_van_don__khong_giu__theo_ngay_giao()
        => Assert.Equal(new(LoaiXepNgay.NgayGiao, Ngay30), Tinh(Moc(Ngay30, Ngay30), Ngay29));

    [Fact]
    public void Dong4_ngay_xac_nhan_theo_gio_VN_khong_theo_UTC()
    {
        var moc = new MocVanDon(Trua(Ngay30), new(2026, 11, 30, 17, 0, 0, DateTimeKind.Utc));

        Assert.Equal(new(LoaiXepNgay.NgayXacNhan, Ngay01), Tinh(moc, null, Thang11));
    }

    [Fact]
    public void Gio_lech_truyen_vao_duoc_dung_cho_ca_ngay_giao_va_ngay_xac_nhan()
    {
        var bayGioToi = new DateTime(2026, 11, 29, 17, 0, 0, DateTimeKind.Utc);

        Assert.Equal(new(LoaiXepNgay.NgayGiao, Ngay29), XepNgayGhiNhan.Tinh(new(bayGioToi, Trua(Ngay01)), null, [], 0));
        Assert.Equal(
            new(LoaiXepNgay.NgayXacNhan, Ngay30),
            XepNgayGhiNhan.Tinh(
                new(Trua(Ngay29), new(2026, 11, 30, 17, 0, 0, DateTimeKind.Utc)), null, [Ky(Ngay29, Ngay29)], 0));
    }
}
