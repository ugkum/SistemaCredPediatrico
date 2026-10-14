using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SistemaCredPediatrico.Controllers;

[Authorize(Roles = "Informatica,JefeRed,JefeMicrored,Enfermero,Tecnico,Profesional,Enterprise")]
public class SuplementacionController : Controller
{
    public IActionResult Index()
    {
        ViewBag.AdminConsolePage = "suplementacion";
        ViewData["Title"] = "Suplementación";
        ViewData["Subtitle"] = "SF / PO / TA / Vit A · COQUITO";
        return View();
    }
}
