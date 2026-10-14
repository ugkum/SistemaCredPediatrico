using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.His;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services;

namespace SistemaCredPediatrico.Controllers;

[Authorize(Roles = "Informatica,JefeRed,JefeMicrored,Profesional,Enterprise")]
public class ImportacionController : Controller
{
    private readonly IHisImportService _hisImportService;
    private readonly HisImportBackgroundRunner _backgroundRunner;
    private readonly IHisMaestrosService _maestrosService;
    private readonly IHisConfigService _configService;
    private readonly UserManager<ApplicationUser> _userManager;

    public ImportacionController(
        IHisImportService hisImportService,
        HisImportBackgroundRunner backgroundRunner,
        IHisMaestrosService maestrosService,
        IHisConfigService configService,
        UserManager<ApplicationUser> userManager)
    {
        _hisImportService = hisImportService;
        _backgroundRunner = backgroundRunner;
        _maestrosService = maestrosService;
        _configService = configService;
        _userManager = userManager;
    }

    [Authorize(Roles = "Informatica,Profesional")]
    public IActionResult Index(string? tab = null)
    {
        ViewBag.AdminConsoleTab = tab;
        return View();
    }

    private async Task<HisImportacion> IniciarImportacionScopedAsync(ApplicationUser user, string? tipoCarga = null)
    {
        var alcance = await ObtenerAlcanceAsync();
        var idWs = alcance.UsaWorkspace ? user.IdWorkspace : null;
        return await _hisImportService.IniciarImportacionAsync(user.Email, tipoCarga, idWs);
    }

    [HttpGet]
    public async Task<IActionResult> HistorialJson()
    {
        var alcance = await ObtenerAlcanceAsync();
        var lista = await _hisImportService.ListarImportacionesAsync(
            alcance.UsaWorkspace ? alcance.IdWorkspace : null);
        return Json(lista.Take(15).Select(h => new
        {
            h.IdImportacion,
            Tipo = string.IsNullOrEmpty(h.TipoCarga) ? "—" : h.TipoCarga.Replace("Maestro", "M.").Replace("Nominal", "Nom."),
            TipoCompleto = h.TipoCarga ?? "",
            Estado = h.Estado == "Completado" ? "OK" : h.Estado == "Error" ? "Err" : h.Estado,
            EstadoRaw = h.Estado,
            h.ProgresoPorcentaje
        }));
    }

    [HttpGet]
    public async Task<IActionResult> ProgresoPorTipoJson(string tipo)
    {
        var imp = await _hisImportService.ObtenerCargaActivaPorTipoAsync(tipo);
        if (imp == null)
            return Json(new { activo = false });

        return Json(new
        {
            activo = true,
            imp.IdImportacion,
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
            Completado = imp.Estado is "Completado" or "Error"
        });
    }

    [HttpGet]
    public async Task<IActionResult> ProgresoJson(int id)
    {
        var imp = await _hisImportService.ObtenerImportacionAsync(id);
        if (imp == null) return NotFound();

        return Json(new
        {
            imp.IdImportacion,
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
            Completado = imp.Estado is "Completado" or "Error"
        });
    }

