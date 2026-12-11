using System.Data.Common;
using System.Diagnostics;
using System.Text.Json;
using eCommerce.Kernel.Data;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.Address;

/// <summary>
/// **Chuẩn hoá một địa chỉ cũ về 2 cấp** (`ADDR-003` §3.1, `ADDR-003-arch` §5.1).
/// <para>
/// Mỗi lượt chạy trong UoW **riêng** đã commit trước khi trả về: địa chỉ + ledger + chuỗi tự do + outbox cùng
/// một transaction. Khoá ledger do server dựng từ nội dung ⇒ gửi lại cùng đầu vào trả kết quả của dòng đã có.
/// </para>
/// <para>
/// `Legacy*Code` là mã **3 cấp cũ** (schema v1). Soát lại địa chỉ đã 2 cấp là việc của job (`D-95` (f)).
/// </para>
/// </summary>
public class AddressNormalizer : IAddressNormalizer, ITransientDependency
{
    /// <summary>Mã sai dài hơn ngưỡng này không được chép vào ledger (không xoá được — BR-17).</summary>
    private const int DoDaiMaSaiToiDa = 16;

    private readonly IRepository<AddressNormalizationLedgerEntry, Guid> _soCai;
    private readonly IRepository<AddressNormalizationInputText, Guid> _chuoiTuDo;
    private readonly IRepository<UnitMapping, Guid> _anhXa;
    private readonly IRepository<AdministrativeUnit, Guid> _donVi;
    private readonly IRepository<Address, Guid> _diaChi;
    private readonly AddressDirectory _directory;
    private readonly IUnitOfWorkManager _uow;
    private readonly IDistributedEventBus _bus;
    private readonly ICurrentTenant _tenant;
    private readonly IClock _clock;
    private readonly IGuidGenerator _guid;

