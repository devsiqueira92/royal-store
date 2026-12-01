using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoyalStore.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SupplierPostalAddress : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Address",
                table: "Suppliers",
                newName: "Street");

            // Zip codes are stored digits-only from now on (PostalAddress): strip the mask from
            // existing ones and drop what can't be a zip code, or varchar(8) would reject them.
            migrationBuilder.Sql("""
                UPDATE "Suppliers"
                SET "ZipCode" = NULLIF(regexp_replace("ZipCode", '[^0-9]', '', 'g'), '')
                WHERE "ZipCode" IS NOT NULL;

                UPDATE "Suppliers"
                SET "ZipCode" = NULL
                WHERE length("ZipCode") <> 8;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "ZipCode",
                table: "Suppliers",
                type: "character varying(8)",
                maxLength: 8,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Complement",
                table: "Suppliers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Neighborhood",
                table: "Suppliers",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Number",
                table: "Suppliers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "State",
                table: "Suppliers",
                type: "character varying(2)",
                maxLength: 2,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Complement",
                table: "Suppliers");

            migrationBuilder.DropColumn(
                name: "Neighborhood",
                table: "Suppliers");

            migrationBuilder.DropColumn(
                name: "Number",
                table: "Suppliers");

            migrationBuilder.DropColumn(
                name: "State",
                table: "Suppliers");

            migrationBuilder.RenameColumn(
                name: "Street",
                table: "Suppliers",
                newName: "Address");

            migrationBuilder.AlterColumn<string>(
                name: "ZipCode",
                table: "Suppliers",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(8)",
                oldMaxLength: 8,
                oldNullable: true);
        }
    }
}