    [Authorize(Roles = "Informatica")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SubirMaestroPaciente(IFormFile archivo)
        => await SubirMaestroAsync("MaestroPaciente", archivo, (j, p) => j.RutaPacientes = p);

    [Authorize(Roles = "Informatica")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SubirMaestroPersonal(IFormFile archivo)
        => await SubirMaestroAsync("MaestroPersonal", archivo, (j, p) => j.RutaPersonal = p);

    [Authorize(Roles = "Informatica")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SubirMaestroRegistrador(IFormFile archivo)
        => await SubirMaestroAsync("MaestroRegistrador", archivo, (j, p) => j.RutaRegistradores = p);

    [Authorize(Roles = "Informatica")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SubirNominal(IFormFile archivo, bool procesar = false)
    {
        if (archivo == null || archivo.Length == 0)
        {
            TempData["Error"] = "Seleccione un archivo NOMINAL.";
            return RedirectToAction(nameof(Index));
        }
        return await IniciarNominalAsync(new List<IFormFile> { archivo }, procesar);
    }

    [Authorize(Roles = "Informatica")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SubirNominalCola(List<IFormFile> archivos, bool procesar = false)
    {
        archivos = archivos?.Where(f => f.Length > 0).ToList() ?? new();
        if (archivos.Count == 0)
        {
            TempData["Error"] = "Seleccione al menos un archivo NOMINAL.";
            return RedirectToAction(nameof(Index));
        }
        return await IniciarNominalAsync(archivos, procesar);
    }

    [Authorize(Roles = "Informatica")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubirArchivos(
        IFormFile? archivoPacientes,
        IFormFile? archivoPersonal,
        IFormFile? archivoRegistradores,
        List<IFormFile>? archivosNominal)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        archivosNominal = archivosNominal?.Where(f => f.Length > 0).ToList() ?? new();
        if (archivoPacientes == null || archivosNominal.Count == 0)
        {
            TempData["Error"] = "Debe subir MAESTRO_PACIENTE y al menos un archivo NOMINAL (puede seleccionar varios meses).";
            return RedirectToAction(nameof(Index));
        }

        if (!await _maestrosService.EstanCargadosAsync())
        {
            TempData["Error"] = "Los maestros HIS no están cargados. Pida al SuperAdmin que los cargue una vez.";
            return RedirectToAction(nameof(Index));
        }

        var alcance = await ObtenerAlcanceAsync();
        var (_, pendientes, _) = await _configService.ResumenMapeoAsync(alcance);
        if (pendientes > 0)
            TempData["Error"] = $"Advertencia: {pendientes} establecimiento(s) sin mapear. Los pacientes de esos IPRESS no se importarán.";

        var imp = await IniciarImportacionScopedAsync(user);
        var tempDir = Path.Combine(Path.GetTempPath(), "SistemaCredPediatrico", imp.IdImportacion.ToString());
        Directory.CreateDirectory(tempDir);

        var job = CrearJob(imp.IdImportacion, user, alcance);
        job.Usuario = user.Email;
        job.RutaPacientes = await GuardarTemporalAsync(archivoPacientes, tempDir, "pacientes.csv");
        for (var i = 0; i < archivosNominal.Count; i++)
            job.RutasNominal.Add(await GuardarTemporalAsync(archivosNominal[i], tempDir, $"nominal_{i + 1}.csv"));
        if (archivoPersonal != null)
            job.RutaPersonal = await GuardarTemporalAsync(archivoPersonal, tempDir, "personal.csv");
        if (archivoRegistradores != null)
            job.RutaRegistradores = await GuardarTemporalAsync(archivoRegistradores, tempDir, "registradores.csv");

        job.TipoCarga = "Completa";
        _backgroundRunner.Ejecutar(job);
        return RedirectToAction(nameof(Index), new { id = imp.IdImportacion });
    }

    private async Task<IActionResult> SubirMaestroAsync(string tipo, IFormFile? archivo, Action<HisImportJobRequest, string> asignarRuta)
    {
        if (archivo == null || archivo.Length == 0)
        {
            TempData["Error"] = "Debe seleccionar un archivo CSV.";
            return RedirectToAction(nameof(Index));
        }

        if (tipo == "MaestroPaciente" && !await _maestrosService.EstanCargadosAsync())
        {
            TempData["Error"] = AppBranding.MaestrosRequeridos;
            return RedirectToAction(nameof(Index));
        }

        var activa = await _hisImportService.ObtenerCargaActivaPorTipoAsync(tipo);
        if (activa != null)
        {
            TempData["Error"] = $"Ya hay una carga de {tipo} en proceso (#{activa.IdImportacion}).";
            return RedirectToAction(nameof(Index));
        }

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var alcance = await ObtenerAlcanceAsync();
        var imp = await IniciarImportacionScopedAsync(user, tipo);
        var tempDir = Path.Combine(Path.GetTempPath(), "SistemaCredPediatrico", imp.IdImportacion.ToString());
        Directory.CreateDirectory(tempDir);

        var job = CrearJob(imp.IdImportacion, user, alcance);
        job.Usuario = user.Email;
        job.TipoCarga = tipo;
        asignarRuta(job, await GuardarTemporalAsync(archivo, tempDir, $"{tipo}.csv"));

        _backgroundRunner.Ejecutar(job);
        return RedirectToAction(nameof(Index), new { jobId = imp.IdImportacion, jobTipo = tipo });
    }

    private async Task<IActionResult> IniciarNominalAsync(List<IFormFile> archivos, bool procesar)
    {
        if (!await _maestrosService.EstanCargadosAsync())
        {
            TempData["Error"] = AppBranding.MaestrosRequeridosCorto;
            return RedirectToAction(nameof(Index));
        }

        var activa = await _hisImportService.ObtenerCargaActivaPorTipoAsync("Nominal");
        if (activa != null)
        {
            TempData["Error"] = $"Ya hay una carga nominal en proceso (#{activa.IdImportacion}).";
            return RedirectToAction(nameof(Index));
        }

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var alcance = await ObtenerAlcanceAsync();
        var imp = await IniciarImportacionScopedAsync(user, "Nominal");
        var tempDir = Path.Combine(Path.GetTempPath(), "SistemaCredPediatrico", imp.IdImportacion.ToString());
        Directory.CreateDirectory(tempDir);

        var job = CrearJob(imp.IdImportacion, user, alcance);
        job.Usuario = user.Email;
        job.TipoCarga = "Nominal";
        job.ProcesarNominalDespues = procesar;

        for (var i = 0; i < archivos.Count; i++)
        {
            var ruta = await GuardarTemporalAsync(archivos[i], tempDir, $"nominal_{i + 1}.csv");
            job.ColaNominal.Add(ruta);
        }

        _backgroundRunner.Ejecutar(job);
        return RedirectToAction(nameof(Index), new { jobId = imp.IdImportacion, jobTipo = "Nominal" });
    }

    [Authorize(Roles = "Informatica")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportarDesdeRutas()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        if (!await _maestrosService.EstanCargadosAsync())
        {
            TempData["Error"] = "Los maestros HIS no están cargados. Pida al SuperAdmin que los cargue una vez.";
            return RedirectToAction(nameof(Index));
        }

        const string basePath = @"c:\HISMINSA\ArchivosPlanosMaestros";
        var alcance = await ObtenerAlcanceAsync();
        var imp = await IniciarImportacionScopedAsync(user);
        var job = CrearJob(imp.IdImportacion, user, alcance);
        job.RutaPacientes = Path.Combine(basePath, "MAESTRO_PACIENTE.csv");
        job.RutaPersonal = Path.Combine(basePath, "MAESTRO_PERSONAL.csv");
        job.RutaRegistradores = Path.Combine(basePath, "MAESTRO_REGISTRADOR.csv");
        job.RutasNominal = Directory.Exists(basePath)
            ? Directory.GetFiles(basePath, "NOMINAL*.csv", SearchOption.TopDirectoryOnly).OrderBy(f => f).ToList()
            : new();
        job.Usuario = user.Email;

        if (!System.IO.File.Exists(job.RutaPacientes!) || job.RutasNominal.Count == 0)
        {
            TempData["Error"] = "No se encontró MAESTRO_PACIENTE.csv ni archivos NOMINAL*.csv en c:\\HISMINSA\\ArchivosPlanosMaestros";
            return RedirectToAction(nameof(Index));
        }

        job.TipoCarga = "Completa";
        _backgroundRunner.Ejecutar(job);
        return RedirectToAction(nameof(Index), new { id = job.IdImportacion });
    }

    [Authorize(Roles = "Informatica")]
    public async Task<IActionResult> Detalle(int id)
    {
        var imp = await _hisImportService.ObtenerImportacionAsync(id);
        if (imp == null) return NotFound();
        return View(imp);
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
            IdWorkspace = alcance.UsaWorkspace ? user.IdWorkspace : null,
            Rol = alcance.Rol
        };
}
