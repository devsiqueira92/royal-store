using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoyalStore.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ProfileDocumentAndUseLoyaltyPreference : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Profiles_TenantId_CpfHash",
                table: "Profiles");

            migrationBuilder.RenameColumn(
                name: "CpfHash",
                table: "Profiles",
                newName: "DocumentHash");

            migrationBuilder.RenameColumn(
                name: "Cpf",
                table: "Profiles",
                newName: "Document");

            migrationBuilder.AddColumn<bool>(
                name: "UseLoyalty",
                table: "UserPreferences",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateIndex(
                name: "IX_Profiles_TenantId_DocumentHash",
                table: "Profiles",
                columns: new[] { "TenantId", "DocumentHash" },
                unique: true,
                filter: "\"DocumentHash\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Profiles_TenantId_DocumentHash",
                table: "Profiles");

            migrationBuilder.DropColumn(
                name: "UseLoyalty",
                table: "UserPreferences");

            migrationBuilder.RenameColumn(
                name: "DocumentHash",
                table: "Profiles",
                newName: "CpfHash");

            migrationBuilder.RenameColumn(
                name: "Document",
                table: "Profiles",
                newName: "Cpf");

            migrationBuilder.CreateIndex(
                name: "IX_Profiles_TenantId_CpfHash",
                table: "Profiles",
                columns: new[] { "TenantId", "CpfHash" },
                unique: true,
                filter: "\"CpfHash\" IS NOT NULL");
        }
    }
}
