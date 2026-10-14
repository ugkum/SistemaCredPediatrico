using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.His;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Respositories.Abstract;

namespace SistemaCredPediatrico.Services;

// HisImportJobRequest en Services/HisImportBackgroundRunner.cs

public class HisImportService : IHisImportService
{
    private const int BatchSize = 500;
    private readonly DatabaseContext _context;
    private readonly string? _connectionString;
    private readonly bool _usarBulkCopy;
    private readonly int _bulkBatchSize;
    private readonly IHisMaestrosService _maestrosService;
    private readonly IHisConfigService _configService;
    private readonly IProduccionPersonalService _produccionService;
    private readonly ICredMaterializadoService _materializadoService;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly HisImportJobRegistry _jobRegistry;
    private readonly ILogger<HisImportService> _logger;

    public HisImportService(
        DatabaseContext context,
        IConfiguration configuration,
        IHisMaestrosService maestrosService,
        IHisConfigService configService,
        IProduccionPersonalService produccionService,
        ICredMaterializadoService materializadoService,
        IServiceScopeFactory scopeFactory,
        HisImportJobRegistry jobRegistry,
        ILogger<HisImportService> logger)
    {
        _context = context;
        _connectionString = configuration.GetConnectionString("conexion");
        _usarBulkCopy = configuration.GetValue("HisImport:UsarBulkCopy", true);
        _bulkBatchSize = configuration.GetValue("HisImport:BulkCopyBatchSize", HisNominalBulkLoader.DefaultBatchSize);
        _maestrosService = maestrosService;
        _configService = configService;
        _produccionService = produccionService;
        _materializadoService = materializadoService;
        _scopeFactory = scopeFactory;
        _jobRegistry = jobRegistry;
        _logger = logger;
    }

    public async Task<HisImportacion> IniciarImportacionAsync(string? usuario, string? tipoCarga = null, int? idWorkspace = null)
    {
        var imp = new HisImportacion
        {
            UsuarioImportacion = usuario,
            Estado = "Pendiente",
            TipoCarga = tipoCarga,
            IdWorkspace = idWorkspace
        };
        _context.HisImportaciones.Add(imp);
        await _context.SaveChangesAsync();
        return imp;
    }

    public async Task<HisImportacion?> ObtenerImportacionAsync(int id) =>
        await _context.HisImportaciones.FindAsync(id);

    public async Task<List<HisImportacion>> ListarImportacionesAsync(int? idWorkspace = null)
    {
        var q = _context.HisImportaciones.AsQueryable();
        if (idWorkspace.HasValue)
            q = q.Where(i => i.IdWorkspace == idWorkspace);
        else
            q = q.Where(i => i.IdWorkspace == null);

        return await q
            .OrderByDescending(i => i.FechaInicio)
            .Take(20)
            .ToListAsync();
    }

    public async Task CargarDesdeRutasAsync(int idImportacion, string rutaPacientes, string rutaPersonal, string rutaRegistradores, string rutaNominal)
    {
        await using var s1 = File.OpenRead(rutaPacientes);
        await CargarPacientesAsync(idImportacion, s1);
        await using var s2 = File.OpenRead(rutaPersonal);
        await CargarPersonalAsync(idImportacion, s2);
        await using var s3 = File.OpenRead(rutaRegistradores);
        await CargarRegistradoresAsync(idImportacion, s3);
        await using var s4 = File.OpenRead(rutaNominal);
        await CargarNominalAsync(idImportacion, s4);
    }

    public async Task CargarPacientesAsync(int idImportacion, Stream csv, bool limpiarCompleto = false)
    {
        var imp = await _context.HisImportaciones.FindAsync(idImportacion)
            ?? throw new InvalidOperationException("Importación no encontrada.");
        await ActualizarProgresoAsync(idImportacion, "Cargando pacientes...", 5);

        if (limpiarCompleto)
        {
            var q = _context.HisPacientesStaging.AsQueryable();
            if (imp.IdWorkspace.HasValue)
                q = q.Where(p => p.IdWorkspace == imp.IdWorkspace);
            else
                q = q.Where(p => p.IdWorkspace == null);
            _context.HisPacientesStaging.RemoveRange(q);
            await _context.SaveChangesAsync();
        }

        var batch = new List<HisPacienteStaging>();
        long filas = 0;
        var idWs = imp.IdWorkspace;
        foreach (var row in HisCsvReader.LeerFilas(csv))
        {
            var idHis = HisCsvReader.ParseLong(HisCsvReader.Obtener(row, "Id_Paciente"));
            if (idHis == 0) continue;

            batch.Add(new HisPacienteStaging
            {
                IdImportacion = idImportacion,
                IdWorkspace = idWs,
                IdPacienteHis = idHis,
                IdTipoDocumento = HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Id_Tipo_Documento")),
                NumeroDocumento = Truncar(HisCsvReader.Obtener(row, "Numero_Documento"), 20),
                ApellidoPaterno = Truncar(HisCsvReader.Obtener(row, "Apellido_Paterno_Paciente"), 100),
                ApellidoMaterno = Truncar(HisCsvReader.Obtener(row, "Apellido_Materno_Paciente"), 100),
                Nombres = Truncar(HisCsvReader.Obtener(row, "Nombres_Paciente"), 150),
                FechaNacimiento = HisCsvReader.ParseFechaODefault(HisCsvReader.Obtener(row, "Fecha_Nacimiento"), DateTime.Today),
                Genero = HisCsvReader.Obtener(row, "Genero", "Género").ToUpperInvariant().FirstOrDefault() is 'F' ? "F" : "M",
                HistoriaClinica = Truncar(HisCsvReader.Obtener(row, "Historia_Clinica"), 20),
                IdEstablecimiento = HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Id_Establecimiento")),
                IdEtnia = HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Id_Etnia")) is var et and > 0 ? et : null
            });

            filas++;
            if (batch.Count >= BatchSize)
            {
                await GuardarPacientesBatchAsync(batch);
                batch.Clear();
                await ActualizarProgresoAsync(idImportacion, "Cargando pacientes...", 15, filas);
            }
        }
        if (batch.Count > 0) await GuardarPacientesBatchAsync(batch);

        imp.PacientesCargados = await _context.HisPacientesStaging.CountAsync(p => p.IdImportacion == idImportacion);
        imp.FilasProcesadas = filas;
        await ActualizarProgresoAsync(idImportacion, "Pacientes cargados", 25, filas, filas);
        await _context.SaveChangesAsync();
    }

    public async Task CargarPersonalAsync(int idImportacion, Stream csv, bool limpiarCompleto = false)
    {
        if (limpiarCompleto)
            _context.HisPersonalStaging.RemoveRange(_context.HisPersonalStaging);
        else
            _context.HisPersonalStaging.RemoveRange(
                _context.HisPersonalStaging.Where(p => p.IdImportacion == idImportacion));

        var batch = new List<HisPersonalStaging>();
        foreach (var row in HisCsvReader.LeerFilas(csv))
        {
            var id = HisCsvReader.ParseLong(HisCsvReader.Obtener(row, "Id_Personal"));
            if (id == 0) continue;
            batch.Add(new HisPersonalStaging
            {
                IdPersonalHis = id,
                IdImportacion = idImportacion,
                IdTipoDocumento = HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Id_Tipo_Documento")),
                NumeroDocumento = HisCsvReader.Obtener(row, "Numero_Documento"),
                ApellidoPaterno = HisCsvReader.Obtener(row, "Apellido_Paterno_Personal"),
                ApellidoMaterno = HisCsvReader.Obtener(row, "Apellido_Materno_Personal"),
                Nombres = HisCsvReader.Obtener(row, "Nombres_Personal"),
                IdEstablecimiento = HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Id_Establecimiento")),
                IdProfesion = HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Id_Profesion"))
            });
        }
        _context.HisPersonalStaging.AddRange(batch);
        await _context.SaveChangesAsync();

        var imp = await _context.HisImportaciones.FindAsync(idImportacion);
        if (imp != null) imp.PersonalCargado = batch.Count;
        await _context.SaveChangesAsync();
    }

