using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaCredPediatrico.Migrations
{
    /// <inheritdoc />
    public partial class SaasConfiguracionPago : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SaasConfiguracionPagos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ruc = table.Column<string>(type: "nvarchar(11)", maxLength: 11, nullable: true),
                    RazonSocial = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    TitularCuenta = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Banco = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NumeroCuenta = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Cci = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: true),
                    EmailComprobante = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    ManualHabilitado = table.Column<bool>(type: "bit", nullable: false),
                    NumeroYape = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    NumeroPlin = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    AutoAprobarManual = table.Column<bool>(type: "bit", nullable: false),
                    CulqiHabilitado = table.Column<bool>(type: "bit", nullable: false),
                    CulqiPublicKey = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    CulqiSecretKey = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    InstruccionesCliente = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    FechaActualizacion = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SaasConfiguracionPagos", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SaasConfiguracionPagos");
        }
    }
}
