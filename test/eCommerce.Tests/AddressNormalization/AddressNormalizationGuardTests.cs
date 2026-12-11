using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using eCommerce.Address;
using eCommerce.Address.EntityFrameworkCore;
using eCommerce.Kernel.Events;

namespace eCommerce.Tests.AddressNormalization;

/// <summary>
/// `ADDR-003` lát **S1** — bất biến kiểm bằng máy: TC-10, 19, 30, 32, 36 (reflection), 40, 48.
/// </summary>
public class AddressNormalizationGuardTests
{
    private static readonly Type[] EntityMoi =
    [
        typeof(UnitMappingImport),
        typeof(UnitMapping),
        typeof(AddressNormalizationLedgerEntry),
        typeof(AddressNormalizationInputText)
    ];

    private static IReadOnlyList<string> SetterCongKhai(Type loai)
        => loai.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(p => p.SetMethod is { IsPublic: true })
            .Select(p => p.Name)
            .ToList();

    private static IReadOnlyList<string> MethodCongKhai(Type loai)
        => loai.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName)
            .Select(m => m.Name)
            .ToList();

    // ── TC-10 / TC-32 ───────────────────────────────────────────────────────

    [Fact]
    public void TC10_TC32_entity_khong_co_setter_cong_khai_va_chi_UnitMapping_co_mot_method_doi()
    {
        Assert.All(EntityMoi, loai => Assert.Empty(SetterCongKhai(loai)));
        Assert.Empty(MethodCongKhai(typeof(AddressNormalizationLedgerEntry)));
        Assert.Empty(MethodCongKhai(typeof(UnitMappingImport)));
        Assert.Equal([nameof(UnitMapping.NgungHieuLuc)], MethodCongKhai(typeof(UnitMapping)));
    }

    // ── TC-36 ───────────────────────────────────────────────────────────────

    [Fact]
    public void TC36_AddressInputSnapshot_dung_6_thuoc_tinh_khong_chuoi_tu_do()
    {
        var ten = typeof(AddressInputSnapshot).GetProperties()
            .Select(p => p.Name)
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(
            [
                "LegacyDistrictCode", "LegacyDistrictName", "LegacyProvinceCode",
                "LegacyProvinceName", "LegacyWardCode", "LegacyWardName"
            ],
            ten);

        // Chuỗi serialize từ record qua được hàng rào của ledger.
        var json = JsonSerializer.Serialize(new AddressInputSnapshot("01", "a", null, null, "00004", "b"));
        var dong = AddressNormalizationLedgerEntry.GhiDauVaoSai(
            Guid.NewGuid(),
            new DauVaoSoCai(
                null, "k", "t", Guid.NewGuid(), json, new string('a', 64), false, 1, 2, "01", null, "00004",
                DateTime.UtcNow, "c"),
            LedgerMethod.Converted3To2);

        Assert.Equal(json, dong.InputSnapshot);
    }

    // ── TC-40: giá trị enum lưu DB ──────────────────────────────────────────

    private static string So<T>()
        where T : struct, Enum
        => string.Join(",", Enum.GetValues<T>().Select(x => $"{x}={Convert.ToInt32(x)}"));

    [Fact]
    public void TC40_gia_tri_enum_luu_DB_khong_doi()
    {
        Assert.Equal(
            "NoMapping=0,MultipleCandidates=1,PartialMapping=2,NameOnlyInput=3,TargetClosed=4,MappingSuperseded=5",
            So<ReasonCode>());
        Assert.Equal("Exact=0,Partial=1,RenamedOnly=2,Withdrawn=3", So<MappingKind>());
        Assert.Equal("Normalized=0,NeedsReview=1,InvalidInput=2,Unresolvable=3", So<LedgerOutcome>());
        Assert.Equal(
            "Converted3To2=0,AlreadyTwoLevel=1,ManualConfirmed=2,FromCarrierData=3,ManualRejected=4,DeadlineExpired=5",
            So<LedgerMethod>());
        Assert.Equal("Applied=0,RejectedInvalidFile=1,RejectedHashConflict=2", So<ImportOutcome>());
        Assert.Equal(So<LedgerOutcome>(), So<AddressNormalizationStatus>());
    }

    // ── TC-48: AddressCandidateDto ──────────────────────────────────────────

    [Fact]
    public void TC48_AddressCandidateDto_co_Level_va_xa_nullable()
    {
        var ngu = new NullabilityInfoContext();
        var kieu = typeof(AddressCandidateDto);

        Assert.Equal(typeof(int), kieu.GetProperty("Level")!.PropertyType);

        // `D-465`: ứng viên gợi ý theo tên không có dòng ánh xạ ⇒ `MappingKind`/`LegalBasis` là `string?`.
        foreach (var ten in new[] { "WardCode", "WardName", "MappingKind", "LegalBasis" })
        {
            Assert.Equal(NullabilityState.Nullable, ngu.Create(kieu.GetProperty(ten)!).ReadState);
        }

        foreach (var ten in new[] { "ProvinceCode", "ProvinceName" })
        {
            Assert.Equal(NullabilityState.NotNull, ngu.Create(kieu.GetProperty(ten)!).ReadState);
        }

        // Không có đường sửa sau khi dựng (`with` không vượt được bất biến).
        Assert.All(kieu.GetProperties(), p => Assert.Null(p.SetMethod));
    }

    [Theory]
    [InlineData(1, "", null)]
    [InlineData(1, "00001", "x")]
    [InlineData(1, null, "x")]
    [InlineData(2, null, null)]
    [InlineData(2, "00001", null)]
    [InlineData(2, "00001", "  ")]
    [InlineData(3, null, null)]
    [InlineData(0, null, null)]
    public void TC48_dung_sai_bat_bien_thi_NEM(int level, string? ma, string? ten)
        => Assert.Throws<ArgumentException>(
            () => { _ = new AddressCandidateDto("01", "T", ma, ten, "Exact", null, "NQ", level); });

    [Theory]
    [InlineData(null, "NQ", null)]
    [InlineData(null, null, "ghi chú")]
    [InlineData("Exact", null, null)]
    [InlineData("Exact", "  ", null)]
    public void TC48_BR005_D465_anh_xa_va_can_cu_phai_di_cung_nhau(string? loai, string? canCu, string? ghiChu)
        => Assert.Throws<ArgumentException>(
            () => { _ = new AddressCandidateDto("01", "T", null, null, loai, ghiChu, canCu, 1); });

    [Fact]
    public void TC48_D465_ung_vien_goi_y_theo_ten_giu_khoa_mappingKind_legalBasis_null()
    {
        var tuyChon = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var json = JsonSerializer.Serialize(
            new AddressCandidateDto("01", "T", null, null, null, null, null, 1), tuyChon);

        Assert.Contains("\"mappingKind\":null", json);
        Assert.Contains("\"legalBasis\":null", json);
        Assert.Null(JsonSerializer.Deserialize<AddressCandidateDto>(json, tuyChon)!.LegalBasis);
    }

    [Fact]
    public void TC48_jsonb_giu_khoa_wardCode_null_va_doc_lai_duoc()
    {
        var tuyChon = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var json = JsonSerializer.Serialize(
            new AddressCandidateDto("01", "T", null, null, "Exact", null, "NQ", 1), tuyChon);

        Assert.Contains("\"wardCode\":null", json);
        Assert.Equal(1, JsonSerializer.Deserialize<AddressCandidateDto>(json, tuyChon)!.Level);
    }

    // ── ETO ─────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData(typeof(AddressNormalizedEto))]
    [InlineData(typeof(AddressNormalizationFailedEto))]
    [InlineData(typeof(AddressUnitMappingsImportedEto))]
    public void Eto_la_su_kien_thong_bao_va_khong_mang_PII(Type eto)
    {
        Assert.True(typeof(INotificationEvent).IsAssignableFrom(eto));
        Assert.DoesNotContain(
            eto.GetProperties(),
            p => Regex.IsMatch(p.Name, "Raw|Street|DiaChi|SoNha|Candidates|Phone|Recipient|Note"));
    }

    // ── TC-19: không double/float ───────────────────────────────────────────

    /// <summary>
    /// Ngưỡng tỉ lệ của hai bộ đồng bộ `ADDR-001`/`ADDR-002` có từ trước — **không** phải số liệu `ADDR-003`.
    /// Danh sách này chỉ được **ngắn đi**.
    /// </summary>
    private static readonly string[] NgoaiLeCoSan =
    [
        "AdministrativeUnitSynchronizer.NguongDongMacDinh",
        "AdministrativeUnitSynchronizer.nguongDong",
        "CarrierAddressMappingSynchronizer.NguongNghiNgoMacDinh",
        "CarrierAddressMappingSynchronizer.nguongNghiNgo"
    ];

    [Fact]
    public void TC19_khong_double_float_trong_module_Address()
    {
        const BindingFlags tatCa = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
            | BindingFlags.Static | BindingFlags.DeclaredOnly;
        Assembly[] assemblies =
        [
            typeof(UnitMapping).Assembly,
            typeof(AddressInput).Assembly,
            typeof(AddressAppService).Assembly,
            typeof(AddressEntityFrameworkCoreModule).Assembly
        ];

        static bool LaSoThuc(Type t)
        {
            var goc = Nullable.GetUnderlyingType(t) ?? t;
            return goc == typeof(double) || goc == typeof(float)
                || (goc.IsGenericType && goc.GetGenericArguments().Any(LaSoThuc))
                || (goc.HasElementType && LaSoThuc(goc.GetElementType()!));
        }

        var viPham = new List<string>();

        foreach (var kieu in assemblies.SelectMany(a => a.GetTypes()))
        {
            viPham.AddRange(kieu.GetFields(tatCa)
                .Where(f => LaSoThuc(f.FieldType))
                .Select(f => $"{kieu.Name}.{f.Name}"));
            viPham.AddRange(kieu.GetProperties(tatCa)
                .Where(p => LaSoThuc(p.PropertyType))
                .Select(p => $"{kieu.Name}.{p.Name}"));
            viPham.AddRange(kieu.GetMethods(tatCa).Cast<MethodBase>().Concat(kieu.GetConstructors(tatCa))
                .SelectMany(m => m.GetParameters()
                    .Where(p => LaSoThuc(p.ParameterType))
                    .Select(p => $"{kieu.Name}.{p.Name}")));
            viPham.AddRange(kieu.GetMethods(tatCa)
                .Where(m => !m.IsSpecialName && LaSoThuc(m.ReturnType))
                .Select(m => $"{kieu.Name}.{m.Name}()"));
        }

        Assert.Empty(viPham.Distinct().Except(NgoaiLeCoSan));
        // Ngoại lệ không còn tồn tại trong sản phẩm ⇒ phải gỡ khỏi danh sách (chỉ được ngắn đi).
        Assert.Empty(NgoaiLeCoSan.Except(viPham));
    }

    // ── TC-30: không hard-code danh mục/ánh xạ ──────────────────────────────

    [Fact]
    public void TC30_khong_co_literal_ma_DVHC_trong_code_module()
    {
        var thuMuc = Path.Combine(GocRepo(), "modules", "Address");
        var literalMa = new Regex("\"([0-9]{2}|[0-9]{3}|[0-9]{5})\"");
        var sep = Path.DirectorySeparatorChar;

        var tep = Directory.EnumerateFiles(thuMuc, "*.cs", SearchOption.AllDirectories)
            .Where(p => !p.Contains($"{sep}bin{sep}") && !p.Contains($"{sep}obj{sep}"))
            .ToList();

        Assert.NotEmpty(tep);

        var viPham = tep
            .SelectMany(p => File.ReadAllLines(p)
                .Where(d => !d.TrimStart().StartsWith("//", StringComparison.Ordinal))
                .Where(d => literalMa.IsMatch(d))
                // Miễn đúng một dòng: TTL cache (giây) trùng dạng 5 chữ số — không phải mã đơn vị.
                .Where(d => !(Path.GetFileName(p) == "AddressSettingDefinitionProvider.cs"
                    && d.Contains("AddressSettingNames.CacheTtlSeconds", StringComparison.Ordinal)))
                .Select(d => $"{Path.GetFileName(p)}: {d.Trim()}"))
            .ToList();

        Assert.Empty(viPham);
    }

    private static string GocRepo()
    {
        var thuMuc = new DirectoryInfo(AppContext.BaseDirectory);

        while (thuMuc is not null)
        {
            if (File.Exists(Path.Combine(thuMuc.FullName, "eCommerce.slnx")))
            {
                return thuMuc.FullName;
            }

            thuMuc = thuMuc.Parent;
        }

        throw new DirectoryNotFoundException("Không tìm thấy `eCommerce.slnx` — phép kiểm vô nghĩa.");
    }
}
