using System.Reflection;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Carriers;
using eCommerce.ShippingHub.Shipments;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-001` lát `W20-2d` (phiên `N237`, vai `qa`) — <see cref="ShipmentFailureMapper"/> (<c>BR-SHP-001-026</c>, <c>D-130</c>, <c>D-517</c>, SRS-delta S11/S16/S17) +
/// <see cref="ShipmentAttempts"/> (<c>D-109</c> (4), <c>D-511</c> theo (b)). Ánh xạ SRS: <c>TC-06</c> (AlreadyExisted — S17), <c>TC-12</c> (thành công thiếu mã/phí — S11/S16),
/// <c>TC-61</c> (Business/Configuration ⇒ Rejected + giữ mã), <c>TC-62</c> (mã rỗng/lạ ⇒ <c>0103</c>). Quyết định <c>decider</c> Q1/Q4 (TẠM CHỐT) được KHOÁ ở đây:
/// Q1 mã hợp lệ = tập <c>const string</c> của <see cref="ShippingHubErrorCodes"/>; Q4 bất biến duyệt MỌI tổ hợp, không outcome nào vừa <c>Rejected</c> vừa mang mã.
/// </summary>
public class ShipmentFailureMapperTests
{
    private const string Ma = "GHN-ABC-123";

    private static CarrierCreateShipmentResult R(
        bool success = false, bool already = false, string? tracking = null, decimal? fee = null, string? currency = null,
        string? failureCode = null, CarrierFailureKind kind = CarrierFailureKind.None)
        => new(success, already, tracking, fee, currency, SlaDueAtUtc: null, ProviderServiceId: null, failureCode, kind, FailureMessage: null);

    private static void ChiLaKhongRoKetQua(ShipmentCreateOutcome o, string? trackingGiu)
    {
        Assert.Equal(ShipmentAttemptResult.TransientFailure, o.Result);
        Assert.Equal(ShippingHubErrorCodes.CarrierRejected, o.FailureCode);
        Assert.Equal(CarrierFailureKind.Transient, o.EtoKind);
        Assert.Equal(trackingGiu, o.ProviderTrackingCode);
        Assert.Null(o.Fee);
        Assert.Null(o.FeeCurrency);
        Assert.False(o.LaThanhCong);
    }

    // ═════════════════════════ result = null (toàn phần, không NÉM) ═════════════════════════

    [Fact]
    public void BR026_result_null_khong_NEM_ra_TransientFailure_0103()
        => ChiLaKhongRoKetQua(ShipmentFailureMapper.Map(null), null);

    // ═════════════════════════ TC-06 — AlreadyExisted (S17) ═════════════════════════

    [Fact]
    public void TC06_a_AlreadyExisted_Success_false_du_ma_phi_tien_te_thi_DuplicateIgnored_co_ma_co_phi()
    {
        var o = ShipmentFailureMapper.Map(R(success: false, already: true, tracking: Ma, fee: 25000m, currency: "VND"));

        Assert.Equal(ShipmentAttemptResult.DuplicateIgnored, o.Result);
        Assert.Null(o.FailureCode);
        Assert.Equal(CarrierFailureKind.None, o.EtoKind);
        Assert.Equal(Ma, o.ProviderTrackingCode);
        Assert.Equal(0, decimal.Compare(25000m, o.Fee!.Value));
        Assert.Equal("VND", o.FeeCurrency);
        Assert.True(o.LaThanhCong);
    }

    [Fact]
    public void TC06_b_AlreadyExisted_co_ma_thieu_phi_thi_TransientFailure_0103_GIU_ma_khong_Created_thieu_phi()
        => ChiLaKhongRoKetQua(ShipmentFailureMapper.Map(R(already: true, tracking: Ma, fee: null, currency: "VND")), Ma);

    [Fact]
    public void TC06_c_AlreadyExisted_thieu_ma_thi_TransientFailure_0103_ma_null()
        => ChiLaKhongRoKetQua(ShipmentFailureMapper.Map(R(already: true, tracking: null, fee: 25000m, currency: "VND")), null);

    [Fact]
    public void TC06_AlreadyExisted_xet_TRUOC_FailureKind_Business_van_di_nhanh_AlreadyExisted_khong_Rejected()
    {
        // Success = false + FailureKind = Business + mã lỗi hợp lệ, nhưng AlreadyExisted = true và đủ mã/phí ⇒ vẫn DuplicateIgnored (S17).
        var o = ShipmentFailureMapper.Map(R(already: true, tracking: Ma, fee: 1m, currency: "VND",
            failureCode: ShippingHubErrorCodes.InvalidAddressForCarrier, kind: CarrierFailureKind.Business));
        Assert.Equal(ShipmentAttemptResult.DuplicateIgnored, o.Result);
        Assert.Null(o.FailureCode);

        // Thiếu phí + Business ⇒ KHÔNG Rejected (hãng CÓ THỂ đã tạo), mà TransientFailure + giữ mã.
        ChiLaKhongRoKetQua(
            ShipmentFailureMapper.Map(R(already: true, tracking: Ma, fee: null, currency: "VND", failureCode: ShippingHubErrorCodes.InvalidAddressForCarrier, kind: CarrierFailureKind.Business)),
            Ma);
    }

    [Fact]
    public void TC06_AlreadyExisted_va_Success_cung_true_du_dieu_kien_thi_DuplicateIgnored_khong_phai_Created()
        => Assert.Equal(ShipmentAttemptResult.DuplicateIgnored,
            ShipmentFailureMapper.Map(R(success: true, already: true, tracking: Ma, fee: 0m, currency: "VND")).Result);

    // ═════════════════════════ TC-12 — Success nhưng thiếu mã/phí (S11, S16) ═════════════════════════

    [Fact]
    public void TC12_Success_du_ma_phi_tien_te_thi_Created_phi_0_van_hop_le()
    {
        var o = ShipmentFailureMapper.Map(R(success: true, tracking: Ma, fee: 0m, currency: "VND"));

        Assert.Equal(ShipmentAttemptResult.Created, o.Result);
        Assert.Equal(Ma, o.ProviderTrackingCode);
        Assert.Equal(0, decimal.Compare(0m, o.Fee!.Value));
        Assert.Equal("VND", o.FeeCurrency);
        Assert.Null(o.FailureCode);
        Assert.Equal(CarrierFailureKind.None, o.EtoKind);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TC12_S16_Success_ma_null_rong_khoang_trang_thi_TransientFailure_0103_ma_null(string? tracking)
        => ChiLaKhongRoKetQua(ShipmentFailureMapper.Map(R(success: true, tracking: tracking, fee: 100m, currency: "VND")), null);

    [Fact]
    public void TC12_S16_Success_ma_65_ky_tu_la_khong_ma_KHONG_cat_ma_64_ky_tu_van_dung()
    {
        var ma64 = new string('A', 64);
        var ma65 = new string('A', 65);

        var du = ShipmentFailureMapper.Map(R(success: true, tracking: ma64, fee: 1m, currency: "VND"));
        Assert.Equal(ShipmentAttemptResult.Created, du.Result);
        Assert.Equal(ma64, du.ProviderTrackingCode);

        var thua = ShipmentFailureMapper.Map(R(success: true, tracking: ma65, fee: 1m, currency: "VND"));
        ChiLaKhongRoKetQua(thua, null);
        Assert.NotEqual(ma64, thua.ProviderTrackingCode);
    }

    [Theory]
    [InlineData(null, "VND")]
    [InlineData(-1, "VND")]
    [InlineData(100, null)]
    [InlineData(100, "vnd")]
    [InlineData(100, "VN")]
    [InlineData(100, "")]
    public void TC12_S11_Success_co_ma_nhung_thieu_hoac_sai_phi_hoac_tien_te_thi_TransientFailure_giu_ma_KHONG_Created(int? fee, string? currency)
        => ChiLaKhongRoKetQua(ShipmentFailureMapper.Map(R(success: true, tracking: Ma, fee: fee, currency: currency)), Ma);

    // ═════════════════════════ TC-61 — Business/Configuration ⇒ Rejected + giữ mã adapter ═════════════════════════

    [Fact]
    public void TC61_i_Configuration_0101_khong_ma_hang_thi_Rejected_giu_ma_0101_va_EtoKind_Configuration()
    {
        var o = ShipmentFailureMapper.Map(R(failureCode: ShippingHubErrorCodes.CarrierNotConfigured, kind: CarrierFailureKind.Configuration));

        Assert.Equal(ShipmentAttemptResult.Rejected, o.Result);
        Assert.Equal(ShippingHubErrorCodes.CarrierNotConfigured, o.FailureCode);
        Assert.Equal(CarrierFailureKind.Configuration, o.EtoKind);
        Assert.Null(o.ProviderTrackingCode);
        Assert.Null(o.Fee);
        Assert.Null(o.FeeCurrency);
    }

    [Theory]
    [InlineData("eCommerce:Shipping:0101")]
    [InlineData("eCommerce:Shipping:0102")]
    [InlineData("eCommerce:Shipping:0106")]
    public void TC61_ii_iii_Business_ma_hop_le_thi_Rejected_giu_nguyen_ma_va_EtoKind_Business(string ma)
    {
        // Q1 (TẠM CHỐT): "0401" chưa có hằng ⇒ dùng hằng thật 0101/0102/0106 cho ca (ii)/(iii).
        var o = ShipmentFailureMapper.Map(R(failureCode: ma, kind: CarrierFailureKind.Business));

        Assert.Equal(ShipmentAttemptResult.Rejected, o.Result);
        Assert.Equal(ma, o.FailureCode);
        Assert.Equal(CarrierFailureKind.Business, o.EtoKind);
        Assert.Null(o.ProviderTrackingCode);
    }

    [Fact]
    public void TC61_Q4_Business_Configuration_KEM_ma_hop_le_la_mau_thuan_thi_TransientFailure_0103_GIU_ma_KHONG_Rejected()
    {
        foreach (var kind in new[] { CarrierFailureKind.Business, CarrierFailureKind.Configuration })
        {
            var o = ShipmentFailureMapper.Map(R(tracking: Ma, failureCode: ShippingHubErrorCodes.InvalidAddressForCarrier, kind: kind));
            ChiLaKhongRoKetQua(o, Ma);
        }
    }

    // ═════════════════════════ TC-62 — mã rỗng/lạ ⇒ 0103 (Q1) ═════════════════════════

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Khac:9999")]
    [InlineData("eCommerce:Shipping:0999")]
    [InlineData("eCommerce:Shipping:0401")]
    [InlineData("ecommerce:shipping:0102")]
    [InlineData("eCommerce:Shipping:0102 ")]
    public void TC62_Q1_Business_FailureCode_ngoai_tap_hang_ma_loi_thi_Rejected_voi_ma_0103(string? ma)
    {
        var o = ShipmentFailureMapper.Map(R(failureCode: ma, kind: CarrierFailureKind.Business));

        Assert.Equal(ShipmentAttemptResult.Rejected, o.Result);
        Assert.Equal(ShippingHubErrorCodes.CarrierRejected, o.FailureCode);
        Assert.Equal(CarrierFailureKind.Business, o.EtoKind);
        Assert.Null(o.ProviderTrackingCode);
    }

    [Fact]
    public void BR026_Transient_giu_ma_hop_le_cua_hang_va_ma_hang_dung_duoc_nhung_ma_lop_thi_0103_va_ma_65_ky_tu_thanh_null()
    {
        var a = ShipmentFailureMapper.Map(R(tracking: Ma, failureCode: ShippingHubErrorCodes.HangKhongPhanHoi, kind: CarrierFailureKind.Transient));
        Assert.Equal(ShipmentAttemptResult.TransientFailure, a.Result);
        Assert.Equal(ShippingHubErrorCodes.HangKhongPhanHoi, a.FailureCode);
        Assert.Equal(CarrierFailureKind.Transient, a.EtoKind);
        Assert.Equal(Ma, a.ProviderTrackingCode);

        var b = ShipmentFailureMapper.Map(R(tracking: new string('X', 65), failureCode: "Khac:9999", kind: CarrierFailureKind.Transient));
        Assert.Equal(ShipmentAttemptResult.TransientFailure, b.Result);
        Assert.Equal(ShippingHubErrorCodes.CarrierRejected, b.FailureCode);
        Assert.Null(b.ProviderTrackingCode);
    }

    [Theory]
    [InlineData(CarrierFailureKind.None)]
    [InlineData((CarrierFailureKind)99)]
    [InlineData((CarrierFailureKind)(-1))]
    public void BR026_FailureKind_None_hoac_gia_tri_la_la_loi_adapter_thi_fail_closed_TransientFailure_khong_Rejected(CarrierFailureKind kind)
    {
        var o = ShipmentFailureMapper.Map(R(failureCode: ShippingHubErrorCodes.InvalidAddressForCarrier, kind: kind));

        Assert.Equal(ShipmentAttemptResult.TransientFailure, o.Result);
        Assert.Equal(CarrierFailureKind.Transient, o.EtoKind);
        Assert.Equal(ShippingHubErrorCodes.InvalidAddressForCarrier, o.FailureCode);
        Assert.NotEqual(ShipmentAttemptResult.Rejected, o.Result);
    }

    // ═════════════════════════ Q4 — bất biến trên MỌI tổ hợp ═════════════════════════

    [Fact]
    public void Q4_BR026_duyet_MOI_to_hop_khong_NEM_khong_outcome_nao_vua_Rejected_vua_co_ma_va_cac_bat_bien_con_lai_dung()
    {
        var kinds = new[] { CarrierFailureKind.None, CarrierFailureKind.Business, CarrierFailureKind.Transient, CarrierFailureKind.Configuration, (CarrierFailureKind)99 };
        var trackings = new string?[] { null, "", Ma, new string('Z', 65) };
        var codes = new string?[] { null, ShippingHubErrorCodes.InvalidAddressForCarrier, "Khac:9999" };
        var fees = new decimal?[] { null, 100m, -1m };
        var currencies = new string?[] { null, "VND", "vnd" };
        var bools = new[] { false, true };

        var soToHop = 0;
        var loi = new List<string>();
        foreach (var kind in kinds)
        foreach (var tracking in trackings)
        foreach (var code in codes)
        foreach (var success in bools)
        foreach (var already in bools)
        foreach (var fee in fees)
        foreach (var currency in currencies)
        {
            soToHop++;
            var id = $"kind={kind} tracking={(tracking is null ? "null" : tracking.Length.ToString())} code={code ?? "null"} success={success} already={already} fee={fee?.ToString() ?? "null"} cur={currency ?? "null"}";
            ShipmentCreateOutcome o;
            try
            {
                o = ShipmentFailureMapper.Map(R(success, already, tracking, fee, currency, code, kind));
            }
            catch (Exception e)
            {
                loi.Add($"NÉM {e.GetType().Name}: {id}");
                continue;
            }

            var tracKhaDung = ShipmentFailureMapper.IsUsableTrackingCode(tracking);
            var phiHopLe = fee is >= 0m && currency is "VND";
            var thanhCongTheoHang = success || already;

            if (o.Result == ShipmentAttemptResult.Rejected && o.ProviderTrackingCode is not null) loi.Add($"Rejected mang mã: {id}");
            if (o.Result == ShipmentAttemptResult.Rejected && (o.Fee is not null || o.FeeCurrency is not null)) loi.Add($"Rejected mang phí: {id}");
            if (o.Result == ShipmentAttemptResult.Rejected && (thanhCongTheoHang || tracKhaDung || kind is not (CarrierFailureKind.Business or CarrierFailureKind.Configuration))) loi.Add($"Rejected sai điều kiện: {id}");
            if (o.Result == ShipmentAttemptResult.Rejected && o.EtoKind != kind) loi.Add($"Rejected EtoKind không nguyên văn: {id}");

            var duKienThanhCong = thanhCongTheoHang && tracKhaDung && phiHopLe;
            if (o.LaThanhCong != duKienThanhCong) loi.Add($"LaThanhCong={o.LaThanhCong} ≠ {duKienThanhCong}: {id}");
            if (o.LaThanhCong && o.Result != (already ? ShipmentAttemptResult.DuplicateIgnored : ShipmentAttemptResult.Created)) loi.Add($"thành công sai loại: {id}");
            if (o.LaThanhCong && (o.FailureCode is not null || o.EtoKind != CarrierFailureKind.None || o.ProviderTrackingCode != tracking || o.Fee is null || o.FeeCurrency != "VND")) loi.Add($"thành công sai trường: {id}");
            if (!o.LaThanhCong && (o.FailureCode is null || !ShipmentFailureMapper.IsModuleErrorCode(o.FailureCode))) loi.Add($"thất bại mã ngoài tập: {id}");
            if (!o.LaThanhCong && (o.Fee is not null || o.FeeCurrency is not null)) loi.Add($"thất bại mang phí: {id}");
            if (o.ProviderTrackingCode is not null && !tracKhaDung) loi.Add($"mã không dùng được lọt qua: {id}");
            if (o.Result is not ShipmentAttemptResult.Rejected && !o.LaThanhCong && o.EtoKind != CarrierFailureKind.Transient) loi.Add($"TransientFailure sai EtoKind: {id}");
            if (thanhCongTheoHang && !duKienThanhCong && o.Result == ShipmentAttemptResult.Rejected) loi.Add($"nhánh Success/AlreadyExisted không được Rejected: {id}");
        }

        Assert.Equal(5 * 4 * 3 * 2 * 2 * 3 * 3, soToHop);
        Assert.True(loi.Count == 0, $"{loi.Count} tổ hợp vi phạm; ví dụ đầu: {string.Join(" || ", loi.Take(5))}");
    }

    // ═════════════════════════ IsUsableTrackingCode / IsModuleErrorCode ═════════════════════════

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData(" ", false)]
    [InlineData("\t\n", false)]
    [InlineData("A", true)]
    [InlineData(" A ", true)]
    public void IsUsableTrackingCode_theo_khoang_trang(string? ma, bool mongDoi)
        => Assert.Equal(mongDoi, ShipmentFailureMapper.IsUsableTrackingCode(ma));

    [Fact]
    public void IsUsableTrackingCode_bien_64_dung_65_khong_theo_ProviderTrackingCodeMaxLength()
    {
        Assert.Equal(64, ShippingHubConsts.ProviderTrackingCodeMaxLength);
        Assert.True(ShipmentFailureMapper.IsUsableTrackingCode(new string('A', 64)));
        Assert.False(ShipmentFailureMapper.IsUsableTrackingCode(new string('A', 65)));
    }

    [Fact]
    public void Q1_IsModuleErrorCode_MOI_const_string_cua_ShippingHubErrorCodes_deu_hop_le_va_tap_khong_rong()
    {
        var hang = typeof(ShippingHubErrorCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue()!)
            .ToArray();

        Assert.True(hang.Length >= 13, $"phải có ≥ 13 hằng 0101..0113, thấy {hang.Length}");
        Assert.All(hang, ma => Assert.True(ShipmentFailureMapper.IsModuleErrorCode(ma), ma));
        Assert.Contains(ShippingHubErrorCodes.CarrierRejected, hang);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("eCommerce:Shipping:0999")]
    [InlineData("eCommerce:Shipping:0401")]
    [InlineData("Khac:9999")]
    [InlineData("ECOMMERCE:SHIPPING:0103")]
    [InlineData(" eCommerce:Shipping:0103")]
    [InlineData("eCommerce:Shipping:0103 ")]
    public void Q1_IsModuleErrorCode_ma_ngoai_tap_hoac_sai_hoa_thuong_hoac_thua_khoang_trang_la_false(string? ma)
        => Assert.False(ShipmentFailureMapper.IsModuleErrorCode(ma));

    // ═════════════════════════ ShipmentCreateOutcome ═════════════════════════

    [Theory]
    [InlineData(ShipmentAttemptResult.Created, true)]
    [InlineData(ShipmentAttemptResult.DuplicateIgnored, true)]
    [InlineData(ShipmentAttemptResult.Rejected, false)]
    [InlineData(ShipmentAttemptResult.TransientFailure, false)]
    [InlineData(ShipmentAttemptResult.Cancelled, false)]
    public void Outcome_LaThanhCong_chi_Created_va_DuplicateIgnored(ShipmentAttemptResult ketCuc, bool mongDoi)
        => Assert.Equal(mongDoi, new ShipmentCreateOutcome(ketCuc, null, CarrierFailureKind.None, null, null, null).LaThanhCong);
}
