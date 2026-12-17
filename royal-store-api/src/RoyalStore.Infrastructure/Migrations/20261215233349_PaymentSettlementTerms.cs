using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoyalStore.Infrastructure.Migrations
{
    /// <summary>
    /// Payment methods say when their money reaches the store (D+N of the first installment and the days
    /// between the next ones), and a sale records the installments received after its day. Existing methods
    /// get their type's default terms, except those with an anticipation fee: until now it was charged as if
    /// everything was received on the day of the sale, so they keep that (0 and 0) and cost the same.
    /// </summary>
    public partial class PaymentSettlementTerms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SettlementDays",
                table: "Payments",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SettlementIntervalDays",
                table: "Payments",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // 3 credit card, 5 store card (crediário), 15 bank slip: D+30, D+60...; 4 debit card: D+1.
            // PaymentFees.Type 4 is anticipation.
            migrationBuilder.Sql("""
                UPDATE "Payments" p
                SET "SettlementDays" = CASE WHEN p."PaymentMethod" = 4 THEN 1 ELSE 30 END,
                    "SettlementIntervalDays" = CASE WHEN p."PaymentMethod" = 4 THEN 0 ELSE 30 END
                WHERE p."PaymentMethod" IN (3, 4, 5, 15)
                  AND NOT EXISTS (
                      SELECT 1 FROM "PaymentFees" f WHERE f."PaymentId" = p."Id" AND f."Type" = 4);
                """);

            migrationBuilder.CreateTable(
                name: "SalePaymentReceivables",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    SalePaymentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Installment = table.Column<int>(type: "integer", nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    FeeAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalePaymentReceivables", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SalePaymentReceivables_SalePayments_SalePaymentId",
                        column: x => x.SalePaymentId,
                        principalTable: "SalePayments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SalePaymentReceivables_SalePaymentId_Installment",
                table: "SalePaymentReceivables",
                columns: new[] { "SalePaymentId", "Installment" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SalePaymentReceivables_TenantId_Status_DueDate",
                table: "SalePaymentReceivables",
                columns: new[] { "TenantId", "Status", "DueDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SalePaymentReceivables");

            migrationBuilder.DropColumn(
                name: "SettlementDays",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "SettlementIntervalDays",
                table: "Payments");
        }
    }
}
