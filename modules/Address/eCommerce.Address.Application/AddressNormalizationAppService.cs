using System.Data.Common;
using System.Text.Json;
using eCommerce.Kernel.Data;
using eCommerce.Kernel.Locking;
using eCommerce.Messaging.Idempotency;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.Address;

/// <summary>
/// **Chuẩn hoá địa chỉ 3 cấp ↔ 2 cấp** (`ADDR-003` §6.2): chuẩn hoá một địa chỉ + hàng đợi xác nhận (dữ liệu
/// tenant) và bảng ánh xạ (dữ liệu **host**, `D-92`).
/// <para>
/// `[Authorize]` cấp class không đòi `Addresses.Default` (CSKH chỉ có `Normalization.Review`) ⇒ **mọi** method
/// public **phải** khai quyền riêng (`D-471`).
/// </para>
/// </summary>
[Authorize]
public class AddressNormalizationAppService : ApplicationService, IAddressNormalizationAppService
{
    private readonly UnitMappingImporter _importer;
    private readonly IRepository<UnitMapping, Guid> _anhXa;
    private readonly IRepository<UnitMappingImport, Guid> _lo;
    private readonly IUnitOfWorkManager _uow;
    private readonly IAbpDistributedLock _khoa;
    private readonly IClock _clock;
    private readonly IDistributedEventBus _bus;
    private readonly IAddressNormalizer _normalizer;
    private readonly IIdempotencyGuard _guard;
    private readonly IAddressIdempotencyKeyAccessor _khoaHttp;

    public AddressNormalizationAppService(
        UnitMappingImporter importer,
        IRepository<UnitMapping, Guid> anhXa,
        IRepository<UnitMappingImport, Guid> lo,
        IUnitOfWorkManager uow,
        IAbpDistributedLock khoa,
        IClock clock,
        IDistributedEventBus bus,
        IAddressNormalizer normalizer,
        IIdempotencyGuard guard,
        IAddressIdempotencyKeyAccessor khoaHttp)
    {
        _importer = importer;
        _anhXa = anhXa;
        _lo = lo;
        _uow = uow;
        _khoa = khoa;
        _clock = clock;
        _bus = bus;
        _normalizer = normalizer;
        _guard = guard;
        _khoaHttp = khoaHttp;
    }

    private AddressReviewService Review => LazyServiceProvider.LazyGetRequiredService<AddressReviewService>();

    /// <summary>
    /// **Chuẩn hoá một địa chỉ** qua HTTP (`ADDR-003-arch` §5.1) — luôn `CreateReview` (`D-98`). Header
    /// `Idempotency-Key` bắt buộc: gửi lại cùng khoá + cùng nội dung ⇒ kết quả cũ; khác nội dung ⇒ lỗi.
    /// <para>
    /// UoW **không transaction**: bản ghi chống trùng commit ngay (lượt song song thấy "đang xử lý"); dữ liệu
    /// địa chỉ + ledger + outbox đi trong transaction riêng của <see cref="IAddressNormalizer"/>.
    /// </para>
    /// </summary>
    [Authorize(eCommerceConsts.Permissions.Addresses.NormalizationExecute)]
    [UnitOfWork(isTransactional: false)]
    public virtual async Task<AddressNormalizationResultDto> NormalizeAsync(NormalizeAddressDto input)
    {
        ArgumentNullException.ThrowIfNull(input);

        // Thiếu header ⇒ `IdempotencyKey.Cua` NÉM (khoá rỗng) — không tự sinh khoá thay client.
        var khoa = IdempotencyKey.Cua("address:normalize", _khoaHttp.LayIdempotencyKey() ?? string.Empty);

        var ketQua = await _guard.ThucThiAsync(
            khoa,
            JsonSerializer.Serialize(input),
            async ct => JsonSerializer.Serialize(Chuyen(await _normalizer.NormalizeAsync(
                new AddressInput(
                    input.RawText,
                    input.LegacyProvinceCode,
                    input.LegacyDistrictCode,
                    input.LegacyWardCode,
                    input.StreetLine,
                    khoa.Value,
                    input.SourceEntityType,
                    input.SourceEntityId),
                AddressNormalizationMode.CreateReview,
                ct))));

        if (ketQua.LaLoi)
        {
            // Mã do guard trả (`D-455`: không tham chiếu hằng của Messaging ngoài namespace `Idempotency`).
            throw string.IsNullOrEmpty(ketQua.ErrorCode)
                ? new InvalidOperationException($"IIdempotencyGuard trả {ketQua.Kind} mà không có mã lỗi.")
                : new BusinessException(ketQua.ErrorCode);
        }

        return JsonSerializer.Deserialize<AddressNormalizationResultDto>(
                ketQua.Result
                ?? throw new InvalidOperationException($"IIdempotencyGuard trả {ketQua.Kind} mà không có kết quả."))
            ?? throw new InvalidOperationException("Kết quả chuẩn hoá đã lưu không đọc được.");
    }

