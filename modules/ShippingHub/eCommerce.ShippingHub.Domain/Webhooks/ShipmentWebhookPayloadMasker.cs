using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace eCommerce.ShippingHub.Webhooks;

/// <summary>
/// Che dữ liệu nhạy cảm trong thân webhook vận đơn TRƯỚC khi lưu (<c>ShpShipmentEvents.RawPayloadMasked</c>) và trước khi log (BR-SHP-002-006, NFR-004;
/// <c>SHP-002-arch</c> §5.1 bước 3). Dựng RIÊNG — <b>không</b> gọi <c>PaymentTransaction.MaskSensitiveData</c> (hàm đó chỉ có 2 lớp, không che SĐT/email/tên/địa chỉ;
/// ShippingHub cũng không tham chiếu PaymentHub). Hàm thuần, tất định, không ném, không cắt độ dài (thân đã bị chặn bởi <c>MaxWebhookBodyBytes</c>).
///
/// Tập mẫu (chốt W21-2a, thứ tự áp):
/// <list type="number">
/// <item><b>Trường theo tên khoá</b> (JSON <c>"khoá": giá trị</c> — chuỗi có escape hoặc số; và form <c>khoá=giá trị</c>), không phân biệt hoa/thường:
/// bí mật (<c>password</c>, <c>secret</c>, <c>client_secret</c>, <c>token</c>, <c>api_token</c>, <c>access_token</c>, <c>refresh_token</c>, <c>authorization</c>,
/// <c>otp</c>, <c>pin</c>, <c>card_number</c>/<c>cardnumber</c>, <c>cvv</c>, <c>cvc</c>, <c>hash</c>, <c>signature</c>) · tài khoản (<c>account_number</c>, <c>account_no</c>,
/// <c>bank_account</c>, <c>stk</c>) · PII người nhận/gửi (khoá chứa <c>phone</c>/<c>mobile</c>/<c>tel</c>/<c>email</c>/<c>address</c>; <c>name</c>/<c>names</c>, <c>full_name</c>/<c>full_names</c>,
/// <c>{to|from|receiver|recipient|customer|sender|buyer|contact|shipper}_name</c>/<c>_names</c> và dạng camelCase — D-553) ⇒ giá trị thành <c>"***"</c>, giữ khoá.
/// Thân JSON (bắt đầu bằng <c>{</c>/<c>[</c>, parse được) ⇒ <b>duyệt cây</b>: khoá khớp trọn tên ⇒ CẢ giá trị (mọi kiểu: chuỗi/số/object/mảng/bool) thành <c>"***"</c>;
/// chuỗi còn lại qua Email → SĐT → chuỗi số dài; ghi lại bằng <c>ToJsonString()</c> (D-552 A1). Không parse được ⇒ đường regex bên dưới.</item>
/// <item><b>Email</b> ở bất kỳ đâu ⇒ <c>***</c>.</item>
/// <item><b>SĐT Việt Nam</b> ở bất kỳ đâu: <c>0</c>/<c>84</c>/<c>+84</c> + 9–10 chữ số (cho phép dấu cách/chấm/gạch giữa), đứng riêng (không dính chữ số khác) ⇒ <c>***</c> + 3 số cuối.</item>
/// <item><b>Chuỗi 12–19 chữ số</b> (số thẻ/tài khoản dài, cho phép cách/gạch) ⇒ <c>***</c> + 4 số cuối (khuôn PaymentHub).</item>
/// </list>
/// 📌 Giảm thiểu, KHÔNG bảo đảm: tên/địa chỉ viết tự do ngoài khoá đã biết không bị nhận ra; không coi chuỗi đã che là "an toàn để in" (XC-005 BR-005).
/// Payload thật của GHN/GHTK chưa xác minh (Q1) ⇒ tập khoá có thể phải mở rộng khi có tài liệu hãng (additive).
/// </summary>
public static class ShipmentWebhookPayloadMasker
{
    /// <summary>Chuỗi thay thế.</summary>
    public const string Mask = "***";

    private const string KhoaNhayCam =
        "password|passwd|secret|client_secret|token|api_token|access_token|refresh_token|authorization|otp|pin|card_?number|cvv|cvc|hash|signature"
        + "|account_?number|account_?no|bank_?account|stk"
        + "|[a-z_]*(?:phone|mobile|tel|email|address)[a-z_]*"
        + "|names?|full_?names?|(?:to|from|receiver|recipient|customer|sender|buyer|contact|shipper)_?names?";

