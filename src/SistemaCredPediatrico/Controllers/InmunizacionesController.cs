using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SistemaCredPediatrico.Controllers;

[Authorize(Roles = "Informatica,JefeRed,JefeMicrored,Enfermero,Tecnico,Profesional,Enterprise")]
public class InmunizacionesController : Controller
{
    public IActionResult Index()
    {
        ViewBag.AdminConsolePage = "inmunizaciones";
        ViewData["Title"] = "Inmunizaciones";
        ViewData["Subtitle"] = "Esquema COQUITO / SYMAD · RN a 5 años";
        return View();
    }
}
