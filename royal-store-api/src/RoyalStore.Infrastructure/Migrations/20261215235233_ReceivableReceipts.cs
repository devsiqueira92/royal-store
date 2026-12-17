using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoyalStore.Infrastructure.Migrations
{
    /// <summary>
    /// Installments can be received (baixa) and the receipt undone. Whether one is guaranteed is now stored, so a
    /// reversal knows what it reopens as: so far only guaranteed ones were scheduled (status 1).
    /// </summary>
    public partial class ReceivableReceipts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "FinancialAccountId",
                table: "SalePaymentReceivables",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Guaranteed",
                table: "SalePaymentReceivables",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""UPDATE "SalePaymentReceivables" SET "Guaranteed" = ("Status" = 1);""");

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "SalePaymentReceivables",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ReceivedAmount",
                table: "SalePaymentReceivables",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "ReceivedOn",
                table: "SalePaymentReceivables",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Version",
                table: "SalePaymentReceivables",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_SalePaymentReceivables_FinancialAccountId",
                table: "SalePaymentReceivables",
                column: "FinancialAccountId");

            migrationBuilder.AddForeignKey(
                name: "FK_SalePaymentReceivables_FinancialAccounts_FinancialAccountId",
                table: "SalePaymentReceivables",
                column: "FinancialAccountId",
                principalTable: "FinancialAccounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SalePaymentReceivables_FinancialAccounts_FinancialAccountId",
                table: "SalePaymentReceivables");

            migrationBuilder.DropIndex(
                name: "IX_SalePaymentReceivables_FinancialAccountId",
                table: "SalePaymentReceivables");

            migrationBuilder.DropColumn(
                name: "FinancialAccountId",
                table: "SalePaymentReceivables");

            migrationBuilder.DropColumn(
                name: "Guaranteed",
                table: "SalePaymentReceivables");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "SalePaymentReceivables");

            migrationBuilder.DropColumn(
                name: "ReceivedAmount",
                table: "SalePaymentReceivables");

            migrationBuilder.DropColumn(
                name: "ReceivedOn",
                table: "SalePaymentReceivables");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "SalePaymentReceivables");
        }
    }
}
