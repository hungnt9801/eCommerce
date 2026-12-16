using eCommerce.Address;
using Volo.Abp;

namespace eCommerce.Tests.AddressNormalization;

/// <summary>
/// `ADDR-003` lát **S1** — factory của 4 entity, chuỗi tự do rỗng (TC-36), `NgungHieuLuc` (TC-32),
/// đích đóng ở cửa ghi cuối (TC-28), mã sai định dạng (TC-24).
/// </summary>
public class AddressNormalizationEntityTests
{
    private static readonly DateTime Luc = new(2026, 12, 11, 8, 0, 0, DateTimeKind.Utc);
    private const string Snapshot = """{"LegacyProvinceCode":"01","LegacyWardCode":"00004"}""";
    private static readonly string Hash = new('a', 64);

    // ── TC-24 ───────────────────────────────────────────────────────────────

    [Theory]
    [InlineData("1")]
    [InlineData("ABCDE")]
    public void TC24_ma_sai_dinh_dang_nem_0002(string ma)
    {
        var ex = Assert.Throws<BusinessException>(() => DuLieu.Xa(ma, "26734"));

        Assert.Equal("eCommerce:Address:0002", ex.Code);
    }

    // ── UnitMapping ─────────────────────────────────────────────────────────

    [Fact]
    public void TC32_NgungHieuLuc_mot_chieu_lan_hai_nem_0313()
    {
        var dong = DuLieu.Xa("00004", "26734");
        var lo = Guid.NewGuid();

        dong.NgungHieuLuc(lo);

        Assert.False(dong.IsActive);
        Assert.Equal(lo, dong.SupersededByImportId);
        var ex = Assert.Throws<BusinessException>(() => dong.NgungHieuLuc(Guid.NewGuid()));
        Assert.Equal("eCommerce:Address:0313", ex.Code);
        Assert.Equal(lo, dong.SupersededByImportId);
    }

    [Fact]
    public void UnitMapping_tu_choi_Withdrawn_dich_huyen_Partial_thieu_ghi_chu_va_thieu_can_cu()
    {
        static string? Ma(Func<UnitMapping> tao) => Assert.Throws<BusinessException>(() => { tao(); }).Code;

        Assert.Equal("eCommerce:Address:0306", Ma(() => DuLieu.Xa("00004", "26734", MappingKind.Withdrawn)));
        Assert.Equal("eCommerce:Address:0306", Ma(() => DuLieu.Dong(
            AdministrativeLevel.QuanHuyen, "001", AdministrativeLevel.QuanHuyen, "002")));
        Assert.Equal("eCommerce:Address:0306", Ma(() => UnitMapping.Tao(
            Guid.NewGuid(), Guid.NewGuid(), 1, 2, AdministrativeLevel.Xa, "00004", AdministrativeLevel.Xa, "26734",
            MappingKind.Partial, "  ", "NQ")));
        Assert.Equal("eCommerce:Address:0306", Ma(() => UnitMapping.Tao(
            Guid.NewGuid(), Guid.NewGuid(), 1, 2, AdministrativeLevel.Xa, "00004", AdministrativeLevel.Xa, "26734",
            MappingKind.Exact, null, "   ")));
        Assert.Equal("eCommerce:Address:0005", Ma(() => DuLieu.Dong(
            AdministrativeLevel.Xa, "00004", AdministrativeLevel.Xa, "26734", fromSchema: 3)));
    }

    // ── UnitMappingImport ───────────────────────────────────────────────────

