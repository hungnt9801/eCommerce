namespace eCommerce.Orders;

/// <summary>Một lần hoàn của phiếu, đủ để ghép. <c>OrdRefunds</c>.</summary>
public sealed record LanHoanCanGhep(Guid RefundId, int AttemptNo, ReturnRefundMethod Method, OrderRefundStatus Status);

/// <summary>Một dòng lịch sử của phiếu, đủ để ghép. <c>OrdReturnHistory</c>.</summary>
public sealed record DongLichSuHoan(
    long VersionAfter, string Axis, string ReasonCode, int ToStatus, DateTime OccurredAtUtc, DateTime CreationTime);

/// <summary>Hai mốc của một lần hoàn qua cổng đã thành công. Cùng trống = không ghép được.</summary>
public sealed record MocHoanQuaCong(Guid RefundId, DateTime? OccurredAtUtc, DateTime? RecordedAtUtc);

/// <summary>
/// `D-729` (2), `REP-003-arch` §6.3 — bảng lịch sử không có mã lần hoàn. Trong MỘT phiếu, lần hoàn qua cổng <c>Succeeded</c> thứ k theo
/// <c>AttemptNo</c> ứng với dòng ghi kết quả thành công thứ k theo <c>VersionAfter</c>. Ghép được vì mỗi phiếu chỉ có một lần hoàn đang mở.
/// </summary>
public static class GhepKetQuaHoan
{
    /// <summary>Trục tiền của lịch sử phiếu.</summary>
    public const string TrucTien = "Refund";

    /// <summary>Lý do của dòng ghi kết quả do cổng trả.</summary>
    public const string LyDoKetQuaCong = "KET_QUA_CONG";

    /// <summary>
    /// Dòng ghi kết quả THÀNH CÔNG do cổng trả, đủ hoặc một phần (`Pending`: phiếu còn chờ trả nốt); từ chối / chưa rõ ghi
    /// `Failed`/`Unknown`, không chi tiền. Hàm ghép và cổng đọc dùng chung một điều kiện này (`D-748`).
    /// </summary>
    public static bool LaDongKetQuaThanhCong(DongLichSuHoan dong)
        => dong.Axis == TrucTien && dong.ReasonCode == LyDoKetQuaCong
            && dong.ToStatus is (int)ReturnRefundStatus.Succeeded or (int)ReturnRefundStatus.Pending;

    /// <param name="lanCuaPhieu">Các lần hoàn của một phiếu; chỉ lần qua cổng <c>Succeeded</c> được xét.</param>
    /// <param name="dongCuaPhieu">Lịch sử của cùng phiếu; chỉ dòng ghi kết quả thành công (đủ hoặc một phần) được xét.</param>
    /// <returns>Một phần tử cho mỗi lần hoàn được xét. Hai bên lệch số lượng ⇒ MỌI phần tử của phiếu có hai mốc trống.</returns>
    public static IReadOnlyList<MocHoanQuaCong> Ghep(
        IEnumerable<LanHoanCanGhep> lanCuaPhieu, IEnumerable<DongLichSuHoan> dongCuaPhieu)
    {
        ArgumentNullException.ThrowIfNull(lanCuaPhieu);
        ArgumentNullException.ThrowIfNull(dongCuaPhieu);

        var lan = lanCuaPhieu
            .Where(x => x.Method == ReturnRefundMethod.Original && x.Status == OrderRefundStatus.Succeeded)
            .OrderBy(x => x.AttemptNo)
            .ToList();

        var dong = dongCuaPhieu
            .Where(LaDongKetQuaThanhCong)
            .OrderBy(x => x.VersionAfter)
            .ToList();

        var khop = lan.Count == dong.Count;

        return lan
            .Select((x, i) => khop
                ? new MocHoanQuaCong(x.RefundId, dong[i].OccurredAtUtc, dong[i].CreationTime)
                : new MocHoanQuaCong(x.RefundId, null, null))
            .ToList();
    }
}
