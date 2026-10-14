using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Controllers;

[Authorize]
public class HemoglobinaController : Controller
{
    private readonly IHemoglobinaService _hbService;
    private readonly IPacienteService _pacienteService;
    private readonly UserManager<ApplicationUser> _userManager;

    public HemoglobinaController(
        IHemoglobinaService hbService,
        IPacienteService pacienteService,
        UserManager<ApplicationUser> userManager)
    {
        _hbService    = hbService;
        _pacienteService = pacienteService;
        _userManager = userManager;
    }

    // GET: /Hemoglobina/Index/5
    public async Task<IActionResult> Index(int idPaciente)
    {        var userActual = await _userManager.GetUserAsync(User);
        if (userActual == null) return Unauthorized();

        var paciente = await _pacienteService.ObtenerPorIdAsync(idPaciente);
        if (paciente == null || !PacienteEstaEnAlcance(paciente, userActual)) return NotFound();

        var historial = await _hbService.ListarPorPacienteAsync(idPaciente);
        ViewBag.Paciente = paciente;
        return View(historial);
    }

    // GET: /Hemoglobina/Crear?idPaciente=5
    [HttpGet]
    public async Task<IActionResult> Crear(int idPaciente)
    {        var userActual = await _userManager.GetUserAsync(User);
        if (userActual == null) return Unauthorized();

        var paciente = await _pacienteService.ObtenerPorIdAsync(idPaciente);
        if (paciente == null || !PacienteEstaEnAlcance(paciente, userActual)) return NotFound();

        ViewBag.Paciente = paciente;
        return View(new Hemoglobina
        {
            IdPaciente      = idPaciente,
            FechaEvaluacion = DateTime.Today
        });
    }

    // POST: /Hemoglobina/Crear
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(Hemoglobina hemo)
    {
        ModelState.Remove("Paciente");
        ModelState.Remove("Diagnostico");
        ModelState.Remove("Severidad");
        ModelState.Remove("ColorBadge");
        ModelState.Remove("Tratamiento");
        ModelState.Remove("UsuarioRegistro");

        if (!ModelState.IsValid)
        {
            ViewBag.Paciente = await _pacienteService.ObtenerPorIdAsync(hemo.IdPaciente);
            return View(hemo);
        }

        var paciente = await _pacienteService.ObtenerPorIdAsync(hemo.IdPaciente);
        if (paciente == null) return NotFound();

        // Calcular edad en meses para el diagnóstico
        var edadMeses = (int)(DateTime.Today - paciente.FechaNacimiento).TotalDays / 30;

        hemo.UsuarioRegistro = User.Identity?.Name ?? "sistema";

        var ok = await _hbService.RegistrarAsync(
            hemo, edadMeses, paciente.Sexo!, paciente.Prematuro);

        if (ok)
        {
            TempData["Exito"] = $"Hemoglobina registrada. Diagnóstico: {hemo.Diagnostico}";
            return RedirectToAction(nameof(Index), new { idPaciente = hemo.IdPaciente });
        }

        ModelState.AddModelError("", "Error al guardar.");
        ViewBag.Paciente = paciente;
        return View(hemo);
    }

    // POST: /Hemoglobina/Eliminar
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(int id, int idPaciente)
    {
        var userActual = await _userManager.GetUserAsync(User);
        if (userActual == null) return Unauthorized();

        var paciente = await _pacienteService.ObtenerPorIdAsync(idPaciente);
        if (paciente == null || !PacienteEstaEnAlcance(paciente, userActual)) return NotFound();

        var ok = await _hbService.EliminarAsync(id);
        TempData[ok ? "Exito" : "Error"] = ok
            ? "Registro eliminado." : "Error al eliminar.";
        return RedirectToAction(nameof(Index), new { idPaciente });
    }

    private static bool PacienteEstaEnAlcance(Paciente paciente, ApplicationUser user)
    {
        if (paciente == null || user == null) return false;
        if (user.IdIpress.HasValue) return paciente.IdIpress == user.IdIpress;
        if (user.IdMicrored.HasValue) return paciente.Ipress?.IdMicrored == user.IdMicrored;
        if (user.IdRed.HasValue) return paciente.Ipress?.Microred?.IdRed == user.IdRed;
        return true;
    }
}