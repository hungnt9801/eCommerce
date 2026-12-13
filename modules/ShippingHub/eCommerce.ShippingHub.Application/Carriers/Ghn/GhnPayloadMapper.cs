using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace eCommerce.ShippingHub.Carriers.Ghn;

/// <summary>Phong bì phản hồi GHN đã đọc: <c>Code</c>/<c>Message</c> (nếu có) + nút <c>data</c> (nếu có). Chỉ giữ giá trị đã trích — không giữ thân thô.</summary>
public sealed record GhnEnvelope(int? Code, string? Message, JsonElement? Data);

/// <summary>
/// 🔶 <b>NƠI DUY NHẤT</b> chứa mọi tên trường payload / header của GHN (<c>SHP-001-arch</c> §3.4; BR-011): ánh xạ <c>Carrier*Request</c> trung tính → JSON GHN và đọc phản hồi GHN → giá trị trung tính.
/// Path của API KHÔNG ở đây — nằm ở cấu hình (<c>FeePath</c>/<c>CreatePath</c>/<c>CancelPath</c>).
///
/// 🚨 <b>GIẢ ĐỊNH CẦN KIỂM (R3-2)</b>: KHÔNG có sandbox/tài liệu GHN đã xác minh ở thời điểm viết (Q2). MỌI tên trường, tên header, giá trị hằng, dạng phong bì phản hồi
/// (<c>code</c>/<c>message</c>/<c>data</c>), cách nhận biết "mã đơn đã tồn tại" và tiền tệ dưới đây là GIẢ ĐỊNH theo hiểu biết chung về API GHN — phải đối chiếu với
/// <c>llms.txt</c>/sandbox của GHN trước khi bật <c>EnableLiveCalls</c> ở môi trường thật (điểm chặn release, R1). Sai ánh xạ chỉ lộ khi có R3-2 ⇒ đường thật mặc định TẮT.
/// Test dùng fixture JSON TỰ VIẾT, không phải mẫu phản hồi thật.
/// </summary>
public static class GhnPayloadMapper
{
    // ── Header (giả định cần kiểm — R3-2) ──
    public const string TokenHeader = "Token";
    public const string ShopIdHeader = "ShopId";

    /// <summary>Giả định cần kiểm (R3-2): GHN tính tiền bằng VND — hãng không trả mã tiền tệ.</summary>
    public const string Currency = "VND";

    /// <summary>Giả định cần kiểm (R3-2): <c>payment_type_id</c> = 2 (người nhận trả cước) — giá trị chưa chốt với nghiệp vụ.</summary>
    private const int PaymentTypeReceiverPays = 2;

    /// <summary>Giả định cần kiểm (R3-2): <c>required_note</c> của GHN.</summary>
    private const string RequiredNote = "KHONGCHOXEMHANG";

    // ───────────────────────── Dựng payload ─────────────────────────

    /// <summary>Giả định cần kiểm (R3-2): tên trường <c>from_district_id</c>, <c>to_district_id</c>, <c>to_ward_code</c>, <c>service_id</c>, <c>weight</c>, <c>insurance_value</c>.</summary>
    public static string BuildFeeBody(CarrierFeeRequest r, ShippingHubProviderOptions o)
    {
        ArgumentNullException.ThrowIfNull(r);
        var j = new JsonObject
        {
            ["weight"] = r.TotalWeightGrams,
        };
        PutCode(j, "from_district_id", r.FromDistrictCode);
        PutCode(j, "from_ward_code", r.FromWardCode);
        PutCode(j, "to_district_id", r.ToDistrictCode);
        PutCode(j, "to_ward_code", r.ToWardCode);
        PutCode(j, "service_id", r.ProviderServiceId ?? Blank(o.DefaultServiceId));
        if (r.CodAmountMinorUnits is { } cod)
            j["insurance_value"] = cod;
        return j.ToJsonString();
    }

    /// <summary>Giả định cần kiểm (R3-2): <c>client_order_code</c>, <c>to_*</c>, <c>from_*</c>, <c>cod_amount</c>, <c>weight</c>, <c>service_id</c>, <c>payment_type_id</c>, <c>required_note</c>, <c>note</c>, <c>items[]</c>.</summary>
    public static string BuildCreateBody(CarrierCreateShipmentRequest r, ShippingHubProviderOptions o)
    {
        ArgumentNullException.ThrowIfNull(r);
        var items = new JsonArray();
        foreach (var i in r.Items)
            items.Add(new JsonObject { ["name"] = i.Sku, ["quantity"] = (int)Math.Ceiling(i.Quantity), ["weight"] = i.WeightGrams });

        var j = new JsonObject
        {
            ["client_order_code"] = r.ClientOrderCode,
            ["to_name"] = r.ToAddress.RecipientName,
            ["to_phone"] = r.ToAddress.RecipientPhone,
            ["to_address"] = r.ToAddress.AddressLine,
            ["from_name"] = r.FromAddress.RecipientName,
            ["from_phone"] = r.FromAddress.RecipientPhone,
            ["from_address"] = r.FromAddress.AddressLine,
            ["cod_amount"] = r.CodAmountMinorUnits,
            ["weight"] = r.TotalWeightGrams,
            ["payment_type_id"] = PaymentTypeReceiverPays,
            ["required_note"] = RequiredNote,
            ["items"] = items,
        };
        PutCode(j, "to_district_id", r.ToAddress.DistrictCode);
        PutCode(j, "to_ward_code", r.ToAddress.WardCode);
        PutCode(j, "from_district_id", r.FromAddress.DistrictCode);
        PutCode(j, "from_ward_code", r.FromAddress.WardCode);
        PutCode(j, "service_id", r.ProviderServiceId ?? Blank(o.DefaultServiceId));
        if (!string.IsNullOrWhiteSpace(r.Note))
            j["note"] = r.Note;
        return j.ToJsonString();
    }

