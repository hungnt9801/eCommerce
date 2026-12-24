using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace eCommerce.Migrations
{
    /// <inheritdoc />
    public partial class Added_Sales_ReturnRefunds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LastReceiptRevision",
                table: "OrdReturns",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RefundStatus",
                table: "OrdReturns",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxRefundedAmount",
                table: "OrdReturns",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "OrderDiscountAllocatedSnapshot",
                table: "OrdReturnLines",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OrderLineQuantitySnapshot",
                table: "OrdReturnLines",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "OrderTaxAllocatedSnapshot",
                table: "OrdReturnLines",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReturnedBeforeQuantity",
                table: "OrdReturnLines",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "CustomerLedgerPostedAtUtc",
                table: "OrdOrders",
                type: "timestamp with time zone",
                nullable: true);

            // Backfill (`SAL-006-arch` §4), sau AddColumn và trước CHECK. Không sửa `RefundAmount` cũ; hai cột phân bổ
            // để `NULL` là dấu "phiếu cũ sai tiền".
            // 1) Snapshot số lượng của dòng trả cũ.
            migrationBuilder.Sql(
                """
                UPDATE "OrdReturnLines" AS rl
                SET "OrderLineQuantitySnapshot" = COALESCE(
                        (SELECT ol."Quantity" FROM "OrdOrderLines" AS ol WHERE ol."Id" = rl."OrderLineId"), rl."Quantity"),
                    "ReturnedBeforeQuantity" = 0
                WHERE rl."OrderLineQuantitySnapshot" = 0;
                """);

            // 2) Trục tiền: Rejected(2)/Cancelled(3) ⇒ NotRequired(0); Closed(5) ⇒ Succeeded(3) nếu đã hoàn,
            // ngược lại NotRequired; phiếu còn mở ⇒ Pending(1).
            migrationBuilder.Sql(
                """
                UPDATE "OrdReturns"
                SET "RefundStatus" = CASE
                        WHEN "Status" IN (2, 3) THEN 0
                        WHEN "Status" = 5 THEN CASE WHEN "RefundedAmount" > 0 THEN 3 ELSE 0 END
                        ELSE 1
                    END
                WHERE "RefundStatus" = 0;
                """);

            migrationBuilder.CreateTable(
                name: "OrdRefunds",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReturnId = table.Column<Guid>(type: "uuid", nullable: false),
                    AttemptNo = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Currency = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Method = table.Column<int>(type: "integer", nullable: false),
                    ProviderCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    MerchantReference = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ProviderRefundId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    PaymentTransactionId = table.Column<Guid>(type: "uuid", nullable: true),
                    PaymentRefundId = table.Column<Guid>(type: "uuid", nullable: true),
                    IdempotencyKey = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    EvidenceReference = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    FailureCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    FailureReason = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CorrelationId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrdRefunds", x => x.Id);
                    table.CheckConstraint("CK_OrdRefunds_Amount_Duong", "\"Amount\" > 0");
                    table.CheckConstraint("CK_OrdRefunds_HoanTay_CoChungTu", "\"Method\" <> 1 OR length(btrim(coalesce(\"EvidenceReference\",''))) > 0");
                    table.CheckConstraint("CK_OrdRefunds_ThanhCong_CoBangChung", "\"Status\" <> 1 OR \"ProviderRefundId\" IS NOT NULL OR \"EvidenceReference\" IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_OrdRefunds_OrdReturns_ReturnId",
                        column: x => x.ReturnId,
                        principalTable: "OrdReturns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OrdReturns_TenantId_Status_GoodsStatus_RefundStatus",
                table: "OrdReturns",
                columns: new[] { "TenantId", "Status", "GoodsStatus", "RefundStatus" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrdReturns_Dong_TienDaXong",
                table: "OrdReturns",
                sql: "\"Status\" <> 5 OR \"RefundStatus\" IN (0,3)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrdReturnLines_Snapshot_HopLe",
                table: "OrdReturnLines",
                sql: "\"ReturnedBeforeQuantity\" >= 0 AND \"ReturnedBeforeQuantity\" + \"Quantity\" <= \"OrderLineQuantitySnapshot\"");

            migrationBuilder.CreateIndex(
                name: "IX_OrdRefunds_ReturnId",
                table: "OrdRefunds",
                column: "ReturnId");

            migrationBuilder.CreateIndex(
                name: "IX_OrdRefunds_TenantId_IdempotencyKey",
                table: "OrdRefunds",
                columns: new[] { "TenantId", "IdempotencyKey" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_OrdRefunds_TenantId_ProviderCode_ProviderRefundId",
                table: "OrdRefunds",
                columns: new[] { "TenantId", "ProviderCode", "ProviderRefundId" },
                unique: true,
                filter: "\"ProviderRefundId\" IS NOT NULL")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_OrdRefunds_TenantId_ReturnId_AttemptNo",
                table: "OrdRefunds",
                columns: new[] { "TenantId", "ReturnId", "AttemptNo" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_OrdRefunds_TenantId_ReturnId_Open",
                table: "OrdRefunds",
                columns: new[] { "TenantId", "ReturnId" },
                unique: true,
                filter: "\"Status\" IN (0,3)")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_OrdRefunds_TenantId_Status_OccurredAtUtc",
                table: "OrdRefunds",
                columns: new[] { "TenantId", "Status", "OccurredAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrdRefunds");

            migrationBuilder.DropIndex(
                name: "IX_OrdReturns_TenantId_Status_GoodsStatus_RefundStatus",
                table: "OrdReturns");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrdReturns_Dong_TienDaXong",
                table: "OrdReturns");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrdReturnLines_Snapshot_HopLe",
                table: "OrdReturnLines");

            migrationBuilder.DropColumn(
                name: "LastReceiptRevision",
                table: "OrdReturns");

            migrationBuilder.DropColumn(
                name: "RefundStatus",
                table: "OrdReturns");

            migrationBuilder.DropColumn(
                name: "TaxRefundedAmount",
                table: "OrdReturns");

            migrationBuilder.DropColumn(
                name: "OrderDiscountAllocatedSnapshot",
                table: "OrdReturnLines");

            migrationBuilder.DropColumn(
                name: "OrderLineQuantitySnapshot",
                table: "OrdReturnLines");

            migrationBuilder.DropColumn(
                name: "OrderTaxAllocatedSnapshot",
                table: "OrdReturnLines");

            migrationBuilder.DropColumn(
                name: "ReturnedBeforeQuantity",
                table: "OrdReturnLines");

            migrationBuilder.DropColumn(
                name: "CustomerLedgerPostedAtUtc",
                table: "OrdOrders");
        }
    }
}
