using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SistemaCredPediatrico.Controllers;

[Authorize(Roles = "SuperAdmin")]
public class LicenciasRedController : Controller
{
    public IActionResult Index()
    {
        ViewBag.AdminConsolePage = "licencias-red";
        return View();
    }
}
