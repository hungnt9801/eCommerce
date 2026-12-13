using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Carriers;
using eCommerce.ShippingHub.Shipments;
using Volo.Abp;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-001` lát `W20-2d` (phiên `N237`, vai `qa`) — **hàm thuần** của `ShippingHub.Domain`: mã đơn gửi hãng (<c>BR-SHP-001-022</c>), khoá phân tán (§8.2),
/// đổi tiền ra biên hãng (<c>BR-008</c>, <c>0111</c>), cân nặng (<c>BR-023</c>, <c>TC-54</c>, <c>0110/0112</c>), khoá cache phí (<c>BR-024</c>, <c>TC-58</c>),
/// vị từ tiền tệ. Không DB, không DI, không giả lập — hàm thuần chạy thật. Tên test mang mã BR/TC để truy ngược về SRS.
/// </summary>
public class ShippingHubHamThuanTests
{
    private static string MaLoi(BusinessException ex) => ex.Code ?? "(null)";

    // ═════════════════════════ ShipmentCodes.TaoClientOrderCode — BR-SHP-001-022 / D-109 (1) ═════════════════════════

    [Fact]
    public void BR022_ClientOrderCode_la_orderIdN_gach_generation()
    {
        var orderId = Guid.Parse("0a1b2c3d-4e5f-6071-8293-a4b5c6d7e8f9");

        Assert.Equal("0a1b2c3d4e5f60718293a4b5c6d7e8f9-1", ShipmentCodes.TaoClientOrderCode(orderId, 1));
        Assert.Equal("0a1b2c3d4e5f60718293a4b5c6d7e8f9-12", ShipmentCodes.TaoClientOrderCode(orderId, 12));
    }

    [Fact]
    public void BR022_ClientOrderCode_thuan_cung_dau_vao_100_lan_cung_ma_khong_chua_Guid_ngau_nhien_hay_attemptNo()
    {
        var orderId = Guid.NewGuid();
        var dauTien = ShipmentCodes.TaoClientOrderCode(orderId, 3);

        for (var i = 0; i < 100; i++)
            Assert.Equal(dauTien, ShipmentCodes.TaoClientOrderCode(orderId, 3));

        Assert.Equal($"{orderId:N}-3", dauTien);
    }

    [Fact]
    public void BR022_ClientOrderCode_generation_khac_hoac_don_khac_thi_ma_khac()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();

        Assert.NotEqual(ShipmentCodes.TaoClientOrderCode(a, 1), ShipmentCodes.TaoClientOrderCode(a, 2));
        Assert.NotEqual(ShipmentCodes.TaoClientOrderCode(a, 1), ShipmentCodes.TaoClientOrderCode(b, 1));
        // "…-1" + "1" ≠ "…-11": có dấu gạch nên (generation 1, thêm số) không va chạm với generation 11.
        Assert.NotEqual(ShipmentCodes.TaoClientOrderCode(a, 11), ShipmentCodes.TaoClientOrderCode(a, 1) + "1x");
    }

    [Fact]
    public void BR022_ClientOrderCode_ASCII_va_toi_da_43_ky_tu_ke_ca_generation_int_MaxValue_va_nam_trong_gioi_han_cot()
    {
        var ma = ShipmentCodes.TaoClientOrderCode(Guid.NewGuid(), int.MaxValue);

        Assert.True(ma.Length <= 43, $"độ dài {ma.Length} > 43");
        Assert.True(ma.Length <= ShippingHubConsts.ClientOrderCodeMaxLength);
        Assert.All(ma, c => Assert.True(c < 128, "mã phải thuần ASCII"));
        Assert.Matches("^[0-9a-f]{32}-2147483647$", ma);
    }

    [Fact]
    public void BR022_ClientOrderCode_orderId_rong_NEM_ArgumentException_generation_nho_hon_1_NEM_ArgumentOutOfRange()
    {
        Assert.Throws<ArgumentException>(() => ShipmentCodes.TaoClientOrderCode(Guid.Empty, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ShipmentCodes.TaoClientOrderCode(Guid.NewGuid(), 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => ShipmentCodes.TaoClientOrderCode(Guid.NewGuid(), -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ShipmentCodes.TaoClientOrderCode(Guid.NewGuid(), int.MinValue));
    }

    // ═════════════════════════ ShippingHubLockKeys — SRS §8.2 ═════════════════════════

    [Fact]
    public void LockKeys_tenant_null_thanh_host_va_KHONG_co_tien_to_ecommerce()
    {
        var order = Guid.Parse("11111111-2222-3333-4444-555555555555");
        var tenant = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

        Assert.Equal("shipping:shipment-create:host:11111111-2222-3333-4444-555555555555", ShippingHubLockKeys.ShipmentCreate(null, order));
        Assert.Equal("shipping:shipment-create:aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee:11111111-2222-3333-4444-555555555555", ShippingHubLockKeys.ShipmentCreate(tenant, order));
        Assert.Equal("shipping:submit-retry:host", ShippingHubLockKeys.SubmitRetry(null));
        Assert.Equal("shipping:submit-retry:aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee", ShippingHubLockKeys.SubmitRetry(tenant));
        Assert.Equal("shipping:rate-sync:ghn:host", ShippingHubLockKeys.RateSync("ghn", null));
        Assert.Equal("shipping:rate-sync:ghn:aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee", ShippingHubLockKeys.RateSync("ghn", tenant));
        Assert.Equal("shipping:provider-config:ghn", ShippingHubLockKeys.ProviderConfig("ghn"));

        foreach (var khoa in new[]
                 {
                     ShippingHubLockKeys.ShipmentCreate(null, order), ShippingHubLockKeys.SubmitRetry(tenant),
                     ShippingHubLockKeys.RateSync("ghn", null), ShippingHubLockKeys.ProviderConfig("ghn"),
                 })
        {
            Assert.DoesNotContain("ecommerce:", khoa, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void LockKeys_hai_tenant_khac_nhau_hoac_hai_don_khac_nhau_khong_dung_khoa()
    {
        var order = Guid.NewGuid();
        var t1 = Guid.NewGuid();
        var t2 = Guid.NewGuid();

        Assert.NotEqual(ShippingHubLockKeys.ShipmentCreate(t1, order), ShippingHubLockKeys.ShipmentCreate(t2, order));
        Assert.NotEqual(ShippingHubLockKeys.ShipmentCreate(t1, order), ShippingHubLockKeys.ShipmentCreate(null, order));
        Assert.NotEqual(ShippingHubLockKeys.ShipmentCreate(t1, order), ShippingHubLockKeys.ShipmentCreate(t1, Guid.NewGuid()));
        Assert.NotEqual(ShippingHubLockKeys.RateSync("ghn", t1), ShippingHubLockKeys.RateSync("ghtk", t1));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void LockKeys_providerCode_rong_NEM_ArgumentException(string? providerCode)
    {
        Assert.Throws<ArgumentException>(() => ShippingHubLockKeys.RateSync(providerCode!, null));
        Assert.Throws<ArgumentException>(() => ShippingHubLockKeys.ProviderConfig(providerCode!));
    }

    // ═════════════════════════ ShippingMoney.ToVndMinorUnits — BR-008, 0111 ═════════════════════════

    [Theory]
    [InlineData("0", 0L)]
    [InlineData("1", 1L)]
    [InlineData("250000", 250000L)]
    [InlineData("250000.0", 250000L)]
    [InlineData("250000.000", 250000L)]
    [InlineData("9223372036854775807", long.MaxValue)]
    public void BR008_ToVndMinorUnits_so_nguyen_ke_ca_scale_thua_thi_doi_dung(string chuoi, long mongDoi)
    {
        var amount = decimal.Parse(chuoi, CultureInfo.InvariantCulture);

        Assert.Equal(mongDoi, ShippingMoney.ToVndMinorUnits(amount));
    }

    [Theory]
    [InlineData("250000.5")]
    [InlineData("250000.4")]
    [InlineData("250000.01")]
    [InlineData("0.5")]
    [InlineData("0.0000001")]
    [InlineData("99999.9999999999")]
    public void BR008_ToVndMinorUnits_co_phan_thap_phan_NEM_0111_KHONG_lam_tron(string chuoi)
    {
        var amount = decimal.Parse(chuoi, CultureInfo.InvariantCulture);

        var ex = Assert.Throws<BusinessException>(() => ShippingMoney.ToVndMinorUnits(amount));
        Assert.Equal(ShippingHubErrorCodes.CodKhongLaSoNguyenVnd, MaLoi(ex));
        Assert.Equal("eCommerce:Shipping:0111", MaLoi(ex));
    }

    [Fact]
    public void BR008_ToVndMinorUnits_ngoai_mien_long_NEM_0111_khong_tran_im_lang()
    {
        var tren = (decimal)long.MaxValue + 1m;

        Assert.Equal(ShippingHubErrorCodes.CodKhongLaSoNguyenVnd, MaLoi(Assert.Throws<BusinessException>(() => ShippingMoney.ToVndMinorUnits(tren))));
        Assert.Equal(ShippingHubErrorCodes.CodKhongLaSoNguyenVnd, MaLoi(Assert.Throws<BusinessException>(() => ShippingMoney.ToVndMinorUnits(decimal.MaxValue))));
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("-0.5")]
    public void BR008_ToVndMinorUnits_so_am_la_loi_lap_trinh_ArgumentOutOfRange_khong_phai_0111(string chuoi)
    {
        var amount = decimal.Parse(chuoi, CultureInfo.InvariantCulture);

        Assert.Throws<ArgumentOutOfRangeException>(() => ShippingMoney.ToVndMinorUnits(amount));
    }

    // ═════════════════════════ ShipmentWeight.Tinh — BR-023, TC-54, 0110/0112 ═════════════════════════

    private static ShipmentWeightLine Dong(string soLuong, int? gramMotDonVi)
        => new(decimal.Parse(soLuong, CultureInfo.InvariantCulture), gramMotDonVi);

    [Fact]
    public void TC54_a_tong_1250_phay_5_gram_lam_tron_len_1251()
        => Assert.Equal(1251, ShipmentWeight.Tinh(null, new[] { Dong("0.5", 2501) }));

    [Fact]
    public void TC54_b_tong_1250_000_gram_giu_nguyen_1250_khong_len_1251()
        => Assert.Equal(1250, ShipmentWeight.Tinh(null, new[] { Dong("1.000", 1250) }));

    [Fact]
    public void TC54_c_ba_dong_1g_x_0_333_chi_lam_tron_MOT_lan_tren_tong_ra_1_khong_phai_3()
        => Assert.Equal(1, ShipmentWeight.Tinh(null, new[] { Dong("0.333", 1), Dong("0.333", 1), Dong("0.333", 1) }));

    [Fact]
    public void TC54_d_tong_vuot_int_MaxValue_NEM_0112_khong_cat_im_lang()
    {
        var ex = Assert.Throws<BusinessException>(() => ShipmentWeight.Tinh(null, new[] { Dong("2", int.MaxValue) }));
        Assert.Equal(ShippingHubErrorCodes.CanNangVuotGioiHan, MaLoi(ex));
        Assert.Equal("eCommerce:Shipping:0112", MaLoi(ex));
    }

    [Fact]
    public void TC54_d_tran_ca_kieu_decimal_cung_NEM_0112_khong_phai_OverflowException()
    {
        var ex = Assert.Throws<BusinessException>(() => ShipmentWeight.Tinh(null, new[] { Dong("100000000000000000000", int.MaxValue) }));
        Assert.Equal(ShippingHubErrorCodes.CanNangVuotGioiHan, MaLoi(ex));
    }

    [Fact]
    public void TC54_d_bien_dung_int_MaxValue_hop_le_con_vuot_mot_chut_sau_Ceiling_thi_0112()
    {
        Assert.Equal(int.MaxValue, ShipmentWeight.Tinh(null, new[] { Dong("1", int.MaxValue) }));

        var ex = Assert.Throws<BusinessException>(() => ShipmentWeight.Tinh(null, new[] { Dong("1.0000001", int.MaxValue) }));
        Assert.Equal(ShippingHubErrorCodes.CanNangVuotGioiHan, MaLoi(ex));
    }

    [Fact]
    public void TC54_e_BR023_can_nang_don_duong_dung_NGUYEN_khong_cong_dong_dong()
    {
        Assert.Equal(700, ShipmentWeight.Tinh(700, new[] { Dong("1", 5000) }));
        Assert.Equal(700, ShipmentWeight.Tinh(700, null));
        Assert.Equal(1, ShipmentWeight.Tinh(1, Array.Empty<ShipmentWeightLine>()));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public void BR023_Q2_orderWeight_null_hoac_0_thi_roi_xuong_tong_dong(int? orderWeight)
        => Assert.Equal(300, ShipmentWeight.Tinh(orderWeight, new[] { Dong("3", 100) }));

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void BR023_Q2_orderWeight_AM_NEM_0110_khong_roi_xuong_tong_ke_ca_khi_dong_hop_le(int orderWeight)
    {
        var ex = Assert.Throws<BusinessException>(() => ShipmentWeight.Tinh(orderWeight, new[] { Dong("3", 100) }));
        Assert.Equal(ShippingHubErrorCodes.DonThieuCanNang, MaLoi(ex));

        // cả khi KHÔNG có dòng: vẫn là 0110 (không NullReference, không rơi vào nhánh khác)
        Assert.Equal(ShippingHubErrorCodes.DonThieuCanNang, MaLoi(Assert.Throws<BusinessException>(() => ShipmentWeight.Tinh(orderWeight, null))));
    }

    [Fact]
    public void BR023_Q2_mot_SKU_0g_van_ok_neu_tong_lon_hon_0_nhung_moi_SKU_0g_thi_NEM_0110()
    {
        Assert.Equal(200, ShipmentWeight.Tinh(null, new[] { Dong("5", 0), Dong("2", 100) }));

        var ex = Assert.Throws<BusinessException>(() => ShipmentWeight.Tinh(null, new[] { Dong("5", 0), Dong("2", 0) }));
        Assert.Equal(ShippingHubErrorCodes.DonThieuCanNang, MaLoi(ex));
    }

    [Fact]
    public void BR023_thieu_can_SKU_am_can_khong_co_dong_deu_NEM_0110()
    {
        Assert.Equal(ShippingHubErrorCodes.DonThieuCanNang, MaLoi(Assert.Throws<BusinessException>(() => ShipmentWeight.Tinh(null, new[] { Dong("1", 100), Dong("1", null) }))));
        Assert.Equal(ShippingHubErrorCodes.DonThieuCanNang, MaLoi(Assert.Throws<BusinessException>(() => ShipmentWeight.Tinh(null, new[] { Dong("1", -1) }))));
        Assert.Equal(ShippingHubErrorCodes.DonThieuCanNang, MaLoi(Assert.Throws<BusinessException>(() => ShipmentWeight.Tinh(null, Array.Empty<ShipmentWeightLine>()))));
        Assert.Equal(ShippingHubErrorCodes.DonThieuCanNang, MaLoi(Assert.Throws<BusinessException>(() => ShipmentWeight.Tinh(0, null))));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    public void BR023_so_luong_dong_nho_hon_hoac_bang_0_la_loi_lap_trinh_ArgumentOutOfRange(string soLuong)
        => Assert.Throws<ArgumentOutOfRangeException>(() => ShipmentWeight.Tinh(null, new[] { Dong(soLuong, 100) }));

    // ═════════════════════════ FeeEstimateCacheKey.Build — BR-SHP-001-024, TC-58 ═════════════════════════

    private static readonly Guid TenantA = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");

    private static CarrierFeeRequest YeuCauMau() => new(
        FromProvinceCode: "79", FromDistrictCode: "760", FromWardCode: "26734",
        ToProvinceCode: "01", ToDistrictCode: "001", ToWardCode: "00001",
        ProviderServiceId: "2", TotalWeightGrams: 1250, CodAmountMinorUnits: 250000L, CurrencyCode: "VND", CorrelationId: "corr-1");

    private static string Khoa(CarrierFeeRequest r, Guid? tenant = null, string provider = "ghn")
        => FeeEstimateCacheKey.Build(tenant ?? TenantA, provider, r);

    [Fact]
    public void TC58_a_1250_250000_khac_12502_50000_khong_va_cham_khi_ghep_tran()
    {
        var goc = YeuCauMau();

        Assert.NotEqual(
            Khoa(goc with { TotalWeightGrams = 1250, CodAmountMinorUnits = 250000L }),
            Khoa(goc with { TotalWeightGrams = 12502, CodAmountMinorUnits = 50000L }));
    }

    [Fact]
    public void TC58_b_cod_null_khac_cod_0_va_1250_null_khac_125_0()
    {
        var goc = YeuCauMau();

        Assert.NotEqual(
            Khoa(goc with { TotalWeightGrams = 1250, CodAmountMinorUnits = null }),
            Khoa(goc with { TotalWeightGrams = 125, CodAmountMinorUnits = 0L }));
        Assert.NotEqual(
            Khoa(goc with { CodAmountMinorUnits = null }),
            Khoa(goc with { CodAmountMinorUnits = 0L }));
    }

    [Fact]
    public void TC58_c_tenant_null_khac_tenant_co_gia_tri_VND_khac_VN_va_ProviderServiceId_D_khong_nhap_nhang()
    {
        var goc = YeuCauMau();

        Assert.NotEqual(Khoa(goc, tenant: null), FeeEstimateCacheKey.Build(null, "ghn", goc));
        Assert.NotEqual(FeeEstimateCacheKey.Build(null, "ghn", goc), FeeEstimateCacheKey.Build(TenantA, "ghn", goc));
        Assert.NotEqual(
            Khoa(goc with { CurrencyCode = "VND", ProviderServiceId = "D" }),
            Khoa(goc with { CurrencyCode = "VN", ProviderServiceId = "DV" }));
        Assert.NotEqual(
            Khoa(goc with { CurrencyCode = "VN", ProviderServiceId = "D" }),
            Khoa(goc with { CurrencyCode = "VND", ProviderServiceId = null }));
    }

    [Fact]
    public void TC58_null_khac_rong_khac_0_o_moi_truong_chuoi()
    {
        var goc = YeuCauMau();
        var bien = new (string Ten, Func<string?, CarrierFeeRequest> Dat)[]
        {
            ("FromProvince", v => goc with { FromProvinceCode = v }), ("FromDistrict", v => goc with { FromDistrictCode = v }),
            ("FromWard", v => goc with { FromWardCode = v }), ("ToProvince", v => goc with { ToProvinceCode = v }),
            ("ToDistrict", v => goc with { ToDistrictCode = v }), ("ToWard", v => goc with { ToWardCode = v }),
            ("Service", v => goc with { ProviderServiceId = v }),
        };

        foreach (var (ten, dat) in bien)
        {
            var khoaNull = Khoa(dat(null));
            var khoaRong = Khoa(dat(string.Empty));
            var khoa0 = Khoa(dat("0"));
            Assert.True(khoaNull != khoaRong && khoaRong != khoa0 && khoaNull != khoa0, $"{ten}: null/rỗng/'0' phải ra ba khoá khác nhau");
        }
    }

    [Fact]
    public void BR024_cung_dau_vao_cung_khoa_dinh_dang_tien_to_v1_cong_64_hex_chu_thuong()
    {
        var khoa = Khoa(YeuCauMau());

        Assert.Equal(khoa, Khoa(YeuCauMau()));
        Assert.StartsWith("shipping:fee-estimate:v1:", khoa, StringComparison.Ordinal);
        Assert.Matches("^shipping:fee-estimate:v1:[0-9a-f]{64}$", khoa);
        Assert.Equal(FeeEstimateCacheKey.Prefix + new string('0', 0), khoa[..FeeEstimateCacheKey.Prefix.Length]);
    }

    [Fact]
    public void BR024_CorrelationId_KHONG_vao_khoa_nhung_MOI_truong_khac_deu_vao_khoa()
    {
        var goc = YeuCauMau();
        var khoaGoc = Khoa(goc);

        Assert.Equal(khoaGoc, Khoa(goc with { CorrelationId = "corr-KHAC-HOAN-TOAN" }));
        Assert.Equal(khoaGoc, Khoa(goc with { CorrelationId = string.Empty }));

        var cacBien = new Dictionary<string, CarrierFeeRequest>
        {
            ["FromProvinceCode"] = goc with { FromProvinceCode = "80" },
            ["FromDistrictCode"] = goc with { FromDistrictCode = "761" },
            ["FromWardCode"] = goc with { FromWardCode = "26735" },
            ["ToProvinceCode"] = goc with { ToProvinceCode = "02" },
            ["ToDistrictCode"] = goc with { ToDistrictCode = "002" },
            ["ToWardCode"] = goc with { ToWardCode = "00002" },
            ["ProviderServiceId"] = goc with { ProviderServiceId = "3" },
            ["TotalWeightGrams"] = goc with { TotalWeightGrams = 1251 },
            ["CodAmountMinorUnits"] = goc with { CodAmountMinorUnits = 250001L },
            ["CurrencyCode"] = goc with { CurrencyCode = "USD" },
        };
        Assert.Equal(10, cacBien.Count);
        foreach (var (truong, yeuCau) in cacBien)
            Assert.NotEqual(khoaGoc, Khoa(yeuCau));

        Assert.NotEqual(khoaGoc, Khoa(goc, tenant: Guid.NewGuid()));
        Assert.NotEqual(khoaGoc, Khoa(goc, provider: "ghtk"));
    }

    [Fact]
    public void BR024_khoa_khong_phu_thuoc_van_hoa_hien_hanh()
    {
        var truoc = CultureInfo.CurrentCulture;
        try
        {
            var khoaInvariant = Khoa(YeuCauMau());
            CultureInfo.CurrentCulture = new CultureInfo("ar-SA");
            Assert.Equal(khoaInvariant, Khoa(YeuCauMau()));
            CultureInfo.CurrentCulture = new CultureInfo("vi-VN");
            Assert.Equal(khoaInvariant, Khoa(YeuCauMau()));
        }
        finally
        {
            CultureInfo.CurrentCulture = truoc;
        }
    }

    [Fact]
    public void BR024_khoa_dung_bang_ma_hoa_co_tien_to_do_dai_byte_UTF8_tinh_doc_lap_bang_tay()
    {
        var yeuCau = YeuCauMau() with { ToWardCode = "Phường Bến Nghé", CodAmountMinorUnits = null };
        // "Phường Bến Nghé" = 15 ký tự nhưng 19 byte UTF-8 (ư, ờ, ế, é mỗi chữ 2–3 byte) ⇒ tiền tố độ dài là BYTE, không phải số ký tự.
        var byteToWard = Encoding.UTF8.GetByteCount("Phường Bến Nghé");
        Assert.NotEqual("Phường Bến Nghé".Length, byteToWard);

        var mongDoi = $"32:{TenantA:N}" + "3:ghn" + "2:79" + "3:760" + "5:26734" + "2:01" + "3:001" + $"{byteToWard}:Phường Bến Nghé" + "1:2" + "4:1250" + "-" + "3:VND";
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(mongDoi)));

        Assert.Equal("shipping:fee-estimate:v1:" + hash, Khoa(yeuCau));
    }

    [Fact]
    public void BR024_providerCode_null_hoac_request_null_NEM_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => FeeEstimateCacheKey.Build(TenantA, null!, YeuCauMau()));
        Assert.Throws<ArgumentNullException>(() => FeeEstimateCacheKey.Build(TenantA, "ghn", null!));
    }

    [Fact]
    public void TC58_ma_nguon_ham_lap_khoa_co_0_string_Concat_string_Join_tran()
    {
        var nguon = File.ReadAllLines(Path.Combine(GocRepo(), "modules", "ShippingHub", "eCommerce.ShippingHub.Domain", "Carriers", "FeeEstimateCacheKey.cs"));
        Assert.True(nguon.Length > 30, "đọc được nguồn (chống quét rỗng)");

        var dongMa = nguon.Select(d => d.TrimStart()).Where(d => !d.StartsWith("//", StringComparison.Ordinal)).ToArray();
        Assert.DoesNotContain(dongMa, d => d.Contains("string.Concat", StringComparison.Ordinal) || d.Contains("string.Join", StringComparison.Ordinal) || d.Contains("String.Join", StringComparison.Ordinal));
        Assert.Contains(dongMa, d => d.Contains("GetByteCount", StringComparison.Ordinal));
    }

    // ═════════════════════════ ShippingHubGuard.IsCurrencyCode (internal — gọi bằng reflection) ═════════════════════════

    private static bool LaTienTe(string? v)
    {
        var guard = typeof(ShipmentWeight).Assembly.GetType("eCommerce.ShippingHub.ShippingHubGuard", throwOnError: true)!;
        var method = guard.GetMethod("IsCurrencyCode", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)!;
        return (bool)method.Invoke(null, new object?[] { v })!;
    }

    [Theory]
    [InlineData("VND", true)]
    [InlineData("USD", true)]
    [InlineData("vnd", false)]
    [InlineData("Vnd", false)]
    [InlineData("VN", false)]
    [InlineData("VNDX", false)]
    [InlineData("V1D", false)]
    [InlineData("VN\n", false)]
    [InlineData("VND\n", false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData(null, false)]
    public void IsCurrencyCode_chi_nhan_dung_3_chu_cai_hoa_ISO4217(string? gia, bool mongDoi)
        => Assert.Equal(mongDoi, LaTienTe(gia));

    // ═════════════════════════ hạ tầng ═════════════════════════

    internal static string GocRepo()
    {
        var thuMuc = new DirectoryInfo(AppContext.BaseDirectory);
        while (thuMuc is not null)
        {
            if (File.Exists(Path.Combine(thuMuc.FullName, "eCommerce.slnx")))
                return thuMuc.FullName;
            thuMuc = thuMuc.Parent;
        }

        throw new DirectoryNotFoundException("KHÔNG TÌM THẤY `eCommerce.slnx` ⇒ phép kiểm VÔ NGHĨA.");
    }
}
