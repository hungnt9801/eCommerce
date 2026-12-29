using System.Buffers.Binary;

namespace eCommerce.Reporting;

/// <summary>
/// **KHOÁ PHÂN TÁN CỦA MIỀN BÁO CÁO** — một chỗ duy nhất (`REP-001` §3.7).
///
/// 🚨 **CẤM tự thêm tiền tố `ecommerce:`** — `AbpDistributedLockOptions.KeyPrefix` đã thêm (bài học
/// C11/C13: tiền tố bị nhân đôi). Khoá tổng hợp của host giữ **nguyên** giá trị as-built `report:tong-hop`.
/// </summary>
public static class ReportingLockKeys
{
    /// <summary>Khoá tổng hợp của host (`TryAcquire` 2 s ở `TongHopBaoCaoService`).</summary>
    public const string TongHop = "report:tong-hop";

    /// <summary>
    /// Khoá tổng hợp theo tenant (`REP-002-arch` §5.7): host giữ <see cref="TongHop"/>, tenant thêm id. Một khoá chung thì
    /// `POST /aggregate` của tenant này nhận `409` chỉ vì job đang chạy cho tenant khác.
    /// </summary>
    public static string TongHopTheoTenant(Guid? tenantId)
        => tenantId is { } id ? $"{TongHop}:{id}" : TongHop;

    /// <summary>Khoá rebuild theo `(tenant, projection)` — worker giữ 30 s; KHÔNG chặn job toàn cục.</summary>
    public static string Rebuild(Guid? tenantId, RepProjection projection)
        => $"report:rebuild:{Ma(tenantId)}:{projection.MaChuoi()}";

    /// <summary>Khoá của một làn tổng hợp `REP-003` theo `(tenant, projection)`, giữ suốt ba pha (`REP-003-arch` §3.1).</summary>
    public static string Aggregate(Guid? tenantId, RepProjection projection)
        => $"report:aggregate:{Ma(tenantId)}:{projection.MaChuoi()}";

    /// <summary>
    /// Khoá mà chủ của một lượt `Rebuild`/`Aggregate` giữ suốt lúc chạy (`REP-003-arch` §4.1). Giành được khoá này là bằng chứng
    /// lượt `Running` không còn ai chạy.
    /// </summary>
    public static string CuaLuot(string jobName, Guid? tenantId, RepProjection projection) => jobName switch
    {
        RepRunLog.TenJob.Rebuild => Rebuild(tenantId, projection),
        RepRunLog.TenJob.Aggregate when projection is RepProjection.BanHang or RepProjection.TonKho => TongHopTheoTenant(tenantId),
        RepRunLog.TenJob.Aggregate => Aggregate(tenantId, projection),
        _ => throw new ArgumentOutOfRangeException(nameof(jobName), jobName, "Loại lượt không giữ khoá riêng.")
    };

    /// <summary>Khoá chốt/mở kỳ theo tenant.</summary>
    public static string PeriodClose(Guid? tenantId)
        => $"report:period-close:{Ma(tenantId)}";

    /// <summary>Khoá đối chiếu theo tenant.</summary>
    public static string Reconciliation(Guid? tenantId)
        => $"report:reconciliation:{Ma(tenantId)}";

    // ── Khoá giao dịch PostgreSQL (`pg_advisory_xact_lock(không gian, tenant)`, `REP-002-arch` §4.2) ──────────────
    // Các số phải khác nhau và không đổi: đổi số khi bản cũ còn chạy ⇒ hai bản không thấy khoá của nhau.

    /// <summary>Kỳ chốt: lượt ghi `Rpt*` giữ shared, chốt/mở kỳ giữ exclusive.</summary>
    public const int KhongGianKyChot = 3201;

    /// <summary>Ghi ô `DonHang`: job, `POST /aggregate` và rebuild của một tenant chạy lần lượt.</summary>
    public const int KhongGianGhiDonHang = 3202;

    /// <summary>Đối chiếu: `POST /reconciliation` và bước đối chiếu trong chốt kỳ của một tenant chạy lần lượt.</summary>
    public const int KhongGianDoiChieu = 3203;

    /// <summary>Một ô `(phép chiếu, ngày)` của tenant (`REP-003-arch` §3.2). Khoá thứ hai: <see cref="KhoaO"/>.</summary>
    public const int KhongGianGiuO = 3204;

    /// <summary>Một dòng lượt chạy (`REP-003-arch` §3.2). Khoá thứ hai: <see cref="KhoaTenant"/> của `runId`.</summary>
    public const int KhongGianDongLuot = 3205;

    /// <summary>
    /// Khoá thứ hai của <see cref="KhongGianGiuO"/>. `DayNumber` nhỏ hơn 2^20 tới năm 2871 nên trong một tenant hai ô không trùng;
    /// hai tenant trùng giá trị chỉ phải chờ thừa.
    /// </summary>
    public static int KhoaO(Guid? tenantId, RepProjection projection, DateOnly ngay)
        => KhoaTenant(tenantId) ^ ((int)projection << 20) ^ ngay.DayNumber;

    /// <summary>
    /// Khoá thứ hai của cặp `(int, int)`: XOR bốn `int` của `Guid`, host = 0. Không dùng `GetHashCode()` (không cam kết ổn định
    /// giữa các bản .NET). Hai tenant trùng giá trị chỉ phải chờ thừa.
    /// </summary>
    public static int KhoaTenant(Guid? tenantId)
    {
        if (tenantId is not { } id)
        {
            return 0;
        }

        var byteGuid = id.ToByteArray();
        var ket = 0;

        for (var i = 0; i < byteGuid.Length; i += sizeof(int))
        {
            ket ^= BinaryPrimitives.ReadInt32LittleEndian(byteGuid.AsSpan(i, sizeof(int)));
        }

        return ket;
    }

    /// <summary>Tên không gian để ghi vào lỗi/log.</summary>
    public static string TenKhongGian(int khongGian) => khongGian switch
    {
        KhongGianKyChot => "report:pg:ky-chot",
        KhongGianGhiDonHang => "report:pg:ghi-don-hang",
        KhongGianDoiChieu => "report:pg:doi-chieu",
        KhongGianGiuO => "report:pg:o",
        KhongGianDongLuot => "report:pg:dong-luot",
        _ => throw new ArgumentOutOfRangeException(nameof(khongGian), khongGian, "Không gian khoá chưa khai.")
    };

    /// <summary>Host dùng `"host"` — KHÔNG nối `null` thành chuỗi rỗng gây va khoá giữa host và tenant.</summary>
    private static string Ma(Guid? tenantId) => tenantId?.ToString() ?? "host";
}
