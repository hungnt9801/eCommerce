namespace eCommerce.Reporting;

/// <summary>
/// Bảng CHI TIẾT NGÀY mà job dọn được xoá (`D-182`), do chính bộ ghi của bảng cài để mỗi bảng chỉ có một lệnh xoá. Bảng tổng
/// hợp theo kỳ (`RptInventoryTurnover`) không cài.
/// </summary>
public interface IXoaChiTietNgay
{
    RepProjection Projection { get; }

    /// <summary>Xoá cả ô của MỘT ngày. Bên gọi giữ khoá ô trong UoW transactional.</summary>
    Task XoaNgayAsync(DateOnly ngay, CancellationToken ct);
}
