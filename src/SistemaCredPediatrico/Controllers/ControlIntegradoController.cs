using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Controllers;

[Authorize]
public class ControlIntegradoController : Controller
{
    private readonly IControlIntegradoService _controlService;
    private readonly IPacienteService _pacienteService;
    private readonly ICredMaterializadoService _materializadoService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<ControlIntegradoController> _logger;

    public ControlIntegradoController(
        IControlIntegradoService controlService,
        IPacienteService pacienteService,
        ICredMaterializadoService materializadoService,
        UserManager<ApplicationUser> userManager,
        ILogger<ControlIntegradoController> logger)
    {
        _controlService = controlService;
        _pacienteService = pacienteService;
        _materializadoService = materializadoService;
        _userManager = userManager;
        _logger = logger;
    }

    // GET: /ControlIntegrado/Ficha/5
    // Vista principal — timeline + historial del paciente
    public async Task<IActionResult> Ficha(int idPaciente)
    {
        var userActual = await _userManager.GetUserAsync(User);
        if (userActual == null) return Unauthorized();

        var paciente = await _pacienteService.ObtenerPorIdAsync(idPaciente);
        if (paciente == null || !PacienteEstaEnAlcance(paciente, userActual)) return NotFound();

        var programacion = await _controlService
            .GenerarProgramacionCompletaAsync(idPaciente);
        var historial = await _controlService
            .ListarPorPacienteAsync(idPaciente);

        ViewBag.Paciente = paciente;
        ViewBag.Programacion = programacion;
        ViewBag.PuedeRegistrarControl = await PuedeRegistrarControlAsync(userActual);
        return View(historial);
    }

    // GET: /ControlIntegrado/Registrar?idPaciente=5&numeroControl=1&grupoEdad=Recién Nacido
    [HttpGet]
    public async Task<IActionResult> Registrar(
        int idPaciente, int numeroControl, string? grupoEdad = null)
    {
        var userActual = await _userManager.GetUserAsync(User);
        if (userActual == null) return Unauthorized();

        if (!await PuedeRegistrarControlAsync(userActual))
        {
            TempData["Error"] = "No tiene permisos para registrar controles.";
            return RedirectToAction(nameof(Ficha), new { idPaciente });
        }

        var paciente = await _pacienteService.ObtenerPorIdAsync(idPaciente);
        if (paciente == null || !PacienteEstaEnAlcance(paciente, userActual)) return NotFound();

        if (!await ControlEstaVencidoAsync(idPaciente, numeroControl, grupoEdad))
        {
            TempData["Error"] = "El control aun no esta vencido. Solo se puede registrar cuando corresponda por fecha.";
            return RedirectToAction(nameof(Ficha), new { idPaciente });
        }

        try
        {
            var control = await _controlService
                .PrepararControlAsync(idPaciente, numeroControl, grupoEdad);
            return View(control);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al preparar control");
            TempData["Error"] = "Error al preparar el control.";
            return RedirectToAction(nameof(Ficha), new { idPaciente });
        }
    }

    // POST: /ControlIntegrado/Registrar
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Registrar(ControlIntegrado control)
    {
        var userActual = await _userManager.GetUserAsync(User);
        if (userActual == null) return Unauthorized();

        if (!await PuedeRegistrarControlAsync(userActual))
        {
            TempData["Error"] = "No tiene permisos para registrar controles.";
            return RedirectToAction(nameof(Ficha), new { idPaciente = control.IdPaciente });
        }

        var paciente = await _pacienteService.ObtenerPorIdAsync(control.IdPaciente);
        if (paciente == null || !PacienteEstaEnAlcance(paciente, userActual)) return NotFound();

        if (!await ControlEstaVencidoAsync(control.IdPaciente, control.NumeroControl, control.GrupoEdad))
        {
            TempData["Error"] = "El control aun no esta vencido. No se registro ningun dato.";
            return RedirectToAction(nameof(Ficha), new { idPaciente = control.IdPaciente });
        }

        ModelState.Remove("Paciente");
        ModelState.Remove("GrupoEdad");
        ModelState.Remove("DiagnosticoNutricional");
        ModelState.Remove("DiagnosticoAnemia");
        ModelState.Remove("SeveridadAnemia");
        ModelState.Remove("HemoglobinaAjustada");
        ModelState.Remove("IMC");
        ModelState.Remove("UsuarioRegistro");

        if (!ModelState.IsValid)
        {
            control.Paciente = paciente;
            return View(control);
        }

        control.UsuarioRegistro = User.Identity?.Name ?? "sistema";
        control.Realizado = true;

        var ok = await _controlService.RegistrarAsync(control);
        if (ok)
        {
            await _materializadoService.RefrescarPacienteAsync(control.IdPaciente);
            TempData["Exito"] = $"Control N°{control.NumeroControl} registrado correctamente.";
            return RedirectToAction(nameof(Ficha), new { idPaciente = control.IdPaciente });
        }

        ModelState.AddModelError("", "Error al guardar el control.");
        control.Paciente = paciente;
        return View(control);
    }