    [Fact]
    public void Lo_nap_la_du_lieu_host_va_lo_bi_tu_choi_khong_co_so_dem()
    {
        static UnitMappingImport Ghi(ImportOutcome kq, string? maLoi, int soNhom) => UnitMappingImport.Ghi(
            Guid.NewGuid(), "fixture", Hash, "NQ", new DateOnly(2025, 7, 1), Luc, "user:qa", kq, maLoi,
            soNhom, 0, 0, 0, 0);

        Assert.Null(Ghi(ImportOutcome.Applied, null, 1).TenantId);
        Assert.Equal("eCommerce:Address:0306",
            Ghi(ImportOutcome.RejectedInvalidFile, "eCommerce:Address:0306", 0).ErrorCode);
        Assert.Throws<ArgumentException>(() => { Ghi(ImportOutcome.Applied, "eCommerce:Address:0306", 0); });
        Assert.Throws<ArgumentException>(() => { Ghi(ImportOutcome.RejectedHashConflict, null, 0); });
        Assert.Throws<ArgumentOutOfRangeException>(() => { Ghi(ImportOutcome.RejectedInvalidFile, "x", 1); });
        Assert.Throws<ArgumentOutOfRangeException>(() => { Ghi(ImportOutcome.Applied, null, -1); });
    }

    // ── TC-36: chuỗi rỗng ───────────────────────────────────────────────────

    [Theory]
    [InlineData("  ", "")]
    [InlineData("\t\r\n", null)]
    [InlineData(null, null)]
    public void TC36_chuoi_rong_thanh_null_khong_tao_ban_ghi_va_cung_hash(string? raw, string? street)
    {
        Assert.Equal((null, null), AddressInputNormalizer.ChuanHoaChuoiTuDo(raw, street));
        Assert.Null(AddressNormalizationInputText.TaoNeuCo(Guid.NewGuid(), raw, street, Luc));
        Assert.Equal(
            AddressInputNormalizer.TinhInputHash("01", null, "00004", null, null),
            AddressInputNormalizer.TinhInputHash("01", " ", "00004", raw, street));
    }

    [Fact]
    public void TC36_co_chuoi_thi_trim_gop_khoang_trang_va_doi_hash()
    {
        var banGhi = AddressNormalizationInputText.TaoNeuCo(Guid.NewGuid(), null, "  Số 1 \t  Đường X ", Luc);

        Assert.NotNull(banGhi);
        Assert.Null(banGhi.RawText);
        Assert.Equal("Số 1 Đường X", banGhi.StreetLine);

        var hash = AddressInputNormalizer.TinhInputHash("01", null, "00004", null, "Số 1 Đường X");
        Assert.Matches("^[0-9a-f]{64}$", hash);
        Assert.NotEqual(hash, AddressInputNormalizer.TinhInputHash("01", null, "00004", null, null));
        Assert.NotEqual(hash, AddressInputNormalizer.TinhInputHash("01", null, "00004", "Số 1 Đường X", null));
    }

    [Fact]
    public void TC36_qua_do_dai_thi_nem_0105()
    {
        var ex = Assert.Throws<BusinessException>(
            () => { AddressInputNormalizer.ChuanHoaChuoiTuDo(new string('a', 513), null); });
        Assert.Equal("eCommerce:Address:0105", ex.Code);

        ex = Assert.Throws<BusinessException>(
            () => { AddressInputNormalizer.ChuanHoaChuoiTuDo(null, new string('a', 257)); });
        Assert.Equal("eCommerce:Address:0105", ex.Code);
    }

    // ── Ledger ──────────────────────────────────────────────────────────────

    private static DauVaoSoCai DauVao(string snapshot = Snapshot, string? xa = "00004") => new(
        TenantId: Guid.NewGuid(),
        IdempotencyKey: "Address:Normalize:host:x",
        SourceEntityType: "CustomerAddress",
        SourceEntityId: Guid.NewGuid(),
        InputSnapshot: snapshot,
        InputHash: Hash,
        HasFreeText: true,
        FromSchemaVersion: 1,
        ToSchemaVersion: 2,
        FromProvinceCode: "01",
        FromDistrictCode: null,
        FromWardCode: xa,
        OccurredAtUtc: Luc,
        CorrelationId: "corr");

