using eCommerce.Kernel.Observability;
using Microsoft.Extensions.Logging;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.Address;

/// <summary>
/// **Soát lại địa chỉ sau một lô ánh xạ** (`ADDR-003` §3.1 hàng 7, `ADDR-003-arch` §5.5). Với mỗi nhóm ánh xạ mà
/// lô đổi (thêm, thay, rút), hợp ba vế: (1) địa chỉ đã chuẩn hoá bằng dòng bị lô thay; (2) địa chỉ có mã kết quả
/// chính là mã nguồn của nhóm còn hiệu lực; (3) review đang chờ trên mã nguồn đó. Kết quả **luôn** là một dòng
/// chờ người xác nhận, không bao giờ tự chuẩn hoá; mỗi (lô, địa chỉ) một dòng nên chạy lại vô hại.
/// </summary>
public class AddressRenormalizeJob : ITransientDependency
{
    private readonly IRepository<AddressNormalizationLedgerEntry, Guid> _soCai;
    private readonly IRepository<UnitMapping, Guid> _anhXa;
    private readonly IRepository<UnitMappingImport, Guid> _lo;
    private readonly IRepository<AdministrativeUnit, Guid> _donVi;
    private readonly IRepository<Address, Guid> _diaChi;
    private readonly AddressDirectory _directory;
    private readonly IUnitOfWorkManager _uow;
    private readonly IDistributedEventBus _bus;
    private readonly ICurrentTenant _tenant;
    private readonly IDataFilter _boLoc;
    private readonly ISettingProvider _caiDat;
    private readonly IAbpDistributedLock _khoa;
    private readonly IClock _clock;
    private readonly IGuidGenerator _guid;
    private readonly ILogger<AddressRenormalizeJob> _log;
    private readonly eCommerceMetrics? _metrics;

    public AddressRenormalizeJob(
        IRepository<AddressNormalizationLedgerEntry, Guid> soCai,
        IRepository<UnitMapping, Guid> anhXa,
        IRepository<UnitMappingImport, Guid> lo,
        IRepository<AdministrativeUnit, Guid> donVi,
        IRepository<Address, Guid> diaChi,
        AddressDirectory directory,
        IUnitOfWorkManager uow,
        IDistributedEventBus bus,
        ICurrentTenant tenant,
        IDataFilter boLoc,
        ISettingProvider caiDat,
        IAbpDistributedLock khoa,
        IClock clock,
        IGuidGenerator guid,
        ILogger<AddressRenormalizeJob> log,
        eCommerceMetrics? metrics = null)
    {
        _soCai = soCai;
        _anhXa = anhXa;
        _lo = lo;
        _donVi = donVi;
        _diaChi = diaChi;
        _directory = directory;
        _uow = uow;
        _bus = bus;
        _tenant = tenant;
        _boLoc = boLoc;
        _caiDat = caiDat;
        _khoa = khoa;
        _clock = clock;
        _guid = guid;
        _log = log;
        _metrics = metrics;
    }

    private sealed record Nhom(int TuPhienBan, int DenPhienBan, AdministrativeLevel Cap, string Ma);

    /// <param name="BiThay">Dòng cũ lô này tắt: lô đã nạp chúng + nhóm (vế 1).</param>
    /// <param name="ConHieuLuc">Nhóm đổi còn ít nhất một dòng hiệu lực **lúc quét** (vế 2).</param>
    /// <param name="TatCa">Mọi nhóm đổi, gồm nhóm bị rút (vế 3).</param>
    private sealed record LoThayDoi(
        Guid ImportId,
        IReadOnlyList<(Guid LoCu, Nhom Nhom)> BiThay,
        IReadOnlyList<Nhom> ConHieuLuc,
        IReadOnlyList<Nhom> TatCa);

