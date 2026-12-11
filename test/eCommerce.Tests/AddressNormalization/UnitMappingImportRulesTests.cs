using System.Reflection;
using System.Text;
using eCommerce.Address;
using eCommerce.Address.EntityFrameworkCore;
using eCommerce.EntityFrameworkCore;
using Volo.Abp.Domain.Entities;

namespace eCommerce.Tests.AddressNormalization;

/// <summary>
/// `ADDR-003` lát **S3** (nạp ánh xạ) — phần hàm thuần: parser file giả lập (`TC-32`, `TC-42`), `SourceHash`
/// (`TC-33`), kế hoạch thay thế theo nhóm (`TC-31`, `TC-42`) và quét kiến trúc (`TC-14`).
/// Phần cần DB/khoá thật ở `test/eCommerce.IntegrationTests/AddressUnitMappingImportTests.cs`.
/// </summary>
public class UnitMappingImportRulesTests
{
    private const string TieuDe =
        "FromSchemaVersion,ToSchemaVersion,FromLevel,FromCode,ToLevel,ToCode,MappingKind,CoverageNote,LegalBasis";

    private static string Dong(
        string tu, string den, string loai = "Exact", string ghiChu = "", string canCu = "NQ-GIA-LAP")
        => $"1,2,2,{tu},{(den.Length == 0 ? "" : "2")},{den},{loai},{ghiChu},{canCu}";

    private static string Rut(string tu) => Dong(tu, "", "Withdrawn");

    private static byte[] File(params string[] dong)
        => Encoding.UTF8.GetBytes(string.Join('\n', dong.Prepend(TieuDe)) + "\n");

    private static KetQuaDocFileAnhXa Doc(params string[] dong) => UnitMappingFileParser.Doc(File(dong));

    private static IReadOnlyList<DongFileAnhXa> DocHopLe(params string[] dong)
    {
        var kq = Doc(dong);

        Assert.True(kq.HopLe, string.Join("; ", kq.LoiMau));
        return kq.Dong;
    }

    private static string Hash(params string[] dong) => UnitMappingSourceHash.Tinh(DocHopLe(dong));

    // ══ TC-32 — parser: dòng trùng trong một file (BR-10, BR-11) ══════════════

    [Theory]
    [InlineData("1,2,2,00001,2,10001,Exact,,NQ-GIA-LAP")]
    [InlineData("1,2,2, 00001 ,2, 10001 ,Exact,,NQ-GIA-LAP")]
    [InlineData("1,2,2,\"00001\",2,\"10001\",Exact,,NQ-GIA-LAP")]
    [InlineData("1,2,2,00001,2,10001,RenamedOnly,,NQ-KHAC")]
    public void TC32_BR010_hai_dong_cung_nhom_cung_dich_la_loi_ke_ca_sau_Trim(string dongThuHai)
    {
        var kq = Doc(Dong("00001", "10001"), dongThuHai);

        Assert.False(kq.HopLe);
        Assert.Equal(1, kq.SoLoi);
        Assert.StartsWith("Dòng 3: trùng dòng", Assert.Single(kq.LoiMau));
        // Đọc được hết dòng ⇒ vẫn tính được hash chuẩn hoá cho lô từ chối (SRS §5.2).
        Assert.True(kq.DocDuocHet);
    }

    [Fact]
    public void TC32_cung_nhom_KHAC_dich_va_cung_dich_KHAC_nhom_la_hop_le()
    {
        var dong = DocHopLe(Dong("00001", "10001"), Dong("00001", "10002"), Dong("00002", "10001"));

        Assert.Equal(3, dong.Count);
    }

    // ══ TC-42 — parser: `Withdrawn` (D-106 Q18) ═══════════════════════════════

    [Fact]
    public void TC42_Withdrawn_khong_kem_dich_la_hop_le()
    {
        var dong = Assert.Single(DocHopLe(Rut("00001")));

        Assert.Equal(MappingKind.Withdrawn, dong.MappingKind);
        Assert.Null(dong.ToLevel);
        Assert.Null(dong.ToCode);
    }

