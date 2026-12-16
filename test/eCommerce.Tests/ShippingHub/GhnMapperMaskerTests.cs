using System.Text.Json;
using eCommerce.ShippingHub.Carriers;
using eCommerce.ShippingHub.Carriers.Ghn;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-001` lát `W20-2e` — (1) <c>CarrierFailureMessageMasker</c> (BR-012, `SHP-001` §12): cắt 2000, giữ 4 số cuối, che trường JSON nhạy cảm/PII, che giá trị bí mật đã biết;
/// (2) <c>GhnPayloadMapper</c> (BR-011): nơi DUY NHẤT chứa tên trường GHN — dựng payload/header đúng từ request trung tính và đọc phản hồi. Fixture JSON TỰ VIẾT (R3-2).
/// </summary>
public class GhnMapperMaskerTests
{
    // ═════════════════════════ CarrierFailureMessageMasker ═════════════════════════

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void BR012_Masker_null_hoac_rong_giu_nguyen(string? m)
        => Assert.Equal(m, CarrierFailureMessageMasker.Apply(m, "secret"));

    [Fact]
    public void BR012_Masker_3000_ky_tu_bi_cat_dung_2000_va_hang_so_la_2000()
    {
        Assert.Equal(2000, CarrierFailureMessageMasker.MaxLength);
        Assert.Equal(ShippingHubConsts.FailureMessageMaxLength, CarrierFailureMessageMasker.MaxLength);

        Assert.Equal(2000, CarrierFailureMessageMasker.Apply(new string('a', 3000))!.Length);
        Assert.Equal(2000, CarrierFailureMessageMasker.Apply(new string('a', 2000))!.Length);
        Assert.Equal(1999, CarrierFailureMessageMasker.Apply(new string('a', 1999))!.Length);
    }

    [Theory]
    [InlineData("0912345678", "***5678")]
    [InlineData("so the 4111111111111111 het han", "so the ***1111 het han")]
    [InlineData("so 123456789 la 9 chu so", "so ***6789 la 9 chu so")]
    public void BR012_Masker_chuoi_so_tu_9_chu_so_tro_len_chi_giu_4_so_cuoi(string vao, string ra)
        => Assert.Equal(ra, CarrierFailureMessageMasker.Apply(vao));

    [Fact]
    public void BR012_Masker_8_chu_so_khong_bi_che_nhung_9_thi_che()
    {
        Assert.Equal("ma 12345678", CarrierFailureMessageMasker.Apply("ma 12345678"));
        Assert.DoesNotContain("123456789", CarrierFailureMessageMasker.Apply("ma 123456789")!, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"token":"abc-xyz"}""", "abc-xyz")]
    [InlineData("""{"api_token": "abc-xyz"}""", "abc-xyz")]
    [InlineData("""{"Authorization":"Bearer abc-xyz"}""", "Bearer abc-xyz")]
    [InlineData("""{"password":"hunter2"}""", "hunter2")]
    [InlineData("""{"to_phone":"abc-xyz"}""", "abc-xyz")]
    [InlineData("""{"to_name":"Nguyen Van A"}""", "Nguyen Van A")]
    [InlineData("""{"from_address":"1 Le Loi"}""", "1 Le Loi")]
    [InlineData("""{"to_address":"2 Tran Phu"}""", "2 Tran Phu")]
    [InlineData("""{"cardnumber":"abcd"}""", "abcd")]
    [InlineData("""{"cvv":"xyz9"}""", "xyz9")]
    public void BR012_Masker_truong_JSON_nhay_cam_va_PII_bi_che_gia_tri_giu_khoa(string vao, string giaTri)
    {
        var ra = CarrierFailureMessageMasker.Apply(vao)!;
        Assert.DoesNotContain(giaTri, ra, StringComparison.Ordinal);
        Assert.Contains("***", ra, StringComparison.Ordinal);
    }

    [Fact]
    public void BR012_Masker_truong_khong_nhay_cam_giu_nguyen()
        => Assert.Equal("""{"code":400,"message":"sai dia chi"}""", CarrierFailureMessageMasker.Apply("""{"code":400,"message":"sai dia chi"}"""));

    [Fact]
    public void BR012_Masker_gia_tri_bi_mat_da_biet_bi_thay_o_moi_vi_tri_ke_ca_le_ngoai_JSON__bo_qua_null_rong()
    {
        var ra = CarrierFailureMessageMasker.Apply("loi tok-SECRET-1 va lai tok-SECRET-1; khac: s2", "tok-SECRET-1", null, "", "s2")!;

        Assert.DoesNotContain("tok-SECRET-1", ra, StringComparison.Ordinal);
        Assert.DoesNotContain("s2", ra, StringComparison.Ordinal);
        Assert.Equal("loi *** va lai ***; khac: ***", ra);
    }

    [Fact]
    public void BR012_Masker_thuan_tuy_tat_dinh__khong_NEM_voi_chuoi_la()
    {
        var vao = "\0​{\"token\":\"" + new string('9', 40) + "\"} 12 34 56 78 90";
        Assert.Equal(CarrierFailureMessageMasker.Apply(vao, "x"), CarrierFailureMessageMasker.Apply(vao, "x"));
    }

    // ═════════════════════════ GhnPayloadMapper — header/hằng ═════════════════════════

    [Fact]
    public void BR011_Mapper_hang_so_header_va_tien_te()
    {
        Assert.Equal("Token", GhnPayloadMapper.TokenHeader);
        Assert.Equal("ShopId", GhnPayloadMapper.ShopIdHeader);
        Assert.Equal("VND", GhnPayloadMapper.Currency);
    }

    // ═════════════════════════ GhnPayloadMapper — dựng payload ═════════════════════════

    private static JsonElement Parse(string json) => JsonDocument.Parse(json).RootElement;

    private static CarrierCreateShipmentRequest ReqChiTiet(string? serviceId = "svc-9", string? note = "giao gio hanh chinh", decimal quantity = 1.5m)
        => new("order-77",
            new CarrierAddress("Nguyen Van A", "0912345678", "1 Le Loi", "201", "Ha Noi", "1442", "Dong Da", "20308", "Lang Ha"),
            new CarrierAddress("Kho", "0900000001", "Kho 1", "202", "HCM", "1443", "Q1", "W-FROM", "BenNghe"),
            1250, 250000, "VND", serviceId, note,
            new[] { new CarrierShipmentItem("SKU-1", quantity, 300) }, "corr-1");

    [Fact]
    public void BR011_BuildCreateBody_dung_truong_tu_request_trung_tinh_ma_so_la_so_ma_chu_la_chuoi()
    {
        var j = Parse(GhnPayloadMapper.BuildCreateBody(ReqChiTiet(), new ShippingHubProviderOptions()));

        Assert.Equal("order-77", j.GetProperty("client_order_code").GetString());
        Assert.Equal("Nguyen Van A", j.GetProperty("to_name").GetString());
        Assert.Equal("0912345678", j.GetProperty("to_phone").GetString());
        Assert.Equal("1 Le Loi", j.GetProperty("to_address").GetString());
        Assert.Equal("Kho", j.GetProperty("from_name").GetString());
        Assert.Equal(250000L, j.GetProperty("cod_amount").GetInt64());
        Assert.Equal(1250, j.GetProperty("weight").GetInt32());
        Assert.Equal(1442L, j.GetProperty("to_district_id").GetInt64());          // mã dạng số ⇒ số
        Assert.Equal(20308L, j.GetProperty("to_ward_code").GetInt64());
    }

    [Fact]
    public void BR011_BuildCreateBody_ma_dang_so_thanh_JSON_number_ma_dang_chu_thanh_string()
    {
        var j = Parse(GhnPayloadMapper.BuildCreateBody(ReqChiTiet(), new ShippingHubProviderOptions()));

        Assert.Equal(JsonValueKind.Number, j.GetProperty("to_district_id").ValueKind);
        Assert.Equal(JsonValueKind.Number, j.GetProperty("to_ward_code").ValueKind);
        Assert.Equal(JsonValueKind.String, j.GetProperty("from_ward_code").ValueKind);
        Assert.Equal("W-FROM", j.GetProperty("from_ward_code").GetString());
    }

    [Fact]
    public void BR011_BuildCreateBody_service_id_uu_tien_request_roi_mac_dinh_roi_bo_qua__note_trong_thi_bo()
    {
        var voiReq = Parse(GhnPayloadMapper.BuildCreateBody(ReqChiTiet("5"), new ShippingHubProviderOptions { DefaultServiceId = "2" }));
        Assert.Equal(5L, voiReq.GetProperty("service_id").GetInt64());

        var macDinh = Parse(GhnPayloadMapper.BuildCreateBody(ReqChiTiet(null, null), new ShippingHubProviderOptions { DefaultServiceId = "2" }));
        Assert.Equal(2L, macDinh.GetProperty("service_id").GetInt64());
        Assert.False(macDinh.TryGetProperty("note", out _));

        var khong = Parse(GhnPayloadMapper.BuildCreateBody(ReqChiTiet(null, "  "), new ShippingHubProviderOptions()));
        Assert.False(khong.TryGetProperty("service_id", out _));
        Assert.False(khong.TryGetProperty("note", out _));
    }

    [Fact]
    public void BR011_BuildCreateBody_items_lam_tron_len_so_luong_nguyen_khong_mat_dong_hang()
    {
        var j = Parse(GhnPayloadMapper.BuildCreateBody(ReqChiTiet(quantity: 1.5m), new ShippingHubProviderOptions()));
        var it = j.GetProperty("items")[0];

        Assert.Equal("SKU-1", it.GetProperty("name").GetString());
        Assert.Equal(2, it.GetProperty("quantity").GetInt32());   // ceil(1.5)
        Assert.Equal(300, it.GetProperty("weight").GetInt32());
        Assert.Equal(1, j.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public void BR011_BuildCreateBody_khong_chua_token_va_null_request_NEM()
    {
        var body = GhnPayloadMapper.BuildCreateBody(ReqChiTiet(), new ShippingHubProviderOptions { ApiToken = "tok-SECRET-abc123", ShopId = "shop-77" });
        Assert.DoesNotContain("tok-SECRET-abc123", body, StringComparison.Ordinal);
        Assert.DoesNotContain("shop-77", body, StringComparison.Ordinal);
        Assert.Throws<ArgumentNullException>(() => GhnPayloadMapper.BuildCreateBody(null!, new ShippingHubProviderOptions()));
    }

    [Fact]
    public void BR011_BuildFeeBody_cod_la_insurance_value_chi_khi_co__ma_trong_bi_bo()
    {
        var co = Parse(GhnPayloadMapper.BuildFeeBody(new CarrierFeeRequest("P1", "10", "W1", "P2", "20", "", null, 800, 100000, "VND", "c"), new ShippingHubProviderOptions { DefaultServiceId = "3" }));
        Assert.Equal(800, co.GetProperty("weight").GetInt32());
        Assert.Equal(100000L, co.GetProperty("insurance_value").GetInt64());
        Assert.Equal(10L, co.GetProperty("from_district_id").GetInt64());
        Assert.Equal(20L, co.GetProperty("to_district_id").GetInt64());
        Assert.False(co.TryGetProperty("to_ward_code", out _));   // rỗng ⇒ không gửi
        Assert.Equal(3L, co.GetProperty("service_id").GetInt64());

        var khong = Parse(GhnPayloadMapper.BuildFeeBody(new CarrierFeeRequest(null, null, null, null, null, null, null, 800, null, "VND", "c"), new ShippingHubProviderOptions()));
        Assert.False(khong.TryGetProperty("insurance_value", out _));
        Assert.False(khong.TryGetProperty("from_district_id", out _));
    }

    [Fact]
    public void BR011_BuildCancelBody_order_codes_la_mang_chua_ma_van_don()
    {
        var j = Parse(GhnPayloadMapper.BuildCancelBody(new CarrierCancelRequest("GHN123", "order-1", "r", "c")));
        Assert.Equal(1, j.GetProperty("order_codes").GetArrayLength());
        Assert.Equal("GHN123", j.GetProperty("order_codes")[0].GetString());
    }

    // ═════════════════════════ GhnPayloadMapper — đọc phản hồi ═════════════════════════

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("khong phai json")]
    [InlineData("[1,2,3]")]
    [InlineData("\"chuoi\"")]
    [InlineData("{\"code\":200,")]
    public void BR011_ParseEnvelope_khong_doc_duoc_la_null(string? body)
        => Assert.Null(GhnPayloadMapper.ParseEnvelope(body));

    [Fact]
    public void BR011_ParseEnvelope_doc_code_message_data_va_ReadFee_ReadOrderCode_ReadTotalFee_ReadSla()
    {
        var e = GhnPayloadMapper.ParseEnvelope("""{"code":200,"message":"ok","data":{"total":22000.5,"order_code":"G9","total_fee":35000,"expected_delivery_time":"2026-12-20T10:00:00Z"}}""")!;

        Assert.Equal(200, e.Code);
        Assert.Equal("ok", e.Message);
        Assert.Equal(22000.5m, GhnPayloadMapper.ReadFee(e));
        Assert.Equal("G9", GhnPayloadMapper.ReadOrderCode(e));
        Assert.Equal(35000m, GhnPayloadMapper.ReadTotalFee(e));
        Assert.Equal(new DateTime(2026, 12, 20, 10, 0, 0), GhnPayloadMapper.ReadSlaUtc(e));
    }

    [Theory]
    [InlineData("""{"code":200,"data":{"total":"22000","order_code":123,"total_fee":null,"expected_delivery_time":"khong-phai-ngay"}}""")]
    [InlineData("""{"code":"200","data":[]}""")]
    [InlineData("""{"message":5}""")]
    public void BR011_ParseEnvelope_kieu_sai_thi_gia_tri_la_null_khong_bia_khong_NEM(string body)
    {
        var e = GhnPayloadMapper.ParseEnvelope(body)!;

        Assert.Null(GhnPayloadMapper.ReadFee(e));
        Assert.Null(GhnPayloadMapper.ReadOrderCode(e));
        Assert.Null(GhnPayloadMapper.ReadTotalFee(e));
        Assert.Null(GhnPayloadMapper.ReadSlaUtc(e));
    }

    [Theory]
    [InlineData("client_order_code already exist", true)]
    [InlineData("Duplicate CLIENT_ORDER_CODE", true)]
    [InlineData("client_order_code da ton tai", false)]       // không dấu — chỉ nhận "tồn tại" có dấu; không nhận ra ⇒ an toàn (Business)
    [InlineData("client_order_code đã tồn tại", true)]
    [InlineData("order already exist", false)]               // không nhắc client_order_code
    [InlineData("client_order_code invalid", false)]
    [InlineData("", false)]
    public void S17_IsAlreadyExisted_theo_message_nhac_client_order_code_kem_exist_duplicate_ton_tai(string msg, bool mong)
        => Assert.Equal(mong, GhnPayloadMapper.IsAlreadyExisted(new GhnEnvelope(400, msg, null)));

    [Fact]
    public void S17_IsAlreadyExisted_envelope_null_la_false()
        => Assert.False(GhnPayloadMapper.IsAlreadyExisted(null));
}
