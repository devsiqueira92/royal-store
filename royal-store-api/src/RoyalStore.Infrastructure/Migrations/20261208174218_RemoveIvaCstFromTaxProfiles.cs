using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoyalStore.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoveIvaCstFromTaxProfiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IvaCst",
                table: "TaxProfileTemplates");

            migrationBuilder.DropColumn(
                name: "IvaCst",
                table: "Products");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IvaCst",
                table: "TaxProfileTemplates",
                type: "character varying(4)",
                maxLength: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IvaCst",
                table: "Products",
                type: "character varying(4)",
                maxLength: 4,
                nullable: true);
        }
    }
}