    // GET: /ControlIntegrado/Ver/10
    public async Task<IActionResult> Ver(int id)
    {
        var userActual = await _userManager.GetUserAsync(User);
        if (userActual == null) return Unauthorized();

        var control = await _controlService.ObtenerPorIdAsync(id);
        if (control?.Paciente == null || !PacienteEstaEnAlcance(control.Paciente, userActual))
            return NotFound();
        return View(control);
    }

    // GET: /ControlIntegrado/DetallePanel/10 — panel inline en ficha
    public async Task<IActionResult> DetallePanel(int id)
    {
        var userActual = await _userManager.GetUserAsync(User);
        if (userActual == null) return Unauthorized();

        var control = await _controlService.ObtenerPorIdAsync(id);
        if (control?.Paciente == null || !PacienteEstaEnAlcance(control.Paciente, userActual))
            return NotFound();
        return PartialView("_ControlDetalleCompacto", control);
    }

    // POST: /ControlIntegrado/Eliminar
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(int id, int idPaciente)
    {
        var userActual = await _userManager.GetUserAsync(User);
        if (userActual == null) return Unauthorized();

        var paciente = await _pacienteService.ObtenerPorIdAsync(idPaciente);
        if (paciente == null || !PacienteEstaEnAlcance(paciente, userActual)) return NotFound();

        var ok = await _controlService.EliminarAsync(id);
        if (ok)
            await _materializadoService.RefrescarPacienteAsync(idPaciente);
        TempData[ok ? "Exito" : "Error"] = ok ? "Control eliminado." : "Error al eliminar.";
        return RedirectToAction(nameof(Ficha), new { idPaciente });
    }

    private static bool PacienteEstaEnAlcance(Paciente paciente, ApplicationUser user)
    {
        if (paciente == null || user == null) return false;
        if (user.IdIpress.HasValue) return paciente.IdIpress == user.IdIpress;
        if (user.IdMicrored.HasValue) return paciente.Ipress?.IdMicrored == user.IdMicrored;
        if (user.IdRed.HasValue) return paciente.Ipress?.Microred?.IdRed == user.IdRed;
        return true;
    }

    private async Task<bool> PuedeRegistrarControlAsync(ApplicationUser user)
    {
        if (user == null) return false;

        if (await _userManager.IsInRoleAsync(user, "SuperAdmin") ||
            await _userManager.IsInRoleAsync(user, "JefeRed") ||
            await _userManager.IsInRoleAsync(user, "JefeMicrored"))
        {
            return false;
        }

        return user.IdIpress.HasValue;
    }

    private async Task<bool> ControlEstaVencidoAsync(int idPaciente, int numeroControl, string? grupoEdad)
    {
        var programacion = await _controlService.GenerarProgramacionCompletaAsync(idPaciente);
        return programacion.Any(c =>
            !c.EsRealizado &&
            c.EsVencido &&
            c.NumeroControl == numeroControl &&
            (string.IsNullOrWhiteSpace(grupoEdad) || c.GrupoEdad == grupoEdad));
    }
}

