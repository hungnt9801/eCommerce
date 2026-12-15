namespace eCommerce.ShippingHub.Shipments;

/// <summary>
/// <b>CHỖ DUY NHẤT</b> của <c>D-511</c> (<c>SHP-001-arch</c> §5.5) — vị từ "chắc chắn hãng chưa tạo vận đơn" + vị từ chọn của job thử lại +
/// vế "<c>SubmitFailed</c> là hấp thụ" của guard §3.2 #1. 🚨 CẤM viết lại các điều kiện này ở app service/job/SQL (SQL chỉ lọc thô);
/// test kiến trúc: <c>ShipmentAttemptResult.Rejected</c> ngoài <c>ShipmentAttempts.cs</c>/<c>ShipmentFailureMapper.cs</c> trong <c>modules/ShippingHub/**</c> = 0.
/// <para>
/// Code theo <b>(a′)</b> (<c>shp-001</c> v0.5.24+ §3.2 #5/#1, BR-SHP-001-028 — <c>D-511</c> ĐÃ CHỐT bởi người ở <c>D-555</c> ①): vị từ job
/// (<see cref="JobDuocNhat"/>) loại vận đơn toàn <c>Rejected</c>; guard (<see cref="SubmitFailedLaHapThu"/>) cho <c>Generation + 1</c> bất kể trần
/// khi toàn <c>Rejected</c>. KHÔNG viết lại các điều kiện này ở chỗ khác.
/// </para>
/// </summary>
public static class ShipmentAttempts
{
    /// <summary>
    /// <c>D-511</c> hàm (1) — GIỐNG NHAU ở (b) và (a′): có ≥ 1 attempt <b>và mọi</b> attempt <c>Result = Rejected</c>.
    /// Rỗng ⇒ <c>false</c>; <c>[Rejected]</c> ⇒ <c>true</c>; <c>[TransientFailure, Rejected]</c> ⇒ <c>false</c>.
    /// </summary>
    public static bool ChacChanHangChuaTao(IReadOnlyCollection<ShipmentAttemptResult> attempts)
    {
        ArgumentNullException.ThrowIfNull(attempts);
        if (attempts.Count == 0)
            return false;

        foreach (var result in attempts)
        {
            if (result != ShipmentAttemptResult.Rejected)
                return false;
        }

        return true;
    }

    /// <summary>
    /// Vị từ chọn của job (§3.2 #5). <b>(a′)</b>: <c>Status == SubmitFailed &amp;&amp; SubmitAttemptCount &lt; max &amp;&amp; !ChacChanHangChuaTao(attempts)</c>
    /// (<c>D-511</c>/<c>D-555</c> ①). <c>Draft</c> KHÔNG được job nhặt (Q15 <c>D-114</c>).
    /// </summary>
    public static bool JobDuocNhat(
        ShipmentStatus status,
        int submitAttemptCount,
        int maxAttempts,
        IReadOnlyCollection<ShipmentAttemptResult> attempts)
    {
        ArgumentNullException.ThrowIfNull(attempts);
        return status == ShipmentStatus.SubmitFailed
            && submitAttemptCount < maxAttempts
            && !ChacChanHangChuaTao(attempts);
    }

    /// <summary>
    /// Vế "<c>SubmitFailed</c> là hấp thụ" của guard §3.2 #1. <b>(a′)</b>: <c>ChacChanHangChuaTao(attempts) || (vuotTran &amp;&amp; traHangXacNhanKhongCo)</c>
    /// với <c>vuotTran = submitAttemptCount ≥ maxAttempts</c> (<c>D-511</c>/<c>D-555</c> ①: toàn <c>Rejected</c> hấp thụ bất kể trần).
    /// <paramref name="traHangXacNhanKhongCo"/> = <c>false</c> khi không có <c>IShippingCarrierLookup</c> hoặc chưa tra được.
    /// </summary>
    public static bool SubmitFailedLaHapThu(
        int submitAttemptCount,
        int maxAttempts,
        IReadOnlyCollection<ShipmentAttemptResult> attempts,
        bool traHangXacNhanKhongCo)
    {
        var vuotTran = submitAttemptCount >= maxAttempts;
        return ChacChanHangChuaTao(attempts) || (vuotTran && traHangXacNhanKhongCo);
    }

    /// <summary>
    /// Guard §3.2 #1 đầy đủ (cho phép <c>INSERT Draft</c> với <c>Generation + 1</c> khi <c>Shipment</c> mới nhất của đơn ở trạng thái này):
    /// <c>Cancelled</c> <b>hoặc</b> <c>SubmitFailed</c> mà <see cref="SubmitFailedLaHapThu"/>. Trạng thái khác ⇒ <c>false</c>.
    /// <c>SubmitFailed</c> vượt trần mà <c>false</c> ⇒ bên gọi NÉM <c>0108</c> (<c>VanDonCuChuaRoKetQua</c>).
    /// </summary>
    public static bool ChoPhepTaoGenerationMoi(
        ShipmentStatus latestStatus,
        int submitAttemptCount,
        int maxAttempts,
        IReadOnlyCollection<ShipmentAttemptResult> attempts,
        bool traHangXacNhanKhongCo)
    {
        return latestStatus switch
        {
            ShipmentStatus.Cancelled => true,
            ShipmentStatus.SubmitFailed => SubmitFailedLaHapThu(submitAttemptCount, maxAttempts, attempts, traHangXacNhanKhongCo),
            _ => false,
        };
    }
}