    [Authorize(eCommerceConsts.Permissions.Addresses.NormalizationReview)]
    public Task<PagedResultDto<AddressReviewDto>> GetReviewQueueAsync(GetAddressReviewQueueInput input)
        => Review.GetQueueAsync(input);

    [Authorize(eCommerceConsts.Permissions.Addresses.NormalizationReview)]
    public Task<IReadOnlyList<AddressCandidateDto>> GetCandidatesAsync(Guid reviewLedgerId)
        => Review.GetCandidatesAsync(reviewLedgerId);

    [Authorize(eCommerceConsts.Permissions.Addresses.NormalizationReview)]
    public Task<IReadOnlyList<ReviewWardDto>> GetReviewWardsAsync(string provinceCode)
        => Review.GetWardsAsync(provinceCode);

    /// <remarks>Quyết định là `virtual`: audit log của host đi qua interceptor, method không `virtual` không có dòng.</remarks>
    [Authorize(eCommerceConsts.Permissions.Addresses.NormalizationReview)]
    public virtual Task<AddressReviewDto> ConfirmAsync(ConfirmAddressReviewDto input)
        => Review.ConfirmAsync(input);

    [Authorize(eCommerceConsts.Permissions.Addresses.NormalizationReview)]
    public virtual Task<AddressReviewDto> RejectAsync(RejectAddressReviewDto input)
        => Review.RejectAsync(input);

    /// <summary>
    /// **Nạp file ánh xạ** (`ADDR-003-arch` §5.4). Idempotent theo **nội dung** (`SourceHash`): trùng lô
    /// `Applied` + metadata khớp ⇒ trả lô cũ; metadata khác ⇒ `0307`; file sai ⇒ `0306`; đích không dùng được
    /// ⇒ `0311`/`0001`/`0006` (`D-95` ⑥(5), BR-16). Lô bị chặn được ghi
    /// ở UoW riêng và commit trước khi NÉM. Khoá giữ tới **sau** commit của UoW áp lô.
    /// </summary>
    [Authorize(eCommerceConsts.Permissions.Addresses.UnitMappingImport)]
    public virtual async Task<UnitMappingImportDto> ImportUnitMappingsAsync(ImportUnitMappingsDto input)
    {
        ArgumentNullException.ThrowIfNull(input);

        using (CurrentTenant.Change(null))
        {
            await using var handle = await _khoa.TryAcquireAsync(
                AddressLockKeys.CatalogImport, TimeSpan.FromSeconds(5));

            if (handle is null)
            {
                throw new BusinessException(LockErrorCodes.KhongGianhDuocKhoa)
                    .WithData("khoa", AddressLockKeys.CatalogImport);
            }

            return await NapAsync(input);
        }
    }

    /// <summary>Dòng ánh xạ đang hiệu lực (và lịch sử khi `IncludeInactive`) — để điều tra ca `Partial`.</summary>
    [Authorize(eCommerceConsts.Permissions.Addresses.MappingView)]
    public async Task<PagedResultDto<AddressMappingDto>> GetMappingsAsync(GetAddressMappingsDto input)
    {
        ArgumentNullException.ThrowIfNull(input);

        using (CurrentTenant.Change(null))
        {
            var query = await _anhXa.GetQueryableAsync();

            if (!input.IncludeInactive)
            {
                query = query.Where(x => x.IsActive);
            }

            if (input.FromSchemaVersion is { } tuPhienBan)
            {
                query = query.Where(x => x.FromSchemaVersion == tuPhienBan);
            }

            if (input.ToSchemaVersion is { } denPhienBan)
            {
                query = query.Where(x => x.ToSchemaVersion == denPhienBan);
            }

            if (input.FromLevel is { } tuCap)
            {
                var cap = (AdministrativeLevel)tuCap;
                query = query.Where(x => x.FromLevel == cap);
            }

            if (!string.IsNullOrWhiteSpace(input.FromCode))
            {
                var ma = input.FromCode.Trim();
                query = query.Where(x => x.FromCode == ma);
            }

            var tong = await _anhXa.AsyncExecuter.CountAsync(query);

            var trang = await _anhXa.AsyncExecuter.ToListAsync(query
                .OrderBy(x => x.FromSchemaVersion)
                .ThenBy(x => x.FromLevel)
                .ThenBy(x => x.FromCode)
                .ThenByDescending(x => x.IsActive)
                .ThenBy(x => x.ToCode)
                .ThenBy(x => x.Id)
                .Skip(input.SkipCount)
                .Take(input.MaxResultCount));

            return new PagedResultDto<AddressMappingDto>(tong, trang.Select(Chuyen).ToList());
        }
    }

