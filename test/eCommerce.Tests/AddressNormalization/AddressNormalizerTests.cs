using System.Reflection;
using eCommerce.Address;
using eCommerce.Address.Events;
using eCommerce.Messaging.Idempotency;
using eCommerce.Tests.AddressSync.HaTang;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Guids;

namespace eCommerce.Tests.AddressNormalization;

/// <summary>
/// `ADDR-003` lát **S4** (unit) — `AddressNormalizer` + `NormalizeAsync` trên repo/UoW/bus giả: TC-02, TC-07,
/// TC-25, TC-34, TC-35, `D-464`, đầu vào sai (BR-02/07/09/10/11/13/14). Đường ghi `Address` mới (INSERT thô
/// `ON CONFLICT`) cần PostgreSQL thật ⇒ nằm ở `eCommerce.IntegrationTests/AddressNormalizationTests.cs`;
/// ở đây địa chỉ nguồn được gieo sẵn.
/// </summary>
public partial class AddressNormalizerTests
{
    private sealed class GuidGia : IGuidGenerator
    {
        public Guid Create() => Guid.NewGuid();
    }

    private sealed class BoChuanHoa
    {
        public UowManagerGia Uow { get; } = new();
        public RepoDiaChiGia<AddressNormalizationLedgerEntry> SoCai { get; }
        public RepoDiaChiGia<AddressNormalizationInputText> Chuoi { get; }
        public RepoDiaChiGia<UnitMapping> AnhXa { get; }
        public RepoDiaChiGia<AdministrativeUnit> DonVi { get; }
        public RepoDiaChiGia<eCommerce.Address.Address> DiaChi { get; }
        public EventBusGia Bus { get; } = new();
        public NguoiDungDiaChiGia NguoiDung { get; } = new();
        public AddressDirectory Directory { get; }
        public AddressNormalizer Sut { get; }

        public BoChuanHoa()
        {
            SoCai = new() { UowManager = Uow };
            Chuoi = new() { UowManager = Uow };
            AnhXa = new() { UowManager = Uow };
            DonVi = new() { UowManager = Uow };
            DiaChi = new() { UowManager = Uow };

            var tenant = new TenantDiaChiGia();
            Directory = new AddressDirectory(DiaChi, DonVi, tenant, NguoiDung, Bus);
            Sut = new AddressNormalizer(
                SoCai, Chuoi, AnhXa, DonVi, DiaChi, Directory, Uow, Bus, tenant,
                new DongHoDiaChiGia(new DateTime(2026, 12, 11, 8, 0, 0, DateTimeKind.Utc)), new GuidGia());

            foreach (var donVi in DanhMucCu().Concat(DanhMucMoi()))
            {
                DonVi.Them(donVi);
            }
        }

        public int SoLanGhi
            => SoCai.SoLanChen + Chuoi.SoLanChen + DiaChi.SoLanChen + SoCai.SoLanSua + DiaChi.SoLanSua;

        public IReadOnlyList<AddressNormalizationLedgerEntry> Dong => SoCai.TatCa.ToList();

        public void Map(params UnitMapping[] dong)
        {
            foreach (var d in dong)
            {
                AnhXa.Them(d);
            }
        }

        public eCommerce.Address.Address GieoDiaChiTho(Guid? id = null)
        {
            var diaChi = eCommerce.Address.Address.TaoTuDiaChiTho(
                "địa chỉ thô " + Guid.NewGuid().ToString("N"), NguonTaoDiaChi.Web, id: id ?? Guid.NewGuid());
            DiaChi.Them(diaChi);
            return diaChi;
        }

