using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaCredPediatrico.Migrations
{
    /// <inheritdoc />
    public partial class NominalCodigoLote : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NumeroLote",
                table: "HisNominalStaging");

            migrationBuilder.AddColumn<string>(
                name: "CodigoLote",
                table: "HisNominalStaging",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CodigoLote",
                table: "HisNominalStaging");

            migrationBuilder.AddColumn<int>(
                name: "NumeroLote",
                table: "HisNominalStaging",
                type: "int",
                nullable: true);
        }
    }
}
