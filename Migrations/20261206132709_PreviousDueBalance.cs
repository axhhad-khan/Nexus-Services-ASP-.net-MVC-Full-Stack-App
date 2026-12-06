using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusService.Migrations
{
    /// <inheritdoc />
    public partial class PreviousDueBalance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "PreviousDueAmount",
                table: "Bills",
                type: "TEXT",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PreviousDueAmount",
                table: "Bills");
        }
    }
}