    private static (AdministrativeUnit Tinh, AdministrativeUnit Xa) Dich()
    {
        var danhMuc = DuLieu.DanhMuc();
        return (danhMuc.Single(x => x.Code == "79"), danhMuc.Single(x => x.Code == "26734"));
    }

    private static AddressNormalizationLedgerEntry CanXacNhan(Guid? lo) => AddressNormalizationLedgerEntry.GhiCanXacNhan(
        Guid.NewGuid(), DauVao(), LedgerMethod.Converted3To2, ReasonCode.PartialMapping, "[]", lo, Luc.AddDays(7));

    [Fact]
    public void TC28_dich_dong_thi_cua_ghi_cuoi_nem_0006()
    {
        var (tinh, xa) = Dich();
        xa.Dong();

        var ex = Assert.Throws<BusinessException>(() => { AddressNormalizationLedgerEntry.GhiChuanHoa(
            Guid.NewGuid(), DauVao(), LedgerMethod.Converted3To2, Guid.NewGuid(), tinh, xa, Guid.NewGuid()); });
        Assert.Equal("eCommerce:Address:0006", ex.Code);

        var review = CanXacNhan(null);
        ex = Assert.Throws<BusinessException>(() => { AddressNormalizationLedgerEntry.GhiQuyetDinh(
            Guid.NewGuid(), review, LedgerMethod.ManualConfirmed, Guid.NewGuid(), tinh, xa,
            Guid.NewGuid(), null, Luc, "corr"); });
        Assert.Equal("eCommerce:Address:0006", ex.Code);
    }

    [Fact]
    public void Chuan_hoa_tu_dong_ghi_ma_dich_va_tu_choi_xa_khac_tinh()
    {
        var (tinh, xa) = Dich();
        var lo = Guid.NewGuid();

        var dong = AddressNormalizationLedgerEntry.GhiChuanHoa(
            Guid.NewGuid(), DauVao(), LedgerMethod.Converted3To2, lo, tinh, xa, Guid.NewGuid());

        Assert.Equal(LedgerOutcome.Normalized, dong.Outcome);
        Assert.Equal(("79", "26734", (int?)2), (dong.ToProvinceCode, dong.ToWardCode, dong.ToSchemaVersion));
        Assert.Equal(lo, dong.MappingImportId);
        Assert.Null(dong.ReasonCode);
        Assert.Null(dong.SourceLedgerId);
        Assert.Null(dong.ReviewLedgerId);

        var tinhKhac = DuLieu.DanhMuc().Single(x => x.Code == "48");
        var ex = Assert.Throws<BusinessException>(() => { AddressNormalizationLedgerEntry.GhiChuanHoa(
            Guid.NewGuid(), DauVao(), LedgerMethod.Converted3To2, lo, tinhKhac, xa, Guid.NewGuid()); });
        Assert.Equal("eCommerce:Address:0003", ex.Code);
    }

    [Theory]
    [InlineData("""{"LegacyProvinceCode":"01","streetLine":"Số 1"}""")]
    [InlineData("""{"rawText":"Số 1"}""")]
    [InlineData("""{"LegacyWardName":{"x":"y"}}""")]
    [InlineData("[]")]
    public void Snapshot_chi_nhan_dung_6_khoa_cho_phep(string snapshot)
        => Assert.Throws<ArgumentException>(() => { AddressNormalizationLedgerEntry.GhiDauVaoSai(
            Guid.NewGuid(), DauVao(snapshot), LedgerMethod.Converted3To2); });

    [Fact]
    public void Dau_vao_sai_khong_dua_ma_rac_vao_cot_From()
    {
        var dong = AddressNormalizationLedgerEntry.GhiDauVaoSai(
            Guid.NewGuid(), DauVao(xa: "0900000000"), LedgerMethod.Converted3To2);

        Assert.Equal(LedgerOutcome.InvalidInput, dong.Outcome);
        Assert.Null(dong.FromWardCode);
        Assert.Equal("01", dong.FromProvinceCode);
    }

