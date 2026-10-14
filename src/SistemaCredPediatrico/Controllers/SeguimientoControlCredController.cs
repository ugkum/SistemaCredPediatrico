using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SistemaCredPediatrico.Controllers;

[Authorize(Roles = "Informatica,JefeRed,JefeMicrored,Enfermero,Tecnico,Profesional,Enterprise")]
public class SeguimientoControlCredController : Controller
{
    public IActionResult Index()
    {
        ViewBag.AdminConsolePage = "seguimiento-control-cred";
        ViewData["Title"] = "Seguimiento Control CRED";
        ViewData["Subtitle"] = "Historial completo 0–5 años · 99381 / 99382 / 99383";
        return View();
    }
}
