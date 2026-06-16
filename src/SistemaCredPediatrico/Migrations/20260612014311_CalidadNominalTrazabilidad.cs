using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaCredPediatrico.Migrations
{
    /// <inheritdoc />
    public partial class CalidadNominalTrazabilidad : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "NumeroLote",
                table: "HisNominalStaging",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "NumeroPagina",
                table: "HisNominalStaging",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "NumeroRegistro",
                table: "HisNominalStaging",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NumeroLote",
                table: "HisNominalStaging");

            migrationBuilder.DropColumn(
                name: "NumeroPagina",
                table: "HisNominalStaging");

            migrationBuilder.DropColumn(
                name: "NumeroRegistro",
                table: "HisNominalStaging");
        }
    }
}
