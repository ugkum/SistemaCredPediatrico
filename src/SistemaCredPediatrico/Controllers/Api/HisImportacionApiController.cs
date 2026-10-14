using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services;

namespace SistemaCredPediatrico.Controllers.Api;

[Authorize(Roles = "Informatica,Profesional")]
[ApiController]
[Route("api/his/importacion")]
public class HisImportacionApiController : ControllerBase
{
    private readonly IHisImportService _hisImportService;
    private readonly IHisMaestrosService _maestrosService;
    private readonly IHisConfigService _configService;
    private readonly HisImportBackgroundRunner _backgroundRunner;
    private readonly UserManager<ApplicationUser> _userManager;

    public HisImportacionApiController(
        IHisImportService hisImportService,
        IHisMaestrosService maestrosService,
        IHisConfigService configService,
        HisImportBackgroundRunner backgroundRunner,
        UserManager<ApplicationUser> userManager)
    {
        _hisImportService = hisImportService;
        _maestrosService = maestrosService;
        _configService = configService;
        _backgroundRunner = backgroundRunner;
        _userManager = userManager;
    }

    [HttpGet("contexto")]
    public async Task<IActionResult> Contexto()
    {
        var alcance = await ObtenerAlcanceAsync();
        var (mapeados, pendientes, _) = await _configService.ResumenMapeoAsync(alcance);
        var ultimaCarga = await _maestrosService.ObtenerUltimaCargaAsync();

        var staging = await _hisImportService.ObtenerResumenStagingAsync();

        return Ok(new
        {
            maestrosCargados = await _maestrosService.EstanCargadosAsync(),
            maestrosEstablecimientos = ultimaCarga?.Establecimientos,
            mapeoOk = mapeados,
            mapeoPendientes = pendientes,
            staging = new
            {
                pacientes = staging.Pacientes,
                personal = staging.Personal,
                registradores = staging.Registradores,
                nominal = staging.Nominal,
                nominalPendiente = staging.NominalPendiente,
                pacientesSistema = staging.PacientesSistema
            },
            trabajoActivo = await MapCargaActivaGlobalAsync(),
            cargas = new
            {
                maestroPaciente = await MapCargaAsync("MaestroPaciente"),
                maestroPersonal = await MapCargaAsync("MaestroPersonal"),
                maestroRegistrador = await MapCargaAsync("MaestroRegistrador"),
                nominal = await MapCargaAsync("Nominal"),
                sincronizarCred = await MapCargaAsync("SincronizarCred")
            }
        });
    }

    [HttpGet("historial")]
    public async Task<IActionResult> Historial()
    {
        var lista = await _hisImportService.ListarImportacionesAsync();
        return Ok(lista.Take(20).Select(h => new
        {
            h.IdImportacion,
            h.TipoCarga,
            h.Estado,
            h.ProgresoPorcentaje,
            h.FechaInicio,
            h.FechaFin,
            h.PacientesProcesados,
            h.ControlesProcesados,
            h.NominalCargado,
            h.FilasProcesadas,
            h.MensajeError
        }));
    }

    [HttpGet("progreso/tipo/{tipo}")]
    public async Task<IActionResult> ProgresoPorTipo(string tipo)
    {
        var imp = await _hisImportService.ObtenerCargaActivaPorTipoAsync(tipo);
        if (imp == null) return Ok(new { activo = false });
        return Ok(MapProgreso(imp, activo: true));
    }

    [HttpGet("progreso/{id:int}")]
    public async Task<IActionResult> Progreso(int id)
    {
        var imp = await _hisImportService.ObtenerImportacionAsync(id);
        if (imp == null) return NotFound();
        return Ok(MapProgreso(imp, activo: imp.Estado is "Pendiente" or "En proceso" or "Cargando" or "Procesando"));
    }

    [HttpPost("maestro-paciente")]
    [RequestSizeLimit(500_000_000)]
    public Task<IActionResult> SubirMaestroPaciente(IFormFile archivo) =>
        SubirMaestroAsync("MaestroPaciente", archivo, (j, p) => j.RutaPacientes = p);