    public async Task CargarRegistradoresAsync(int idImportacion, Stream csv, bool limpiarCompleto = false)
    {
        if (limpiarCompleto)
            _context.HisRegistradoresStaging.RemoveRange(_context.HisRegistradoresStaging);
        else
            _context.HisRegistradoresStaging.RemoveRange(
                _context.HisRegistradoresStaging.Where(r => r.IdImportacion == idImportacion));

        var batch = new List<HisRegistradorStaging>();
        foreach (var row in HisCsvReader.LeerFilas(csv))
        {
            var id = HisCsvReader.ParseLong(HisCsvReader.Obtener(row, "Id_Registrador"));
            if (id == 0) continue;
            batch.Add(new HisRegistradorStaging
            {
                IdRegistradorHis = id,
                IdImportacion = idImportacion,
                IdTipoDocumento = HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Id_Tipo_Documento")),
                NumeroDocumento = HisCsvReader.Obtener(row, "Numero_Documento"),
                ApellidoPaterno = HisCsvReader.Obtener(row, "Apellido_Paterno_Registrador"),
                ApellidoMaterno = HisCsvReader.Obtener(row, "Apellido_Materno_Registrador"),
                Nombres = HisCsvReader.Obtener(row, "Nombres_Registrador")
            });
        }
        _context.HisRegistradoresStaging.AddRange(batch);
        await _context.SaveChangesAsync();

        var imp = await _context.HisImportaciones.FindAsync(idImportacion);
        if (imp != null) imp.RegistradoresCargados = batch.Count;
        await _context.SaveChangesAsync();
    }

    public async Task CargarNominalAsync(int idImportacion, Stream csv, bool limpiarStaging = true)
    {
        var imp = await _context.HisImportaciones.FindAsync(idImportacion)
            ?? throw new InvalidOperationException("Importación no encontrada.");
        await ActualizarProgresoAsync(idImportacion, "Cargando nominal...", 30);

        if (limpiarStaging)
        {
            await _context.HisNominalStaging
                .Where(n => n.IdImportacion == idImportacion)
                .ExecuteDeleteAsync();
        }

        if (_usarBulkCopy && !string.IsNullOrWhiteSpace(_connectionString))
        {
            var bulk = await HisNominalBulkLoader.CargarAsync(csv, idImportacion, _connectionString, _bulkBatchSize);
            imp.NominalCargado = (int)bulk.FilasInsertadas;
            imp.FilasTotales = bulk.FilasInsertadas;
            imp.FilasProcesadas = bulk.FilasInsertadas;

            if (imp.NominalCargado == 0)
            {
                var cols = bulk.Encabezados.Count > 0
                    ? string.Join(", ", bulk.Encabezados.Take(12))
                    : "(sin encabezados detectados)";
                var msg = bulk.FilasLeidas == 0
                    ? $"El archivo NOMINAL no tiene filas de datos. Verifique delimitador (; o ,), codificación y que la primera fila sea encabezado. Columnas: {cols}."
                    : $"Ninguna fila tiene Id_Cita válido ({bulk.FilasLeidas} fila(s) leídas, 0 aceptadas). Columnas detectadas: {cols}. Revise que exista la columna Id_Cita con valores numéricos.";
                throw new InvalidOperationException(msg);
            }

            _logger.LogInformation("Nominal bulk: {Filas} filas en {Importacion}", bulk.FilasInsertadas, idImportacion);
            await AplicarWorkspaceNominalAsync(idImportacion, imp.IdWorkspace);
            await ActualizarProgresoAsync(idImportacion, "Nominal cargado (bulk)", 50, bulk.FilasInsertadas, bulk.FilasInsertadas);
            await _context.SaveChangesAsync();
            return;
        }

        if (csv.CanSeek) csv.Position = 0;
        var encabezados = HisCsvReader.LeerEncabezados(csv);
        if (csv.CanSeek) csv.Position = 0;

        var batch = new List<HisNominalStaging>();
        long filasLeidas = 0;
        long filas = 0;
        var idWs = imp.IdWorkspace;
        foreach (var row in HisCsvReader.LeerFilas(csv))
        {
            filasLeidas++;
            var idCita = HisCsvReader.ParseLong(HisCsvReader.ObtenerValor(row, "Id_Cita", "ID_CITA", "IdCita", "IDCITA"));
            if (idCita == 0) continue;
            filas++;

            batch.Add(new HisNominalStaging
            {
                IdImportacion = idImportacion,
                IdWorkspace = idWs,
                IdCita = idCita,
                Anio = HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Anio", "Año")),
                Mes = HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Mes")),
                Dia = HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Dia", "Día")),
                FechaAtencion = HisCsvReader.ParseFechaODefault(HisCsvReader.Obtener(row, "Fecha_Atencion"), DateTime.Today),
                IdUps = HisCsvReader.Obtener(row, "Id_Ups"),
                IdEstablecimiento = HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Id_Establecimiento")),
                IdPacienteHis = HisCsvReader.ParseLong(HisCsvReader.Obtener(row, "Id_Paciente")),
                IdPersonalHis = HisCsvReader.ParseLong(HisCsvReader.Obtener(row, "Id_Personal")),
                IdRegistradorHis = HisCsvReader.ParseLong(HisCsvReader.Obtener(row, "Id_Registrador")),
                EdadReg = HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Edad_Reg")),
                TipoEdad = string.IsNullOrEmpty(HisCsvReader.Obtener(row, "Tipo_Edad")) ? "M" : HisCsvReader.Obtener(row, "Tipo_Edad"),
                AnioActualPaciente = HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Anio_Actual_Paciente")),
                MesActualPaciente = HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Mes_Actual_Paciente")),
                DiaActualPaciente = HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Dia_Actual_Paciente")),
                CodigoItem = Truncar(HisCsvReader.Obtener(row, "Codigo_Item"), 20),
                ValorLab = HisCsvReader.Obtener(row, "Valor_Lab"),
                TipoDiagnostico = Truncar(HisCsvReader.Obtener(row, "Tipo_Diagnostico", "Tipo_Dx"), 5),
                CodigoLote = Truncar(HisCsvReader.Obtener(row, "Lote", "Num_Lote", "Numero_Lote", "Nro_Lote"), 20),
                NumeroPagina = ParseOpcional(HisCsvReader.Obtener(row, "Num_Pag", "Num_Pagina", "Pagina", "Numero_Pagina", "Nro_Pagina")),
                NumeroRegistro = ParseOpcional(HisCsvReader.Obtener(row, "Num_Reg", "Num_Registro", "Registro", "Numero_Registro", "Nro_Registro")),
                IdCorrelativo = HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Id_Correlativo")),
                Peso = HisCsvReader.ParseDecimal(HisCsvReader.Obtener(row, "Peso")),
                Talla = HisCsvReader.ParseDecimal(HisCsvReader.Obtener(row, "Talla")),
                Hemoglobina = HisCsvReader.ParseDecimal(HisCsvReader.Obtener(row, "Hemoglobina")),
                PerimetroCefalico = HisCsvReader.ParseDecimal(HisCsvReader.Obtener(row, "Perimetro_Cefalico")),
                PerimetroAbdominal = HisCsvReader.ParseDecimal(HisCsvReader.Obtener(row, "Perimetro_Abdominal")),
                IdDosis = HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Id_dosis", "Id_Dosis")) is var d and > 0 ? d : null,
                Renipress = HisCsvReader.Obtener(row, "renipress", "Renipress"),
                FechaResultadoHb = HisCsvReader.ParseFecha(HisCsvReader.Obtener(row, "Fecha_Resultado_Hb")),
                FechaRegistro = HisCsvReader.ParseFecha(HisCsvReader.Obtener(row, "Fecha_Registro")),
                CondicionGestante = HisCsvReader.Obtener(row, "condicion_gestante", "Condicion_Gestante")
            });

            if (batch.Count >= BatchSize)
            {
                _context.HisNominalStaging.AddRange(batch);
                await _context.SaveChangesAsync();
                batch.Clear();
                await ActualizarProgresoAsync(idImportacion, "Cargando nominal...", 45, filas);
            }
        }
        if (batch.Count > 0)
        {
            _context.HisNominalStaging.AddRange(batch);
            await _context.SaveChangesAsync();
        }

        imp.NominalCargado = await _context.HisNominalStaging.CountAsync(n => n.IdImportacion == idImportacion);
        imp.FilasTotales = filas;
        imp.FilasProcesadas = filas;

        if (imp.NominalCargado == 0)
        {
            var cols = encabezados.Count > 0
                ? string.Join(", ", encabezados.Take(12))
                : "(sin encabezados detectados)";
            var msg = filasLeidas == 0
                ? $"El archivo NOMINAL no tiene filas de datos. Verifique delimitador (; o ,), codificación y que la primera fila sea encabezado. Columnas: {cols}."
                : $"Ninguna fila tiene Id_Cita válido ({filasLeidas} fila(s) leídas, 0 aceptadas). Columnas detectadas: {cols}. Revise que exista la columna Id_Cita con valores numéricos.";
            throw new InvalidOperationException(msg);
        }

        await ActualizarProgresoAsync(idImportacion, "Nominal cargado", 50, filas, filas);
        await _context.SaveChangesAsync();
    }

