using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;
using Volo.Abp.Users;
using Volo.Abp.Validation;

namespace eCommerce.Address;

/// <summary>
/// **Hàng đợi xác nhận** của `ADDR-003` (§3.1 hàng 5/6, `ADDR-003-arch` §5.3). Trạng thái review **suy ra** từ
/// sổ cái: `Pending` = dòng `NeedsReview` mới nhất của địa chỉ và chưa có dòng nào kết thúc nó. Quyền nằm ở app
/// service gọi vào.
/// </summary>
public class AddressReviewService : ITransientDependency
{
    private const string Pending = "Pending";
    private const string Confirmed = "Confirmed";
    private const string Rejected = "Rejected";
    private const string Expired = "Expired";

    private readonly IRepository<AddressNormalizationLedgerEntry, Guid> _soCai;
    private readonly IRepository<AddressNormalizationInputText, Guid> _chuoiTuDo;
    private readonly IRepository<UnitMapping, Guid> _anhXa;
    private readonly IRepository<AdministrativeUnit, Guid> _donVi;
    private readonly IRepository<Address, Guid> _diaChi;
    private readonly AddressDirectory _directory;
    private readonly IUnitOfWorkManager _uow;
    private readonly IDistributedEventBus _bus;
    private readonly ICurrentTenant _tenant;
    private readonly ICurrentUser _nguoiDung;
    private readonly IClock _clock;
    private readonly IGuidGenerator _guid;
    private readonly ILogger<AddressReviewService> _log;

    public AddressReviewService(
        IRepository<AddressNormalizationLedgerEntry, Guid> soCai,
        IRepository<AddressNormalizationInputText, Guid> chuoiTuDo,
        IRepository<UnitMapping, Guid> anhXa,
        IRepository<AdministrativeUnit, Guid> donVi,
        IRepository<Address, Guid> diaChi,
        AddressDirectory directory,
        IUnitOfWorkManager uow,
        IDistributedEventBus bus,
        ICurrentTenant tenant,
        ICurrentUser nguoiDung,
        IClock clock,
        IGuidGenerator guid,
        ILogger<AddressReviewService> log)
    {
        _soCai = soCai;
        _chuoiTuDo = chuoiTuDo;
        _anhXa = anhXa;
        _donVi = donVi;
        _diaChi = diaChi;
        _directory = directory;
        _uow = uow;
        _bus = bus;
        _tenant = tenant;
        _nguoiDung = nguoiDung;
        _clock = clock;
        _guid = guid;
        _log = log;
    }