    [HttpPost("maestro-personal")]
    [RequestSizeLimit(500_000_000)]
    public Task<IActionResult> SubirMaestroPersonal(IFormFile archivo) =>
        SubirMaestroAsync("MaestroPersonal", archivo, (j, p) => j.RutaPersonal = p);

    [HttpPost("maestro-registrador")]
    [RequestSizeLimit(500_000_000)]
    public Task<IActionResult> SubirMaestroRegistrador(IFormFile archivo) =>
        SubirMaestroAsync("MaestroRegistrador", archivo, (j, p) => j.RutaRegistradores = p);

    [HttpPost("nominal")]
    [RequestSizeLimit(500_000_000)]
    public Task<IActionResult> SubirNominal(IFormFile archivo, bool procesar = false) =>
        IniciarNominalAsync(new List<IFormFile> { archivo }, procesar);

    [HttpPost("cancelar")]
    public async Task<IActionResult> Cancelar([FromQuery] int? id, [FromQuery] string? tipo)
    {
        var ok = await _hisImportService.CancelarImportacionAsync(id, tipo);
        if (!ok)
            return NotFound(new { error = "No hay ninguna importación activa para cancelar." });
        return Ok(new { mensaje = "Proceso cancelado. Si la barra seguía en 95%, ya puede volver a subir archivos." });
    }

    [HttpPost("sincronizar-cred")]
    public async Task<IActionResult> SincronizarCred()
    {
        if (!await _maestrosService.EstanCargadosAsync())
            return BadRequest(new { error = AppBranding.MaestrosRequeridosCorto });

        var activa = await _hisImportService.ObtenerCargaActivaPorTipoAsync("SincronizarCred");
        if (activa != null)
            return Conflict(new { error = $"Ya hay una sincronización CRED en proceso (#{activa.IdImportacion})." });

        var staging = await _hisImportService.ObtenerResumenStagingAsync();
        if (staging.Pacientes == 0)
            return BadRequest(new { error = "Primero cargue MAESTRO_PACIENTE.csv en staging." });
        if (staging.NominalPendiente == 0)
            return BadRequest(new { error = "No hay nominal pendiente en staging. Suba archivos NOMINAL primero." });

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var alcance = await ObtenerAlcanceAsync();
        var imp = await _hisImportService.IniciarImportacionAsync(user.Email, "SincronizarCred");
        var job = CrearJob(imp.IdImportacion, user, alcance);
        job.Usuario = user.Email;
        job.TipoCarga = "SincronizarCred";

        _backgroundRunner.Ejecutar(job);
        return Ok(new { imp.IdImportacion, mensaje = "Sincronización CRED iniciada. Puede seguir usando el sistema mientras corre en segundo plano." });
    }

    private async Task<object?> MapCargaAsync(string tipo)
    {
        var imp = await _hisImportService.ObtenerCargaActivaPorTipoAsync(tipo);
        return imp == null ? null : MapProgreso(imp, activo: true);
    }

    private async Task<object?> MapCargaActivaGlobalAsync()
    {
        var imp = await _hisImportService.ObtenerCualquierCargaActivaAsync();
        return imp == null ? null : MapProgreso(imp, activo: true);
    }

    private static object MapProgreso(Models.Domain.His.HisImportacion imp, bool activo) => new
    {
        activo,
        imp.IdImportacion,
        tipo = imp.TipoCarga,
        imp.Estado,
        imp.ProgresoPorcentaje,
        imp.FaseActual,
        imp.FilasProcesadas,
        imp.FilasTotales,
        imp.PacientesCargados,
        imp.PacientesProcesados,
        imp.ControlesProcesados,
        imp.NominalCargado,
        imp.MensajeError,
        completado = imp.Estado is "Completado" or "Error"
    };