    /// <summary>
    /// **Lưới quét** (`D-457`): mọi lô `Applied` có nhóm đổi, cũ trước, **không** giới hạn theo ngày.
    /// </summary>
    /// <returns>Số dòng chờ xác nhận vừa ghi.</returns>
    public async Task<int> QuetTatCaAsync(CancellationToken ct = default)
    {
        IReadOnlyList<Guid> loIds;

        using (_tenant.Change(null))
        {
            using var uow = _uow.Begin(requiresNew: true, isTransactional: false);

            var query = (await _lo.GetQueryableAsync())
                .Where(x => x.Outcome == ImportOutcome.Applied && x.SoNhomMoi + x.SoNhomThayThe > 0)
                .OrderBy(x => x.ImportedAtUtc)
                .ThenBy(x => x.Id)
                .Select(x => x.Id);
            loIds = await _lo.AsyncExecuter.ToListAsync(query, ct);
            await uow.CompleteAsync(ct);
        }

        var tong = 0;

        foreach (var loId in loIds)
        {
            try
            {
                tong += await ChayChoLoAsync(loId, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _log.LogError(ex, "Soát lại lô {ImportId} lỗi — bỏ qua lô này, lượt sau chạy lại.", loId);
            }
        }

        return tong;
    }

    /// <summary>Soát lại cho **một** lô, lặp mọi tenant có dòng sổ (`D-460`).</summary>
    /// <returns>Số dòng chờ xác nhận vừa ghi.</returns>
    public async Task<int> ChayChoLoAsync(Guid importId, CancellationToken ct = default)
    {
        var lo = await DocNhomDoiAsync(importId, ct);

        if (lo is null)
        {
            return 0;
        }

        var tong = 0;

        foreach (var tenantId in await LietKeTenantAsync(ct))
        {
            using (_tenant.Change(tenantId))
            {
                if (!await _caiDat.IsTrueAsync(AddressSettingNames.RenormalizeJobEnabled))
                {
                    continue;
                }

                await using var giu = await _khoa.TryAcquireAsync(
                    AddressLockKeys.BatchNormalize(tenantId, importId.ToString()), cancellationToken: ct);

                if (giu is null)
                {
                    _metrics?.LockSkipped.Add(
                        1, new KeyValuePair<string, object?>(eCommerceMetricTags.Module, "address"));
                    _log.LogWarning(
                        "Soát lại lô {ImportId}: bỏ lượt tenant {TenantId} — khoá đang bận.", importId, tenantId);
                    continue;
                }

                foreach (var addressId in await TimDiaChiAsync(lo, ct))
                {
                    if (await SoatMotDiaChiAsync(lo, addressId, ct))
                    {
                        tong++;
                    }
                }
            }
        }

        return tong;
    }

    // ── Phạm vi quét ────────────────────────────────────────────────────────────────────────────────

    /// <summary>Nhóm đổi của lô = nhóm có dòng do lô thêm hoặc tắt (`D-111`); lô không đổi gì ⇒ `null`.</summary>
    private async Task<LoThayDoi?> DocNhomDoiAsync(Guid importId, CancellationToken ct)
    {
        using (_tenant.Change(null))
        {
            using var uow = _uow.Begin(requiresNew: true, isTransactional: false);

            var lo = await _lo.FindAsync(importId, cancellationToken: ct);

            if (lo is not { Outcome: ImportOutcome.Applied } || lo.SoNhomMoi + lo.SoNhomThayThe == 0)
            {
                return null;
            }

            var dong = await _anhXa.GetListAsync(
                x => x.ImportId == importId || x.SupersededByImportId == importId, cancellationToken: ct);
            var tatCa = dong.Select(NhomCua).Distinct().ToList();
            var maNguon = tatCa.Select(x => x.Ma).Distinct(StringComparer.Ordinal).ToList();
            var hieuLuc = (await _anhXa.GetListAsync(
                    x => x.IsActive && maNguon.Contains(x.FromCode), cancellationToken: ct))
                .Select(NhomCua)
                .ToHashSet();

            var ketQua = new LoThayDoi(
                importId,
                dong.Where(x => x.SupersededByImportId == importId)
                    .Select(x => (x.ImportId, NhomCua(x)))
                    .Distinct()
                    .ToList(),
                tatCa.Where(hieuLuc.Contains).ToList(),
                tatCa);
            await uow.CompleteAsync(ct);

            return ketQua;
        }

        static Nhom NhomCua(UnitMapping x) => new(x.FromSchemaVersion, x.ToSchemaVersion, x.FromLevel, x.FromCode);
    }

    /// <summary>
    /// Mọi vế đều xuất phát từ dòng sổ của tenant ⇒ `DISTINCT TenantId` của sổ cái là đủ (`D-460`).
    /// Tắt bộ lọc tenant **có chủ**: job hệ thống, không trả dữ liệu cho client.
    /// </summary>
    private async Task<IReadOnlyList<Guid?>> LietKeTenantAsync(CancellationToken ct)
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);
        IReadOnlyList<Guid?> tenants;

        using (_boLoc.Disable<IMultiTenant>())
        {
            var query = (await _soCai.GetQueryableAsync()).Select(x => x.TenantId).Distinct();
            tenants = await _soCai.AsyncExecuter.ToListAsync(query, ct);
        }

