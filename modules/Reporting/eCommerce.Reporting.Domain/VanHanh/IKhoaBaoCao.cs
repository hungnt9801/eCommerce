namespace eCommerce.Reporting;

/// <summary>
/// Khoá giao dịch PostgreSQL của `REP-003` (`REP-003-arch` §3.2), giữ tới khi UoW commit hoặc rollback.
///
/// Mọi method đòi UoW **transactional**; không có ⇒ <see cref="InvalidOperationException"/>. Hết hạn chờ ⇒
/// `eCommerce:Lock:0001` và giao dịch đã hỏng: bên gọi để rollback, không thử lại trong cùng UoW.
/// </summary>
public interface IKhoaBaoCao
{
    /// <summary>Một ô `(tenant, phép chiếu, ngày)`, giữ EXCLUSIVE. Hạn chờ là hạn khoá ghi.</summary>
    Task GiuOAsync(RepProjection projection, DateOnly ngay, CancellationToken ct = default);

    /// <summary>Một dòng lượt chạy (`RepRunLogs`), giữ EXCLUSIVE. `hanGiay &lt;= 0` dùng hạn khoá ghi mặc định.</summary>
    Task GiuDongLuotAsync(Guid runId, int hanGiay, CancellationToken ct = default);
}
