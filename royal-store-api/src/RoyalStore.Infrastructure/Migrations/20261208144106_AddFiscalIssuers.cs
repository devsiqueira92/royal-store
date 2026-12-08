using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoyalStore.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddFiscalIssuers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FiscalIssuers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    LegalName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    TradeName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Cnpj = table.Column<string>(type: "character varying(14)", maxLength: 14, nullable: false),
                    StateRegistration = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    AddressZipCode = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    AddressStreet = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    AddressNumber = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    AddressComplement = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    AddressDistrict = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    AddressCity = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    AddressState = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    TaxRegime = table.Column<int>(type: "integer", nullable: false),
                    Environment = table.Column<int>(type: "integer", nullable: false),
                    NfceSeries = table.Column<int>(type: "integer", nullable: false),
                    ProviderCompanyId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ProductionToken = table.Column<string>(type: "text", nullable: true),
                    HomologationToken = table.Column<string>(type: "text", nullable: true),
                    CertificateExpiresOn = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FiscalIssuers", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FiscalIssuers_TenantId",
                table: "FiscalIssuers",
                column: "TenantId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FiscalIssuers");
        }
    }
}
