namespace eCommerce.Reporting;

/// <summary>Bảng `Rpt*` mà các bộ so của chốt kỳ đọc. Chỉ trong bộ nhớ, không lưu DB.</summary>
public enum BangDauVan
{
    AnhTon,
    FactBan,
    OGop,
    OKenh,
    VongQuay
}

/// <summary>Dấu vân của một ngày × một bảng: số dòng và tổng băm của (`Id`, `xmin`). Ngày không có dòng thì không có ô.</summary>
public sealed record DauVanO(BangDauVan Bang, DateOnly Ngay, long SoDong, decimal TongBam);

/// <summary>
/// **CỔNG ĐỌC DẤU VÂN** (`REP-003-arch` §5.7.4, `D-755`), hợp đồng nội bộ `Reporting`: hai lần đọc bằng nhau ⇒ không dòng nào
/// trong phạm vi bị chèn, sửa hay xoá giữa hai lần. Tenant luôn lấy từ `ICurrentTenant`, kể cả khi bên gọi đã tắt bộ lọc tenant
/// của ABP.
///
/// 🚨 Giao dịch của bên gọi phải là `READ COMMITTED`: mức cao hơn thì lần đọc sau vẫn thấy ảnh cũ.
/// </summary>
public interface ICongDauVan
{
    /// <summary>Các ô của mọi bảng trong <paramref name="phamVi"/>, không theo thứ tự nào.</summary>
    /// <exception cref="InvalidOperationException">Không có UoW.</exception>
    Task<IReadOnlyList<DauVanO>> DocAsync(PhamViDauVan phamVi, CancellationToken ct = default);
}
