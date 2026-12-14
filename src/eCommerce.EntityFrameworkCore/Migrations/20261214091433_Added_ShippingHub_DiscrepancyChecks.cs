using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace eCommerce.Migrations
{
    /// <inheritdoc />
    public partial class Added_ShippingHub_DiscrepancyChecks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_ShpDiscrepancies_ActualAmount_Currency",
                table: "ShpDiscrepancies",
                sql: "\"ActualAmount\" IS NULL OR \"ActualCurrency\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ShpDiscrepancies_ActualCurrency",
                table: "ShpDiscrepancies",
                sql: "\"ActualCurrency\" ~ '^[A-Z]{3}$'");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ShpDiscrepancies_ActualStatus",
                table: "ShpDiscrepancies",
                sql: "\"ActualStatus\" IS NOT NULL OR \"Kind\" NOT IN (0, 2)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ShpDiscrepancies_ActualAmount_Currency",
                table: "ShpDiscrepancies");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ShpDiscrepancies_ActualCurrency",
                table: "ShpDiscrepancies");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ShpDiscrepancies_ActualStatus",
                table: "ShpDiscrepancies");
        }
    }
}
