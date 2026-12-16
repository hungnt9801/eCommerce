using System.Text.Json;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace eCommerce.Address;

/// <summary>Phần đầu vào của dòng sổ **do đường chuẩn hoá ghi** (dòng tự mang đầu vào, `D-453`).</summary>
/// <param name="InputSnapshot">JSON của `AddressInputSnapshot` — chỉ mã + tên cũ, **không** chuỗi tự do.</param>
public sealed record DauVaoSoCai(
    Guid? TenantId,
    string IdempotencyKey,
    string SourceEntityType,
    Guid SourceEntityId,
    string InputSnapshot,
    string InputHash,
    bool HasFreeText,
    int? FromSchemaVersion,
    int? ToSchemaVersion,
    string? FromProvinceCode,
    string? FromDistrictCode,
    string? FromWardCode,
    DateTime OccurredAtUtc,
    string CorrelationId);

/// <summary>
/// **Sổ cái chuẩn hoá địa chỉ — APPEND-ONLY** (`ADDR-003` §5.2, BR-08, bảng `AddrNormalizationLedger`):
/// 0 setter public, 0 method đổi trạng thái; chỉ tạo qua factory theo loại dòng.
/// </summary>
public class AddressNormalizationLedgerEntry : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public const int DoDaiIdempotencyKey = 256;
    public const int DoDaiSourceEntityType = 32;
    public const int DoDaiCorrelationId = 128;
    public const int DoDaiNote = 2048;
    public const int DoDaiInputHash = 64;
    public const int DoDaiMa = 5;

    private static readonly HashSet<string> KhoaSnapshotChoPhep = new(StringComparer.OrdinalIgnoreCase)
    {
        "LegacyProvinceCode", "LegacyProvinceName",
        "LegacyDistrictCode", "LegacyDistrictName",
        "LegacyWardCode", "LegacyWardName"
    };

    public Guid? TenantId { get; private set; }

    public string IdempotencyKey { get; private set; } = default!;

    public string SourceEntityType { get; private set; } = default!;

    public Guid SourceEntityId { get; private set; }

    public string InputSnapshot { get; private set; } = default!;

    public string? InputHash { get; private set; }

    public LedgerOutcome Outcome { get; private set; }

    public LedgerMethod Method { get; private set; }

    public int? FromSchemaVersion { get; private set; }

    public int? ToSchemaVersion { get; private set; }

    public Guid? MappingImportId { get; private set; }

    public ReasonCode? ReasonCode { get; private set; }

    public string? Candidates { get; private set; }

    public DateTime? ReviewDeadlineUtc { get; private set; }

    public Guid? ReviewLedgerId { get; private set; }

    public Guid? SourceLedgerId { get; private set; }

    public bool HasFreeText { get; private set; }

    public Guid? ActorUserId { get; private set; }

    public Guid? ResultAddressId { get; private set; }

    public string? FromProvinceCode { get; private set; }

    public string? FromDistrictCode { get; private set; }

    public string? FromWardCode { get; private set; }

    public string? ToProvinceCode { get; private set; }

    public string? ToWardCode { get; private set; }

    public DateTime OccurredAtUtc { get; private set; }

    public string CorrelationId { get; private set; } = default!;

    public string? Note { get; private set; }

    protected AddressNormalizationLedgerEntry()
    {
    }

    /// <summary>
    /// Chuẩn hoá **tự động** thành công. Đích là cửa ghi cuối: đã đóng ⇒ NÉM `0006` (BR-16).
    /// </summary>
    public static AddressNormalizationLedgerEntry GhiChuanHoa(
        Guid id,
        DauVaoSoCai dauVao,
        LedgerMethod method,
        Guid? mappingImportId,
        AdministrativeUnit tinhDich,
        AdministrativeUnit xaDich,
        Guid resultAddressId)
    {
        if (method is not (LedgerMethod.Converted3To2 or LedgerMethod.AlreadyTwoLevel))
        {
            throw new ArgumentOutOfRangeException(nameof(method), method, "Đường tự động chỉ có hai cách.");
        }

        KiemDich(tinhDich, xaDich);

        var dong = TuDauVao(id, dauVao, LedgerOutcome.Normalized, method);
        dong.MappingImportId = mappingImportId;
        dong.ToSchemaVersion = xaDich.SchemaVersion;
        dong.ToProvinceCode = tinhDich.Code;
        dong.ToWardCode = xaDich.Code;
        dong.ResultAddressId = NormalizationGuards.KhacRong(resultAddressId, nameof(resultAddressId));
        return dong;
    }

    /// <summary>Ca mơ hồ do đường chuẩn hoá ghi — mở review (BR-07).</summary>
    /// <param name="candidates">JSON danh sách ứng viên; được phép `[]`.</param>
    public static AddressNormalizationLedgerEntry GhiCanXacNhan(
        Guid id,
        DauVaoSoCai dauVao,
        LedgerMethod method,
        ReasonCode reasonCode,
        string candidates,
        Guid? mappingImportId,
        DateTime? reviewDeadlineUtc)
    {
        NormalizationGuards.DaDinhNghia(reasonCode, nameof(reasonCode));

        if (reasonCode == eCommerce.Address.ReasonCode.MappingSuperseded)
        {
            throw new ArgumentOutOfRangeException(nameof(reasonCode), reasonCode, "Chỉ job soát lại ghi lý do này.");
        }

        var dong = TuDauVao(id, dauVao, LedgerOutcome.NeedsReview, method);
        dong.ReasonCode = reasonCode;
        dong.Candidates = NormalizationGuards.BatBuoc(candidates, nameof(candidates), int.MaxValue);
        dong.MappingImportId = reasonCode == eCommerce.Address.ReasonCode.NameOnlyInput ? null : mappingImportId;
        dong.ReviewDeadlineUtc = Utc(reviewDeadlineUtc);
        return dong;
    }

    /// <summary>
    /// Đầu vào sai định dạng/không thuộc phiên bản. Mã sai **không** vào cột `From*` (chỉ còn trong snapshot).
    /// </summary>
    public static AddressNormalizationLedgerEntry GhiDauVaoSai(Guid id, DauVaoSoCai dauVao, LedgerMethod method)
    {
        ArgumentNullException.ThrowIfNull(dauVao);

        var sach = dauVao with
        {
            FromProvinceCode = MaHopLeHoacNull(dauVao.FromProvinceCode, AdministrativeLevel.Tinh),
            FromDistrictCode = MaHopLeHoacNull(dauVao.FromDistrictCode, AdministrativeLevel.QuanHuyen),
            FromWardCode = MaHopLeHoacNull(dauVao.FromWardCode, AdministrativeLevel.Xa)
        };

        return TuDauVao(id, sach, LedgerOutcome.InvalidInput, method);
    }

    /// <summary>
    /// Dòng **soát lại** sau lô ánh xạ mới (§3.1 hàng 7): chép đầu vào của dòng gốc, trỏ dòng đầu (`D-453`).
    /// </summary>
    /// <param name="tuMaKetQua">Vế (2): `From*` lấy từ mã **kết quả** của dòng gốc; vế (1)/(3): từ `From*`.</param>
    /// <param name="mappingImportId">Lô đang soát lại — dựng khoá `ReNormalize` (một dòng mỗi lô + địa chỉ).</param>
    /// <param name="loSinhUngVien">
    /// Lô của các dòng ánh xạ đã sinh `Candidates` khi khác lô đang soát (nhóm được tra thuộc lô khác);
    /// bỏ trống = `mappingImportId`. Ghi vào `MappingImportId` vì guard xác nhận so cột này với nhóm hiệu lực.
    /// </param>
    public static AddressNormalizationLedgerEntry GhiSoatLai(
        Guid id,
        AddressNormalizationLedgerEntry dongGoc,
        bool tuMaKetQua,
        Guid addressId,
        Guid mappingImportId,
        string candidates,
        DateTime? reviewDeadlineUtc,
        DateTime occurredAtUtc,
        string correlationId,
        Guid? loSinhUngVien = null)
    {
        ArgumentNullException.ThrowIfNull(dongGoc);

        var hopLe = dongGoc.Outcome == LedgerOutcome.Normalized
            || (!tuMaKetQua && dongGoc.Outcome == LedgerOutcome.NeedsReview);

        if (!hopLe)
        {
            throw new BusinessException(AddressErrorCodes.ChuyenTrangThaiKhongHopLe)
                .WithData("from", dongGoc.Outcome.ToString())
                .WithData("to", nameof(eCommerce.Address.ReasonCode.MappingSuperseded));
        }

        var tuPhienBan = tuMaKetQua ? dongGoc.ToSchemaVersion : dongGoc.FromSchemaVersion;
        var dong = ChepTuGoc(id, dongGoc, occurredAtUtc, correlationId);

        dong.IdempotencyKey = AddressNormalizationKeys.ReNormalize(
            NormalizationGuards.KhacRong(mappingImportId, nameof(mappingImportId)),
            NormalizationGuards.KhacRong(addressId, nameof(addressId)));
        dong.SourceEntityId = addressId;
        dong.InputHash = dongGoc.InputHash;
        dong.Outcome = LedgerOutcome.NeedsReview;
        dong.Method = tuPhienBan == AdministrativeSchemaVersion.HienHanh.Version
            ? LedgerMethod.AlreadyTwoLevel
            : LedgerMethod.Converted3To2;
        dong.ReasonCode = eCommerce.Address.ReasonCode.MappingSuperseded;
        dong.Candidates = NormalizationGuards.BatBuoc(candidates, nameof(candidates), int.MaxValue);
        dong.MappingImportId = loSinhUngVien ?? mappingImportId;
        dong.ReviewDeadlineUtc = Utc(reviewDeadlineUtc);
        dong.FromSchemaVersion = tuPhienBan;
        dong.FromProvinceCode = tuMaKetQua ? dongGoc.ToProvinceCode : dongGoc.FromProvinceCode;
        dong.FromDistrictCode = tuMaKetQua ? null : dongGoc.FromDistrictCode;
        dong.FromWardCode = tuMaKetQua ? dongGoc.ToWardCode : dongGoc.FromWardCode;
        return dong;
    }

    /// <summary>
    /// Dòng **quyết định** kết thúc một review (§3.1 hàng 5/6). `MappingImportId` luôn chép từ dòng `NeedsReview`
    /// (thiếu thì job soát lại không thấy địa chỉ đã xác nhận — `ADDR-003-arch` §5.3).
    /// </summary>
    public static AddressNormalizationLedgerEntry GhiQuyetDinh(
        Guid id,
        AddressNormalizationLedgerEntry dongCanXacNhan,
        LedgerMethod method,
        Guid? actorUserId,
        AdministrativeUnit? tinhDich,
        AdministrativeUnit? xaDich,
        Guid? resultAddressId,
        string? note,
        DateTime occurredAtUtc,
        string correlationId)
    {
        ArgumentNullException.ThrowIfNull(dongCanXacNhan);

        if (dongCanXacNhan.Outcome != LedgerOutcome.NeedsReview)
        {
            throw new BusinessException(AddressErrorCodes.ChuyenTrangThaiKhongHopLe)
                .WithData("from", dongCanXacNhan.Outcome.ToString())
                .WithData("to", method.ToString());
        }

        if (method is not (LedgerMethod.ManualConfirmed or LedgerMethod.ManualRejected or LedgerMethod.DeadlineExpired))
        {
            throw new ArgumentOutOfRangeException(nameof(method), method, "Không phải một quyết định review.");
        }

        var xacNhan = method == LedgerMethod.ManualConfirmed;
        var dong = ChepTuGoc(id, dongCanXacNhan, occurredAtUtc, correlationId);

        dong.IdempotencyKey = AddressNormalizationKeys.ReviewDecision(dongCanXacNhan.Id);
        dong.SourceEntityId = dongCanXacNhan.SourceEntityId;
        dong.InputHash = null;
        dong.Outcome = xacNhan ? LedgerOutcome.Normalized : LedgerOutcome.Unresolvable;
        dong.Method = method;
        dong.ReviewLedgerId = dongCanXacNhan.Id;
        dong.MappingImportId = dongCanXacNhan.MappingImportId;
        dong.FromSchemaVersion = dongCanXacNhan.FromSchemaVersion;
        dong.FromProvinceCode = dongCanXacNhan.FromProvinceCode;
        dong.FromDistrictCode = dongCanXacNhan.FromDistrictCode;
        dong.FromWardCode = dongCanXacNhan.FromWardCode;
        dong.ActorUserId = method == LedgerMethod.DeadlineExpired
            ? actorUserId
            : NormalizationGuards.KhacRong(actorUserId ?? Guid.Empty, nameof(actorUserId));

        // Từ chối bắt buộc có lý do (`D-96` (4)).
        dong.Note = method == LedgerMethod.ManualRejected
            ? NormalizationGuards.BatBuoc(note, nameof(note), DoDaiNote)
            : NormalizationGuards.TuyChon(note, nameof(note), DoDaiNote);

        if (!xacNhan)
        {
            dong.ToSchemaVersion = dongCanXacNhan.ToSchemaVersion;
            return dong;
        }

        ArgumentNullException.ThrowIfNull(tinhDich);
        ArgumentNullException.ThrowIfNull(xaDich);
        KiemDich(tinhDich, xaDich);
        dong.ToSchemaVersion = xaDich.SchemaVersion;
        dong.ToProvinceCode = tinhDich.Code;
        dong.ToWardCode = xaDich.Code;
        dong.ResultAddressId = NormalizationGuards.KhacRong(resultAddressId ?? Guid.Empty, nameof(resultAddressId));
        return dong;
    }

    private static AddressNormalizationLedgerEntry TuDauVao(
        Guid id,
        DauVaoSoCai dauVao,
        LedgerOutcome outcome,
        LedgerMethod method)
    {
        ArgumentNullException.ThrowIfNull(dauVao);

        var dong = new AddressNormalizationLedgerEntry
        {
            Id = NormalizationGuards.KhacRong(id, nameof(id)),
            TenantId = dauVao.TenantId,
            IdempotencyKey = NormalizationGuards.BatBuoc(
                dauVao.IdempotencyKey, nameof(dauVao.IdempotencyKey), DoDaiIdempotencyKey),
            SourceEntityType = NormalizationGuards.BatBuoc(
                dauVao.SourceEntityType, nameof(dauVao.SourceEntityType), DoDaiSourceEntityType),
            SourceEntityId = NormalizationGuards.KhacRong(dauVao.SourceEntityId, nameof(dauVao.SourceEntityId)),
            InputSnapshot = KiemSnapshot(dauVao.InputSnapshot),
            InputHash = NormalizationGuards.Sha256Hex(dauVao.InputHash, nameof(dauVao.InputHash)),
            HasFreeText = dauVao.HasFreeText,
            Outcome = outcome,
            Method = NormalizationGuards.DaDinhNghia(method, nameof(method)),
            FromSchemaVersion = PhienBan(dauVao.FromSchemaVersion),
            ToSchemaVersion = PhienBan(dauVao.ToSchemaVersion),
            FromProvinceCode = Ma(dauVao.FromProvinceCode, AdministrativeLevel.Tinh),
            FromDistrictCode = Ma(dauVao.FromDistrictCode, AdministrativeLevel.QuanHuyen),
            FromWardCode = Ma(dauVao.FromWardCode, AdministrativeLevel.Xa),
            OccurredAtUtc = NormalizationGuards.Utc(dauVao.OccurredAtUtc),
            CorrelationId = NormalizationGuards.BatBuoc(
                dauVao.CorrelationId, nameof(dauVao.CorrelationId), DoDaiCorrelationId)
        };

        // `D-557`: kiểm SAU `Ma(...)` (và sau bước lọc mã sai của `GhiDauVaoSai`), cùng nghĩa CHECK DB `D-556`.
        if (CoMaThieuPhienBan(dong.FromSchemaVersion, dong.FromProvinceCode, dong.FromDistrictCode, dong.FromWardCode))
        {
            throw new ArgumentException("Có mã nguồn thì phải có FromSchemaVersion.", nameof(dauVao));
        }

        return dong;
    }

    /// <summary>
    /// Vị từ dùng chung cho hai vế `From*`/`To*` (cùng nghĩa `CK_AddrNormalizationLedger_FromCodeHasSchemaVersion` /
    /// `…_ToCodeHasSchemaVersion`): có ít nhất một mã mà phiên bản cùng vế là `null`. Vế `To*` chỉ truyền 2 mã (không huyện).
    /// </summary>
    private static bool CoMaThieuPhienBan(int? phienBan, params string?[] cacMa)
        => phienBan is null && cacMa.Any(m => m is not null);

    /// <summary>Dòng chép đầu vào: `SourceLedgerId` luôn trỏ dòng **đầu** mang đầu vào, một bước (`D-453`).</summary>
    private static AddressNormalizationLedgerEntry ChepTuGoc(
        Guid id,
        AddressNormalizationLedgerEntry goc,
        DateTime occurredAtUtc,
        string correlationId)
        => new()
        {
            Id = NormalizationGuards.KhacRong(id, nameof(id)),
            TenantId = goc.TenantId,
            SourceEntityType = goc.SourceEntityType,
            InputSnapshot = goc.InputSnapshot,
            HasFreeText = goc.HasFreeText,
            SourceLedgerId = goc.SourceLedgerId ?? goc.Id,
            OccurredAtUtc = NormalizationGuards.Utc(occurredAtUtc),
            CorrelationId = NormalizationGuards.BatBuoc(correlationId, nameof(correlationId), DoDaiCorrelationId)
        };

    private static void KiemDich(AdministrativeUnit tinh, AdministrativeUnit xa)
    {
        ArgumentNullException.ThrowIfNull(tinh);
        ArgumentNullException.ThrowIfNull(xa);

        var hienHanh = AdministrativeSchemaVersion.HienHanh.Version;

        if (tinh.Level != AdministrativeLevel.Tinh || xa.Level != AdministrativeLevel.Xa
            || tinh.SchemaVersion != hienHanh || xa.SchemaVersion != hienHanh)
        {
            throw new BusinessException(AddressErrorCodes.KhongTimThayDonVi)
                .WithData("lyDo", "đích phải là tỉnh + xã của phiên bản hiện hành");
        }

        if (!string.Equals(xa.ParentCode, tinh.Code, StringComparison.Ordinal))
        {
            throw new BusinessException(AddressErrorCodes.XaKhongThuocTinh)
                .WithData("tinhCode", tinh.Code)
                .WithData("xaCode", xa.Code);
        }

        if (!tinh.IsActive || !xa.IsActive)
        {
            throw new BusinessException(AddressErrorCodes.MaDaDong)
                .WithData("code", xa.IsActive ? tinh.Code : xa.Code);
        }
    }

    /// <summary>Hàng rào PII: ledger không xoá được ⇒ snapshot chỉ nhận đúng 6 khoá cho phép (BR-17).</summary>
    private static string KiemSnapshot(string snapshot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(snapshot);

        using var json = JsonDocument.Parse(snapshot);

        if (json.RootElement.ValueKind != JsonValueKind.Object
            || json.RootElement.EnumerateObject().Any(p => !KhoaSnapshotChoPhep.Contains(p.Name)
                || p.Value.ValueKind is not (JsonValueKind.String or JsonValueKind.Null)))
        {
            throw new ArgumentException("InputSnapshot chỉ được chứa mã + tên đơn vị cũ.", nameof(snapshot));
        }

        return snapshot;
    }

    private static int? PhienBan(int? value) => value is { } v ? NormalizationGuards.PhienBan(v) : null;

    private static DateTime? Utc(DateTime? value) => value is { } v ? NormalizationGuards.Utc(v) : null;

    private static string? Ma(string? ma, AdministrativeLevel level)
        => string.IsNullOrWhiteSpace(ma) ? null : AdministrativeUnit.ChuanHoaMa(level, ma);

    private static string? MaHopLeHoacNull(string? ma, AdministrativeLevel level)
    {
        var sach = ma?.Trim();

        return sach is not null
            && sach.Length == AdministrativeSchemaVersion.DoDaiMa(level)
            && sach.All(char.IsAsciiDigit)
                ? sach
                : null;
    }
}
