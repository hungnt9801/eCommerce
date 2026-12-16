using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace eCommerce.Migrations
{
    /// <inheritdoc />
    public partial class Added_Loyalty_Points : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LoyAccounts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ExtraProperties = table.Column<string>(type: "text", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoyAccounts", x => x.Id);
                    table.CheckConstraint("CK_LoyAccounts_Status", "\"Status\" IN (0, 1, 2)");
                });

            migrationBuilder.CreateTable(
                name: "LoyAdjustmentRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Reason = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    TicketId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    RequestedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    DecidedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    DecidedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AppliedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ExtraProperties = table.Column<string>(type: "text", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoyAdjustmentRequests", x => x.Id);
                    table.CheckConstraint("CK_LoyAdjustmentRequests_Amount", "\"Amount\" <> 0");
                    table.CheckConstraint("CK_LoyAdjustmentRequests_Status", "\"Status\" IN (0, 1, 2, 3, 4)");
                });

            migrationBuilder.CreateTable(
                name: "LoyConsumptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    RedemptionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreditLotId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoyConsumptions", x => x.Id);
                    table.CheckConstraint("CK_LoyConsumptions_Amount", "\"Amount\" > 0");
                });

            migrationBuilder.CreateTable(
                name: "LoyCreditLots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceLedgerEntryId = table.Column<Guid>(type: "uuid", nullable: false),
                    OriginalAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    RemainingAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    EarnedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoyCreditLots", x => x.Id);
                    table.CheckConstraint("CK_LoyCreditLots_Amount", "\"OriginalAmount\" > 0 AND \"RemainingAmount\" >= 0 AND \"RemainingAmount\" <= \"OriginalAmount\"");
                });

            migrationBuilder.CreateTable(
                name: "LoyLedgerEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    EntryType = table.Column<int>(type: "integer", nullable: false),
                    AmountDelta = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    BalanceAfter = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    ReferenceType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ReferenceId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    RuleId = table.Column<Guid>(type: "uuid", nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Note = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    ExtraProperties = table.Column<string>(type: "text", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoyLedgerEntries", x => x.Id);
                    table.CheckConstraint("CK_LoyLedgerEntries_EntryType", "\"EntryType\" IN (0, 1, 2, 3, 4, 5)");
                    table.CheckConstraint("CK_LoyLedgerEntries_Sign", "(\"EntryType\" IN (0, 2) AND \"AmountDelta\" > 0) OR (\"EntryType\" IN (1, 4) AND \"AmountDelta\" < 0) OR (\"EntryType\" = 3 AND \"AmountDelta\" <= 0) OR (\"EntryType\" = 5 AND \"AmountDelta\" <> 0)");
                });

            migrationBuilder.CreateTable(
                name: "LoyProgramRules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    Name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    EarningRate = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    MinRedeemAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    MaxRedeemPercentOfOrder = table.Column<int>(type: "integer", nullable: false),
                    PointExpiryDays = table.Column<int>(type: "integer", nullable: true),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    ExtraProperties = table.Column<string>(type: "text", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoyProgramRules", x => x.Id);
                    table.CheckConstraint("CK_LoyProgramRules_Values", "\"EarningRate\" >= 0 AND \"MinRedeemAmount\" >= 0 AND \"MaxRedeemPercentOfOrder\" BETWEEN 0 AND 100 AND (\"PointExpiryDays\" IS NULL OR \"PointExpiryDays\" > 0)");
                    table.CheckConstraint("CK_LoyProgramRules_Window", "\"EffectiveTo\" IS NULL OR \"EffectiveTo\" > \"EffectiveFrom\"");
                });

            migrationBuilder.CreateTable(
                name: "LoyRedemptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: true),
                    RetailBillId = table.Column<Guid>(type: "uuid", nullable: true),
                    AppliedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    VoidedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    OrphanCheckedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    BalanceAfter = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    VoidReason = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    ExtraProperties = table.Column<string>(type: "text", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoyRedemptions", x => x.Id);
                    table.CheckConstraint("CK_LoyRedemptions_Amount", "\"Amount\" > 0");
                    table.CheckConstraint("CK_LoyRedemptions_MotNguon", "NOT (\"OrderId\" IS NOT NULL AND \"RetailBillId\" IS NOT NULL)");
                    table.CheckConstraint("CK_LoyRedemptions_Status", "\"Status\" IN (0, 1, 2, 3)");
                });

            migrationBuilder.CreateIndex(
                name: "UX_LoyAccounts_TenantId_CustomerId",
                table: "LoyAccounts",
                columns: new[] { "TenantId", "CustomerId" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_LoyAdjustmentRequests_TenantId_Status_CreationTime",
                table: "LoyAdjustmentRequests",
                columns: new[] { "TenantId", "Status", "CreationTime" });

            migrationBuilder.CreateIndex(
                name: "UX_LoyConsumptions_RedemptionId_CreditLotId",
                table: "LoyConsumptions",
                columns: new[] { "RedemptionId", "CreditLotId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LoyCreditLots_AccountId_Fifo",
                table: "LoyCreditLots",
                columns: new[] { "AccountId", "ExpiresAtUtc", "EarnedAtUtc", "Id" },
                filter: "\"RemainingAmount\" > 0");

            migrationBuilder.CreateIndex(
                name: "IX_LoyCreditLots_TenantId_ExpiresAtUtc_Remaining",
                table: "LoyCreditLots",
                columns: new[] { "TenantId", "ExpiresAtUtc", "RemainingAmount" });

            migrationBuilder.CreateIndex(
                name: "UX_LoyCreditLots_SourceLedgerEntryId",
                table: "LoyCreditLots",
                column: "SourceLedgerEntryId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LoyLedgerEntries_TenantId_AccountId_OccurredAtUtc",
                table: "LoyLedgerEntries",
                columns: new[] { "TenantId", "AccountId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_LoyLedgerEntries_Tenant_RefType_RefId_EntryType",
                table: "LoyLedgerEntries",
                columns: new[] { "TenantId", "ReferenceType", "ReferenceId", "EntryType" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_LoyRedemptions_Orphan",
                table: "LoyRedemptions",
                columns: new[] { "TenantId", "AppliedAtUtc" },
                filter: "\"Status\" = 1 AND \"OrderId\" IS NOT NULL AND \"OrphanCheckedAtUtc\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_LoyRedemptions_TenantId_IdempotencyKey",
                table: "LoyRedemptions",
                columns: new[] { "TenantId", "IdempotencyKey" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "UX_LoyRedemptions_TenantId_OrderId",
                table: "LoyRedemptions",
                columns: new[] { "TenantId", "OrderId" },
                unique: true,
                filter: "\"OrderId\" IS NOT NULL")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "UX_LoyRedemptions_TenantId_RetailBillId",
                table: "LoyRedemptions",
                columns: new[] { "TenantId", "RetailBillId" },
                unique: true,
                filter: "\"RetailBillId\" IS NOT NULL")
                .Annotation("Npgsql:NullsDistinct", false);

            // ---------------------------------------------------------------------------------
            // SQL THÔ — phần EF không mô hình hoá (`LOY-001-arch` §4, SRS §11). Phần mô hình ở trên do EF sinh.
            // ---------------------------------------------------------------------------------

            // `btree_gist` để dùng toán tử `=` của uuid bên trong GiST index (khuôn `Add_Tax_Module`).
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS btree_gist;");

            // Chống chồng khung hiệu lực của rule điểm (BR-015). `COALESCE` BẮT BUỘC: `NULL = NULL` không bằng ⇒ thiếu nó
            // thì chạy 1 tenant (`TenantId NULL`) ràng buộc mất tác dụng im lặng. `WHERE (IsActive AND NOT IsDeleted)`:
            // rule đã xoá mềm / ngưng áp dụng không chặn rule mới. `daterange '[)'`: `EffectiveTo` NULL = vô hạn.
            migrationBuilder.Sql("""
                ALTER TABLE "LoyProgramRules"
                    ADD CONSTRAINT "EX_LoyProgramRules_Tenant_Window"
                    EXCLUDE USING gist (
                        (COALESCE("TenantId", '00000000-0000-0000-0000-000000000000'::uuid)) WITH =,
                        daterange("EffectiveFrom", "EffectiveTo", '[)') WITH &&
                    ) WHERE ("IsActive" AND NOT "IsDeleted");
                """);

            // Nhật ký APPEND-ONLY ở DB (D3/BR-004): app kết nối bằng role sở hữu bảng ⇒ `REVOKE` không chặn được, dùng trigger.
            // Chặn cả UPDATE lẫn DELETE (FOR EACH ROW); sửa sai bằng bút toán đảo, không sửa dòng.
            migrationBuilder.Sql("""
                CREATE FUNCTION loy_ledger_entries_append_only() RETURNS trigger AS $$
                BEGIN
                    RAISE EXCEPTION 'LoyLedgerEntries là append-only (%): không được UPDATE/DELETE', TG_OP
                        USING ERRCODE = 'restrict_violation';
                END;
                $$ LANGUAGE plpgsql;
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER "LoyLedgerEntries_AppendOnly"
                    BEFORE UPDATE OR DELETE ON "LoyLedgerEntries"
                    FOR EACH ROW EXECUTE FUNCTION loy_ledger_entries_append_only();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Trigger + function TRƯỚC bảng (function không tự rơi theo bảng). Giữ `btree_gist` (extension dùng chung với `Tax`).
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS \"LoyLedgerEntries_AppendOnly\" ON \"LoyLedgerEntries\";");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS loy_ledger_entries_append_only();");

            migrationBuilder.DropTable(
                name: "LoyAccounts");

            migrationBuilder.DropTable(
                name: "LoyAdjustmentRequests");

            migrationBuilder.DropTable(
                name: "LoyConsumptions");

            migrationBuilder.DropTable(
                name: "LoyCreditLots");

            migrationBuilder.DropTable(
                name: "LoyLedgerEntries");

            migrationBuilder.DropTable(
                name: "LoyProgramRules");

            migrationBuilder.DropTable(
                name: "LoyRedemptions");
        }
    }
}
