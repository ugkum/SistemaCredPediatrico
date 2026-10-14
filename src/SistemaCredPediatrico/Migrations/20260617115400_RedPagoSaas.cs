using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaCredPediatrico.Migrations
{
    /// <inheritdoc />
    public partial class RedPagoSaas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RedPagos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdRed = table.Column<int>(type: "int", nullable: false),
                    Monto = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    Moneda = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Meses = table.Column<int>(type: "int", nullable: false),
                    Metodo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ReferenciaOperacion = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    IdPasarela = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    IdUsuarioRegistro = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    Notas = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaRegistro = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaProcesado = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RedPagos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RedPagos_Redes_IdRed",
                        column: x => x.IdRed,
                        principalTable: "Redes",
                        principalColumn: "IdRed",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RedPagos_Estado",
                table: "RedPagos",
                column: "Estado");

            migrationBuilder.CreateIndex(
                name: "IX_RedPagos_IdRed_FechaRegistro",
                table: "RedPagos",
                columns: new[] { "IdRed", "FechaRegistro" });

            migrationBuilder.CreateIndex(
                name: "IX_RedPagos_ReferenciaOperacion",
                table: "RedPagos",
                column: "ReferenciaOperacion");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RedPagos");
        }
    }
}
