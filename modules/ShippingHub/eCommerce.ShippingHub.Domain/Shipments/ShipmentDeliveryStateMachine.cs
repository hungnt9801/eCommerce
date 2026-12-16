using Volo.Abp;

namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// Máy trạng thái <b>GIAO VẬN</b> (<c>SHP-002</c> §3.1/§3.2, <c>SHP-002-arch</c> §2.2/§5.6) — khác <see cref="ShipmentStateMachine"/> (giai đoạn TẠO, <c>0105</c>, không đổi).
/// <b>MỘT nguồn</b>: danh sách cạnh trực tiếp #1–#10 bên dưới; bảng đến-được của #16 (<c>D-119</c>) <b>sinh</b> từ danh sách này lúc nạp kiểu
/// (BFS), không viết tay nơi thứ hai. "Tiến" = đến được trên đồ thị — <b>cấm</b> so số enum (<c>DeliveryFailed = 4</c>, <c>Redelivery = 5</c> quay về <c>OutForDelivery = 3</c>).
/// Chuyển sai ⇒ NÉM <c>eCommerce:Shipping:0205</c> (<see cref="ShippingHubErrorCodes.DeliveryStatusTransitionInvalid"/>) — không trả <c>false</c> im lặng (BR-003).
///
/// Luật nguồn (SRS §3.2 cột "Ai được phép"):
/// <list type="bullet">
/// <item>Nguồn hãng (<see cref="ShipmentStatusSource.Webhook"/>, <see cref="ShipmentStatusSource.Reconciliation"/>, <see cref="ShipmentStatusSource.Pull"/>): cạnh trực tiếp #1–#10
/// (gồm #2 <c>Created → Cancelled</c> do hãng báo — <c>D-541</c> #3, S15) <b>hoặc</b> #16 (đến được, không cạnh trực tiếp, <c>T ≠ Cancelled</c>).
/// Guard riêng của <c>T</c> (BR-004 cho <c>Delivered</c>/<c>Returned</c>, <c>Reason</c> cho <c>DeliveryFailed</c>) do <see cref="Shipment.ApplyProviderEvent"/> kiểm.</item>
/// <item><see cref="ShipmentStatusSource.Manual"/>: <b>chỉ</b> cạnh trực tiếp #1, #3, #4, #5, #7, #8, #9 (không #16, không #2/#6/#10 — đích
/// <c>Delivered</c>/<c>Returned</c>/<c>Cancelled</c> bị <c>0206</c> trước đó ở <see cref="Shipment.OverrideStatus"/>, <c>D-541</c> #3).</item>
/// <item><see cref="ShipmentStatusSource.Command"/>: không thuộc máy này (lệnh của ta đi <see cref="ShipmentStateMachine"/>) ⇒ <see cref="ArgumentException"/>.</item>
/// </list>
/// </summary>
public static class ShipmentDeliveryStateMachine
{
    /// <summary>Cạnh trực tiếp #1–#10 (SRS §3.1) — nguồn DUY NHẤT của đồ thị.</summary>
    private static readonly (ShipmentStatus From, ShipmentStatus To)[] Edges =
    [
        (ShipmentStatus.Created, ShipmentStatus.PickedUp),              // #1
        (ShipmentStatus.Created, ShipmentStatus.Cancelled),             // #2 — hãng báo huỷ (webhook/đối soát); sửa tay ⇒ 0206
        (ShipmentStatus.PickedUp, ShipmentStatus.InTransit),            // #3
        (ShipmentStatus.PickedUp, ShipmentStatus.DeliveryFailed),       // #4
        (ShipmentStatus.InTransit, ShipmentStatus.DeliveryFailed),      // #4
        (ShipmentStatus.OutForDelivery, ShipmentStatus.DeliveryFailed), // #4
        (ShipmentStatus.InTransit, ShipmentStatus.OutForDelivery),      // #5
        (ShipmentStatus.OutForDelivery, ShipmentStatus.Delivered),      // #6 — chỉ đối soát xác nhận (BR-004)
        (ShipmentStatus.DeliveryFailed, ShipmentStatus.Redelivery),     // #7
        (ShipmentStatus.Redelivery, ShipmentStatus.OutForDelivery),     // #8
        (ShipmentStatus.Redelivery, ShipmentStatus.Returning),          // #9
        (ShipmentStatus.DeliveryFailed, ShipmentStatus.Returning),      // #9
        (ShipmentStatus.Returning, ShipmentStatus.Returned),            // #10 — chỉ đối soát xác nhận (BR-004)
    ];

