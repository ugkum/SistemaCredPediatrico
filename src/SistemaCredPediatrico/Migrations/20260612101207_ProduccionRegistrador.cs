using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaCredPediatrico.Migrations
{
    /// <inheritdoc />
    public partial class ProduccionRegistrador : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "FechaRegistro",
                table: "AtencionesProduccion",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "IdRegistradorHis",
                table: "AtencionesProduccion",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "NombreRegistrador",
                table: "AtencionesProduccion",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FechaRegistro",
                table: "AtencionesProduccion");

            migrationBuilder.DropColumn(
                name: "IdRegistradorHis",
                table: "AtencionesProduccion");

            migrationBuilder.DropColumn(
                name: "NombreRegistrador",
                table: "AtencionesProduccion");
        }
    }
}
