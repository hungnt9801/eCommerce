using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace eCommerce.Reporting;

/// <summary>Hiện thực <see cref="IKhoaBaoCao"/> bằng khoá tư vấn cấp giao dịch của PostgreSQL (`REP-003-arch` §3.2).</summary>
public class KhoaBaoCao : IKhoaBaoCao, ITransientDependency
{
    private const string HamKhoa = "pg_advisory_xact_lock";

    private readonly IRepository<RepRunLog, Guid> _luot;
    private readonly IUnitOfWorkManager _uow;
    private readonly ICurrentTenant _tenant;
    private readonly IOptions<ReportingOptions> _tuyChon;

    public KhoaBaoCao(
        IRepository<RepRunLog, Guid> luot,
        IUnitOfWorkManager uow,
        ICurrentTenant tenant,
        IOptions<ReportingOptions> tuyChon)
    {
        _luot = luot;
        _uow = uow;
        _tenant = tenant;
        _tuyChon = tuyChon;
    }

    /// <inheritdoc />
    public Task GiuOAsync(RepProjection projection, DateOnly ngay, CancellationToken ct = default)
        => XinAsync(
            ReportingLockKeys.KhongGianGiuO,
            ReportingLockKeys.KhoaO(_tenant.Id, projection, ngay),
            _tuyChon.Value.ChoKhoaGhiGiay,
            ct);

    /// <inheritdoc />
    public Task GiuDongLuotAsync(Guid runId, int hanGiay, CancellationToken ct = default)
        => XinAsync(ReportingLockKeys.KhongGianDongLuot, ReportingLockKeys.KhoaTenant(runId), hanGiay, ct);

    private Task XinAsync(int khongGian, int khoaHai, int hanGiay, CancellationToken ct)
        => KhoaGiaoDich.XinAsync(
            _uow,
            () => _luot.GetDbContextAsync(),
            HamKhoa,
            khongGian,
            khoaHai,
            KhoaGiaoDich.HanHopLe(hanGiay, ReportingOptions.ChoKhoaGhiMacDinhGiay),
            ct);
}