    public AddressNormalizer(
        IRepository<AddressNormalizationLedgerEntry, Guid> soCai,
        IRepository<AddressNormalizationInputText, Guid> chuoiTuDo,
        IRepository<UnitMapping, Guid> anhXa,
        IRepository<AdministrativeUnit, Guid> donVi,
        IRepository<Address, Guid> diaChi,
        AddressDirectory directory,
        IUnitOfWorkManager uow,
        IDistributedEventBus bus,
        ICurrentTenant tenant,
        IClock clock,
        IGuidGenerator guid)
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
        _clock = clock;
        _guid = guid;
    }

    public async Task<AddressNormalizationResult> NormalizeAsync(
        AddressInput input, AddressNormalizationMode mode, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var vao = ChuanHoaDauVao(input);
        var khoa = AddressNormalizationKeys.Normalize(_tenant.Id, input.SourceEntityId, vao.InputHash);
        BusinessException loiDauVao;

        try
        {
            using var uow = _uow.Begin(requiresNew: true, isTransactional: true);

            var daCo = await TimTheoKhoaAsync(khoa, ct);

            if (daCo is not null)
            {
                var cu = await DungTuSoAsync(daCo, mode, ct);
                await uow.CompleteAsync(ct);

                return cu;
            }

            var loi = KiemDinhDang(vao);
            IReadOnlyList<AdministrativeUnit> donViCu = [];

            if (loi is null)
            {
                (donViCu, loi) = await KiemDanhMucAsync(vao, ct);
            }

            if (loi is null)
            {
                var ketQua = await ChuanHoaMoiAsync(vao, khoa, donViCu, mode, ct);
                await uow.CompleteAsync(ct);

                return ketQua;
            }

            loiDauVao = loi;
        }
        catch (Exception ex) when (LaDuaGhi(ex))
        {
            // Lượt khác cùng đầu vào đã commit trước (transaction này đã bỏ): trả đúng kết quả của dòng thắng.
            // Không có dòng của khoá này ⇒ là va chạm khác ⇒ ném lại.
            using var doc = _uow.Begin(requiresNew: true, isTransactional: true);

            var thang = await TimTheoKhoaAsync(khoa, ct);

            if (thang is null)
            {
                throw;
            }

            var ketQua = await DungTuSoAsync(thang, mode, ct);
            await doc.CompleteAsync(ct);

            return ketQua;
        }

        await GhiDauVaoSaiAsync(vao, ct);

        throw loiDauVao;
    }

    /// <summary>2 cấp → 3 cấp thuộc lát **S6** (`ADDR-003-arch` §5.2) — chưa có, NÉM thay vì đoán.</summary>
    public Task<DiaChiSnapshotDto> ToThreeLevelAsync(DiaChiSnapshotDto address, CancellationToken ct = default)
        => throw new NotSupportedException("ADDR-003: ToThreeLevelAsync chưa được hiện thực (lát S6).");

    // ── Đầu vào ─────────────────────────────────────────────────────────────────────────────────────

    private sealed record DauVao(
        string SourceEntityType,
        Guid SourceEntityId,
        string? MaTinh,
        string? MaHuyen,
        string? MaXa,
        string? RawText,
        string? StreetLine,
        string InputHash)
    {
        public bool CoMa => MaTinh is not null || MaHuyen is not null || MaXa is not null;
    }

    private static DauVao ChuanHoaDauVao(AddressInput input)
    {
        var loaiNguon = input.SourceEntityType?.Trim();

        if (input.SourceEntityId == Guid.Empty
            || string.IsNullOrEmpty(loaiNguon)
            || loaiNguon.Length > AddressNormalizationLedgerEntry.DoDaiSourceEntityType)
        {
            throw new BusinessException(AddressErrorCodes.ThieuNoiDung)
                .WithData("lyDo", "Thiếu hoặc sai `sourceEntityType`/`sourceEntityId`.");
        }

        var (raw, street) = AddressInputNormalizer.ChuanHoaChuoiTuDo(input.RawText, input.StreetLine);

        var dauVao = new DauVao(
            loaiNguon,
            input.SourceEntityId,
            Ma(input.LegacyProvinceCode),
            Ma(input.LegacyDistrictCode),
            Ma(input.LegacyWardCode),
            raw,
            street,
            AddressInputNormalizer.TinhInputHash(
                input.LegacyProvinceCode, input.LegacyDistrictCode, input.LegacyWardCode, raw, street));

        if (!dauVao.CoMa && raw is null && street is null)
        {
            throw new BusinessException(AddressErrorCodes.ThieuNoiDung)
                .WithData("lyDo", "Cần mã đơn vị hành chính cũ hoặc chuỗi địa chỉ.");
        }

        return dauVao;

        static string? Ma(string? ma) => string.IsNullOrWhiteSpace(ma) ? null : ma.Trim();
    }

    /// <summary>Kiểm định dạng mã **thuần** — mã lỗi luôn là của lượt hiện tại (`0002`).</summary>
    private static BusinessException? KiemDinhDang(DauVao vao)
    {
        try
        {
            foreach (var (cap, ma) in CacMa(vao))
            {
                AdministrativeUnit.ChuanHoaMa(cap, ma);
            }

            return null;
        }
        catch (BusinessException ex)
        {
            return ex;
        }
    }

    /// <summary>Mã có trong đầu vào, xếp **cụ thể → rộng** (xã, huyện, tỉnh) — thứ tự tra nhóm của `D-464`.</summary>
    private static IEnumerable<(AdministrativeLevel Cap, string Ma)> CacMa(DauVao vao)
    {
        if (vao.MaXa is not null)
        {
            yield return (AdministrativeLevel.Xa, vao.MaXa);
        }

        if (vao.MaHuyen is not null)
        {
            yield return (AdministrativeLevel.QuanHuyen, vao.MaHuyen);
        }

        if (vao.MaTinh is not null)
        {
            yield return (AdministrativeLevel.Tinh, vao.MaTinh);
        }
    }

    /// <summary>
    /// Danh mục phải đã nạp (`0311`, BR-14) và mã cũ phải thuộc danh mục v1 (`0001`). Danh mục là dữ liệu host.
    /// </summary>
    private async Task<(IReadOnlyList<AdministrativeUnit> DonViCu, BusinessException? Loi)> KiemDanhMucAsync(
        DauVao vao, CancellationToken ct)
    {
        using (_tenant.Change(null))
        {
            var hienHanh = AdministrativeSchemaVersion.HienHanh.Version;

            if (!await _donVi.AnyAsync(x => x.SchemaVersion == hienHanh && x.IsActive, ct))
            {
                throw ChuaNapDanhMuc(hienHanh);
            }

            if (!vao.CoMa)
            {
                return ([], null);
            }

            var phienBanCu = AdministrativeSchemaVersion.V1.Version;
            var ma = CacMa(vao).Select(x => x.Ma).Distinct(StringComparer.Ordinal).ToList();
            var donViCu = await _donVi.GetListAsync(
                x => x.SchemaVersion == phienBanCu && ma.Contains(x.Code), cancellationToken: ct);

            foreach (var (cap, code) in CacMa(vao))
            {
                if (AdministrativeUnitResolver.ThuTra(donViCu, phienBanCu, cap, code) is not null)
                {
                    continue;
                }

                if (!await _donVi.AnyAsync(x => x.SchemaVersion == phienBanCu, ct))
                {
                    throw ChuaNapDanhMuc(phienBanCu);
                }

                return (donViCu, new BusinessException(AddressErrorCodes.KhongTimThayDonVi)
                    .WithData("schemaVersion", phienBanCu)
                    .WithData("level", cap.ToString())
                    .WithData("ma", code));
            }

            return (donViCu, null);
        }

        static BusinessException ChuaNapDanhMuc(int phienBan)
        {
            var loi = new BusinessException(AddressErrorCodes.DanhMucChuaNap);
            loi.WithData("schemaVersion", phienBan);
            return loi;
        }
    }

    // ── Đường ghi ───────────────────────────────────────────────────────────────────────────────────

    private async Task<AddressNormalizationResult> ChuanHoaMoiAsync(
        DauVao vao,
        string khoa,
        IReadOnlyList<AdministrativeUnit> donViCu,
        AddressNormalizationMode mode,
        CancellationToken ct)
    {
        var (phanGiai, donViDich) = await PhanGiaiAsync(vao, ct);

        // Fail-closed: chỉ `CreateReview` (khai tường minh) mới được mở review. `Strict` NÉM TRƯỚC mọi ghi.
        if (mode != AddressNormalizationMode.CreateReview)
        {
            phanGiai.BatBuocTuDong();
        }

        var hienHanh = AdministrativeSchemaVersion.HienHanh.Version;
        var ledgerId = _guid.Create();
        var banGhiChuoi = TaoBanGhiChuoi(ledgerId, vao);
        const LedgerMethod cach = LedgerMethod.Converted3To2;

        if (phanGiai.TuDong)
        {
            var dong = phanGiai.DongTuDong!;
            var xa = AdministrativeUnitResolver.TraTheoMa(donViDich, hienHanh, AdministrativeLevel.Xa, dong.ToCode);
            var tinh = AdministrativeUnitResolver.TraTheoMa(
                donViDich, hienHanh, AdministrativeLevel.Tinh, xa.ParentCode!);

            // Đường tự động không cần địa chỉ thô: chưa có nguồn thì tạo/lấy thẳng bản 2 cấp.
            var nguonCo = await _diaChi.FindAsync(vao.SourceEntityId, cancellationToken: ct);
            var ketQua = await _directory.GanKetQuaHaiCapAsync(
                nguonCo, tinh.Code, xa.Code, vao.StreetLine ?? nguonCo?.SoNhaDuong, ct);

            var banGhi = AddressNormalizationLedgerEntry.GhiChuanHoa(
                ledgerId,
                DungDauVaoSoCai(vao, khoa, vao.SourceEntityId, donViCu, banGhiChuoi is not null),
                cach,
                phanGiai.MappingImportId,
                tinh,
                xa,
                ketQua.AddressId);

            await ThemAsync(banGhi, banGhiChuoi, ct);
            await PhatThanhCongAsync(banGhi, nguonCo?.Id, ct);

            return new AddressNormalizationResult(
                AddressNormalizationStatus.Normalized, ketQua, [], null, hienHanh, banGhi.MappingImportId);
        }

        var nguon = await LayHoacTaoNguonAsync(vao, donViCu, ct);
        var dauVao = DungDauVaoSoCai(vao, khoa, nguon.Id, donViCu, banGhiChuoi is not null);
        var lyDo = phanGiai.LyDo!.Value;

        if (nguon.TrangThai == TrangThaiDiaChi.NghiNgo)
        {
            // Đã có review (đang chờ hoặc đã kết thúc) ⇒ không ghi thêm, không mở lại (`ADDR-003` §3.1 hàng 3).
            var dangCo = await TimReviewGanNhatAsync(nguon.Id, ct);

            if (dangCo is not null)
            {
                return await DungTuSoAsync(dangCo, mode, ct);
            }
        }
        else if (nguon.TrangThai is TrangThaiDiaChi.DaChuanHoa or TrangThaiDiaChi.DaXacMinh)
        {
            nguon.DanhDauNghiNgo($"ADDR-003:{lyDo}");
            await _diaChi.UpdateAsync(nguon, autoSave: true, cancellationToken: ct);
            await _directory.PhatSuKienThayDoiAsync(nguon);
        }

        var ungVien = phanGiai.UngVien.Select(AddressCandidateJson.Chuyen).ToList();

        var canXacNhan = AddressNormalizationLedgerEntry.GhiCanXacNhan(
            ledgerId,
            dauVao,
            cach,
            lyDo,
            AddressCandidateJson.Ghi(ungVien),
            phanGiai.MappingImportId,
            reviewDeadlineUtc: null);

        await ThemAsync(canXacNhan, banGhiChuoi, ct);
        await PhatThatBaiAsync(canXacNhan);

        return new AddressNormalizationResult(
            AddressNormalizationStatus.NeedsReview,
            null,
            ungVien,
            lyDo.ToString(),
            hienHanh,
            canXacNhan.MappingImportId);
    }

    /// <summary>
    /// Resolver một bước (`D-97`) trên các nhóm đọc trong **một** truy vấn; không có mã ⇒ gợi ý theo tên.
    /// Bảng ánh xạ + danh mục là dữ liệu host (`D-92`).
    /// </summary>
    private async Task<(KetQuaPhanGiai PhanGiai, IReadOnlyList<AdministrativeUnit> DonViDich)> PhanGiaiAsync(
        DauVao vao, CancellationToken ct)
    {
        using (_tenant.Change(null))
        {
            var hienHanh = AdministrativeSchemaVersion.HienHanh.Version;

            if (!vao.CoMa)
            {
                var tatCa = await _donVi.GetListAsync(
                    x => x.SchemaVersion == hienHanh && x.IsActive, cancellationToken: ct);
                var chuoi = string.Join(", ", new[] { vao.RawText, vao.StreetLine }.Where(x => x is not null));

                return (UnitMappingResolver.PhanGiaiTheoTen(chuoi, tatCa), tatCa);
            }

            var phienBanCu = AdministrativeSchemaVersion.V1.Version;
            var maXa = vao.MaXa;
            var maHuyen = vao.MaHuyen;
            var maTinh = vao.MaTinh;

            var dong = await _anhXa.GetListAsync(
                x => x.IsActive
                     && x.FromSchemaVersion == phienBanCu
                     && x.ToSchemaVersion == hienHanh
                     && ((x.FromLevel == AdministrativeLevel.Xa && x.FromCode == maXa)
                         || (x.FromLevel == AdministrativeLevel.QuanHuyen && x.FromCode == maHuyen)
                         || (x.FromLevel == AdministrativeLevel.Tinh && x.FromCode == maTinh)),
                cancellationToken: ct);

            var maDich = dong.Select(x => x.ToCode).Distinct(StringComparer.Ordinal).ToList();

            var donViDich = await _donVi.GetListAsync(
                x => x.SchemaVersion == hienHanh
                     && (maDich.Contains(x.Code) || x.Level == AdministrativeLevel.Tinh),
                cancellationToken: ct);

            var nhom = CacMa(vao)
                .Select(m => (IReadOnlyCollection<UnitMapping>)dong.Where(x => x.FromLevel == m.Cap).ToList())
                .ToList();

            return (UnitMappingResolver.PhanGiai(nhom, donViDich), donViDich);
        }
    }

    /// <summary>
    /// Ca chờ xác nhận luôn gắn một `Address` (`D-96` (1)): `SourceEntityId` đã là địa chỉ ⇒ dùng nó; chưa có
    /// ⇒ tạo (hoặc lấy) địa chỉ **thô**, và dòng sổ trỏ địa chỉ đó.
    /// </summary>
    private async Task<Address> LayHoacTaoNguonAsync(
        DauVao vao, IReadOnlyList<AdministrativeUnit> donViCu, CancellationToken ct)
    {
        var daCo = await _diaChi.FindAsync(vao.SourceEntityId, cancellationToken: ct);

        if (daCo is not null)
        {
            return daCo;
        }

        var chuTho = vao.RawText ?? string.Join(", ", new[]
        {
            vao.StreetLine,
            Ten(donViCu, AdministrativeLevel.Xa, vao.MaXa),
            Ten(donViCu, AdministrativeLevel.QuanHuyen, vao.MaHuyen),
            Ten(donViCu, AdministrativeLevel.Tinh, vao.MaTinh)
        }.Where(x => !string.IsNullOrWhiteSpace(x)));

        var (snapshot, vuaTao) = await _directory.TaoHoacLayVaBietAsync(
            new TaoDiaChiInput { DiaChiDayDuTho = chuTho }, ct);

        var diaChi = await _diaChi.GetAsync(snapshot.AddressId, cancellationToken: ct);

        if (vuaTao)
        {
            await _directory.PhatSuKienThayDoiAsync(diaChi);
        }

        return diaChi;
    }

    private async Task GhiDauVaoSaiAsync(DauVao vao, CancellationToken ct)
    {
        var khoa = AddressNormalizationKeys.NormalizeInvalid(_tenant.Id, vao.SourceEntityId, vao.InputHash);

        try
        {
            using var uow = _uow.Begin(requiresNew: true, isTransactional: true);

            if (await TimTheoKhoaAsync(khoa, ct) is null)
            {
                var ledgerId = _guid.Create();
                var banGhiChuoi = TaoBanGhiChuoi(ledgerId, vao);
                var banGhi = AddressNormalizationLedgerEntry.GhiDauVaoSai(
                    ledgerId,
                    DungDauVaoSoCai(vao, khoa, vao.SourceEntityId, [], banGhiChuoi is not null),
                    LedgerMethod.Converted3To2);

                await ThemAsync(banGhi, banGhiChuoi, ct);
                await PhatThatBaiAsync(banGhi);
            }

            await uow.CompleteAsync(ct);
        }
        catch (Exception ex) when (LaDuaGhi(ex))
        {
            using var doc = _uow.Begin(requiresNew: true, isTransactional: true);

            if (await TimTheoKhoaAsync(khoa, ct) is null)
            {
                throw;
            }

            await doc.CompleteAsync(ct);
        }
    }

    private AddressNormalizationInputText? TaoBanGhiChuoi(Guid ledgerId, DauVao vao)
        => AddressNormalizationInputText.TaoNeuCo(
            ledgerId, vao.RawText, vao.StreetLine, _clock.Now, _tenant.Id, _guid.Create());

    private DauVaoSoCai DungDauVaoSoCai(
        DauVao vao,
        string khoa,
        Guid sourceEntityId,
        IReadOnlyList<AdministrativeUnit> donViCu,
        bool coChuoiTuDo)
    {
        var snapshot = new AddressInputSnapshot(
            MaGhiDuoc(vao.MaTinh),
            Ten(donViCu, AdministrativeLevel.Tinh, vao.MaTinh),
            MaGhiDuoc(vao.MaHuyen),
            Ten(donViCu, AdministrativeLevel.QuanHuyen, vao.MaHuyen),
            MaGhiDuoc(vao.MaXa),
            Ten(donViCu, AdministrativeLevel.Xa, vao.MaXa));

        var correlationId = Activity.Current?.Id is { Length: <= AddressNormalizationLedgerEntry.DoDaiCorrelationId } id
            ? id
            : _guid.Create().ToString("N");

        return new DauVaoSoCai(
            _tenant.Id,
            khoa,
            vao.SourceEntityType,
            sourceEntityId,
            JsonSerializer.Serialize(snapshot),
            vao.InputHash,
            coChuoiTuDo,
            vao.CoMa ? AdministrativeSchemaVersion.V1.Version : null,
            AdministrativeSchemaVersion.HienHanh.Version,
            vao.MaTinh,
            vao.MaHuyen,
            vao.MaXa,
            _clock.Now,
            correlationId);

        // Ô mã nhận chữ tự do (client gửi rác) thì không chép vào sổ cái — sổ không xoá được (BR-17).
        static string? MaGhiDuoc(string? ma)
            => ma is { Length: <= DoDaiMaSaiToiDa } && ma.All(char.IsAsciiDigit) ? ma : null;
    }

    private static string? Ten(IReadOnlyList<AdministrativeUnit> donVi, AdministrativeLevel cap, string? ma)
        => ma is null ? null : donVi.FirstOrDefault(x => x.Level == cap && x.Code == ma)?.Name;

    private async Task ThemAsync(
        AddressNormalizationLedgerEntry banGhi,
        AddressNormalizationInputText? banGhiChuoi,
        CancellationToken ct)
    {
        await _soCai.InsertAsync(banGhi, cancellationToken: ct);

        if (banGhiChuoi is not null)
        {
            await _chuoiTuDo.InsertAsync(banGhiChuoi, cancellationToken: ct);
        }
    }

    // ── Sự kiện (thông báo, không PII) ──────────────────────────────────────────────────────────────

    private async Task PhatThanhCongAsync(AddressNormalizationLedgerEntry banGhi, Guid? nguonId, CancellationToken ct)
    {
        var ketQuaId = banGhi.ResultAddressId!.Value;
        var diaChi = await _diaChi.GetAsync(ketQuaId, cancellationToken: ct);

        await _bus.PublishAsync(
            new AddressNormalizedEto
            {
                TenantId = banGhi.TenantId,
                AggregateId = ketQuaId,
                AggregateVersion = diaChi.ConcurrencyStamp,
                SourceEntityType = banGhi.SourceEntityType,
                SourceEntityId = banGhi.SourceEntityId,
                ProvinceCode = banGhi.ToProvinceCode!,
                WardCode = banGhi.ToWardCode!,
                SchemaVersion = banGhi.ToSchemaVersion!.Value,
                MappingImportId = banGhi.MappingImportId,
                Method = banGhi.Method.ToString(),
                OldAddressId = ketQuaId == nguonId ? null : nguonId,
                NewAddressId = ketQuaId,
                LedgerId = banGhi.Id
            },
            onUnitOfWorkComplete: true,
            useOutbox: true);
    }

    private Task PhatThatBaiAsync(AddressNormalizationLedgerEntry banGhi)
        => _bus.PublishAsync(
            new AddressNormalizationFailedEto
            {
                TenantId = banGhi.TenantId,
                SourceEntityId = banGhi.SourceEntityId,
                Outcome = banGhi.Outcome.ToString(),
                ReasonCode = banGhi.ReasonCode?.ToString(),
                LedgerId = banGhi.Id
            },
            onUnitOfWorkComplete: true,
            useOutbox: true);

    // ── Đọc sổ ──────────────────────────────────────────────────────────────────────────────────────

    private Task<AddressNormalizationLedgerEntry?> TimTheoKhoaAsync(string khoa, CancellationToken ct)
        => _soCai.FindAsync(x => x.IdempotencyKey == khoa, cancellationToken: ct);

    private async Task<AddressNormalizationLedgerEntry?> TimReviewGanNhatAsync(Guid addressId, CancellationToken ct)
        => (await _soCai.GetListAsync(
                x => x.SourceEntityId == addressId && x.Outcome == LedgerOutcome.NeedsReview, cancellationToken: ct))
            .OrderByDescending(x => x.OccurredAtUtc)
            .ThenByDescending(x => x.Id)
            .FirstOrDefault();

    /// <summary>Kết quả của một dòng đã ghi — 0 ghi, 0 sự kiện. `Strict` vẫn NÉM với dòng chờ xác nhận.</summary>
    private async Task<AddressNormalizationResult> DungTuSoAsync(
        AddressNormalizationLedgerEntry banGhi, AddressNormalizationMode mode, CancellationToken ct)
    {
        switch (banGhi.Outcome)
        {
            case LedgerOutcome.Normalized:
                var diaChi = await _directory.TimTheoIdAsync(banGhi.ResultAddressId!.Value, ct)
                    ?? throw new BusinessException(AddressErrorCodes.KhongTimThayDiaChi)
                        .WithData("addressId", banGhi.ResultAddressId);

                return new AddressNormalizationResult(
                    AddressNormalizationStatus.Normalized,
                    diaChi,
                    [],
                    null,
                    banGhi.ToSchemaVersion,
                    banGhi.MappingImportId);

            case LedgerOutcome.NeedsReview:
                if (mode != AddressNormalizationMode.CreateReview)
                {
                    throw new BusinessException(AddressErrorCodes.KhongTuChuanHoaDuoc)
                        .WithData("reasonCode", banGhi.ReasonCode!.Value.ToString());
                }

                return new AddressNormalizationResult(
                    AddressNormalizationStatus.NeedsReview,
                    null,
                    AddressCandidateJson.Doc(banGhi.Candidates),
                    banGhi.ReasonCode?.ToString(),
                    banGhi.ToSchemaVersion,
                    banGhi.MappingImportId);

            default:
                throw new InvalidOperationException(
                    $"Khoá chuẩn hoá trỏ dòng sổ {banGhi.Id} có Outcome = {banGhi.Outcome}.");
        }
    }

    /// <summary>Va chạm với lượt ghi song song: unique hoặc concurrency — không phụ thuộc trực tiếp Npgsql.</summary>
    private static bool LaDuaGhi(Exception ex)
    {
        for (var e = (Exception?)ex; e is not null; e = e.InnerException)
        {
            if (e is AbpDbConcurrencyException
                || (e is DbException db && ViPhamRangBuocDb.LaViPhamDuyNhat(db.SqlState)))
            {
                return true;
            }
        }

        return false;
    }
}