    private static readonly HashSet<ShipmentStatus> Absorbing =
        [ShipmentStatus.Delivered, ShipmentStatus.Returned, ShipmentStatus.Cancelled];

    /// <summary>Trạng thái máy giao vận được phép <b>rời</b> (SRS §3.2: <c>Created</c>…<c>Returning</c>). <c>Draft</c>/<c>Submitting</c>/<c>SubmitFailed</c> (SHP-001) không thuộc.</summary>
    private static readonly HashSet<ShipmentStatus> Active =
    [
        ShipmentStatus.Created, ShipmentStatus.PickedUp, ShipmentStatus.InTransit, ShipmentStatus.OutForDelivery,
        ShipmentStatus.DeliveryFailed, ShipmentStatus.Redelivery, ShipmentStatus.Returning,
    ];

    /// <summary>
    /// Tập <c>Active</c> (<c>Created</c>…<c>Returning</c>) dạng CHỈ ĐỌC — <b>nguồn duy nhất</b> cho truy vấn chọn vận đơn của job đối soát (<c>ShipmentReconcileJob</c>) và vị từ <see cref="IsReconcileEligible"/>
    /// (<c>SHP-002-arch</c> §5.3 bước 1b: "không gõ danh sách trạng thái lần hai"). Bất biến (<c>FrozenSet</c>) — bên gọi không sửa được; đưa vào EF dùng <c>.ToArray()</c> trước khi <c>Contains</c>.
    /// </summary>
    public static IReadOnlySet<ShipmentStatus> ActiveStatuses { get; } = System.Collections.Frozen.FrozenSet.ToFrozenSet(Active);

    /// <summary>Đích sửa tay không bao giờ được (<c>0206</c>, kiểm đầu tiên — <c>D-541</c> #3).</summary>
    private static readonly HashSet<ShipmentStatus> ManualForbiddenTargets =
        [ShipmentStatus.Delivered, ShipmentStatus.Returned, ShipmentStatus.Cancelled];

    /// <summary>Bảng #16 sinh từ <see cref="Edges"/>: <c>S → {T đến được qua ≥ 2 bước, T ≠ S, không cạnh trực tiếp, T ≠ Cancelled}</c>.</summary>
    private static readonly IReadOnlyDictionary<ShipmentStatus, IReadOnlyList<ShipmentStatus>> MultiStep = BuildMultiStep();

    /// <summary>Danh sách cạnh trực tiếp (bản sao chỉ đọc — test bảng mọi cặp TC-36 dùng để đối chiếu với bảng SRS viết tay).</summary>
    public static IReadOnlyList<(ShipmentStatus From, ShipmentStatus To)> DirectEdges => Edges;

    /// <summary>Trạng thái hấp thụ: <c>Delivered</c>, <c>Returned</c>, <c>Cancelled</c> (#11–#13).</summary>
    public static bool IsAbsorbing(ShipmentStatus status) => Absorbing.Contains(status);

    /// <summary><c>Created</c>…<c>Returning</c> — trạng thái máy giao vận nhận sự kiện hãng/sửa tay.</summary>
    public static bool IsActive(ShipmentStatus status) => Active.Contains(status);

    /// <summary>
    /// <b>Vị từ "đủ điều kiện đối soát"</b> (MỘT chỗ, <c>SHP-002-arch</c> §5.3 bước 1b, S25): <c>IsActive(status) ∧ providerTrackingCode khác rỗng</c> — job B3 (chọn vận đơn), <c>ShipmentReconciler</c> và đường tay
    /// <c>TriggerReconcileAsync</c> dùng CHUNG. <c>Draft</c>/<c>Submitting</c>/<c>SubmitFailed</c> (chưa có mã hãng) hoặc hấp thụ ⇒ <c>false</c> (⇒ <c>NotEligible</c> ở đường tay). Hàm thuần, KHÔNG ném.
    /// </summary>
    public static bool IsReconcileEligible(ShipmentStatus status, string? providerTrackingCode)
        => IsActive(status) && !string.IsNullOrWhiteSpace(providerTrackingCode);

    /// <summary>Cạnh trực tiếp #1–#10 có trong danh sách không (thuần, KHÔNG ném).</summary>
    public static bool IsDirectEdge(ShipmentStatus from, ShipmentStatus to)
    {
        foreach (var (f, t) in Edges)
        {
            if (f == from && t == to)
                return true;
        }

        return false;
    }

