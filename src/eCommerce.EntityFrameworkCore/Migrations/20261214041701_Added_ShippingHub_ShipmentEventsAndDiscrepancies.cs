using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace eCommerce.Migrations
{
    /// <inheritdoc />
    public partial class Added_ShippingHub_ShipmentEventsAndDiscrepancies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ShpCarrierStatusMappings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProviderCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ProviderStatusCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    InternalStatus = table.Column<int>(type: "integer", nullable: false),
                    IsConfirmedByCarrier = table.Column<bool>(type: "boolean", nullable: false),
                    Note = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    ApprovedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ApprovedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShpCarrierStatusMappings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ShpDiscrepancies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ShipmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    RunId = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    ExpectedStatus = table.Column<int>(type: "integer", nullable: false),
                    ActualStatus = table.Column<int>(type: "integer", nullable: true),
                    ExpectedAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    ActualAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    Currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: true),
                    ActualCurrency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: true),
                    DetectedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastSeenAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ResolvedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ResolutionNote = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShpDiscrepancies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ShpDiscrepancies_ShpShipments_ShipmentId",
                        column: x => x.ShipmentId,
                        principalTable: "ShpShipments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ShpShipmentEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProviderCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ProviderEventId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ProviderTrackingCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ProviderStatusCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    MappedStatus = table.Column<int>(type: "integer", nullable: true),
                    ProviderOccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReceivedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ProcessedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    AttemptCount = table.Column<int>(type: "integer", nullable: false),
                    PayloadHash = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    PayloadHashVersion = table.Column<int>(type: "integer", nullable: false),
                    RawPayloadMasked = table.Column<string>(type: "text", nullable: false),
                    SourceIp = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    FailureCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    CorrelationId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShpShipmentEvents", x => x.Id);
                    table.CheckConstraint("CK_ShpShipmentEvents_PayloadHash", "\"PayloadHash\" ~ '^[0-9a-f]{64}$'");
                });

            migrationBuilder.CreateIndex(
                name: "UX_ShpCarrierStatusMappings_Tenant_Provider_Code_EffectiveFrom",
                table: "ShpCarrierStatusMappings",
                columns: new[] { "TenantId", "ProviderCode", "ProviderStatusCode", "EffectiveFrom" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_ShpDiscrepancies_ShipmentId",
                table: "ShpDiscrepancies",
                column: "ShipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_ShpDiscrepancies_TenantId_ResolvedAtUtc_DetectedAtUtc",
                table: "ShpDiscrepancies",
                columns: new[] { "TenantId", "ResolvedAtUtc", "DetectedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_Open",
                table: "ShpDiscrepancies",
                columns: new[] { "TenantId", "ShipmentId", "Kind" },
                unique: true,
                filter: "\"ResolvedAtUtc\" IS NULL")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "UX_ShpDiscrepancies_TenantId_ShipmentId_Kind_RunId",
                table: "ShpDiscrepancies",
                columns: new[] { "TenantId", "ShipmentId", "Kind", "RunId" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_ShpShipmentEvents_PayloadHash",
                table: "ShpShipmentEvents",
                column: "PayloadHash");

            migrationBuilder.CreateIndex(
                name: "IX_ShpShipmentEvents_Tenant_TrackingCode_OccurredAt",
                table: "ShpShipmentEvents",
                columns: new[] { "TenantId", "ProviderTrackingCode", "ProviderOccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ShpShipmentEvents_TenantId_Status_ReceivedAtUtc",
                table: "ShpShipmentEvents",
                columns: new[] { "TenantId", "Status", "ReceivedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_ShpShipmentEvents_TenantId_ProviderCode_ProviderEventId",
                table: "ShpShipmentEvents",
                columns: new[] { "TenantId", "ProviderCode", "ProviderEventId" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            // ── SỔ APPEND-ONLY của `ShpShipmentEvents` (BR-005, D-541 #10, SHP-002-arch §4) — SQL thô, ngoài model EF ──
            // MỘT hàm, HAI trigger: PostgreSQL không cho `TRUNCATE ... FOR EACH ROW` và không cho hai trigger cùng tên trên một bảng (42710).
            // `TG_OP` được kiểm TRƯỚC khi đụng `OLD`/`NEW` (trigger statement không có dòng). `ERRCODE` cố định `23001` (restrict_violation).
            // UPDATE: chỉ được khi `OLD."Status" = 0` VÀ chỉ đổi 5 cột xử lý (danh sách TRẮNG ⇒ cột thêm sau tự bất biến;
            // `xmin` là cột hệ thống, không nằm trong `to_jsonb`).
            migrationBuilder.Sql("""
                CREATE FUNCTION shp_shipment_events_append_only() RETURNS trigger AS $$
                BEGIN
                    IF TG_OP IN ('DELETE', 'TRUNCATE') THEN
                        RAISE EXCEPTION 'ShpShipmentEvents là append-only (%): không được DELETE/TRUNCATE', TG_OP
                            USING ERRCODE = '23001';
                    END IF;

                    IF OLD."Status" <> 0 THEN
                        RAISE EXCEPTION 'ShpShipmentEvents là append-only (UPDATE): dòng đã xử lý (Status <> Received) là bất biến'
                            USING ERRCODE = '23001';
                    END IF;

                    IF (to_jsonb(NEW) - ARRAY['Status','AttemptCount','ProcessedAtUtc','FailureCode','MappedStatus'])
                       IS DISTINCT FROM
                       (to_jsonb(OLD) - ARRAY['Status','AttemptCount','ProcessedAtUtc','FailureCode','MappedStatus']) THEN
                        RAISE EXCEPTION 'ShpShipmentEvents là append-only (UPDATE): chỉ được đổi Status/AttemptCount/ProcessedAtUtc/FailureCode/MappedStatus'
                            USING ERRCODE = '23001';
                    END IF;

                    RETURN NEW;
                END;
                $$ LANGUAGE plpgsql;
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER "TR_ShpShipmentEvents_AppendOnly"
                    BEFORE UPDATE OR DELETE ON "ShpShipmentEvents"
                    FOR EACH ROW EXECUTE FUNCTION shp_shipment_events_append_only();
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER "TR_ShpShipmentEvents_NoTruncate"
                    BEFORE TRUNCATE ON "ShpShipmentEvents"
                    FOR EACH STATEMENT EXECUTE FUNCTION shp_shipment_events_append_only();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Trigger (CẢ HAI) TRƯỚC hàm TRƯỚC bảng (hàm không tự rơi theo bảng; DROP TABLE tự xoá trigger nhưng giữ tường minh cho đảo ngược rõ ràng).
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS \"TR_ShpShipmentEvents_NoTruncate\" ON \"ShpShipmentEvents\";");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS \"TR_ShpShipmentEvents_AppendOnly\" ON \"ShpShipmentEvents\";");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS shp_shipment_events_append_only();");

            migrationBuilder.DropTable(
                name: "ShpCarrierStatusMappings");

            migrationBuilder.DropTable(
                name: "ShpDiscrepancies");

            migrationBuilder.DropTable(
                name: "ShpShipmentEvents");
        }
    }
}