    // ── Đọc ─────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Mới nhất trước. `Status` bỏ trống = `Pending`; giá trị lạ ⇒ lỗi validation (không trả rỗng).</summary>
    public async Task<PagedResultDto<AddressReviewDto>> GetQueueAsync(GetAddressReviewQueueInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var tatCa = await _soCai.GetQueryableAsync();
        var query = LocTrangThai(tatCa, await _diaChi.GetQueryableAsync(), input.Status);

        if (!string.IsNullOrWhiteSpace(input.ReasonCode))
        {
            var lyDo = Enum.GetValues<ReasonCode>()
                .Cast<ReasonCode?>()
                .FirstOrDefault(x => string.Equals(x.ToString(), input.ReasonCode.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? throw LoiNhap("`ReasonCode` không hợp lệ.", nameof(input.ReasonCode));
            query = query.Where(x => x.ReasonCode == lyDo);
        }

        if (input.TuNgayUtc is { } tu)
        {
            var tuUtc = Utc(tu);
            query = query.Where(x => x.OccurredAtUtc >= tuUtc);
        }

        if (input.DenNgayUtc is { } den)
        {
            var denUtc = Utc(den);
            query = query.Where(x => x.OccurredAtUtc <= denUtc);
        }

        if (!string.IsNullOrWhiteSpace(input.SourceEntityType))
        {
            var loai = input.SourceEntityType.Trim();
            query = query.Where(x => x.SourceEntityType == loai);
        }

        var tong = await _soCai.AsyncExecuter.CountAsync(query);
        var trang = await _soCai.AsyncExecuter.ToListAsync(query
            .OrderByDescending(x => x.OccurredAtUtc)
            .ThenByDescending(x => x.Id)
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount));

        return new PagedResultDto<AddressReviewDto>(tong, await DungDtoAsync(trang));
    }

    public async Task<IReadOnlyList<AddressCandidateDto>> GetCandidatesAsync(Guid reviewLedgerId)
        => AddressCandidateJson.Doc((await DocDongCanXacNhanAsync(reviewLedgerId)).Candidates);

    /// <summary>Xã của danh mục hiện hành mà <see cref="ConfirmAsync"/> nhận dưới ứng viên cấp tỉnh (`D-482`).</summary>
    public async Task<IReadOnlyList<ReviewWardDto>> GetWardsAsync(string provinceCode)
    {
        if (string.IsNullOrWhiteSpace(provinceCode))
        {
            throw LoiNhap("Thiếu `provinceCode`.", nameof(provinceCode));
        }

        var maTinh = provinceCode.Trim();

        using (_tenant.Change(null))
        {
            var xa = await _donVi.GetListAsync(XaChonDuoc(AdministrativeSchemaVersion.HienHanh.Version, maTinh));

            return [.. xa
                .OrderBy(x => x.Name, StringComparer.Ordinal)
                .ThenBy(x => x.Code, StringComparer.Ordinal)
                .Select(x => new ReviewWardDto(x.Code, x.Name, maTinh))];
        }
    }

    /// <summary>
    /// Điều kiện "xã người xác nhận được chọn" (`D-458`) — **một** nguồn cho danh sách chọn và cho guard của
    /// <see cref="ConfirmAsync"/>.
    /// </summary>
    private static Expression<Func<AdministrativeUnit, bool>> XaChonDuoc(int phienBan, string maTinh)
        => x => x.SchemaVersion == phienBan
            && x.Level == AdministrativeLevel.Xa
            && x.IsActive
            && x.ParentCode == maTinh;

    // ── Quyết định ──────────────────────────────────────────────────────────────────────────────────

    public async Task<AddressReviewDto> ConfirmAsync(ConfirmAddressReviewDto input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var maXa = input.ChosenWardCode?.Trim() ?? string.Empty;
        var maTinh = string.IsNullOrWhiteSpace(input.ChosenProvinceCode) ? null : input.ChosenProvinceCode.Trim();
        var (_, soNhaNhap) = AddressInputNormalizer.ChuanHoaChuoiTuDo(null, input.StreetLine);

        return await QuyetDinhAsync(input.ReviewLedgerId, async review =>
        {
            var (xa, tinh) = await ChonDichAsync(review, maTinh, maXa);

            var nguon = await _diaChi.FindAsync(review.SourceEntityId)
                ?? throw new BusinessException(AddressErrorCodes.KhongTimThayDiaChi)
                    .WithData("addressId", review.SourceEntityId);

            // Số nhà: người xác nhận nhập → chuỗi của đầu vào gốc (nếu còn) → địa chỉ nguồn (`D-469`).
            var soNha = soNhaNhap;

            if (soNha is null)
            {
                var khoaChuoi = review.SourceLedgerId ?? review.Id;
                soNha = (await _chuoiTuDo.FindAsync(x => x.LedgerId == khoaChuoi))?.StreetLine;
            }

            // Phân loại theo trạng thái **hiện tại** của địa chỉ nguồn, không theo loại đầu vào.
            var ketQua = await _directory.GanKetQuaHaiCapAsync(nguon, tinh.Code, xa.Code, soNha ?? nguon.SoNhaDuong);
            var banGhi = GhiQuyetDinh(review, LedgerMethod.ManualConfirmed, tinh, xa, ketQua.AddressId, note: null);

            await _soCai.InsertAsync(banGhi);
            await AddressNormalizationNotices.ThanhCongAsync(
                _bus, banGhi, await _diaChi.GetAsync(ketQua.AddressId), nguon.Id);

            return banGhi;
        });
    }

    public async Task<AddressReviewDto> RejectAsync(RejectAddressReviewDto input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (string.IsNullOrWhiteSpace(input.Reason))
        {
            throw LoiNhap("Từ chối bắt buộc có lý do.", nameof(input.Reason));
        }

        return await QuyetDinhAsync(input.ReviewLedgerId, async review =>
        {
            var banGhi = GhiQuyetDinh(
                review, LedgerMethod.ManualRejected, null, null, null, note: input.Reason.Trim());

            await _soCai.InsertAsync(banGhi);
            await AddressNormalizationNotices.ThatBaiAsync(_bus, banGhi);

            return banGhi;
        });
    }

    /// <summary>
    /// Một transaction: kiểm `Pending` → quyết → ghi. Hàng rào chống quyết đôi là unique
    /// `Address:Review:{id}:Decision`: lượt thua nhận `0308` và không để lại gì.
    /// </summary>
    private async Task<AddressReviewDto> QuyetDinhAsync(
        Guid reviewLedgerId,
        Func<AddressNormalizationLedgerEntry, Task<AddressNormalizationLedgerEntry>> quyet)
    {
        try
        {
            using var uow = _uow.Begin(requiresNew: true, isTransactional: true);

            var review = await DocDongCanXacNhanAsync(reviewLedgerId);
            await BatBuocPendingAsync(review);

            var quyetDinh = await quyet(review);
            var dto = (await DungDtoAsync([review], quyetDinh))[0];

            await uow.CompleteAsync();

            return dto;
        }
        catch (Exception ex) when (AddressNormalizer.LaDuaGhi(ex))
        {
            using var doc = _uow.Begin(requiresNew: true, isTransactional: true);

            if (await TimQuyetDinhAsync(reviewLedgerId) is null)
            {
                throw;
            }

            throw new BusinessException(AddressErrorCodes.ReviewDaDuocXuLy);
        }
    }

    private async Task<AddressNormalizationLedgerEntry> DocDongCanXacNhanAsync(Guid reviewLedgerId)
    {
        var dong = await _soCai.FindAsync(x => x.Id == reviewLedgerId);

        return dong is { Outcome: LedgerOutcome.NeedsReview }
            ? dong
            : throw KhongConPending(reviewLedgerId, dong?.Outcome.ToString() ?? "KhongTonTai");
    }

    /// <summary>
    /// Đọc trước thấy review đã kết thúc hoặc đã bị dòng soát lại mới hơn thay ⇒ `0103` (`D-96` (2), `D-474`).
    /// `0308` chỉ dành cho lượt thua đua ghi (nhánh `LaDuaGhi` ở <see cref="QuyetDinhAsync"/>).
    /// </summary>
    private async Task BatBuocPendingAsync(AddressNormalizationLedgerEntry review)
    {
        if (await TimQuyetDinhAsync(review.Id) is { } ketThuc)
        {
            throw KhongConPending(review.Id, ketThuc.Method switch
            {
                LedgerMethod.ManualConfirmed => Confirmed,
                LedgerMethod.ManualRejected => Rejected,
                _ => Expired
            });
        }

        var moiNhat = (await _soCai.GetListAsync(
                x => x.SourceEntityId == review.SourceEntityId && x.Outcome == LedgerOutcome.NeedsReview))
            .OrderByDescending(x => x.OccurredAtUtc)
            .ThenByDescending(x => x.Id)
            .First();

        if (moiNhat.Id != review.Id)
        {
            throw KhongConPending(review.Id, "DaBiThayThe");
        }
    }

    private Task<AddressNormalizationLedgerEntry?> TimQuyetDinhAsync(Guid reviewLedgerId)
    {
        var khoa = AddressNormalizationKeys.ReviewDecision(reviewLedgerId);

        return _soCai.FindAsync(x => x.IdempotencyKey == khoa);
    }

    /// <summary>
    /// Thứ tự guard: ánh xạ đã đổi (`0312`) → ứng viên cấp xã (`D-458` (i)) → ứng viên cấp tỉnh + xã người chọn
    /// (ii) → `0309`. Danh mục và ánh xạ là dữ liệu host.
    /// </summary>
    private async Task<(AdministrativeUnit Xa, AdministrativeUnit Tinh)> ChonDichAsync(
        AddressNormalizationLedgerEntry review, string? maTinh, string maXa)
    {
        using (_tenant.Change(null))
        {
            var phienBan = review.ToSchemaVersion ?? AdministrativeSchemaVersion.HienHanh.Version;
            var tuAnhXa = review.ReasonCode != ReasonCode.NameOnlyInput;
            IReadOnlyList<UnitMapping> nhomHienTai = [];

            if (tuAnhXa)
            {
                var nhom = await AddressMappingGroups.DocAsync(
                    _anhXa,
                    review.FromSchemaVersion ?? AdministrativeSchemaVersion.V1.Version,
                    phienBan,
                    review.FromWardCode,
                    review.FromDistrictCode,
                    review.FromProvinceCode,
                    default);
                var viTri = UnitMappingResolver.ViTriNhomDuocChon(nhom);
                nhomHienTai = viTri < 0 ? [] : nhom[viTri].Where(x => x.IsActive).ToList();

                if (nhomHienTai.FirstOrDefault()?.ImportId != review.MappingImportId)
                {
                    throw new BusinessException(AddressErrorCodes.AnhXaDaThayDoiSauKhiMoReview);
                }
            }

            var ungVien = AddressCandidateJson.Doc(review.Candidates);
            var chon = ungVien.FirstOrDefault(
                           x => x.Level == 2 && x.WardCode == maXa && (maTinh is null || x.ProvinceCode == maTinh))
                       ?? (maTinh is null
                           ? null
                           : ungVien.FirstOrDefault(x => x.Level == 1 && x.ProvinceCode == maTinh));

            if (chon is null)
            {
                throw NgoaiDanhSach(maTinh, maXa);
            }

            var capDich = chon.Level == 2 ? AdministrativeLevel.Xa : AdministrativeLevel.Tinh;
            var maDich = chon.Level == 2 ? chon.WardCode : chon.ProvinceCode;

            if (tuAnhXa && !nhomHienTai.Any(x => x.ToLevel == capDich && x.ToCode == maDich))
            {
                throw new BusinessException(AddressErrorCodes.AnhXaDaThayDoiSauKhiMoReview);
            }

            var maTinhDich = chon.ProvinceCode;
            var donVi = await _donVi.GetListAsync(
                x => x.SchemaVersion == phienBan && (x.Code == maXa || x.Code == maTinhDich));
            var xa = donVi.FirstOrDefault(x => x.Level == AdministrativeLevel.Xa && x.Code == maXa);
            var tinh = donVi.FirstOrDefault(x => x.Level == AdministrativeLevel.Tinh && x.Code == maTinhDich);

            // Xã do người chọn dưới ứng viên cấp tỉnh phải đang mở và đúng tỉnh. Ứng viên cấp xã đã đóng đi tiếp
            // để cửa ghi địa chỉ NÉM `0006`.
            if (xa is null || tinh is null
                || (chon.Level == 1 && !XaChonDuoc(phienBan, maTinhDich).Compile()(xa)))
            {
                throw NgoaiDanhSach(maTinh, maXa);
            }

            return (xa, tinh);
        }
    }

    private AddressNormalizationLedgerEntry GhiQuyetDinh(
        AddressNormalizationLedgerEntry review,
        LedgerMethod cach,
        AdministrativeUnit? tinh,
        AdministrativeUnit? xa,
        Guid? ketQuaId,
        string? note)
        => AddressNormalizationLedgerEntry.GhiQuyetDinh(
            _guid.Create(),
            review,
            cach,
            _nguoiDung.Id,
            tinh,
            xa,
            ketQuaId,
            note,
            _clock.Now,
            AddressNormalizationNotices.CorrelationId(_guid));

    // ── Dựng DTO ────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// `Pending` còn đòi địa chỉ đang chờ chuẩn hoá (`D-96` (5)); lịch sử đã quyết thì không — địa chỉ thô được xác
    /// nhận đã rời trạng thái đó.
    /// </summary>
    private static IQueryable<AddressNormalizationLedgerEntry> LocTrangThai(
        IQueryable<AddressNormalizationLedgerEntry> tatCa, IQueryable<Address> diaChi, string? status)
    {
        var canXacNhan = tatCa.Where(x => x.Outcome == LedgerOutcome.NeedsReview);
        var trangThai = string.IsNullOrWhiteSpace(status) ? Pending : status.Trim();

        if (string.Equals(trangThai, Pending, StringComparison.OrdinalIgnoreCase))
        {
            return canXacNhan.Where(x =>
                diaChi.Any(a => a.Id == x.SourceEntityId
                                && (a.TrangThai == TrangThaiDiaChi.ChuaChuanHoa
                                    || a.TrangThai == TrangThaiDiaChi.NghiNgo))
                && !tatCa.Any(d => d.ReviewLedgerId == x.Id)
                && !tatCa.Any(m => m.SourceEntityId == x.SourceEntityId
                                   && m.Outcome == LedgerOutcome.NeedsReview
                                   && (m.OccurredAtUtc > x.OccurredAtUtc
                                       || (m.OccurredAtUtc == x.OccurredAtUtc && m.Id.CompareTo(x.Id) > 0))));
        }

        LedgerMethod cach;

        if (string.Equals(trangThai, Confirmed, StringComparison.OrdinalIgnoreCase))
        {
            cach = LedgerMethod.ManualConfirmed;
        }
        else if (string.Equals(trangThai, Rejected, StringComparison.OrdinalIgnoreCase))
        {
            cach = LedgerMethod.ManualRejected;
        }
        else if (string.Equals(trangThai, Expired, StringComparison.OrdinalIgnoreCase))
        {
            cach = LedgerMethod.DeadlineExpired;
        }
        else
        {
            throw LoiNhap("`Status` chỉ nhận Pending/Confirmed/Rejected/Expired.", nameof(status));
        }

        return canXacNhan.Where(x => tatCa.Any(d => d.ReviewLedgerId == x.Id && d.Method == cach));
    }

    /// <param name="vuaQuyet">Dòng quyết định chưa commit của lượt hiện tại — chưa đọc lại được từ DB.</param>
    private async Task<List<AddressReviewDto>> DungDtoAsync(
        IReadOnlyList<AddressNormalizationLedgerEntry> reviews,
        AddressNormalizationLedgerEntry? vuaQuyet = null)
    {
        if (reviews.Count == 0)
        {
            return [];
        }

        var ids = reviews.Select(x => x.Id).ToList();
        var khoaChuoi = reviews.Select(x => x.SourceLedgerId ?? x.Id).Distinct().ToList();
        var chuoi = (await _chuoiTuDo.GetListAsync(x => khoaChuoi.Contains(x.LedgerId)))
            .ToDictionary(x => x.LedgerId);
        var quyetDinh = vuaQuyet is null
            ? await _soCai.GetListAsync(x => x.ReviewLedgerId != null && ids.Contains(x.ReviewLedgerId.Value))
            : [vuaQuyet];
        var theoReview = quyetDinh.ToDictionary(x => x.ReviewLedgerId!.Value);
        var idNguon = reviews.Select(x => x.SourceEntityId).Distinct().ToList();
        var diaChiNguon = (await _diaChi.GetListAsync(x => idNguon.Contains(x.Id))).ToDictionary(x => x.Id);

        return reviews.Select(x =>
        {
            var ketThuc = theoReview.GetValueOrDefault(x.Id);
            var banGhiChuoi = chuoi.GetValueOrDefault(x.SourceLedgerId ?? x.Id);
            var nguon = diaChiNguon.GetValueOrDefault(x.SourceEntityId);

            if (banGhiChuoi is not null && !x.HasFreeText)
            {
                _log.LogWarning(
                    "Dòng sổ {LedgerId} ghi không có chuỗi tự do nhưng có bản ghi chuỗi (dòng gốc {SourceLedgerId}).",
                    x.Id, x.SourceLedgerId);
            }

            return new AddressReviewDto
            {
                ReviewLedgerId = x.Id,
                SourceEntityType = x.SourceEntityType,
                SourceEntityId = x.SourceEntityId,
                Status = ketThuc?.Method switch
                {
                    null => Pending,
                    LedgerMethod.ManualConfirmed => Confirmed,
                    LedgerMethod.ManualRejected => Rejected,
                    _ => Expired
                },
                ReasonCode = x.ReasonCode?.ToString(),
                OccurredAtUtc = x.OccurredAtUtc,
                ReviewDeadlineUtc = x.ReviewDeadlineUtc,
                InputSnapshot = JsonSerializer.Deserialize<AddressInputSnapshot>(x.InputSnapshot)!,
                RawText = banGhiChuoi?.RawText,
                StreetLine = banGhiChuoi?.StreetLine,
                TrangThaiChuoiTuDo = banGhiChuoi is not null ? "CoChuoi" : x.HasFreeText ? "DaXoa" : "KhongCo",
                TrangThaiDiaChiNguon = nguon?.TrangThai.ToString(),
                CanNhapSoNhaDuong = AddressDirectory.ThieuSoNhaKhiChuanHoaTaiCho(
                    nguon?.TrangThai, banGhiChuoi?.StreetLine ?? nguon?.SoNhaDuong),
                Candidates = [.. AddressCandidateJson.Doc(x.Candidates)],
                ResultAddressId = ketThuc?.ResultAddressId
            };
        }).ToList();
    }

    // ── Lỗi ─────────────────────────────────────────────────────────────────────────────────────────

    private static DateTime Utc(DateTime luc)
        => luc.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(luc, DateTimeKind.Utc)
            : luc.ToUniversalTime();

    private static AbpValidationException LoiNhap(string thongDiep, string truong)
        => new(thongDiep, [new ValidationResult(thongDiep, [truong])]);

    private static BusinessException KhongConPending(Guid reviewLedgerId, string tu)
        => new BusinessException(AddressErrorCodes.ChuyenTrangThaiKhongHopLe)
            .WithData("id", reviewLedgerId)
            .WithData("tu", tu);

    private static BusinessException NgoaiDanhSach(string? maTinh, string maXa)
        => new BusinessException(AddressErrorCodes.UngVienNgoaiDanhSach)
            .WithData("tinhCode", maTinh ?? string.Empty)
            .WithData("xaCode", maXa);
}
