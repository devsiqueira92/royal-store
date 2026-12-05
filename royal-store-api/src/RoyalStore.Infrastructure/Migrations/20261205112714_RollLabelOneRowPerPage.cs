using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoyalStore.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RollLabelOneRowPerPage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "LabelFormats",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0066-0000000000f3"),
                columns: new[] { "MarginBottom", "MarginTop", "PaperHeight" },
                values: new object[] { 0m, 0m, 21.3m });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "LabelFormats",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0066-0000000000f3"),
                columns: new[] { "MarginBottom", "MarginTop", "PaperHeight" },
                values: new object[] { 2m, 2m, 300m });
        }
    }
}
