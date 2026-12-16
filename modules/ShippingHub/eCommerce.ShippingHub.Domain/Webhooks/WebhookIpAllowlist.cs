using System.Net;
using System.Net.Sockets;

namespace eCommerce.ShippingHub.Webhooks;

/// <summary>
/// Allowlist IP của webhook (Setting <c>ShippingHub.WebhookIpAllowlist.{providerCode}</c>): chuỗi phân cách dấu phẩy/chấm phẩy/khoảng trắng, mỗi phần tử là IP đơn hoặc CIDR (IPv4/IPv6).
/// Hàm thuần, KHÔNG ném. RỖNG/chỉ khoảng trắng ⇒ "chưa cấu hình" (fail-closed, <c>0207</c>); phần tử sai cú pháp bị BỎ QUA (không bao giờ khớp ⇒ từ chối, không mở rộng).
/// IPv4-mapped IPv6 (<c>::ffff:a.b.c.d</c>) được quy về IPv4 để khớp CIDR IPv4.
/// </summary>
public static class WebhookIpAllowlist
{
    private static readonly char[] Separators = [',', ';', ' ', '\t', '\r', '\n'];

    /// <summary>Có ít nhất một phần tử (đã cấu hình)? Rỗng ⇒ <c>false</c> ⇒ <c>0207</c>.</summary>
    public static bool IsConfigured(string? allowlist)
        => !string.IsNullOrWhiteSpace(allowlist) && allowlist.Split(Separators, StringSplitOptions.RemoveEmptyEntries).Length > 0;

    /// <summary><paramref name="sourceIp"/> ∈ allowlist? IP không đọc được ⇒ <c>false</c>.</summary>
    public static bool Contains(string? allowlist, string? sourceIp)
    {
        if (!IsConfigured(allowlist) || !TryParseAddress(sourceIp, out var ip))
            return false;

        var ipBytes = ip.GetAddressBytes();
        foreach (var raw in allowlist!.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
        {
            var slash = raw.IndexOf('/', StringComparison.Ordinal);
            var addressPart = slash < 0 ? raw : raw[..slash];
            if (!TryParseAddress(addressPart, out var net))
                continue;

            var netBytes = net.GetAddressBytes();
            var prefix = netBytes.Length * 8;
            if (slash >= 0
                && !(int.TryParse(raw.AsSpan(slash + 1), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out prefix)
                     && prefix >= 0 && prefix <= netBytes.Length * 8))
            {
                continue;
            }

            if (InNetwork(ipBytes, netBytes, prefix))
                return true;
        }

        return false;
    }

    private static bool TryParseAddress(string? text, out IPAddress address)
    {
        address = IPAddress.None;
        if (string.IsNullOrWhiteSpace(text) || !IPAddress.TryParse(text.Trim(), out var parsed))
            return false;

        address = parsed.AddressFamily == AddressFamily.InterNetworkV6 && parsed.IsIPv4MappedToIPv6 ? parsed.MapToIPv4() : parsed;
        return true;
    }

    private static bool InNetwork(byte[] ip, byte[] net, int prefix)
    {
        if (ip.Length != net.Length)
            return false;

        var full = prefix / 8;
        for (var i = 0; i < full; i++)
        {
            if (ip[i] != net[i])
                return false;
        }

        var rest = prefix % 8;
        if (rest == 0)
            return true;

        var mask = (byte)(0xFF << (8 - rest));
        return (ip[full] & mask) == (net[full] & mask);
    }
}