    public async Task<(int Pacientes, int Personal, int Registradores, int Nominal, int NominalPendiente, int PacientesSistema)> ObtenerResumenStagingAsync(int? idWorkspace = null)
    {
        IQueryable<HisPacienteStaging> pacQ = _context.HisPacientesStaging;
        IQueryable<HisPersonalStaging> perQ = _context.HisPersonalStaging;
        IQueryable<HisRegistradorStaging> regQ = _context.HisRegistradoresStaging;
        IQueryable<HisNominalStaging> nomQ = _context.HisNominalStaging;

        if (idWorkspace.HasValue)
        {
            pacQ = pacQ.Where(p => p.IdWorkspace == idWorkspace);
            perQ = perQ.Where(p => p.IdWorkspace == idWorkspace);
            regQ = regQ.Where(r => r.IdWorkspace == idWorkspace);
            nomQ = nomQ.Where(n => n.IdWorkspace == idWorkspace);
        }
        else
        {
            pacQ = pacQ.Where(p => p.IdWorkspace == null);
            perQ = perQ.Where(p => p.IdWorkspace == null);
            regQ = regQ.Where(r => r.IdWorkspace == null);
            nomQ = nomQ.Where(n => n.IdWorkspace == null);
        }

        var pacientes = await pacQ.CountAsync();
        var personal = await perQ.CountAsync();
        var registradores = await regQ.CountAsync();
        var nominal = await nomQ.CountAsync();
        var nominalPendiente = await nomQ.CountAsync(n => !n.Procesado);
        var pacientesSistema = await _context.Pacientes.CountAsync(p => p.ImportadoHis);
        return (pacientes, personal, registradores, nominal, nominalPendiente, pacientesSistema);
    }