    [Theory]
    [InlineData("1,2,2,00001,2,,Withdrawn,,NQ")]
    [InlineData("1,2,2,00001,,10001,Withdrawn,,NQ")]
    [InlineData("1,2,2,00001,2,10001,Withdrawn,,NQ")]
    public void TC42_Withdrawn_kem_dich_la_loi(string dong)
    {
        var kq = Doc(dong);

        Assert.False(kq.HopLe);
        Assert.Contains("không được kèm", Assert.Single(kq.LoiMau));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TC42_Withdrawn_lan_dong_dich_cung_nhom_la_loi_bat_ke_thu_tu(bool rutTruoc)
    {
        var rut = Rut("00001");
        var dich = Dong("00001", "10001");

        var kq = rutTruoc ? Doc(rut, dich) : Doc(dich, rut);

        Assert.False(kq.HopLe);
        Assert.Contains("vừa `Withdrawn` vừa có dòng đích", Assert.Single(kq.LoiMau));
        // Đối chứng: hai nhóm KHÁC nhau thì hợp lệ.
        Assert.True(Doc(Rut("00001"), Dong("00002", "10001")).HopLe);
    }

    // ══ Parser: luật nội dung từng dòng (BR-02, BR-04, BR-05, BR-06) ══════════

    [Theory]
    [InlineData("1,2,2,00001,2,10001,Exact,,", "thiếu LegalBasis")]               // BR-05
    [InlineData("1,2,2,00001,2,10001,Exact,,\"   \"", "thiếu LegalBasis")]        // BR-05
    [InlineData("1,2,2,00001,2,10001,Partial,,NQ", "bắt buộc có CoverageNote")]   // BR-06
    [InlineData("1,2,2,00001,3,001,Exact,,NQ", "ToLevel phải là 1 hoặc 2")]       // BR-04
    [InlineData("3,2,2,00001,2,10001,Exact,,NQ", "FromSchemaVersion phải là")]    // BR-02
    [InlineData("1,0,2,00001,2,10001,Exact,,NQ", "ToSchemaVersion phải là")]      // BR-02
    [InlineData("1,2,4,00001,2,10001,Exact,,NQ", "FromLevel phải là")]
    [InlineData("1,2,2,1,2,10001,Exact,,NQ", "FromCode không đúng định dạng")]
    [InlineData("1,2,2,00001,2,ABCDE,Exact,,NQ", "ToCode không đúng định dạng")]
    [InlineData("1,2,2,00001,2,10001,Khac,,NQ", "MappingKind phải là")]
    [InlineData("1,2,2,00001,2,10001,\"Exact,Partial\",x,NQ", "MappingKind phải là")]
    [InlineData("1,2,2,00001,2,10001,Exact,NQ", "cột, cần 9")]
    public void Dong_sai_noi_dung_thi_bi_bao_loi(string dong, string lyDo)
    {
        var kq = Doc(dong);

        Assert.False(kq.HopLe);
        Assert.Contains(kq.LoiMau, x => x.Contains(lyDo, StringComparison.Ordinal));
    }

    [Fact]
    public void BR004_nguon_cap_huyen_duoc_doc()
    {
        var dong = Assert.Single(DocHopLe("1,2,3,001,2,10001,Exact,,NQ"));

        Assert.Equal(AdministrativeLevel.QuanHuyen, dong.FromLevel);
    }

    [Fact]
    public void D100_loi_gom_het_nhung_chi_giu_toi_da_20_mau()
    {
        var kq = Doc(Enumerable.Range(0, 25).Select(i => $"1,2,2,{i:D5},2,10001,Exact,,").ToArray());

        Assert.Equal(25, kq.SoLoi);
        Assert.Equal(20, kq.LoiMau.Count);
        Assert.Equal(UnitMappingFileParser.SoMauLoiToiDa, kq.LoiMau.Count);
        Assert.False(kq.DocDuocHet);
    }

    [Theory]
    [InlineData("")]
    [InlineData(TieuDe)]
    [InlineData("FromSchemaVersion,ToSchemaVersion\n1,2")]
    [InlineData(TieuDe + ",Thua\n1,2,2,00001,2,10001,Exact,,NQ,x")]
    [InlineData(TieuDe + "\n1,2,2,00001,2,10001,Exact,,\"NQ")]
    [InlineData(TieuDe + "\n1,2,2,00001,2,10001,Exact,,N\"Q")]
    [InlineData(TieuDe + "\n1,2,2,00001,2,10001,Exact,,NQ\0")]
    public void File_hong_cau_truc_thi_tu_choi_ca_file(string noiDung)
    {
        var kq = UnitMappingFileParser.Doc(Encoding.UTF8.GetBytes(noiDung));

        Assert.False(kq.HopLe);
        Assert.False(kq.DocDuocHet);
        Assert.Empty(kq.Dong);
    }

    [Fact]
    public void File_khong_phai_UTF8_thi_tu_choi()
    {
        var kq = UnitMappingFileParser.Doc([0xFF, 0xFE, 0x00, 0xC3]);

        Assert.False(kq.HopLe);
        Assert.Empty(kq.Dong);
    }

    // ══ TC-33 — `SourceHash` bao mọi cột nội dung, không phụ thuộc cách trình bày (BR-10) ══

    [Theory]
    [InlineData("1,2,2,00001,2,10001,Exact,,NQ-GIA-LAP-SUA")]   // chỉ LegalBasis
    [InlineData("1,2,2,00001,2,10001,RenamedOnly,,NQ-GIA-LAP")] // chỉ MappingKind
    [InlineData("1,2,2,00001,2,10001,Exact,mot phan,NQ-GIA-LAP")] // chỉ CoverageNote
    [InlineData("1,2,2,00001,2,10002,Exact,,NQ-GIA-LAP")]       // chỉ ToCode
    [InlineData("2,2,2,00001,2,10001,Exact,,NQ-GIA-LAP")]       // chỉ FromSchemaVersion
    [InlineData("1,1,2,00001,2,10001,Exact,,NQ-GIA-LAP")]       // chỉ ToSchemaVersion
    public void TC33_BR010_sua_MOT_cot_noi_dung_cua_MOT_dong_thi_hash_doi(string dongSua)
    {
        var khac = Dong("00002", "10002");

        Assert.NotEqual(Hash(Dong("00001", "10001"), khac), Hash(dongSua, khac));
    }

    [Fact]
    public void TC33_dong_Withdrawn_cung_nam_trong_hash()
    {
        Assert.NotEqual(Hash(Dong("00001", "10001")), Hash(Dong("00001", "10001"), Rut("00002")));
        Assert.NotEqual(Hash(Rut("00002")), Hash(Rut("00003")));
    }

    [Fact]
    public void TC33_BR010_cung_tap_dong_thi_cung_hash_du_khac_thu_tu_BOM_xuong_dong_trich_dan_va_cot()
    {
        var goc = Hash(Dong("00001", "10001"), Dong("00002", "10002", "Partial", "mot phan"));

        var khacTrinhBay = Encoding.UTF8.GetPreamble()
            .Concat(Encoding.UTF8.GetBytes(
                "legalbasis,CoverageNote,mappingkind,ToCode,ToLevel,FromCode,FromLevel,ToSchemaVersion,FromSchemaVersion\r\n"
                + "\r\n"
                + "\"NQ-GIA-LAP\",\"mot phan\",partial,10002,2,00002,2,2,1\r\n"
                + "NQ-GIA-LAP,,EXACT,10001,2, 00001 ,2,2,1\r\n"))
            .ToArray();
        var doc = UnitMappingFileParser.Doc(khacTrinhBay);

        Assert.True(doc.HopLe, string.Join("; ", doc.LoiMau));
        Assert.Equal(goc, UnitMappingSourceHash.Tinh(doc.Dong));
        Assert.Matches("^[0-9a-f]{64}$", goc);
    }

    [Fact]
    public void Truong_trich_dan_giu_dau_phay_va_nhay_kep()
    {
        var dong = Assert.Single(DocHopLe("1,2,2,00001,2,10001,Partial,\"khu A, \"\"B\"\"\",\"NQ 1, phụ lục\""));

        Assert.Equal("khu A, \"B\"", dong.CoverageNote);
        Assert.Equal("NQ 1, phụ lục", dong.LegalBasis);
    }

    // ══ TC-31 — thay thế theo NHÓM (D-100) ═══════════════════════════════════

    private static UnitMapping HieuLuc(string tu, string den, string canCu = "NQ-GIA-LAP")
        => UnitMapping.Tao(
            Guid.NewGuid(), Guid.NewGuid(), 1, 2, AdministrativeLevel.Xa, tu, AdministrativeLevel.Xa, den,
            MappingKind.Exact, null, canCu);

    private static KeHoachNapAnhXa LapKeHoach(IReadOnlyCollection<UnitMapping> hienCo, params string[] dong)
        => UnitMappingImportPlanner.LapKeHoach(DocHopLe(dong), hienCo);

    [Fact]
    public void TC31_BR010_sua_mot_dong_chi_thay_nhom_do_cac_nhom_khac_giu_nguyen()
    {
        var a = HieuLuc("00001", "10001");
        var hienCo = new[] { a, HieuLuc("00002", "10002"), HieuLuc("00003", "10003") };

        var kh = LapKeHoach(
            hienCo, Dong("00001", "20001"), Dong("00002", "10002"), Dong("00003", "10003"));

        Assert.Same(a, Assert.Single(kh.CanTat));
        Assert.Equal("20001", Assert.Single(kh.CanChen).ToCode);
        Assert.Equal((0, 1, 2), (kh.SoNhomMoi, kh.SoNhomThayThe, kh.SoNhomGiuNguyen));
        // Lập kế hoạch là hàm thuần: chưa tắt gì.
        Assert.All(hienCo, x => Assert.True(x.IsActive));
    }

    [Fact]
    public void TC31_nhom_moi_chua_lai_dung_cap_vua_tat_thi_tat_het_roi_chen_het()
    {
        var ab = HieuLuc("00001", "10001");

        var kh = LapKeHoach([ab], Dong("00001", "10001"), Dong("00001", "10004"));

        Assert.Same(ab, Assert.Single(kh.CanTat));
        Assert.Equal(["10001", "10004"], kh.CanChen.Select(x => x.ToCode!).Order().ToArray());
        Assert.Equal((0, 1, 0), (kh.SoNhomMoi, kh.SoNhomThayThe, kh.SoNhomGiuNguyen));
    }

    [Fact]
    public void TC31_nhom_bot_mot_dich_la_thay_the()
    {
        var hienCo = new[] { HieuLuc("00001", "10001"), HieuLuc("00001", "10002") };

        var kh = LapKeHoach(hienCo, Dong("00001", "10001"));

        Assert.Equal(2, kh.CanTat.Count);
        Assert.Single(kh.CanChen);
        Assert.Equal(1, kh.SoNhomThayThe);
    }

    [Fact]
    public void TC33_chi_doi_LegalBasis_cung_la_thay_the_nhom()
    {
        var kh = LapKeHoach([HieuLuc("00001", "10001")], Dong("00001", "10001", canCu: "NQ-MOI"));

        Assert.Single(kh.CanTat);
        Assert.Equal("NQ-MOI", Assert.Single(kh.CanChen).LegalBasis);
        Assert.Equal(1, kh.SoNhomThayThe);
    }

    [Fact]
    public void TC31_nhom_khong_co_trong_file_khong_bi_dung_va_dong_da_tat_khong_tinh()
    {
        var daTat = HieuLuc("00001", "10001");
        daTat.NgungHieuLuc(Guid.NewGuid());
        var ngoaiFile = HieuLuc("00009", "10009");

        // Dòng đã tắt y hệt dòng file ⇒ vẫn là nhóm MỚI ("mở lại" = dòng mới), dòng cũ không hồi sinh.
        var kh = LapKeHoach([daTat, ngoaiFile], Dong("00001", "10001"));

        Assert.Empty(kh.CanTat);
        Assert.Single(kh.CanChen);
        Assert.Equal((1, 0, 0), (kh.SoNhomMoi, kh.SoNhomThayThe, kh.SoNhomGiuNguyen));
    }

    [Fact]
    public void D100_khoa_nhom_gom_ca_phien_ban_nguon_dich_va_cap_nguon()
    {
        var cu = HieuLuc("00001", "10001");   // (1, 2, Xa, 00001)

        var kh = LapKeHoach([cu], "2,2,2,00001,2,10005,Exact,,NQ-GIA-LAP");

        Assert.Empty(kh.CanTat);
        Assert.Equal(1, kh.SoNhomMoi);
        Assert.Equal([2], kh.FromSchemaVersionDoi);
        Assert.Equal([2], kh.ToSchemaVersionDoi);
    }

    // ══ TC-42 — kế hoạch của `Withdrawn` ═════════════════════════════════════

    [Fact]
    public void TC42_Withdrawn_tat_moi_dong_cua_nhom_va_khong_chen_gi()
    {
        var hienCo = new[] { HieuLuc("00001", "10001"), HieuLuc("00001", "10002"), HieuLuc("00002", "10001") };

        var kh = LapKeHoach(hienCo, Rut("00001"));

        Assert.Equal(["00001", "00001"], kh.CanTat.Select(x => x.FromCode).ToArray());
        Assert.Empty(kh.CanChen);
        Assert.Equal((0, 1, 0), (kh.SoNhomMoi, kh.SoNhomThayThe, kh.SoNhomGiuNguyen));
    }

    [Fact]
    public void TC42_Withdrawn_nhom_chua_co_dong_hieu_luc_thi_giu_nguyen_va_khong_bao_phien_ban_doi()
    {
        var kh = LapKeHoach([], Rut("00001"));

        Assert.Empty(kh.CanTat);
        Assert.Empty(kh.CanChen);
        Assert.Equal((0, 0, 1), (kh.SoNhomMoi, kh.SoNhomThayThe, kh.SoNhomGiuNguyen));
        Assert.Empty(kh.FromSchemaVersionDoi);
        Assert.Empty(kh.ToSchemaVersionDoi);
    }

    // ══ TC-14 — không còn bảng/trạng thái phiên bản (BR-14, D-95 ⑥(2)) ════════

    private static IReadOnlyList<Type> KieuCuaModuleAddress()
        => new[]
            {
                typeof(UnitMapping).Assembly,
                typeof(ImportUnitMappingsDto).Assembly,
                typeof(eCommerce.Address.AddressNormalizationAppService).Assembly,
                typeof(AddressDbContextModelCreatingExtensions).Assembly
            }
            .Distinct()
            .SelectMany(x => x.GetTypes())
            .Where(x => x.Namespace?.StartsWith("eCommerce.Address", StringComparison.Ordinal) == true)
            .ToList();

    [Fact]
    public void TC14_BR014_khong_co_entity_hay_DbSet_Dataset_va_khong_co_trang_thai_Superseded()
    {
        var kieu = KieuCuaModuleAddress();
        var entity = kieu.Where(x => !x.IsAbstract && typeof(IEntity).IsAssignableFrom(x)).ToList();

        // Chống quét rỗng: phải thấy đúng entity của S1.
        Assert.Contains(typeof(UnitMapping), entity);
        Assert.Contains(typeof(UnitMappingImport), entity);
        Assert.DoesNotContain(entity, x => x.Name.Contains("Dataset", StringComparison.OrdinalIgnoreCase));

        var dbSet = typeof(eCommerceDbContext)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(x => x.PropertyType.IsGenericType
                        && x.PropertyType.GetGenericTypeDefinition().Name.StartsWith("DbSet", StringComparison.Ordinal))
            .Where(x => x.PropertyType.GetGenericArguments()[0].Namespace?
                .StartsWith("eCommerce.Address", StringComparison.Ordinal) == true)
            .ToList();

        Assert.Contains(dbSet, x => x.PropertyType.GetGenericArguments()[0] == typeof(UnitMapping));
        Assert.DoesNotContain(dbSet, x =>
            x.Name.Contains("Dataset", StringComparison.OrdinalIgnoreCase)
            || x.PropertyType.GetGenericArguments()[0].Name.Contains("Dataset", StringComparison.OrdinalIgnoreCase));

        Assert.DoesNotContain(
            kieu.Where(x => x.IsEnum).SelectMany(Enum.GetNames),
            x => x.Equals("Superseded", StringComparison.OrdinalIgnoreCase));

        Assert.Same(AdministrativeSchemaVersion.V2, AdministrativeSchemaVersion.HienHanh);
    }
}
