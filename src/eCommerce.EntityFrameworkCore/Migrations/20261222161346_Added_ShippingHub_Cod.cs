using System;
using eCommerce.ShippingHub.Shipments;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace eCommerce.Migrations
{
    /// <inheritdoc />
    public partial class Added_ShippingHub_Cod : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CodLastConfirmedAtUtc",
                table: "ShpShipments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ShpCodAdjustments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ShipmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    AttemptNo = table.Column<int>(type: "integer", nullable: false),
                    OldCodAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    NewCodAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    Reason = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    RequiresOtp = table.Column<bool>(type: "boolean", nullable: false),
                    OtpSentAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    OtpExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    OtpAttemptCount = table.Column<int>(type: "integer", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    PayloadHash = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ProviderRequestRef = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    FailureCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    FailureReason = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    ConfirmedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ApprovedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ApprovedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ClosedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ClosedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RequestedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CorrelationId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShpCodAdjustments", x => x.Id);
                    table.CheckConstraint("CK_ShpCodAdjustments_ConfirmedAt", "\"Status\" <> 5 OR \"ConfirmedAtUtc\" IS NOT NULL");
                    table.CheckConstraint("CK_ShpCodAdjustments_Currency", "\"Currency\" ~ '^[A-Z]{3}$'");
                    table.CheckConstraint("CK_ShpCodAdjustments_OtpRequiresOtp", "\"Status\" NOT IN (2, 3) OR \"RequiresOtp\"");
                    table.CheckConstraint("CK_ShpCodAdjustments_OtpSentAt", "\"Status\" NOT IN (2, 3) OR \"OtpSentAtUtc\" IS NOT NULL");
                    table.CheckConstraint("CK_ShpCodAdjustments_Reason", "length(btrim(\"Reason\")) >= 10");
                    table.CheckConstraint("CK_ShpCodAdjustments_TienKhongAm", "\"NewCodAmount\" >= 0 AND \"OldCodAmount\" >= 0");
                });

            migrationBuilder.CreateTable(
                name: "ShpCodRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ShipmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CollectedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RemittedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReconciledAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReconciledByRunId = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    ReconLineId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReconMatchedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShpCodRecords", x => x.Id);
                    table.CheckConstraint("CK_ShpCodRecords_AmountKhongAm", "\"Amount\" >= 0");
                    table.CheckConstraint("CK_ShpCodRecords_CollectedAt", "\"Status\" <> 1 OR \"CollectedAtUtc\" IS NOT NULL");
                    table.CheckConstraint("CK_ShpCodRecords_ReconLine", "\"Status\" NOT IN (1, 2, 3) OR \"ReconLineId\" IS NOT NULL");
                    table.CheckConstraint("CK_ShpCodRecords_ReconPair", "(\"ReconLineId\" IS NULL) = (\"ReconMatchedAtUtc\" IS NULL)");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ShpShipments_TenantId_ProviderCode_ConfirmedAt_Delivered",
                table: "ShpShipments",
                columns: new[] { "TenantId", "ProviderCode", "ConfirmedAtUtc", "Id" },
                filter: "\"Status\" = 7 AND \"ConfirmedAtUtc\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ShpCodAdjustments_TenantId_ShipmentId_RequestedAtUtc",
                table: "ShpCodAdjustments",
                columns: new[] { "TenantId", "ShipmentId", "RequestedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ShpCodAdjustments_TenantId_Status_RequestedAtUtc",
                table: "ShpCodAdjustments",
                columns: new[] { "TenantId", "Status", "RequestedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_ShpCodAdjustments_TenantId_IdempotencyKey",
                table: "ShpCodAdjustments",
                columns: new[] { "TenantId", "IdempotencyKey" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "UX_ShpCodAdjustments_TenantId_ShipmentId_AttemptNo",
                table: "ShpCodAdjustments",
                columns: new[] { "TenantId", "ShipmentId", "AttemptNo" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "UX_ShpCodAdjustments_TenantId_ShipmentId_Open",
                table: "ShpCodAdjustments",
                columns: new[] { "TenantId", "ShipmentId" },
                unique: true,
                filter: "\"Status\" IN (0, 1, 2, 3, 6)")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_ShpCodRecords_TenantId_ShipmentId_PendingMatched",
                table: "ShpCodRecords",
                columns: new[] { "TenantId", "ShipmentId" },
                filter: "\"Status\" = 0 AND \"ReconLineId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_ShpCodRecords_TenantId_ShipmentId",
                table: "ShpCodRecords",
                columns: new[] { "TenantId", "ShipmentId" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            // Backfill (SHP-003 §11, SHP-003-arch §4): vận đơn đã có mã hãng phát ShipmentCreatedEto TRƯỚC khi có handler tạo dòng COD ⇒ thiếu dòng vĩnh viễn nếu không chèn ở đây.
            // Vận đơn huỷ/hoàn ⇒ Cancelled, còn lại Pending. ON CONFLICT suy ra UX_ShpCodRecords_TenantId_ShipmentId ở trên ⇒ chạy lại câu này không thêm dòng, không 23505.
            migrationBuilder.Sql($"""
                INSERT INTO "ShpCodRecords" ("Id", "TenantId", "ShipmentId", "OrderId", "Amount", "Currency", "Status")
                SELECT gen_random_uuid(), s."TenantId", s."Id", s."OrderId", s."CodAmount", s."CodCurrency",
                       CASE WHEN s."Status" IN ({(int)ShipmentStatus.Cancelled}, {(int)ShipmentStatus.Returned})
                            THEN {(int)ShipmentCodRecordStatus.Cancelled} ELSE {(int)ShipmentCodRecordStatus.Pending} END
                FROM "ShpShipments" s
                WHERE s."ProviderTrackingCode" IS NOT NULL
                ON CONFLICT ("TenantId", "ShipmentId") DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ShpCodAdjustments");

            migrationBuilder.DropTable(
                name: "ShpCodRecords");

            migrationBuilder.DropIndex(
                name: "IX_ShpShipments_TenantId_ProviderCode_ConfirmedAt_Delivered",
                table: "ShpShipments");

            migrationBuilder.DropColumn(
                name: "CodLastConfirmedAtUtc",
                table: "ShpShipments");
        }
    }
}
