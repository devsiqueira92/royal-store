using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoyalStore.Infrastructure.Migrations
{
    /// <summary>
    /// Data only: the cost composition is no longer saved into a product's cost. Until now the form saved
    /// <c>BaseCostPrice</c> = product cost + the linked composition's total; from now on it saves the product
    /// cost alone, and the composition is added only when pricing. Products whose cost comes from purchases
    /// already hold the purchases' average and are left alone. The total is the list's current one, as the
    /// form used to subtract it on screen, so the cost shown before is the cost kept.
    /// </summary>
    public partial class ProductCostWithoutComposition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE "Products" AS p
                SET "BaseCostPrice" = GREATEST(p."BaseCostPrice" - c."TotalValue", 0)
                FROM "CostCompositionLists" AS c
                WHERE p."CostCompositionId" = c."Id"
                  AND p."CostFromPurchases" = FALSE;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE "Products" AS p
                SET "BaseCostPrice" = p."BaseCostPrice" + c."TotalValue"
                FROM "CostCompositionLists" AS c
                WHERE p."CostCompositionId" = c."Id"
                  AND p."CostFromPurchases" = FALSE;
                """);
        }
    }
}
