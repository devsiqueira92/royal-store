using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoyalStore.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class IbsCbsClassification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ClassTrib",
                table: "SaleItems",
                type: "character varying(6)",
                maxLength: 6,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "IbsCbsCsts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    Code = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Indicators = table.Column<string>(type: "jsonb", nullable: false, defaultValueSql: "'{}'"),
                    EffectiveStart = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveEnd = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IbsCbsCsts", x => x.Id);
                    table.UniqueConstraint("AK_IbsCbsCsts_Code", x => x.Code);
                    table.CheckConstraint("CK_IbsCbsCsts_Period", "\"EffectiveEnd\" >= \"EffectiveStart\"");
                });

            migrationBuilder.CreateTable(
                name: "IbsCbsRules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Operation = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    TaxProfileTemplateId = table.Column<Guid>(type: "uuid", nullable: true),
                    NcmPrefix = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                    ClassificationCode = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IbsCbsRules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IbsCbsRules_TaxProfileTemplates_TaxProfileTemplateId",
                        column: x => x.TaxProfileTemplateId,
                        principalTable: "TaxProfileTemplates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IbsCbsClassifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    CstCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Code = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false),
                    Name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    RateType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    IbsReduction = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: false, defaultValue: 0m),
                    CbsReduction = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: false, defaultValue: 0m),
                    LegalReference = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Indicators = table.Column<string>(type: "jsonb", nullable: false, defaultValueSql: "'{}'"),
                    EffectiveStart = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveEnd = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IbsCbsClassifications", x => x.Id);
                    table.CheckConstraint("CK_IbsCbsClassifications_Code", "length(\"Code\") = 6 AND substr(\"Code\", 1, 3) = \"CstCode\"");
                    table.CheckConstraint("CK_IbsCbsClassifications_Period", "\"EffectiveEnd\" >= \"EffectiveStart\"");
                    table.CheckConstraint("CK_IbsCbsClassifications_Reductions", "\"IbsReduction\" >= 0 AND \"IbsReduction\" <= 100 AND \"CbsReduction\" >= 0 AND \"CbsReduction\" <= 100");
                    table.ForeignKey(
                        name: "FK_IbsCbsClassifications_IbsCbsCsts_CstCode",
                        column: x => x.CstCode,
                        principalTable: "IbsCbsCsts",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IbsCbsClassifications_Code_EffectiveStart",
                table: "IbsCbsClassifications",
                columns: new[] { "Code", "EffectiveStart" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IbsCbsClassifications_CstCode",
                table: "IbsCbsClassifications",
                column: "CstCode");

            migrationBuilder.CreateIndex(
                name: "IX_IbsCbsRules_Conditions",
                table: "IbsCbsRules",
                columns: new[] { "TenantId", "Operation", "TaxProfileTemplateId", "NcmPrefix" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_IbsCbsRules_TaxProfileTemplateId",
                table: "IbsCbsRules",
                column: "TaxProfileTemplateId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IbsCbsClassifications");

            migrationBuilder.DropTable(
                name: "IbsCbsRules");

            migrationBuilder.DropTable(
                name: "IbsCbsCsts");

            migrationBuilder.DropColumn(
                name: "ClassTrib",
                table: "SaleItems");
        }
    }
}
