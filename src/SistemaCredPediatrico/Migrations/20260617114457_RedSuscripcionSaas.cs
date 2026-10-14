using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaCredPediatrico.Migrations
{
    /// <inheritdoc />
    public partial class RedSuscripcionSaas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RedSuscripciones",
                columns: table => new
                {
                    IdRed = table.Column<int>(type: "int", nullable: false),
                    Plan = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    EsGratis = table.Column<bool>(type: "bit", nullable: false),
                    FechaInicio = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaFin = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MontoMensual = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    Moneda = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Notas = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaActualizacion = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RedSuscripciones", x => x.IdRed);
                    table.ForeignKey(
                        name: "FK_RedSuscripciones_Redes_IdRed",
                        column: x => x.IdRed,
                        principalTable: "Redes",
                        principalColumn: "IdRed",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RedSuscripciones");
        }
    }
}
