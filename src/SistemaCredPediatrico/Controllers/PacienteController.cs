using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Controllers;

[Authorize(Roles = "JefeRed,JefeMicrored,Enfermero,Tecnico")]
public class PacienteController : Controller
{
    private readonly IPacienteService _pacienteService;
    private readonly ITipoDocumentoService _tipoDocumentoService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IOrganizacionService _organizacionService;
    private readonly ICredRegistroDiarioService _registroDiarioService;

    public PacienteController(
        IPacienteService pacienteService,
        ITipoDocumentoService tipoDocumentoService,
        UserManager<ApplicationUser> userManager,
        IOrganizacionService organizacionService,
        ICredRegistroDiarioService registroDiarioService)
    {
        _pacienteService = pacienteService;
        _tipoDocumentoService = tipoDocumentoService;
        _userManager = userManager;
        _organizacionService = organizacionService;
        _registroDiarioService = registroDiarioService;
    }

    public IActionResult Nuevo()
    {
        return View();
    }
    // GET: /Paciente/Index
    public IActionResult Index() => View();

    [HttpGet]
    public async Task<IActionResult> ExportarRegistroDiario(
        int? filtroMicro = null, int? filtroIpress = null,
        string? grupoEdad = null, int? filtroAnio = null, int? filtroMes = null, int? filtroDia = null)
    {
        var userActual = await _userManager.GetUserAsync(User);
        if (userActual == null) return Unauthorized();

        var roles = await _userManager.GetRolesAsync(userActual);
        var rol = roles.FirstOrDefault();
        int? idIpress = userActual.IdIpress;
        int? idMicrored = userActual.IdMicrored;
        int? idRed = userActual.IdRed;

        if (rol == "JefeRed") { idMicrored = filtroMicro ?? userActual.IdMicrored; idIpress = filtroIpress; }
        else if (rol == "JefeMicrored") idIpress = filtroIpress ?? userActual.IdIpress;

        filtroAnio ??= DateTime.Today.Year;
        filtroMes ??= DateTime.Today.Month;

        var bytes = await _registroDiarioService.GenerarExcelRegistroDiarioAsync(
            filtroAnio, filtroMes, filtroDia, idIpress, idMicrored, idRed);

        var mesTxt = new DateTime(filtroAnio.Value, filtroMes.Value, 1)
            .ToString("MMMM", new System.Globalization.CultureInfo("es-PE"));
        var nombre = $"FORMATOS_CRED_{mesTxt}_{filtroAnio}.xlsx";
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombre);
    }

    [HttpGet]
    public async Task<IActionResult> Crear()
    {
        var userActual = await _userManager.GetUserAsync(User);
        if (userActual == null) return Unauthorized();
        if (!PuedeModificarPacientes(userActual))
        {
            TempData["Error"] = "Los pacientes se gestionan vía importación HIS (rol Informática). Use la ficha CRED para seguimiento.";
            return RedirectToAction(nameof(Index));
        }

        var paciente = new Paciente
        {
            FechaRegistro = DateTime.Now,
            IdTipoDocumento = 1
        };
        await CargarTiposDocumentoAsync();
        return View(paciente);
    }
    // POST: /Paciente/Crear
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(Paciente paciente)
    {
        var userActual = await _userManager.GetUserAsync(User);
        if (userActual == null) return Unauthorized();
        if (!PuedeModificarPacientes(userActual))
        {
            TempData["Error"] = "Los pacientes se gestionan vía importación HIS (rol Informática). Use la ficha CRED para seguimiento.";
            return RedirectToAction(nameof(Index));
        }

        if (!userActual.IdIpress.HasValue) return Forbid();
        paciente.IdIpress = userActual.IdIpress.Value;

        await PrepararPacienteAsync(paciente, esNuevo: true);
        if (!await ValidarDocumentoAsync(paciente))
        {
            await CargarTiposDocumentoAsync();
            return View(paciente);
        }

        if (!ModelState.IsValid)
        {
            await CargarTiposDocumentoAsync();
            return View(paciente);
        }

        var ok = await _pacienteService.CrearAsync(paciente);
        if (ok)
        {
            TempData["Exito"] = "Paciente registrado correctamente.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError("", "Error al guardar.");
        await CargarTiposDocumentoAsync();
        return View(paciente);
    }
    // GET — carga el formulario con los datos del paciente
    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        var userActual = await _userManager.GetUserAsync(User);
        if (userActual == null) return Unauthorized();
        if (!PuedeModificarPacientes(userActual))
        {
            TempData["Error"] = "Los datos del paciente provienen del MAESTRO_PACIENTE HIS. No se editan manualmente.";
            return RedirectToAction(nameof(Index));
        }

        var paciente = await _pacienteService.ObtenerPorIdAsync(id);
        if (paciente == null || !PacienteEstaEnAlcance(paciente, userActual))
            return NotFound();

        await CargarTiposDocumentoAsync();
        return View(paciente);
    }

    // POST — guarda los cambios
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(Paciente paciente)
    {
        var userActual = await _userManager.GetUserAsync(User);
        if (userActual == null) return Unauthorized();
        if (!PuedeModificarPacientes(userActual))
        {
            TempData["Error"] = "Los datos del paciente provienen del MAESTRO_PACIENTE HIS. No se editan manualmente.";
            return RedirectToAction(nameof(Index));
        }

        var pacienteExistente = await _pacienteService.ObtenerPorIdAsync(paciente.IdPaciente);
        if (pacienteExistente == null || !PacienteEstaEnAlcance(pacienteExistente, userActual))
            return NotFound();

        if (!userActual.IdIpress.HasValue) return Forbid();
        paciente.IdIpress = userActual.IdIpress.Value;

        await PrepararPacienteAsync(paciente, esNuevo: false, pacienteExistente);
        if (!await ValidarDocumentoAsync(paciente, paciente.IdPaciente))
        {
            await CargarTiposDocumentoAsync();
            return View(paciente);
        }

        if (!ModelState.IsValid)
        {
            await CargarTiposDocumentoAsync();
            return View(paciente);
        }

        var ok = await _pacienteService.ActualizarAsync(paciente);
        if (ok)
        {
            TempData["Exito"] = "Paciente actualizado correctamente.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError("", "Error al actualizar.");
        await CargarTiposDocumentoAsync();
        return View(paciente);
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(int id)
    {
        var userActual = await _userManager.GetUserAsync(User);
        if (userActual == null) return Unauthorized();
        if (!PuedeModificarPacientes(userActual))
        {
            TempData["Error"] = "Solo personal asignado a una IPRESS puede eliminar pacientes.";
            return RedirectToAction(nameof(Index));
        }

        var paciente = await _pacienteService.ObtenerPorIdAsync(id);
        if (paciente == null || !PacienteEstaEnAlcance(paciente, userActual))
            return NotFound();

        var ok = await _pacienteService.EliminarAsync(id);
        if (ok)
            TempData["Exito"] = "Paciente eliminado correctamente.";
        else
            TempData["Error"] = "No se pudo eliminar el paciente.";

        return RedirectToAction(nameof(Index));
    }

    private static bool PuedeModificarPacientes(ApplicationUser user) => false;

    private static bool PacienteEstaEnAlcance(Paciente paciente, ApplicationUser user)
    {
        if (paciente == null || user == null) return false;
        if (user.IdIpress.HasValue) return paciente.IdIpress == user.IdIpress;
        if (user.IdMicrored.HasValue) return paciente.Ipress?.IdMicrored == user.IdMicrored;
        if (user.IdRed.HasValue) return paciente.Ipress?.Microred?.IdRed == user.IdRed;
        return true;
    }

    private async Task CargarTiposDocumentoAsync()
    {
        var tipos = await _tipoDocumentoService.ListarAsync();
        ViewBag.TiposDocumento = new SelectList(tipos, "IdTipoDocumento", "DescripcionTipoDocumento");
    }

    private async Task PrepararPacienteAsync(Paciente paciente, bool esNuevo, Paciente? existente = null)
    {
        paciente.Nombres = paciente.Nombres?.ToUpper().Trim();
        paciente.Apellidos = paciente.Apellidos?.ToUpper().Trim();
        paciente.HistoriClinica = paciente.HistoriClinica?.ToUpper().Trim();

        if (paciente.IdTipoDocumento == TipoDocumento.IdSinDocumento)
        {
            if (esNuevo || existente?.IdTipoDocumento != TipoDocumento.IdSinDocumento)
                paciente.Dni = await _pacienteService.GenerarCodigoTemporalAsync();
            else
                paciente.Dni = existente!.Dni;
            ModelState.Remove("Dni");
        }
        else
        {
            paciente.Dni = paciente.Dni?.Trim().ToUpper();
        }

        if (!paciente.Prematuro)
            paciente.SemanaGestacion = null;
    }

    private async Task<bool> ValidarDocumentoAsync(Paciente paciente, int? excludeId = null)
    {
        var errorDoc = PacienteDocumentoHelper.ValidarNumeroDocumento(paciente.IdTipoDocumento, paciente.Dni);
        if (errorDoc != null)
        {
            ModelState.AddModelError("Dni", errorDoc);
            return false;
        }

        if (await _pacienteService.ExisteDniAsync(paciente.Dni!, excludeId))
        {
            ModelState.AddModelError("Dni", "Ya existe un paciente con ese número de documento.");
            return false;
        }

        return true;
    }
}