    private async Task AplicarWorkspaceNominalAsync(int idImportacion, int? idWorkspace)
    {
        if (!idWorkspace.HasValue) return;
        await _context.HisNominalStaging
            .Where(n => n.IdImportacion == idImportacion)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IdWorkspace, idWorkspace));
    }

    private async Task<int?> WorkspaceDeImportacionAsync(int idImportacion) =>
        await _context.HisImportaciones
            .Where(i => i.IdImportacion == idImportacion)
            .Select(i => i.IdWorkspace)
            .FirstOrDefaultAsync();

    public async Task<HisImportacion?> ObtenerCualquierCargaActivaAsync()
    {
        var estadosActivos = new[] { "Pendiente", "En proceso", "Cargando", "Procesando" };
        return await _context.HisImportaciones
            .Where(i => estadosActivos.Contains(i.Estado))
            .OrderByDescending(i => i.FechaInicio)
            .FirstOrDefaultAsync();
    }

    public async Task<bool> CancelarImportacionAsync(int? idImportacion = null, string? tipoCarga = null)
    {
        HisImportacion? imp;
        if (idImportacion.HasValue)
            imp = await ObtenerImportacionAsync(idImportacion.Value);
        else if (!string.IsNullOrEmpty(tipoCarga))
            imp = await ObtenerCargaActivaPorTipoAsync(tipoCarga);
        else
            imp = await ObtenerCualquierCargaActivaAsync();

        if (imp == null || imp.Estado is "Completado" or "Error" or "Cancelado")
            return false;

        _jobRegistry.Cancelar(imp.IdImportacion);
        imp.Estado = "Cancelado";
        imp.FaseActual = "Cancelado por el usuario";
        imp.FechaFin = DateTime.Now;
        imp.MensajeError = null;
        await ActualizarEstadoAsync(imp);
        return true;
    }

    private void VerificarCancelacion(HisImportJobRequest request)
    {
        request.CancellationToken.ThrowIfCancellationRequested();
    }

    public async Task<bool> HayTrabajoImportacionActivoAsync()
    {
        var tipos = new[] { "SincronizarCred", "MaestroPaciente", "MaestroPersonal", "MaestroRegistrador", "Nominal" };
        foreach (var tipo in tipos)
        {
            if (await ObtenerCargaActivaPorTipoAsync(tipo) != null)
                return true;
        }
        return false;
    }

    public async Task<bool> IntentarSincronizacionAutomaticaAsync(CancellationToken cancellationToken = default)
    {
        if (await HayTrabajoImportacionActivoAsync())
            return false;

        var staging = await ObtenerResumenStagingAsync();
        if (staging.Pacientes == 0 || staging.NominalPendiente == 0)
            return false;

        cancellationToken.ThrowIfCancellationRequested();

        var imp = await IniciarImportacionAsync("SYNC-AUTO", "SincronizarCred");
        var request = new HisImportJobRequest
        {
            IdImportacion = imp.IdImportacion,
            Usuario = "SYNC-AUTO",
            Rol = "SuperAdmin",
            TipoCarga = "SincronizarCred"
        };

        await EjecutarSincronizacionCredAsync(request);
        return true;
    }

    public async Task EjecutarSincronizacionCredAsync(HisImportJobRequest request)
    {
        var imp = await _context.HisImportaciones.FindAsync(request.IdImportacion)
            ?? throw new InvalidOperationException("Importación no encontrada.");
        imp.Estado = "En proceso";
        imp.TipoCarga = "SincronizarCred";
        imp.FaseActual = "Iniciando sincronización CRED...";
        await _context.SaveChangesAsync();

        if (request.CancellationToken == default)
            request.CancellationToken = _jobRegistry.Vincular(request.IdImportacion);

        try
        {
            if (!await _context.HisPacientesStaging.AnyAsync())
                throw new InvalidOperationException("Primero cargue MAESTRO_PACIENTE.csv en staging.");
            if (!await _context.HisNominalStaging.AnyAsync(n => !n.Procesado))
                throw new InvalidOperationException("No hay filas nominal pendientes en staging.");

            await ProcesarImportacionAsync(request, stagingGlobal: true);
        }
        catch (Exception ex)
        {
            imp = await _context.HisImportaciones.FindAsync(request.IdImportacion);
            if (imp != null && imp.Estado != "Error")
            {
                imp.Estado = "Error";
                imp.MensajeError = ObtenerMensajeCompleto(ex);
                imp.FaseActual = "Error";
                imp.FechaFin = DateTime.Now;
                await _context.SaveChangesAsync();
            }
            throw;
        }
        finally
        {
            _jobRegistry.Liberar(request.IdImportacion);
        }
    }

    public async Task<HisImportacion> ProcesarImportacionAsync(HisImportJobRequest request, bool stagingGlobal = false)
    {
        var idImportacion = request.IdImportacion;
        var imp = await _context.HisImportaciones.FindAsync(idImportacion)
            ?? throw new InvalidOperationException("Importación no encontrada.");

        var alcance = new HisAlcance
        {
            Rol = request.Rol ?? string.Empty,
            IdRed = request.IdRed,
            IdMicrored = request.IdMicrored,
            IdIpress = request.IdIpressDefault
        };

        await ActualizarProgresoAsync(idImportacion, "Procesando datos...", 55);
        var log = new StringBuilder();
        var ipressAlcance = await _configService.ListarIpressAlcanceAsync(alcance);

        try
        {
            VerificarCancelacion(request);

            var (mapeados, pendientes, enNominal) = await _configService.ResumenMapeoAsync(alcance);
            log.AppendLine($"Mapeo previo: {mapeados} mapeados, {pendientes} pendientes (de {enNominal} en nominal).");
            if (pendientes > 0)
                log.AppendLine("ADVERTENCIA: Hay establecimientos sin mapear. Los pacientes de esos IPRESS no se importarán.");

            await ConstruirMapaEstablecimientosAsync(idImportacion, request, ipressAlcance, log, stagingGlobal);
            VerificarCancelacion(request);

            await ActualizarProgresoAsync(idImportacion, "Importando pacientes CRED...", 65);
            imp.PacientesProcesados = await ProcesarPacientesAsync(idImportacion, request, ipressAlcance, log, sincronizarTodos: false, stagingGlobal);
            VerificarCancelacion(request);

            await ActualizarProgresoAsync(idImportacion, "Importando controles CRED...", 75);
            var resultado = await ProcesarNominalAsync(idImportacion, request.Usuario, log, stagingGlobal);
            var prod = await _produccionService.SincronizarDesdeNominalAsync(stagingGlobal ? null : idImportacion);
            log.AppendLine($"Producción personal sincronizada: {prod} atenciones (Id_Correlativo=1).");
            imp.ControlesProcesados = resultado.Controles;
            imp.HemoglobinasProcesadas = resultado.Hemoglobinas;
            imp.VacunasProcesadas = resultado.Vacunas;
            imp.SuplementosProcesados = resultado.Suplementos;
            imp.RegistrosOmitidos = resultado.Omitidos;

            imp.Estado = "Completado";
            imp.ProgresoPorcentaje = 100;
            imp.FaseActual = "Completado — calendario actualizándose en segundo plano";
            imp.FechaFin = DateTime.Now;
            imp.DetalleLog = log.ToString();
            log.AppendLine("Calendario/alertas: actualización en segundo plano (no bloquea).");
            EncolarMaterializacionEnSegundoPlano(request);
        }
        catch (OperationCanceledException)
        {
            imp.Estado = "Cancelado";
            imp.FaseActual = "Cancelado por el usuario";
            imp.FechaFin = DateTime.Now;
            imp.DetalleLog = log.ToString();
        }
        catch (Exception ex)
        {
            imp.Estado = "Error";
            imp.MensajeError = ObtenerMensajeCompleto(ex);
            imp.DetalleLog = log.AppendLine(ex.ToString()).ToString();
            imp.FechaFin = DateTime.Now;
            imp.FaseActual = "Error";
        }

        await _context.SaveChangesAsync();
        return imp;
    }

    private void EncolarMaterializacionEnSegundoPlano(HisImportJobRequest request)
    {
        var idIpress = request.IdIpressDefault;
        var idMicrored = request.IdMicrored;
        var idRed = request.IdRed;

        _ = Task.Run(async () =>
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var mat = scope.ServiceProvider.GetRequiredService<ICredMaterializadoService>();

                if (idIpress.HasValue || idMicrored.HasValue || idRed.HasValue)
                {
                    await mat.RefrescarAlcanceAsync(idIpress, idMicrored, idRed);
                    return;
                }

                for (var i = 0; i < 80; i++)
                {
                    var n = await mat.RefrescarMaterializacionPendienteAsync(250);
                    if (n == 0) break;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Materialización CRED en segundo plano");
            }
        });
    }

    public async Task<HisImportacion?> ObtenerCargaActivaPorTipoAsync(string tipoCarga)
    {
        var estadosActivos = new[] { "Pendiente", "En proceso", "Cargando", "Procesando" };
        return await _context.HisImportaciones
            .Where(i => i.TipoCarga == tipoCarga && estadosActivos.Contains(i.Estado))
            .OrderByDescending(i => i.FechaInicio)
            .FirstOrDefaultAsync();
    }

    public async Task EjecutarCargaMaestroAsync(HisImportJobRequest request, string tipoMaestro)
    {
        var imp = await _context.HisImportaciones.FindAsync(request.IdImportacion)
            ?? throw new InvalidOperationException("Importación no encontrada.");
        imp.Estado = "En proceso";
        imp.TipoCarga = tipoMaestro;
        await _context.SaveChangesAsync();

        if (!await _maestrosService.EstanCargadosAsync())
            throw new InvalidOperationException(AppBranding.MaestrosRequeridos);

        try
        {
            switch (tipoMaestro)
            {
                case "MaestroPaciente":
                    if (string.IsNullOrEmpty(request.RutaPacientes) || !File.Exists(request.RutaPacientes))
                        throw new FileNotFoundException("No se encontró MAESTRO_PACIENTE.csv");
                    await using (var s = File.OpenRead(request.RutaPacientes))
                        await CargarPacientesAsync(request.IdImportacion, s, limpiarCompleto: true);
                    imp.FaseActual = "CSV en staging — use Sincronizar CRED cuando cargue nominales";
                    break;
                case "MaestroPersonal":
                    if (string.IsNullOrEmpty(request.RutaPersonal) || !File.Exists(request.RutaPersonal))
                        throw new FileNotFoundException("No se encontró MAESTRO_PERSONAL.csv");
                    await using (var s = File.OpenRead(request.RutaPersonal))
                        await CargarPersonalAsync(request.IdImportacion, s, limpiarCompleto: true);
                    imp.FaseActual = "CSV en staging";
                    break;
                case "MaestroRegistrador":
                    if (string.IsNullOrEmpty(request.RutaRegistradores) || !File.Exists(request.RutaRegistradores))
                        throw new FileNotFoundException("No se encontró MAESTRO_REGISTRADOR.csv");
                    await using (var s = File.OpenRead(request.RutaRegistradores))
                        await CargarRegistradoresAsync(request.IdImportacion, s, limpiarCompleto: true);
                    imp.FaseActual = "CSV en staging";
                    break;
                default:
                    throw new ArgumentException($"Tipo de maestro no válido: {tipoMaestro}");
            }

            imp = await _context.HisImportaciones.FindAsync(request.IdImportacion)
                ?? throw new InvalidOperationException("Importación no encontrada.");
            imp.Estado = "Completado";
            imp.ProgresoPorcentaje = 100;
            imp.FaseActual = "Completado";
            imp.FechaFin = DateTime.Now;
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            imp = await _context.HisImportaciones.FindAsync(request.IdImportacion);
            if (imp != null)
            {
                imp.Estado = "Error";
                imp.MensajeError = ObtenerMensajeCompleto(ex);
                imp.FaseActual = "Error";
                imp.FechaFin = DateTime.Now;
                await _context.SaveChangesAsync();
            }
            throw;
        }
        finally
        {
            EliminarTemporales(request);
        }
    }

    public async Task EjecutarCargaNominalAsync(HisImportJobRequest request, bool procesarDespues)
    {
        var imp = await _context.HisImportaciones.FindAsync(request.IdImportacion)
            ?? throw new InvalidOperationException("Importación no encontrada.");
        imp.Estado = "En proceso";
        imp.TipoCarga = "Nominal";
        await _context.SaveChangesAsync();

        if (!request.IdWorkspace.HasValue && !await _context.HisPacientesStaging.AnyAsync(p => p.IdWorkspace == null))
            throw new InvalidOperationException("Primero cargue MAESTRO_PACIENTE.csv (tabla staging vacía).");

        try
        {
            var ruta = ObtenerRutasNominal(request).FirstOrDefault();
            if (string.IsNullOrEmpty(ruta) || !File.Exists(ruta))
                throw new FileNotFoundException("Archivo NOMINAL no encontrado.");

            await using (var s = File.OpenRead(ruta))
                await CargarNominalAsync(request.IdImportacion, s, limpiarStaging: false);

            if (procesarDespues && !request.IdWorkspace.HasValue)
                await ProcesarImportacionAsync(request);
            else
            {
                imp = (await _context.HisImportaciones.FindAsync(request.IdImportacion))!;
                imp.Estado = "Completado";
                imp.ProgresoPorcentaje = 100;
                imp.FaseActual = "Nominal en staging (sin procesar)";
                imp.FechaFin = DateTime.Now;
                await _context.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            imp = await _context.HisImportaciones.FindAsync(request.IdImportacion);
            if (imp != null)
            {
                imp.Estado = "Error";
                imp.MensajeError = ObtenerMensajeCompleto(ex);
                imp.FechaFin = DateTime.Now;
                await _context.SaveChangesAsync();
            }
            throw;
        }
        finally
        {
            EliminarTemporales(request);
        }
    }

    public async Task EjecutarColaNominalAsync(HisImportJobRequest request, IReadOnlyList<string> rutasNominal)
    {
        var imp = await _context.HisImportaciones.FindAsync(request.IdImportacion)
            ?? throw new InvalidOperationException("Importación no encontrada.");
        imp.Estado = "En proceso";
        imp.TipoCarga = "Nominal";
        await _context.SaveChangesAsync();

        if (!await _context.HisPacientesStaging.AnyAsync())
            throw new InvalidOperationException("Primero cargue MAESTRO_PACIENTE.csv.");

        try
        {
            var existentes = rutasNominal.Where(File.Exists).ToList();
            if (existentes.Count == 0)
                throw new FileNotFoundException("No se encontró ningún archivo NOMINAL para cargar.");

            var total = existentes.Count;
            for (var i = 0; i < total; i++)
            {
                var ruta = existentes[i];
                var pct = (int)((i + 0.5) / total * 40);
                await ActualizarProgresoAsync(request.IdImportacion, $"Cargando nominal {i + 1}/{total}...", pct);
                await using var s = File.OpenRead(ruta);
                await CargarNominalAsync(request.IdImportacion, s, limpiarStaging: i == 0);
            }

            if (request.ProcesarNominalDespues)
            {
                await ActualizarProgresoAsync(request.IdImportacion, "Procesando todos los nominales...", 50);
                await ProcesarImportacionAsync(request);
            }
            else
            {
                imp = (await _context.HisImportaciones.FindAsync(request.IdImportacion))!;
                imp.Estado = "Completado";
                imp.ProgresoPorcentaje = 100;
                imp.FaseActual = $"{total} nominal(es) en staging";
                imp.FechaFin = DateTime.Now;
                await _context.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            imp = await _context.HisImportaciones.FindAsync(request.IdImportacion);
            if (imp != null)
            {
                imp.Estado = "Error";
                imp.MensajeError = ObtenerMensajeCompleto(ex);
                imp.FechaFin = DateTime.Now;
                await _context.SaveChangesAsync();
            }
            throw;
        }
        finally
        {
            foreach (var r in rutasNominal)
            {
                try { if (File.Exists(r)) File.Delete(r); } catch { }
            }
        }
    }

    private static void EliminarTemporales(HisImportJobRequest request)
    {
        foreach (var ruta in new[] { request.RutaPacientes, request.RutaPersonal, request.RutaRegistradores, request.RutaNominal }
            .Concat(request.RutasNominal).Where(r => !string.IsNullOrEmpty(r)).Distinct())
        {
            try { if (File.Exists(ruta!)) File.Delete(ruta!); } catch { }
        }
    }

    public async Task EjecutarImportacionCompletaAsync(HisImportJobRequest request)
    {
        var imp = await _context.HisImportaciones.FindAsync(request.IdImportacion)
            ?? throw new InvalidOperationException("Importación no encontrada.");
        imp.Estado = "En proceso";
        await _context.SaveChangesAsync();

        if (!await _maestrosService.EstanCargadosAsync())
            throw new InvalidOperationException(
                AppBranding.MaestrosRequeridos + " Cárguelos desde Importar HIS o Mapeo HIS.");

        await LimpiarStagingImportacionAsync(request.IdImportacion);

        if (!string.IsNullOrEmpty(request.RutaPacientes) && File.Exists(request.RutaPacientes))
        {
            await using var s = File.OpenRead(request.RutaPacientes);
            await CargarPacientesAsync(request.IdImportacion, s);
        }
        if (!string.IsNullOrEmpty(request.RutaPersonal) && File.Exists(request.RutaPersonal))
        {
            await using var s = File.OpenRead(request.RutaPersonal);
            await CargarPersonalAsync(request.IdImportacion, s);
        }
        if (!string.IsNullOrEmpty(request.RutaRegistradores) && File.Exists(request.RutaRegistradores))
        {
            await using var s = File.OpenRead(request.RutaRegistradores);
            await CargarRegistradoresAsync(request.IdImportacion, s);
        }
        var rutasNominal = ObtenerRutasNominal(request);
        var primeraNominal = true;
        foreach (var ruta in rutasNominal)
        {
            if (!File.Exists(ruta)) continue;
            await using var s = File.OpenRead(ruta);
            await CargarNominalAsync(request.IdImportacion, s, limpiarStaging: primeraNominal);
            primeraNominal = false;
        }

        await ProcesarImportacionAsync(request);

        var rutasTemp = new List<string?>();
        rutasTemp.Add(request.RutaPacientes);
        rutasTemp.Add(request.RutaPersonal);
        rutasTemp.Add(request.RutaRegistradores);
        rutasTemp.Add(request.RutaNominal);
        rutasTemp.AddRange(rutasNominal);
        foreach (var ruta in rutasTemp.Distinct())
        {
            if (!string.IsNullOrEmpty(ruta) && File.Exists(ruta))
            {
                try { File.Delete(ruta); } catch { /* temp cleanup */ }
            }
        }
    }

    private static List<string> ObtenerRutasNominal(HisImportJobRequest request)
    {
        var rutas = request.RutasNominal.Where(r => !string.IsNullOrWhiteSpace(r)).ToList();
        if (rutas.Count == 0 && !string.IsNullOrEmpty(request.RutaNominal))
            rutas.Add(request.RutaNominal);
        return rutas;
    }

    public async Task ActualizarEstadoAsync(HisImportacion importacion)
    {
        _context.HisImportaciones.Update(importacion);
        await _context.SaveChangesAsync();
    }

    public async Task ActualizarProgresoAsync(int idImportacion, string fase, int porcentaje, long filasProcesadas = 0, long filasTotales = 0)
    {
        var imp = await _context.HisImportaciones.FindAsync(idImportacion);
        if (imp == null) return;
        imp.FaseActual = fase;
        imp.ProgresoPorcentaje = Math.Clamp(porcentaje, 0, 100);
        if (filasProcesadas > 0) imp.FilasProcesadas = filasProcesadas;
        if (filasTotales > 0) imp.FilasTotales = filasTotales;
        await _context.SaveChangesAsync();
    }

    private async Task LimpiarStagingImportacionAsync(int idImportacion)
    {
        _context.HisPacientesStaging.RemoveRange(
            _context.HisPacientesStaging.Where(p => p.IdImportacion == idImportacion));
        _context.HisPersonalStaging.RemoveRange(
            _context.HisPersonalStaging.Where(p => p.IdImportacion == idImportacion));
        _context.HisRegistradoresStaging.RemoveRange(
            _context.HisRegistradoresStaging.Where(r => r.IdImportacion == idImportacion));
        _context.HisNominalStaging.RemoveRange(
            _context.HisNominalStaging.Where(n => n.IdImportacion == idImportacion));
        await _context.SaveChangesAsync();
    }

    private async Task GuardarPacientesBatchAsync(List<HisPacienteStaging> batch)
    {
        _context.HisPacientesStaging.AddRange(batch);
        await _context.SaveChangesAsync();
    }

    private async Task ConstruirMapaEstablecimientosAsync(
        int idImportacion, HisImportJobRequest request, List<Ipress> ipressAlcance, StringBuilder log,
        bool stagingGlobal = false)
    {
        var nominalQuery = _context.HisNominalStaging.AsQueryable();
        if (!stagingGlobal && idImportacion > 0)
            nominalQuery = nominalQuery.Where(n => n.IdImportacion == idImportacion);

        var pares = await nominalQuery
            .Select(n => new { n.IdEstablecimiento, n.Renipress })
            .Distinct()
            .ToListAsync();

        var autoMapeados = 0;
        foreach (var par in pares)
        {
            if (par.IdEstablecimiento == 0) continue;
            var est = await _context.HisEstablecimientos.FindAsync(par.IdEstablecimiento);
            if (est == null)
            {
                est = new HisEstablecimiento
                {
                    IdEstablecimientoHis = par.IdEstablecimiento,
                    CodigoRenipress = NormalizarRenipress(par.Renipress) ?? par.Renipress,
                    Nombre = $"Establecimiento HIS {par.IdEstablecimiento}"
                };
                _context.HisEstablecimientos.Add(est);
            }
            else if (string.IsNullOrEmpty(est.CodigoRenipress) && !string.IsNullOrEmpty(par.Renipress))
            {
                est.CodigoRenipress = NormalizarRenipress(par.Renipress) ?? par.Renipress;
            }

            if (!est.IdIpress.HasValue)
            {
                var ipress = ResolverIpressEnAlcance(est, par.Renipress, ipressAlcance, request.IdIpressDefault);
                if (ipress != null)
                {
                    est.IdIpress = ipress.IdIpress;
                    if (!ipress.HisIdEstablecimiento.HasValue)
                        ipress.HisIdEstablecimiento = par.IdEstablecimiento;
                    autoMapeados++;
                }
            }
        }
        await _context.SaveChangesAsync();
        log.AppendLine($"Establecimientos en nominal: {pares.Count}, auto-mapeados en alcance: {autoMapeados}");
    }

    private static Ipress? ResolverIpressEnAlcance(
        HisEstablecimiento est, string? renipressNominal, List<Ipress> ipressAlcance, int? idDefault)
    {
        var ren = NormalizarRenipress(est.CodigoRenipress ?? renipressNominal);
        if (!string.IsNullOrEmpty(ren))
        {
            var porRenipress = ipressAlcance.FirstOrDefault(i =>
                string.Equals(i.CodigoRenipress, ren, StringComparison.OrdinalIgnoreCase));
            if (porRenipress != null) return porRenipress;
        }

        var porHis = ipressAlcance.FirstOrDefault(i => i.HisIdEstablecimiento == est.IdEstablecimientoHis);
        if (porHis != null) return porHis;

        if (idDefault.HasValue)
            return ipressAlcance.FirstOrDefault(i => i.IdIpress == idDefault);

        return null;
    }

    private async Task<int> ProcesarPacientesAsync(
        int idImportacion, HisImportJobRequest request, List<Ipress> ipressAlcance, StringBuilder log,
        bool sincronizarTodos = false, bool stagingGlobal = false)
    {
        var nominalQuery = _context.HisNominalStaging.AsQueryable();
        if (!stagingGlobal && idImportacion > 0)
            nominalQuery = nominalQuery.Where(n => n.IdImportacion == idImportacion);

        var nominalRows = await nominalQuery.ToListAsync();
        if (nominalRows.Count == 0 && !stagingGlobal && idImportacion > 0)
            nominalRows = await _context.HisNominalStaging
                .Where(n => n.IdImportacion == idImportacion)
                .ToListAsync();

        var idsPacientesCred = nominalRows
            .Where(n =>
            {
                var meses = HisCredMapper.CalcularEdadMeses(n.AnioActualPaciente, n.MesActualPaciente, n.DiaActualPaciente);
                return HisCredMapper.EsPediatrico(meses, n.CondicionGestante) &&
                       (HisCredMapper.EsCodigoCred(n.CodigoItem) ||
                        CoquitoVacunaCatalog.IncluirNominal(n.CodigoItem, n.CodigoLote));
            })
            .Select(n => n.IdPacienteHis)
            .Distinct()
            .ToHashSet();

        var pacientesQuery = _context.HisPacientesStaging.Where(p => !p.Procesado);
        if (!stagingGlobal && idImportacion > 0)
            pacientesQuery = pacientesQuery.Where(p => p.IdImportacion == idImportacion);
        if (!sincronizarTodos && idsPacientesCred.Count > 0)
            pacientesQuery = pacientesQuery.Where(p => idsPacientesCred.Contains(p.IdPacienteHis));

        var pacientesHis = await pacientesQuery.ToListAsync();
        if (pacientesHis.Count == 0)
        {
            log.AppendLine("Sin pacientes nuevos en staging para sincronizar.");
            return 0;
        }

        var idsHis = pacientesHis.Select(p => p.IdPacienteHis).Distinct().ToList();
        var existentes = await _context.Pacientes
            .Where(p => p.HisIdPaciente != null && idsHis.Contains(p.HisIdPaciente.Value))
            .ToDictionaryAsync(p => p.HisIdPaciente!.Value);

        var estIds = pacientesHis.Select(p => p.IdEstablecimiento).Distinct().ToList();
        var establecimientos = await _context.HisEstablecimientos
            .Where(e => estIds.Contains(e.IdEstablecimientoHis))
            .ToDictionaryAsync(e => e.IdEstablecimientoHis);

        var ipressPorEst = estIds.ToDictionary(
            id => id,
            id => ResolverIpressIdEstablecimiento(establecimientos.GetValueOrDefault(id), request, ipressAlcance));

        var dniKeys = pacientesHis
            .Where(p => !string.IsNullOrWhiteSpace(p.NumeroDocumento))
            .Select(p => p.NumeroDocumento!.Trim())
            .Distinct()
            .ToList();

        var dniPrimero = new Dictionary<(string Dni, int Tipo), Paciente>();
        if (dniKeys.Count > 0)
        {
            var candidatos = await _context.Pacientes
                .Where(p => p.Dni != null && dniKeys.Contains(p.Dni))
                .OrderBy(p => p.FechaRegistro).ThenBy(p => p.IdPaciente)
                .ToListAsync();

            foreach (var grupo in candidatos.GroupBy(p => (p.Dni!, p.IdTipoDocumento)))
                dniPrimero[grupo.Key] = grupo.First();
        }

        var historiasOcupadas = await _context.Pacientes
            .Where(p => p.HistoriClinica != null)
            .Select(p => new { p.HistoriClinica, p.HisIdPaciente })
            .ToListAsync();
        var hcPorHis = historiasOcupadas
            .Where(p => p.HistoriClinica != null)
            .GroupBy(p => p.HistoriClinica!)
            .ToDictionary(g => g.Key, g => g.First().HisIdPaciente);

        var procesados = 0;
        var omitidosSinIpress = 0;
        var duplicadosDni = 0;
        foreach (var hp in pacientesHis)
        {
            if (!ipressPorEst.TryGetValue(hp.IdEstablecimiento, out var idIpress) || !idIpress.HasValue)
            {
                omitidosSinIpress++;
                continue;
            }

            existentes.TryGetValue(hp.IdPacienteHis, out var paciente);

            var apellidos = TextSanitizer.MayusculasInvariantes($"{hp.ApellidoPaterno} {hp.ApellidoMaterno}");
            var nombres = TextSanitizer.MayusculasInvariantes(hp.Nombres);
            var tipoDoc = hp.IdTipoDocumento > 0 ? hp.IdTipoDocumento : 1;
            var hc = GenerarHistoriaClinicaEnMemoria(hp, hcPorHis);

            var (esDuplicado, idReferencia) = ResolverDuplicadoDni(hp, tipoDoc, dniPrimero);
            if (esDuplicado) duplicadosDni++;

            if (paciente == null)
            {
                paciente = new Paciente
                {
                    HisIdPaciente = hp.IdPacienteHis,
                    ImportadoHis = true,
                    IdTipoDocumento = tipoDoc,
                    Dni = hp.NumeroDocumento,
                    Nombres = nombres,
                    Apellidos = apellidos,
                    FechaNacimiento = hp.FechaNacimiento,
                    Sexo = hp.Genero,
                    IdEtnia = hp.IdEtnia,
                    HistoriClinica = hc,
                    IdIpress = idIpress.Value,
                    FechaRegistro = DateTime.Now,
                    EsDuplicadoDni = esDuplicado,
                    IdPacienteReferenciaDuplicado = idReferencia
                };
                _context.Pacientes.Add(paciente);
                existentes[hp.IdPacienteHis] = paciente;
                if (!string.IsNullOrEmpty(hc)) hcPorHis[hc] = hp.IdPacienteHis;
            }
            else
            {
                paciente.ImportadoHis = true;
                paciente.Nombres = nombres;
                paciente.Apellidos = apellidos;
                paciente.FechaNacimiento = hp.FechaNacimiento;
                paciente.Sexo = hp.Genero;
                if (hp.IdEtnia.HasValue) paciente.IdEtnia = hp.IdEtnia;
                if (!paciente.IdIpress.HasValue) paciente.IdIpress = idIpress;

                if (!string.IsNullOrWhiteSpace(hp.NumeroDocumento))
                {
                    paciente.Dni = hp.NumeroDocumento;
                    paciente.EsDuplicadoDni = esDuplicado;
                    paciente.IdPacienteReferenciaDuplicado = idReferencia;
                }
            }

            hp.Procesado = true;
            procesados++;

            if (procesados % BatchSize == 0)
            {
                await _context.SaveChangesAsync();
                await ActualizarProgresoAsync(idImportacion, $"Pacientes CRED… {procesados}/{pacientesHis.Count}", 65 + (int)(procesados * 8.0 / pacientesHis.Count));
            }
        }

        await _context.SaveChangesAsync();
        log.AppendLine($"Pacientes en staging a sincronizar: {pacientesHis.Count} (nominal CRED: {idsPacientesCred.Count} ids distintos).");
        log.AppendLine($"Pacientes importados al sistema: {procesados}");
        if (duplicadosDni > 0)
            log.AppendLine($"Con DNI duplicado (distinto Id HIS): {duplicadosDni}");
        if (omitidosSinIpress > 0)
            log.AppendLine($"Omitidos sin mapeo IPRESS: {omitidosSinIpress} — configure Mapeo HIS antes de reimportar.");
        return procesados;
    }

    private static (bool EsDuplicado, int? IdReferencia) ResolverDuplicadoDni(
        HisPacienteStaging hp, int tipoDoc, Dictionary<(string Dni, int Tipo), Paciente> dniPrimero)
    {
        if (string.IsNullOrWhiteSpace(hp.NumeroDocumento))
            return (false, null);

        var dni = hp.NumeroDocumento.Trim();
        if (!dniPrimero.TryGetValue((dni, tipoDoc), out var existente) || existente.HisIdPaciente == hp.IdPacienteHis)
            return (false, null);

        var idReferencia = existente.EsDuplicadoDni && existente.IdPacienteReferenciaDuplicado.HasValue
            ? existente.IdPacienteReferenciaDuplicado
            : existente.IdPaciente;
        return (true, idReferencia);
    }

    private static string GenerarHistoriaClinicaEnMemoria(HisPacienteStaging hp, Dictionary<string, long?> hcPorHis)
    {
        string hc;
        if (!string.IsNullOrWhiteSpace(hp.HistoriaClinica))
        {
            hc = hp.HistoriaClinica.Trim().ToUpperInvariant();
            if (hc.Length > 20) hc = hc[..20];
        }
        else
            hc = $"H{hp.IdPacienteHis % 10000000:D7}";

        if (hcPorHis.TryGetValue(hc, out var otroHis) && otroHis != hp.IdPacienteHis)
        {
            hc = $"H{hp.IdPacienteHis}";
            if (hc.Length > 20) hc = hc[^20..];
        }
        return hc;
    }

    private static int? ResolverIpressIdEstablecimiento(
        HisEstablecimiento? est, HisImportJobRequest request, List<Ipress> ipressAlcance)
    {
        if (est?.IdIpress != null)
            return ipressAlcance.Any(i => i.IdIpress == est.IdIpress) ? est.IdIpress : null;

        if (est != null)
        {
            var ip = ResolverIpressEnAlcance(est, null, ipressAlcance, request.IdIpressDefault);
            if (ip != null) return ip.IdIpress;
        }

        return null;
    }

    private static string? NormalizarRenipress(string? codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo)) return null;
        var limpio = codigo.Trim().TrimStart('0');
        return string.IsNullOrEmpty(limpio) ? codigo.Trim() : limpio;
    }

    private record ResultadoNominal(int Controles, int Hemoglobinas, int Vacunas, int Suplementos, int Omitidos);

    private async Task<ResultadoNominal> ProcesarNominalAsync(
        int idImportacion, string? usuario, StringBuilder log, bool stagingGlobal = false)
    {
        var filasQuery = _context.HisNominalStaging.Where(n => !n.Procesado);
        if (!stagingGlobal && idImportacion > 0)
            filasQuery = filasQuery.Where(n => n.IdImportacion == idImportacion);

        var filas = await filasQuery.ToListAsync();

        var citas = filas.GroupBy(f => f.IdCita).ToList();
        var controles = 0;
        var hbs = 0;
        var vacunas = 0;
        var suplementos = 0;
        var omitidos = 0;

        var pacienteMap = await _context.Pacientes
            .Where(p => p.HisIdPaciente != null)
            .ToDictionaryAsync(p => p.HisIdPaciente!.Value, p => p.IdPaciente);

        var controlesExistentes = await _context.ControlIntegrados
            .Where(c => c.HisIdCita != null && c.HisCodigoItem != null)
            .Select(c => new { c.HisIdCita, c.HisCodigoItem, c.IdPaciente })
            .ToListAsync();
        var controlKeys = controlesExistentes
            .Select(c => (c.HisIdCita!.Value, c.HisCodigoItem!, c.IdPaciente))
            .ToHashSet();

        var hemoglobinasExistentes = await _context.Hemoglobinas
            .Select(h => new { h.IdPaciente, Fecha = h.FechaEvaluacion.Date, h.HbOriginal })
            .ToListAsync();
        var hbKeys = hemoglobinasExistentes
            .Select(h => (h.IdPaciente, h.Fecha, h.HbOriginal))
            .ToHashSet();

        foreach (var cita in citas)
        {
            var rows = cita.ToList();
            var header = rows.First();
            var edadMeses = HisCredMapper.CalcularEdadMeses(
                header.AnioActualPaciente, header.MesActualPaciente, header.DiaActualPaciente);

            if (!HisCredMapper.EsPediatrico(edadMeses, header.CondicionGestante))
            {
                omitidos += rows.Count;
                continue;
            }

            if (!pacienteMap.TryGetValue(header.IdPacienteHis, out var idPaciente))
            {
                omitidos += rows.Count;
                continue;
            }

            var credRows = rows.Where(r => HisCredMapper.EsCodigoCred(r.CodigoItem)).ToList();
            var vacunaRows = rows
                .Where(r => HisCredMapper.EsVacuna(r.CodigoItem) &&
                            CoquitoVacunaCatalog.IncluirNominal(r.CodigoItem, r.CodigoLote))
                .ToList();
            var supleRows = rows.Where(r => CoquitoSuplementacionCatalog.EsCodigoSuplementacion(r.CodigoItem)).ToList();
            var vitARows = rows.Where(r => HisCredMapper.EsVitaminaA(r.CodigoItem)).ToList();
            var hbRows = rows.Where(r => HisCredMapper.EsHemoglobina(r.CodigoItem)).ToList();

            if (!credRows.Any())
            {
                if (supleRows.Any() || vitARows.Any())
                {
                    var edadDias = HisCredMapper.CalcularEdadDias(
                        header.AnioActualPaciente, header.MesActualPaciente, header.DiaActualPaciente,
                        header.TipoEdad, header.EdadReg);
                    var grupo = HisCredMapper.ObtenerGrupoPorEdad(edadMeses);
                    var numControl = header.TipoEdad == "M" && edadMeses < 365
                        ? Math.Clamp(header.EdadReg, 1, 11)
                        : 1;
                    var codigoRef = supleRows.FirstOrDefault()?.CodigoItem ?? vitARows.First().CodigoItem;
                    if (!controlKeys.Contains((header.IdCita, codigoRef, idPaciente)))
                    {
                        var peso = rows.Select(r => r.Peso).FirstOrDefault(p => p.HasValue);
                        var talla = rows.Select(r => r.Talla).FirstOrDefault(t => t.HasValue);
                        var hb = hbRows.Select(r => r.Hemoglobina).FirstOrDefault(h => h.HasValue)
                            ?? rows.Select(r => r.Hemoglobina).FirstOrDefault(h => h.HasValue);

                        var control = new ControlIntegrado
                        {
                            IdPaciente = idPaciente,
                            HisIdCita = header.IdCita,
                            HisCodigoItem = codigoRef,
                            ImportadoHis = true,
                            FechaControl = header.FechaAtencion,
                            NumeroControl = numControl,
                            GrupoEdad = grupo,
                            EdadMeses = edadMeses,
                            EdadDias = edadDias,
                            Realizado = false,
                            Peso = peso,
                            Talla = talla,
                            PerimetroCefalico = rows.Select(r => r.PerimetroCefalico).FirstOrDefault(p => p.HasValue),
                            PerimetroAbdominal = rows.Select(r => r.PerimetroAbdominal).FirstOrDefault(p => p.HasValue),
                            Hemoglobina = hb,
                            RequiereHemoglobina = hb.HasValue,
                            UsuarioRegistro = usuario ?? "IMPORT-HIS",
                            FechaRegistro = header.FechaRegistro ?? header.FechaAtencion
                        };

                        if (vacunaRows.Any())
                        {
                            control.VacunasCorresponden = HisCredMapper.FormatearVacunas(
                                vacunaRows.Select(v => (v.CodigoItem, v.ValorLab, v.IdDosis)));
                            control.VacunasVerificadas = true;
                            vacunas += vacunaRows.Count;
                        }

                        if (supleRows.Any())
                            AplicarSuplementacionImport(control, supleRows, ref suplementos);

                        if (vitARows.Any())
                        {
                            var (entregada, dosis) = HisCredMapper.MapearVitaminaA(vitARows.First().ValorLab);
                            control.RequiereVitaminaA = true;
                            control.VitaminaAEntregada = entregada;
                            control.DosisVitaminaA = dosis;
                        }

                        _context.ControlIntegrados.Add(control);
                        controlKeys.Add((header.IdCita, codigoRef, idPaciente));
                        controles++;
                    }
                }
                else if (!vacunaRows.Any() && !hbRows.Any())
                {
                    omitidos += rows.Count;
                    continue;
                }

                foreach (var r in rows) r.Procesado = true;
                continue;
            }

            foreach (var cred in credRows)
            {
                if (controlKeys.Contains((cred.IdCita, cred.CodigoItem, idPaciente)))
                    continue;

                var edadDias = HisCredMapper.CalcularEdadDias(
                    cred.AnioActualPaciente, cred.MesActualPaciente, cred.DiaActualPaciente,
                    cred.TipoEdad, cred.EdadReg);

                var (grupo, numControl) = HisCredMapper.MapearCred(
                    cred.CodigoItem, cred.ValorLab, edadMeses, edadDias, cred.DiaActualPaciente);

                var peso = cred.Peso ?? rows.Select(r => r.Peso).FirstOrDefault(p => p.HasValue);
                var talla = cred.Talla ?? rows.Select(r => r.Talla).FirstOrDefault(t => t.HasValue);
                var hb = cred.Hemoglobina ?? hbRows.Select(r => r.Hemoglobina).FirstOrDefault(h => h.HasValue)
                    ?? rows.Select(r => r.Hemoglobina).FirstOrDefault(h => h.HasValue);

                var control = new ControlIntegrado
                {
                    IdPaciente = idPaciente,
                    HisIdCita = cred.IdCita,
                    HisCodigoItem = cred.CodigoItem,
                    ImportadoHis = true,
                    FechaControl = cred.FechaAtencion,
                    NumeroControl = numControl,
                    GrupoEdad = grupo,
                    EdadMeses = edadMeses,
                    EdadDias = edadDias,
                    Realizado = true,
                    Peso = peso,
                    Talla = talla,
                    PerimetroCefalico = cred.PerimetroCefalico ?? rows.Select(r => r.PerimetroCefalico).FirstOrDefault(p => p.HasValue),
                    PerimetroAbdominal = cred.PerimetroAbdominal ?? rows.Select(r => r.PerimetroAbdominal).FirstOrDefault(p => p.HasValue),
                    Hemoglobina = hb,
                    RequiereHemoglobina = hb.HasValue,
                    UsuarioRegistro = usuario ?? "IMPORT-HIS",
                    FechaRegistro = cred.FechaRegistro ?? cred.FechaAtencion
                };

                if (vacunaRows.Any())
                {
                    control.VacunasCorresponden = HisCredMapper.FormatearVacunas(
                        vacunaRows.Select(v => (v.CodigoItem, v.ValorLab, v.IdDosis)));
                    control.VacunasVerificadas = true;
                    vacunas += vacunaRows.Count;
                }

                if (supleRows.Any())
                    AplicarSuplementacionImport(control, supleRows, ref suplementos);

                if (vitARows.Any())
                {
                    var (entregada, dosis) = HisCredMapper.MapearVitaminaA(vitARows.First().ValorLab);
                    control.RequiereVitaminaA = true;
                    control.VitaminaAEntregada = entregada;
                    control.DosisVitaminaA = dosis;
                }

                _context.ControlIntegrados.Add(control);
                controlKeys.Add((cred.IdCita, cred.CodigoItem, idPaciente));
                controles++;

                if (hb.HasValue && hbRows.Any())
                {
                    var hbRow = hbRows.First();
                    var fechaHb = (hbRow.FechaResultadoHb ?? cred.FechaAtencion).Date;
                    if (!hbKeys.Contains((idPaciente, fechaHb, hb.Value)))
                    {
                        _context.Hemoglobinas.Add(new Hemoglobina
                        {
                            IdPaciente = idPaciente,
                            FechaEvaluacion = hbRow.FechaResultadoHb ?? cred.FechaAtencion,
                            HbOriginal = hb.Value,
                            HbAjustada = hb.Value,
                            Diagnostico = hb < 11 ? "Anemia" : "Normal",
                            Severidad = hb < 7 ? "Severa" : hb < 11 ? "Leve" : "Normal",
                            ColorBadge = hb < 11 ? "danger" : "success",
                            UsuarioRegistro = usuario ?? "IMPORT-HIS"
                        });
                        hbKeys.Add((idPaciente, fechaHb, hb.Value));
                        hbs++;
                    }
                }
            }

            foreach (var r in rows) r.Procesado = true;

            if (controles % 100 == 0)
                await _context.SaveChangesAsync();
        }

        await _context.SaveChangesAsync();
        log.AppendLine($"Controles CRED: {controles}, Hb: {hbs}, Vacunas: {vacunas}, Suplementos: {suplementos}, Omitidos: {omitidos}");
        return new ResultadoNominal(controles, hbs, vacunas, suplementos, omitidos);
    }

    private static int? ParseOpcional(string? v)
    {
        var n = HisCsvReader.ParseInt(v);
        return n > 0 ? n : null;
    }

    private static void AplicarSuplementacionImport(
        ControlIntegrado control, List<HisNominalStaging> supleRows, ref int suplementos)
    {
        var principal = supleRows
            .OrderByDescending(s => s.CodigoItem.StartsWith("99199.26", StringComparison.OrdinalIgnoreCase))
            .ThenBy(s => s.CodigoItem)
            .First();

        control.RequiereSuplementacion = true;
        control.SuplementoEntregado = supleRows.Any(s =>
            CoquitoSuplementacionCatalog.TieneLabRegistrado(s.ValorLab));
        control.TipoSuplemento = CoquitoSuplementacionCatalog.ResolverTipoSuplemento(principal.CodigoItem);
        control.TipoProtocolo = CoquitoSuplementacionCatalog.ResolverProtocolo(principal.CodigoItem);
        control.NumeroSuplemento = supleRows
            .Select(s => CoquitoSuplementacionCatalog.LabANumero(s.ValorLab))
            .FirstOrDefault(n => n.HasValue);

        var suplObs = CoquitoSuplementacionCatalog.FormatearEntregas(supleRows.Select(s => s.ValorLab));
        if (!string.IsNullOrEmpty(suplObs))
            control.Observaciones = string.IsNullOrEmpty(control.Observaciones)
                ? suplObs
                : $"{control.Observaciones}; {suplObs}";

        suplementos += supleRows.Count;
    }

    private static string Truncar(string s, int max) =>
        string.IsNullOrEmpty(s) ? string.Empty : s.Length <= max ? s : s[..max];

    private static string ObtenerMensajeCompleto(Exception ex)
    {
        var msg = ex.Message;
        var inner = ex.InnerException;
        while (inner != null)
        {
            msg += " → " + inner.Message;
            inner = inner.InnerException;
        }
        return msg;
    }
}