    /// <summary>Đích hợp lệ theo #16 từ <paramref name="from"/> (bảng sinh; rỗng nếu không có). Không gồm cạnh trực tiếp.</summary>
    public static IReadOnlyList<ShipmentStatus> MultiStepTargets(ShipmentStatus from)
        => MultiStep.TryGetValue(from, out var list) ? list : [];

    /// <summary>
    /// Chuyển <paramref name="from"/> → <paramref name="to"/> có hợp lệ <b>theo đồ thị + nguồn</b> không (thuần, KHÔNG ném). Không xét #14 (thời điểm),
    /// BR-004 (<c>Delivered</c>/<c>Returned</c> chỉ đối soát mới đổi <c>Status</c>) và guard <c>Reason</c> của <c>DeliveryFailed</c> — các guard đó ở <see cref="Shipment"/>.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="source"/> = <see cref="ShipmentStatusSource.Command"/> hoặc giá trị enum lạ.</exception>
    public static bool IsAllowed(ShipmentStatus from, ShipmentStatus to, ShipmentStatusSource source)
        => Classify(from, to, source) is not null;

    /// <summary>
    /// NÉM <c>0205</c> (kèm <c>from</c>/<c>to</c>/<c>source</c>/<c>reason</c>) khi chuyển không hợp lệ theo đồ thị + nguồn; hợp lệ ⇒ trả <c>true</c> nếu là #16 (bỏ bước).
    /// 📌 Sửa tay: đích <c>Delivered</c>/<c>Returned</c>/<c>Cancelled</c> phải bị chặn <c>0206</c> và nguồn hấp thụ <c>0208</c> TRƯỚC khi gọi hàm này (<see cref="Shipment.OverrideStatus"/>).
    /// </summary>
    /// <returns><c>true</c> = chuyển nhiều bước #16 (<c>shipping_status_skipped_total</c>); <c>false</c> = cạnh trực tiếp.</returns>
    /// <exception cref="BusinessException"><c>eCommerce:Shipping:0205</c>.</exception>
    /// <exception cref="ArgumentException"><paramref name="source"/> = <see cref="ShipmentStatusSource.Command"/> hoặc giá trị enum lạ.</exception>
    public static bool EnsureAllowed(ShipmentStatus from, ShipmentStatus to, ShipmentStatusSource source)
    {
        var kind = Classify(from, to, source);
        if (kind is null)
        {
            throw new BusinessException(ShippingHubErrorCodes.DeliveryStatusTransitionInvalid)
                .WithData("from", from.ToString())
                .WithData("to", to.ToString())
                .WithData("source", source.ToString())
                .WithData("reason", Absorbing.Contains(from) ? "Absorbing" : !Active.Contains(from) ? "NotDeliveryStatus" : "Unreachable");
        }

        return kind.Value;
    }

    /// <summary><c>null</c> = không hợp lệ; <c>false</c> = cạnh trực tiếp; <c>true</c> = #16.</summary>
    private static bool? Classify(ShipmentStatus from, ShipmentStatus to, ShipmentStatusSource source)
    {
        ShippingHubGuard.DefinedEnum(source, nameof(source));
        if (source == ShipmentStatusSource.Command)
            throw new ArgumentException("Command (lệnh của ta) không đi máy trạng thái giao vận — dùng ShipmentStateMachine.", nameof(source));

        if (!Active.Contains(from) || from == to)
            return null;

        if (source == ShipmentStatusSource.Manual)
            return IsDirectEdge(from, to) && !ManualForbiddenTargets.Contains(to) ? false : null;

        if (IsDirectEdge(from, to))
            return false;

        return MultiStepTargets(from).Contains(to) ? true : null;
    }

    private static IReadOnlyDictionary<ShipmentStatus, IReadOnlyList<ShipmentStatus>> BuildMultiStep()
    {
        var result = new Dictionary<ShipmentStatus, IReadOnlyList<ShipmentStatus>>();
        foreach (var start in Active)
        {
            var seen = new HashSet<ShipmentStatus>();
            var queue = new Queue<ShipmentStatus>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var cur = queue.Dequeue();
                foreach (var (f, t) in Edges)
                {
                    if (f == cur && seen.Add(t))
                        queue.Enqueue(t);
                }
            }

            // Cancelled KHÔNG nhảy tới được (chỉ cạnh trực tiếp #2); T ≠ S (chu trình giao lại); bỏ cạnh trực tiếp (đã là #1–#10).
            var targets = seen
                .Where(t => t != start && t != ShipmentStatus.Cancelled && !IsDirectEdge(start, t))
                .OrderBy(t => (int)t)
                .ToArray();
            result[start] = targets;
        }

        return result;
    }
}
