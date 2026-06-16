using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SistemaCredPediatrico.Controllers;

[Authorize(Roles = "JefeRed,JefeMicrored,Enfermero,Tecnico,Informatica,SuperAdmin")]
public class IndicadoresBucalController : Controller
{
    public IActionResult Index()
    {
        ViewData["Title"] = "Indicadores Salud Bucal";
        ViewBag.AdminConsolePage = "indicadores-bucal";
        ViewBag.CompactPage = true;
        return View();
    }
}
