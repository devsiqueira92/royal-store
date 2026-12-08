using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoyalStore.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UnitOfMeasureCodes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The product form stored the id of the unit option instead of its code, and that id went out on the
            // NFC-e (uCom), which takes up to 6 characters. Each id becomes the code of the store's option.
            migrationBuilder.Sql("""
                UPDATE "Products" p
                SET "UnitOfMeasure" = o."Code"
                FROM "UnitMeasureOptions" o
                WHERE p."UnitOfMeasure" = o."Id"::text AND p."TenantId" = o."TenantId";

                UPDATE "SaleItems" i
                SET "UnitMeasure" = o."Code"
                FROM "UnitMeasureOptions" o
                WHERE i."UnitMeasure" = o."Id"::text AND i."TenantId" = o."TenantId";
                """);

            // An id whose option was deleted cannot be resolved: such a product falls back to the default unit, so
            // it can still be edited and invoiced.
            migrationBuilder.Sql("""
                UPDATE "Products" SET "UnitOfMeasure" = 'UN' WHERE length("UnitOfMeasure") > 6;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Data only: the ids are not restored.
        }
    }
}
