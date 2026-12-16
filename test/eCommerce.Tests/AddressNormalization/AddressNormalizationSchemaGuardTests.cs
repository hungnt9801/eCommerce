using System.Text;
using eCommerce.Address;
using eCommerce.Address.EntityFrameworkCore;
using eCommerce.EntityFrameworkCore;
using eCommerce.Migrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace eCommerce.Tests.AddressNormalization;

/// <summary>
/// `ADDR-003` lát **S2** — bất biến schema kiểm bằng máy, không cần DB: tên index/CHECK trong model EF
/// (`BR-ADDR-003-009`, TC-17 vế model, rủi ro R1) và vế model/migration của **TC-49** (`D-456`).
/// Hành vi trên PostgreSQL thật: `eCommerce.IntegrationTests/PostgreSqlAddressNormalizationSchemaTests.cs`.
/// </summary>
public class AddressNormalizationSchemaGuardTests
{
    private static readonly string[] UniqueTrongModel =
    [
        "UX_AddrUnitMappingImports_Tenant_SourceHash_Applied",
        "UX_AddrUnitMappings_Tenant_Import_FromTo",
        "UX_AddrNormLedger_Tenant_IdempotencyKey",
        "UX_AddrNormInputTexts_Tenant_Ledger"
    ];

    /// <summary>Chỉ tồn tại bằng SQL thô trong migration (`ADDR-003-arch` §5.4).</summary>
    private const string UniqueChiCoTrongMigration = "UX_AddrUnitMappings_Tenant_FromTo_Active";

    private static readonly string[] IndexThuong =
    [
        "IX_AddrUnitMappingImports_ImportedAtUtc",
        "IX_AddrUnitMappings_Group_Active",
        "IX_AddrUnitMappings_ImportId",
        "IX_AddrUnitMappings_SupersededBy",
        "IX_AddrNormLedger_Tenant_Source_OccurredAt",
        "IX_AddrNormLedger_Tenant_ResultAddress",
        "IX_AddrNormLedger_Tenant_MappingImport",
        "IX_AddrNormLedger_Tenant_ReviewLedger",
        "IX_AddrNormLedger_KQ_Xa",
        "IX_AddrNormLedger_KQ_Tinh",
        "IX_AddrNormLedger_CXN_Xa",
        "IX_AddrNormLedger_CXN_Tinh",
        "IX_AddrNormLedger_CXN_Huyen"
    ];

    private static readonly string[] Check =
    [
        "CK_AddrUnitMappingImports_SourceHashHex",
        "CK_AddrUnitMappingImports_LegalBasis",
        "CK_AddrUnitMappingImports_Outcome",
        "CK_AddrUnitMappingImports_SoDem",
        "CK_AddrUnitMappings_SchemaVersion",
        "CK_AddrUnitMappings_Level",
        "CK_AddrUnitMappings_FromCode",
        "CK_AddrUnitMappings_ToCode",
        "CK_AddrUnitMappings_MappingKind",
        "CK_AddrUnitMappings_CoverageNote",
        "CK_AddrUnitMappings_LegalBasis",
        "CK_AddrUnitMappings_IsActiveSupersededBy",
        "CK_AddrNormalizationLedger_Outcome",
        "CK_AddrNormalizationLedger_Method",
        "CK_AddrNormalizationLedger_ReasonCode",
        "CK_AddrNormalizationLedger_SchemaVersion",
        "CK_AddrNormalizationLedger_FromCodeHasSchemaVersion",
        "CK_AddrNormalizationLedger_ToCodeHasSchemaVersion",
        "CK_AddrNormalizationLedger_SourceLedgerId",
        "CK_AddrNormalizationLedger_InputHashHex",
        "CK_AddrNormalizationLedger_RejectNote",
        "CK_AddrNormInputTexts_KhongRong"
    ];

    private static eCommerceDbContext TaoDbContext()
    {
        // Chỉ dựng model, không kết nối.
        var options = new DbContextOptionsBuilder<eCommerceDbContext>()
            .UseNpgsql("Host=khong-ket-noi;Database=khong-ket-noi")
            .Options;

        return new eCommerceDbContext(options);
    }

    private static IReadOnlyList<MigrationOperation> ThaoTacMigration()
        => new Add_Addr003_ChuanHoaDiaChi().UpOperations;

    [Fact]
    public void BR_ADDR_003_009_model_khai_dich_danh_ten_index_va_CHECK()
    {
        using var db = TaoDbContext();
        var sql = db.Database.GenerateCreateScript();

        Assert.All(UniqueTrongModel, ten => Assert.Contains($"CREATE UNIQUE INDEX \"{ten}\"", sql));
        Assert.All(IndexThuong, ten => Assert.Contains($"CREATE INDEX \"{ten}\"", sql));
        Assert.All(Check, ten => Assert.Contains($"CONSTRAINT \"{ten}\" CHECK", sql));

        // Đủ số: thêm CHECK/unique mới cho 4 bảng mà không khai ở đây ⇒ đỏ.
        var dong = sql.Split('\n');
        Assert.Equal(Check.Length, dong.Count(d =>
            d.Contains("CONSTRAINT \"CK_AddrUnitMapping") || d.Contains("CONSTRAINT \"CK_AddrNorm")));
        Assert.Equal(UniqueTrongModel.Length, dong.Count(d =>
            d.Contains("CREATE UNIQUE INDEX \"UX_AddrUnitMapping") || d.Contains("CREATE UNIQUE INDEX \"UX_AddrNorm")));

        // Unique của dòng HIỆU LỰC cố ý không khai trong model (EF không được tự sắp INSERT/UPDATE theo nó).
        Assert.DoesNotContain(UniqueChiCoTrongMigration, sql);
    }