        await uow.CompleteAsync(ct);

        return tenants;
    }

    private async Task<IReadOnlyCollection<Guid>> TimDiaChiAsync(LoThayDoi lo, CancellationToken ct)
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: false);

        var soCai = await _soCai.GetQueryableAsync();
        var diaChi = await _diaChi.GetQueryableAsync();
        var daChuanHoa = diaChi.Where(a => a.TrangThai == TrangThaiDiaChi.DaChuanHoa).Select(a => a.Id);
        var dangCho = diaChi
            .Where(a => a.TrangThai == TrangThaiDiaChi.ChuaChuanHoa || a.TrangThai == TrangThaiDiaChi.NghiNgo)
            .Select(a => a.Id);
        var ids = new HashSet<Guid>();

        foreach (var ve in new[] { Ve1(soCai, lo), Ve2(soCai, lo) })
        {
            if (ve is not null)
            {
                var query = ve.Select(x => x.ResultAddressId ?? x.SourceEntityId)
                    .Where(id => daChuanHoa.Contains(id))
                    .Distinct();
                ids.UnionWith(await _soCai.AsyncExecuter.ToListAsync(query, ct));
            }
        }

        if (Ve3(soCai, lo) is { } ve3)
        {
            var query = ve3
                .Where(x => dangCho.Contains(x.SourceEntityId) && !soCai.Any(d => d.ReviewLedgerId == x.Id))
                .Select(x => x.SourceEntityId)
                .Distinct();
            ids.UnionWith(await _soCai.AsyncExecuter.ToListAsync(query, ct));
        }

        await uow.CompleteAsync(ct);

        return ids;
    }

    /// <summary>Dòng `Normalized` sinh bởi dòng ánh xạ mà lô này thay/rút (`D-100` (6)).</summary>
    private static IQueryable<AddressNormalizationLedgerEntry>? Ve1(
        IQueryable<AddressNormalizationLedgerEntry> soCai, LoThayDoi lo)
        => Hop(lo.BiThay
            .GroupBy(x => (x.LoCu, x.Nhom.TuPhienBan, x.Nhom.DenPhienBan, x.Nhom.Cap))
            .Select(g =>
            {
                var (loCu, tu, den, cap) = g.Key;

                return TheoMaNguon(
                    soCai.Where(x => x.Outcome == LedgerOutcome.Normalized && x.MappingImportId == loCu
                        && x.FromSchemaVersion == tu && x.ToSchemaVersion == den),
                    cap,
                    g.Select(x => x.Nhom.Ma).Distinct(StringComparer.Ordinal).ToList());
            }));

    /// <summary>Dòng `Normalized` có mã **kết quả** là mã nguồn của nhóm đổi còn hiệu lực (ca A→B rồi B→C).</summary>
    private static IQueryable<AddressNormalizationLedgerEntry>? Ve2(
        IQueryable<AddressNormalizationLedgerEntry> soCai, LoThayDoi lo)
        => Hop(lo.ConHieuLuc
            .Where(x => x.Cap != AdministrativeLevel.QuanHuyen)
            .GroupBy(x => (x.TuPhienBan, x.Cap))
            .Select(g =>
            {
                var (tu, cap) = g.Key;
                var ma = g.Select(x => x.Ma).Distinct(StringComparer.Ordinal).ToList();
                var ketQua = soCai.Where(x => x.Outcome == LedgerOutcome.Normalized && x.ToSchemaVersion == tu);

                return cap == AdministrativeLevel.Xa
                    ? ketQua.Where(x => ma.Contains(x.ToWardCode!))
                    : ketQua.Where(x => ma.Contains(x.ToProvinceCode!));
            }));

    /// <summary>Dòng chờ xác nhận trên mã nguồn của một nhóm đổi (`D-106` Q19).</summary>
    private static IQueryable<AddressNormalizationLedgerEntry>? Ve3(
        IQueryable<AddressNormalizationLedgerEntry> soCai, LoThayDoi lo)
        => Hop(lo.TatCa
            .GroupBy(x => (x.TuPhienBan, x.Cap))
            .Select(g =>
            {
                var (tu, cap) = g.Key;

                return TheoMaNguon(
                    soCai.Where(x => x.Outcome == LedgerOutcome.NeedsReview && x.FromSchemaVersion == tu),
                    cap,
                    g.Select(x => x.Ma).Distinct(StringComparer.Ordinal).ToList());
            }));

    private static IQueryable<AddressNormalizationLedgerEntry> TheoMaNguon(
        IQueryable<AddressNormalizationLedgerEntry> query, AdministrativeLevel cap, List<string> ma)
        => cap switch
        {
            AdministrativeLevel.Xa => query.Where(x => ma.Contains(x.FromWardCode!)),
            AdministrativeLevel.QuanHuyen => query.Where(x => ma.Contains(x.FromDistrictCode!)),
            _ => query.Where(x => ma.Contains(x.FromProvinceCode!))
        };

    private static IQueryable<AddressNormalizationLedgerEntry>? Hop(
        IEnumerable<IQueryable<AddressNormalizationLedgerEntry>> queries)
        => queries.Aggregate(
            (IQueryable<AddressNormalizationLedgerEntry>?)null, (a, b) => a is null ? b : a.Concat(b));

    // ── Một địa chỉ ─────────────────────────────────────────────────────────────────────────────────

    /// <summary>Một địa chỉ một transaction: lỗi ở đây không dừng lô.</summary>
    private async Task<bool> SoatMotDiaChiAsync(LoThayDoi lo, Guid addressId, CancellationToken ct)
    {
        try
        {
            using var uow = _uow.Begin(requiresNew: true, isTransactional: true);

            var khoa = AddressNormalizationKeys.ReNormalize(lo.ImportId, addressId);

            if (await _soCai.FindAsync(x => x.IdempotencyKey == khoa, cancellationToken: ct) is not null
                || await _diaChi.FindAsync(addressId, cancellationToken: ct) is not { } diaChi)
            {
                return false;
            }

            var (goc, tuMaKetQua) = await ChonDongGocAsync(lo, diaChi, ct);

            if (goc is null)
            {
                return false;
            }

            var phanGiai = await TraLaiAsync(goc, tuMaKetQua, ct);

            if (!KetQuaKhac(goc, phanGiai))
            {
                return false;
            }

            if (diaChi.TrangThai == TrangThaiDiaChi.DaChuanHoa)
            {
                diaChi.DanhDauNghiNgo($"ADDR-003:{ReasonCode.MappingSuperseded}");
                await _diaChi.UpdateAsync(diaChi, autoSave: true, cancellationToken: ct);
                await _directory.PhatSuKienThayDoiAsync(diaChi);
            }

            var banGhi = AddressNormalizationLedgerEntry.GhiSoatLai(
                _guid.Create(),
                goc,
                tuMaKetQua,
                addressId,
                lo.ImportId,
                AddressCandidateJson.Ghi(phanGiai.UngVien.Select(AddressCandidateJson.Chuyen).ToList()),
                reviewDeadlineUtc: null,
                _clock.Now,
                AddressNormalizationNotices.CorrelationId(_guid),
                phanGiai.MappingImportId);

            await _soCai.InsertAsync(banGhi, cancellationToken: ct);
            await AddressNormalizationNotices.ThatBaiAsync(_bus, banGhi);
            await uow.CompleteAsync(ct);

            _metrics?.AddressRenormalizeRequired.Add(1);

            return true;
        }
        catch (Exception ex) when (AddressNormalizer.LaDuaGhi(ex))
        {
            _log.LogWarning(
                ex, "Soát lại lô {ImportId}: địa chỉ {AddressId} đụng lượt ghi khác.", lo.ImportId, addressId);

            return false;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogError(
                ex, "Soát lại lô {ImportId}: địa chỉ {AddressId} lỗi — bỏ qua, lượt sau chạy lại.",
                lo.ImportId, addressId);

            return false;
        }
    }

    /// <summary>
    /// **Đúng một** dòng gốc (`D-452`): dòng mới nhất trong tập đã khớp vế thắng — (1) trước (2); (3) cho địa chỉ
    /// đang chờ. Thứ tự sắp nằm trong truy vấn.
    /// </summary>
    private async Task<(AddressNormalizationLedgerEntry? Goc, bool TuMaKetQua)> ChonDongGocAsync(
        LoThayDoi lo, Address diaChi, CancellationToken ct)
    {
        var addressId = diaChi.Id;
        var soCai = await _soCai.GetQueryableAsync();

        if (diaChi.TrangThai == TrangThaiDiaChi.DaChuanHoa)
        {
            foreach (var (ve, tuMaKetQua) in new[] { (Ve1(soCai, lo), false), (Ve2(soCai, lo), true) })
            {
                if (ve is null)
                {
                    continue;
                }

                var khop = ve.Where(x => (x.ResultAddressId ?? x.SourceEntityId) == addressId);
                var goc = await _soCai.AsyncExecuter.FirstOrDefaultAsync(
                    khop.OrderByDescending(x => x.OccurredAtUtc).ThenByDescending(x => x.Id), ct);

                if (goc is not null)
                {
                    await GhiLogNhieuDauVaoAsync(khop, lo.ImportId, addressId, goc.Id, ct);

                    return (goc, tuMaKetQua);
                }
            }

            return (null, false);
        }

        if (diaChi.TrangThai is not (TrangThaiDiaChi.ChuaChuanHoa or TrangThaiDiaChi.NghiNgo)
            || Ve3(soCai, lo) is not { } ve3)
        {
            return (null, false);
        }

        var moiNhat = await _soCai.AsyncExecuter.FirstOrDefaultAsync(
            soCai.Where(x => x.SourceEntityId == addressId && x.Outcome == LedgerOutcome.NeedsReview)
                .OrderByDescending(x => x.OccurredAtUtc)
                .ThenByDescending(x => x.Id),
            ct);

        if (moiNhat is null)
        {
            return (null, false);
        }

        var reviewId = moiNhat.Id;
        var conCho = !await _soCai.AsyncExecuter.AnyAsync(soCai.Where(x => x.ReviewLedgerId == reviewId), ct)
            && await _soCai.AsyncExecuter.AnyAsync(ve3.Where(x => x.Id == reviewId), ct);

        return conCho ? (moiNhat, false) : (null, false);
    }

    /// <summary>Địa chỉ gộp từ nhiều đầu vào khác nhau: ghi log (không kèm đầu vào — BR-17).</summary>
    private async Task GhiLogNhieuDauVaoAsync(
        IQueryable<AddressNormalizationLedgerEntry> khop,
        Guid importId,
        Guid addressId,
        Guid ledgerIdDaChon,
        CancellationToken ct)
    {
        var hash = await _soCai.AsyncExecuter.ToListAsync(khop.Select(x => x.InputHash), ct);
        var soKhacNhau = hash.Distinct(StringComparer.Ordinal).Count();

        if (soKhacNhau > 1)
        {
            _log.LogInformation(
                "Soát lại: {soDongGoc} dòng gốc, {soInputHashKhacNhau} đầu vào khác nhau — lô {mappingImportId}, "
                + "địa chỉ {addressId}, chọn dòng {ledgerIdDaChon}.",
                hash.Count, soKhacNhau, importId, addressId, ledgerIdDaChon);
        }
    }

    /// <summary>Một lượt resolver trên đúng mã sẽ ghi vào `From*` của dòng mới.</summary>
    private async Task<KetQuaPhanGiai> TraLaiAsync(
        AddressNormalizationLedgerEntry goc, bool tuMaKetQua, CancellationToken ct)
    {
        var tuPhienBan = (tuMaKetQua ? goc.ToSchemaVersion : goc.FromSchemaVersion)!.Value;

        using (_tenant.Change(null))
        {
            var (phanGiai, _) = await AddressMappingGroups.PhanGiaiAsync(
                _anhXa,
                _donVi,
                tuPhienBan,
                tuMaKetQua ? goc.ToWardCode : goc.FromWardCode,
                tuMaKetQua ? null : goc.FromDistrictCode,
                tuMaKetQua ? goc.ToProvinceCode : goc.FromProvinceCode,
                ct);

            return phanGiai;
        }
    }

    /// <summary>
    /// Chỉ ghi khi kết quả **khác**. Dòng gốc đã chuẩn hoá: khác ⇔ ứng viên không phải đúng một mã đang dùng.
    /// Dòng đang chờ: khác ⇔ đổi tập ứng viên hoặc ứng viên đến từ lô khác (ứng viên cũ không còn xác nhận được).
    /// </summary>
    private static bool KetQuaKhac(AddressNormalizationLedgerEntry goc, KetQuaPhanGiai moi)
    {
        if (goc.Outcome == LedgerOutcome.Normalized)
        {
            return moi.UngVien is not [{ Level: 2 } duyNhat]
                || duyNhat.WardCode != goc.ToWardCode
                || duyNhat.ProvinceCode != goc.ToProvinceCode;
        }

        if (moi.MappingImportId is { } lo && lo != goc.MappingImportId)
        {
            return true;
        }

        var cu = AddressCandidateJson.Doc(goc.Candidates)
            .Select(x => (x.ProvinceCode, x.WardCode, x.Level))
            .ToHashSet();

        return !cu.SetEquals(moi.UngVien.Select(x => (x.ProvinceCode, x.WardCode, x.Level)));
    }
}
