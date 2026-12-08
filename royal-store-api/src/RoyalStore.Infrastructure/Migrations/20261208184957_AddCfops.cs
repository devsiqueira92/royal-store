using System;
using System.IO;
using System.Linq;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoyalStore.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCfops : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Cfops",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    Code = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Note = table.Column<string>(type: "text", nullable: false),
                    EffectiveStart = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveEnd = table.Column<DateOnly>(type: "date", nullable: true),
                    IsNfe = table.Column<bool>(type: "boolean", nullable: false),
                    IsCommunication = table.Column<bool>(type: "boolean", nullable: false),
                    IsTransport = table.Column<bool>(type: "boolean", nullable: false),
                    IsDevolution = table.Column<bool>(type: "boolean", nullable: false),
                    IsReturn = table.Column<bool>(type: "boolean", nullable: false),
                    IsAnnulment = table.Column<bool>(type: "boolean", nullable: false),
                    IsShipment = table.Column<bool>(type: "boolean", nullable: false),
                    FuelIndicator = table.Column<short>(type: "smallint", nullable: false),
                    IsIbsCbsExcluded = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cfops", x => x.Id);
                    table.CheckConstraint("CK_Cfops_Code", "length(\"Code\") = 4");
                    table.CheckConstraint("CK_Cfops_FuelIndicator", "\"FuelIndicator\" BETWEEN 0 AND 2");
                    table.CheckConstraint("CK_Cfops_Period", "\"EffectiveEnd\" >= \"EffectiveStart\"");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Cfops_Code_EffectiveStart",
                table: "Cfops",
                columns: new[] { "Code", "EffectiveStart" },
                unique: true);

            migrationBuilder.Sql(ReadSql("Cfops.sql"));
        }

        private static string ReadSql(string file)
        {
            var assembly = typeof(AddCfops).Assembly;
            var name = assembly.GetManifestResourceNames().Single(n => n.EndsWith($".Migrations.Data.{file}", StringComparison.Ordinal));
            using var stream = assembly.GetManifestResourceStream(name)!;
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Cfops");
        }
    }
}