    [Fact]
    public void BR_ADDR_003_009_ten_index_trong_hang_so_dung_va_khong_qua_63_byte()
    {
        Assert.Equal(
            "UX_AddrUnitMappings_Tenant_FromTo_Active",
            AddressDbContextModelCreatingExtensions.TenIndexUniqueAnhXaHieuLuc);
        Assert.Equal(
            UniqueTrongModel.Order(StringComparer.Ordinal),
            new[]
            {
                AddressDbContextModelCreatingExtensions.TenIndexUniqueLoAnhXaDaAp,
                AddressDbContextModelCreatingExtensions.TenIndexUniqueAnhXaTrongLo,
                AddressDbContextModelCreatingExtensions.TenIndexUniqueKhoaSoChuanHoa,
                AddressDbContextModelCreatingExtensions.TenIndexUniqueChuoiTuDo
            }.Order(StringComparer.Ordinal));

        // `D-235`: PostgreSQL cắt im lặng ở 63 byte ⇒ bắt 23505 theo tên sẽ trượt.
        Assert.All(
            UniqueTrongModel.Append(UniqueChiCoTrongMigration).Concat(IndexThuong).Concat(Check),
            ten => Assert.True(Encoding.UTF8.GetByteCount(ten) <= 63, $"`{ten}` dài quá 63 byte."));
    }

    [Fact]
    public void BR_ADDR_003_009_migration_tao_DUNG_NAM_unique_bang_SQL_tho_NULLS_NOT_DISTINCT()
    {
        var unique = ThaoTacMigration()
            .OfType<SqlOperation>()
            .Select(x => x.Sql)
            .Where(x => x.Contains("CREATE UNIQUE INDEX", StringComparison.Ordinal))
            .ToList();

        Assert.Equal(5, unique.Count);
        Assert.All(unique, x => Assert.Contains("NULLS NOT DISTINCT", x));
        Assert.All(
            UniqueTrongModel.Append(UniqueChiCoTrongMigration),
            ten => Assert.Single(unique, x => x.Contains($"\"{ten}\"", StringComparison.Ordinal)));

        // Không được để lại unique do EF sinh (thiếu `NULLS NOT DISTINCT`) song song với bản SQL thô.
        Assert.DoesNotContain(ThaoTacMigration().OfType<CreateIndexOperation>(), x => x.IsUnique);
    }

    [Fact]
    public void ADDR_003_migration_chi_EXPAND_4_bang_moi_khong_cham_bang_cu()
    {
        var thaoTac = ThaoTacMigration();
        string[] bangMoi =
        [
            "AddrUnitMappingImports", "AddrUnitMappings", "AddrNormalizationLedger", "AddrNormalizationInputTexts"
        ];

        Assert.Equal(
            bangMoi.Order(StringComparer.Ordinal),
            thaoTac.OfType<CreateTableOperation>().Select(x => x.Name).Order(StringComparer.Ordinal));

        // Chỉ có tạo bảng, tạo index và SQL tạo unique — không `AddColumn`/`AlterColumn`/`Drop*`.
        Assert.All(thaoTac, x => Assert.True(
            x is CreateTableOperation or CreateIndexOperation or SqlOperation,
            $"Thao tác ngoài phạm vi expand: {x.GetType().Name}"));
        Assert.All(thaoTac.OfType<CreateIndexOperation>(), x => Assert.Contains(x.Table, bangMoi));
    }

    // ── TC-49 (vế model/migration, `D-456`) ──────────────────────────────────

    [Fact]
    public void TC49_model_khong_co_NameNormalized_va_migration_khong_cai_extension()
    {
        using var db = TaoDbContext();

        var donVi = db.Model.FindEntityType(typeof(AdministrativeUnit));
        Assert.NotNull(donVi);
        Assert.DoesNotContain(donVi!.GetProperties(), p => p.Name == "NameNormalized");
        Assert.DoesNotContain(typeof(AdministrativeUnit).GetProperties(), p => p.Name == "NameNormalized");

        var script = db.Database.GenerateCreateScript();
        Assert.DoesNotContain("CREATE EXTENSION", script, StringComparison.OrdinalIgnoreCase);

        var thaoTac = ThaoTacMigration();
        Assert.DoesNotContain(thaoTac, x => x is AlterDatabaseOperation);
        Assert.All(thaoTac.OfType<SqlOperation>(), x =>
        {
            Assert.DoesNotContain("CREATE EXTENSION", x.Sql, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("unaccent", x.Sql, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("pg_trgm", x.Sql, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("NameNormalized", x.Sql, StringComparison.OrdinalIgnoreCase);
        });
    }
}
