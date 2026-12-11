using eCommerce.Address;
using Volo.Abp;

namespace eCommerce.Tests.AddressNormalization;

/// <summary>
/// `ADDR-003` lát **S1** — resolver một bước (TC-01, 03, 04, 05, 06, 07, 39) và gợi ý theo tên (TC-49).
/// </summary>
public class AddressNormalizationResolverTests
{
    // ── TC-01 ────────────────────────────────────────────────────────────────

    [Fact]
    public void TC01_mot_dich_Exact_thi_tu_dong_va_co_id_lo()
    {
        var dong = DuLieu.Xa("00004", "26734");

        var kq = UnitMappingResolver.PhanGiaiMotBuoc([dong], DuLieu.DanhMuc());

        Assert.True(kq.TuDong);
        Assert.Same(dong, kq.DongTuDong);
        Assert.Equal(dong.ImportId, kq.MappingImportId);
        var uv = Assert.Single(kq.UngVien);
        Assert.Equal(("79", "26734", 2), (uv.ProvinceCode, uv.WardCode, uv.Level));
    }

    // ── TC-03 / TC-04: theo MÃ, không theo tên ──────────────────────────────

    [Fact]
    public void TC03_sap_nhap_tinh_ung_vien_lay_ma_tinh_noi_dat_tru_so_va_khong_tu_dong()
    {
        var nhomTinh = DuLieu.Tinh("77", "79");

        var kq = UnitMappingResolver.PhanGiai([[], [nhomTinh]], DuLieu.DanhMuc());

        // Chỉ biết tỉnh ⇒ không dựng được địa chỉ 2 cấp ⇒ người chọn xã (`D-458`).
        Assert.Equal(ReasonCode.NoMapping, kq.LyDo);
        var uv = Assert.Single(kq.UngVien);
        Assert.Equal("79", uv.ProvinceCode);
        Assert.Equal(1, uv.Level);
        Assert.Null(uv.WardCode);
        Assert.Null(uv.WardName);
        Assert.Equal(nhomTinh.ImportId, kq.MappingImportId);
    }

    [Fact]
    public void TC04_hai_don_vi_trung_ten_ket_qua_chi_phu_thuoc_MA()
    {
        var danhMuc = DuLieu.DanhMuc();
        danhMuc.Add(DuLieu.DonVi(AdministrativeLevel.Xa, "99999", "Phường Một", "01"));

        var sangMa1 = UnitMappingResolver.PhanGiaiMotBuoc([DuLieu.Xa("00004", "26734")], danhMuc);
        var sangMa2 = UnitMappingResolver.PhanGiaiMotBuoc([DuLieu.Xa("00005", "99999")], danhMuc);

        Assert.Equal(sangMa1.UngVien[0].WardName, sangMa2.UngVien[0].WardName);
        Assert.Equal("26734", sangMa1.DongTuDong!.ToCode);
        Assert.Equal("99999", sangMa2.DongTuDong!.ToCode);
        Assert.Equal("01", sangMa2.UngVien[0].ProvinceCode);
    }

    // ── TC-05 / TC-06 ───────────────────────────────────────────────────────

    [Fact]
    public void TC05_hai_dong_Partial_thi_PartialMapping_va_khong_tu_chon()
    {
        var lo = Guid.NewGuid();
        var kq = UnitMappingResolver.PhanGiaiMotBuoc(
            [
                DuLieu.Xa("00004", "26735", MappingKind.Partial, lo),
                DuLieu.Xa("00004", "26734", MappingKind.Partial, lo)
            ],
            DuLieu.DanhMuc());

        Assert.Equal(ReasonCode.PartialMapping, kq.LyDo);
        Assert.Null(kq.DongTuDong);
        Assert.Equal(["26734", "26735"], kq.UngVien.Select(x => x.WardCode!));
    }

    [Fact]
    public void TC05b_hai_dong_Exact_thi_MultipleCandidates()
    {
        var lo = Guid.NewGuid();
        var kq = UnitMappingResolver.PhanGiaiMotBuoc(
            [DuLieu.Xa("00004", "26734", lo: lo), DuLieu.Xa("00004", "26735", lo: lo)],
            DuLieu.DanhMuc());

        Assert.Equal(ReasonCode.MultipleCandidates, kq.LyDo);
        Assert.Equal(2, kq.UngVien.Count);
    }

