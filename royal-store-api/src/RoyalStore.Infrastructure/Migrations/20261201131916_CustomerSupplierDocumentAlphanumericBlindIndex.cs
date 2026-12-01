using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoyalStore.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CustomerSupplierDocumentAlphanumericBlindIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Model-only: Customer.DocumentHash and Supplier.CnpjHash are now computed with
            // BlindIndexKind.Alphanumeric (a CNPJ may hold letters). A numeric document normalizes the
            // same as with Digits, so the stored hashes stay valid and nothing needs backfilling.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
