using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoyalStore.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SaleItemsWithoutCatalogForeignKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SaleItems_ProductVariants_VariantId",
                table: "SaleItems");

            migrationBuilder.DropForeignKey(
                name: "FK_SaleItems_Products_ProductId",
                table: "SaleItems");

            migrationBuilder.AddColumn<Guid>(
                name: "CategoryId",
                table: "SaleItems",
                type: "uuid",
                nullable: true);

            // Every existing line still has its product (the foreign key guaranteed it): take its category.
            migrationBuilder.Sql("""
                UPDATE "SaleItems" AS si
                SET "CategoryId" = p."CategoryId"
                FROM "Products" AS p
                WHERE p."Id" = si."ProductId";
                """);
        }

        /// <inheritdoc />
        // Fails once a sold product has been deleted: its sale lines no longer have a row to point at.
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CategoryId",
                table: "SaleItems");

            migrationBuilder.AddForeignKey(
                name: "FK_SaleItems_ProductVariants_VariantId",
                table: "SaleItems",
                column: "VariantId",
                principalTable: "ProductVariants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SaleItems_Products_ProductId",
                table: "SaleItems",
                column: "ProductId",
                principalTable: "Products",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
