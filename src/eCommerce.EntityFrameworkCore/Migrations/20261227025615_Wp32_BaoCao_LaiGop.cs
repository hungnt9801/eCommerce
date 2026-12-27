using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace eCommerce.Migrations
{
    /// <inheritdoc />
    public partial class Wp32_BaoCao_LaiGop : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // SỬA TAY `false` -> `true` (`REP-002-arch` §7.2): dòng fact cũ là "chưa chụp giá vốn", và `false` + giá vốn NULL vi phạm CHECK bên dưới.
            migrationBuilder.AddColumn<bool>(
                name: "CostMissing",
                table: "RptFactSalesLines",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CostUnitAmount",
                table: "RptFactSalesLines",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ChannelFeeAmount",
                table: "RptAggDailySales",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ChannelFeeMissingCount",
                table: "RptAggDailySales",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SettlementPendingCount",
                table: "RptAggDailySales",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ShippingFeeActualAmount",
                table: "RptAggDailySales",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ShippingFeeMissingCount",
                table: "RptAggDailySales",
                type: "integer",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_RptFactSalesLines_GiaVon_CoCo",
                table: "RptFactSalesLines",
                sql: "\"CostMissing\" = (\"CostUnitAmount\" IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RptFactSalesLines_GiaVon_KhongAm",
                table: "RptFactSalesLines",
                sql: "\"CostUnitAmount\" IS NULL OR \"CostUnitAmount\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RptAggDailySales_Phi_CungCo",
                table: "RptAggDailySales",
                sql: "num_nulls(\"ChannelFeeAmount\", \"ShippingFeeActualAmount\", \"SettlementPendingCount\", \"ShippingFeeMissingCount\", \"ChannelFeeMissingCount\") IN (0, 5)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_RptFactSalesLines_GiaVon_CoCo",
                table: "RptFactSalesLines");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RptFactSalesLines_GiaVon_KhongAm",
                table: "RptFactSalesLines");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RptAggDailySales_Phi_CungCo",
                table: "RptAggDailySales");

            migrationBuilder.DropColumn(
                name: "CostMissing",
                table: "RptFactSalesLines");

            migrationBuilder.DropColumn(
                name: "CostUnitAmount",
                table: "RptFactSalesLines");

            migrationBuilder.DropColumn(
                name: "ChannelFeeAmount",
                table: "RptAggDailySales");

            migrationBuilder.DropColumn(
                name: "ChannelFeeMissingCount",
                table: "RptAggDailySales");

            migrationBuilder.DropColumn(
                name: "SettlementPendingCount",
                table: "RptAggDailySales");

            migrationBuilder.DropColumn(
                name: "ShippingFeeActualAmount",
                table: "RptAggDailySales");

            migrationBuilder.DropColumn(
                name: "ShippingFeeMissingCount",
                table: "RptAggDailySales");
        }
    }
}
