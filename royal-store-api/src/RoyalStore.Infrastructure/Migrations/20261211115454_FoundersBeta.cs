using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoyalStore.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FoundersBeta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LaunchSignups");

            migrationBuilder.DropTable(
                name: "LaunchVisits");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ContactConsentAcceptedAt",
                table: "Tenants",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ContactConsentVersion",
                table: "Tenants",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "StoreSurveys",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Segment = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    InventoryControl = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    UsesManagementSystem = table.Column<bool>(type: "boolean", nullable: false),
                    CurrentSystem = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AcquisitionChannel = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StoreSurveys", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StoreSurveys_TenantId",
                table: "StoreSurveys",
                column: "TenantId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StoreSurveys");

            migrationBuilder.DropColumn(
                name: "ContactConsentAcceptedAt",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "ContactConsentVersion",
                table: "Tenants");

            migrationBuilder.CreateTable(
                name: "LaunchSignups",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AcceptedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Email = table.Column<string>(type: "text", nullable: true),
                    EmailHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Phone = table.Column<string>(type: "text", nullable: true),
                    PhoneHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    StoreName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    TermsVersion = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LaunchSignups", x => x.Id);
                    table.CheckConstraint("CK_LaunchSignups_Contact", "\"Email\" IS NOT NULL OR \"Phone\" IS NOT NULL");
                });

            migrationBuilder.CreateTable(
                name: "LaunchVisits",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    VisitedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LaunchVisits", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LaunchSignups_AcceptedAt_Id",
                table: "LaunchSignups",
                columns: new[] { "AcceptedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_LaunchSignups_EmailHash",
                table: "LaunchSignups",
                column: "EmailHash",
                unique: true,
                filter: "\"EmailHash\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LaunchSignups_PhoneHash",
                table: "LaunchSignups",
                column: "PhoneHash",
                unique: true,
                filter: "\"PhoneHash\" IS NOT NULL");
        }
    }
}