    // Khoá nhạy cảm khớp TRỌN tên (duyệt cây JSON), không phân biệt hoa/thường.
    private static readonly Regex KhoaNhayCamTronTen = new(
        "^(?:" + KhoaNhayCam + ")$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly JsonSerializerOptions GhiJson = new()
    {
        // Giữ ký tự Unicode đọc được (dữ liệu điều tra); vẫn là JSON hợp lệ.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    // JSON: "khoá" : "giá trị có escape" | số. Khoá phải khớp TRỌN tên (neo bằng dấu nháy).
    private static readonly Regex JsonField = new(
        "(?i)(\"(?:" + KhoaNhayCam + ")\"\\s*:\\s*)(?:\"(?:[^\"\\\\]|\\\\.)*\"|-?\\d[\\d.eE+-]*)",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    // Form-urlencoded: khoá=giá trị (tới & hoặc hết chuỗi), khoá đứng đầu chuỗi hoặc sau ?/&.
    private static readonly Regex FormField = new(
        "(?i)((?:^|[?&])(?:" + KhoaNhayCam + ")=)[^&\\s]*",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    // NonBacktracking: mẫu mở đầu bằng lớp ký tự lặp không giới hạn ⇒ engine quay lui sẽ bậc hai trên một chuỗi chữ-số dài không có '@' (vd blob base64 64 KB).
    private static readonly Regex Email = new(
        @"[A-Za-z0-9._%+-]+@[A-Za-z0-9-]+(?:\.[A-Za-z0-9-]+)*\.[A-Za-z]{2,}",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    // SĐT VN: tiền tố 0 | 84 | +84, rồi 9–10 chữ số (có thể xen . - cách); không dính chữ số/+ phía trước, không dính chữ số phía sau.
    private static readonly Regex VnPhone = new(
        @"(?<![\d+])(?:\+84|84|0)(?:[ .-]?\d){9,10}(?!\d)",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    // 12–19 chữ số, BẮT ĐẦU và KẾT THÚC bằng chữ số (bài học PaymentTransaction.cs:327-330).
    private static readonly Regex LongDigitRun = new(
        @"\d(?:[ -]?\d){11,18}",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>Che thân webhook. <c>null</c>/rỗng ⇒ trả nguyên. Không ném với chuỗi bất kỳ.</summary>
    public static string? Apply(string? rawBody)
    {
        if (string.IsNullOrEmpty(rawBody))
            return rawBody;

        var trimmed = rawBody.AsSpan().TrimStart();
        if (trimmed.Length > 0 && (trimmed[0] == '{' || trimmed[0] == '['))
        {
            var cay = CheQuaCayJson(rawBody);
            if (cay is not null)
                return cay;
        }

        var masked = JsonField.Replace(rawBody, "$1\"" + Mask + "\"");
        masked = FormField.Replace(masked, "$1" + Mask);
        return CheChuoi(masked);
    }

    // Email → SĐT VN → 12–19 chữ số (thứ tự cố định).
    private static string CheChuoi(string value)
    {
        var masked = Email.Replace(value, Mask);
        masked = VnPhone.Replace(masked, m => Mask + ChuSoCuoi(m.Value, 3));
        return LongDigitRun.Replace(masked, m => Mask + ChuSoCuoi(m.Value, 4));
    }

    /// <summary>
    /// Duyệt cây JSON; <c>null</c> khi không parse/duyệt/ghi lại được (gọi lại đường regex). Không ném.
    /// <c>JsonNode.Parse</c> dựng <c>JsonObject</c> LƯỜI: khoá trùng chỉ nổ <see cref="ArgumentException"/> khi duyệt/ghi lần đầu (E1),
    /// nên duyệt (<c>CheNut</c>) và ghi (<c>ToJsonString</c>) phải nằm TRONG cùng <c>try</c> với parse.
    /// </summary>
    private static string? CheQuaCayJson(string rawBody)
    {
        try
        {
            var goc = JsonNode.Parse(rawBody);
            if (goc is null)
                return null;

            CheNut(goc);
            return goc.ToJsonString(GhiJson);
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException or InvalidOperationException)
        {
            return null;
        }
    }

    private static void CheNut(JsonNode nut)
    {
        switch (nut)
        {
            case JsonObject obj:
                foreach (var khoa in obj.Select(p => p.Key).ToList())
                {
                    if (KhoaNhayCamTronTen.IsMatch(khoa))
                    {
                        obj[khoa] = JsonValue.Create(Mask);
                        continue;
                    }

                    var con = obj[khoa];
                    var thay = CheNutCon(con);
                    if (thay is not null)
                        obj[khoa] = thay;
                }

                break;
            case JsonArray arr:
                for (var i = 0; i < arr.Count; i++)
                {
                    var thay = CheNutCon(arr[i]);
                    if (thay is not null)
                        arr[i] = thay;
                }

                break;
        }
    }

    // Trả nút thay thế khi con là chuỗi cần đổi; container được che tại chỗ (trả null).
    private static JsonNode? CheNutCon(JsonNode? con)
    {
        switch (con)
        {
            case JsonObject or JsonArray:
                CheNut(con);
                return null;
            case JsonValue v when v.TryGetValue<string>(out var chuoi):
                var da = CheChuoi(chuoi);
                return string.Equals(da, chuoi, StringComparison.Ordinal) ? null : JsonValue.Create(da);
            default:
                return null;
        }
    }

    private static string ChuSoCuoi(string value, int n)
    {
        var digits = new char[n];
        var k = n;
        for (var i = value.Length - 1; i >= 0 && k > 0; i--)
        {
            if (char.IsAsciiDigit(value[i]))
                digits[--k] = value[i];
        }

        return new string(digits, k, n - k);
    }
}
