using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaCredPediatrico.Migrations
{
    /// <inheritdoc />
    public partial class FedDistritoQuintil : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FedDistritosQuintil",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UbigeoDistrito = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                    Quintil = table.Column<int>(type: "int", nullable: false),
                    NombreDistrito = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    FechaCarga = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCarga = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FedDistritosQuintil", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FedDistritosQuintil_Quintil",
                table: "FedDistritosQuintil",
                column: "Quintil");

            migrationBuilder.CreateIndex(
                name: "IX_FedDistritosQuintil_UbigeoDistrito",
                table: "FedDistritosQuintil",
                column: "UbigeoDistrito",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FedDistritosQuintil");
        }
    }
}
