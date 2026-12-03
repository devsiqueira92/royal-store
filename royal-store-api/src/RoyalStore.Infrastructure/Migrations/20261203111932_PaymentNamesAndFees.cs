using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoyalStore.Infrastructure.Migrations
{
    /// <summary>
    /// Payment methods get a name of their own (unique per store), a maximum of installments, accepted
    /// card brands and a table of fees. Existing rows are the seeded ones, at most one per fiscal code:
    /// each is named after its code, as new stores' defaults are.
    /// </summary>
    public partial class PaymentNamesAndFees : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Payments_TenantId_PaymentType",
                table: "Payments");

            migrationBuilder.AddColumn<int[]>(
                name: "AcceptedBrands",
                table: "Payments",
                type: "integer[]",
                nullable: false,
                defaultValue: new int[0]);

            migrationBuilder.AddColumn<int>(
                name: "MaxInstallments",
                table: "Payments",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "Payments",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "NormalizedName",
                table: "Payments",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "PaymentFees",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    PaymentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    ValueType = table.Column<int>(type: "integer", nullable: false),
                    Value = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Brand = table.Column<int>(type: "integer", nullable: true),
                    Installments = table.Column<int>(type: "integer", nullable: true),
                    Period = table.Column<int>(type: "integer", nullable: true),
                    Description = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentFees", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PaymentFees_Payments_PaymentId",
                        column: x => x.PaymentId,
                        principalTable: "Payments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Before the unique index: every row still has an empty name here. NormalizedName is spelled
            // out because upper() depends on the database locale for accented letters.
            migrationBuilder.Sql("""
                UPDATE "Payments" AS p
                SET "Name" = names.name, "NormalizedName" = names.normalized
                FROM (VALUES
                    (1, 'Dinheiro', 'DINHEIRO'),
                    (3, 'Cartão de crédito', 'CARTÃO DE CRÉDITO'),
                    (4, 'Cartão de débito', 'CARTÃO DE DÉBITO'),
                    (5, 'Cartão da loja', 'CARTÃO DA LOJA'),
                    (12, 'Vale-presente', 'VALE-PRESENTE'),
                    (17, 'Pix (dinâmico)', 'PIX (DINÂMICO)'),
                    (19, 'Cashback / crédito de fidelidade', 'CASHBACK / CRÉDITO DE FIDELIDADE'),
                    (20, 'Pix (estático)', 'PIX (ESTÁTICO)'),
                    (21, 'Crédito na loja', 'CRÉDITO NA LOJA')) AS names(value, name, normalized)
                WHERE p."PaymentMethod" = names.value;
                """);

            // Credit card: the most installments the store's users already chose, else the default 12.
            migrationBuilder.Sql("""
                UPDATE "Payments" AS p
                SET "MaxInstallments" = COALESCE(
                    (SELECT MAX(u."MaxInstallments") FROM "UserPreferences" AS u WHERE u."TenantId" = p."TenantId"), 12)
                WHERE p."PaymentMethod" = 3;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Payments_TenantId_NormalizedName",
                table: "Payments",
                columns: new[] { "TenantId", "NormalizedName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentFees_PaymentId",
                table: "PaymentFees",
                column: "PaymentId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentFees_TenantId",
                table: "PaymentFees",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PaymentFees");

            migrationBuilder.DropIndex(
                name: "IX_Payments_TenantId_NormalizedName",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "AcceptedBrands",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "MaxInstallments",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "Name",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "NormalizedName",
                table: "Payments");

            // Fails if a store already has two methods with the same fiscal code: remove them first.
            migrationBuilder.CreateIndex(
                name: "IX_Payments_TenantId_PaymentType",
                table: "Payments",
                columns: new[] { "TenantId", "PaymentType" },
                unique: true);
        }
    }
}
