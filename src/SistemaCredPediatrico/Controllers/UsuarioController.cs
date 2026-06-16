using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Controllers;

[Authorize(Roles = "SuperAdmin,JefeRed,JefeMicrored")]
public class UsuarioController : Controller
{
    private readonly IUsuarioService _usuarioService;
    private readonly IOrganizacionService _orgService;
    private readonly IHisOrganizacionMaestroService _orgMaestroService;
    private readonly UserManager<ApplicationUser> _userManager;

    public UsuarioController(
        IUsuarioService usuarioService,
        IOrganizacionService orgService,
        IHisOrganizacionMaestroService orgMaestroService,
        UserManager<ApplicationUser> userManager)
    {
        _usuarioService = usuarioService;
        _orgService     = orgService;
        _orgMaestroService = orgMaestroService;
        _userManager    = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> DisasHisJson() =>
        Json(await _orgMaestroService.ListarDisasAsync());

    [HttpGet]
    public async Task<IActionResult> RedesHisJson(string? disa) =>
        Json(await _orgMaestroService.ListarRedesHisAsync(disa));

    [HttpGet]
    public async Task<IActionResult> MicroredesHisJson(string? disa, string? red) =>
        Json(await _orgMaestroService.ListarMicroredesHisAsync(disa, red));

    [HttpGet]
    public async Task<IActionResult> EstablecimientosHisJson(string? disa, string? red, string? microRed)
    {
        var lista = await _orgMaestroService.ListarEstablecimientosHisAsync(disa, red, microRed);
        return Json(lista.Select(e => new { idEstablecimientoHis = e.IdEstablecimientoHis, nombre = e.Nombre, renipress = e.Renipress }));
    }

    [HttpGet]
    public async Task<IActionResult> ResolverOrgJson(string? disa, string? red, string? microRed, int? idEstablecimientoHis)
    {
        var (idRed, idMicro, idIpress) = await _orgMaestroService.AsegurarYResolverAsync(
            disa, red, microRed, idEstablecimientoHis);
        return Json(new { idRed, idMicrored = idMicro, idIpress });
    }

    // GET: /Usuario
    public IActionResult Index() => View();

    // GET: /Usuario/Crear
    [HttpGet]
    public IActionResult Crear() => View();

    // GET: /Usuario/Editar?id=
    [HttpGet]
    public IActionResult Editar(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return RedirectToAction(nameof(Index));
        ViewBag.UsuarioId = id;
        return View();
    }

    // POST: /Usuario/Crear — legacy (mantener por si acaso)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(CrearUsuarioViewModel vm)
    {
        var userActual = await _userManager.GetUserAsync(User);
        if (userActual == null) return Unauthorized();

        var roles = await _userManager.GetRolesAsync(userActual);
        var rol   = roles.FirstOrDefault() ?? "";

        ModelState.Remove("RolesDisponibles");
        if (rol == "SuperAdmin" && !string.IsNullOrWhiteSpace(vm.RedHis))
        {
            var (idRed, idMicro, idIpress) = await _orgMaestroService.AsegurarYResolverAsync(
                vm.DisaHis, vm.RedHis, vm.MicroRedHis, vm.IdEstablecimientoHis);

            if (vm.Rol is "Informatica" or "JefeRed")
            {
                if (!idRed.HasValue)
                {
                    ModelState.AddModelError(nameof(vm.RedHis), "Seleccione zona y Red del catálogo HIS.");
                }
                else
                    vm.IdRed = idRed;
            }
            else if (vm.Rol == "JefeMicrored")
            {
                if (!idMicro.HasValue)
                    ModelState.AddModelError(nameof(vm.MicroRedHis), "Seleccione Microred del maestro HIS.");
                else
                {
                    vm.IdRed = idRed;
                    vm.IdMicrored = idMicro;
                }
            }
            else if (vm.Rol is "Enfermero" or "Tecnico")
            {
                if (!idIpress.HasValue)
                    ModelState.AddModelError(nameof(vm.IdEstablecimientoHis), "Seleccione IPRESS del maestro HIS.");
                else
                {
                    vm.IdRed = idRed;
                    vm.IdMicrored = idMicro;
                    vm.IdIpress = idIpress;
                }
            }
        }

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Datos inválidos.";
            return RedirectToAction(nameof(Crear));
        }

        var resultado = await _usuarioService
            .CrearUsuarioAsync(vm, rol, userActual.Id);

        if (resultado.Ok)
        {
            if (resultado.CorreoEnviado)
                TempData["Exito"] = $"Usuario {vm.Nombre} {vm.Apellido} creado. Se envió la clave a {vm.Email}.";
            else
                TempData["Exito"] = $"Usuario {vm.Nombre} {vm.Apellido} creado. {resultado.AvisoCorreo} Clave temporal: {resultado.PasswordTemporal}";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError("", resultado.Error);
        TempData["Error"] = resultado.Error;
        return RedirectToAction(nameof(Crear));
    }

    // POST: /Usuario/ActivarDesactivar
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActivarDesactivar(string id, string activo)
    {
        if (!TryParseActivo(activo, out var activoBool))
        {
            TempData["Error"] = "Valor inválido para activar/desactivar usuario.";
            return RedirectToAction(nameof(Index));
        }

        var ok = await _usuarioService.ActivarDesactivarAsync(id, activoBool);
        if (!ok)
        {
            TempData["Error"] = "No se pudo cambiar el estado del usuario. Por favor inténtelo de nuevo.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Exito"] = activoBool ? "Usuario activado." : "Usuario desactivado.";
        return RedirectToAction(nameof(Index));
    }

    private static bool TryParseActivo(string activo, out bool result)
    {
        if (string.Equals(activo, "1", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(activo, "true", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(activo, "on", StringComparison.OrdinalIgnoreCase))
        {
            result = true;
            return true;
        }

        if (string.Equals(activo, "0", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(activo, "false", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(activo, "off", StringComparison.OrdinalIgnoreCase))
        {
            result = false;
            return true;
        }

        result = false;
        return false;
    }

    // Helper — cargar selects de Red/Microred/IPRESS
    private async Task CargarSelects(
        CrearUsuarioViewModel vm, string rol, ApplicationUser creador)
    {
        vm.RolesDisponibles = rol switch
        {
            "SuperAdmin"   => new List<string> { "Informatica", "JefeRed" },
            "JefeRed"      => new List<string> { "JefeMicrored" },
            "JefeMicrored" => new List<string> { "Enfermero", "Tecnico" },
            _              => new List<string>()
        };

        if (rol == "SuperAdmin")
        {
            var redes = await _orgService.ListarRedesAsync();
            ViewBag.Redes = new SelectList(redes, "IdRed", "Nombre");
            ViewBag.DisasHis = await _orgMaestroService.ListarDisasAsync();
            ViewBag.UsarMaestroHis = true;
        }
        else if (rol == "JefeRed" && creador.IdRed.HasValue)
        {
            var micros = await _orgService.ListarMicroredesAsync(creador.IdRed.Value);
            ViewBag.Microredes = new SelectList(micros, "IdMicrored", "Nombre");
        }
        else if (rol == "JefeMicrored" && creador.IdMicrored.HasValue)
        {
            var ipress = await _orgService.ListarIpressAsync(creador.IdMicrored.Value);
            ViewBag.IpressList = new SelectList(ipress, "IdIpress", "Nombre");
        }
    }
}