    private async Task<IActionResult> SubirMaestroAsync(
        string tipo, IFormFile? archivo, Action<HisImportJobRequest, string> asignarRuta)
    {
        if (archivo == null || archivo.Length == 0)
            return BadRequest(new { error = "Debe seleccionar un archivo CSV." });

        if (tipo == "MaestroPaciente" && !await _maestrosService.EstanCargadosAsync())
            return BadRequest(new { error = AppBranding.MaestrosRequeridos });

        var activa = await _hisImportService.ObtenerCargaActivaPorTipoAsync(tipo);
        if (activa != null)
            return Conflict(new { error = $"Ya hay una carga de {tipo} en proceso (#{activa.IdImportacion})." });

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var alcance = await ObtenerAlcanceAsync();
        var imp = await _hisImportService.IniciarImportacionAsync(user.Email, tipo);
        var tempDir = Path.Combine(Path.GetTempPath(), "SistemaCredPediatrico", imp.IdImportacion.ToString());
        Directory.CreateDirectory(tempDir);

        var job = CrearJob(imp.IdImportacion, user, alcance);
        job.Usuario = user.Email;
        job.TipoCarga = tipo;
        asignarRuta(job, await GuardarTemporalAsync(archivo, tempDir, $"{tipo}.csv"));

        _backgroundRunner.Ejecutar(job);
        return Ok(new { imp.IdImportacion, tipo, mensaje = "Carga iniciada." });
    }

    private async Task<IActionResult> IniciarNominalAsync(List<IFormFile> archivos, bool procesar)
    {
        archivos = archivos.Where(f => f.Length > 0).ToList();
        if (archivos.Count == 0)
            return BadRequest(new { error = "Seleccione un archivo NOMINAL." });

        if (!await _maestrosService.EstanCargadosAsync())
            return BadRequest(new { error = AppBranding.MaestrosRequeridosCorto });

        var activa = await _hisImportService.ObtenerCargaActivaPorTipoAsync("Nominal");
        if (activa != null)
            return Conflict(new { error = $"Ya hay una carga nominal en proceso (#{activa.IdImportacion})." });

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var alcance = await ObtenerAlcanceAsync();
        var imp = await _hisImportService.IniciarImportacionAsync(user.Email, "Nominal");
        var tempDir = Path.Combine(Path.GetTempPath(), "SistemaCredPediatrico", imp.IdImportacion.ToString());
        Directory.CreateDirectory(tempDir);

        var job = CrearJob(imp.IdImportacion, user, alcance);
        job.Usuario = user.Email;
        job.TipoCarga = "Nominal";
        job.ProcesarNominalDespues = procesar;

        for (var i = 0; i < archivos.Count; i++)
            job.ColaNominal.Add(await GuardarTemporalAsync(archivos[i], tempDir, $"nominal_{i + 1}.csv"));

        _backgroundRunner.Ejecutar(job);
        return Ok(new { imp.IdImportacion, tipo = "Nominal", mensaje = "Carga nominal iniciada." });
    }

    private static async Task<string> GuardarTemporalAsync(IFormFile file, string dir, string nombre)
    {
        var path = Path.Combine(dir, nombre);
        await using var stream = System.IO.File.Create(path);
        await file.CopyToAsync(stream);
        return path;
    }

    private async Task<HisAlcance> ObtenerAlcanceAsync()
    {
        var user = await _userManager.GetUserAsync(User) ?? throw new InvalidOperationException("Usuario no autenticado.");
        var roles = await _userManager.GetRolesAsync(user);
        return HisAlcanceFactory.DesdeUsuario(user, roles.FirstOrDefault());
    }

    private static HisImportJobRequest CrearJob(int idImportacion, ApplicationUser user, HisAlcance alcance) =>
        new()
        {
            IdImportacion = idImportacion,
            IdIpressDefault = user.IdIpress,
            IdRed = alcance.IdRed,
            IdMicrored = alcance.IdMicrored,
            Rol = alcance.Rol
        };
}
