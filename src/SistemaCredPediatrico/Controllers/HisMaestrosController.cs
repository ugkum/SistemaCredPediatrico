using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services;

namespace SistemaCredPediatrico.Controllers;

/// <summary>Importación de maestros nacionales HIS — solo SuperAdmin.</summary>
[Authorize(Roles = "SuperAdmin")]
public class HisMaestrosController : Controller
{
    private readonly IHisMaestrosService _maestrosService;
    private readonly IHisOrganizacionMaestroService _orgMaestroService;
    private readonly HisMaestrosBackgroundRunner _backgroundRunner;
    private readonly UserManager<Models.Domain.ApplicationUser> _userManager;

    public HisMaestrosController(
        IHisMaestrosService maestrosService,
        IHisOrganizacionMaestroService orgMaestroService,
        HisMaestrosBackgroundRunner backgroundRunner,
        UserManager<Models.Domain.ApplicationUser> userManager)
    {
        _maestrosService = maestrosService;
        _orgMaestroService = orgMaestroService;
        _backgroundRunner = backgroundRunner;
        _userManager = userManager;
    }

    public IActionResult Index() => View();

    [HttpGet]
    public async Task<IActionResult> EstadoJson(int id)
    {
        var c = await _maestrosService.ObtenerCargaAsync(id);
        if (c == null) return NotFound();
        return Json(new
        {
            estado = c.Estado,
            faseActual = c.FaseActual,
            progresoPorcentaje = c.ProgresoPorcentaje,
            establecimientos = c.Establecimientos,
            ups = c.Ups,
            cpms = c.Cpms,
            catalogos = c.Catalogos,
            mensajeError = c.MensajeError,
            completado = c.Estado is "Completado" or "Error"
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CargarTodos()
    {
        if (await _maestrosService.ObtenerCargaActivaAsync() != null)
        {
            TempData["Error"] = "Ya hay una carga de maestros en proceso. Espere a que termine.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _userManager.GetUserAsync(User);
        var registro = await _maestrosService.IniciarCargaAsync(user?.Email);
        _backgroundRunner.Ejecutar(registro.Id);
        TempData["Exito"] = "Carga de maestros iniciada. Puede tardar varios minutos — no cierre esta página.";
        return RedirectToAction(nameof(Index), new { id = registro.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SincronizarOrganizacion()
    {
        var (redes, micros, ipress) = await _orgMaestroService.SincronizarEstructuraDesdeMaestroAsync();
        TempData["Exito"] = $"Estructura sincronizada: {redes} redes, {micros} microredes, {ipress} IPRESS creadas/actualizadas.";
        return RedirectToAction(nameof(Index));
    }
}
