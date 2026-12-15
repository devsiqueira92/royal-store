using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoyalStore.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CashShiftStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "CashShifts",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Open");

            // Shifts closed before the status existed were all closed by hand.
            migrationBuilder.Sql("""UPDATE "CashShifts" SET "Status" = 'Closed' WHERE "ClosedAt" IS NOT NULL;""");

            migrationBuilder.AddColumn<DateTime>(
                name: "ValidatedAt",
                table: "CashShifts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CashShifts_TenantId_Status",
                table: "CashShifts",
                columns: new[] { "TenantId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CashShifts_TenantId_Status",
                table: "CashShifts");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "CashShifts");

            migrationBuilder.DropColumn(
                name: "ValidatedAt",
                table: "CashShifts");
        }
    }
}
