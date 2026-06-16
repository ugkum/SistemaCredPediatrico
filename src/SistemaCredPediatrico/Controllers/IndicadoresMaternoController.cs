using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SistemaCredPediatrico.Controllers;

[Authorize(Roles = "JefeRed,JefeMicrored,Enfermero,Tecnico,Informatica,SuperAdmin")]
public class IndicadoresMaternoController : Controller
{
    public IActionResult Index()
    {
        ViewData["Title"] = "Indicadores Materno";
        ViewBag.AdminConsolePage = "indicadores-materno";
        ViewBag.CompactPage = true;
        return View();
    }
}