    /// <summary>Danh sách lô đã nạp, **gồm** lô bị từ chối; mới nhất trước. Chỉ metadata + số đếm + mã lỗi.</summary>
    [Authorize(eCommerceConsts.Permissions.Addresses.MappingView)]
    public async Task<PagedResultDto<UnitMappingImportDto>> GetUnitMappingImportsAsync(
        GetUnitMappingImportsInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        using (CurrentTenant.Change(null))
        {
            var query = await _lo.GetQueryableAsync();
            var tong = await _lo.AsyncExecuter.CountAsync(query);

            var trang = await _lo.AsyncExecuter.ToListAsync(query
                .OrderByDescending(x => x.ImportedAtUtc)
                .ThenByDescending(x => x.Id)
                .Skip(input.SkipCount)
                .Take(input.MaxResultCount));

            var ids = trang.Select(x => x.Id).ToList();
            var dongDaTat = (await _anhXa.GetQueryableAsync())
                .Where(x => !x.IsActive && ids.Contains(x.ImportId))
                .GroupBy(x => x.ImportId)
                .Select(g => new { ImportId = g.Key, So = g.Count() });

            var soTheoLo = (await _anhXa.AsyncExecuter.ToListAsync(dongDaTat))
                .ToDictionary(x => x.ImportId, x => x.So);

            return new PagedResultDto<UnitMappingImportDto>(
                tong, trang.Select(x => Chuyen(x, soTheoLo.GetValueOrDefault(x.Id))).ToList());
        }
    }

    // ──────────────────────────────────────────────────────────────────────────────────────────────

    private async Task<UnitMappingImportDto> NapAsync(ImportUnitMappingsDto input)
    {
        var importedAtUtc = _clock.Now;
        var importedBy = CurrentUser.Id is { } userId ? $"user:{userId}" : "user:unknown";
        var loiFile = new List<string>();

        var bytes = new byte[input.ContentBase64.Length];

        if (!Convert.TryFromBase64String(input.ContentBase64, bytes, out var soByte))
        {
            loiFile.Add("ContentBase64 không phải base64 hợp lệ.");
            bytes = System.Text.Encoding.UTF8.GetBytes(input.ContentBase64);
        }
        else
        {
            Array.Resize(ref bytes, soByte);
        }

        var bamFile = UnitMappingSourceHash.Bam(bytes);
        KetQuaDocFileAnhXa? doc = null;

        if (loiFile.Count == 0)
        {
            if (!string.Equals(input.FileSha256.Trim(), bamFile, StringComparison.OrdinalIgnoreCase))
            {
                loiFile.Add("FileSha256 không khớp nội dung file nhận được.");
            }

            doc = UnitMappingFileParser.Doc(bytes);
            loiFile.AddRange(doc.LoiMau);
        }

        if (input.EffectiveFrom == default)
        {
            loiFile.Add("Thiếu EffectiveFrom (ngày hiệu lực của lô).");
        }

        var thongTin = new ThongTinLoNap(
            input.SourceName,
            doc is { DocDuocHet: true } ? UnitMappingSourceHash.Tinh(doc.Dong) : bamFile,
            input.LegalBasis,
            input.EffectiveFrom,
            importedAtUtc,
            importedBy);

        if (loiFile.Count > 0)
        {
            await GhiLoTuChoiAsync(
                thongTin, ImportOutcome.RejectedInvalidFile, AddressErrorCodes.FileAnhXaKhongHopLe);

            throw new BusinessException(AddressErrorCodes.FileAnhXaKhongHopLe)
                .WithData("chiTiet", string.Join(
                    "; ", loiFile.Take(UnitMappingFileParser.SoMauLoiToiDa)));
        }

        try
        {
            return await ApDungHoacTraLoCuAsync(thongTin, doc!.Dong);
        }
        catch (BusinessException ex) when (ex.Code is AddressErrorCodes.DanhMucChuaNap
            or AddressErrorCodes.KhongTimThayDonVi
            or AddressErrorCodes.MaKhongHopLe
            or AddressErrorCodes.MaDaDong)
        {
            // Đích không dùng được: UoW áp lô đã bỏ (0 dòng), ghi lô từ chối rồi ném nguyên lỗi.
            await GhiLoTuChoiAsync(thongTin, ImportOutcome.RejectedInvalidFile, ex.Code!);
            throw;
        }
        catch (Exception ex) when (LaTrungHashLoDaAp(ex))
        {
            // Khoá mất tác dụng và lượt khác đã commit cùng file ⇒ đọc lại, trả đúng kết quả như tiền kiểm.
            Logger.LogWarning(ex, "Nạp ánh xạ đụng lô cùng SourceHash đã áp — đọc lại lô thắng.");

            return await ApDungHoacTraLoCuAsync(thongTin, doc!.Dong);
        }
    }

