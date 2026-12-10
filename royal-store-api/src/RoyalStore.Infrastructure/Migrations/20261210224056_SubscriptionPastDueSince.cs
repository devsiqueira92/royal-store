using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoyalStore.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SubscriptionPastDueSince : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PastDueSince",
                table: "TenantSubscriptions",
                type: "timestamp with time zone",
                nullable: true);

            // Stores already behind (PastDue = 3, Unpaid = 4): the grace period counts from the last failed payment.
            migrationBuilder.Sql(
                """
                UPDATE "TenantSubscriptions"
                SET "PastDueSince" = COALESCE("LastPaymentFailedAt", now())
                WHERE "Status" IN (3, 4) AND "PastDueSince" IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PastDueSince",
                table: "TenantSubscriptions");
        }
    }
}
