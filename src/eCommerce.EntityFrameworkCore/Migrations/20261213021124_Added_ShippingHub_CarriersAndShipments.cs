using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace eCommerce.Migrations
{
    /// <inheritdoc />
    public partial class Added_ShippingHub_CarriersAndShipments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ShpCarriers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProviderCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    AddressModel = table.Column<int>(type: "integer", nullable: false),
                    ConfigKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShpCarriers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ShpShipments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderNumber = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Generation = table.Column<int>(type: "integer", nullable: false),
                    ChannelCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    ProviderCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ClientOrderCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ProviderTrackingCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    StatusSource = table.Column<int>(type: "integer", nullable: false),
                    ConfirmedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PendingConfirmStatus = table.Column<int>(type: "integer", nullable: true),
                    ProviderStatusCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    LastProviderEventAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    SlaDueAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReconcileAttemptCount = table.Column<int>(type: "integer", nullable: false),
                    LastReconciledAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CodAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CodCurrency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    ShippingFee = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    ShippingFeeCurrency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: true),
                    EstimatedShippingFee = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    SubmitAttemptCount = table.Column<int>(type: "integer", nullable: false),
                    TotalWeightGrams = table.Column<int>(type: "integer", nullable: true),
                    RecipientName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    RecipientPhone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    DeliverySchemaVersion = table.Column<int>(type: "integer", nullable: true),
                    DeliveryTinhCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    DeliveryHuyenCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    DeliveryXaCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    DeliveryTenTinh = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    DeliveryTenHuyen = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    DeliveryTenXa = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    DeliverySoNhaDuong = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    DeliveryDiaChiDayDu = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true),
                    FailureCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    FailureReason = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShpShipments", x => x.Id);
                    table.CheckConstraint("CK_ShpShipments_BR004", "(\"Status\" NOT IN (7, 8)) OR (\"ConfirmedAtUtc\" IS NOT NULL AND \"StatusSource\" = 1)");
                    table.CheckConstraint("CK_ShpShipments_ClientOrderCode", "\"ClientOrderCode\" <> ''");
                    table.CheckConstraint("CK_ShpShipments_CodCurrency", "\"CodCurrency\" ~ '^[A-Z]{3}$'");
                    table.CheckConstraint("CK_ShpShipments_Created_TrackingCode", "\"Status\" <> 0 OR \"ProviderTrackingCode\" IS NOT NULL");
                    table.CheckConstraint("CK_ShpShipments_Generation", "\"Generation\" >= 1");
                    table.CheckConstraint("CK_ShpShipments_PhiKhiCoTrangThaiHang", "\"Status\" IN (9, 10, 11, 12) OR (\"ShippingFee\" IS NOT NULL AND \"ShippingFeeCurrency\" IS NOT NULL)");
                    table.CheckConstraint("CK_ShpShipments_ShippingFeeCurrency", "\"ShippingFeeCurrency\" ~ '^[A-Z]{3}$'");
                    table.CheckConstraint("CK_ShpShipments_TienKhongAm", "\"CodAmount\" >= 0 AND \"ShippingFee\" >= 0 AND \"EstimatedShippingFee\" >= 0");
                });

            migrationBuilder.CreateTable(
                name: "ShpShippingServices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CarrierId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProviderServiceId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShpShippingServices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ShpShippingServices_ShpCarriers_CarrierId",
                        column: x => x.CarrierId,
                        principalTable: "ShpCarriers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ShpShipmentCreateAttempts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ShipmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    AttemptNo = table.Column<int>(type: "integer", nullable: false),
                    ClientOrderCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Result = table.Column<int>(type: "integer", nullable: false),
                    ProviderTrackingCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    FailureCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    FailureMessage = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    RequestPayloadHash = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    DurationMs = table.Column<int>(type: "integer", nullable: false),
                    CorrelationId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShpShipmentCreateAttempts", x => x.Id);
                    table.CheckConstraint("CK_ShpShipmentCreateAttempts_AttemptNo", "(\"Result\" = 4 AND \"AttemptNo\" = 0) OR (\"Result\" <> 4 AND \"AttemptNo\" >= 1)");
                    table.CheckConstraint("CK_ShpShipmentCreateAttempts_Created_TrackingCode", "\"Result\" <> 0 OR \"ProviderTrackingCode\" IS NOT NULL");
                    table.CheckConstraint("CK_ShpShipmentCreateAttempts_PayloadHash", "\"RequestPayloadHash\" ~ '^[0-9a-f]{64}$'");
                    table.ForeignKey(
                        name: "FK_ShpShipmentCreateAttempts_ShpShipments_ShipmentId",
                        column: x => x.ShipmentId,
                        principalTable: "ShpShipments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ShpShippingRates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ShippingServiceId = table.Column<Guid>(type: "uuid", nullable: false),
                    FromProvinceCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ToProvinceCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    WeightFromGrams = table.Column<int>(type: "integer", nullable: false),
                    WeightToGrams = table.Column<int>(type: "integer", nullable: true),
                    BaseFee = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    BaseFeeCurrency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    ExtraFeePerKg = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    Source = table.Column<int>(type: "integer", nullable: false),
                    SyncedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShpShippingRates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ShpShippingRates_ShpShippingServices_ShippingServiceId",
                        column: x => x.ShippingServiceId,
                        principalTable: "ShpShippingServices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "UX_ShpCarriers_TenantId_ProviderCode",
                table: "ShpCarriers",
                columns: new[] { "TenantId", "ProviderCode" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_ShpShipmentCreateAttempts_ShipmentId",
                table: "ShpShipmentCreateAttempts",
                column: "ShipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_ShpShipmentCreateAttempts_TenantId_ClientOrderCode",
                table: "ShpShipmentCreateAttempts",
                columns: new[] { "TenantId", "ClientOrderCode" });

            migrationBuilder.CreateIndex(
                name: "UX_ShpShipmentCreateAttempts_TenantId_ShipmentId_AttemptNo",
                table: "ShpShipmentCreateAttempts",
                columns: new[] { "TenantId", "ShipmentId", "AttemptNo" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "UX_ShpShipmentCreateAttempts_TenantId_ShipmentId_Result_Created",
                table: "ShpShipmentCreateAttempts",
                columns: new[] { "TenantId", "ShipmentId", "Result" },
                unique: true,
                filter: "\"Result\" = 0")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_ShpShipments_TenantId_OrderId",
                table: "ShpShipments",
                columns: new[] { "TenantId", "OrderId" });

            migrationBuilder.CreateIndex(
                name: "IX_ShpShipments_TenantId_ProviderCode_LastReconciled_Pending",
                table: "ShpShipments",
                columns: new[] { "TenantId", "ProviderCode", "LastReconciledAtUtc" },
                filter: "\"PendingConfirmStatus\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ShpShipments_TenantId_ProviderCode_LastReconciledAtUtc",
                table: "ShpShipments",
                columns: new[] { "TenantId", "ProviderCode", "LastReconciledAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ShpShipments_TenantId_Status_SlaDueAtUtc",
                table: "ShpShipments",
                columns: new[] { "TenantId", "Status", "SlaDueAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ShpShipments_TenantId_Status_SubmitAttemptCount",
                table: "ShpShipments",
                columns: new[] { "TenantId", "Status", "SubmitAttemptCount" });

            migrationBuilder.CreateIndex(
                name: "UX_ShpShipments_TenantId_OrderId_Generation",
                table: "ShpShipments",
                columns: new[] { "TenantId", "OrderId", "Generation" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "UX_ShpShipments_TenantId_ProviderCode_ClientOrderCode",
                table: "ShpShipments",
                columns: new[] { "TenantId", "ProviderCode", "ClientOrderCode" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "UX_ShpShipments_TenantId_ProviderCode_ProviderTrackingCode",
                table: "ShpShipments",
                columns: new[] { "TenantId", "ProviderCode", "ProviderTrackingCode" },
                unique: true,
                filter: "\"ProviderTrackingCode\" IS NOT NULL")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_ShpShippingRates_ShippingServiceId",
                table: "ShpShippingRates",
                column: "ShippingServiceId");

            migrationBuilder.CreateIndex(
                name: "UX_ShpShippingRates_Tenant_Service_From_To_Weight_Effective",
                table: "ShpShippingRates",
                columns: new[] { "TenantId", "ShippingServiceId", "FromProvinceCode", "ToProvinceCode", "WeightFromGrams", "EffectiveFrom" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_ShpShippingServices_CarrierId",
                table: "ShpShippingServices",
                column: "CarrierId");

            migrationBuilder.CreateIndex(
                name: "UX_ShpShippingServices_Tenant_Carrier_ProviderSvc_Effective",
                table: "ShpShippingServices",
                columns: new[] { "TenantId", "CarrierId", "ProviderServiceId", "EffectiveFrom" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ShpShipmentCreateAttempts");

            migrationBuilder.DropTable(
                name: "ShpShippingRates");

            migrationBuilder.DropTable(
                name: "ShpShipments");

            migrationBuilder.DropTable(
                name: "ShpShippingServices");

            migrationBuilder.DropTable(
                name: "ShpCarriers");
        }
    }
}
