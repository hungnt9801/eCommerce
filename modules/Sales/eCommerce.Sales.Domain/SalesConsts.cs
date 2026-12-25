namespace eCommerce.Orders;

public static class SalesConsts
{
    /// <summary>Unique `(TenantId, ReturnNumber)`: chỉ `23505` của **đúng** index này được thử cấp số lại.</summary>
    public const string IndexSoPhieuTra = "IX_OrdReturns_TenantId_ReturnNumber";

    /// <summary>
    /// Unique "mỗi phiên bản của một trục có đúng một dòng lịch sử" của phiếu và của đơn. Hai người cùng thao tác thì câu
    /// INSERT lịch sử có thể vướng index này **trước** khi câu UPDATE kịp so `ConcurrencyStamp` ⇒ cũng là xung đột phiên bản.
    /// </summary>
    public static readonly string[] IndexPhienBanLichSu =
    [
        "IX_OrdReturnHistory_TenantId_ReturnId_Axis_VersionAfter",
        "IX_OrdStatusHistory_TenantId_OrderId_Axis_VersionAfter"
    ];

    /// <summary>
    /// Unique của `OrdRefunds`: vướng một trong ba nghĩa là người khác vừa ghi lần hoàn của chính phiếu này (khoá phân tán không giữ
    /// được) ⇒ cũng là xung đột phiên bản.
    /// </summary>
    public static readonly string[] IndexLanHoanTien =
    [
        "IX_OrdRefunds_TenantId_ReturnId_AttemptNo",
        "IX_OrdRefunds_TenantId_IdempotencyKey",
        "IX_OrdRefunds_TenantId_ReturnId_Open"
    ];

    /// <summary>Độ dài cột `OrdRefunds.EvidenceReference`.</summary>
    public const int DoDaiChungTuHoanTien = 128;

    public const int DoDaiCorrelationId = 64;

    /// <summary>Tên khoá phân tán của Sales. **Không** thêm `ecommerce:` (`KeyPrefix` của ABP đã thêm).</summary>
    public static class LockKeys
    {
        /// <summary>
        /// <paramref name="id"/> là `orderId` khi tạo phiếu, `returnId` cho mọi thao tác sau đó
        /// (`BR-SAL-006-016`). Một thao tác chỉ giữ **một** khoá của Sales (ADR-12).
        /// </summary>
        public static string Return(Guid? tenantId, Guid id) => $"sales:return:{tenantId?.ToString() ?? "host"}:{id}";

        /// <summary>Job định kỳ không chạy chồng, mỗi tenant một khoá (`XC-003` §5).</summary>
        public static string Job(string tenJob, Guid? tenantId) => $"messaging:job:{tenJob}:{tenantId?.ToString() ?? "host"}";
    }

    /// <summary>Khoá chống trùng của một lần hoàn (`SAL-006` §7.3): lần thử mới ⇒ khoá mới.</summary>
    public static string KhoaLanHoan(Guid? tenantId, Guid returnId, int attemptNo)
        => $"Refund:{tenantId?.ToString() ?? "host"}:{returnId}:{attemptNo}";

    public const int ChoKhoaToiDaGiay = 30;
}
