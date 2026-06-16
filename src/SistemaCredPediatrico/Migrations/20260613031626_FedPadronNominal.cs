using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaCredPediatrico.Migrations
{
    /// <inheritdoc />
    public partial class FedPadronNominal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FedPadronImportaciones",
                columns: table => new
                {
                    IdImportacion = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FechaCarga = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ArchivoNombre = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TotalFilas = table.Column<int>(type: "int", nullable: false),
                    FilasDenominador = table.Column<int>(type: "int", nullable: false),
                    Departamento = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Observaciones = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FedPadronImportaciones", x => x.IdImportacion);
                });

            migrationBuilder.CreateTable(
                name: "FedPadronNinos",
                columns: table => new
                {
                    IdPadron = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdImportacion = table.Column<int>(type: "int", nullable: false),
                    NumeroFila = table.Column<int>(type: "int", nullable: false),
                    TipoDocumentoRaw = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TipoDocumentoResuelto = table.Column<int>(type: "int", nullable: true),
                    NumeroDocumento = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    CodigoPadron = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Cnv = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Cui = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Dni = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ApellidoPaterno = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ApellidoMaterno = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Nombres = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Sexo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaNacimiento = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EdadTexto = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Ubigeo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Departamento = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Provincia = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Distrito = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CodigoEess = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NombreEess = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TipoSeguro = table.Column<int>(type: "int", nullable: true),
                    EstadoRegistro = table.Column<int>(type: "int", nullable: true),
                    EsDenominadorFed = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FedPadronNinos", x => x.IdPadron);
                    table.ForeignKey(
                        name: "FK_FedPadronNinos_FedPadronImportaciones_IdImportacion",
                        column: x => x.IdImportacion,
                        principalTable: "FedPadronImportaciones",
                        principalColumn: "IdImportacion",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FedPadronImportaciones_Activo",
                table: "FedPadronImportaciones",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_FedPadronImportaciones_FechaCarga",
                table: "FedPadronImportaciones",
                column: "FechaCarga");

            migrationBuilder.CreateIndex(
                name: "IX_FedPadronNinos_FechaNacimiento",
                table: "FedPadronNinos",
                column: "FechaNacimiento");

            migrationBuilder.CreateIndex(
                name: "IX_FedPadronNinos_IdImportacion",
                table: "FedPadronNinos",
                column: "IdImportacion");

            migrationBuilder.CreateIndex(
                name: "IX_FedPadronNinos_IdImportacion_EsDenominadorFed",
                table: "FedPadronNinos",
                columns: new[] { "IdImportacion", "EsDenominadorFed" });

            migrationBuilder.CreateIndex(
                name: "IX_FedPadronNinos_NumeroDocumento",
                table: "FedPadronNinos",
                column: "NumeroDocumento");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FedPadronNinos");

            migrationBuilder.DropTable(
                name: "FedPadronImportaciones");
        }
    }
}
