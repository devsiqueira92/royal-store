using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoyalStore.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ContactConsent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Nothing is lost: the column was always false, and no code ever read it.
            migrationBuilder.DropColumn(
                name: "TermsAccepted",
                table: "Customers");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ContactAcceptedAt",
                table: "Customers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ContactTermsVersion",
                table: "Customers",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ContactConsentEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Action = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    TermsVersion = table.Column<int>(type: "integer", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContactConsentEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ContactConsentEntries_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Customers_ContactConsent_Complete",
                table: "Customers",
                sql: "(\"ContactAcceptedAt\" IS NULL) = (\"ContactTermsVersion\" IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_ContactConsentEntries_CustomerId",
                table: "ContactConsentEntries",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_ContactConsentEntries_TenantId",
                table: "ContactConsentEntries",
                column: "TenantId");

            // The rows are the proof of what a customer accepted, so none can be changed. They can be deleted, because
            // the erasure of a store (068) has to take everything.
            migrationBuilder.Sql(
                """
                CREATE FUNCTION fn_contact_consent_entries_insert_only()
                RETURNS trigger
                LANGUAGE plpgsql
                AS $$
                BEGIN
                    RAISE EXCEPTION 'A recorded contact consent cannot be changed. Insert another entry instead.'
                        USING ERRCODE = 'object_not_in_prerequisite_state';
                END;
                $$;

                CREATE TRIGGER trg_contact_consent_entries_insert_only
                BEFORE UPDATE ON "ContactConsentEntries"
                FOR EACH ROW EXECUTE FUNCTION fn_contact_consent_entries_insert_only();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ContactConsentEntries");

            migrationBuilder.Sql("DROP FUNCTION fn_contact_consent_entries_insert_only();");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Customers_ContactConsent_Complete",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "ContactAcceptedAt",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "ContactTermsVersion",
                table: "Customers");

            migrationBuilder.AddColumn<bool>(
                name: "TermsAccepted",
                table: "Customers",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }
    }
}
