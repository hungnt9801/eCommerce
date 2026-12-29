using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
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

    private int HanGhi => KhoaGiaoDich.HanHopLe(_tuyChon.Value.ChoKhoaGhiGiay, ReportingOptions.ChoKhoaGhiMacDinhGiay);

    private int HanChot => KhoaGiaoDich.HanHopLe(_tuyChon.Value.ChoKhoaChotGiay, ReportingOptions.ChoKhoaChotMacDinhGiay);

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

    private Task KhoaAsync(string ham, int khongGian, int hanGiay, CancellationToken ct)
        => KhoaGiaoDich.XinAsync(
            _uow, () => _kyChot.GetDbContextAsync(), ham, khongGian, ReportingLockKeys.KhoaTenant(_tenant.Id), hanGiay, ct);
}
