using System.Diagnostics;
using System.Text.Json.Nodes;
using eCommerce.ShippingHub.Webhooks;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-002` lát `W21-2a` lượt 2 (phiên `N248`, vai `qa`) — <b>TC-07 phần hàm masker</b> (<c>BR-SHP-002-006</c>, NFR-004): <see cref="ShipmentWebhookPayloadMasker.Apply"/> che dữ liệu nhạy cảm
/// TRƯỚC khi lưu <c>RawPayloadMasked</c>/log. Kỳ vọng theo TẬP MẪU đã chốt ở BR-006 / chú thích lớp: (1) giá trị của khoá JSON/form nhạy cảm (bí mật, tài khoản, PII người nhận) → <c>***</c> giữ khoá;
/// (2) email → <c>***</c>; (3) SĐT Việt Nam <c>0</c>/<c>84</c>/<c>+84</c> + 9–10 số → <c>***</c> + 3 số cuối; (4) chuỗi 12–19 chữ số → <c>***</c> + 4 số cuối. Hàm thuần, không ném, <c>null</c>/rỗng trả nguyên.
/// 📌 Giảm thiểu, KHÔNG bảo đảm (tên/địa chỉ viết tự do ngoài khoá đã biết không nhận ra được) — test không khẳng định điều đó.
/// </summary>
public class ShippingHubWebhookMaskerTests
{
    private const string M = ShipmentWebhookPayloadMasker.Mask;

    // ═════════════════════════ null / rỗng / không ném ═════════════════════════

    [Fact]
    public void TC07_BR006_null_tra_null_rong_tra_rong_khong_nem()
    {
        Assert.Null(ShipmentWebhookPayloadMasker.Apply(null));
        Assert.Equal(string.Empty, ShipmentWebhookPayloadMasker.Apply(string.Empty));
        Assert.Equal("   ", ShipmentWebhookPayloadMasker.Apply("   ")); // chỉ khoảng trắng: không có gì để che, trả nguyên
    }

    [Theory]
    [InlineData("{\"password\":\"")]                 // JSON cụt, nháy chưa đóng
    [InlineData("{\"password\":")]                   // thiếu giá trị
    [InlineData("password=")]                        // form giá trị rỗng
    [InlineData("\"name\"")]                         // chỉ có khoá
    [InlineData("@@@@@@")]
    [InlineData("+84")]
    [InlineData("0")]
    [InlineData("\uD800 lone surrogate \uDC00")]
    [InlineData("\0\0\0 control")]
    [InlineData("{{{{[[[[\"\"\"\"::::,,,,")]
    [InlineData("a@b")]                               // email chưa đủ TLD
    public void TC07_BR006_khong_nem_voi_chuoi_bat_ky_ke_ca_cut_va_rac(string raw)
    {
        var kq = Record.Exception(() => ShipmentWebhookPayloadMasker.Apply(raw));

        Assert.Null(kq);
    }

    [Fact]
    public void TC07_BR006_khong_co_gi_nhay_cam_tra_nguyen_khong_cat_do_dai()
    {
        var thuong = "{\"status\":\"delivering\",\"order_code\":\"GHN123456\",\"cod_amount\":250000,\"reason\":\"Giao that bai\"}";

        Assert.Equal(thuong, ShipmentWebhookPayloadMasker.Apply(thuong));
    }

    // ═════════════════════════ (1) khoá JSON nhạy cảm ═════════════════════════

    [Theory]
    [InlineData("password")]
    [InlineData("secret")]
    [InlineData("client_secret")]
    [InlineData("token")]
    [InlineData("api_token")]
    [InlineData("access_token")]
    [InlineData("refresh_token")]
    [InlineData("authorization")]
    [InlineData("otp")]
    [InlineData("pin")]
    [InlineData("card_number")]
    [InlineData("cardnumber")]
    [InlineData("cvv")]
    [InlineData("cvc")]
    [InlineData("hash")]
    [InlineData("signature")]
    [InlineData("account_number")]
    [InlineData("account_no")]
    [InlineData("bank_account")]
    [InlineData("stk")]
    [InlineData("name")]
    [InlineData("full_name")]
    [InlineData("to_name")]
    [InlineData("from_name")]
    [InlineData("receiver_name")]
    [InlineData("recipient_name")]
    [InlineData("customer_name")]
    [InlineData("sender_name")]
    [InlineData("buyer_name")]
    [InlineData("contact_name")]
    [InlineData("shipper_name")]
    [InlineData("toName")]
    [InlineData("receiverName")]
    [InlineData("to_phone")]
    [InlineData("receiverPhone")]
    [InlineData("mobile")]
    [InlineData("tel")]
    [InlineData("contact_email")]
    [InlineData("address")]
    [InlineData("to_address")]
    [InlineData("deliveryAddress")]
    public void TC07_BR006_JSON_khoa_nhay_cam_che_gia_tri_giu_khoa(string khoa)
    {
        const string boBiMat = "Gia tri rat bi mat";
        var raw = "{\"status\":\"ok\",\"" + khoa + "\":\"" + boBiMat + "\",\"order_code\":\"GHN1\"}";

        var kq = ShipmentWebhookPayloadMasker.Apply(raw)!;

        Assert.DoesNotContain("rat bi mat", kq);
        Assert.Contains("\"" + khoa + "\":\"" + M + "\"", kq);
        Assert.Contains("\"status\":\"ok\"", kq);          // khoá thường giữ nguyên
        Assert.Contains("\"order_code\":\"GHN1\"", kq);
    }

    [Theory]
    [InlineData("PASSWORD")]
    [InlineData("Token")]
    [InlineData("Receiver_Name")]
    public void TC07_BR006_khoa_khong_phan_biet_hoa_thuong(string khoa)
    {
        var kq = ShipmentWebhookPayloadMasker.Apply("{\"" + khoa + "\":\"bi-mat-xyz\"}")!;

        Assert.DoesNotContain("bi-mat-xyz", kq);
        Assert.Contains(M, kq);
    }

    [Fact]
    public void TC07_BR006_JSON_gia_tri_so_cua_khoa_nhay_cam_cung_che()
    {
        var kq = ShipmentWebhookPayloadMasker.Apply("{\"otp\": 482913,\"stk\":123456789}")!;

        Assert.DoesNotContain("482913", kq);
        Assert.DoesNotContain("123456789", kq);
        // N257/D-552: thân JSON nay ghi lại bằng ToJsonString() (không dấu cách sau ':') ⇒ so khớp theo giá trị đã parse, không theo khoảng trắng.
        Assert.Equal(M, JsonNode.Parse(kq)!["otp"]!.GetValue<string>());
        Assert.Equal(M, JsonNode.Parse(kq)!["stk"]!.GetValue<string>());
    }

    [Fact]
    public void TC07_BR006_JSON_gia_tri_co_dau_nhay_escape_che_tron_gia_tri_khong_ro_phan_duoi()
    {
        var kq = ShipmentWebhookPayloadMasker.Apply("{\"receiver_name\":\"Nguyen \\\"Van\\\" Quyen Zeta\",\"status\":\"ok\"}")!;

        Assert.DoesNotContain("Quyen", kq);
        Assert.DoesNotContain("Zeta", kq);
        Assert.Contains("\"status\":\"ok\"", kq);
    }

    [Fact]
    public void TC07_BR006_khoa_chi_khop_tron_ten_trong_dau_nhay_khoa_chua_tu_nhay_cam_nhu_status_khong_bi_che()
    {
        // "status", "tracking_code", "reason", "cod_amount", "weight" không phải khoá nhạy cảm ⇒ giữ nguyên.
        var raw = "{\"tracking_code\":\"abc123\",\"reason\":\"khach hen lai\",\"weight\":800}";

        Assert.Equal(raw, ShipmentWebhookPayloadMasker.Apply(raw));
    }

    // ═════════════════════════ (1) khoá dạng form ═════════════════════════

    [Fact]
    public void TC07_BR006_form_urlencoded_che_gia_tri_khoa_nhay_cam_giu_khoa_va_tham_so_khac()
    {
        var kq = ShipmentWebhookPayloadMasker.Apply("password=sieu-bi-mat&status=ok&token=abcxyz")!;

        Assert.Equal("password=" + M + "&status=ok&token=" + M, kq);
    }

    [Fact]
    public void TC07_BR006_form_sau_dau_hoi_cung_che()
    {
        var kq = ShipmentWebhookPayloadMasker.Apply("https://x.vn/hook?order=1&secret=zzzzzz&b=2")!;

        Assert.DoesNotContain("zzzzzz", kq);
        Assert.Contains("secret=" + M, kq);
        Assert.Contains("order=1", kq);
        Assert.Contains("b=2", kq);
    }

    // ═════════════════════════ (2) email ═════════════════════════

    [Theory]
    [InlineData("lien he a.b+c@ex-ample.co.vn nhe", "lien he " + M + " nhe")]
    [InlineData("khach@gmail.com", M)]
    [InlineData("A_B%C-1@sub.domain.example.org.", M + ".")]
    public void TC07_BR006_email_o_bat_ky_dau_cung_che(string raw, string kyVong)
        => Assert.Equal(kyVong, ShipmentWebhookPayloadMasker.Apply(raw));

    // ═════════════════════════ (3) SĐT Việt Nam ═════════════════════════

    [Theory]
    [InlineData("0912345678", M + "678")]
    [InlineData("0912 345 678", M + "678")]
    [InlineData("091.234.5678", M + "678")]
    [InlineData("091-234-5678", M + "678")]
    [InlineData("+84912345678", M + "678")]
    [InlineData("+84 91 234 5678", M + "678")]
    [InlineData("84912345678", M + "678")]
    [InlineData("0281234567", M + "567")]            // máy bàn 0 + 9 số
    [InlineData("0123456789", M + "789")]
    public void TC07_BR006_SDT_VN_che_giu_3_so_cuoi(string raw, string kyVong)
    {
        Assert.Equal(kyVong, ShipmentWebhookPayloadMasker.Apply(raw));
        Assert.Equal("SDT: " + kyVong + " nhe", ShipmentWebhookPayloadMasker.Apply("SDT: " + raw + " nhe"));
    }

    [Theory]
    [InlineData("123456789")]              // 9 số, không tiền tố 0/84
    [InlineData("10912345678")]            // dính chữ số phía trước
    [InlineData("091234567")]              // 0 + 8 số = quá ngắn
    [InlineData("GHN0912")]                // mã đơn ngắn
    public void TC07_BR006_chuoi_so_khong_phai_SDT_VN_giu_nguyen(string raw)
        => Assert.Equal(raw, ShipmentWebhookPayloadMasker.Apply(raw));

    // ═════════════════════════ (4) chuỗi 12–19 chữ số ═════════════════════════

    [Theory]
    [InlineData("4111111111111111", M + "1111")]          // 16 số thẻ
    [InlineData("4111 1111 1111 1111", M + "1111")]
    [InlineData("4111-1111-1111-1111", M + "1111")]
    [InlineData("123456789012", M + "9012")]              // đúng 12
    [InlineData("1234567890123456789", M + "6789")]       // đúng 19
    [InlineData("8412345678901234", M + "1234")]          // bắt đầu bằng 84 nhưng quá dài cho SĐT ⇒ vẫn là chuỗi số dài
    public void TC07_BR006_chuoi_12_den_19_chu_so_che_giu_4_so_cuoi(string raw, string kyVong)
        => Assert.Equal(kyVong, ShipmentWebhookPayloadMasker.Apply(raw));

    [Fact]
    public void TC07_BR006_chuoi_11_chu_so_khong_bi_che_la_chuoi_so_dai()
        => Assert.Equal("12345678901", ShipmentWebhookPayloadMasker.Apply("12345678901"));

    [Fact]
    public void TC07_BR006_so_tai_khoan_trong_noi_dung_tu_do_cung_bi_che()
    {
        var kq = ShipmentWebhookPayloadMasker.Apply("COD chuyen khoan vao 970436123456789 truoc")!;

        Assert.DoesNotContain("970436123456789", kq);
        Assert.Contains(M + "6789", kq);
    }

    // ═════════════════════════ Tổng hợp + tính chất ═════════════════════════

    [Fact]
    public void TC07_BR006_payload_hang_gia_lap_khong_con_PII_con_giu_truong_nghiep_vu()
    {
        const string raw = "{\"order_code\":\"GHN777\",\"status\":\"delivered\",\"to_name\":\"Le Thi Hoa\",\"to_phone\":\"0987654321\","
            + "\"to_address\":\"12 Nguyen Trai\",\"note\":\"goi 0912345678 hoac hoa@mail.com\",\"cod_amount\":250000,\"bank\":\"4111111111111111\"}";

        var kq = ShipmentWebhookPayloadMasker.Apply(raw)!;

        foreach (var ro in new[] { "Le Thi Hoa", "0987654321", "12 Nguyen Trai", "0912345678", "hoa@mail.com", "4111111111111111" })
            Assert.DoesNotContain(ro, kq);
        Assert.Contains("\"order_code\":\"GHN777\"", kq);
        Assert.Contains("\"status\":\"delivered\"", kq);
        Assert.Contains("\"cod_amount\":250000", kq);
    }

    [Fact]
    public void TC07_BR006_tat_dinh_va_luy_dang_apply_hai_lan_bang_apply_mot_lan()
    {
        const string raw = "{\"to_phone\":\"0987654321\",\"x\":\"hoa@mail.com 0912345678 4111 1111 1111 1111\",\"password\":\"p\"}";

        var mot = ShipmentWebhookPayloadMasker.Apply(raw);

        Assert.Equal(mot, ShipmentWebhookPayloadMasker.Apply(raw));
        Assert.Equal(mot, ShipmentWebhookPayloadMasker.Apply(mot));
    }

    // ═════════════════════════ TC-57 — D-552 A1 + D-553: duyệt cây JSON, regex dự phòng ═════════════════════════

    private const string BodyLong = "\"event_id\":\"EVT-57\",\"tracking\":\"GHN57\",\"status\":\"delivering\",\"occurred_at\":\"2026-12-14T10:00:00Z\"";

    // Verifier giả dùng ParseAsync = DefaultParse (mã thật của fake KẾ THỪA lớp cơ sở, §6.1/D-545 Q12): sự kiện parse từ thân đã che phải bằng sự kiện parse từ thân gốc.
    private static void AssertParseKhongDoi(string goc, string daChe)
        => Assert.Equal(FakeShipmentWebhookVerifier.DefaultParse(goc), FakeShipmentWebhookVerifier.DefaultParse(daChe));

    [Fact]
    public void TC57_BR006_D552_a_gia_tri_object_va_mang_cua_khoa_nhay_cam_bi_che_JSON_hop_le_va_truong_dinh_danh_giu()
    {
        var goc = "{" + BodyLong + ",\"to_address\":{\"street\":\"12 Lê Lợi\",\"ward\":\"Bến Nghé\"},\"names\":[\"Nguyễn Văn A\"],"
                  + "\"receiver\":{\"name\":\"Trần Thị B\",\"phone\":\"0901234567\"}}";

        var kq = ShipmentWebhookPayloadMasker.Apply(goc)!;

        foreach (var ro in new[] { "Lê Lợi", "Bến Nghé", "Nguyễn Văn A", "Trần Thị B", "0901234567", "901234567" })
            Assert.DoesNotContain(ro, kq);
        var cay = JsonNode.Parse(kq)!;   // JSON hợp lệ (không ném)
        Assert.Equal(M, cay["to_address"]!.GetValue<string>());
        Assert.Equal(M, cay["names"]!.GetValue<string>());
        Assert.Equal(M, cay["receiver"]!["name"]!.GetValue<string>());
        Assert.Equal(M, cay["receiver"]!["phone"]!.GetValue<string>());
        Assert.Equal("EVT-57", cay["event_id"]!.GetValue<string>());
        Assert.Equal("GHN57", cay["tracking"]!.GetValue<string>());
        Assert.Equal("delivering", cay["status"]!.GetValue<string>());
        Assert.Equal("2026-12-14T10:00:00Z", cay["occurred_at"]!.GetValue<string>());
        AssertParseKhongDoi(goc, kq);
    }

    [Fact]
    public void TC57_BR006_D552_a_khoa_long_sau_trong_mang_doi_tuong_va_chuoi_con_lai_van_qua_regex_SDT_email()
    {
        var goc = "{" + BodyLong + ",\"parcels\":[{\"receiver\":{\"fullName\":\"Phạm Văn Sâu\"},\"note\":\"goi 0912345678 hoac sau@mail.com\"}],\"cod_amount\":250000}";

        var kq = ShipmentWebhookPayloadMasker.Apply(goc)!;

        Assert.DoesNotContain("Phạm Văn Sâu", kq);
        Assert.DoesNotContain("0912345678", kq);
        Assert.DoesNotContain("sau@mail.com", kq);
        var cay = JsonNode.Parse(kq)!;
        Assert.Equal(M, cay["parcels"]![0]!["receiver"]!["fullName"]!.GetValue<string>());
        Assert.Equal("goi " + M + "678 hoac " + M, cay["parcels"]![0]!["note"]!.GetValue<string>());
        Assert.Equal(250000, cay["cod_amount"]!.GetValue<int>());   // khoá thường giữ kiểu số
        AssertParseKhongDoi(goc, kq);
    }

    [Theory]
    [InlineData("phone=0912345678&status=5", "phone=" + M + "&status=5")]
    [InlineData("status=5&email=a@b.com&order=GHN1", "status=5&email=" + M + "&order=GHN1")]
    public void TC57_BR006_D552_b_than_form_khong_phai_JSON_van_che_qua_regex(string raw, string kyVong)
        => Assert.Equal(kyVong, ShipmentWebhookPayloadMasker.Apply(raw));

    [Theory]
    [InlineData("{\"phone\":\"0912345678\"")]                       // thiếu '}'
    [InlineData("{\"phone\":\"0912345678\",\"receiver_name\":\"Vo Van Hu\"")]
    [InlineData("[{\"to_phone\":\"0912345678\"")]                   // mảng cụt
    public void TC57_BR006_D552_c_JSON_hong_khong_nem_va_van_che_qua_regex_du_phong(string raw)
    {
        string? kq = null;
        var loi = Record.Exception(() => kq = ShipmentWebhookPayloadMasker.Apply(raw));

        Assert.Null(loi);
        Assert.DoesNotContain("0912345678", kq);
        Assert.DoesNotContain("Vo Van Hu", kq);
    }

    [Theory]
    [InlineData("names")]
    [InlineData("fullNames")]
    [InlineData("receiver_names")]
    [InlineData("Customer_Names")]   // không phân biệt hoa/thường
    public void TC57_BR006_D553_d_khoa_so_nhieu_mang_ten_chuoi_bi_che_JSON_hop_le(string khoa)
    {
        var goc = "{" + BodyLong + ",\"" + khoa + "\":[\"Nguyễn Văn An\",\"Lê Thị Bình\"]}";

        var kq = ShipmentWebhookPayloadMasker.Apply(goc)!;

        Assert.DoesNotContain("Nguyễn Văn An", kq);
        Assert.DoesNotContain("Lê Thị Bình", kq);
        var cay = JsonNode.Parse(kq)!;
        Assert.Equal(M, cay[khoa]!.GetValue<string>());
        Assert.Equal("EVT-57", cay["event_id"]!.GetValue<string>());
        AssertParseKhongDoi(goc, kq);
    }

    [Theory]
    [InlineData("name")]
    [InlineData("full_name")]
    [InlineData("to_name")]
    public void TC57_BR006_D553_d_khoa_so_it_van_che_khong_co_hoi_quy(string khoa)
    {
        var kq = ShipmentWebhookPayloadMasker.Apply("{\"" + khoa + "\":\"Ho Ten Day Du\"}")!;

        Assert.DoesNotContain("Ho Ten Day Du", kq);
        Assert.Equal(M, JsonNode.Parse(kq)![khoa]!.GetValue<string>());
    }

    // TC-57 (e) — REV E1 (N257): JSON HỢP LỆ nhưng TRÙNG KHOÁ (JsonDocument cho phép, verifier/ParseAsync vẫn chấp nhận). JsonObject dựng lười ⇒ nghi ngờ
    // ArgumentException khi duyệt (CheNut/ToJsonString nằm ngoài try). Hợp đồng ("Hàm thuần, tất định, không ném" — chú thích lớp + §5.2): Apply KHÔNG ném
    // và kết quả KHÔNG chứa PII gốc (rơi về regex hoặc ghi "***" đều được).
    [Theory]
    [InlineData("{\"a\":1,\"a\":2,\"phone\":\"0901234567\"}", "0901234567")]                                              // trùng ở gốc + khoá nhạy cảm
    [InlineData("{\"phone\":\"0901234567\",\"phone\":\"0901234567\"}", "0901234567")]                                     // trùng ngay khoá nhạy cảm
    [InlineData("{\"x\":{\"a\":1,\"a\":2},\"to_phone\":\"0901234567\"}", "0901234567")]                                   // trùng trong object lồng
    [InlineData("{\"event_id\":\"E1\",\"receiver\":{\"name\":\"Vo Van Hu\",\"name\":\"Vo Van Hu\"},\"note\":\"x\"}", "Vo Van Hu")] // trùng khoá tên trong object lồng
    [InlineData("[{\"a\":1,\"a\":2,\"receiver_name\":\"Vo Van Hu\"}]", "Vo Van Hu")]                                      // trùng trong phần tử mảng
    [InlineData("{\"note\":\"goi 0912345678\",\"note\":\"hoa@mail.com\",\"k\":1,\"k\":2}", "hoa@mail.com")]               // trùng ở khoá chuỗi thường (qua CheChuoi)
    public void TC57_BR006_D552_e_E1_JSON_hop_le_trung_khoa_khong_nem_va_khong_lo_PII(string raw, string pii)
    {
        string? kq = null;
        var loi = Record.Exception(() => kq = ShipmentWebhookPayloadMasker.Apply(raw));

        Assert.Null(loi);
        Assert.NotNull(kq);
        Assert.DoesNotContain(pii, kq);
        Assert.DoesNotContain("0901234567", kq);
        Assert.DoesNotContain("0912345678", kq);
    }

    [Fact]
    public void TC57_BR006_D552_than_JSON_da_che_roi_apply_lai_khong_doi_va_chuoi_Unicode_con_doc_duoc()
    {
        var goc = "{" + BodyLong + ",\"to_address\":{\"street\":\"12 Lê Lợi\"},\"note\":\"Giao tại Bến Nghé\"}";

        var mot = ShipmentWebhookPayloadMasker.Apply(goc)!;

        Assert.Equal(mot, ShipmentWebhookPayloadMasker.Apply(mot));
        Assert.Contains("Giao tại Bến Nghé", mot);   // chuỗi tự do không nhạy cảm giữ nguyên, không bị escape \uXXXX
    }

    // ═════════════════════════ Hiệu năng: blob 64 KB không có '@' (NonBacktracking) ═════════════════════════

    [Fact]
    public void TC07_BR006_blob_64KB_ky_tu_email_khong_co_a_cong_chay_nhanh_khong_bac_hai()
    {
        // Lớp ký tự lặp của phần local-part email: chữ, số, . _ % + - — không có '@' ⇒ engine quay lui sẽ bậc hai.
        var blob = string.Concat(Enumerable.Repeat("abcDEF0123456789._%+-", 65536 / 21 + 1))[..65536];
        Assert.DoesNotContain('@', blob);

        var sw = Stopwatch.StartNew();
        var kq = ShipmentWebhookPayloadMasker.Apply(blob);
        sw.Stop();

        Assert.NotNull(kq);
        Assert.True(sw.ElapsedMilliseconds < 3000, $"Apply trên blob 64 KB mất {sw.ElapsedMilliseconds} ms (kỳ vọng < 3000 ms)");
    }

    [Fact]
    public void TC07_BR006_blob_64KB_toan_chu_cai_va_toan_chu_so_cung_chay_nhanh()
    {
        var chuCai = new string('a', 65536);
        var chuSo = new string('7', 65536);

        var sw = Stopwatch.StartNew();
        var a = ShipmentWebhookPayloadMasker.Apply(chuCai);
        var b = ShipmentWebhookPayloadMasker.Apply(chuSo);
        sw.Stop();

        Assert.Equal(chuCai, a);
        Assert.NotNull(b);
        Assert.DoesNotContain("7777777777777", b); // chuỗi số dài đã bị che từng cụm 12–19
        Assert.True(sw.ElapsedMilliseconds < 3000, $"Apply trên hai blob 64 KB mất {sw.ElapsedMilliseconds} ms (kỳ vọng < 3000 ms)");
    }
}
