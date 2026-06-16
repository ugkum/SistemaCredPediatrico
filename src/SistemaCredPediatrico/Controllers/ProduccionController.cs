using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Controllers;

[Authorize]
public class ProduccionController : Controller
{
    private readonly IProduccionPersonalService _produccionService;
    private readonly UserManager<ApplicationUser> _userManager;

    public ProduccionController(
        IProduccionPersonalService produccionService,
        UserManager<ApplicationUser> userManager)
    {
        _produccionService = produccionService;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        if (!await PuedeAccederAsync())
            return Forbid();

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sincronizar()
    {
        if (!await PuedeAccederAsync())
            return Forbid();

        var n = await _produccionService.SincronizarDesdeNominalAsync();
        TempData["Exito"] = n > 0
            ? $"Se sincronizaron {n} atenciones nuevas."
            : "No hay atenciones nuevas por sincronizar.";

        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> PuedeAccederAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return false;
        var roles = await _userManager.GetRolesAsync(user);
        var rol = roles.FirstOrDefault() ?? "";
        return rol is "JefeRed" or "JefeMicrored" or "Informatica" or "SuperAdmin";
    }
}
