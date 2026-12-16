using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace eCommerce.Migrations
{
    /// <inheritdoc />
    public partial class Added_Addr003_LedgerCodeSchemaVersionChecks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_AddrNormalizationLedger_FromCodeHasSchemaVersion",
                table: "AddrNormalizationLedger",
                sql: "(\"FromProvinceCode\" IS NULL AND \"FromDistrictCode\" IS NULL AND \"FromWardCode\" IS NULL) OR \"FromSchemaVersion\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AddrNormalizationLedger_ToCodeHasSchemaVersion",
                table: "AddrNormalizationLedger",
                sql: "(\"ToProvinceCode\" IS NULL AND \"ToWardCode\" IS NULL) OR \"ToSchemaVersion\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_AddrNormalizationLedger_FromCodeHasSchemaVersion",
                table: "AddrNormalizationLedger");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AddrNormalizationLedger_ToCodeHasSchemaVersion",
                table: "AddrNormalizationLedger");
        }
    }
}
