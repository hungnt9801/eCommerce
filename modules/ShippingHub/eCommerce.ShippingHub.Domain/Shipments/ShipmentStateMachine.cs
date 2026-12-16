using Volo.Abp;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// Bảng cạnh MỘT nguồn của giai đoạn TẠO vận đơn (<c>SHP-001</c> §3.1/§3.2) — chỉ các cạnh <c>SHP-001</c> ghi được; chuyển sai ⇒ NÉM <c>0105</c>
/// (<c>InvalidStatusTransition</c>), KHÔNG nuốt, KHÔNG trả <c>false</c> im lặng (B4/D6).
/// <list type="bullet">
/// <item><c>Draft → Submitting</c> · <c>SubmitFailed → Submitting</c> (job, dưới trần) · <c>Submitting → Created</c> · <c>Submitting → SubmitFailed</c></item>
/// <item><c>Draft → Cancelled</c> · <c>Created → Cancelled</c> — <b>KHÔNG</b> có cạnh <c>Submitting → Cancelled</c>; <c>Cancelled</c> là hấp thụ (§3.2 #7).</item>
/// </list>
/// 🚧 Cạnh từ <c>Created</c> trở đi của <c>SHP-002</c> (<c>PickedUp</c>, <c>InTransit</c>, …; lỗi <c>0205</c>/<c>0206</c>) KHÔNG thuộc WP-20: bảng này cố ý không chứa ⇒ <c>0105</c>.
/// <c>WP-21</c> mở rộng bảng (đổi MỘT chỗ này) khi dựng <c>SHP-002</c>.
/// </summary>
public static class ShipmentStateMachine
{
    private static readonly (ShipmentStatus From, ShipmentStatus To)[] Edges =
    [
        (ShipmentStatus.Draft, ShipmentStatus.Submitting),
        (ShipmentStatus.SubmitFailed, ShipmentStatus.Submitting),
        (ShipmentStatus.Submitting, ShipmentStatus.Created),
        (ShipmentStatus.Submitting, ShipmentStatus.SubmitFailed),
        (ShipmentStatus.Draft, ShipmentStatus.Cancelled),
        (ShipmentStatus.Created, ShipmentStatus.Cancelled),
    ];

    /// <summary>Các cạnh hợp lệ (bản sao chỉ đọc — test bảng-chuyển dùng để liệt kê đủ 13 × 13 cặp).</summary>
    public static IReadOnlyList<(ShipmentStatus From, ShipmentStatus To)> AllowedEdges => Edges;

    /// <summary>Cạnh có trong bảng không (thuần, KHÔNG ném) — dùng để lọc/hiển thị; chuyển thật phải đi qua <see cref="EnsureAllowed"/>.</summary>
    public static bool IsAllowed(ShipmentStatus from, ShipmentStatus to)
    {
        foreach (var (f, t) in Edges)
        {
            if (f == from && t == to)
                return true;
        }

        return false;
    }

    /// <summary>NÉM <c>eCommerce:Shipping:0105</c> (kèm <c>from</c>/<c>to</c>) khi cạnh không hợp lệ.</summary>
    public static void EnsureAllowed(ShipmentStatus from, ShipmentStatus to)
    {
        if (!IsAllowed(from, to))
        {
            throw new BusinessException(ShippingHubErrorCodes.InvalidStatusTransition)
                .WithData("from", from.ToString())
                .WithData("to", to.ToString());
        }
    }
}
