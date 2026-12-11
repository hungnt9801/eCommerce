using System.Globalization;
using eCommerce.Kernel.Observability;
using Microsoft.Extensions.Logging;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.Address;

/// <summary>
/// **Job chuẩn hoá lô** (`ADDR-003` A4): địa chỉ `ChuaChuanHoa` chưa từng vào hàng đợi đi qua normalizer ở chế độ
/// `CreateReview`. Mặc định **tắt**. Chạy lại không tạo dòng mới: địa chỉ đã có dòng chờ xác nhận không được chọn,
/// và khoá sổ cái là `Address:Batch:{batchId}:{addressId}`.
/// </summary>
public class AddressBatchNormalizeJob : ITransientDependency
{
    private const string LoaiNguon = "Address";

    private readonly IRepository<Address, Guid> _diaChi;
    private readonly IRepository<AddressNormalizationLedgerEntry, Guid> _soCai;
    private readonly AddressNormalizer _normalizer;
    private readonly IUnitOfWorkManager _uow;
    private readonly ICurrentTenant _tenant;
    private readonly IDataFilter _boLoc;
    private readonly ISettingProvider _caiDat;
    private readonly IAbpDistributedLock _khoa;
    private readonly IClock _clock;
    private readonly ILogger<AddressBatchNormalizeJob> _log;
    private readonly eCommerceMetrics? _metrics;

    public AddressBatchNormalizeJob(
        IRepository<Address, Guid> diaChi,
        IRepository<AddressNormalizationLedgerEntry, Guid> soCai,
        AddressNormalizer normalizer,
        IUnitOfWorkManager uow,
        ICurrentTenant tenant,
        IDataFilter boLoc,
        ISettingProvider caiDat,
        IAbpDistributedLock khoa,
        IClock clock,
        ILogger<AddressBatchNormalizeJob> log,
        eCommerceMetrics? metrics = null)
    {
        _diaChi = diaChi;
        _soCai = soCai;
        _normalizer = normalizer;
        _uow = uow;
        _tenant = tenant;
        _boLoc = boLoc;
        _caiDat = caiDat;
        _khoa = khoa;
        _clock = clock;
        _log = log;
        _metrics = metrics;
    }

    /// <param name="batchId">Mã lô; bỏ trống = ngày UTC (chạy lại trong ngày dùng cùng khoá).</param>
    /// <returns>Số địa chỉ đã đưa qua normalizer.</returns>
    public async Task<int> ChayAsync(string? batchId = null, CancellationToken ct = default)
    {
        var lo = string.IsNullOrWhiteSpace(batchId)
            ? _clock.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture)
            : batchId.Trim();
        var tong = 0;

        foreach (var tenantId in await LietKeTenantAsync(ct))
        {
            using (_tenant.Change(tenantId))
            {
                if (!await _caiDat.IsTrueAsync(AddressSettingNames.BatchJobEnabled))
                {
                    continue;
                }

                await using var giu = await _khoa.TryAcquireAsync(
                    AddressLockKeys.BatchNormalize(tenantId, lo), cancellationToken: ct);

                if (giu is null)
                {
                    _metrics?.LockSkipped.Add(
                        1, new KeyValuePair<string, object?>(eCommerceMetricTags.Module, "address"));
                    _log.LogWarning("Lô chuẩn hoá {BatchId}: bỏ lượt tenant {TenantId} — khoá đang bận.", lo, tenantId);
                    continue;
                }

                foreach (var (id, chu) in await ChonDiaChiAsync(ct))
                {
                    tong += await ChuanHoaMotAsync(lo, id, chu, ct) ? 1 : 0;
                }
            }
        }

        return tong;
    }

    /// <summary>Tắt bộ lọc tenant **có chủ** (`D-460`): job hệ thống, không trả dữ liệu cho client.</summary>
    private async Task<IReadOnlyList<Guid?>> LietKeTenantAsync(CancellationToken ct)
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        IReadOnlyList<Guid?> tenants;

        using (_boLoc.Disable<IMultiTenant>())
        {
            var query = (await _diaChi.GetQueryableAsync())
                .Where(x => x.TrangThai == TrangThaiDiaChi.ChuaChuanHoa)
                .Select(x => x.TenantId)
                .Distinct();
            tenants = await _diaChi.AsyncExecuter.ToListAsync(query, ct);
        }

        await uow.CompleteAsync(ct);

        return tenants;
    }

    private async Task<IReadOnlyList<(Guid Id, string Chu)>> ChonDiaChiAsync(CancellationToken ct)
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);

        var soCai = await _soCai.GetQueryableAsync();
        var query = (await _diaChi.GetQueryableAsync())
            .Where(a => a.TrangThai == TrangThaiDiaChi.ChuaChuanHoa
                && !soCai.Any(x => x.SourceEntityId == a.Id && x.Outcome == LedgerOutcome.NeedsReview))
            .OrderBy(a => a.Id)
            .Select(a => new { a.Id, a.DiaChiDayDu });
        var dong = await _diaChi.AsyncExecuter.ToListAsync(query, ct);
        await uow.CompleteAsync(ct);

        return dong.Select(x => (x.Id, x.DiaChiDayDu)).ToList();
    }

    private async Task<bool> ChuanHoaMotAsync(string batchId, Guid addressId, string chu, CancellationToken ct)
    {
        var khoa = AddressNormalizationKeys.Batch(batchId, addressId);

        try
        {
            await _normalizer.ChuanHoaTheoKhoaLoAsync(
                new AddressInput(chu, null, null, null, null, khoa, LoaiNguon, addressId),
                AddressNormalizationMode.CreateReview,
                khoa,
                ct);

            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Một địa chỉ lỗi không dừng cả lô (A4).
            _log.LogError(ex, "Lô chuẩn hoá {BatchId}: địa chỉ {AddressId} lỗi.", batchId, addressId);

            return false;
        }
    }
}