    [Fact]
    public void TC06_khong_co_anh_xa_thi_NoMapping_khong_doan()
    {
        var kq = UnitMappingResolver.PhanGiai([[], []], DuLieu.DanhMuc());

        Assert.Equal(ReasonCode.NoMapping, kq.LyDo);
        Assert.Null(kq.DongTuDong);
        Assert.Empty(kq.UngVien);
        Assert.Null(kq.MappingImportId);
    }

    [Fact]
    public void TC06b_dong_da_ngung_hieu_luc_khong_duoc_dung()
    {
        var dong = DuLieu.Xa("00004", "26734");
        dong.NgungHieuLuc(Guid.NewGuid());

        var kq = UnitMappingResolver.PhanGiaiMotBuoc([dong], DuLieu.DanhMuc());

        Assert.Equal(ReasonCode.NoMapping, kq.LyDo);
        Assert.Empty(kq.UngVien);
    }

    [Fact]
    public void Phai_lui_ve_cap_rong_hon_thi_chi_goi_y_khong_tu_dong()
    {
        var dongHuyen = DuLieu.Dong(AdministrativeLevel.QuanHuyen, "001", AdministrativeLevel.Xa, "26734");

        var kq = UnitMappingResolver.PhanGiai([[], [dongHuyen]], DuLieu.DanhMuc());

        Assert.Equal(ReasonCode.NoMapping, kq.LyDo);
        Assert.Null(kq.DongTuDong);
        Assert.Single(kq.UngVien);
    }

    [Fact]
    public void Resolver_tu_choi_dong_cua_hai_nhom_hoac_hai_lo()
    {
        Assert.Throws<ArgumentException>(() => UnitMappingResolver.PhanGiaiMotBuoc(
            [DuLieu.Xa("00004", "26734"), DuLieu.Xa("00005", "26735")], DuLieu.DanhMuc()));
        Assert.Throws<InvalidOperationException>(() => UnitMappingResolver.PhanGiaiMotBuoc(
            [DuLieu.Xa("00004", "26734"), DuLieu.Xa("00004", "26735")], DuLieu.DanhMuc()));
    }

    // ── TC-07 (phần domain; phần "0 ghi, 0 ETO" ở S4) ───────────────────────

    [Fact]
    public void TC07_Strict_nem_0302_cho_moi_ReasonCode_va_la_mac_dinh()
    {
        Assert.Equal(AddressNormalizationMode.Strict, default(AddressNormalizationMode));

        foreach (var lyDo in Enum.GetValues<ReasonCode>().Where(x => x != ReasonCode.MappingSuperseded))
        {
            var kq = new KetQuaPhanGiai(lyDo, null, [], null);

            var ex = Assert.Throws<BusinessException>(() => kq.BatBuocTuDong());

            Assert.Equal("eCommerce:Address:0302", ex.Code);
            Assert.Equal(lyDo.ToString(), ex.Data["reasonCode"]);
        }
    }

    // ── TC-39: đích đã đóng ─────────────────────────────────────────────────

    [Fact]
    public void TC39_dich_dong_thi_TargetClosed_va_KHONG_di_tiep_chuoi()
    {
        var danhMuc = DuLieu.DanhMuc();
        danhMuc.Single(x => x.Code == "26734").Dong();

        // Chỉ nhóm của mã đầu vào được truyền vào resolver; B → C nằm ở nhóm khác nên không thể bị đi tiếp.
        var kq = UnitMappingResolver.PhanGiaiMotBuoc([DuLieu.Xa("00004", "26734")], danhMuc);

        Assert.Equal(ReasonCode.TargetClosed, kq.LyDo);
        Assert.Empty(kq.UngVien);
        Assert.Null(kq.DongTuDong);
    }

    [Fact]
    public void TC39b_mot_dich_dong_mot_dich_mo_thi_ung_vien_chi_con_dich_mo()
    {
        var danhMuc = DuLieu.DanhMuc();
        danhMuc.Single(x => x.Code == "26734").Dong();
        var lo = Guid.NewGuid();

        var kq = UnitMappingResolver.PhanGiaiMotBuoc(
            [DuLieu.Xa("00004", "26734", lo: lo), DuLieu.Xa("00004", "26735", lo: lo)], danhMuc);

        Assert.Equal(ReasonCode.TargetClosed, kq.LyDo);
        Assert.Equal("26735", Assert.Single(kq.UngVien).WardCode);
    }

    // ── TC-49: gợi ý theo tên ───────────────────────────────────────────────

