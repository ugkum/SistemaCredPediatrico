using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SistemaCredPediatrico.Migrations
{
    /// <inheritdoc />
    public partial class MigracionInicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AtencionesProduccion",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    HisIdCita = table.Column<long>(type: "bigint", nullable: false),
                    FechaAtencion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Anio = table.Column<int>(type: "int", nullable: false),
                    Mes = table.Column<int>(type: "int", nullable: false),
                    Dia = table.Column<int>(type: "int", nullable: false),
                    SemanaAnio = table.Column<int>(type: "int", nullable: false),
                    IdPersonalHis = table.Column<long>(type: "bigint", nullable: false),
                    IdPacienteHis = table.Column<long>(type: "bigint", nullable: false),
                    IdPaciente = table.Column<int>(type: "int", nullable: true),
                    IdEstablecimientoHis = table.Column<int>(type: "int", nullable: false),
                    IdIpress = table.Column<int>(type: "int", nullable: true),
                    IdMicrored = table.Column<int>(type: "int", nullable: true),
                    IdRed = table.Column<int>(type: "int", nullable: true),
                    Sexo = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    IdTipoDocumento = table.Column<int>(type: "int", nullable: false),
                    IdEtnia = table.Column<int>(type: "int", nullable: true),
                    NombrePersonal = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    NombreIpress = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    NombreMicrored = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    FechaSincronizacion = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AtencionesProduccion", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CredResumenesMensuales",
                columns: table => new
                {
                    IdResumen = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Anio = table.Column<int>(type: "int", nullable: false),
                    Mes = table.Column<int>(type: "int", nullable: false),
                    IdIpress = table.Column<int>(type: "int", nullable: true),
                    IdMicrored = table.Column<int>(type: "int", nullable: true),
                    IdRed = table.Column<int>(type: "int", nullable: true),
                    ControlesRealizados = table.Column<int>(type: "int", nullable: false),
                    EventosProgramados = table.Column<int>(type: "int", nullable: false),
                    ControlesVencidosActivos = table.Column<int>(type: "int", nullable: false),
                    ControlesProximos7Dias = table.Column<int>(type: "int", nullable: false),
                    PacientesActivos = table.Column<int>(type: "int", nullable: false),
                    FechaActualizacion = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CredResumenesMensuales", x => x.IdResumen);
                });

            migrationBuilder.CreateTable(
                name: "HisCatalogoCpms",
                columns: table => new
                {
                    CodigoItem = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    TipoItem = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    TipoDescripcion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HisCatalogoCpms", x => x.CodigoItem);
                });

            migrationBuilder.CreateTable(
                name: "HisCatalogoItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Categoria = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Descripcion2 = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HisCatalogoItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HisCatalogoUps",
                columns: table => new
                {
                    IdUps = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HisCatalogoUps", x => x.IdUps);
                });

            migrationBuilder.CreateTable(
                name: "HisImportaciones",
                columns: table => new
                {
                    IdImportacion = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FechaInicio = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaFin = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    UsuarioImportacion = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    PacientesCargados = table.Column<int>(type: "int", nullable: false),
                    PersonalCargado = table.Column<int>(type: "int", nullable: false),
                    RegistradoresCargados = table.Column<int>(type: "int", nullable: false),
                    NominalCargado = table.Column<int>(type: "int", nullable: false),
                    PacientesProcesados = table.Column<int>(type: "int", nullable: false),
                    ControlesProcesados = table.Column<int>(type: "int", nullable: false),
                    HemoglobinasProcesadas = table.Column<int>(type: "int", nullable: false),
                    VacunasProcesadas = table.Column<int>(type: "int", nullable: false),
                    SuplementosProcesados = table.Column<int>(type: "int", nullable: false),
                    RegistrosOmitidos = table.Column<int>(type: "int", nullable: false),
                    MensajeError = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DetalleLog = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProgresoPorcentaje = table.Column<int>(type: "int", nullable: false),
                    FaseActual = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    TipoCarga = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    FilasTotales = table.Column<long>(type: "bigint", nullable: false),
                    FilasProcesadas = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HisImportaciones", x => x.IdImportacion);
                });

            migrationBuilder.CreateTable(
                name: "HisMaestrosCargas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FechaCarga = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    FaseActual = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ProgresoPorcentaje = table.Column<int>(type: "int", nullable: false),
                    Establecimientos = table.Column<int>(type: "int", nullable: false),
                    Ups = table.Column<int>(type: "int", nullable: false),
                    Cpms = table.Column<int>(type: "int", nullable: false),
                    Catalogos = table.Column<int>(type: "int", nullable: false),
                    Detalle = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MensajeError = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HisMaestrosCargas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HisNominalStaging",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdImportacion = table.Column<int>(type: "int", nullable: false),
                    IdCita = table.Column<long>(type: "bigint", nullable: false),
                    Anio = table.Column<int>(type: "int", nullable: false),
                    Mes = table.Column<int>(type: "int", nullable: false),
                    Dia = table.Column<int>(type: "int", nullable: false),
                    FechaAtencion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IdUps = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IdEstablecimiento = table.Column<int>(type: "int", nullable: false),
                    IdPacienteHis = table.Column<long>(type: "bigint", nullable: false),
                    IdPersonalHis = table.Column<long>(type: "bigint", nullable: false),
                    IdRegistradorHis = table.Column<long>(type: "bigint", nullable: false),
                    EdadReg = table.Column<int>(type: "int", nullable: false),
                    TipoEdad = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    AnioActualPaciente = table.Column<int>(type: "int", nullable: false),
                    MesActualPaciente = table.Column<int>(type: "int", nullable: false),
                    DiaActualPaciente = table.Column<int>(type: "int", nullable: false),
                    CodigoItem = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ValorLab = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    TipoDiagnostico = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    IdCorrelativo = table.Column<int>(type: "int", nullable: false),
                    Peso = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    Talla = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    Hemoglobina = table.Column<decimal>(type: "decimal(4,1)", nullable: true),
                    PerimetroCefalico = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    PerimetroAbdominal = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    IdDosis = table.Column<int>(type: "int", nullable: true),
                    Renipress = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    FechaResultadoHb = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaRegistro = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CondicionGestante = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Procesado = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HisNominalStaging", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HisPacientesStaging",
                columns: table => new
                {
                    IdImportacion = table.Column<int>(type: "int", nullable: false),
                    IdPacienteHis = table.Column<long>(type: "bigint", nullable: false),
                    IdTipoDocumento = table.Column<int>(type: "int", nullable: false),
                    NumeroDocumento = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ApellidoPaterno = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ApellidoMaterno = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Nombres = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    FechaNacimiento = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Genero = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    HistoriaClinica = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    IdEstablecimiento = table.Column<int>(type: "int", nullable: false),
                    IdEtnia = table.Column<int>(type: "int", nullable: true),
                    Procesado = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HisPacientesStaging", x => new { x.IdImportacion, x.IdPacienteHis });
                });

            migrationBuilder.CreateTable(
                name: "HisPersonalStaging",
                columns: table => new
                {
                    IdImportacion = table.Column<int>(type: "int", nullable: false),
                    IdPersonalHis = table.Column<long>(type: "bigint", nullable: false),
                    IdTipoDocumento = table.Column<int>(type: "int", nullable: false),
                    NumeroDocumento = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ApellidoPaterno = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ApellidoMaterno = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Nombres = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IdEstablecimiento = table.Column<int>(type: "int", nullable: false),
                    IdProfesion = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HisPersonalStaging", x => new { x.IdImportacion, x.IdPersonalHis });
                });

            migrationBuilder.CreateTable(
                name: "HisRegistradoresStaging",
                columns: table => new
                {
                    IdImportacion = table.Column<int>(type: "int", nullable: false),
                    IdRegistradorHis = table.Column<long>(type: "bigint", nullable: false),
                    IdTipoDocumento = table.Column<int>(type: "int", nullable: false),
                    NumeroDocumento = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ApellidoPaterno = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ApellidoMaterno = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Nombres = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HisRegistradoresStaging", x => new { x.IdImportacion, x.IdRegistradorHis });
                });

            migrationBuilder.CreateTable(
                name: "Redes",
                columns: table => new
                {
                    IdRed = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Pais = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Region = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Provincia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Distrito = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Diresa = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaRegistro = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Redes", x => x.IdRed);
                });

            migrationBuilder.CreateTable(
                name: "TiposDocumento",
                columns: table => new
                {
                    IdTipoDocumento = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AbrevTipoDoc = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DescripcionTipoDocumento = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TiposDocumento", x => x.IdTipoDocumento);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Microredes",
                columns: table => new
                {
                    IdMicrored = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdRed = table.Column<int>(type: "int", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaRegistro = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Microredes", x => x.IdMicrored);
                    table.ForeignKey(
                        name: "FK_Microredes_Redes_IdRed",
                        column: x => x.IdRed,
                        principalTable: "Redes",
                        principalColumn: "IdRed",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IpressList",
                columns: table => new
                {
                    IdIpress = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdMicrored = table.Column<int>(type: "int", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    CodigoRenipress = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    HisIdEstablecimiento = table.Column<int>(type: "int", nullable: true),
                    Direccion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaRegistro = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IpressList", x => x.IdIpress);
                    table.ForeignKey(
                        name: "FK_IpressList_Microredes_IdMicrored",
                        column: x => x.IdMicrored,
                        principalTable: "Microredes",
                        principalColumn: "IdMicrored",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Dni = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Apellido = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IdRed = table.Column<int>(type: "int", nullable: true),
                    IdMicrored = table.Column<int>(type: "int", nullable: true),
                    IdIpress = table.Column<int>(type: "int", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaRegistro = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RedIdRed = table.Column<int>(type: "int", nullable: true),
                    MicroredIdMicrored = table.Column<int>(type: "int", nullable: true),
                    IpressIdIpress = table.Column<int>(type: "int", nullable: true),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUsers_IpressList_IpressIdIpress",
                        column: x => x.IpressIdIpress,
                        principalTable: "IpressList",
                        principalColumn: "IdIpress");
                    table.ForeignKey(
                        name: "FK_AspNetUsers_Microredes_MicroredIdMicrored",
                        column: x => x.MicroredIdMicrored,
                        principalTable: "Microredes",
                        principalColumn: "IdMicrored");
                    table.ForeignKey(
                        name: "FK_AspNetUsers_Redes_RedIdRed",
                        column: x => x.RedIdRed,
                        principalTable: "Redes",
                        principalColumn: "IdRed");
                });

            migrationBuilder.CreateTable(
                name: "HisEstablecimientos",
                columns: table => new
                {
                    IdEstablecimientoHis = table.Column<int>(type: "int", nullable: false),
                    CodigoRenipress = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Nombre = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Ubigeo = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: true),
                    Disa = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Red = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MicroRed = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CodigoUnico = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Departamento = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Provincia = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Distrito = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Categoria = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    IdIpress = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HisEstablecimientos", x => x.IdEstablecimientoHis);
                    table.ForeignKey(
                        name: "FK_HisEstablecimientos_IpressList_IdIpress",
                        column: x => x.IdIpress,
                        principalTable: "IpressList",
                        principalColumn: "IdIpress",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "Pacientes",
                columns: table => new
                {
                    IdPaciente = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdTipoDocumento = table.Column<int>(type: "int", nullable: false),
                    Dni = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    HistoriClinica = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    HisIdPaciente = table.Column<long>(type: "bigint", nullable: true),
                    ImportadoHis = table.Column<bool>(type: "bit", nullable: false),
                    EsDuplicadoDni = table.Column<bool>(type: "bit", nullable: false),
                    IdPacienteReferenciaDuplicado = table.Column<int>(type: "int", nullable: true),
                    Nombres = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Apellidos = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    FechaNacimiento = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Sexo = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    IdEtnia = table.Column<int>(type: "int", nullable: true),
                    Prematuro = table.Column<bool>(type: "bit", nullable: false),
                    SemanaGestacion = table.Column<int>(type: "int", nullable: true),
                    FechaRegistro = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETDATE()"),
                    IdIpress = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pacientes", x => x.IdPaciente);
                    table.ForeignKey(
                        name: "FK_Pacientes_IpressList_IdIpress",
                        column: x => x.IdIpress,
                        principalTable: "IpressList",
                        principalColumn: "IdIpress",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Pacientes_Pacientes_IdPacienteReferenciaDuplicado",
                        column: x => x.IdPacienteReferenciaDuplicado,
                        principalTable: "Pacientes",
                        principalColumn: "IdPaciente");
                    table.ForeignKey(
                        name: "FK_Pacientes_TiposDocumento_IdTipoDocumento",
                        column: x => x.IdTipoDocumento,
                        principalTable: "TiposDocumento",
                        principalColumn: "IdTipoDocumento",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ControlIntegrados",
                columns: table => new
                {
                    IdControl = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPaciente = table.Column<int>(type: "int", nullable: false),
                    HisIdCita = table.Column<long>(type: "bigint", nullable: true),
                    HisCodigoItem = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ImportadoHis = table.Column<bool>(type: "bit", nullable: false),
                    FechaControl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NumeroControl = table.Column<int>(type: "int", nullable: false),
                    GrupoEdad = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    EdadDias = table.Column<int>(type: "int", nullable: false),
                    EdadMeses = table.Column<int>(type: "int", nullable: false),
                    Realizado = table.Column<bool>(type: "bit", nullable: false),
                    Peso = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    Talla = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    PerimetroCefalico = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    PerimetroAbdominal = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    IMC = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    DiagnosticoNutricional = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DiagnosticoTalla = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TendenciaCrecimiento = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RequiereHemoglobina = table.Column<bool>(type: "bit", nullable: false),
                    Hemoglobina = table.Column<decimal>(type: "decimal(4,1)", nullable: true),
                    AltitudMsnm = table.Column<int>(type: "int", nullable: true),
                    HemoglobinaAjustada = table.Column<decimal>(type: "decimal(4,1)", nullable: true),
                    DiagnosticoAnemia = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SeveridadAnemia = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RequiereSuplementacion = table.Column<bool>(type: "bit", nullable: false),
                    TipoSuplemento = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TipoProtocolo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DosisSuplemento = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    NumeroSuplemento = table.Column<int>(type: "int", nullable: true),
                    SuplementoEntregado = table.Column<bool>(type: "bit", nullable: false),
                    RequiereVitaminaA = table.Column<bool>(type: "bit", nullable: false),
                    VitaminaAEntregada = table.Column<bool>(type: "bit", nullable: false),
                    DosisVitaminaA = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    VacunasCorresponden = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    VacunasVerificadas = table.Column<bool>(type: "bit", nullable: false),
                    ResultadoVigilanciaDesarrollo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ResultadoTamizajeEDI = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RequiereATD = table.Column<bool>(type: "bit", nullable: false),
                    FechaProximoControl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MotivoProximoControl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Observaciones = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Recomendaciones = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UsuarioRegistro = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaRegistro = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ControlIntegrados", x => x.IdControl);
                    table.ForeignKey(
                        name: "FK_ControlIntegrados_Pacientes_IdPaciente",
                        column: x => x.IdPaciente,
                        principalTable: "Pacientes",
                        principalColumn: "IdPaciente",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CredAlertasPaciente",
                columns: table => new
                {
                    IdAlerta = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPaciente = table.Column<int>(type: "int", nullable: false),
                    IdIpress = table.Column<int>(type: "int", nullable: true),
                    IdMicrored = table.Column<int>(type: "int", nullable: true),
                    IdRed = table.Column<int>(type: "int", nullable: true),
                    FechaProgramada = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GrupoEdad = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    NumeroControl = table.Column<int>(type: "int", nullable: false),
                    TipoProgramacion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Realizado = table.Column<bool>(type: "bit", nullable: false),
                    IdControl = table.Column<int>(type: "int", nullable: true),
                    TocaHemoglobina = table.Column<bool>(type: "bit", nullable: false),
                    TocaSuplementacion = table.Column<bool>(type: "bit", nullable: false),
                    TocaVitaminaA = table.Column<bool>(type: "bit", nullable: false),
                    TocaTamizajeEDI = table.Column<bool>(type: "bit", nullable: false),
                    FechaActualizacion = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CredAlertasPaciente", x => x.IdAlerta);
                    table.ForeignKey(
                        name: "FK_CredAlertasPaciente_Pacientes_IdPaciente",
                        column: x => x.IdPaciente,
                        principalTable: "Pacientes",
                        principalColumn: "IdPaciente",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CredResumenesPaciente",
                columns: table => new
                {
                    IdPaciente = table.Column<int>(type: "int", nullable: false),
                    ControlesPendientes = table.Column<int>(type: "int", nullable: false),
                    ControlesVencidos = table.Column<int>(type: "int", nullable: false),
                    ProximoControlFecha = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ProximoControlDetalle = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    FechaActualizacion = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CredResumenesPaciente", x => x.IdPaciente);
                    table.ForeignKey(
                        name: "FK_CredResumenesPaciente_Pacientes_IdPaciente",
                        column: x => x.IdPaciente,
                        principalTable: "Pacientes",
                        principalColumn: "IdPaciente",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Hemoglobinas",
                columns: table => new
                {
                    IdHemoglobina = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPaciente = table.Column<int>(type: "int", nullable: false),
                    FechaEvaluacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    HbOriginal = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    Altitud = table.Column<int>(type: "int", nullable: false),
                    HbAjustada = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    Diagnostico = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Severidad = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ColorBadge = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Tratamiento = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UsuarioRegistro = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PacienteIdPaciente = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Hemoglobinas", x => x.IdHemoglobina);
                    table.ForeignKey(
                        name: "FK_Hemoglobinas_Pacientes_PacienteIdPaciente",
                        column: x => x.PacienteIdPaciente,
                        principalTable: "Pacientes",
                        principalColumn: "IdPaciente");
                });

            migrationBuilder.InsertData(
                table: "TiposDocumento",
                columns: new[] { "IdTipoDocumento", "AbrevTipoDoc", "DescripcionTipoDocumento" },
                values: new object[,]
                {
                    { 1, "DNI", "Documento Nacional de Identidad" },
                    { 2, "CE", "Carnet de Extranjería" },
                    { 3, "PASS", "Pasaporte" },
                    { 4, "DIE", "Documento de Identidad Extranjero" },
                    { 5, "S/ DOCUMENTO", "No sabe" },
                    { 6, "CNV", "Certificado de Nacido Vivo" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_IpressIdIpress",
                table: "AspNetUsers",
                column: "IpressIdIpress");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_MicroredIdMicrored",
                table: "AspNetUsers",
                column: "MicroredIdMicrored");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_RedIdRed",
                table: "AspNetUsers",
                column: "RedIdRed");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AtencionesProduccion_FechaAtencion",
                table: "AtencionesProduccion",
                column: "FechaAtencion");

            migrationBuilder.CreateIndex(
                name: "IX_AtencionesProduccion_HisIdCita",
                table: "AtencionesProduccion",
                column: "HisIdCita",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AtencionesProduccion_IdIpress_FechaAtencion",
                table: "AtencionesProduccion",
                columns: new[] { "IdIpress", "FechaAtencion" });

            migrationBuilder.CreateIndex(
                name: "IX_AtencionesProduccion_IdMicrored_FechaAtencion",
                table: "AtencionesProduccion",
                columns: new[] { "IdMicrored", "FechaAtencion" });

            migrationBuilder.CreateIndex(
                name: "IX_AtencionesProduccion_IdPersonalHis",
                table: "AtencionesProduccion",
                column: "IdPersonalHis");

            migrationBuilder.CreateIndex(
                name: "IX_ControlIntegrados_FechaControl",
                table: "ControlIntegrados",
                column: "FechaControl");

            migrationBuilder.CreateIndex(
                name: "IX_ControlIntegrados_HisIdCita_HisCodigoItem_IdPaciente",
                table: "ControlIntegrados",
                columns: new[] { "HisIdCita", "HisCodigoItem", "IdPaciente" },
                unique: true,
                filter: "[HisIdCita] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ControlIntegrados_IdPaciente",
                table: "ControlIntegrados",
                column: "IdPaciente");

            migrationBuilder.CreateIndex(
                name: "IX_ControlIntegrados_IdPaciente_FechaControl",
                table: "ControlIntegrados",
                columns: new[] { "IdPaciente", "FechaControl" });

            migrationBuilder.CreateIndex(
                name: "IX_ControlIntegrados_Realizado_FechaControl",
                table: "ControlIntegrados",
                columns: new[] { "Realizado", "FechaControl" });

            migrationBuilder.CreateIndex(
                name: "IX_CredAlertasPaciente_IdIpress_FechaProgramada",
                table: "CredAlertasPaciente",
                columns: new[] { "IdIpress", "FechaProgramada" });

            migrationBuilder.CreateIndex(
                name: "IX_CredAlertasPaciente_IdMicrored_FechaProgramada",
                table: "CredAlertasPaciente",
                columns: new[] { "IdMicrored", "FechaProgramada" });

            migrationBuilder.CreateIndex(
                name: "IX_CredAlertasPaciente_IdPaciente_FechaProgramada",
                table: "CredAlertasPaciente",
                columns: new[] { "IdPaciente", "FechaProgramada" });

            migrationBuilder.CreateIndex(
                name: "IX_CredAlertasPaciente_IdPaciente_GrupoEdad_NumeroControl_TipoProgramacion",
                table: "CredAlertasPaciente",
                columns: new[] { "IdPaciente", "GrupoEdad", "NumeroControl", "TipoProgramacion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CredAlertasPaciente_IdRed_FechaProgramada",
                table: "CredAlertasPaciente",
                columns: new[] { "IdRed", "FechaProgramada" });

            migrationBuilder.CreateIndex(
                name: "IX_CredAlertasPaciente_Realizado_FechaProgramada",
                table: "CredAlertasPaciente",
                columns: new[] { "Realizado", "FechaProgramada" });

            migrationBuilder.CreateIndex(
                name: "IX_CredResumenesMensuales_Anio_Mes_IdIpress",
                table: "CredResumenesMensuales",
                columns: new[] { "Anio", "Mes", "IdIpress" });

            migrationBuilder.CreateIndex(
                name: "IX_CredResumenesMensuales_Anio_Mes_IdIpress_IdMicrored_IdRed",
                table: "CredResumenesMensuales",
                columns: new[] { "Anio", "Mes", "IdIpress", "IdMicrored", "IdRed" },
                unique: true,
                filter: "[IdIpress] IS NOT NULL AND [IdMicrored] IS NOT NULL AND [IdRed] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CredResumenesMensuales_Anio_Mes_IdMicrored",
                table: "CredResumenesMensuales",
                columns: new[] { "Anio", "Mes", "IdMicrored" });

            migrationBuilder.CreateIndex(
                name: "IX_CredResumenesMensuales_Anio_Mes_IdRed",
                table: "CredResumenesMensuales",
                columns: new[] { "Anio", "Mes", "IdRed" });

            migrationBuilder.CreateIndex(
                name: "IX_Hemoglobinas_PacienteIdPaciente",
                table: "Hemoglobinas",
                column: "PacienteIdPaciente");

            migrationBuilder.CreateIndex(
                name: "IX_HisCatalogoItems_Categoria_Codigo",
                table: "HisCatalogoItems",
                columns: new[] { "Categoria", "Codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HisEstablecimientos_IdIpress",
                table: "HisEstablecimientos",
                column: "IdIpress");

            migrationBuilder.CreateIndex(
                name: "IX_HisNominalStaging_FechaAtencion",
                table: "HisNominalStaging",
                column: "FechaAtencion");

            migrationBuilder.CreateIndex(
                name: "IX_HisNominalStaging_IdImportacion",
                table: "HisNominalStaging",
                column: "IdImportacion");

            migrationBuilder.CreateIndex(
                name: "IX_HisNominalStaging_IdImportacion_Procesado",
                table: "HisNominalStaging",
                columns: new[] { "IdImportacion", "Procesado" });

            migrationBuilder.CreateIndex(
                name: "IX_HisNominalStaging_IdPacienteHis",
                table: "HisNominalStaging",
                column: "IdPacienteHis");

            migrationBuilder.CreateIndex(
                name: "IX_HisPacientesStaging_IdImportacion",
                table: "HisPacientesStaging",
                column: "IdImportacion");

            migrationBuilder.CreateIndex(
                name: "IX_HisPersonalStaging_IdImportacion",
                table: "HisPersonalStaging",
                column: "IdImportacion");

            migrationBuilder.CreateIndex(
                name: "IX_HisRegistradoresStaging_IdImportacion",
                table: "HisRegistradoresStaging",
                column: "IdImportacion");

            migrationBuilder.CreateIndex(
                name: "IX_IpressList_IdMicrored",
                table: "IpressList",
                column: "IdMicrored");

            migrationBuilder.CreateIndex(
                name: "IX_Microredes_IdRed",
                table: "Microredes",
                column: "IdRed");

            migrationBuilder.CreateIndex(
                name: "IX_Pacientes_Dni",
                table: "Pacientes",
                column: "Dni");

            migrationBuilder.CreateIndex(
                name: "IX_Pacientes_EsDuplicadoDni",
                table: "Pacientes",
                column: "EsDuplicadoDni");

            migrationBuilder.CreateIndex(
                name: "IX_Pacientes_FechaNacimiento",
                table: "Pacientes",
                column: "FechaNacimiento");

            migrationBuilder.CreateIndex(
                name: "IX_Pacientes_HisIdPaciente",
                table: "Pacientes",
                column: "HisIdPaciente",
                unique: true,
                filter: "[HisIdPaciente] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Pacientes_IdIpress",
                table: "Pacientes",
                column: "IdIpress");

            migrationBuilder.CreateIndex(
                name: "IX_Pacientes_IdPacienteReferenciaDuplicado",
                table: "Pacientes",
                column: "IdPacienteReferenciaDuplicado");

            migrationBuilder.CreateIndex(
                name: "IX_Pacientes_IdTipoDocumento",
                table: "Pacientes",
                column: "IdTipoDocumento");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "AtencionesProduccion");

            migrationBuilder.DropTable(
                name: "ControlIntegrados");

            migrationBuilder.DropTable(
                name: "CredAlertasPaciente");

            migrationBuilder.DropTable(
                name: "CredResumenesMensuales");

            migrationBuilder.DropTable(
                name: "CredResumenesPaciente");

            migrationBuilder.DropTable(
                name: "Hemoglobinas");

            migrationBuilder.DropTable(
                name: "HisCatalogoCpms");

            migrationBuilder.DropTable(
                name: "HisCatalogoItems");

            migrationBuilder.DropTable(
                name: "HisCatalogoUps");

            migrationBuilder.DropTable(
                name: "HisEstablecimientos");

            migrationBuilder.DropTable(
                name: "HisImportaciones");

            migrationBuilder.DropTable(
                name: "HisMaestrosCargas");

            migrationBuilder.DropTable(
                name: "HisNominalStaging");

            migrationBuilder.DropTable(
                name: "HisPacientesStaging");

            migrationBuilder.DropTable(
                name: "HisPersonalStaging");

            migrationBuilder.DropTable(
                name: "HisRegistradoresStaging");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "Pacientes");

            migrationBuilder.DropTable(
                name: "IpressList");

            migrationBuilder.DropTable(
                name: "TiposDocumento");

            migrationBuilder.DropTable(
                name: "Microredes");

            migrationBuilder.DropTable(
                name: "Redes");
        }
    }
}
