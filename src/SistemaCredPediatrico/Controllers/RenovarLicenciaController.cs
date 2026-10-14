using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SistemaCredPediatrico.Controllers;

[Authorize(Roles = "JefeRed")]
public class RenovarLicenciaController : Controller
{
    public IActionResult Index()
    {
        ViewBag.AdminConsolePage = "renovar-licencia";
        ViewBag.CompactPage = true;
        return View();
    }
}
