namespace eCommerce.Reporting;

/// <summary>
/// Phần riêng của một phép chiếu trong <see cref="KhungLuotChay"/> (`REP-003-arch` §4.4): ghi các ô của MỘT ngày.
/// Một cài đặt cho mỗi <see cref="RepProjection"/>; đăng ký Transient, một thể hiện phục vụ MỘT lượt.
/// </summary>
public interface IBoGhiO
{
    RepProjection Projection { get; }

    /// <summary>Chạy trong UoW transactional của ngày, do khung mở và commit. Trả số dòng thật sự ghi.</summary>
    /// <param name="kyChot">Các kỳ `DaChot` khung đã đọc dưới khoá kỳ chốt của UoW này.</param>
    Task<long> GhiNgayAsync(DateOnly ngay, IReadOnlyList<KyDaChot> kyChot, Guid runId, CancellationToken ct);
}
