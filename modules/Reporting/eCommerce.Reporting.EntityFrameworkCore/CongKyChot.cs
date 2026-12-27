using System.Data.Common;
using eCommerce.Kernel.Locking;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace eCommerce.Reporting;

/// <summary>
/// Hiện thực <see cref="ICongKyChot"/> bằng khoá tư vấn cấp giao dịch của PostgreSQL (`REP-002-arch` §4.2).
///
/// 🚨 Cần mức cô lập `READ COMMITTED` (mặc định): câu đọc kỳ chạy sau khi có khoá mới thấy bản vừa commit. Cấm chuyển các UoW
/// giành khoá của cổng này sang `REPEATABLE READ`. UoW chỉ đọc, chỉ gọi <see cref="DocKyDaChotAsync"/>, không vướng.
/// </summary>
public class CongKyChot : ICongKyChot, ITransientDependency
{
    /// <summary>`lock_not_available`: PostgreSQL huỷ lệnh vì quá `lock_timeout`.</summary>
    private const string QuaHanChoKhoa = "55P03";

    /// <summary>
    /// Hạn lệnh phải dài hơn hạn khoá. Npgsql mặc định huỷ lệnh sau 30 s, bằng đúng hạn khoá ghi: client huỷ trước thì lỗi không
    /// mang `55P03` ⇒ `500` thay cho `409`.
    /// </summary>
    private const int HanLenhCongThemGiay = 10;

    private readonly IRepository<RepPeriodClose, Guid> _kyChot;
    private readonly IUnitOfWorkManager _uow;
    private readonly ICurrentTenant _tenant;
    private readonly IOptions<ReportingOptions> _tuyChon;

    public CongKyChot(
        IRepository<RepPeriodClose, Guid> kyChot,
        IUnitOfWorkManager uow,
        ICurrentTenant tenant,
        IOptions<ReportingOptions> tuyChon)
    {
        _kyChot = kyChot;
        _uow = uow;
        _tenant = tenant;
        _tuyChon = tuyChon;
    }

    private int HanGhi => HanHopLe(_tuyChon.Value.ChoKhoaGhiGiay, ReportingOptions.ChoKhoaGhiMacDinhGiay);

    private int HanChot => HanHopLe(_tuyChon.Value.ChoKhoaChotGiay, ReportingOptions.ChoKhoaChotMacDinhGiay);

    /// <inheritdoc />
    public async Task<IReadOnlyList<KyDaChot>> GiuDeGhiAsync(CancellationToken ct = default)
    {
        await KhoaAsync("pg_advisory_xact_lock_shared", ReportingLockKeys.KhongGianKyChot, HanGhi, ct);

        // Câu lệnh RIÊNG, sau khi đã có khoá ⇒ thấy kỳ vừa được commit trong lúc chờ.
        return await DocKyDaChotAsync(ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<KyDaChot>> DocKyDaChotAsync(CancellationToken ct = default)
    {
        var q = await _kyChot.GetQueryableAsync();

        return await q.AsNoTracking()
            .Where(x => x.Status == RepPeriodStatus.DaChot)
            .OrderBy(x => x.FromDate)
            .Select(x => new KyDaChot(x.Id, x.FromDate, x.ToDate, x.ClosedAtUtc!.Value))
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public Task GiuDeChotAsync(CancellationToken ct = default)
        => KhoaAsync("pg_advisory_xact_lock", ReportingLockKeys.KhongGianKyChot, HanChot, ct);

    /// <inheritdoc />
    public Task GiuDeGhiDonHangAsync(CancellationToken ct = default)
        => KhoaAsync("pg_advisory_xact_lock", ReportingLockKeys.KhongGianGhiDonHang, HanGhi, ct);

    /// <inheritdoc />
    public Task GiuDeDoiChieuAsync(CancellationToken ct = default)
        => KhoaAsync("pg_advisory_xact_lock", ReportingLockKeys.KhongGianDoiChieu, HanChot, ct);

    /// <summary>`lock_timeout = 0` nghĩa là chờ VÔ HẠN ⇒ cấu hình `&lt;= 0` dùng mặc định.</summary>
    private static int HanHopLe(int giay, int macDinh) => giay > 0 ? giay : macDinh;

    private async Task KhoaAsync(string ham, int khongGian, int hanGiay, CancellationToken ct)
    {
        // Khoá `xact` ngoài giao dịch nhả ngay khi lệnh xong, tức là không bảo vệ gì ⇒ fail-closed.
        if (_uow.Current is not { Options.IsTransactional: true })
        {
            throw new InvalidOperationException("Cổng kỳ chốt phải chạy trong UoW transactional (khoá giữ tới commit).");
        }

        var db = (await _kyChot.GetDbContextAsync()).Database;

        var giaoDich = db.CurrentTransaction
            ?? throw new InvalidOperationException("Cổng kỳ chốt: DbContext không có giao dịch đang mở.");

        await using var lenh = db.GetDbConnection().CreateCommand();

        lenh.Transaction = giaoDich.GetDbTransaction();
        lenh.CommandTimeout = hanGiay + HanLenhCongThemGiay;

        // Chỉ ghép hằng tên hàm và số nguyên của server; không có dữ liệu người dùng.
        lenh.CommandText = FormattableString.Invariant(
            $"""
             SET LOCAL lock_timeout = '{hanGiay}s';
             SELECT {ham}({khongGian}, {ReportingLockKeys.KhoaTenant(_tenant.Id)});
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
