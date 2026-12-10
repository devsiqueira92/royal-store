using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoyalStore.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SubscriptionHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TenantSubscriptionEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantSubscriptionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    FromStatus = table.Column<int>(type: "integer", nullable: true),
                    ToStatus = table.Column<int>(type: "integer", nullable: true),
                    Detail = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Source = table.Column<int>(type: "integer", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TenantSubscriptionEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TenantSubscriptionEvents_TenantSubscriptions_TenantSubscrip~",
                        column: x => x.TenantSubscriptionId,
                        principalTable: "TenantSubscriptions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TenantSubscriptionEvents_TenantId_OccurredAt",
                table: "TenantSubscriptionEvents",
                columns: new[] { "TenantId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_TenantSubscriptionEvents_TenantSubscriptionId",
                table: "TenantSubscriptionEvents",
                column: "TenantSubscriptionId");

            migrationBuilder.CreateIndex(
                name: "IX_TenantSubscriptionEvents_Type_OccurredAt",
                table: "TenantSubscriptionEvents",
                columns: new[] { "Type", "OccurredAt" });

            // Starting point for subscriptions that predate the history: their state today, dated at enrollment.
            migrationBuilder.Sql("""
                INSERT INTO "TenantSubscriptionEvents"
                    ("Id", "TenantId", "TenantSubscriptionId", "Type", "FromStatus", "ToStatus", "Detail", "Source",
                     "OccurredAt", "CreatedAt", "CreatedBy", "UpdatedAt", "UpdatedBy")
                SELECT gen_random_uuid(), s."TenantId", s."Id", 'subscription.backfilled', NULL, s."Status",
                       'cancelAtPeriodEnd=' || CASE WHEN s."CancelAtPeriodEnd" THEN 'true' ELSE 'false' END,
                       3, s."CreatedAt", now(), 'migration', now(), 'migration'
                FROM "TenantSubscriptions" s;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TenantSubscriptionEvents");
        }
    }
}