    /// <summary>Giả định cần kiểm (R3-2): huỷ theo mảng <c>order_codes</c>.</summary>
    public static string BuildCancelBody(CarrierCancelRequest r)
    {
        ArgumentNullException.ThrowIfNull(r);
        return new JsonObject { ["order_codes"] = new JsonArray(r.ProviderTrackingCode) }.ToJsonString();
    }

    // ───────────────────────── Đọc phản hồi ─────────────────────────

    /// <summary>Đọc phong bì <c>{ "code": 200, "message": "...", "data": {...} }</c> (giả định — R3-2). Không phải JSON object / rỗng ⇒ <c>null</c> ("không đọc được").</summary>
    public static GhnEnvelope? ParseEnvelope(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return null;
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return null;

            int? code = root.TryGetProperty("code", out var c) && c.ValueKind == JsonValueKind.Number && c.TryGetInt32(out var ci) ? ci : null;
            string? message = root.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String ? m.GetString() : null;
            JsonElement? data = root.TryGetProperty("data", out var d) && d.ValueKind == JsonValueKind.Object ? d.Clone() : null;
            return new GhnEnvelope(code, message, data);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Giả định cần kiểm (R3-2): phí tính ở <c>data.total</c>.</summary>
    public static decimal? ReadFee(GhnEnvelope e) => ReadDecimal(e.Data, "total");

    /// <summary>Giả định cần kiểm (R3-2): mã vận đơn ở <c>data.order_code</c>.</summary>
    public static string? ReadOrderCode(GhnEnvelope e) => ReadString(e.Data, "order_code");

    /// <summary>Giả định cần kiểm (R3-2): phí thực ở <c>data.total_fee</c>.</summary>
    public static decimal? ReadTotalFee(GhnEnvelope e) => ReadDecimal(e.Data, "total_fee");

    /// <summary>Giả định cần kiểm (R3-2): SLA ở <c>data.expected_delivery_time</c> (ISO-8601; không đọc được ⇒ <c>null</c>).</summary>
    public static DateTime? ReadSlaUtc(GhnEnvelope e)
        => DateTime.TryParse(ReadString(e.Data, "expected_delivery_time"), CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var t) ? t : null;

    /// <summary>
    /// Giả định cần kiểm (R3-2): GHN báo trùng <c>client_order_code</c> bằng lỗi 4xx có <c>message</c> nhắc <c>client_order_code</c> + (<c>exist</c>|<c>duplicate</c>|<c>tồn tại</c>).
    /// Chưa có xác minh hãng có chống trùng không (Q3) ⇒ nhận sai/ sót đều an toàn: không nhận ra ⇒ <c>Business</c> + <c>0103</c> (không tạo lại mù).
    /// </summary>
    public static bool IsAlreadyExisted(GhnEnvelope? e)
    {
        var m = e?.Message;
        return !string.IsNullOrEmpty(m)
               && m.Contains("client_order_code", StringComparison.OrdinalIgnoreCase)
               && (m.Contains("exist", StringComparison.OrdinalIgnoreCase)
                   || m.Contains("duplicate", StringComparison.OrdinalIgnoreCase)
                   || m.Contains("tồn tại", StringComparison.OrdinalIgnoreCase));
    }

    // ───────────────────────── helper ─────────────────────────

    private static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s;

    /// <summary>Mã hãng dạng số ⇒ số; ngược lại ⇒ chuỗi (giả định cần kiểm — R3-2). Rỗng/null ⇒ không gửi trường.</summary>
    private static void PutCode(JsonObject j, string name, string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return;
        j[name] = long.TryParse(code, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? JsonValue.Create(n) : JsonValue.Create(code);
    }

    private static string? ReadString(JsonElement? data, string name)
        => data is { } d && d.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null;

    private static decimal? ReadDecimal(JsonElement? data, string name)
        => data is { } d && d.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.Number && p.TryGetDecimal(out var v) ? v : null;
}
