using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoyalStore.Infrastructure.Migrations
{
    /// <summary>
    /// Payment methods become an enum (PaymentMethodType) instead of English display names, so clients
    /// translate them. Existing data is converted, not dropped:
    /// - Payments.PaymentMethod: the enum value equals the fiscal code each method was seeded with, so
    ///   it is taken from PaymentType ("17" → 17).
    /// - CashMovements: sale movements stored "#{saleId} - Cash, Pix (Dynamic)"; the names move into the
    ///   new PaymentMethods column (integer[]) and the description keeps "#{saleId}".
    /// </summary>
    public partial class PaymentMethodTypeEnum : Migration
    {
        // The English names the catalog was seeded with, and the enum value each one became.
        private const string SeededNames = """
            (VALUES
                ('Cash', 1),
                ('Credit Card', 3),
                ('Debit Card', 4),
                ('Store Card', 5),
                ('Gift Card', 12),
                ('Pix (Dynamic)', 17),
                ('Cashback / Loyalty Credit', 19),
                ('Pix (Static)', 20),
                ('Store Credit', 21)) AS names(name, value)
            """;

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE "Payments"
                ALTER COLUMN "PaymentMethod" TYPE integer
                USING CAST(trim("PaymentType") AS integer);
                """);

            migrationBuilder.AddColumn<int[]>(
                name: "PaymentMethods",
                table: "CashMovements",
                type: "integer[]",
                nullable: false,
                defaultValue: new int[0]);

            // Sale movements (Type = 2): "#{saleId} - {name}, {name}" → names into PaymentMethods.
            migrationBuilder.Sql($"""
                UPDATE "CashMovements" AS m
                SET "PaymentMethods" = ARRAY(
                        SELECT names.value
                        FROM {SeededNames}
                        WHERE names.name = ANY (string_to_array(
                            substr(m."Description", strpos(m."Description", ' - ') + 3), ', '))
                        ORDER BY names.value),
                    "Description" = split_part(m."Description", ' - ', 1)
                WHERE m."Type" = 2
                  AND strpos(m."Description", ' - ') > 0;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Back to "#{saleId} - {name}, {name}" and English names.
            migrationBuilder.Sql($"""
                UPDATE "CashMovements" AS m
                SET "Description" = m."Description" || ' - ' || (
                        SELECT string_agg(names.name, ', ' ORDER BY names.value)
                        FROM {SeededNames}
                        WHERE names.value = ANY (m."PaymentMethods"))
                WHERE m."Type" = 2
                  AND cardinality(m."PaymentMethods") > 0;
                """);

            migrationBuilder.DropColumn(
                name: "PaymentMethods",
                table: "CashMovements");

            // ALTER ... USING can't hold a subquery: spell the mapping out.
            migrationBuilder.Sql("""
                ALTER TABLE "Payments"
                ALTER COLUMN "PaymentMethod" TYPE character varying(50)
                USING CASE "PaymentMethod"
                    WHEN 1 THEN 'Cash'
                    WHEN 3 THEN 'Credit Card'
                    WHEN 4 THEN 'Debit Card'
                    WHEN 5 THEN 'Store Card'
                    WHEN 12 THEN 'Gift Card'
                    WHEN 17 THEN 'Pix (Dynamic)'
                    WHEN 19 THEN 'Cashback / Loyalty Credit'
                    WHEN 20 THEN 'Pix (Static)'
                    WHEN 21 THEN 'Store Credit'
                END;
                """);
        }
    }
}
