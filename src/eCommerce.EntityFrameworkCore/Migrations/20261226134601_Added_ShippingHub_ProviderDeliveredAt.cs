using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace eCommerce.Migrations
{
    /// <inheritdoc />
    public partial class Added_ShippingHub_ProviderDeliveredAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ProviderDeliveredAtUtc",
                table: "ShpShipments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShpShipments_TenantId_ConfirmedAt_Delivered",
                table: "ShpShipments",
                columns: new[] { "TenantId", "ConfirmedAtUtc", "Id" },
                filter: "\"Status\" = 7");

            migrationBuilder.CreateIndex(
                name: "IX_ShpShipments_TenantId_ProviderDeliveredAt_Delivered",
                table: "ShpShipments",
                columns: new[] { "TenantId", "ProviderDeliveredAtUtc" },
                filter: "\"Status\" = 7 AND \"ProviderDeliveredAtUtc\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ShpShipments_ProviderDeliveredAt",
                table: "ShpShipments",
                sql: "\"ProviderDeliveredAtUtc\" IS NULL OR (\"Status\" = 7 AND \"ProviderDeliveredAtUtc\" <= \"ConfirmedAtUtc\")");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ShpShipments_TenantId_ConfirmedAt_Delivered",
                table: "ShpShipments");

            migrationBuilder.DropIndex(
                name: "IX_ShpShipments_TenantId_ProviderDeliveredAt_Delivered",
                table: "ShpShipments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ShpShipments_ProviderDeliveredAt",
                table: "ShpShipments");

            migrationBuilder.DropColumn(
                name: "ProviderDeliveredAtUtc",
                table: "ShpShipments");
        }
    }
}