    // ── BR-02 / TC-02 (vế ledger, `D-556`/`D-557`): có mã nguồn thì phải có FromSchemaVersion ──────────

    /// <summary>Đầu vào của đường THẬT chưa bao giờ có dạng này (`DungDauVaoSoCai` luôn đặt V1 khi có mã) — dựng thẳng để thử guard.</summary>
    private static DauVaoSoCai DauVaoThieuPhienBan(string? tinh, string? huyen, string? xa)
        => DauVao() with
        {
            FromSchemaVersion = null,
            FromProvinceCode = tinh,
            FromDistrictCode = huyen,
            FromWardCode = xa
        };

    [Theory]
    [InlineData("01", null, null)]
    [InlineData(null, "001", null)]
    [InlineData(null, null, "00004")]
    [InlineData("01", "001", "00004")]
    public void BR002_D556_TuDauVao_co_ma_thieu_phien_ban_thi_NEM_qua_GhiDauVaoSai(string? tinh, string? huyen, string? xa)
    {
        var ex = Assert.Throws<ArgumentException>(() => { AddressNormalizationLedgerEntry.GhiDauVaoSai(
            Guid.NewGuid(), DauVaoThieuPhienBan(tinh, huyen, xa), LedgerMethod.Converted3To2); });

        Assert.Equal("dauVao", ex.ParamName);
    }

    [Fact]
    public void BR002_D557_GhiDauVaoSai_ma_rac_va_thieu_phien_ban_thi_KHONG_NEM_va_cot_From_null()
    {
        // Thứ tự: lọc mã sai định dạng (`MaHopLeHoacNull`) chạy TRƯỚC guard ⇒ mã rác thành null rồi mới qua `TuDauVao`.
        var dong = AddressNormalizationLedgerEntry.GhiDauVaoSai(
            Guid.NewGuid(), DauVaoThieuPhienBan("1", "12", "0900000000"), LedgerMethod.Converted3To2);

        Assert.Equal(LedgerOutcome.InvalidInput, dong.Outcome);
        Assert.Null(dong.FromProvinceCode);
        Assert.Null(dong.FromDistrictCode);
        Assert.Null(dong.FromWardCode);
        Assert.Null(dong.FromSchemaVersion);
    }

    [Fact]
    public void BR002_D557_GhiDauVaoSai_khong_co_ma_nao_va_thieu_phien_ban_la_hop_le()
    {
        var dong = AddressNormalizationLedgerEntry.GhiDauVaoSai(
            Guid.NewGuid(), DauVaoThieuPhienBan(null, null, null), LedgerMethod.Converted3To2);

        Assert.Null(dong.FromSchemaVersion);
        Assert.Null(dong.FromWardCode);
    }

    [Fact]
    public void BR002_D556_TuDauVao_co_ma_thieu_phien_ban_thi_NEM_qua_GhiChuanHoa_va_GhiCanXacNhan()
    {
        var (tinh, xa) = Dich();
        var thieu = DauVaoThieuPhienBan("01", null, "00004");

        Assert.Throws<ArgumentException>(() => { AddressNormalizationLedgerEntry.GhiChuanHoa(
            Guid.NewGuid(), thieu, LedgerMethod.Converted3To2, null, tinh, xa, Guid.NewGuid()); });
        Assert.Throws<ArgumentException>(() => { AddressNormalizationLedgerEntry.GhiCanXacNhan(
            Guid.NewGuid(), thieu, LedgerMethod.Converted3To2, ReasonCode.PartialMapping, "[]", null, null); });

        // Đối chứng: cùng đầu vào nhưng có phiên bản ⇒ ghi được (guard không chặn nhầm ca hợp lệ).
        var coPhienBan = thieu with { FromSchemaVersion = 1 };
        Assert.Equal("00004", AddressNormalizationLedgerEntry.GhiChuanHoa(
            Guid.NewGuid(), coPhienBan, LedgerMethod.Converted3To2, null, tinh, xa, Guid.NewGuid()).FromWardCode);
        Assert.Equal("00004", AddressNormalizationLedgerEntry.GhiCanXacNhan(
            Guid.NewGuid(), coPhienBan, LedgerMethod.Converted3To2, ReasonCode.PartialMapping, "[]", null, null)
            .FromWardCode);
    }

