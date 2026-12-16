using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace eCommerce.Migrations
{
    /// <inheritdoc />
    public partial class Add_Addr003_ChuanHoaDiaChi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AddrNormalizationInputTexts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    LedgerId = table.Column<Guid>(type: "uuid", nullable: false),
                    RawText = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    StreetLine = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AddrNormalizationInputTexts", x => x.Id);
                    table.CheckConstraint("CK_AddrNormInputTexts_KhongRong", "(\"RawText\" IS NULL OR btrim(\"RawText\") <> '') AND (\"StreetLine\" IS NULL OR btrim(\"StreetLine\") <> '') AND (\"RawText\" IS NOT NULL OR \"StreetLine\" IS NOT NULL)");
                });

            migrationBuilder.CreateTable(
                name: "AddrNormalizationLedger",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    IdempotencyKey = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    SourceEntityType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    SourceEntityId = table.Column<Guid>(type: "uuid", nullable: false),
                    InputSnapshot = table.Column<string>(type: "jsonb", nullable: false),
                    InputHash = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: true),
                    Outcome = table.Column<short>(type: "smallint", nullable: false),
                    Method = table.Column<short>(type: "smallint", nullable: false),
                    FromSchemaVersion = table.Column<short>(type: "smallint", nullable: true),
                    ToSchemaVersion = table.Column<short>(type: "smallint", nullable: true),
                    MappingImportId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReasonCode = table.Column<short>(type: "smallint", nullable: true),
                    Candidates = table.Column<string>(type: "jsonb", nullable: true),
                    ReviewDeadlineUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReviewLedgerId = table.Column<Guid>(type: "uuid", nullable: true),
                    SourceLedgerId = table.Column<Guid>(type: "uuid", nullable: true),
                    HasFreeText = table.Column<bool>(type: "boolean", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ResultAddressId = table.Column<Guid>(type: "uuid", nullable: true),
                    FromProvinceCode = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: true),
                    FromDistrictCode = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: true),
                    FromWardCode = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: true),
                    ToProvinceCode = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: true),
                    ToWardCode = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CorrelationId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Note = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    ExtraProperties = table.Column<string>(type: "text", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AddrNormalizationLedger", x => x.Id);
                    table.CheckConstraint("CK_AddrNormalizationLedger_InputHashHex", "\"InputHash\" IS NULL OR \"InputHash\" ~ '^[0-9a-f]{64}$'");
                    table.CheckConstraint("CK_AddrNormalizationLedger_Method", "\"Method\" in (0, 1, 2, 3, 4, 5)");
                    table.CheckConstraint("CK_AddrNormalizationLedger_Outcome", "\"Outcome\" in (0, 1, 2, 3)");
                    table.CheckConstraint("CK_AddrNormalizationLedger_ReasonCode", "\"ReasonCode\" IS NULL OR (\"Outcome\" = 1 AND \"ReasonCode\" in (0, 1, 2, 3, 4, 5))");
                    table.CheckConstraint("CK_AddrNormalizationLedger_RejectNote", "\"Method\" <> 4 OR btrim(coalesce(\"Note\", '')) <> ''");
                    table.CheckConstraint("CK_AddrNormalizationLedger_SchemaVersion", "(\"FromSchemaVersion\" IS NULL OR \"FromSchemaVersion\" in (1, 2)) AND (\"ToSchemaVersion\" IS NULL OR \"ToSchemaVersion\" in (1, 2))");
                    table.CheckConstraint("CK_AddrNormalizationLedger_SourceLedgerId", "(\"SourceLedgerId\" IS NULL) = (\"ReviewLedgerId\" IS NULL AND \"ReasonCode\" IS DISTINCT FROM 5)");
                });

            migrationBuilder.CreateTable(
                name: "AddrUnitMappingImports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    SourceName = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    SourceHash = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    LegalBasis = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    ImportedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ImportedBy = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Outcome = table.Column<short>(type: "smallint", nullable: false),
                    ErrorCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    SoNhomMoi = table.Column<int>(type: "integer", nullable: false),
                    SoNhomThayThe = table.Column<int>(type: "integer", nullable: false),
                    SoNhomGiuNguyen = table.Column<int>(type: "integer", nullable: false),
                    SoDongThem = table.Column<int>(type: "integer", nullable: false),
                    SoDongNgungHieuLuc = table.Column<int>(type: "integer", nullable: false),
                    ExtraProperties = table.Column<string>(type: "text", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AddrUnitMappingImports", x => x.Id);
                    table.CheckConstraint("CK_AddrUnitMappingImports_LegalBasis", "btrim(\"LegalBasis\") <> ''");
                    table.CheckConstraint("CK_AddrUnitMappingImports_Outcome", "\"Outcome\" in (0, 1, 2)");
                    table.CheckConstraint("CK_AddrUnitMappingImports_SoDem", "\"SoNhomMoi\" >= 0 AND \"SoNhomThayThe\" >= 0 AND \"SoNhomGiuNguyen\" >= 0 AND \"SoDongThem\" >= 0 AND \"SoDongNgungHieuLuc\" >= 0");
                    table.CheckConstraint("CK_AddrUnitMappingImports_SourceHashHex", "\"SourceHash\" ~ '^[0-9a-f]{64}$'");
                });

            migrationBuilder.CreateTable(
                name: "AddrUnitMappings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ImportId = table.Column<Guid>(type: "uuid", nullable: false),
                    FromSchemaVersion = table.Column<short>(type: "smallint", nullable: false),
                    ToSchemaVersion = table.Column<short>(type: "smallint", nullable: false),
                    FromLevel = table.Column<short>(type: "smallint", nullable: false),
                    ToLevel = table.Column<short>(type: "smallint", nullable: false),
                    FromCode = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    ToCode = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    MappingKind = table.Column<short>(type: "smallint", nullable: false),
                    CoverageNote = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    LegalBasis = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    SupersededByImportId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AddrUnitMappings", x => x.Id);
                    table.CheckConstraint("CK_AddrUnitMappings_CoverageNote", "\"MappingKind\" <> 1 OR btrim(coalesce(\"CoverageNote\", '')) <> ''");
                    table.CheckConstraint("CK_AddrUnitMappings_FromCode", "(\"FromLevel\" = 1 AND \"FromCode\" ~ '^[0-9]{2}$') OR (\"FromLevel\" = 2 AND \"FromCode\" ~ '^[0-9]{5}$') OR (\"FromLevel\" = 3 AND \"FromCode\" ~ '^[0-9]{3}$')");
                    table.CheckConstraint("CK_AddrUnitMappings_IsActiveSupersededBy", "\"IsActive\" = (\"SupersededByImportId\" IS NULL)");
                    table.CheckConstraint("CK_AddrUnitMappings_LegalBasis", "btrim(\"LegalBasis\") <> ''");
                    table.CheckConstraint("CK_AddrUnitMappings_Level", "\"FromLevel\" in (1, 2, 3) AND \"ToLevel\" in (1, 2)");
                    table.CheckConstraint("CK_AddrUnitMappings_MappingKind", "\"MappingKind\" in (0, 1, 2)");
                    table.CheckConstraint("CK_AddrUnitMappings_SchemaVersion", "\"FromSchemaVersion\" in (1, 2) AND \"ToSchemaVersion\" in (1, 2)");
                    table.CheckConstraint("CK_AddrUnitMappings_ToCode", "(\"ToLevel\" = 1 AND \"ToCode\" ~ '^[0-9]{2}$') OR (\"ToLevel\" = 2 AND \"ToCode\" ~ '^[0-9]{5}$')");
                    table.ForeignKey(
                        name: "FK_AddrUnitMappings_AddrUnitMappingImports_ImportId",
                        column: x => x.ImportId,
                        principalTable: "AddrUnitMappingImports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AddrNormLedger_CXN_Huyen",
                table: "AddrNormalizationLedger",
                columns: new[] { "TenantId", "FromSchemaVersion", "FromDistrictCode" },
                filter: "\"Outcome\" = 1");

            migrationBuilder.CreateIndex(
                name: "IX_AddrNormLedger_CXN_Tinh",
                table: "AddrNormalizationLedger",
                columns: new[] { "TenantId", "FromSchemaVersion", "FromProvinceCode" },
                filter: "\"Outcome\" = 1");

            migrationBuilder.CreateIndex(
                name: "IX_AddrNormLedger_CXN_Xa",
                table: "AddrNormalizationLedger",
                columns: new[] { "TenantId", "FromSchemaVersion", "FromWardCode" },
                filter: "\"Outcome\" = 1");

            migrationBuilder.CreateIndex(
                name: "IX_AddrNormLedger_KQ_Tinh",
                table: "AddrNormalizationLedger",
                columns: new[] { "TenantId", "ToSchemaVersion", "ToProvinceCode" },
                filter: "\"Outcome\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_AddrNormLedger_KQ_Xa",
                table: "AddrNormalizationLedger",
                columns: new[] { "TenantId", "ToSchemaVersion", "ToWardCode" },
                filter: "\"Outcome\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_AddrNormLedger_Tenant_MappingImport",
                table: "AddrNormalizationLedger",
                columns: new[] { "TenantId", "MappingImportId" },
                filter: "\"Outcome\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_AddrNormLedger_Tenant_ResultAddress",
                table: "AddrNormalizationLedger",
                columns: new[] { "TenantId", "ResultAddressId" },
                filter: "\"ResultAddressId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AddrNormLedger_Tenant_ReviewLedger",
                table: "AddrNormalizationLedger",
                columns: new[] { "TenantId", "ReviewLedgerId" },
                filter: "\"ReviewLedgerId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AddrNormLedger_Tenant_Source_OccurredAt",
                table: "AddrNormalizationLedger",
                columns: new[] { "TenantId", "SourceEntityId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AddrUnitMappingImports_ImportedAtUtc",
                table: "AddrUnitMappingImports",
                column: "ImportedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_AddrUnitMappings_Group_Active",
                table: "AddrUnitMappings",
                columns: new[] { "FromSchemaVersion", "ToSchemaVersion", "FromLevel", "FromCode" },
                filter: "\"IsActive\"");

            migrationBuilder.CreateIndex(
                name: "IX_AddrUnitMappings_ImportId",
                table: "AddrUnitMappings",
                column: "ImportId");

            migrationBuilder.CreateIndex(
                name: "IX_AddrUnitMappings_SupersededBy",
                table: "AddrUnitMappings",
                column: "SupersededByImportId",
                filter: "\"SupersededByImportId\" IS NOT NULL");

            // 🔒 5 UNIQUE của ADDR-003 (`ADDR-003-arch` §4, BR-09, `D-92`): `TenantId` NULLABLE, EF ở project này
            // không diễn đạt `NULLS NOT DISTINCT` (PostgreSQL coi NULL là KHÁC NHAU ⇒ ràng buộc mất tác dụng
            // IM LẶNG) ⇒ SQL thô ngay trong migration tạo bảng, khuôn `Add_Addr002_CarrierSyncRuns`.
            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX \"UX_AddrUnitMappingImports_Tenant_SourceHash_Applied\" " +
                "ON \"AddrUnitMappingImports\" (\"TenantId\", \"SourceHash\") " +
                "NULLS NOT DISTINCT WHERE \"Outcome\" = 0;");

            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX \"UX_AddrUnitMappings_Tenant_Import_FromTo\" " +
                "ON \"AddrUnitMappings\" (\"TenantId\", \"ImportId\", \"FromSchemaVersion\", \"ToSchemaVersion\", " +
                "\"FromLevel\", \"FromCode\", \"ToLevel\", \"ToCode\") " +
                "NULLS NOT DISTINCT;");

            // Không có trong model EF (`ADDR-003-arch` §5.4): đường nạp phải lưu UPDATE tắt dòng cũ TRƯỚC INSERT.
            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX \"UX_AddrUnitMappings_Tenant_FromTo_Active\" " +
                "ON \"AddrUnitMappings\" (\"TenantId\", \"FromSchemaVersion\", \"ToSchemaVersion\", " +
                "\"FromLevel\", \"FromCode\", \"ToLevel\", \"ToCode\") " +
                "NULLS NOT DISTINCT WHERE \"IsActive\";");

            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX \"UX_AddrNormLedger_Tenant_IdempotencyKey\" " +
                "ON \"AddrNormalizationLedger\" (\"TenantId\", \"IdempotencyKey\") " +
                "NULLS NOT DISTINCT;");

            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX \"UX_AddrNormInputTexts_Tenant_Ledger\" " +
                "ON \"AddrNormalizationInputTexts\" (\"TenantId\", \"LedgerId\") " +
                "NULLS NOT DISTINCT;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AddrNormalizationInputTexts");

            migrationBuilder.DropTable(
                name: "AddrNormalizationLedger");

            migrationBuilder.DropTable(
                name: "AddrUnitMappings");

            migrationBuilder.DropTable(
                name: "AddrUnitMappingImports");
        }
    }
}
