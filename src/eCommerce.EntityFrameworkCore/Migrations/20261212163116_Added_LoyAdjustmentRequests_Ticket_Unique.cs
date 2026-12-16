using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace eCommerce.Migrations
{
    /// <inheritdoc />
    public partial class Added_LoyAdjustmentRequests_Ticket_Unique : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "UX_LoyAdjustmentRequests_TenantId_CustomerId_TicketId",
                table: "LoyAdjustmentRequests",
                columns: new[] { "TenantId", "CustomerId", "TicketId" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_LoyAdjustmentRequests_TenantId_CustomerId_TicketId",
                table: "LoyAdjustmentRequests");
        }
    }
}