        public eCommerce.Address.Address GieoDiaChiDaChuanHoa()
        {
            var diaChi = eCommerce.Address.Address.TaoDaChuanHoa(
                AdministrativeSchemaVersion.V1, "01", "001", "00001", "1 Phố QA", "1 Phố QA, X, H, T",
                NguonTaoDiaChi.Web, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), id: Guid.NewGuid());
            DiaChi.Them(diaChi);
            return diaChi;
        }
    }

    private static IEnumerable<AdministrativeUnit> DanhMucCu()
    {
        AdministrativeUnit Cu(AdministrativeLevel cap, string ma, string ten, string? cha = null)
            => AdministrativeUnit.TaoMoi(AdministrativeSchemaVersion.V1, cap, ma, ten, cha);

        return
        [
            Cu(AdministrativeLevel.Tinh, "01", "Tỉnh Cũ"),
            Cu(AdministrativeLevel.QuanHuyen, "001", "Huyện Cũ", "01"),
            Cu(AdministrativeLevel.Xa, "00001", "Xã Cũ Một", "001"),
            Cu(AdministrativeLevel.Xa, "00002", "Xã Cũ Hai", "001")
        ];
    }

    private static IEnumerable<AdministrativeUnit> DanhMucMoi()
    {
        var dong = DuLieu.DonVi(AdministrativeLevel.Xa, "40001", "Xã Đã Đóng", "01");
        dong.Dong();

        return
        [
            DuLieu.DonVi(AdministrativeLevel.Tinh, "01", "Tỉnh Mới"),
            DuLieu.DonVi(AdministrativeLevel.Xa, "20001", "Phường Đích Một", "01"),
            DuLieu.DonVi(AdministrativeLevel.Xa, "20002", "Phường Đích Hai", "01"),
            dong
        ];
    }

    private static AddressInput DauVao(
        Guid? source = null, string? xa = "00001", string? huyen = null, string? tinh = null, string? raw = null,
        string? street = null)
        => new(raw, tinh, huyen, xa, street, "khoa", "QaSource", source ?? Guid.NewGuid());

    private static async Task<BusinessException> NemAsync(
        BoChuanHoa bo, AddressInput vao, AddressNormalizationMode mode = AddressNormalizationMode.CreateReview)
        => await Assert.ThrowsAsync<BusinessException>(() => bo.Sut.NormalizeAsync(vao, mode));

    // ══ TC-07 — `Strict` NÉM, 0 ghi, 0 sự kiện (BR-11; D-98 ⑥(1)) ══

    public static TheoryData<ReasonCode, string> MoiReasonCodeVaNguon()
    {
        var ra = new TheoryData<ReasonCode, string>();

        foreach (var lyDo in Enum.GetValues<ReasonCode>().Where(x => x != ReasonCode.MappingSuperseded))
        {
            foreach (var nguon in new[] { "chua-co", "tho", "da-chuan-hoa" })
            {
                ra.Add(lyDo, nguon);
            }
        }

        return ra;
    }

    private static AddressInput DungCa(BoChuanHoa bo, ReasonCode lyDo, Guid source)
    {
        var lo = Guid.NewGuid();

        switch (lyDo)
        {
            case ReasonCode.NoMapping:
                break;
            case ReasonCode.MultipleCandidates:
                bo.Map(DuLieu.Xa("00001", "20001", lo: lo), DuLieu.Xa("00001", "20002", lo: lo));
                break;
            case ReasonCode.PartialMapping:
                bo.Map(
                    DuLieu.Xa("00001", "20001", MappingKind.Partial, lo),
                    DuLieu.Xa("00001", "20002", MappingKind.Partial, lo));
                break;
            case ReasonCode.TargetClosed:
                bo.Map(DuLieu.Xa("00001", "40001", lo: lo));
                break;
            case ReasonCode.NameOnlyInput:
                return DauVao(source, xa: null, raw: "số 5, phường đích một, tỉnh mới");
            default:
                // `ReasonCode` mới mà chưa dựng ca ⇒ ĐỎ, không bỏ qua.
                throw new InvalidOperationException($"Chưa có ca dựng cho {lyDo}.");
        }

        return DauVao(source);
    }

    [Theory]
    [MemberData(nameof(MoiReasonCodeVaNguon))]
    public async Task TC07_BR011_Strict_nem_0302_dung_ly_do_va_khong_ghi_gi(ReasonCode lyDo, string loaiNguon)
    {
        var bo = new BoChuanHoa();
        var nguon = loaiNguon switch
        {
            "tho" => bo.GieoDiaChiTho(),
            "da-chuan-hoa" => bo.GieoDiaChiDaChuanHoa(),
            _ => null
        };
        var trangThaiTruoc = nguon?.TrangThai;
        var vao = DungCa(bo, lyDo, nguon?.Id ?? Guid.NewGuid());

        var strict = await NemAsync(bo, vao, AddressNormalizationMode.Strict);
        var macDinh = await NemAsync(bo, vao, default);

        Assert.All(new[] { strict, macDinh }, ex =>
        {
            Assert.Equal(AddressErrorCodes.KhongTuChuanHoaDuoc, ex.Code);
            Assert.Equal(lyDo.ToString(), ex.Data["reasonCode"]);
        });
        Assert.Equal(0, bo.SoLanGhi);
        Assert.Empty(bo.Bus.DaPhat);
        Assert.Equal(trangThaiTruoc, nguon?.TrangThai);

        // Đối chứng: cùng ca, `CreateReview` trên nguồn có sẵn thì CÓ ghi — phép đo ở trên không rỗng.
        if (nguon is not null)
        {
            var kq = await bo.Sut.NormalizeAsync(vao, AddressNormalizationMode.CreateReview);

            Assert.Equal(AddressNormalizationStatus.NeedsReview, kq.Status);
            Assert.Equal(lyDo.ToString(), kq.ReasonCode);
            Assert.Single(bo.Dong);
            Assert.Single(bo.Bus.DaPhat, x => x.DuLieu is AddressNormalizationFailedEto);
        }
    }

    [Fact]
    public async Task BR010_gui_lai_cung_dau_vao_tra_dong_cu_va_Strict_van_nem_0302()
    {
        var bo = new BoChuanHoa();
        var vao = DauVao(bo.GieoDiaChiTho().Id);
        var lo = Guid.NewGuid();
        bo.Map(DuLieu.Xa("00001", "20001", lo: lo), DuLieu.Xa("00001", "20002", lo: lo));

        var lan1 = await bo.Sut.NormalizeAsync(vao, AddressNormalizationMode.CreateReview);
        var (soGhi, soEto) = (bo.SoLanGhi, bo.Bus.DaPhat.Count);
        var lan2 = await bo.Sut.NormalizeAsync(vao, AddressNormalizationMode.CreateReview);
        var ex = await NemAsync(bo, vao, AddressNormalizationMode.Strict);

        Assert.Equal(lan1.Candidates, lan2.Candidates);
        Assert.Equal((lan1.Status, lan1.ReasonCode, lan1.MappingImportId),
            (lan2.Status, lan2.ReasonCode, lan2.MappingImportId));
        Assert.Equal(lo, lan2.MappingImportId);
        Assert.Equal(AddressErrorCodes.KhongTuChuanHoaDuoc, ex.Code);
        Assert.Equal((soGhi, soEto), (bo.SoLanGhi, bo.Bus.DaPhat.Count));
        Assert.Equal(
            AddressNormalizationKeys.Normalize(null, vao.SourceEntityId, Assert.Single(bo.Dong).InputHash!),
            bo.Dong[0].IdempotencyKey);
    }

    // ══ D-464 — thứ tự nhóm, lùi cấp, đích cấp tỉnh (BR-06) ══

    [Fact]
    public async Task BR006_D464_dich_duy_nhat_cap_tinh_thi_NeedsReview_NoMapping_mot_ung_vien_Level_1()
    {
        var bo = new BoChuanHoa();
        var dong = DuLieu.Tinh("01", "01");
        bo.Map(dong);
        var vao = DauVao(bo.GieoDiaChiTho().Id, xa: null, tinh: "01");

        var kq = await bo.Sut.NormalizeAsync(vao, AddressNormalizationMode.CreateReview);

        Assert.Equal((AddressNormalizationStatus.NeedsReview, "NoMapping", (Guid?)dong.ImportId),
            (kq.Status, kq.ReasonCode, kq.MappingImportId));
        var uv = Assert.Single(kq.Candidates);
        Assert.Equal((1, "01", (string?)null), (uv.Level, uv.ProvinceCode, uv.WardCode));
        Assert.Null(kq.Normalized);
    }

    [Theory]
    [InlineData(false)]   // xã không có dòng nào
    [InlineData(true)]    // xã chỉ còn dòng đã ngưng hiệu lực ⇒ coi như 0 dòng
    public async Task BR006_D464_lui_ve_cap_huyen_thi_khong_tu_dong(bool xaCoDongNgung)
    {
        var bo = new BoChuanHoa();
        var huyen = DuLieu.Dong(AdministrativeLevel.QuanHuyen, "001", AdministrativeLevel.Xa, "20001");
        bo.Map(huyen);

        if (xaCoDongNgung)
        {
            var cu = DuLieu.Xa("00001", "20002");
            cu.NgungHieuLuc(Guid.NewGuid());
            bo.Map(cu);
        }

        var nguon = bo.GieoDiaChiTho();
        var vao = DauVao(nguon.Id, huyen: "001", tinh: "01");

        var strict = await NemAsync(bo, vao, AddressNormalizationMode.Strict);
        var kq = await bo.Sut.NormalizeAsync(vao, AddressNormalizationMode.CreateReview);

        Assert.Equal("NoMapping", strict.Data["reasonCode"]);
        Assert.Equal((AddressNormalizationStatus.NeedsReview, "NoMapping", (Guid?)huyen.ImportId),
            (kq.Status, kq.ReasonCode, kq.MappingImportId));
        Assert.Equal("20001", Assert.Single(kq.Candidates).WardCode);
        Assert.Equal(TrangThaiDiaChi.ChuaChuanHoa, nguon.TrangThai);
    }

    [Fact]
    public async Task BR006_D464_nhom_cu_the_mo_ho_thi_khong_lui_va_khong_hop_nhom()
    {
        var bo = new BoChuanHoa();
        var lo = Guid.NewGuid();
        bo.Map(
            DuLieu.Xa("00001", "20001", MappingKind.Partial, lo),
            DuLieu.Dong(AdministrativeLevel.QuanHuyen, "001", AdministrativeLevel.Xa, "20002"),
            DuLieu.Tinh("01", "01"));
        var vao = DauVao(bo.GieoDiaChiTho().Id, huyen: "001", tinh: "01");

        var kq = await bo.Sut.NormalizeAsync(vao, AddressNormalizationMode.CreateReview);

        Assert.Equal(("PartialMapping", (Guid?)lo), (kq.ReasonCode, kq.MappingImportId));
        Assert.Equal("20001", Assert.Single(kq.Candidates).WardCode);
    }

    // ══ Đầu vào sai (BR-09, BR-10, BR-14) ══

    [Theory]
    [InlineData("khong-noi-dung")]
    [InlineData("khong-source-id")]
    [InlineData("khong-source-type")]
    [InlineData("source-type-qua-dai")]
    public async Task BR009_dau_vao_thieu_thi_NEM_0105_va_khong_ghi(string kieu)
    {
        var bo = new BoChuanHoa();
        var vao = kieu switch
        {
            "khong-noi-dung" => DauVao(xa: " ", raw: "  ", street: ""),
            "khong-source-id" => DauVao(Guid.Empty),
            "khong-source-type" => DauVao() with { SourceEntityType = " " },
            _ => DauVao() with { SourceEntityType = new string('x', 33) }
        };

        var ex = await NemAsync(bo, vao);

        Assert.Equal(AddressErrorCodes.ThieuNoiDung, ex.Code);
        Assert.Equal(0, bo.SoLanGhi);
        Assert.Empty(bo.Bus.DaPhat);
    }

    [Theory]
    [InlineData("ABCDE", AddressErrorCodes.MaKhongHopLe)]
    [InlineData("99998", AddressErrorCodes.KhongTimThayDonVi)]
    public async Task BR010_ma_sai_thi_NEM_va_chi_MOT_dong_InvalidInput_du_gui_lai(string ma, string maLoi)
    {
        var bo = new BoChuanHoa();
        var vao = DauVao(xa: ma);

        var lan1 = await NemAsync(bo, vao);
        var lan2 = await NemAsync(bo, vao, AddressNormalizationMode.Strict);

        Assert.Equal((maLoi, maLoi), (lan1.Code, lan2.Code));
        var dong = Assert.Single(bo.Dong);
        Assert.Equal(LedgerOutcome.InvalidInput, dong.Outcome);
        Assert.Equal(
            AddressNormalizationKeys.NormalizeInvalid(null, vao.SourceEntityId, dong.InputHash!), dong.IdempotencyKey);
        Assert.Single(bo.Bus.DaPhat, x => x.DuLieu is AddressNormalizationFailedEto);
        Assert.Equal(0, bo.DiaChi.SoLanChen);
    }

    [Theory]
    [InlineData(2)]   // danh mục hiện hành rỗng
    [InlineData(1)]   // danh mục cũ rỗng, đầu vào có mã
    public async Task BR014_danh_muc_chua_nap_thi_NEM_0311_va_khong_ghi(int phienBanThieu)
    {
        var bo = new BoChuanHoa();
        var khac = new RepoDiaChiGia<AdministrativeUnit>();

        foreach (var x in bo.DonVi.TatCa.Where(x => x.SchemaVersion != phienBanThieu))
        {
            khac.Them(x);
        }

        var sut = new AddressNormalizer(
            bo.SoCai, bo.Chuoi, bo.AnhXa, khac, bo.DiaChi, bo.Directory, bo.Uow, bo.Bus, new TenantDiaChiGia(),
            new DongHoDiaChiGia(DateTime.UtcNow), new GuidGia());

        var ex = await Assert.ThrowsAsync<BusinessException>(
            () => sut.NormalizeAsync(DauVao(), AddressNormalizationMode.CreateReview));

        Assert.Equal(AddressErrorCodes.DanhMucChuaNap, ex.Code);
        Assert.Equal(phienBanThieu, ex.Data["schemaVersion"]);
        Assert.Equal(0, bo.SoLanGhi);
        Assert.Empty(bo.Bus.DaPhat);
    }

    // ══ TC-02 — không có mã ĐVHC thiếu phiên bản (BR-02) ══

    [Fact]
    public void TC02_BR002_moi_entity_mang_ma_DVHC_deu_co_SchemaVersion()
    {
        var maDonVi = new System.Text.RegularExpressions.Regex(
            "^((From|To|Legacy)?(Province|District|Ward)Code|(Tinh|Huyen|Xa)Code|(From|To)Code)$");
        var coMa = typeof(UnitMapping).Assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && typeof(IEntity).IsAssignableFrom(t))
            .Where(t => t.GetProperties().Any(p => maDonVi.IsMatch(p.Name)))
            .ToList();

        // Đối chứng: phép quét thấy đúng ba entity của `ADDR-003` mang mã.
        Assert.Contains(typeof(eCommerce.Address.Address), coMa);
        Assert.Contains(typeof(UnitMapping), coMa);
        Assert.Contains(typeof(AddressNormalizationLedgerEntry), coMa);
        Assert.All(coMa, t => Assert.True(
            t.GetProperties().Any(p => p.Name.EndsWith("SchemaVersion", StringComparison.Ordinal)),
            $"{t.Name} mang mã ĐVHC mà không có SchemaVersion."));

        Assert.Equal(typeof(int), typeof(eCommerce.Address.Address).GetProperty("SchemaVersion")!.PropertyType);
        Assert.Equal(typeof(int), typeof(UnitMapping).GetProperty("FromSchemaVersion")!.PropertyType);
        Assert.Equal(typeof(int), typeof(UnitMapping).GetProperty("ToSchemaVersion")!.PropertyType);
        Assert.Equal(typeof(int), typeof(DiaChiSnapshotDto).GetProperty("SchemaVersion")!.PropertyType);
    }

    [Fact]
    public async Task TC02_BR002_moi_dong_so_cai_co_ma_deu_kem_phien_ban()
    {
        var bo = new BoChuanHoa();
        bo.Map(DuLieu.Xa("00001", "20001"));

        await bo.Sut.NormalizeAsync(
            DauVao(bo.GieoDiaChiTho().Id, street: "1 Phố QA"), AddressNormalizationMode.CreateReview);
        await bo.Sut.NormalizeAsync(
            DauVao(bo.GieoDiaChiTho().Id, xa: "00002"), AddressNormalizationMode.CreateReview);
        await NemAsync(bo, DauVao(xa: "99998"));

        Assert.Equal(3, bo.Dong.Count);
        Assert.All(bo.Dong, d =>
        {
            Assert.Equal(1, d.FromSchemaVersion);
            Assert.Equal(2, d.ToSchemaVersion);
        });
    }

    // ══ TC-25 — địa chỉ đã `DaChuanHoa` là snapshot bất biến (BR-01) ══

    private static object?[] CotDiaLy(eCommerce.Address.Address a)
        =>
        [
            a.SchemaVersion, a.TinhCode, a.HuyenCode, a.XaCode, a.SoNhaDuong, a.DiaChiDayDu, a.ContentHash,
            a.NormalizedAtUtc
        ];

    [Fact]
    public async Task TC25_BR001_chuan_hoa_lan_hai_bi_0102_va_cot_dia_ly_khong_doi()
    {
        var bo = new BoChuanHoa();
        var diaChi = bo.GieoDiaChiDaChuanHoa();
        var truoc = CotDiaLy(diaChi);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => bo.Directory.ApplyNormalizationAsync(
            diaChi.Id, new ChuanHoaInput { TinhCode = "01", XaCode = "20001" }));

        Assert.Equal(AddressErrorCodes.DaCoNoiDungDiaLy, ex.Code);
        Assert.Equal(truoc, CotDiaLy(diaChi));
        Assert.Equal(0, bo.DiaChi.SoLanSua);
        Assert.Empty(bo.Bus.DaPhat);

        // Ca mơ hồ trên nguồn đã có mã: chỉ đổi trạng thái, nội dung địa lý giữ nguyên.
        await bo.Sut.NormalizeAsync(DauVao(diaChi.Id), AddressNormalizationMode.CreateReview);

        Assert.Equal(TrangThaiDiaChi.NghiNgo, diaChi.TrangThai);
        Assert.Equal(truoc, CotDiaLy(diaChi));
    }

    // ══ TC-35 — một cửa ghi `ApplyNormalizationAsync` (BR-13, BR-11; D-99) ══

    [Fact]
    public void TC35_BR013_cong_noi_bo_dung_3_method_va_khong_sinh_route()
    {
        Assert.Equal(
            ["TaoHoacLayAsync", "TimNhieuTheoIdAsync", "TimTheoIdAsync"],
            typeof(IAddressDirectory).GetMethods().Select(m => m.Name).Order(StringComparer.Ordinal));
        Assert.False(typeof(IRemoteService).IsAssignableFrom(typeof(AddressDirectory)));
        Assert.False(typeof(IApplicationService).IsAssignableFrom(typeof(AddressDirectory)));
        Assert.Equal(
            eCommerceConsts.Permissions.Addresses.Manage,
            Assert.Single(typeof(AddressAppService).GetMethod(nameof(AddressAppService.ChuanHoaLaiAsync))!
                .GetCustomAttributes<AuthorizeAttribute>()).Policy);
    }

    [Theory]
    [InlineData(false)]   // gọi thẳng, không CurrentUser
    [InlineData(true)]    // qua `ChuanHoaLaiAsync`
    public async Task TC35_BR011_ApplyNormalization_dung_mot_AddressChangedEto_lan_hai_0102(bool quaAppService)
    {
        var bo = new BoChuanHoa();
        bo.NguoiDung.Id = quaAppService ? bo.NguoiDung.Id : null;
        var diaChi = bo.GieoDiaChiTho();
        var app = new AddressAppService(bo.Directory, bo.DiaChi);
        var vao = new ChuanHoaInput { TinhCode = "01", XaCode = "20001" };

        Task Chay() => quaAppService
            ? app.ChuanHoaLaiAsync(diaChi.Id, vao)
            : bo.Directory.ApplyNormalizationAsync(diaChi.Id, vao);

        await Chay();
        var ex = await Assert.ThrowsAsync<BusinessException>(Chay);

        Assert.Equal(TrangThaiDiaChi.DaChuanHoa, diaChi.TrangThai);
        Assert.Equal(AddressErrorCodes.DaCoNoiDungDiaLy, ex.Code);
        Assert.IsType<AddressChangedEto>(Assert.Single(bo.Bus.DaPhat).DuLieu);
    }

    // ══ TC-34 — HTTP luôn `CreateReview`, chống trùng theo header (BR-07, BR-10, BR-13; D-98) ══

    private sealed class NormalizerGia : IAddressNormalizer
    {
        public List<(AddressInput Vao, AddressNormalizationMode Mode)> DaGoi { get; } = [];

        public Task<AddressNormalizationResult> NormalizeAsync(
            AddressInput input, AddressNormalizationMode mode, CancellationToken ct = default)
        {
            DaGoi.Add((input, mode));
            return Task.FromResult(new AddressNormalizationResult(
                AddressNormalizationStatus.NeedsReview, null, [], "NoMapping", 2, null));
        }

        public Task<DiaChiSnapshotDto> ToThreeLevelAsync(DiaChiSnapshotDto address, CancellationToken ct = default)
            => throw new NotSupportedException();
    }

    private sealed class HeaderGia : IAddressIdempotencyKeyAccessor
    {
        public string? GiaTri { get; set; }

        public string? LayIdempotencyKey() => GiaTri;
    }

    private static (AddressNormalizationAppService Sut, NormalizerGia Normalizer, HeaderGia Header) DungApp()
    {
        var normalizer = new NormalizerGia();
        var header = new HeaderGia { GiaTri = "h-1" };
        var guard = new IdempotencyGuard(
            new InMemoryIdempotencyStore(), new KhoaPhanTanGia(), new DongHoDiaChiGia(DateTime.UtcNow));
        var sut = new AddressNormalizationAppService(
            null!, null!, null!, null!, null!, null!, null!, normalizer, guard, header);

        return (sut, normalizer, header);
    }

    private static NormalizeAddressDto Dto(string raw = "địa chỉ") => new()
    {
        RawText = raw,
        SourceEntityType = "QaSource",
        SourceEntityId = Guid.Parse("22222222-2222-2222-2222-222222222222")
    };

    [Fact]
    public void TC34_BR007_DTO_khong_co_mode_va_method_co_quyen_rieng()
    {
        Assert.DoesNotContain(
            typeof(NormalizeAddressDto).GetProperties(),
            p => p.PropertyType == typeof(AddressNormalizationMode)
                || p.PropertyType == typeof(AddressNormalizationMode?)
                || p.Name.Contains("Mode", StringComparison.OrdinalIgnoreCase));
        Assert.NotEmpty(typeof(AddressNormalizationAppService).GetCustomAttributes<AuthorizeAttribute>());
        Assert.Contains(
            typeof(AddressNormalizationAppService)
                .GetMethod(nameof(AddressNormalizationAppService.NormalizeAsync))!
                .GetCustomAttributes<AuthorizeAttribute>(),
            a => a.Policy == eCommerceConsts.Permissions.Addresses.NormalizationExecute);
    }

    [Fact]
    public async Task TC34_BR007_app_service_luon_CreateReview_va_BR010_cung_header_khong_chay_lai()
    {
        var (sut, normalizer, _) = DungApp();

        var lan1 = await sut.NormalizeAsync(Dto());
        var lan2 = await sut.NormalizeAsync(Dto());

        var goi = Assert.Single(normalizer.DaGoi);
        Assert.Equal(AddressNormalizationMode.CreateReview, goi.Mode);
        Assert.Equal("h-1", goi.Vao.IdempotencyKey);
        Assert.Equal(("NeedsReview", "NoMapping"), (lan1.Status, lan1.ReasonCode));
        Assert.Equal(("NeedsReview", "NoMapping"), (lan2.Status, lan2.ReasonCode));
    }

    [Fact]
    public async Task TC34_BR010_cung_header_khac_noi_dung_thi_NEM_ma_cua_guard()
    {
        var (sut, normalizer, _) = DungApp();
        await sut.NormalizeAsync(Dto("một"));

        var ex = await Assert.ThrowsAsync<BusinessException>(() => sut.NormalizeAsync(Dto("hai")));

        Assert.StartsWith("eCommerce:Messaging:", ex.Code);
        Assert.Single(normalizer.DaGoi);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task TC34_BR010_thieu_header_thi_NEM_va_khong_chuan_hoa(string? header)
    {
        var (sut, normalizer, khoa) = DungApp();
        khoa.GiaTri = header;

        await Assert.ThrowsAnyAsync<Exception>(() => sut.NormalizeAsync(Dto()));

        Assert.Empty(normalizer.DaGoi);
    }
}
