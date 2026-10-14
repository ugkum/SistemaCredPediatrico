using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaCredPediatrico.Migrations
{
    /// <inheritdoc />
    public partial class WorkspaceProfesionalEnterprise : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Workspaces",
                columns: table => new
                {
                    IdWorkspace = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    IdUsuarioOwner = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    IdRed = table.Column<int>(type: "int", nullable: true),
                    IdMicrored = table.Column<int>(type: "int", nullable: true),
                    IdIpress = table.Column<int>(type: "int", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Workspaces", x => x.IdWorkspace);
                    table.ForeignKey(
                        name: "FK_Workspaces_IpressList_IdIpress",
                        column: x => x.IdIpress,
                        principalTable: "IpressList",
                        principalColumn: "IdIpress");
                    table.ForeignKey(
                        name: "FK_Workspaces_Microredes_IdMicrored",
                        column: x => x.IdMicrored,
                        principalTable: "Microredes",
                        principalColumn: "IdMicrored");
                    table.ForeignKey(
                        name: "FK_Workspaces_Redes_IdRed",
                        column: x => x.IdRed,
                        principalTable: "Redes",
                        principalColumn: "IdRed");
                });

            migrationBuilder.CreateTable(
                name: "ProfesionalSuscripciones",
                columns: table => new
                {
                    IdWorkspace = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_ProfesionalSuscripciones", x => x.IdWorkspace);
                    table.ForeignKey(
                        name: "FK_ProfesionalSuscripciones_Workspaces_IdWorkspace",
                        column: x => x.IdWorkspace,
                        principalTable: "Workspaces",
                        principalColumn: "IdWorkspace",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddColumn<int>(
                name: "IdWorkspace",
                table: "AspNetUsers",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdWorkspace",
                table: "HisImportaciones",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdWorkspace",
                table: "HisNominalStaging",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdWorkspace",
                table: "HisPacientesStaging",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdWorkspace",
                table: "HisPersonalStaging",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdWorkspace",
                table: "HisRegistradoresStaging",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_IdWorkspace",
                table: "AspNetUsers",
                column: "IdWorkspace",
                unique: true,
                filter: "[IdWorkspace] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_HisNominalStaging_IdWorkspace",
                table: "HisNominalStaging",
                column: "IdWorkspace");

            migrationBuilder.CreateIndex(
                name: "IX_Workspaces_IdIpress",
                table: "Workspaces",
                column: "IdIpress");

            migrationBuilder.CreateIndex(
                name: "IX_Workspaces_IdMicrored",
                table: "Workspaces",
                column: "IdMicrored");

            migrationBuilder.CreateIndex(
                name: "IX_Workspaces_IdRed",
                table: "Workspaces",
                column: "IdRed");

            migrationBuilder.CreateIndex(
                name: "IX_Workspaces_IdUsuarioOwner",
                table: "Workspaces",
                column: "IdUsuarioOwner",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_Workspaces_IdWorkspace",
                table: "AspNetUsers",
                column: "IdWorkspace",
                principalTable: "Workspaces",
                principalColumn: "IdWorkspace",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_Workspaces_IdWorkspace",
                table: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "ProfesionalSuscripciones");

            migrationBuilder.DropTable(
                name: "Workspaces");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_IdWorkspace",
                table: "AspNetUsers");

            migrationBuilder.DropIndex(
                name: "IX_HisNominalStaging_IdWorkspace",
                table: "HisNominalStaging");

            migrationBuilder.DropColumn(
                name: "IdWorkspace",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "IdWorkspace",
                table: "HisImportaciones");

            migrationBuilder.DropColumn(
                name: "IdWorkspace",
                table: "HisNominalStaging");

            migrationBuilder.DropColumn(
                name: "IdWorkspace",
                table: "HisPacientesStaging");

            migrationBuilder.DropColumn(
                name: "IdWorkspace",
                table: "HisPersonalStaging");

            migrationBuilder.DropColumn(
                name: "IdWorkspace",
                table: "HisRegistradoresStaging");
        }
    }
}
