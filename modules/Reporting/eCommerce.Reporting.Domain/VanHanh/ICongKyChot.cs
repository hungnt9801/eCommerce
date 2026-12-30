namespace eCommerce.Reporting;

/// <summary>Một kỳ `DaChot` đọc dưới khoá kỳ chốt (<see cref="ICongKyChot.GiuDeGhiAsync"/>).</summary>
public sealed record KyDaChot(Guid Id, DateOnly Tu, DateOnly Den, DateTime ChotLucUtc);

/// <summary>
/// **CỔNG KỲ CHỐT DÙNG CHUNG** (`REP-002-arch` §4, `D-572` (3)): tuần tự hoá lượt ghi `Rpt*` với chốt/mở kỳ của **cùng tenant**
/// bằng khoá giao dịch PostgreSQL (`pg_advisory_xact_lock*`), giữ tới khi UoW commit hoặc rollback.
///
/// Khoá Redis nhả khi hàm trả về, còn giao dịch commit **sau** đó, nên một mình nó không chặn được kỳ chốt chen vào giữa.
///
/// 🚨 Mọi method khoá đòi UoW **transactional**; không có ⇒ <see cref="InvalidOperationException"/>. Hết hạn chờ ⇒
/// `eCommerce:Lock:0001` và giao dịch đã hỏng: bên gọi để rollback, không thử lại trong cùng UoW.
/// </summary>
public interface ICongKyChot
{
    /// <summary>
    /// GHI: giữ khoá SHARED tới commit rồi mới đọc các kỳ `DaChot` của tenant. Bên giữ khoá được dùng danh sách này tới hết UoW.
    /// </summary>
    Task<IReadOnlyList<KyDaChot>> GiuDeGhiAsync(CancellationToken ct = default);

    /// <summary>CHỐT/MỞ KỲ: giữ khoá EXCLUSIVE tới commit. Đọc kỳ **sau** lời gọi này.</summary>
    Task GiuDeChotAsync(CancellationToken ct = default);

    /// <summary>GHI Ô `DonHang`: tuần tự hoá job, `POST /aggregate` và rebuild của cùng tenant. Gọi sau <see cref="GiuDeGhiAsync"/>.</summary>
    Task GiuDeGhiDonHangAsync(CancellationToken ct = default);

    /// <summary>
    /// ĐỐI CHIẾU: mỗi tenant một lượt ghi/đóng dòng lệch tại một thời điểm, giữ EXCLUSIVE tới commit. Chốt kỳ gọi sau
    /// <see cref="GiuDeChotAsync"/>; lượt đối chiếu riêng chỉ xin khoá này.
    /// </summary>
    Task GiuDeDoiChieuAsync(CancellationToken ct = default);

    /// <summary>
    /// ĐỌC, KHÔNG KHOÁ: các kỳ `DaChot` của tenant, không theo dõi entity. Cho đối chiếu, đường đọc báo cáo và bước kiểm rẻ
    /// trước khoá của chốt kỳ (chỉ quyết định có quét số dư sớm; mọi phép kiểm vẫn chạy lại dưới khoá). Đường ghi `Rpt*` phải
    /// dùng <see cref="GiuDeGhiAsync"/>.
    /// </summary>
    Task<IReadOnlyList<KyDaChot>> DocKyDaChotAsync(CancellationToken ct = default);
}