    [Fact]
    public void BR002_D556_TuDauVao_khong_co_ma_nao_thi_thieu_phien_ban_van_ghi_duoc_qua_GhiChuanHoa_va_GhiCanXacNhan()
    {
        var (tinh, xa) = Dich();
        var khongMa = DauVaoThieuPhienBan(null, null, null);

        Assert.Null(AddressNormalizationLedgerEntry.GhiChuanHoa(
            Guid.NewGuid(), khongMa, LedgerMethod.Converted3To2, null, tinh, xa, Guid.NewGuid()).FromSchemaVersion);
        Assert.Null(AddressNormalizationLedgerEntry.GhiCanXacNhan(
            Guid.NewGuid(), khongMa, LedgerMethod.Converted3To2, ReasonCode.NoMapping, "[]", null, null).FromSchemaVersion);
    }

    [Fact]
    public void Duong_chuan_hoa_khong_duoc_ghi_MappingSuperseded_va_NameOnly_khong_co_id_lo()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => { AddressNormalizationLedgerEntry.GhiCanXacNhan(
            Guid.NewGuid(), DauVao(), LedgerMethod.Converted3To2, ReasonCode.MappingSuperseded, "[]", null, null); });

        var dong = AddressNormalizationLedgerEntry.GhiCanXacNhan(
            Guid.NewGuid(), DauVao(), LedgerMethod.Converted3To2, ReasonCode.NameOnlyInput, "[]", Guid.NewGuid(), null);

        Assert.Null(dong.MappingImportId);
    }

    [Fact]
    public void Quyet_dinh_chep_MappingImportId_va_tro_dong_dau()
    {
        var (tinh, xa) = Dich();
        var lo = Guid.NewGuid();
        var review = CanXacNhan(lo);

        var dong = AddressNormalizationLedgerEntry.GhiQuyetDinh(
            Guid.NewGuid(), review, LedgerMethod.ManualConfirmed, Guid.NewGuid(), tinh, xa, Guid.NewGuid(), null,
            Luc, "corr");

        Assert.Equal(lo, dong.MappingImportId);
        Assert.Equal(review.Id, dong.ReviewLedgerId);
        Assert.Equal(review.Id, dong.SourceLedgerId);
        Assert.Equal($"Address:Review:{review.Id}:Decision", dong.IdempotencyKey);
        Assert.Equal(LedgerOutcome.Normalized, dong.Outcome);
        Assert.Null(dong.InputHash);
        Assert.Equal((review.InputSnapshot, review.FromWardCode, review.HasFreeText),
            (dong.InputSnapshot, dong.FromWardCode, dong.HasFreeText));
        Assert.Equal(review.TenantId, dong.TenantId);

        // Quyết tiếp trên một dòng không phải `NeedsReview` ⇒ 0103.
        var ex = Assert.Throws<BusinessException>(() => { AddressNormalizationLedgerEntry.GhiQuyetDinh(
            Guid.NewGuid(), dong, LedgerMethod.ManualRejected, Guid.NewGuid(), null, null, null, "lý do", Luc, "c"); });
        Assert.Equal("eCommerce:Address:0103", ex.Code);
    }

    [Fact]
    public void Tu_choi_bat_buoc_co_ly_do_va_khong_ghi_ma_dich()
    {
        var review = CanXacNhan(Guid.NewGuid());

        Assert.ThrowsAny<ArgumentException>(() => { AddressNormalizationLedgerEntry.GhiQuyetDinh(
            Guid.NewGuid(), review, LedgerMethod.ManualRejected, Guid.NewGuid(), null, null, null, "  ", Luc, "c"); });

        var dong = AddressNormalizationLedgerEntry.GhiQuyetDinh(
            Guid.NewGuid(), review, LedgerMethod.ManualRejected, Guid.NewGuid(), null, null, null, "sai", Luc, "c");

        Assert.Equal(LedgerOutcome.Unresolvable, dong.Outcome);
        Assert.Null(dong.ToWardCode);
        Assert.Null(dong.ResultAddressId);
        Assert.Null(dong.ReasonCode);
    }

    [Fact]
    public void Soat_lai_chep_dau_vao_va_luon_tro_dong_dau_qua_nhieu_lo()
    {
        var (tinh, xa) = Dich();
        var goc = AddressNormalizationLedgerEntry.GhiChuanHoa(
            Guid.NewGuid(), DauVao(), LedgerMethod.Converted3To2, Guid.NewGuid(), tinh, xa, Guid.NewGuid());
        var diaChi = goc.ResultAddressId!.Value;
        var lo1 = Guid.NewGuid();
        var lo2 = Guid.NewGuid();

        // Vế (2): `From*` = mã kết quả của dòng gốc.
        var l1 = AddressNormalizationLedgerEntry.GhiSoatLai(
            Guid.NewGuid(), goc, tuMaKetQua: true, diaChi, lo1, "[]", null, Luc, "corr");
        // Vế (3): review đang chờ gặp lô sau.
        var l2 = AddressNormalizationLedgerEntry.GhiSoatLai(
            Guid.NewGuid(), l1, tuMaKetQua: false, diaChi, lo2, "[]", null, Luc, "corr");

        Assert.Equal(((int?)2, "79", "26734"), (l1.FromSchemaVersion, l1.FromProvinceCode, l1.FromWardCode));
        Assert.Equal(LedgerMethod.AlreadyTwoLevel, l1.Method);
        Assert.All(new[] { l1, l2 }, x =>
        {
            Assert.Equal(ReasonCode.MappingSuperseded, x.ReasonCode);
            Assert.Equal(LedgerOutcome.NeedsReview, x.Outcome);
            Assert.Equal(goc.Id, x.SourceLedgerId);
            Assert.Equal((goc.InputSnapshot, goc.InputHash, goc.HasFreeText),
                (x.InputSnapshot, x.InputHash, x.HasFreeText));
            Assert.Equal(diaChi, x.SourceEntityId);
        });
        Assert.Equal(lo2, l2.MappingImportId);
        Assert.Equal($"Address:ReNormalize:{lo2}:{diaChi}", l2.IdempotencyKey);

        // Vế (2) chỉ lấy được từ dòng `Normalized`.
        Assert.Throws<BusinessException>(() => { AddressNormalizationLedgerEntry.GhiSoatLai(
            Guid.NewGuid(), l1, tuMaKetQua: true, diaChi, lo2, "[]", null, Luc, "corr"); });
    }

    [Fact]
    public void Khoa_idempotency_va_khoa_phan_tan_dung_dinh_dang()
    {
        var id = Guid.NewGuid();

        Assert.Equal($"Address:Normalize:host:{id}:{Hash}", AddressNormalizationKeys.Normalize(null, id, Hash));
        Assert.Equal($"Address:Normalize:{id}:{id}:{Hash}:Invalid",
            AddressNormalizationKeys.NormalizeInvalid(id, id, Hash));
        Assert.True(AddressNormalizationKeys.NormalizeInvalid(id, id, Hash).Length
            <= AddressNormalizationLedgerEntry.DoDaiIdempotencyKey);
        Assert.Equal("address:batch-normalize:host:b1", AddressLockKeys.BatchNormalize(null, "b1"));
        Assert.Throws<ArgumentException>(() => { AddressLockKeys.BatchNormalize(null, " "); });
    }
}
