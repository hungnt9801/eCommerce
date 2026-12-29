using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace eCommerce.Migrations
{
    /// <inheritdoc />
    public partial class Wp33_BaoCao_TonKho_Kenh : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_RepRunLogs_Projection_HopLe",
                table: "RepRunLogs");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RepConsistencyChecks_MismatchKind_HopLe",
                table: "RepConsistencyChecks");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RepConsistencyChecks_Projection_HopLe",
                table: "RepConsistencyChecks");

            migrationBuilder.CreateTable(
                name: "RptChannelDailyPerformance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    BusinessDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ChannelCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ChannelShopId = table.Column<Guid>(type: "uuid", nullable: true),
                    GrossOrders = table.Column<int>(type: "integer", nullable: false),
                    CancelledOrders = table.Column<int>(type: "integer", nullable: false),
                    ReturnedOrders = table.Column<int>(type: "integer", nullable: false),
                    UnitsSold = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    RevenueOrderCount = table.Column<int>(type: "integer", nullable: false),
                    GrossRevenueAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    DiscountAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    TaxAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ShippingCollectedAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ChannelFeeEstimatedAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    ChannelFeeActualAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    NetRevenueAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    RefundAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    AovAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    GrossMargin1Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    GrossMargin2Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    ShippingFeeMissingCount = table.Column<int>(type: "integer", nullable: false),
                    ChannelFeeMissingCount = table.Column<int>(type: "integer", nullable: false),
                    CostMissing = table.Column<bool>(type: "boolean", nullable: false),
                    SettlementPending = table.Column<bool>(type: "boolean", nullable: false),
                    CodUnreconciled = table.Column<bool>(type: "boolean", nullable: false),
                    UnclassifiedTaxSkuCount = table.Column<int>(type: "integer", nullable: false),
                    Currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    RunId = table.Column<Guid>(type: "uuid", nullable: false),
                    LastAggregatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RptChannelDailyPerformance", x => x.Id);
                    table.CheckConstraint("CK_RptChannelDailyPerformance_LaiGop1_CoCo", "\"CostMissing\" = (\"GrossMargin1Amount\" IS NULL)");
                    table.CheckConstraint("CK_RptChannelDailyPerformance_LaiGop2_CungTrong", "(\"GrossMargin1Amount\" IS NULL) = (\"GrossMargin2Amount\" IS NULL)");
                    table.CheckConstraint("CK_RptChannelDailyPerformance_PhiSanThucTe_ChoDoiSoat", "\"SettlementPending\" OR \"ChannelFeeActualAmount\" IS NULL");
                });

            migrationBuilder.CreateTable(
                name: "RptInventoryDailySnapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    BusinessDate = table.Column<DateOnly>(type: "date", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sku = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    OpeningQty = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    ReceiptQty = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    SaleQty = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    ReturnQty = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    AdjustmentDelta = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    TransferInQty = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    TransferOutQty = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    ClosingOnHand = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    ClosingReserved = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    ClosingAvailable = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    InventoryValueAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    Currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    CostMissing = table.Column<bool>(type: "boolean", nullable: false),
                    LastAggregatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RunId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RptInventoryDailySnapshots", x => x.Id);
                    table.CheckConstraint("CK_RptInventoryDailySnapshots_GiaTri_CoCo", "\"CostMissing\" = (\"InventoryValueAmount\" IS NULL)");
                    table.CheckConstraint("CK_RptInventoryDailySnapshots_KhaDung_TrongKhoang", "\"ClosingAvailable\" >= 0 AND \"ClosingAvailable\" <= \"ClosingOnHand\" - \"ClosingReserved\"");
                    table.CheckConstraint("CK_RptInventoryDailySnapshots_TonCuoi_KhongAm", "\"ClosingOnHand\" >= 0 AND \"ClosingReserved\" >= 0");
                });

            migrationBuilder.CreateTable(
                name: "RptInventoryTurnover",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    PeriodStart = table.Column<DateOnly>(type: "date", nullable: false),
                    PeriodEnd = table.Column<DateOnly>(type: "date", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sku = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    OpeningQty = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    ClosingQty = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    AverageQty = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    CogsAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    OpeningValueAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    ClosingValueAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    TurnoverRatio = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    DaysOfInventory = table.Column<int>(type: "integer", nullable: true),
                    MovementClass = table.Column<int>(type: "integer", nullable: false),
                    CoveredDays = table.Column<int>(type: "integer", nullable: false),
                    CostMissing = table.Column<bool>(type: "boolean", nullable: false),
                    Currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    RunId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RptInventoryTurnover", x => x.Id);
                    table.CheckConstraint("CK_RptInventoryTurnover_GiaVon_CoCo", "\"CostMissing\" = (\"CogsAmount\" IS NULL) AND \"CostMissing\" = (\"OpeningValueAmount\" IS NULL) AND \"CostMissing\" = (\"ClosingValueAmount\" IS NULL)");
                    table.CheckConstraint("CK_RptInventoryTurnover_MovementClass_HopLe", "\"MovementClass\" BETWEEN 0 AND 4");
                    table.CheckConstraint("CK_RptInventoryTurnover_ThieuGiaVon_KhongVongQuay", "NOT \"CostMissing\" OR (\"TurnoverRatio\" IS NULL AND \"DaysOfInventory\" IS NULL)");
                });

            migrationBuilder.CreateTable(
                name: "RptLaneMarks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    Projection = table.Column<short>(type: "smallint", nullable: false),
                    ReadThroughUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastSuccessAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RptLaneMarks", x => x.Id);
                    table.CheckConstraint("CK_RptLaneMarks_Projection_HopLe", "\"Projection\" IN (2, 3, 4)");
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_RepRunLogs_Projection_HopLe",
                table: "RepRunLogs",
                sql: "\"Projection\" IN (0, 1, 2, 3, 4)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RepConsistencyChecks_MismatchKind_HopLe",
                table: "RepConsistencyChecks",
                sql: "\"MismatchKind\" IN (0, 1, 2, 3, 4, 5, 6)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RepConsistencyChecks_Projection_HopLe",
                table: "RepConsistencyChecks",
                sql: "\"Projection\" IN (0, 1, 2, 3, 4)");

            migrationBuilder.CreateIndex(
                name: "IX_OrdStatusHistory_TenantId_CreationTime",
                table: "OrdStatusHistory",
                columns: new[] { "TenantId", "CreationTime" });

            migrationBuilder.CreateIndex(
                name: "IX_OrdOrders_TenantId_CreationTime",
                table: "OrdOrders",
                columns: new[] { "TenantId", "CreationTime" });

            migrationBuilder.CreateIndex(
                name: "IX_InvStockLedger_TenantId_CreationTime",
                table: "InvStockLedger",
                columns: new[] { "TenantId", "CreationTime" });

            migrationBuilder.CreateIndex(
                name: "IX_InvStockLedger_TenantId_OccurredAt",
                table: "InvStockLedger",
                columns: new[] { "TenantId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_RptChannelDailyPerformance_TenantId_Kenh_Ngay",
                table: "RptChannelDailyPerformance",
                columns: new[] { "TenantId", "ChannelCode", "BusinessDate" });

            migrationBuilder.CreateIndex(
                name: "UX_RptChannelDailyPerformance_TenantId_Ngay_Kenh_Shop",
                table: "RptChannelDailyPerformance",
                columns: new[] { "TenantId", "BusinessDate", "ChannelCode", "ChannelShopId" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_RptInventoryDailySnapshots_TenantId_Kho_Sku_Ngay",
                table: "RptInventoryDailySnapshots",
                columns: new[] { "TenantId", "WarehouseId", "Sku", "BusinessDate" });

            migrationBuilder.CreateIndex(
                name: "UX_RptInventoryDailySnapshots_TenantId_Ngay_Kho_Sku",
                table: "RptInventoryDailySnapshots",
                columns: new[] { "TenantId", "BusinessDate", "WarehouseId", "Sku" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_RptInventoryTurnover_TenantId_CuoiKy_PhanLoai",
                table: "RptInventoryTurnover",
                columns: new[] { "TenantId", "PeriodEnd", "MovementClass" });

            migrationBuilder.CreateIndex(
                name: "UX_RptInventoryTurnover_TenantId_Ky_Kho_Sku",
                table: "RptInventoryTurnover",
                columns: new[] { "TenantId", "PeriodStart", "PeriodEnd", "WarehouseId", "Sku" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "UX_RptLaneMarks_TenantId_Projection",
                table: "RptLaneMarks",
                columns: new[] { "TenantId", "Projection" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RptChannelDailyPerformance");

            migrationBuilder.DropTable(
                name: "RptInventoryDailySnapshots");

            migrationBuilder.DropTable(
                name: "RptInventoryTurnover");

            migrationBuilder.DropTable(
                name: "RptLaneMarks");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RepRunLogs_Projection_HopLe",
                table: "RepRunLogs");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RepConsistencyChecks_MismatchKind_HopLe",
                table: "RepConsistencyChecks");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RepConsistencyChecks_Projection_HopLe",
                table: "RepConsistencyChecks");

            migrationBuilder.DropIndex(
                name: "IX_OrdStatusHistory_TenantId_CreationTime",
                table: "OrdStatusHistory");

            migrationBuilder.DropIndex(
                name: "IX_OrdOrders_TenantId_CreationTime",
                table: "OrdOrders");

            migrationBuilder.DropIndex(
                name: "IX_InvStockLedger_TenantId_CreationTime",
                table: "InvStockLedger");

            migrationBuilder.DropIndex(
                name: "IX_InvStockLedger_TenantId_OccurredAt",
                table: "InvStockLedger");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RepRunLogs_Projection_HopLe",
                table: "RepRunLogs",
                sql: "\"Projection\" IN (0, 1)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RepConsistencyChecks_MismatchKind_HopLe",
                table: "RepConsistencyChecks",
                sql: "\"MismatchKind\" IN (0, 1, 2, 3, 4)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RepConsistencyChecks_Projection_HopLe",
                table: "RepConsistencyChecks",
                sql: "\"Projection\" IN (0, 1)");
        }
    }
}
