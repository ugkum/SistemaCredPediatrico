using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Models.Domain;
namespace SistemaCredPediatrico.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public HomeController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        if (Request.Query.TryGetValue("exito", out var exitoMsg) && !string.IsNullOrWhiteSpace(exitoMsg))
        {
            TempData["Exito"] = exitoMsg.ToString();
            return RedirectToAction(nameof(Index));
        }

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return RedirectToAction("Login", "Account");

        var roles = await _userManager.GetRolesAsync(user);
        var rol = roles.FirstOrDefault() ?? "";

        if (rol == "Informatica")
            return RedirectToAction("Index", "HisGestion");

        if (rol == "ConsultaUgel")
            return RedirectToAction("Index", "ConsultaAtenciones");

        return View("DashboardShell");
    }
}
