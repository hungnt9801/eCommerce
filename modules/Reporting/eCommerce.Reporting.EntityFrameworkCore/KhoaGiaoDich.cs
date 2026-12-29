using System.Data.Common;
using eCommerce.Kernel.Locking;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Volo.Abp;
using Volo.Abp.Uow;

namespace eCommerce.Reporting;

/// <summary>
/// Xin một khoá tư vấn cấp giao dịch của PostgreSQL có hạn chờ. Thân chung của <see cref="CongKyChot"/> và <see cref="KhoaBaoCao"/>.
/// </summary>
internal static class KhoaGiaoDich
{
    /// <summary>`lock_not_available`: PostgreSQL huỷ lệnh vì quá `lock_timeout`.</summary>
    private const string QuaHanChoKhoa = "55P03";

    /// <summary>
    /// Hạn lệnh phải dài hơn hạn khoá. Npgsql mặc định huỷ lệnh sau 30 s, bằng đúng hạn khoá ghi: client huỷ trước thì lỗi không
    /// mang `55P03` ⇒ `500` thay cho `409`.
    /// </summary>
    private const int HanLenhCongThemGiay = 10;

    /// <summary>`lock_timeout = 0` nghĩa là chờ VÔ HẠN ⇒ cấu hình `&lt;= 0` dùng mặc định.</summary>
    public static int HanHopLe(int giay, int macDinh) => giay > 0 ? giay : macDinh;

    /// <param name="layDb">DbContext của UoW hiện tại; chỉ gọi sau khi đã kiểm UoW transactional.</param>
    /// <param name="ham">Hằng tên hàm khoá, không nhận dữ liệu người dùng.</param>
    public static async Task XinAsync(
        IUnitOfWorkManager uow,
        Func<Task<DbContext>> layDb,
        string ham,
        int khongGian,
        int khoaHai,
        int hanGiay,
        CancellationToken ct)
    {
        // Khoá `xact` ngoài giao dịch nhả ngay khi lệnh xong, tức là không bảo vệ gì ⇒ fail-closed.
        if (uow.Current is not { Options.IsTransactional: true })
        {
            throw new InvalidOperationException("Khoá giao dịch báo cáo phải chạy trong UoW transactional (khoá giữ tới commit).");
        }

        var db = (await layDb()).Database;

        var giaoDich = db.CurrentTransaction
            ?? throw new InvalidOperationException("Khoá giao dịch báo cáo: DbContext không có giao dịch đang mở.");

        await using var lenh = db.GetDbConnection().CreateCommand();

        lenh.Transaction = giaoDich.GetDbTransaction();
        lenh.CommandTimeout = hanGiay + HanLenhCongThemGiay;

        // Chỉ ghép hằng tên hàm và số nguyên của server; không có dữ liệu người dùng.
        lenh.CommandText = FormattableString.Invariant(
            $"""
             SET LOCAL lock_timeout = '{hanGiay}s';
             SELECT {ham}({khongGian}, {khoaHai});
             SET LOCAL lock_timeout TO DEFAULT;
             """);

        try
        {
            await lenh.ExecuteNonQueryAsync(ct);
        }
        catch (DbException ex) when (ex.SqlState == QuaHanChoKhoa)
        {
            throw new BusinessException(LockErrorCodes.KhongGianhDuocKhoa, innerException: ex)
                .WithData("khoa", ReportingLockKeys.TenKhongGian(khongGian))
                .WithData("lyDo", "Một lượt tổng hợp, đối chiếu hoặc chốt kỳ KHÁC đang chạy — chờ rồi thử lại.");
        }
    }
}