    [Theory]
    [InlineData("Đà Nẵng", "da nang")]
    [InlineData("  Thừa   Thiên Huế ", "thua thien hue")]
    [InlineData("ĐẶNG", "dang")]
    [InlineData(null, "")]
    public void TC49_BoDau(string? vao, string ra)
        => Assert.Equal(ra, AddressInputNormalizer.BoDau(vao));

    [Fact]
    public void TC49_chi_co_chuoi_khop_dung_mot_ung_vien_van_la_NameOnlyInput()
    {
        var kq = UnitMappingResolver.PhanGiaiTheoTen("số 5 ngõ 2, phuong hai chau, da nang", DuLieu.DanhMuc());

        Assert.Equal(ReasonCode.NameOnlyInput, kq.LyDo);
        Assert.Null(kq.DongTuDong);
        Assert.Null(kq.MappingImportId);
        var uv = Assert.Single(kq.UngVien);
        Assert.Equal(("48", "20194", 2), (uv.ProvinceCode, uv.WardCode, uv.Level));
    }

    [Fact]
    public void TC49_khop_chi_tinh_thi_ung_vien_cap_tinh()
    {
        var kq = UnitMappingResolver.PhanGiaiTheoTen("123 đường X, Đà Nẵng", DuLieu.DanhMuc());

        var uv = Assert.Single(kq.UngVien);
        Assert.Equal(("48", 1), (uv.ProvinceCode, uv.Level));
        Assert.Null(uv.WardCode);
    }

    [Fact]
    public void TC49_don_vi_da_dong_khong_vao_goi_y_va_so_luong_co_tran()
    {
        var danhMuc = DuLieu.DanhMuc();
        danhMuc.Single(x => x.Code == "20194").Dong();

        var dong = UnitMappingResolver.PhanGiaiTheoTen("Phường Hải Châu, Đà Nẵng", danhMuc);

        Assert.All(dong.UngVien, x => Assert.Equal(1, x.Level));

        for (var i = 0; i < AddressCandidateSuggester.SoUngVienToiDa + 5; i++)
        {
            danhMuc.Add(DuLieu.DonVi(AdministrativeLevel.Xa, $"7{i:D4}", "Xã Trùng Tên", "01"));
        }

        var nhieu = UnitMappingResolver.PhanGiaiTheoTen("xã trùng tên", danhMuc);

        Assert.Equal(AddressCandidateSuggester.SoUngVienToiDa, nhieu.UngVien.Count);
        Assert.Equal(
            nhieu.UngVien.Select(x => x.WardCode!).Order(StringComparer.Ordinal),
            nhieu.UngVien.Select(x => x.WardCode!));
    }
}

/// <summary>Fixture dùng chung — mã giả lập, không phải danh mục thật (`D-93`).</summary>
internal static class DuLieu
{
    public static AdministrativeUnit DonVi(AdministrativeLevel cap, string ma, string ten, string? cha = null)
        => AdministrativeUnit.TaoMoi(AdministrativeSchemaVersion.V2, cap, ma, ten, cha);

    public static List<AdministrativeUnit> DanhMuc() =>
    [
        DonVi(AdministrativeLevel.Tinh, "01", "Thành phố Hà Nội"),
        DonVi(AdministrativeLevel.Tinh, "48", "Thành phố Đà Nẵng"),
        DonVi(AdministrativeLevel.Tinh, "79", "Thành phố Hồ Chí Minh"),
        DonVi(AdministrativeLevel.Xa, "20194", "Phường Hải Châu", "48"),
        DonVi(AdministrativeLevel.Xa, "26734", "Phường Một", "79"),
        DonVi(AdministrativeLevel.Xa, "26735", "Phường Hai", "79")
    ];

    public static UnitMapping Dong(
        AdministrativeLevel tuCap,
        string tuMa,
        AdministrativeLevel sangCap,
        string sangMa,
        MappingKind loai = MappingKind.Exact,
        Guid? lo = null,
        int fromSchema = 1)
        => UnitMapping.Tao(
            Guid.NewGuid(), lo ?? Guid.NewGuid(), fromSchema, 2, tuCap, tuMa, sangCap, sangMa, loai,
            loai == MappingKind.Partial ? "một phần" : null, "NQ giả lập");

    public static UnitMapping Xa(string tuMa, string sangMa, MappingKind loai = MappingKind.Exact, Guid? lo = null)
        => Dong(AdministrativeLevel.Xa, tuMa, AdministrativeLevel.Xa, sangMa, loai, lo);

    public static UnitMapping Tinh(string tuMa, string sangMa)
        => Dong(AdministrativeLevel.Tinh, tuMa, AdministrativeLevel.Tinh, sangMa);
}