    private async Task<UnitMappingImportDto> ApDungHoacTraLoCuAsync(
        ThongTinLoNap thongTin,
        IReadOnlyList<DongFileAnhXa> dong)
    {
        using (var uow = _uow.Begin(requiresNew: true, isTransactional: true))
        {
            var loCu = await _importer.TimLoDaApAsync(thongTin.SourceHash);

            if (loCu is null)
            {
                var ketQua = await _importer.ApDungAsync(thongTin, dong);

                if (ketQua.CoThayDoi)
                {
                    await _bus.PublishAsync(
                        new AddressUnitMappingsImportedEto
                        {
                            ImportId = ketQua.Lo.Id,
                            FromSchemaVersion = [.. ketQua.FromSchemaVersionDoi],
                            ToSchemaVersion = [.. ketQua.ToSchemaVersionDoi]
                        },
                        useOutbox: true);
                }

                await uow.CompleteAsync();

                return Chuyen(ketQua.Lo, soDongKhongConHieuLuc: 0);
            }

            if (UnitMappingImporter.CungThongTin(loCu, thongTin))
            {
                var dto = Chuyen(loCu, await _importer.DemDongKhongConHieuLucAsync(loCu.Id));
                await uow.CompleteAsync();

                return dto;
            }
        }

        await GhiLoTuChoiAsync(
            thongTin, ImportOutcome.RejectedHashConflict, AddressErrorCodes.FileAnhXaTrungHashKhacMetadata);

        throw new BusinessException(AddressErrorCodes.FileAnhXaTrungHashKhacMetadata);
    }

    /// <summary>Dòng lô TỪ CHỐI nằm ở UoW riêng, commit TRƯỚC khi ném (khuôn `D-78`).</summary>
    private async Task GhiLoTuChoiAsync(ThongTinLoNap thongTin, ImportOutcome outcome, string errorCode)
    {
        using var uow = _uow.Begin(requiresNew: true, isTransactional: true);

        await _importer.GhiLoTuChoiAsync(thongTin, outcome, errorCode);
        await uow.CompleteAsync();

        Logger.LogWarning("Lô ánh xạ ĐVHC BỊ TỪ CHỐI (mã {Ma}). Không dòng ánh xạ nào thay đổi.", errorCode);
    }

    /// <summary>Vi phạm unique đúng tên index của lô `Applied` — không phụ thuộc trực tiếp Npgsql.</summary>
    private static bool LaTrungHashLoDaAp(Exception ex)
    {
        for (var e = (Exception?)ex; e is not null; e = e.InnerException)
        {
            if (e is DbException db
                && ViPhamRangBuocDb.LaViPhamDuyNhat(db.SqlState)
                && e.GetType().GetProperty("ConstraintName")?.GetValue(e) as string
                    == UnitMappingImport.TenIndexUniqueLoDaAp)
            {
                return true;
            }
        }

        return false;
    }

    private static UnitMappingImportDto Chuyen(UnitMappingImport lo, int soDongKhongConHieuLuc) => new()
    {
        Id = lo.Id,
        SourceName = lo.SourceName,
        SourceHash = lo.SourceHash,
        LegalBasis = lo.LegalBasis,
        EffectiveFrom = lo.EffectiveFrom,
        ImportedAtUtc = lo.ImportedAtUtc,
        ImportedBy = lo.ImportedBy,
        Outcome = lo.Outcome.ToString(),
        ErrorCode = lo.ErrorCode,
        SoNhomMoi = lo.SoNhomMoi,
        SoNhomThayThe = lo.SoNhomThayThe,
        SoNhomGiuNguyen = lo.SoNhomGiuNguyen,
        SoDongThem = lo.SoDongThem,
        SoDongNgungHieuLuc = lo.SoDongNgungHieuLuc,
        SoDongKhongConHieuLuc = soDongKhongConHieuLuc
    };

    private static AddressNormalizationResultDto Chuyen(AddressNormalizationResult x) => new()
    {
        Status = x.Status.ToString(),
        Normalized = x.Normalized,
        Candidates = [.. x.Candidates],
        ReasonCode = x.ReasonCode,
        SchemaVersion = x.SchemaVersion,
        MappingImportId = x.MappingImportId
    };

    private static AddressMappingDto Chuyen(UnitMapping x) => new()
    {
        Id = x.Id,
        ImportId = x.ImportId,
        FromSchemaVersion = x.FromSchemaVersion,
        ToSchemaVersion = x.ToSchemaVersion,
        FromLevel = (int)x.FromLevel,
        ToLevel = (int)x.ToLevel,
        FromCode = x.FromCode,
        ToCode = x.ToCode,
        MappingKind = x.MappingKind.ToString(),
        CoverageNote = x.CoverageNote,
        LegalBasis = x.LegalBasis,
        IsActive = x.IsActive,
        SupersededByImportId = x.SupersededByImportId
    };
}
