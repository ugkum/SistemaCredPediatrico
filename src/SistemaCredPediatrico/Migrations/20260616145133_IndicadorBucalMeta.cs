using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaCredPediatrico.Migrations
{
    /// <inheritdoc />
    public partial class IndicadorBucalMeta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "IndicadorBucalMetas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Anio = table.Column<int>(type: "int", nullable: false),
                    IdRed = table.Column<int>(type: "int", nullable: true),
                    IdIndicador = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    IdMeta = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    ClaveGrafico = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ClaveCategoria = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ValorMeta = table.Column<int>(type: "int", nullable: false),
                    FechaActualizacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UsuarioActualizacion = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IndicadorBucalMetas", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IndicadorBucalMetas_Anio_ClaveGrafico_ClaveCategoria",
                table: "IndicadorBucalMetas",
                columns: new[] { "Anio", "ClaveGrafico", "ClaveCategoria" });

            migrationBuilder.CreateIndex(
                name: "IX_IndicadorBucalMetas_Anio_IdRed_IdMeta",
                table: "IndicadorBucalMetas",
                columns: new[] { "Anio", "IdRed", "IdMeta" },
                unique: true,
                filter: "[IdRed] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IndicadorBucalMetas");
        }
    }
}
